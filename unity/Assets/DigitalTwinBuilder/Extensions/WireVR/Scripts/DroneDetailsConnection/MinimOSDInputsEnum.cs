using UnityEngine;

namespace DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection
{
    /// <summary>
    /// Описывает типы входов MiniOSD для проверки проводов.
    /// </summary>
    public enum MinimOSDInputType
    {
        TelemInput,
        CameraOrTBSInput
    }
    /// <summary>
    /// Хранит список доступных типов входов MiniOSD.
    /// </summary>
    public class MinimOSDInputsEnum : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private MinimOSDInputType minimOSDInputType;

        #endregion

        #region Properties

        public MinimOSDInputType MinimOSDInputType => minimOSDInputType;

        #endregion
    }
}







