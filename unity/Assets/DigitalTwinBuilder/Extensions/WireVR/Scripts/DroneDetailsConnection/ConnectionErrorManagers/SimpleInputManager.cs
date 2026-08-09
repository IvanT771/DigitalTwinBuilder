using DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection;
namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection.ConnectionErrorManagers
{
    /// <summary>
    /// Проверяет наличие и корректность одного простого WireVR-подключения.
    /// </summary>
    public class SimpleInputManager : InputManager
    {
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

            errorMessage = ErrorMessages.successMessage;
            return false;
        }

        #endregion
    }
}







