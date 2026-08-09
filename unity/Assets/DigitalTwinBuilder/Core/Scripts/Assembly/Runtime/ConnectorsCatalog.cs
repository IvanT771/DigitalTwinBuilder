using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Connector;
using System.Collections.Generic;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.Runtime
{
    /// <summary>
    /// Каталог коннекторов, сгруппированных по типу детали.
    /// </summary>
    public class ConnectorsCatalog : Catalog
    {
        #region Fields

        private readonly Dictionary<ConnectorTypeNode, List<DetailConnector>> _connectorsGroup = new();

        #endregion

        #region Public Methods

        public override void Register<T>(T regrObjct)
        {
            if (regrObjct is not DetailConnector connector)
                return;

            if (!_connectorsGroup.ContainsKey(connector.ConnectorType))
                _connectorsGroup.Add(connector.ConnectorType, new());

            if (_connectorsGroup[connector.ConnectorType].Contains(connector))
            {
                Debug.LogError("Попытка повторной регистрации коннектора!");
                return;
            }

            _connectorsGroup[connector.ConnectorType].Add(connector);
        }

        public override void Unregister<T>(T unregObject)
        {
            if (unregObject is not DetailConnector connector)
                return;

            if (!_connectorsGroup.ContainsKey(connector.ConnectorType))
                return;

            if (!_connectorsGroup[connector.ConnectorType].Contains(connector))
                return;

            _connectorsGroup[connector.ConnectorType].Remove(connector);
        }
        #endregion
    }
}