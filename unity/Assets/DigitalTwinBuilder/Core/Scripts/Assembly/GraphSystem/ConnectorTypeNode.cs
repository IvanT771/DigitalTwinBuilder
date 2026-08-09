using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using System.Collections.Generic;
using UnityEngine;
using XNode;

namespace DigitalTwinBuilder.Core.Assembly.GraphSystem
{
    /// <summary>
    /// Представляет один тип детали в графе сборки.
    /// </summary>
    public class ConnectorTypeNode : Node
    {
        public enum DependentType
        {
            Dependent,
            Independent
        }

        [Output]
        public ConnectorTypeNode dependent;

        [Output]
        public ConnectorTypeNode independent;

        [Input(connectionType = ConnectionType.Override)]
        public ConnectorTypeNode connect;

        [SerializeField]
        private int countDetail;

        [SerializeField]
        private string typeId;

        [SerializeField]
        private Detail defaultConnectableDetail;

        [SerializeField]
        private List<Detail> connectableDetails = new();

        public int CountDetail
        {
            get => countDetail;
            set => countDetail = value;
        }

        public string TypeId => typeId;

        public Detail DefaultConnectableDetail => defaultConnectableDetail;

        public void Initialize(string stableTypeId, int instanceCount, Detail defaultDetail)
        {
            typeId = stableTypeId;
            countDetail = instanceCount;
            defaultConnectableDetail = defaultDetail;
            connectableDetails = new List<Detail>();
        }

        public DependentType GetDependentType()
        {
            foreach (var item in Inputs)
            {
                if (item.fieldName != nameof(connect) || !item.IsConnected)
                    continue;

                return item.GetConnection(0).fieldName == nameof(independent)
                    ? DependentType.Independent
                    : DependentType.Dependent;
            }

            return DependentType.Independent;
        }

        public Detail GetFirstConnectableDetail()
        {
            return defaultConnectableDetail;
        }

        public List<ConnectorTypeNode> GetDependentConnectors()
        {
            return GetOutputConnectors(nameof(dependent));
        }

        public List<ConnectorTypeNode> GetIndependentConnectors()
        {
            return GetOutputConnectors(nameof(independent));
        }

        public override object GetValue(NodePort port)
        {
            if (port.fieldName == nameof(connect))
                return GetInputValue(nameof(connect), connect);
            if (port.fieldName == nameof(dependent))
                return GetInputValue(nameof(dependent), dependent);
            if (port.fieldName == nameof(independent))
                return GetInputValue(nameof(independent), independent);

            return base.GetValue(port);
        }

        public List<ConnectorTypeNode> GetDependentConnected()
        {
            var result = new List<ConnectorTypeNode>();
            foreach (var item in Inputs)
            {
                if (item.fieldName != nameof(connect))
                    continue;

                foreach (var connection in item.GetConnections())
                {
                    if (connection.fieldName == nameof(dependent) && connection.node is ConnectorTypeNode nodeType)
                        result.Add(nodeType);
                }
            }

            return result;
        }

        public bool CheckConnectedDetail(Detail detail)
        {
            return detail != null && connectableDetails != null &&
                   (connectableDetails.Contains(detail) || detail == defaultConnectableDetail);
        }

        public NodePort GetConnectedPort()
        {
            return GetInputPort(nameof(connect));
        }

        public NodePort GetDependentPort()
        {
            return GetOutputPort(nameof(dependent));
        }

        public bool IsIndependent()
        {
            var port = GetInputPort(nameof(connect));
            if (port == null)
                return true;

            foreach (var connection in port.GetConnections())
            {
                if (connection.fieldName != nameof(independent))
                    return false;
            }

            return true;
        }

        private List<ConnectorTypeNode> GetOutputConnectors(string fieldName)
        {
            var result = new List<ConnectorTypeNode>();
            var port = GetOutputPort(fieldName);
            if (port == null)
                return result;

            foreach (var connection in port.GetConnections())
            {
                if (connection.node is ConnectorTypeNode nodeType)
                    result.Add(nodeType);
            }

            return result;
        }
    }
}
