
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using DigitalTwinBuilder.Extensions.WireVR.Wires;
namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection
{
    /// <summary>
    /// Хранит соответствие типа входа MiniOSD и объекта подключения.
    /// </summary>
    public struct MiniOSDInputConfig
    {
        public Detail detail;

        public MinimOSDInputType minimOSDInputType;
    }
    /// <summary>
    /// Расширяет подключаемый объект WireVR типизированными входами MiniOSD.
    /// </summary>
    public class ConnectableObjectWithEnum : ConnectableObject
    {
        #region Protected Methods

        protected override void OnChangeConnected(WireInput wireInput, Wire wire, Detail detail)
        {
            if (wire != null)
            {
                MiniOSDInputConfig inputConfig = new MiniOSDInputConfig();

                inputConfig.detail = connectableDetail.TypeDetail;
                inputConfig.minimOSDInputType = wireInput.GetComponent<MinimOSDInputsEnum>().MinimOSDInputType;

                wire.Data = inputConfig;
            }
        }

        #endregion
    }
}







