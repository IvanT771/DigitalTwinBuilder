using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Connector;

namespace DigitalTwinBuilder.Extensions.RotatorGrab
{
    /// <summary>
    /// Включает или отключает Rotator в зависимости от состояния группы коннекторов.
    /// </summary>
    public class RotatorActivation : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private List<DetailConnector> connectors;

        #endregion

        #region Events

        public UnityEvent<bool> OnChangeActive;

        #endregion

        #region LifeCycle

        private void Start()
        {
            var connectorGroup = new DetailConnectorsGroup(OnChangeGroupStatus, null, false);

            foreach (var connector in connectors)
            {
                connectorGroup.AddDetail(connector);
            }

            OnChangeActive?.Invoke(false);
        }

        #endregion

        #region Private Methods

        private void OnChangeGroupStatus(DetailConnectorsGroup.GroupStatus status, ConnectorTypeNode arg2)
        {
            OnChangeActive?.Invoke(status == DetailConnectorsGroup.GroupStatus.Ready);
        }

        #endregion
    }
}






