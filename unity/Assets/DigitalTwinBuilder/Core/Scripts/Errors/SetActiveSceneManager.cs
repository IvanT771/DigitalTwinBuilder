using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DigitalTwinBuilder.Core.Errors
{
    /// <summary>
    /// Активирует сцену по имени после ее загрузки.
    /// </summary>
    public class SetActiveSceneManager : MonoBehaviour
    {
        private void Start()
        {
            SceneManager.SetActiveScene(gameObject.scene);
        }
    }


}




