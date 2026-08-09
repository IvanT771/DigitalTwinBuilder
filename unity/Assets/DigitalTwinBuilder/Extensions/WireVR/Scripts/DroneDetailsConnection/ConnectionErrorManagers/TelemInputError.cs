using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection;
using DigitalTwinBuilder.Extensions.WireVR.Wires;

namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection.ConnectionErrorManagers
{
    /// <summary>
    /// Проверяет парное телеметрическое подключение WireVR.
    /// </summary>
    public class TelemInputError : InputManager
    {
        [SerializeField]
        protected WireInput input2;


        #region Public Methods
        /// <summary>
        /// Проверяет наличие ошибки и возвращает текст сообщения при ее обнаружении.
        /// </summary>
        public override bool TryGetError(out string errorMessage)
        {

            if (input.CurrentWire == null || !input.CurrentWire.IsConnected)
            {
                if (input2.CurrentWire == null || !input2.CurrentWire.IsConnected)
                {
                    errorMessage = ErrorMessages.notConnectedErrorMessage;
                    return true;
                } else { input = input2; }
            }

            if (!(input.CurrentWire.Data is MiniOSDInputConfig))
            {
                errorMessage = ErrorMessages.invalidDetailErrorMessage;
                return true;
            }

            var inputConfig = (MiniOSDInputConfig)input.CurrentWire.Data;

            if (input.AllowDetail != inputConfig.detail)
            {
                errorMessage = ErrorMessages.invalidDetailErrorMessage;
                return true;
            }

            if (input.GetComponent<MinimOSDInputsEnum>().MinimOSDInputType != inputConfig.minimOSDInputType)
            {
                errorMessage = ErrorMessages.invalidInputErrorMessage;
                return true;
            }

            errorMessage = ErrorMessages.successMessage;
            return false;
        }

        #endregion
    }
}








