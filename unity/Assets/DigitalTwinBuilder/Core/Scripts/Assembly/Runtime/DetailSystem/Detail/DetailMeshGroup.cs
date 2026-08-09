using System.Collections.Generic;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details
{
    /// <summary>
    /// Группирует меши, которые должны стать одной логической деталью.
    /// </summary>
    [System.Serializable]
    public struct DetailMeshGroup
    {
        public List<MeshFilter> meshRenderers;

        /// <summary>
        /// Выполняет публичную операцию DetailMeshGroup для этого компонента.
        /// </summary>
        public DetailMeshGroup(MeshFilter firstMeshFilter)
        {
            meshRenderers = new List<MeshFilter>();
            meshRenderers.Add(firstMeshFilter);
        }
    }
}