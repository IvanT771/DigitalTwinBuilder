using UnityEngine;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using DigitalTwinBuilder.Extensions.WireVR.Wires;

namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection
{
    /// <summary>
    /// Хранит соответствие входа мотора, зоны и объекта подключения.
    /// </summary>
    public struct MotorsInputConfig
    {
        public Transform transform;

        public Detail detail;
    }
    /// <summary>
    /// Описывает WireVR-объект с набором входов моторов.
    /// </summary>
    public class MotorsConnectableObject : ConnectableObject
    {
        #region Protected Methods

        protected override void OnChangeConnected(WireInput wireInput, Wire wire, Detail detail)
        {
            if (wire != null && wire.Data == null)
            {
                MotorsInputConfig inputConfig = new MotorsInputConfig();

                inputConfig.transform = transform;
                inputConfig.detail = connectableDetail.TypeDetail;

                wire.Data = inputConfig;
            }
        }

        #endregion
    }
}







