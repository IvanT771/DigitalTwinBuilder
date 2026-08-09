namespace DigitalTwinBuilder.Core.Errors.Drone
{
    /// <summary>
    /// Формирует сообщение об ошибке установки пропеллера.
    /// </summary>
    public class PropellerError : RotateZoneError
    {
        /// <summary>
        /// Возвращает текст ошибки для текущей проверки.
        /// </summary>
        public override string GetErrorMessage()
        {
            return "Ошибка установки пропеллера номер ";
        }
    }
}







