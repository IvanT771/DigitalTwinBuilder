namespace DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem
{
    /// <summary>
    /// Задает общий контракт объекта, имеющего состояние подключения.
    /// </summary>
    public interface IConnection
    {
        public ConnectionStatus Status { get; }
    }
}
