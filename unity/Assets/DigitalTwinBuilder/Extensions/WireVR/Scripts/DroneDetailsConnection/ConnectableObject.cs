using System.Collections.Generic;
using UnityEngine;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using DigitalTwinBuilder.Extensions.WireVR.Wires;

namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection
{
    /// <summary>
    /// Описывает объект WireVR, который может принимать или отдавать данные подключения.
    /// </summary>
    public class ConnectableObject : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        protected List<WireInput> inputs;

        [SerializeField]
        protected ConnectableDetail connectableDetail;

        #endregion

        #region Life Cycle

        private void OnEnable()
        {
            foreach (var input in inputs)
                input.onChangeCurrentWireConnected += OnChangeConnected;
        }

        private void OnDisable()
        {
            foreach (var input in inputs)
                input.onChangeCurrentWireConnected -= OnChangeConnected;
        }

        #endregion

        #region Protected Methods

        protected virtual void OnChangeConnected(WireInput wireInput, Wire wire, Detail detail)
        {
            if (wire != null && wire.Data == null)
                wire.Data = connectableDetail.TypeDetail;
        }

        #endregion
    }
}






