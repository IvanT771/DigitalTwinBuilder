using UnityEngine;

namespace DigitalTwinBuilder.Core.CheckerUtilities
{
    /// <summary>
    /// Определяет сектор пространства относительно объекта для проверок ориентации и размещения.
    /// </summary>
    public class ZoneDetection : MonoBehaviour
    {
        #region NestedType
        /// <summary>
        /// Описывает доступные пространственные зоны вокруг объекта.
        /// </summary>
        public enum Zone
        {
            One,
            Two,
            Three,
            Four
        }

        #endregion

        #region Fields

        [SerializeField]
        private Transform attachZoneDetection;

        #endregion

        #region Properties

        public Transform AttachZoneDetection
        {
            get
            {
                if (attachZoneDetection == null)
                    attachZoneDetection = transform;

                return attachZoneDetection;
            }
        }

        #endregion

        #region Public Methods
        /// <summary>
        /// Определяет зону, в которой находится мировая позиция относительно объекта.
        /// </summary>
        public Zone GetZoneFromPostion(Vector3 worldPosition)
        {
            var dir = worldPosition - attachZoneDetection.position;
            var angle = Vector3.SignedAngle(dir, AttachZoneDetection.forward, Vector3.up);

            if (angle <= 0 && angle >= -90)
            {
                return Zone.One;
            }

            if (angle >= 90 && angle <= 180)
            {
                return Zone.Two;
            }

            if (angle >= 0 && angle <= 90)
            {
                return Zone.Three;
            }

            if (angle <= -90 && angle >= -180)
            {
                return Zone.Four;
            }

            return Zone.One;
        }

        #endregion

    }
}
