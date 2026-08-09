namespace DigitalTwinBuilder.Core.Errors.Drone
{
    /// <summary>
    /// Формирует сообщение об ошибке подключения мотора.
    /// </summary>
    public class MotorError : RotateZoneError
    {
        /// <summary>
        /// Возвращает текст ошибки для текущей проверки.
        /// </summary>
        public override string GetErrorMessage()
        {
            return "Ошибка установки двигателя номер ";
        }
    }
}







