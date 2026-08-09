using UnityEngine;
using DigitalTwinBuilder.Core.CheckerUtilities;
using DigitalTwinBuilder.Core.Errors;

namespace DigitalTwinBuilder.Core.Errors.Drone
{
    /// <summary>
    /// Проверяет корректность зоны и направления вращения детали.
    /// </summary>
    public class RotateZoneError : Error
    {
        #region Filds

        [SerializeField]
        private RotateType rotateType;

        private ZoneDetection _zoneDetection;

        #endregion

        #region LifeCycle

        private void Awake()
        {
                _zoneDetection = FindFirstObjectByType<ZoneDetection>();

            if (_zoneDetection == null)
            {
                Debug.LogError("Zone detection not found!");
            }
        }

        #endregion

        #region Public Methods
        /// <summary>
        /// Проверяет наличие ошибки и возвращает текст сообщения при ее обнаружении.
        /// </summary>
        public override bool TryGetError(out string errorMessage)
        {
            errorMessage = "";

            var currentZone = _zoneDetection.GetZoneFromPostion(transform.position);
            var relationZoneCW = (currentZone == ZoneDetection.Zone.Three || currentZone == ZoneDetection.Zone.Four);

            if (relationZoneCW)
            {
                if (rotateType == RotateType.CW)
                    return false;
            }
            else
            {
                if (rotateType == RotateType.CCW)
                    return false;
            }

            errorMessage = GetErrorMessage() + currentZone.ToString();
            return true;
        }
        /// <summary>
        /// Возвращает текст ошибки для текущей проверки.
        /// </summary>
        public virtual string GetErrorMessage()
        {
            return "Ошибка установки детали в зоне номер ";
        }

        #endregion
    }
}







