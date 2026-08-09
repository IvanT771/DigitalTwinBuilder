using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;

namespace DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Connector
{
    /// <summary>
    /// Задает контракт коннектора цифрового двойника.
    /// </summary>
    public interface IConnector
    {
        /// <summary>
        /// Хранит в себе тип самого конектера
        /// </summary>
        ConnectorTypeNode ConnectorType { get; }
        /// <summary>
        /// Хранит в себе деталь, которая была подключена к данному конектеру
        /// </summary>
        ConnectableDetail ConnectedDetail { get; }
    }
}