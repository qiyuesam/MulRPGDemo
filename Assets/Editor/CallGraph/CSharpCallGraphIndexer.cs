using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;

namespace MulRPGDemo.EditorTools.CallGraph
{
    public static class CSharpCallGraphIndexer
    {
        private static readonly HashSet<string> LifecycleMethods = new HashSet<string>
        {
            "Reset", "Awake", "OnEnable", "Start", "FixedUpdate", "Update", "LateUpdate",
            "OnGUI", "OnDisable", "OnDestroy", "OnValidate", "OnApplicationFocus",
            "OnApplicationPause", "OnApplicationQuit", "OnTriggerEnter", "OnTriggerStay",
            "OnTriggerExit", "OnCollisionEnter", "OnCollisionStay", "OnCollisionExit",
            "OnTriggerEnter2D", "OnTriggerStay2D", "OnTriggerExit2D", "OnCollisionEnter2D",
            "OnCollisionStay2D", "OnCollisionExit2D", "OnNetworkSpawn", "OnNetworkDespawn"
        };

        private static readonly HashSet<string> ControlKeywords = new HashSet<string>
        {
            "if", "else", "for", "foreach", "while", "do", "switch", "case", "catch",
            "lock", "using", "return", "throw", "new", "typeof", "sizeof", "nameof",
            "default", "checked", "unchecked", "fixed", "base", "this"
        };

        private static readonly HashSet<string> Modifiers = new HashSet<string>
        {
            "public", "private", "protected", "internal", "static", "readonly", "const",
            "volatile", "virtual", "override", "abstract", "sealed", "partial", "async",
            "extern", "unsafe", "new", "event", "ref", "out", "in", "params"
        };

        public static CallGraphBuildResult BuildProjectGraph()
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            CallGraphBuildResult result = new CallGraphBuildResult();
            List<SourceUnit> units = new List<SourceUnit>();

            string[] guids = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Scripts" });
            Array.Sort(guids, StringComparer.Ordinal);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    string fullPath = Path.GetFullPath(path);
                    string source = File.ReadAllText(fullPath);
                    SourceUnit unit = new SourceUnit(path, Tokenize(source));
                    DiscoverTypes(unit, result.Warnings);
                    units.Add(unit);
                }
                catch (Exception exception)
                {
                    result.Warnings.Add(path + ": " + exception.Message);
                }
            }

            result.FileCount = units.Count;
            BuildDeclarations(units, result);
            BuildRelationships(units, result);

            stopwatch.Stop();
            result.BuildMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
            return result;
        }

        private static void BuildDeclarations(List<SourceUnit> units, CallGraphBuildResult result)
        {
            for (int unitIndex = 0; unitIndex < units.Count; unitIndex++)
            {
                SourceUnit unit = units[unitIndex];
                for (int typeIndex = 0; typeIndex < unit.Types.Count; typeIndex++)
                {
                    TypeSyntax type = unit.Types[typeIndex];
                    DiscoverMembers(unit, type, result);
                }
            }
        }

        private static void BuildRelationships(List<SourceUnit> units, CallGraphBuildResult result)
        {
            IndexLookup lookup = new IndexLookup(result.Graph, units);
            for (int unitIndex = 0; unitIndex < units.Count; unitIndex++)
            {
                SourceUnit unit = units[unitIndex];
                for (int typeIndex = 0; typeIndex < unit.Types.Count; typeIndex++)
                {
                    TypeSyntax type = unit.Types[typeIndex];
                    for (int methodIndex = 0; methodIndex < type.Methods.Count; methodIndex++)
                        AnalyzeMethod(unit, type, type.Methods[methodIndex], lookup, result.Graph);
                }
            }
        }

        private static void DiscoverTypes(SourceUnit unit, List<string> warnings)
        {
            List<Token> tokens = unit.Tokens;
            for (int i = 0; i < tokens.Count - 2; i++)
            {
                if (!IsAny(tokens[i].Text, "class", "struct", "interface", "record"))
                    continue;

                int nameIndex = FindNextIdentifier(tokens, i + 1, Math.Min(tokens.Count, i + 8));
                if (nameIndex < 0)
                    continue;

                int openBrace = FindNext(tokens, nameIndex + 1, "{", Math.Min(tokens.Count, nameIndex + 80));
                if (openBrace < 0)
                    continue;

                int closeBrace = FindMatching(tokens, openBrace, "{", "}");
                if (closeBrace < 0)
                {
                    warnings.Add(unit.AssetPath + ": unmatched type brace near line " + tokens[nameIndex].Line);
                    continue;
                }

                unit.Types.Add(new TypeSyntax
                {
                    Name = tokens[nameIndex].Text,
                    OpenBrace = openBrace,
                    CloseBrace = closeBrace
                });
            }

            // Nested declarations are indexed separately. Their token ranges must not be parsed as members
            // of the containing type, otherwise the same method would be discovered twice.
            unit.Types.Sort(delegate(TypeSyntax a, TypeSyntax b)
            {
                int lengthCompare = (a.CloseBrace - a.OpenBrace).CompareTo(b.CloseBrace - b.OpenBrace);
                return lengthCompare != 0 ? lengthCompare : a.OpenBrace.CompareTo(b.OpenBrace);
            });
        }

        private static void DiscoverMembers(SourceUnit unit, TypeSyntax type, CallGraphBuildResult result)
        {
            List<Token> tokens = unit.Tokens;
            int braceDepth = 0;
            int squareDepth = 0;
            int segmentStart = type.OpenBrace + 1;

            for (int i = type.OpenBrace + 1; i < type.CloseBrace; i++)
            {
                Token token = tokens[i];
                if (token.Text == "[")
                {
                    squareDepth++;
                    continue;
                }
                if (token.Text == "]")
                {
                    squareDepth = Math.Max(0, squareDepth - 1);
                    continue;
                }
                if (token.Text == "{")
                {
                    braceDepth++;
                    continue;
                }
                if (token.Text == "}")
                {
                    braceDepth = Math.Max(0, braceDepth - 1);
                    if (braceDepth == 0)
                        segmentStart = i + 1;
                    continue;
                }

                if (braceDepth == 0 && squareDepth == 0 && token.Text == ";")
                {
                    ParseFieldSegment(unit, type, segmentStart, i, result.Graph);
                    segmentStart = i + 1;
                    continue;
                }

                if (braceDepth != 0 || squareDepth != 0 || token.Kind != TokenKind.Identifier)
                    continue;
                if (i + 1 >= type.CloseBrace || tokens[i + 1].Text != "(")
                    continue;
                if (!LooksLikeMethodDeclaration(tokens, type, i))
                    continue;

                int closeParen = FindMatching(tokens, i + 1, "(", ")");
                if (closeParen < 0)
                    continue;

                int delimiter = FindMethodDelimiter(tokens, closeParen + 1, type.CloseBrace);
                if (delimiter < 0)
                    continue;

                int bodyStart = -1;
                int bodyEnd = -1;
                if (tokens[delimiter].Text == "{")
                {
                    bodyStart = delimiter + 1;
                    bodyEnd = FindMatching(tokens, delimiter, "{", "}");
                    if (bodyEnd < 0)
                        continue;
                }
                else if (tokens[delimiter].Text == "=>")
                {
                    bodyStart = delimiter + 1;
                    bodyEnd = FindNext(tokens, bodyStart, ";", type.CloseBrace);
                    if (bodyEnd < 0)
                        continue;
                }

                HashSet<string> attributes = CollectLeadingAttributes(tokens, segmentStart, i);
                CallGraphNodeKind kind = DetermineMethodKind(tokens[i].Text, attributes);
                int arity = CountArguments(tokens, i + 1, closeParen);
                string id = "method:" + unit.AssetPath + ":" + tokens[i].Line + ":" + tokens[i].Text;
                CallGraphNode node = new CallGraphNode
                {
                    Id = id,
                    TypeName = type.Name,
                    MemberName = tokens[i].Text,
                    Signature = BuildSignature(tokens, FindDeclarationStart(tokens, segmentStart, i), closeParen),
                    AssetPath = unit.AssetPath,
                    Line = tokens[i].Line,
                    Arity = arity,
                    Kind = kind
                };
                result.Graph.AddNode(node);

                MethodSyntax method = new MethodSyntax
                {
                    Node = node,
                    NameIndex = i,
                    OpenParen = i + 1,
                    CloseParen = closeParen,
                    BodyStart = bodyStart,
                    BodyEnd = bodyEnd
                };
                ParseParameters(tokens, method);
                type.Methods.Add(method);

                if (bodyEnd >= 0)
                {
                    i = bodyEnd;
                    segmentStart = i + 1;
                    braceDepth = 0;
                    squareDepth = 0;
                }
                else
                {
                    i = delimiter;
                    segmentStart = i + 1;
                }
            }
        }

        private static void ParseFieldSegment(SourceUnit unit, TypeSyntax type, int start, int end, CodeCallGraph graph)
        {
            if (start < 0 || start >= end)
                return;

            List<Token> tokens = unit.Tokens;
            for (int i = start; i < end; i++)
            {
                if (tokens[i].Text == "(")
                    return;
            }

            int equalsIndex = FindNext(tokens, start, "=", end);
            int declarationEnd = equalsIndex >= 0 ? equalsIndex : end;
            int variableIndex = -1;
            for (int i = declarationEnd - 1; i >= start; i--)
            {
                if (tokens[i].Kind == TokenKind.Identifier && !Modifiers.Contains(tokens[i].Text))
                {
                    variableIndex = i;
                    break;
                }
            }
            if (variableIndex < 0)
                return;

            int typeIndex = -1;
            for (int i = start; i < variableIndex; i++)
            {
                if (tokens[i].Kind == TokenKind.Identifier && !Modifiers.Contains(tokens[i].Text))
                {
                    typeIndex = i;
                    break;
                }
            }
            if (typeIndex < 0)
                return;

            string variableName = tokens[variableIndex].Text;
            string fieldType = tokens[typeIndex].Text;
            type.Fields[variableName] = fieldType;

            bool explicitEvent = Contains(tokens, start, declarationEnd, "event");
            bool delegateField = IsAny(fieldType, "Action", "Func", "UnityAction", "UnityEvent") ||
                                 fieldType.StartsWith("UnityEvent", StringComparison.Ordinal);
            if (!explicitEvent && !delegateField)
                return;

            string id = "event:" + type.Name + "." + variableName;
            graph.AddNode(new CallGraphNode
            {
                Id = id,
                TypeName = type.Name,
                MemberName = variableName,
                Signature = BuildSignature(tokens, start, declarationEnd - 1),
                AssetPath = unit.AssetPath,
                Line = tokens[variableIndex].Line,
                Arity = -1,
                Kind = CallGraphNodeKind.Event
            });
            type.Events.Add(variableName);
        }

        private static void AnalyzeMethod(SourceUnit unit, TypeSyntax type, MethodSyntax method, IndexLookup lookup, CodeCallGraph graph)
        {
            if (method.BodyStart < 0 || method.BodyEnd <= method.BodyStart)
                return;

            List<Token> tokens = unit.Tokens;
            Dictionary<string, string> variables = new Dictionary<string, string>(type.Fields);
            foreach (KeyValuePair<string, string> parameter in method.Parameters)
                variables[parameter.Key] = parameter.Value;
            InferLocalTypes(tokens, method.BodyStart, method.BodyEnd, lookup, variables);

            // Event relationships are handled before ordinary calls so delegate invocation does not
            // accidentally become a method edge with the same name.
            for (int i = method.BodyStart; i < method.BodyEnd; i++)
            {
                if (tokens[i].Kind != TokenKind.Identifier)
                    continue;

                if (i + 2 < method.BodyEnd && IsAny(tokens[i + 1].Text, "+=", "-=") && tokens[i + 2].Kind == TokenKind.Identifier)
                {
                    AddSubscription(unit, type, method, lookup, graph, variables, i, i + 2, null);
                    continue;
                }

                if (i + 4 < method.BodyEnd && IsAny(tokens[i + 1].Text, ".", "?.") &&
                    tokens[i + 2].Kind == TokenKind.Identifier && IsAny(tokens[i + 3].Text, "+=", "-=") &&
                    tokens[i + 4].Kind == TokenKind.Identifier)
                {
                    AddSubscription(unit, type, method, lookup, graph, variables, i + 2, i + 4, tokens[i].Text);
                    i += 2;
                    continue;
                }

                bool invokePattern = i + 3 < method.BodyEnd && IsAny(tokens[i + 1].Text, ".", "?.") &&
                                     tokens[i + 2].Text == "Invoke" && tokens[i + 3].Text == "(";
                bool directEventCall = i + 1 < method.BodyEnd && tokens[i + 1].Text == "(" &&
                                       lookup.FindEvent(type.Name, tokens[i].Text) != null;
                if (invokePattern || directEventCall)
                {
                    CallGraphNode eventNode = lookup.GetOrCreateEvent(type.Name, tokens[i].Text, unit.AssetPath, tokens[i].Line, graph);
                    graph.AddEdge(new CallGraphEdge
                    {
                        FromId = method.Node.Id,
                        ToId = eventNode.Id,
                        Kind = CallGraphEdgeKind.EventRaise,
                        Line = tokens[i].Line
                    });
                }
            }

            for (int i = method.BodyStart; i < method.BodyEnd - 1; i++)
            {
                if (tokens[i].Kind != TokenKind.Identifier || tokens[i + 1].Text != "(")
                    continue;
                string name = tokens[i].Text;
                if (ControlKeywords.Contains(name))
                    continue;

                // Delegate Invoke is represented by EventRaise above.
                if (name == "Invoke" && i > method.BodyStart && IsAny(tokens[i - 1].Text, ".", "?."))
                    continue;
                if (lookup.FindEvent(type.Name, name) != null)
                    continue;

                int closeParen = FindMatching(tokens, i + 1, "(", ")");
                if (closeParen < 0 || closeParen > method.BodyEnd)
                    continue;

                if (IsAny(name, "Invoke", "InvokeRepeating") && i + 2 < closeParen && tokens[i + 2].Kind == TokenKind.String)
                {
                    AddStringInvoke(method, type, lookup, graph, tokens[i + 2].Text, tokens[i].Line);
                    continue;
                }

                string receiverType = ResolveReceiverType(tokens, method.BodyStart, i, type.Name, variables, lookup);
                if (receiverType == "<base>")
                    continue;

                int arity = CountArguments(tokens, i + 1, closeParen);
                IList<CallGraphNode> targets = lookup.ResolveMethods(receiverType, name, arity, type.Name);
                for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
                {
                    CallGraphNode target = targets[targetIndex];
                    graph.AddEdge(new CallGraphEdge
                    {
                        FromId = method.Node.Id,
                        ToId = target.Id,
                        Kind = EdgeKindForTarget(target),
                        Line = tokens[i].Line
                    });
                }
            }
        }

        private static void AddSubscription(SourceUnit unit, TypeSyntax type, MethodSyntax method, IndexLookup lookup,
            CodeCallGraph graph, Dictionary<string, string> variables, int eventIndex, int handlerIndex, string receiver)
        {
            string ownerType = type.Name;
            if (!string.IsNullOrEmpty(receiver))
            {
                string mapped;
                if (variables.TryGetValue(receiver, out mapped))
                    ownerType = mapped;
                else if (lookup.HasType(receiver))
                    ownerType = receiver;
                else
                    ownerType = receiver;
            }

            CallGraphNode eventNode = lookup.GetOrCreateEvent(ownerType, unit.Tokens[eventIndex].Text,
                unit.AssetPath, unit.Tokens[eventIndex].Line, graph);
            IList<CallGraphNode> handlers = lookup.ResolveMethods(type.Name, unit.Tokens[handlerIndex].Text, -1, type.Name);
            for (int i = 0; i < handlers.Count; i++)
            {
                graph.AddEdge(new CallGraphEdge
                {
                    FromId = eventNode.Id,
                    ToId = handlers[i].Id,
                    Kind = CallGraphEdgeKind.EventSubscribe,
                    Line = unit.Tokens[eventIndex].Line
                });
            }
        }

        private static void AddStringInvoke(MethodSyntax method, TypeSyntax type, IndexLookup lookup,
            CodeCallGraph graph, string methodName, int line)
        {
            IList<CallGraphNode> targets = lookup.ResolveMethods(type.Name, methodName, -1, type.Name);
            for (int i = 0; i < targets.Count; i++)
            {
                graph.AddEdge(new CallGraphEdge
                {
                    FromId = method.Node.Id,
                    ToId = targets[i].Id,
                    Kind = CallGraphEdgeKind.StringInvoke,
                    Line = line
                });
            }
        }

        private static CallGraphEdgeKind EdgeKindForTarget(CallGraphNode target)
        {
            if (target.Kind == CallGraphNodeKind.ServerRpc)
                return CallGraphEdgeKind.RpcToServer;
            if (target.Kind == CallGraphNodeKind.ClientRpc)
                return CallGraphEdgeKind.RpcToClients;
            return CallGraphEdgeKind.Call;
        }

        private static string ResolveReceiverType(List<Token> tokens, int bodyStart, int methodNameIndex,
            string containingType, Dictionary<string, string> variables, IndexLookup lookup)
        {
            if (methodNameIndex <= bodyStart || !IsAny(tokens[methodNameIndex - 1].Text, ".", "?."))
                return containingType;

            int cursor = methodNameIndex - 2;
            if (cursor < bodyStart)
                return null;
            if (tokens[cursor].Text == "base")
                return "<base>";
            if (tokens[cursor].Text == "this")
                return containingType;

            int root = cursor;
            while (root - 2 >= bodyStart && IsAny(tokens[root - 1].Text, ".", "?.") &&
                   tokens[root - 2].Kind == TokenKind.Identifier)
            {
                root -= 2;
            }

            string rootName = tokens[root].Text;
            string mapped;
            if (variables.TryGetValue(rootName, out mapped))
                return mapped;
            if (lookup.HasType(rootName))
                return rootName;
            return null;
        }

        private static void InferLocalTypes(List<Token> tokens, int start, int end, IndexLookup lookup,
            Dictionary<string, string> variables)
        {
            for (int i = start; i < end - 2; i++)
            {
                if (tokens[i].Text == "var" && tokens[i + 1].Kind == TokenKind.Identifier && tokens[i + 2].Text == "=")
                {
                    string inferred = InferAssignedType(tokens, i + 3, end, lookup);
                    if (!string.IsNullOrEmpty(inferred))
                        variables[tokens[i + 1].Text] = inferred;
                    continue;
                }

                if (tokens[i].Kind != TokenKind.Identifier || tokens[i + 1].Kind != TokenKind.Identifier)
                    continue;
                if (!lookup.HasType(tokens[i].Text))
                    continue;
                if (i > start && IsAny(tokens[i - 1].Text, ".", "?."))
                    continue;

                string following = i + 2 < end ? tokens[i + 2].Text : string.Empty;
                if (IsAny(following, "=", ";", ",", ")"))
                    variables[tokens[i + 1].Text] = tokens[i].Text;
            }
        }

        private static string InferAssignedType(List<Token> tokens, int start, int end, IndexLookup lookup)
        {
            int limit = Math.Min(end, start + 14);
            for (int i = start; i < limit; i++)
            {
                if (tokens[i].Text == "new" && i + 1 < limit && lookup.HasType(tokens[i + 1].Text))
                    return tokens[i + 1].Text;
                if (IsAny(tokens[i].Text, "GetComponent", "FindObjectOfType", "FindFirstObjectByType") &&
                    i + 2 < limit && tokens[i + 1].Text == "<" && lookup.HasType(tokens[i + 2].Text))
                    return tokens[i + 2].Text;
            }
            return null;
        }

        private static bool LooksLikeMethodDeclaration(List<Token> tokens, TypeSyntax type, int nameIndex)
        {
            string name = tokens[nameIndex].Text;
            if (ControlKeywords.Contains(name))
                return false;
            if (nameIndex <= type.OpenBrace + 1)
                return false;

            string previous = tokens[nameIndex - 1].Text;
            if (IsAny(previous, ".", "?.", "=", ",", "(", "[", ":", "return", "new"))
                return false;

            if (name == type.Name)
                return true;
            return tokens[nameIndex - 1].Kind == TokenKind.Identifier || IsAny(previous, ">", "]", "?");
        }

        private static int FindMethodDelimiter(List<Token> tokens, int start, int end)
        {
            int parenDepth = 0;
            int angleDepth = 0;
            for (int i = start; i < end && i < start + 100; i++)
            {
                string text = tokens[i].Text;
                if (text == "(") parenDepth++;
                else if (text == ")") parenDepth--;
                else if (text == "<") angleDepth++;
                else if (text == ">" && angleDepth > 0) angleDepth--;
                else if (parenDepth == 0 && angleDepth == 0 && IsAny(text, "{", "=>", ";")) return i;
                else if (parenDepth == 0 && angleDepth == 0 && text == "=") return -1;
            }
            return -1;
        }

        private static HashSet<string> CollectLeadingAttributes(List<Token> tokens, int start, int methodNameIndex)
        {
            HashSet<string> attributes = new HashSet<string>();
            int lower = Math.Max(start, methodNameIndex - 50);
            for (int i = lower; i < methodNameIndex; i++)
            {
                if (tokens[i].Kind == TokenKind.Identifier &&
                    (tokens[i].Text.EndsWith("Rpc", StringComparison.Ordinal) ||
                     tokens[i].Text.EndsWith("Attribute", StringComparison.Ordinal)))
                {
                    attributes.Add(tokens[i].Text);
                }
            }
            return attributes;
        }

        private static CallGraphNodeKind DetermineMethodKind(string methodName, HashSet<string> attributes)
        {
            if (attributes.Contains("ServerRpc") || attributes.Contains("ServerRpcAttribute"))
                return CallGraphNodeKind.ServerRpc;
            if (attributes.Contains("ClientRpc") || attributes.Contains("ClientRpcAttribute"))
                return CallGraphNodeKind.ClientRpc;
            if (LifecycleMethods.Contains(methodName))
                return CallGraphNodeKind.UnityLifecycle;
            return CallGraphNodeKind.Method;
        }

        private static void ParseParameters(List<Token> tokens, MethodSyntax method)
        {
            int segmentStart = method.OpenParen + 1;
            int nested = 0;
            for (int i = segmentStart; i <= method.CloseParen; i++)
            {
                string text = i < method.CloseParen ? tokens[i].Text : ",";
                if (IsAny(text, "(", "[", "<")) nested++;
                else if (IsAny(text, ")", "]", ">") && nested > 0) nested--;
                if (text != "," || nested != 0)
                    continue;

                int nameIndex = -1;
                int typeIndex = -1;
                for (int j = segmentStart; j < i; j++)
                {
                    if (tokens[j].Kind != TokenKind.Identifier || Modifiers.Contains(tokens[j].Text))
                        continue;
                    if (typeIndex < 0)
                        typeIndex = j;
                    nameIndex = j;
                }
                if (typeIndex >= 0 && nameIndex > typeIndex)
                    method.Parameters[tokens[nameIndex].Text] = tokens[typeIndex].Text;
                segmentStart = i + 1;
            }
        }

        private static int CountArguments(List<Token> tokens, int openParen, int closeParen)
        {
            if (closeParen <= openParen + 1)
                return 0;
            int count = 1;
            int nested = 0;
            for (int i = openParen + 1; i < closeParen; i++)
            {
                string text = tokens[i].Text;
                if (IsAny(text, "(", "[", "{")) nested++;
                else if (IsAny(text, ")", "]", "}") && nested > 0) nested--;
                else if (text == "," && nested == 0) count++;
            }
            return count;
        }

        private static int FindDeclarationStart(List<Token> tokens, int segmentStart, int nameIndex)
        {
            int start = Math.Max(0, segmentStart);
            for (int i = nameIndex - 1; i >= start; i--)
            {
                if (IsAny(tokens[i].Text, ";", "}", "{"))
                    return i + 1;
            }
            return start;
        }

        private static string BuildSignature(List<Token> tokens, int start, int end)
        {
            StringBuilder builder = new StringBuilder();
            string previous = string.Empty;
            for (int i = start; i <= end && i < tokens.Count; i++)
            {
                string current = tokens[i].Text;
                bool needsSpace = builder.Length > 0 &&
                                  tokens[i].Kind != TokenKind.Symbol &&
                                  previous != "." && previous != "?." && previous != "<";
                if (needsSpace)
                    builder.Append(' ');
                builder.Append(current);
                previous = current;
            }
            return builder.ToString();
        }

        private static List<Token> Tokenize(string source)
        {
            List<Token> tokens = new List<Token>();
            int line = 1;
            int i = 0;
            while (i < source.Length)
            {
                char current = source[i];
                if (char.IsWhiteSpace(current))
                {
                    if (current == '\n') line++;
                    i++;
                    continue;
                }

                if (current == '/' && i + 1 < source.Length && source[i + 1] == '/')
                {
                    i += 2;
                    while (i < source.Length && source[i] != '\n') i++;
                    continue;
                }
                if (current == '/' && i + 1 < source.Length && source[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < source.Length && !(source[i] == '*' && source[i + 1] == '/'))
                    {
                        if (source[i] == '\n') line++;
                        i++;
                    }
                    i = Math.Min(source.Length, i + 2);
                    continue;
                }

                bool verbatim = current == '@' && i + 1 < source.Length && source[i + 1] == '"';
                bool interpolated = current == '$' && i + 1 < source.Length && source[i + 1] == '"';
                if (current == '"' || verbatim || interpolated)
                {
                    int tokenLine = line;
                    if (verbatim || interpolated) i++;
                    i++;
                    StringBuilder value = new StringBuilder();
                    while (i < source.Length)
                    {
                        char ch = source[i++];
                        if (ch == '\n') line++;
                        if (ch == '"')
                        {
                            if (verbatim && i < source.Length && source[i] == '"')
                            {
                                value.Append('"');
                                i++;
                                continue;
                            }
                            break;
                        }
                        if (!verbatim && ch == '\\' && i < source.Length)
                        {
                            char escaped = source[i++];
                            value.Append(escaped);
                            continue;
                        }
                        value.Append(ch);
                    }
                    tokens.Add(new Token(TokenKind.String, value.ToString(), tokenLine));
                    continue;
                }

                if (current == '\'')
                {
                    int tokenLine = line;
                    i++;
                    while (i < source.Length)
                    {
                        char ch = source[i++];
                        if (ch == '\\' && i < source.Length) { i++; continue; }
                        if (ch == '\'') break;
                    }
                    tokens.Add(new Token(TokenKind.String, string.Empty, tokenLine));
                    continue;
                }

                if (char.IsLetter(current) || current == '_' || (current == '@' && i + 1 < source.Length))
                {
                    int start = i;
                    if (current == '@') i++;
                    while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_')) i++;
                    string text = source.Substring(start, i - start).TrimStart('@');
                    tokens.Add(new Token(TokenKind.Identifier, text, line));
                    continue;
                }

                if (char.IsDigit(current))
                {
                    int start = i++;
                    while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '.' || source[i] == '_')) i++;
                    tokens.Add(new Token(TokenKind.Number, source.Substring(start, i - start), line));
                    continue;
                }

                string two = i + 1 < source.Length ? source.Substring(i, 2) : string.Empty;
                if (IsAny(two, "=>", "?.", "+=", "-=", "==", "!=", "<=", ">=", "&&", "||", "??", "::", "++", "--"))
                {
                    tokens.Add(new Token(TokenKind.Symbol, two, line));
                    i += 2;
                }
                else
                {
                    tokens.Add(new Token(TokenKind.Symbol, current.ToString(), line));
                    i++;
                }
            }
            return tokens;
        }

        private static int FindMatching(List<Token> tokens, int openIndex, string open, string close)
        {
            int depth = 0;
            for (int i = openIndex; i < tokens.Count; i++)
            {
                if (tokens[i].Text == open) depth++;
                else if (tokens[i].Text == close)
                {
                    depth--;
                    if (depth == 0) return i;
                }
            }
            return -1;
        }

        private static int FindNext(List<Token> tokens, int start, string value, int end)
        {
            int limit = Math.Min(tokens.Count, end);
            for (int i = Math.Max(0, start); i < limit; i++)
            {
                if (tokens[i].Text == value)
                    return i;
            }
            return -1;
        }

        private static int FindNextIdentifier(List<Token> tokens, int start, int end)
        {
            int limit = Math.Min(tokens.Count, end);
            for (int i = Math.Max(0, start); i < limit; i++)
            {
                if (tokens[i].Kind == TokenKind.Identifier)
                    return i;
            }
            return -1;
        }

        private static bool Contains(List<Token> tokens, int start, int end, string value)
        {
            return FindNext(tokens, start, value, end) >= 0;
        }

        private static bool IsAny(string value, params string[] options)
        {
            for (int i = 0; i < options.Length; i++)
            {
                if (value == options[i])
                    return true;
            }
            return false;
        }

        private enum TokenKind
        {
            Identifier,
            Number,
            String,
            Symbol
        }

        private sealed class Token
        {
            public readonly TokenKind Kind;
            public readonly string Text;
            public readonly int Line;

            public Token(TokenKind kind, string text, int line)
            {
                Kind = kind;
                Text = text;
                Line = line;
            }
        }

        private sealed class SourceUnit
        {
            public readonly string AssetPath;
            public readonly List<Token> Tokens;
            public readonly List<TypeSyntax> Types = new List<TypeSyntax>();

            public SourceUnit(string assetPath, List<Token> tokens)
            {
                AssetPath = assetPath;
                Tokens = tokens;
            }
        }

        private sealed class TypeSyntax
        {
            public string Name;
            public int OpenBrace;
            public int CloseBrace;
            public readonly List<MethodSyntax> Methods = new List<MethodSyntax>();
            public readonly Dictionary<string, string> Fields = new Dictionary<string, string>();
            public readonly HashSet<string> Events = new HashSet<string>();
        }

        private sealed class MethodSyntax
        {
            public CallGraphNode Node;
            public int NameIndex;
            public int OpenParen;
            public int CloseParen;
            public int BodyStart;
            public int BodyEnd;
            public readonly Dictionary<string, string> Parameters = new Dictionary<string, string>();
        }

        private sealed class IndexLookup
        {
            private readonly Dictionary<string, List<CallGraphNode>> methodsByName = new Dictionary<string, List<CallGraphNode>>();
            private readonly Dictionary<string, List<CallGraphNode>> methodsByTypeAndName = new Dictionary<string, List<CallGraphNode>>();
            private readonly Dictionary<string, CallGraphNode> eventsByTypeAndName = new Dictionary<string, CallGraphNode>();
            private readonly HashSet<string> types = new HashSet<string>();

            public IndexLookup(CodeCallGraph graph, List<SourceUnit> units)
            {
                for (int i = 0; i < units.Count; i++)
                {
                    for (int j = 0; j < units[i].Types.Count; j++)
                        types.Add(units[i].Types[j].Name);
                }

                for (int i = 0; i < graph.Nodes.Count; i++)
                {
                    CallGraphNode node = graph.Nodes[i];
                    if (node.Kind == CallGraphNodeKind.Event)
                    {
                        eventsByTypeAndName[Key(node.TypeName, node.MemberName)] = node;
                        continue;
                    }

                    List<CallGraphNode> named;
                    if (!methodsByName.TryGetValue(node.MemberName, out named))
                    {
                        named = new List<CallGraphNode>();
                        methodsByName.Add(node.MemberName, named);
                    }
                    named.Add(node);

                    string key = Key(node.TypeName, node.MemberName);
                    List<CallGraphNode> typed;
                    if (!methodsByTypeAndName.TryGetValue(key, out typed))
                    {
                        typed = new List<CallGraphNode>();
                        methodsByTypeAndName.Add(key, typed);
                    }
                    typed.Add(node);
                }
            }

            public bool HasType(string typeName)
            {
                return !string.IsNullOrEmpty(typeName) && types.Contains(typeName);
            }

            public CallGraphNode FindEvent(string typeName, string eventName)
            {
                CallGraphNode node;
                eventsByTypeAndName.TryGetValue(Key(typeName, eventName), out node);
                return node;
            }

            public CallGraphNode GetOrCreateEvent(string typeName, string eventName, string assetPath, int line, CodeCallGraph graph)
            {
                string key = Key(typeName, eventName);
                CallGraphNode existing;
                if (eventsByTypeAndName.TryGetValue(key, out existing))
                    return existing;

                CallGraphNode node = new CallGraphNode
                {
                    Id = "event:" + key,
                    TypeName = typeName,
                    MemberName = eventName,
                    Signature = "observed event " + key,
                    AssetPath = assetPath,
                    Line = line,
                    Arity = -1,
                    Kind = CallGraphNodeKind.Event
                };
                graph.AddNode(node);
                eventsByTypeAndName[key] = node;
                return node;
            }

            public IList<CallGraphNode> ResolveMethods(string receiverType, string methodName, int arity, string containingType)
            {
                List<CallGraphNode> candidates;
                if (!string.IsNullOrEmpty(receiverType) && methodsByTypeAndName.TryGetValue(Key(receiverType, methodName), out candidates))
                    return FilterByArity(candidates, arity);

                if (string.IsNullOrEmpty(receiverType) &&
                    methodsByTypeAndName.TryGetValue(Key(containingType, methodName), out candidates))
                    return FilterByArity(candidates, arity);

                if (!methodsByName.TryGetValue(methodName, out candidates))
                    return EmptyNodes;

                IList<CallGraphNode> filtered = FilterByArity(candidates, arity);
                return filtered.Count == 1 ? filtered : EmptyNodes;
            }

            private static IList<CallGraphNode> FilterByArity(List<CallGraphNode> candidates, int arity)
            {
                if (arity < 0)
                    return candidates.Count == 1 ? candidates : new List<CallGraphNode>(candidates);

                List<CallGraphNode> matching = new List<CallGraphNode>();
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i].Arity == arity)
                        matching.Add(candidates[i]);
                }
                if (matching.Count > 0)
                    return matching;
                return candidates.Count == 1 ? candidates : EmptyNodes;
            }

            private static string Key(string typeName, string memberName)
            {
                return (typeName ?? "<unknown>") + "." + memberName;
            }

            private static readonly IList<CallGraphNode> EmptyNodes = new CallGraphNode[0];
        }
    }
}
