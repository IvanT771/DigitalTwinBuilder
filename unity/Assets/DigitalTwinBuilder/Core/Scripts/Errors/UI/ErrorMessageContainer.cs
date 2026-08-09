using TMPro;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Errors.UI
{
    /// <summary>
    /// Заполняет одну строку UI сообщением и номером ошибки.
    /// </summary>
    public class ErrorMessageContainer : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private CycleNumberContainer numberContainer;

        [SerializeField]
        private TextMeshProUGUI errorMessageText;

        #endregion

        #region Public Methods
        /// <summary>
        /// Заполняет UI-контейнер номером и текстом ошибки.
        /// </summary>
        public void SetErrorMessage(int errorIndex, string errorMessage)
        {
            numberContainer.TextMeshPro.text = errorIndex.ToString();
            errorMessageText.text = errorMessage;
        }

        #endregion
    }
}







