using UnityEngine;

namespace DigitalTwinBuilder.Core.Utilities
{
    /// <summary>
    /// Содержит вспомогательные методы для работы с LayerMask.
    /// </summary>
    public static class LayerUtils
    {
        #region Public Methods
        /// <summary>
        /// Проверяет, входит ли слой в указанную маску.
        /// </summary>
        public static bool IsLayerInMask(LayerMask mask, int layer)
        {
            return (mask & (1 << layer)) != 0;
        }

        #endregion
    }
}








