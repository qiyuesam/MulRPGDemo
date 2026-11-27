using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MulRPGDemo.EditorTools.CallGraph
{
    public sealed class CodeCallGraphWindow : EditorWindow
    {
        private const float SidebarWidth = 330f;
        private const float NodeWidth = 250f;
        private const float NodeHeight = 66f;
        private const float ColumnSpacing = 320f;
        private const float RowSpacing = 86f;
        private const string SearchControlName = "CodeCallGraphSearch";

        private static readonly string[] NodeFilterNames = { "全部节点", "普通方法", "生命周期", "RPC", "事件" };

        private CallGraphBuildResult buildResult;
        private List<CallGraphNode> sortedNodes = new List<CallGraphNode>();
        private string selectedNodeId;
        private string searchText = string.Empty;
        private Vector2 sidebarScroll;
        private Vector2 pan;
        private float zoom = 1f;
        private int depth = 2;
        private int nodeFilter;
        private bool showIncoming = true;
        private bool showOutgoing = true;
        private bool showCalls = true;
        private bool showEvents = true;
        private bool showRpc = true;
        private GUIStyle nodeStyle;
        private GUIStyle nodeTitleStyle;
        private GUIStyle nodeDetailStyle;
        private GUIStyle sidebarButtonStyle;

        [MenuItem("Tools/代码调用关系图", priority = 1200)]
        public static void OpenWindow()
        {
            CodeCallGraphWindow window = GetWindow<CodeCallGraphWindow>();
            window.titleContent = new GUIContent("代码调用关系图");
            window.minSize = new Vector2(900f, 500f);
            window.Show();
        }

        private void OnEnable()
        {
            titleContent = new GUIContent("代码调用关系图");
            if (buildResult == null)
                RebuildIndex();
        }

        private void OnGUI()
        {
            EnsureStyles();
            DrawToolbar();

            Rect bodyRect = GUILayoutUtility.GetRect(0f, 100000f, 0f, 100000f,
                GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (buildResult == null)
            {
                EditorGUI.HelpBox(bodyRect, "当前没有可用索引，请点击“重建索引”。", MessageType.Info);
                return;
            }

            Rect sidebarRect = new Rect(bodyRect.x, bodyRect.y, Mathf.Min(SidebarWidth, bodyRect.width * 0.42f), bodyRect.height);
            Rect canvasRect = new Rect(sidebarRect.xMax + 1f, bodyRect.y,
                Mathf.Max(0f, bodyRect.xMax - sidebarRect.xMax - 1f), bodyRect.height);
            DrawSidebar(sidebarRect);
            DrawCanvas(canvasRect);
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("重建索引", EditorStyles.toolbarButton, GUILayout.Width(72f)))
                RebuildIndex();

            GUILayout.Space(6f);
            GUILayout.Label("搜索", GUILayout.Width(30f));
            GUIStyle searchStyle = GUI.skin.FindStyle("ToolbarSearchTextField") ?? EditorStyles.toolbarTextField;
            GUI.SetNextControlName(SearchControlName);
            EditorGUI.BeginChangeCheck();
            string updatedSearch = GUILayout.TextField(searchText ?? string.Empty, searchStyle,
                GUILayout.MinWidth(150f), GUILayout.MaxWidth(300f));
            if (EditorGUI.EndChangeCheck())
            {
                searchText = updatedSearch;
                sidebarScroll = Vector2.zero;
                Repaint();
            }
            if (GUILayout.Button("×", EditorStyles.toolbarButton, GUILayout.Width(24f)))
            {
                searchText = string.Empty;
                sidebarScroll = Vector2.zero;
                GUI.FocusControl(SearchControlName);
                Repaint();
            }
            if (GUILayout.Button("定位", EditorStyles.toolbarButton, GUILayout.Width(42f)))
                SelectFirstSearchResult();

            nodeFilter = EditorGUILayout.Popup(nodeFilter, NodeFilterNames, EditorStyles.toolbarPopup, GUILayout.Width(88f));

            GUILayout.FlexibleSpace();
            if (buildResult != null)
            {
                GUILayout.Label(buildResult.FileCount + " 个文件  " + buildResult.Graph.Nodes.Count + " 个节点  " +
                                buildResult.Graph.Edges.Count + " 条关系", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            showIncoming = GUILayout.Toggle(showIncoming, "显示调用者", EditorStyles.toolbarButton, GUILayout.Width(76f));
            showOutgoing = GUILayout.Toggle(showOutgoing, "显示被调用者", EditorStyles.toolbarButton, GUILayout.Width(88f));
            GUILayout.Label("展开层数", GUILayout.Width(52f));
            depth = EditorGUILayout.IntSlider(depth, 1, 6, GUILayout.Width(120f));

            GUILayout.Space(8f);
            showCalls = GUILayout.Toggle(showCalls, "普通调用", EditorStyles.toolbarButton, GUILayout.Width(64f));
            showEvents = GUILayout.Toggle(showEvents, "事件关系", EditorStyles.toolbarButton, GUILayout.Width(64f));
            showRpc = GUILayout.Toggle(showRpc, "RPC 关系", EditorStyles.toolbarButton, GUILayout.Width(64f));

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("视图复位", EditorStyles.toolbarButton, GUILayout.Width(64f)))
            {
                pan = Vector2.zero;
                zoom = 1f;
                Repaint();
            }
            EditorGUILayout.EndHorizontal();

            Event current = Event.current;
            if (current.type == EventType.KeyDown &&
                (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter) &&
                GUI.GetNameOfFocusedControl() == SearchControlName)
            {
                SelectFirstSearchResult();
                current.Use();
            }
        }

        private void DrawSidebar(Rect rect)
        {
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);
            GUILayout.BeginArea(new Rect(rect.x + 5f, rect.y + 5f, rect.width - 10f, rect.height - 10f));

            int visibleCount = 0;
            for (int i = 0; i < sortedNodes.Count; i++)
            {
                if (MatchesNodeFilter(sortedNodes[i]) && MatchesSearch(sortedNodes[i]))
                    visibleCount++;
            }

            EditorGUILayout.LabelField("已索引成员（" + visibleCount + "）", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("选择一个焦点节点；双击图中节点可打开源码。", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(3f);

            if (visibleCount == 0)
            {
                EditorGUILayout.HelpBox("没有找到匹配项，请调整搜索词或节点类型筛选。", MessageType.Info);
            }

            sidebarScroll = EditorGUILayout.BeginScrollView(sidebarScroll);
            for (int i = 0; i < sortedNodes.Count; i++)
            {
                CallGraphNode node = sortedNodes[i];
                if (!MatchesNodeFilter(node) || !MatchesSearch(node))
                    continue;

                bool selected = node.Id == selectedNodeId;
                Color previous = GUI.backgroundColor;
                if (selected)
                    GUI.backgroundColor = new Color(0.42f, 0.68f, 0.94f);

                string label = NodeKindShortName(node.Kind) + "  " + node.DisplayName + "\n" +
                               node.AssetPath + ":" + node.Line;
                if (GUILayout.Button(label, sidebarButtonStyle, GUILayout.MinHeight(40f)))
                {
                    selectedNodeId = node.Id;
                    pan = Vector2.zero;
                    Repaint();
                }
                GUI.backgroundColor = previous;
            }
            EditorGUILayout.EndScrollView();

            if (buildResult.Warnings.Count > 0)
            {
                EditorGUILayout.HelpBox(buildResult.Warnings.Count + " 个源码文件出现解析警告。" +
                                        "调用图仍可使用；重建后请到编辑器控制台查看详情。", MessageType.Warning);
            }
            GUILayout.EndArea();
        }

        private void DrawCanvas(Rect canvasRect)
        {
            GUI.Box(canvasRect, GUIContent.none);
            if (canvasRect.width < 20f || canvasRect.height < 20f)
                return;

            CallGraphNode selected = buildResult.Graph.FindNode(selectedNodeId);
            if (selected == null)
            {
                EditorGUI.LabelField(new Rect(canvasRect.x + 20f, canvasRect.y + 20f, canvasRect.width - 40f, 40f),
                    "请在左侧选择方法或事件，以查看它的上下游关系。", EditorStyles.centeredGreyMiniLabel);
                DrawLegend(canvasRect);
                return;
            }

            HandleCanvasNavigation(canvasRect);
            Dictionary<string, int> layers = CollectVisibleLayers(selected.Id);
            Dictionary<string, Rect> positions = LayoutNodes(canvasRect, layers);

            DrawGrid(canvasRect);
            DrawEdges(canvasRect, layers, positions);
            DrawNodes(canvasRect, layers, positions);
            DrawSelectionDetails(canvasRect, selected);
            DrawLegend(canvasRect);
        }

        private Dictionary<string, int> CollectVisibleLayers(string rootId)
        {
            Dictionary<string, int> layers = new Dictionary<string, int>();
            layers[rootId] = 0;
            if (showIncoming)
                Traverse(rootId, false, layers);
            if (showOutgoing)
                Traverse(rootId, true, layers);
            return layers;
        }

        private void Traverse(string rootId, bool outgoing, Dictionary<string, int> layers)
        {
            HashSet<string> visited = new HashSet<string> { rootId };
            List<string> frontier = new List<string> { rootId };
            for (int step = 1; step <= depth && frontier.Count > 0; step++)
            {
                List<string> next = new List<string>();
                for (int i = 0; i < frontier.Count; i++)
                {
                    IEnumerable<CallGraphEdge> edges = outgoing
                        ? buildResult.Graph.GetOutgoing(frontier[i])
                        : buildResult.Graph.GetIncoming(frontier[i]);
                    foreach (CallGraphEdge edge in edges)
                    {
                        if (!IsEdgeVisible(edge.Kind))
                            continue;
                        string neighbor = outgoing ? edge.ToId : edge.FromId;
                        if (!visited.Add(neighbor))
                            continue;
                        next.Add(neighbor);
                        if (!layers.ContainsKey(neighbor))
                            layers[neighbor] = outgoing ? step : -step;
                    }
                }
                frontier = next;
            }
        }

        private Dictionary<string, Rect> LayoutNodes(Rect canvasRect, Dictionary<string, int> layers)
        {
            Dictionary<int, List<CallGraphNode>> columns = new Dictionary<int, List<CallGraphNode>>();
            foreach (KeyValuePair<string, int> pair in layers)
            {
                CallGraphNode node = buildResult.Graph.FindNode(pair.Key);
                if (node == null)
                    continue;
                List<CallGraphNode> column;
                if (!columns.TryGetValue(pair.Value, out column))
                {
                    column = new List<CallGraphNode>();
                    columns.Add(pair.Value, column);
                }
                column.Add(node);
            }

            Dictionary<string, Rect> positions = new Dictionary<string, Rect>();
            foreach (KeyValuePair<int, List<CallGraphNode>> columnPair in columns)
            {
                List<CallGraphNode> column = columnPair.Value;
                column.Sort(delegate(CallGraphNode a, CallGraphNode b)
                {
                    return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
                });

                float width = NodeWidth * zoom;
                float height = NodeHeight * zoom;
                float totalHeight = column.Count * RowSpacing * zoom;
                float startY = canvasRect.height * 0.5f - totalHeight * 0.5f + pan.y;
                float centerX = canvasRect.width * 0.5f + pan.x + columnPair.Key * ColumnSpacing * zoom;
                for (int i = 0; i < column.Count; i++)
                {
                    float y = startY + i * RowSpacing * zoom;
                    positions[column[i].Id] = new Rect(centerX - width * 0.5f, y, width, height);
                }
            }
            return positions;
        }

        private void DrawGrid(Rect canvasRect)
        {
            GUI.BeginClip(canvasRect);
            Handles.BeginGUI();
            Color previous = Handles.color;
            Handles.color = EditorGUIUtility.isProSkin
                ? new Color(1f, 1f, 1f, 0.035f)
                : new Color(0f, 0f, 0f, 0.055f);
            float spacing = Mathf.Max(16f, 32f * zoom);
            float offsetX = Mathf.Repeat(pan.x, spacing);
            float offsetY = Mathf.Repeat(pan.y, spacing);
            for (float x = offsetX; x < canvasRect.width; x += spacing)
                Handles.DrawLine(new Vector3(x, 0f), new Vector3(x, canvasRect.height));
            for (float y = offsetY; y < canvasRect.height; y += spacing)
                Handles.DrawLine(new Vector3(0f, y), new Vector3(canvasRect.width, y));
            Handles.color = previous;
            Handles.EndGUI();
            GUI.EndClip();
        }

        private void DrawEdges(Rect canvasRect, Dictionary<string, int> layers, Dictionary<string, Rect> positions)
        {
            GUI.BeginClip(canvasRect);
            Handles.BeginGUI();
            for (int i = 0; i < buildResult.Graph.Edges.Count; i++)
            {
                CallGraphEdge edge = buildResult.Graph.Edges[i];
                Rect fromRect;
                Rect toRect;
                if (!IsEdgeVisible(edge.Kind) || !positions.TryGetValue(edge.FromId, out fromRect) ||
                    !positions.TryGetValue(edge.ToId, out toRect))
                    continue;

                bool goesRight = toRect.center.x >= fromRect.center.x;
                Vector3 start = goesRight
                    ? new Vector3(fromRect.xMax, fromRect.center.y)
                    : new Vector3(fromRect.xMin, fromRect.center.y);
                Vector3 end = goesRight
                    ? new Vector3(toRect.xMin, toRect.center.y)
                    : new Vector3(toRect.xMax, toRect.center.y);
                float tangent = Mathf.Max(45f, Mathf.Abs(end.x - start.x) * 0.45f);
                Vector3 startTangent = start + Vector3.right * (goesRight ? tangent : -tangent);
                Vector3 endTangent = end + Vector3.left * (goesRight ? tangent : -tangent);
                Color color = EdgeColor(edge.Kind);
                Handles.DrawBezier(start, end, startTangent, endTangent, color, null, Mathf.Max(1.2f, 2f * zoom));
                DrawArrowHead(end, goesRight ? Vector2.right : Vector2.left, color);
            }
            Handles.EndGUI();
            GUI.EndClip();
        }

        private void DrawNodes(Rect canvasRect, Dictionary<string, int> layers, Dictionary<string, Rect> positions)
        {
            GUI.BeginClip(canvasRect);
            Event current = Event.current;
            foreach (KeyValuePair<string, Rect> pair in positions)
            {
                CallGraphNode node = buildResult.Graph.FindNode(pair.Key);
                if (node == null)
                    continue;
                Rect rect = pair.Value;
                Color previous = GUI.color;
                GUI.color = NodeColor(node.Kind);
                GUI.Box(rect, GUIContent.none, nodeStyle);
                GUI.color = previous;

                Rect titleRect = new Rect(rect.x + 8f * zoom, rect.y + 7f * zoom,
                    rect.width - 16f * zoom, 22f * zoom);
                Rect detailRect = new Rect(rect.x + 8f * zoom, rect.y + 29f * zoom,
                    rect.width - 16f * zoom, rect.height - 34f * zoom);
                nodeTitleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(12f * zoom), 9, 16);
                nodeDetailStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(9f * zoom), 7, 12);
                GUI.Label(titleRect, node.DisplayName, nodeTitleStyle);
                GUI.Label(detailRect, NodeKindShortName(node.Kind) + "  " + node.AssetPath + ":" + node.Line, nodeDetailStyle);

                if (node.Id == selectedNodeId)
                {
                    Color old = Handles.color;
                    Handles.color = Color.white;
                    Handles.DrawSolidRectangleWithOutline(rect, Color.clear, new Color(1f, 1f, 1f, 0.9f));
                    Handles.color = old;
                }

                if (current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition))
                {
                    selectedNodeId = node.Id;
                    if (current.clickCount >= 2)
                        OpenSource(node);
                    current.Use();
                    Repaint();
                }
            }
            GUI.EndClip();
        }

        private void DrawSelectionDetails(Rect canvasRect, CallGraphNode selected)
        {
            Rect rect = new Rect(canvasRect.x + 10f, canvasRect.y + 10f, Mathf.Min(560f, canvasRect.width - 20f), 42f);
            string signature = string.IsNullOrEmpty(selected.Signature) ? selected.DisplayName : selected.Signature;
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);
            GUI.Label(new Rect(rect.x + 7f, rect.y + 4f, rect.width - 14f, 18f), signature, EditorStyles.boldLabel);
            GUI.Label(new Rect(rect.x + 7f, rect.y + 21f, rect.width - 14f, 17f),
                selected.AssetPath + ":" + selected.Line + "   •   中键或 Alt+左键拖动画布，滚轮缩放",
                EditorStyles.miniLabel);
        }

        private void DrawLegend(Rect canvasRect)
        {
            float width = Mathf.Min(570f, canvasRect.width - 20f);
            Rect legend = new Rect(canvasRect.x + 10f, canvasRect.yMax - 28f, width, 20f);
            GUI.Label(legend, "节点：方法 / 生命周期 / 服务端 RPC / 客户端 RPC / 事件    |    连线：灰色调用 / 橙色事件 / 红色发往服务端 / 紫色发往客户端",
                EditorStyles.centeredGreyMiniLabel);
        }

        private void HandleCanvasNavigation(Rect canvasRect)
        {
            Event current = Event.current;
            if (!canvasRect.Contains(current.mousePosition))
                return;

            if (current.type == EventType.ScrollWheel)
            {
                float oldZoom = zoom;
                zoom = Mathf.Clamp(zoom * (1f - current.delta.y * 0.06f), 0.45f, 1.6f);
                if (!Mathf.Approximately(oldZoom, zoom))
                    Repaint();
                current.Use();
            }
            else if (current.type == EventType.MouseDrag && (current.button == 2 || (current.button == 0 && current.alt)))
            {
                pan += current.delta;
                Repaint();
                current.Use();
            }
        }

        private void DrawArrowHead(Vector3 tip, Vector2 direction, Color color)
        {
            Vector2 normal = new Vector2(-direction.y, direction.x);
            float length = Mathf.Max(6f, 8f * zoom);
            Vector3 back = tip - (Vector3)(direction * length);
            Color previous = Handles.color;
            Handles.color = color;
            Handles.DrawAAConvexPolygon(tip, back + (Vector3)(normal * length * 0.45f),
                back - (Vector3)(normal * length * 0.45f));
            Handles.color = previous;
        }

        private void OpenSource(CallGraphNode node)
        {
            MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(node.AssetPath);
            if (script != null)
                AssetDatabase.OpenAsset(script, node.Line);
        }

        private void RebuildIndex()
        {
            buildResult = CSharpCallGraphIndexer.BuildProjectGraph();
            sortedNodes = buildResult.Graph.Nodes.OrderBy(node => node.TypeName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(node => node.MemberName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(node => node.Line)
                .ToList();

            if (buildResult.Graph.FindNode(selectedNodeId) == null)
            {
                CallGraphNode preferred = FindDefaultFocusNode();
                selectedNodeId = preferred != null ? preferred.Id : null;
            }

            for (int i = 0; i < buildResult.Warnings.Count; i++)
                Debug.LogWarning("[代码调用关系图] " + buildResult.Warnings[i]);
            Repaint();
        }

        private void SelectFirstSearchResult()
        {
            if (buildResult == null)
                return;

            List<CallGraphNode> matches = sortedNodes
                .Where(node => MatchesNodeFilter(node) && MatchesSearch(node))
                .ToList();
            if (matches.Count == 0)
            {
                ShowNotification(new GUIContent("没有找到匹配项"));
                return;
            }

            string search = (searchText ?? string.Empty).Trim();
            CallGraphNode selected = matches.FirstOrDefault(node =>
                                         node.DisplayName.Equals(search, StringComparison.OrdinalIgnoreCase) ||
                                         node.MemberName.Equals(search, StringComparison.OrdinalIgnoreCase)) ??
                                     matches.FirstOrDefault(node =>
                                         node.DisplayName.StartsWith(search, StringComparison.OrdinalIgnoreCase) ||
                                         node.MemberName.StartsWith(search, StringComparison.OrdinalIgnoreCase)) ??
                                     matches[0];
            selectedNodeId = selected.Id;
            pan = Vector2.zero;
            ShowNotification(new GUIContent("已定位：" + selected.DisplayName));
            Repaint();
        }

        private CallGraphNode FindDefaultFocusNode()
        {
            CallGraphNode lifecycle = FindMostConnectedNode(sortedNodes.Where(node =>
                node.Kind == CallGraphNodeKind.UnityLifecycle));
            if (lifecycle != null && CountRelations(lifecycle.Id) > 0)
                return lifecycle;
            return FindMostConnectedNode(sortedNodes) ?? sortedNodes.FirstOrDefault();
        }

        private CallGraphNode FindMostConnectedNode(IEnumerable<CallGraphNode> nodes)
        {
            CallGraphNode best = null;
            int bestCount = -1;
            foreach (CallGraphNode node in nodes)
            {
                int count = CountRelations(node.Id);
                if (count <= bestCount)
                    continue;
                best = node;
                bestCount = count;
            }
            return best;
        }

        private int CountRelations(string nodeId)
        {
            int count = 0;
            foreach (CallGraphEdge ignored in buildResult.Graph.GetIncoming(nodeId)) count++;
            foreach (CallGraphEdge ignored in buildResult.Graph.GetOutgoing(nodeId)) count++;
            return count;
        }

        private bool MatchesSearch(CallGraphNode node)
        {
            if (string.IsNullOrWhiteSpace(searchText))
                return true;
            string search = searchText.Trim();
            return node.DisplayName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   node.AssetPath.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (!string.IsNullOrEmpty(node.Signature) &&
                    node.Signature.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private bool MatchesNodeFilter(CallGraphNode node)
        {
            switch (nodeFilter)
            {
                case 1: return node.Kind == CallGraphNodeKind.Method;
                case 2: return node.Kind == CallGraphNodeKind.UnityLifecycle;
                case 3: return node.Kind == CallGraphNodeKind.ServerRpc || node.Kind == CallGraphNodeKind.ClientRpc;
                case 4: return node.Kind == CallGraphNodeKind.Event;
                default: return true;
            }
        }

        private bool IsEdgeVisible(CallGraphEdgeKind kind)
        {
            switch (kind)
            {
                case CallGraphEdgeKind.EventRaise:
                case CallGraphEdgeKind.EventSubscribe:
                    return showEvents;
                case CallGraphEdgeKind.RpcToServer:
                case CallGraphEdgeKind.RpcToClients:
                    return showRpc;
                default:
                    return showCalls;
            }
        }

        private static string NodeKindShortName(CallGraphNodeKind kind)
        {
            switch (kind)
            {
                case CallGraphNodeKind.UnityLifecycle: return "生命周期";
                case CallGraphNodeKind.ServerRpc: return "服务端 RPC";
                case CallGraphNodeKind.ClientRpc: return "客户端 RPC";
                case CallGraphNodeKind.Event: return "事件";
                default: return "方法";
            }
        }

        private static Color NodeColor(CallGraphNodeKind kind)
        {
            switch (kind)
            {
                case CallGraphNodeKind.UnityLifecycle: return new Color(0.23f, 0.66f, 0.62f, 0.96f);
                case CallGraphNodeKind.ServerRpc: return new Color(0.78f, 0.31f, 0.27f, 0.96f);
                case CallGraphNodeKind.ClientRpc: return new Color(0.52f, 0.35f, 0.78f, 0.96f);
                case CallGraphNodeKind.Event: return new Color(0.82f, 0.62f, 0.20f, 0.96f);
                default: return new Color(0.28f, 0.47f, 0.66f, 0.96f);
            }
        }

        private static Color EdgeColor(CallGraphEdgeKind kind)
        {
            switch (kind)
            {
                case CallGraphEdgeKind.EventRaise:
                case CallGraphEdgeKind.EventSubscribe:
                    return new Color(1f, 0.63f, 0.18f, 0.9f);
                case CallGraphEdgeKind.RpcToServer:
                    return new Color(1f, 0.27f, 0.22f, 0.95f);
                case CallGraphEdgeKind.RpcToClients:
                    return new Color(0.72f, 0.38f, 1f, 0.95f);
                case CallGraphEdgeKind.StringInvoke:
                    return new Color(0.38f, 0.77f, 0.98f, 0.85f);
                default:
                    return EditorGUIUtility.isProSkin
                        ? new Color(0.78f, 0.82f, 0.88f, 0.65f)
                        : new Color(0.18f, 0.23f, 0.30f, 0.65f);
            }
        }

        private void EnsureStyles()
        {
            if (nodeStyle != null)
                return;

            nodeStyle = new GUIStyle(GUI.skin.box)
            {
                border = new RectOffset(8, 8, 8, 8),
                padding = new RectOffset(8, 8, 6, 6)
            };
            nodeTitleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                normal = { textColor = Color.white },
                clipping = TextClipping.Clip
            };
            nodeDetailStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                normal = { textColor = new Color(1f, 1f, 1f, 0.78f) },
                clipping = TextClipping.Clip
            };
            sidebarButtonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                fontSize = 10,
                padding = new RectOffset(7, 5, 4, 4)
            };
        }
    }
}
