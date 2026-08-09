using System.Collections.Generic;
using DigitalTwinBuilder.Extensions.WireVR.General;
using UnityEngine;

namespace DigitalTwinBuilder.Extensions.WireVR.Wires
{
    /// <summary>
    /// Проверяет, удерживается ли конец провода одной из XR-рук.
    /// </summary>
    public class WireOutputCaptureChecker : DigitalTwinBuilder.Core.Utilities.Singleton<WireOutputCaptureChecker>
    {
        #region Fields

        private List<HandObjectTracker> _handObjectTrackers = new List<HandObjectTracker>();

        #endregion

        #region Public Methods
        /// <summary>
        /// Проверяет, удерживается ли указанный конец провода XR-интерактором.
        /// </summary>
        public bool IsGrabbed(WireOutput wireOutput)
        {
            SetUpHandTrackers();

            foreach(var handObjectTracker in _handObjectTrackers)
                if (handObjectTracker.IsLastCapturedObject(wireOutput))
                {
                    return true;
                }

            return false;
        }

        #endregion

        #region Private Methods

        private void SetUpHandTrackers()
        {
            if (_handObjectTrackers.Count == 0)
            {
                foreach(var handObjectTracker in FindObjectsByType<HandObjectTracker>(FindObjectsSortMode.None))
                {
                    _handObjectTrackers.Add(handObjectTracker);
                }
            }
        }

        #endregion
    }
}








