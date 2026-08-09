using TMPro;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Errors.UI
{
    /// <summary>
    /// Хранит и отображает номер ошибки в циклическом UI-контейнере.
    /// </summary>
    public class CycleNumberContainer : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private TextMeshProUGUI m_TextMeshProUGUI;

        #endregion

        #region Properties

        public TextMeshProUGUI TextMeshPro => m_TextMeshProUGUI;

        #endregion
    }
}






