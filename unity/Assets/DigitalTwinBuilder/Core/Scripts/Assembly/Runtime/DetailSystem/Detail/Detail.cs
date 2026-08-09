using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details
{
    /// <summary>
    /// ScriptableObject с настройками типа детали и проверками ориентации при сборке.
    /// </summary>
    [CreateAssetMenu(fileName = "Detail", menuName = "DigitalTwinBuilder/Assembly/Detail")]
    public class Detail : ScriptableObject
    {
        [SerializeField]
        private string Name;

        [SerializeField]
        private bool isCheckAngle = true;

        [SerializeField]
        private bool useQuaternionAngularDistance = true;

        [SerializeField]
        [Range(0f, 180f)]
        private float quaternionAngleTolerance = 10f;

        [SerializeField]
        private AngleCheck angleCheckX;

        [SerializeField]
        private AngleCheck angleCheckY;

        [SerializeField]
        private AngleCheck angleCheckZ;

        public bool IsCheckAngle => isCheckAngle;

        public bool UseQuaternionAngularDistance => useQuaternionAngularDistance;

        public float QuaternionAngleTolerance => quaternionAngleTolerance;

        public AngleCheck AngleCheckX => angleCheckX;

        public AngleCheck AngleCheckY => angleCheckY;

        public AngleCheck AngleCheckZ => angleCheckZ;
    }
}
