using UnityEngine;

namespace DigitalTwinBuilder.Core.Errors
{
    /// <summary>
    /// Базовый компонент проверки ошибки сборки и точки привязки сообщения.
    /// </summary>
    public abstract class Error : MonoBehaviour
    {
        [SerializeField]
        private Transform offset;

        public Transform Offset
        {
            get
            {
                if (offset == null)
                    return transform;

                return offset;
            }
        }
        /// <summary>
        /// Проверяет наличие ошибки и возвращает текст сообщения при ее обнаружении.
        /// </summary>
        public abstract bool TryGetError(out string errorMessage);
    }
}








