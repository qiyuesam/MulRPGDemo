using System;
using System.Collections.Generic;

namespace MulRPGDemo.EditorTools.CallGraph
{
    public enum CallGraphNodeKind
    {
        Method,
        UnityLifecycle,
        ServerRpc,
        ClientRpc,
        Event
    }

    public enum CallGraphEdgeKind
    {
        Call,
        StringInvoke,
        EventRaise,
        EventSubscribe,
        RpcToServer,
        RpcToClients
    }

    [Serializable]
    public sealed class CallGraphNode
    {
        public string Id;
        public string TypeName;
        public string MemberName;
        public string Signature;
        public string AssetPath;
        public int Line;
        public int Arity;
        public CallGraphNodeKind Kind;

        public string DisplayName
        {
            get { return TypeName + "." + MemberName; }
        }
    }

    [Serializable]
    public sealed class CallGraphEdge
    {
        public string FromId;
        public string ToId;
        public int Line;
        public CallGraphEdgeKind Kind;
    }

    public sealed class CodeCallGraph
    {
        private readonly List<CallGraphNode> nodes = new List<CallGraphNode>();
        private readonly List<CallGraphEdge> edges = new List<CallGraphEdge>();
        private readonly Dictionary<string, CallGraphNode> nodesById = new Dictionary<string, CallGraphNode>();
        private readonly HashSet<string> edgeKeys = new HashSet<string>();

        public IList<CallGraphNode> Nodes
        {
            get { return nodes; }
        }

        public IList<CallGraphEdge> Edges
        {
            get { return edges; }
        }

        public bool AddNode(CallGraphNode node)
        {
            if (node == null || string.IsNullOrEmpty(node.Id) || nodesById.ContainsKey(node.Id))
                return false;

            nodes.Add(node);
            nodesById.Add(node.Id, node);
            return true;
        }

        public bool AddEdge(CallGraphEdge edge)
        {
            if (edge == null || string.IsNullOrEmpty(edge.FromId) || string.IsNullOrEmpty(edge.ToId))
                return false;
            if (!nodesById.ContainsKey(edge.FromId) || !nodesById.ContainsKey(edge.ToId))
                return false;

            string key = edge.FromId + "\n" + edge.ToId + "\n" + edge.Kind;
            if (!edgeKeys.Add(key))
                return false;

            edges.Add(edge);
            return true;
        }

        public CallGraphNode FindNode(string id)
        {
            CallGraphNode node;
            return id != null && nodesById.TryGetValue(id, out node) ? node : null;
        }

        public IEnumerable<CallGraphEdge> GetOutgoing(string nodeId)
        {
            for (int i = 0; i < edges.Count; i++)
            {
                if (edges[i].FromId == nodeId)
                    yield return edges[i];
            }
        }

        public IEnumerable<CallGraphEdge> GetIncoming(string nodeId)
        {
            for (int i = 0; i < edges.Count; i++)
            {
                if (edges[i].ToId == nodeId)
                    yield return edges[i];
            }
        }
    }

    public sealed class CallGraphBuildResult
    {
        public CodeCallGraph Graph = new CodeCallGraph();
        public int FileCount;
        public double BuildMilliseconds;
        public readonly List<string> Warnings = new List<string>();
    }
}
