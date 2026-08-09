using UnityEngine;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using DigitalTwinBuilder.Core.Errors;
using DigitalTwinBuilder.Extensions.WireVR.Wires;

namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection.ConnectionErrorManagers
{
    /// <summary>
    /// Базовый менеджер проверки ошибки для одного входа WireVR.
    /// </summary>
    public abstract class InputManager : Error
    {
        #region Fields

        [SerializeField]
        protected WireInput input;

        [SerializeField]
        protected ConnectableDetail connectableDetail;

        #endregion

        #region Properties

        public WireInput WireInput => input;

        public Detail CurrentDetail => connectableDetail.TypeDetail;

        #endregion

        #region Public Methods
        /// <summary>
        /// Проверяет наличие ошибки и возвращает текст сообщения при ее обнаружении.
        /// </summary>
        public override abstract bool TryGetError(out string errorMessage);

        #endregion
    }
}







