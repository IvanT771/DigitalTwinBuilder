using DigitalTwinBuilder.Core.Assembly.Runtime.Utilities;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.Runtime
{
    /// <summary>
    /// Базовый каталог объектов сборки, доступных для выбора или поиска по типу.
    /// </summary>
    public abstract class Catalog : Singleton<Catalog>
    {
        #region Public Methods

        public abstract void Register<T>(T regrObjct) where T : Transform;

        public abstract void Unregister<T>(T unregObject) where T : Transform;

        #endregion
    }
}