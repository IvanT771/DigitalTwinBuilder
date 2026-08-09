using UnityEngine;
using static DigitalTwinBuilder.Core.CheckerUtilities.ZoneDetection;
using DigitalTwinBuilder.Core.CheckerUtilities;

namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection
{
    /// <summary>
    /// Задает пространственную зону контроллера мотора для проверки подключения.
    /// </summary>
    public class MotorControllerZone : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private Zone zone;
        
        #endregion

        #region Properties

        public Zone Zone => zone;

        #endregion
    }
}







