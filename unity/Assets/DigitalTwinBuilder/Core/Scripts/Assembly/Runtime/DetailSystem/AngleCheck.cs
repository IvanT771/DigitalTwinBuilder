using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem
{
    /// <summary>
    /// Описывает допустимый диапазон углов для проверки ориентации детали.
    /// </summary>
    [System.Serializable]
    public struct AngleCheck
    {
        public bool IsCheck;

        [Range(0f, 180f)]
        public float Error;

        public bool Mirror;
    }
}