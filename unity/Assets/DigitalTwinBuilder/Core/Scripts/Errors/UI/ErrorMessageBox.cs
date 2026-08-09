using System.Collections.Generic;
using TMPro;
using UnityEngine;
using DigitalTwinBuilder.Core.Errors;

namespace DigitalTwinBuilder.Core.Errors.UI
{
    /// <summary>
    /// Отображает список найденных ошибок сборки в UI.
    /// </summary>
    public class ErrorMessageBox : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private ErrorMessageContainer messageContainerPrefab;

        [SerializeField]
        private Transform errorScrollContent;

        [SerializeField]
        private TextMeshProUGUI generalMessageText;

        #endregion

        #region LifeCycle

        private void Awake()
        {
            CleareErrors();
        }

        #endregion

        #region Public Methods
        /// <summary>
        /// Заполняет UI списком ошибок и общим сообщением.
        /// </summary>
        public void ShowErrors(string generalMessage, List<ErrorSruct> errors)
        {
            CleareErrors();

            generalMessageText.text = generalMessage;

            foreach (var error in errors)
            {
                var errorContainer = Instantiate(messageContainerPrefab, errorScrollContent);
                errorContainer.SetErrorMessage(error.ErrorCode, error.Message);
            }
        }

        #endregion

        #region Private Methods

        private void CleareErrors()
        {
            for (int i = 0; i < errorScrollContent.childCount; i++)
            {
                Destroy(errorScrollContent.GetChild(i).gameObject);
            }
        }

        #endregion
    }
}







