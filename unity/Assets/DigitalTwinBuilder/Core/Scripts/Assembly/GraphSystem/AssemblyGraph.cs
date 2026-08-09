using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Components;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using XNode;

namespace DigitalTwinBuilder.Core.Assembly.GraphSystem
{
    [Serializable]
    public sealed class AssemblyGraphValidationReport
    {
        public int ExpectedInstanceCount;
        public int ExpectedTypeCount;
        public int NodeCount;
        public int EdgeCount;
        public int RegisteredInstanceCount;
        public bool IsAcyclic;
        public bool HasUniqueTypeIdentifiers;
        public bool HasValidDetailReferences;
        public bool AllStepsReachable;
        public readonly List<string> Errors = new();

        public bool IsValid => Errors.Count == 0;
    }

    /// <summary>
    /// Описывает граф типов деталей и порядок сборки.
    /// </summary>
    [CreateAssetMenu]
    public class AssemblyGraph : NodeGraph
    {
        private const int SpaceBetweenNode = 250;

        [SerializeField]
        [FormerlySerializedAs("pathToAssemblyTemplete")]
        private string pathToAssemblyTemplate;

        [SerializeField]
        private string pathToAssemblyData;

        [SerializeField]
        private string pathToAssemblyBase;

        [SerializeField]
        private string pathToDetails;

        [SerializeField]
        private string pathToConnectors;

        public string PathToDetails => pathToDetails;

        public string PathToAssemblyBase => pathToAssemblyBase;

        public string PathToAssemblyData => pathToAssemblyData;

        public string PathToConnectors => pathToConnectors;

        public string PathToAssemblyTemplate => pathToAssemblyTemplate;

        public void Initialize(
            string detailsPath,
            string assemblyBasePath,
            string assemblyDataPath,
            string connectorsPath,
            string assemblyTemplatePath = "")
        {
            pathToDetails = detailsPath;
            pathToAssemblyBase = assemblyBasePath;
            pathToAssemblyData = assemblyDataPath;
            pathToConnectors = connectorsPath;
            pathToAssemblyTemplate = assemblyTemplatePath;
        }

        public bool ContainsDetailInNodes(Detail detail)
        {
            return nodes.OfType<ConnectorTypeNode>().Any(node => node.CheckConnectedDetail(detail));
        }

        public bool IsAcyclic(out List<ConnectorTypeNode> cycle)
        {
            var states = new Dictionary<ConnectorTypeNode, int>();
            var stack = new List<ConnectorTypeNode>();

            foreach (var node in nodes.OfType<ConnectorTypeNode>())
            {
                if (FindCycle(node, states, stack, out cycle))
                    return false;
            }

            cycle = new List<ConnectorTypeNode>();
            return true;
        }

        /// <summary>
        /// Проверяет постусловия автоматической цепочки, которая строится по t типам, а не по n экземплярам.
        /// </summary>
        public AssemblyGraphValidationReport ValidateGeneratedChain(int expectedTypeCount, int expectedInstanceCount)
        {
            var connectorNodes = nodes.OfType<ConnectorTypeNode>().ToList();
            var typeIds = connectorNodes.Select(node => node.TypeId).ToList();
            var report = new AssemblyGraphValidationReport
            {
                ExpectedTypeCount = expectedTypeCount,
                ExpectedInstanceCount = expectedInstanceCount,
                NodeCount = connectorNodes.Count,
                EdgeCount = connectorNodes.Sum(node =>
                    node.GetDependentConnectors().Count + node.GetIndependentConnectors().Count),
                RegisteredInstanceCount = connectorNodes.Sum(node => node.CountDetail),
                HasUniqueTypeIdentifiers = typeIds.All(id => !string.IsNullOrEmpty(id)) &&
                                           typeIds.Distinct(StringComparer.Ordinal).Count() == typeIds.Count,
                HasValidDetailReferences = connectorNodes.All(node => node.DefaultConnectableDetail != null)
            };

            report.IsAcyclic = IsAcyclic(out var cycle);
            report.AllStepsReachable = AreAllStepsReachable(connectorNodes);

            if (report.NodeCount != expectedTypeCount)
                report.Errors.Add($"Expected {expectedTypeCount} type nodes, found {report.NodeCount}.");
            if (report.EdgeCount != Math.Max(0, expectedTypeCount - 1))
                report.Errors.Add($"Expected {Math.Max(0, expectedTypeCount - 1)} chain edges, found {report.EdgeCount}.");
            if (report.RegisteredInstanceCount != expectedInstanceCount)
                report.Errors.Add($"Expected {expectedInstanceCount} instances, graph registers {report.RegisteredInstanceCount}.");
            if (!report.HasUniqueTypeIdentifiers)
                report.Errors.Add("Type identifiers are empty or duplicated.");
            if (!report.HasValidDetailReferences)
                report.Errors.Add("One or more type nodes have no default Detail asset.");
            if (!report.IsAcyclic)
                report.Errors.Add("Cycle detected: " + string.Join(" -> ", cycle.Select(node => node.name)));
            if (!report.AllStepsReachable)
                report.Errors.Add("One or more assembly steps are not reachable from the first generated type.");

            return report;
        }

        public ConnectorTypeNode CreateConnectorType(string nodeName)
        {
            var node = AddNode<ConnectorTypeNode>();
            node.position = new Vector2(SpaceBetweenNode * (nodes.Count - 1), 0);
            node.name = nodeName;

            if (nodes.Count > 1 && nodes[nodes.Count - 2] is ConnectorTypeNode previous)
                previous.GetDependentPort().Connect(node.GetConnectedPort());

            return node;
        }

        public void UpdatePositionNode()
        {
            for (var index = 0; index < nodes.Count; index++)
                nodes[index].position = new Vector2(SpaceBetweenNode * index, 0);
        }

        public void Initialize(Dictionary<ConnectorTypeNode, List<DetailMarker>> detailsMarkerGroup)
        {
            var queueToRemove = nodes
                .Where(node => node is not ConnectorTypeNode connector || !detailsMarkerGroup.ContainsKey(connector))
                .ToList();

            foreach (var node in queueToRemove)
                RemoveNode(node);

            foreach (var pair in detailsMarkerGroup)
                pair.Key.CountDetail = pair.Value.Count;

            UpdatePositionNode();
        }

        public override Node AddNode(Type type)
        {
            return base.AddNode(type);
        }

        public override void RemoveNode(Node node)
        {
            base.RemoveNode(node);
        }

        public override void Clear()
        {
            nodes.Clear();
        }

        private static bool FindCycle(
            ConnectorTypeNode node,
            IDictionary<ConnectorTypeNode, int> states,
            IList<ConnectorTypeNode> stack,
            out List<ConnectorTypeNode> cycle)
        {
            if (states.TryGetValue(node, out var state))
            {
                if (state == 2)
                {
                    cycle = null;
                    return false;
                }

                var cycleStart = stack.IndexOf(node);
                cycle = stack.Skip(cycleStart).Concat(new[] { node }).ToList();
                return true;
            }

            states[node] = 1;
            stack.Add(node);

            foreach (var next in node.GetDependentConnectors().Concat(node.GetIndependentConnectors()))
            {
                if (FindCycle(next, states, stack, out cycle))
                    return true;
            }

            stack.RemoveAt(stack.Count - 1);
            states[node] = 2;
            cycle = null;
            return false;
        }

        private static bool AreAllStepsReachable(IReadOnlyList<ConnectorTypeNode> connectorNodes)
        {
            if (connectorNodes.Count == 0)
                return true;

            var visited = new HashSet<ConnectorTypeNode>();
            var queue = new Queue<ConnectorTypeNode>();
            queue.Enqueue(connectorNodes[0]);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (!visited.Add(current))
                    continue;

                foreach (var next in current.GetDependentConnectors().Concat(current.GetIndependentConnectors()))
                    queue.Enqueue(next);
            }

            return visited.Count == connectorNodes.Count;
        }
    }
}
