using System.Collections.Generic;
using UnityEngine;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection;

namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection.ConnectionErrorManagers
{
    /// <summary>
    /// Проверяет телеметрическое подключение MiniOSD.
    /// </summary>
    public class MiniOSDTelemInputManager : InputManager
    {
        #region Fields

        [SerializeField]
        private List<Detail> forbiddenDetailsForCameraOrTBSInputs;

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

            if (!(input.CurrentWire.Data is MiniOSDInputConfig))
            {
                errorMessage = ErrorMessages.invalidDetailErrorMessage;
                return true;
            }

            var inputConfig = (MiniOSDInputConfig)input.CurrentWire.Data;

            if (forbiddenDetailsForCameraOrTBSInputs.Contains(inputConfig.detail))
            {
                errorMessage = ErrorMessages.invalidDetailErrorMessage;
                return true;
            }
           
            errorMessage = ErrorMessages.successMessage;
            return false;
        }

        #endregion
    }
    }







