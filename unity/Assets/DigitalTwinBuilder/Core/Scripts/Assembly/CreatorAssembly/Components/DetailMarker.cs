using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Components
{
    /// <summary>
    /// Помечает допустимый экземпляр детали и хранит стабильный идентификатор и тип графа.
    /// </summary>
    public class DetailMarker : MonoBehaviour
    {
        [SerializeField]
        private bool isParentPart;

        [SerializeField]
        private ConnectorTypeNode connectorType;

        [SerializeField]
        private string partId;

        public bool IsParentPart => isParentPart;

        public ConnectorTypeNode ConnectorType => connectorType;

        public string PartId => partId;

        public void SetConnectorNode(ConnectorTypeNode value, string stablePartId = null)
        {
            connectorType = value;
            if (!string.IsNullOrEmpty(stablePartId))
                partId = stablePartId;
        }
    }
}
