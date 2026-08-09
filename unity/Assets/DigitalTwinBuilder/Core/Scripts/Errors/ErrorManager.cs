using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using DigitalTwinBuilder.Core.Errors.UI;

namespace DigitalTwinBuilder.Core.Errors
{
    /// <summary>
    /// Запускает проверки ошибок сборки и передает результаты в UI и world-space метки.
    /// </summary>
    public class ErrorManager : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private ShowAssemblyInformatioBar informatioBar;

        [SerializeField]
        private ErrorMessageBox messageErrorBox;

        [SerializeField]
        [FormerlySerializedAs("lableWorldErrorBoxPrefab")]
        private ErrorLabelBox labelWorldErrorBoxPrefab;

        private Error[] errors;

        List<GameObject> controlErrors = new List<GameObject>();

        #endregion

        #region LifeCycle

        private void Awake()
        {
            errors = FindObjectsByType<Error>(FindObjectsSortMode.None);
        }

        #endregion

        #region Public Methods
        /// <summary>
        /// Запускает все проверки ошибок и обновляет отображение результатов.
        /// </summary>
        public void CheckErrors()
        {
            var countErrors = 0;
            List<ErrorSruct> errorsMessage = new List<ErrorSruct>(errors.Length);

            Dictionary<Transform, List<ErrorSruct>> erorrsWorldLabel = new();

            foreach( GameObject objToDelete in controlErrors)
            {
                Destroy(objToDelete);
            }

            controlErrors.Clear();

            foreach (Error error in errors)
            {
                string messsageError;

                if (error.TryGetError(out messsageError))
                {
                    countErrors++;
                    var errorStruct = new ErrorSruct { Message = messsageError, ErrorCode = countErrors };
                    errorsMessage.Add(errorStruct);

                    if (!erorrsWorldLabel.ContainsKey(error.Offset))
                    {
                        erorrsWorldLabel.Add(error.Offset, new());
                    }

                    erorrsWorldLabel[error.Offset].Add(errorStruct);
                }
            }

            var generalMessage = countErrors == 0 ? $"Допущено ошибок {countErrors} из {errors.Length}. \n " +
                $"Поздравляю, сборка успешно завершена !" : $"Допущено ошибок {countErrors} из {errors.Length}. \n " +
                $"В процентном соотношении: {((countErrors / (float)errors.Length) * 100).ToString("f0")} % \n" +
                "Были допущены следующие ошибки:";

            ShowWorldErrorLabel(erorrsWorldLabel);
            informatioBar.ShowMessageErrors();
            messageErrorBox.ShowErrors(generalMessage, errorsMessage);
        }

        private void ShowWorldErrorLabel(Dictionary<Transform, List<ErrorSruct>> erorrsWorldLabel)
        {
            foreach (var errorsInLabel in erorrsWorldLabel)
            {
                var worldErrorLabel = Instantiate(labelWorldErrorBoxPrefab, Vector3.zero, Quaternion.identity);
                worldErrorLabel.ShowLabel(errorsInLabel.Key.position, errorsInLabel.Value);
                controlErrors.Add(worldErrorLabel.gameObject);
            }
        }

        #endregion
    }
}







