using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Connector;
using DigitalTwinBuilder.Core.Utilities;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit;

namespace DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details
{
    /// <summary>
    /// Интерактивная деталь, которую пользователь может подключить к подходящему коннектору.
    /// </summary>
    [RequireComponent(typeof(SelectionHighlight))]
    [RequireComponent(typeof(BoxCollider))]
    public class ConnectableDetail : UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable, IConnection
    {
        #region Fields

        [SerializeField]
        private Detail typeDetail;

        private SelectionHighlight _highlight;

        private bool _isActiveDetail = true;
        private ConnectionStatus _status;

        #endregion

        #region Properties

        public SelectionHighlight Highlight => _highlight;

        public Detail TypeDetail => typeDetail;

        public bool IsConnectable { get; private set; }

        public ConnectionStatus Status
        {
            get { return _status; }
            private set
            {
                _status = value;
                OnChangeStatus?.Invoke(_status, this);
            }
        }

        #endregion

        #region Events

        [FormerlySerializedAs("OnChangeStatys")]
        public UnityEvent<ConnectionStatus, ConnectableDetail> OnChangeStatus;

        #endregion

        #region LifeCycle

        protected override void Awake()
        {
            base.Awake();
            _highlight = GetComponent<SelectionHighlight>();
            _highlight.enabled = false;
        }

        private void Start()
        {
            Status = isSelected ? ConnectionStatus.Connected : ConnectionStatus.Disconnected;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Инициализирует объект переданными зависимостями и данными.
        /// </summary>
        public void Initialize(Detail detail)
        {
            typeDetail = detail;

            GetComponent<BoxCollider>().isTrigger = false;
            GetComponent<Rigidbody>().isKinematic = true;
            throwOnDetach = false;

            Status = ConnectionStatus.Disconnected;
        }

        /// <summary>
        /// Проверяет, попадает ли ориентация attach-точки в допустимые углы детали.
        /// </summary>
        public virtual bool CheckAngleBetweenAttach(Transform attachTransform)
        {
            if (!typeDetail.IsCheckAngle)
                return true;

            if (typeDetail.UseQuaternionAngularDistance)
            {
                var quaternionDistance = Quaternion.Angle(transform.rotation, attachTransform.rotation);
                var quaternionResult = quaternionDistance <= typeDetail.QuaternionAngleTolerance;
                Debug.Log($"Quaternion angular distance = {quaternionDistance}, Result = {quaternionResult}");
                return quaternionResult;
            }

            bool result = true;
            float angleX = 0, angleY = 0, angleZ = 0;

            //Check X
            if (typeDetail.AngleCheckX.IsCheck)
            {
                var proect = Vector3.ProjectOnPlane(transform.forward, Vector3.right);
                var proect2 = Vector3.ProjectOnPlane(attachTransform.forward, Vector3.right);

                angleX = Vector3.Angle(proect, proect2);
                angleX = typeDetail.AngleCheckX.Mirror ? (angleX > 90 ? 180 - angleX : angleX) : angleX;
                result &= angleX < typeDetail.AngleCheckX.Error;
            }

            //Check Y
            if (typeDetail.AngleCheckY.IsCheck)
            {
                var proect = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                var proect2 = Vector3.ProjectOnPlane(attachTransform.forward, Vector3.up);

                angleY = Vector3.Angle(proect, proect2);
                angleY = typeDetail.AngleCheckY.Mirror ? (angleY > 90 ? 180 - angleY : angleY) : angleY;
                result &= angleY < typeDetail.AngleCheckY.Error;
            }

            //Check Z
            if (typeDetail.AngleCheckZ.IsCheck)
            {
                var proect = Vector3.ProjectOnPlane(transform.right, Vector3.forward);
                var proect2 = Vector3.ProjectOnPlane(attachTransform.right, Vector3.forward);

                angleZ = Vector3.Angle(proect, proect2);
                angleZ = typeDetail.AngleCheckZ.Mirror ? (angleZ > 90 ? 180 - angleZ : angleZ) : angleZ;
                result &= angleZ < typeDetail.AngleCheckZ.Error;
            }

            Debug.Log($"X = {angleX}, Y = {angleY}, Z = {angleZ}, Result = {result}");
            return result;
        }

        /// <summary>
        /// Включает или отключает возможность выбора детали пользователем.
        /// </summary>
        public void SetActive(bool isActive)
        {
            interactionLayers = isActive ? InteractionLayerMask.GetMask("Default")
                : InteractionLayerMask.GetMask("NotInteractable");

            _isActiveDetail = isActive;
        }

        #endregion

        #region Protected Methods

        protected override void OnHoverEntered(HoverEnterEventArgs args)
        {
            base.OnHoverEntered(args);

            // _highlight.enabled = _isActiveDetail;
        }

        protected override void OnHoverExited(HoverExitEventArgs args)
        {
            base.OnHoverExited(args);
            // _highlight.enabled = false;
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            StopAllCoroutines();
            IsConnectable = true;
            // _highlight.enabled = false;

            if (args.interactorObject.transform.TryGetComponent<IConnector>(out _))
                Status = ConnectionStatus.Connected;
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);

            if (isActiveAndEnabled)
            {
                StartCoroutine(SetConnectableWithDelay(false, 0.2f));
            }

            if (args.interactorObject.transform.TryGetComponent<IConnector>(out _))
            {
                Status = ConnectionStatus.Disconnected;
            }
        }

        #endregion

        #region Private Methods

        private IEnumerator SetConnectableWithDelay(bool isActive, float delay)
        {
            yield return new WaitForSeconds(delay);
            IsConnectable = isActive;
        }

        #endregion
    }
}
