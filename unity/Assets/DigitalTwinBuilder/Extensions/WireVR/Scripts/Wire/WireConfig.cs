using System;
using UnityEngine;

namespace DigitalTwinBuilder.Extensions.WireVR.Wires
{
    /// <summary>
    /// Хранит ссылки и параметры генерации интерактивного провода.
    /// </summary>
    [Serializable]
    public struct WireConfig
    {
        #region Fields

        [Header("Line Rendering")]
        public float density;

        public float lineWight;

        public Gradient wireGradient;

        [Header("Wire Part Spawn")]
        public WireOutput startWireOutput;

        public WireOutput endWireOutput;

        public WireRenderer currentWireRenderer;

        #endregion
    }
}






