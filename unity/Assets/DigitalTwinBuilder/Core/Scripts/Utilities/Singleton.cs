using UnityEngine;

namespace DigitalTwinBuilder.Core.Utilities
{
    /// <summary>
    /// Базовая реализация singleton-паттерна для компонентов Unity.
    /// </summary>
    public class Singleton<T> : MonoBehaviour where T: MonoBehaviour
    {
        #region Fields

        private static T _instance;

        #endregion

        #region Properties

        public static T Instance
        {
            get
            {
                if (_instance == null)
                {
                        _instance = FindFirstObjectByType<T>();
                }
                return _instance;
            }
        }

        #endregion
    }
}







