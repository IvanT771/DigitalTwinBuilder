using UnityEngine;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using DigitalTwinBuilder.Core.CheckerUtilities;
using DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection;

namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection.ConnectionErrorManagers
{
    /// <summary>
    /// Проверяет подключения моторов к Pixhawk.
    /// </summary>
    public class PixhawkMotorsInputManager : InputManager
    {
        #region Fields

        [SerializeField]
        private ZoneDetection zoneDetection;

        #endregion

        #region Public Methods
        /// <summary>
        /// Проверяет наличие ошибки и возвращает текст сообщения при ее обнаружении.
        /// </summary>
        public override bool TryGetError(out string errorMessage)
        {
            if (input.CurrentWire  == null || !input.CurrentWire.IsConnected)
            {
                errorMessage = ErrorMessages.notConnectedErrorMessage;
                return true;
            }

            if (!(input.CurrentWire.Data is MotorsInputConfig))
            {
                errorMessage = ErrorMessages.invalidDetailErrorMessage;
                return true;
            }

            var inputConfig = (MotorsInputConfig)input.CurrentWire.Data;

            if (input.AllowDetail != inputConfig.detail)
            {
                errorMessage = ErrorMessages.invalidDetailErrorMessage;
                return true;
            }

            var inputZone = input.GetComponent<MotorControllerZone>().Zone;
            var motorControllerZone = zoneDetection.GetZoneFromPostion(inputConfig.transform.position);

            if (motorControllerZone != inputZone)
            {
                errorMessage = ErrorMessages.invalidInputErrorMessage
                 + $"(Во вход для зоны '{inputZone} был подключен контроллер мотора из зоны '{motorControllerZone}')";
                return true;
            }

            errorMessage = ErrorMessages.successMessage;
            return false;
        }

        #endregion
    }
}







