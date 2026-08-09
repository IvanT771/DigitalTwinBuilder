using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Components
{
    /// <summary>
    /// Хранит исходную модель-шаблон и граф, по которым редактор генерирует интерактивную сборку.
    /// </summary>
    public class TemplateAssemblyMarker : MonoBehaviour
    {
        #region Fields

        public AssemblyGraph AssemblyGraph;

        #endregion
    }
}