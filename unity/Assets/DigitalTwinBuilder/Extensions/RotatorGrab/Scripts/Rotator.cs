using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;

namespace DigitalTwinBuilder.Extensions.RotatorGrab
{
    /// <summary>
    /// Модуль расширения для пошагового вращения детали рукой XR-интерактора.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable))]
    public class Rotator : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private Transform rotatorOffset;

        [Header("Параметры")]
        [SerializeField]
        private int snapRotationAmount = 2;

        [SerializeField]
        private float angleTolerance = 1;

        [SerializeField]
        private bool isStartRandomRotate = true;

        private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable _grabInteractor;
        private UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor _interactor;

        private readonly System.Collections.Generic.Dictionary<Renderer, bool> _interactorRendererStates = new();

        private float _startAngle;

        private bool _requiresStartAngle = true;
        private bool _shouldGetHandRotation = false;

        #endregion

        #region Properties

        public UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable GrabInteractor
        {
            get
            {
                if (_grabInteractor == null)
                    _grabInteractor = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();

                return _grabInteractor;
            }
        }

        #endregion

        #region Events

        public UnityEvent<float> OnUpdateAngles;
        public UnityEvent OnStartRotation;
        public UnityEvent OnStopRotation;

        #endregion

        #region LifeCycle

        private void OnEnable()
        {
            GrabInteractor.selectEntered.AddListener(OnSelectEntered);
            GrabInteractor.selectExited.AddListener(OnSelectExited);
        }

        private void OnDisable()
        {
            GrabInteractor.selectEntered.RemoveListener(OnSelectEntered);
            GrabInteractor.selectExited.RemoveListener(OnSelectExited);
        }

        private void Start()
        {
            if (isStartRandomRotate)
            {
                SetAngleZTargetObject(UnityEngine.Random.Range(0, 360));
            }
        }

        private void Update()
        {
            if (_shouldGetHandRotation)
            {
                var currentAngle = GetInteractorRotation();
                GetRotationDistance(currentAngle);
            }
        }

        #endregion

        #region Public Methods
        /// <summary>
        /// Возвращает текущий угол вращения активного XR-интерактора.
        /// </summary>
        public float GetInteractorRotation() => _interactor.transform.eulerAngles.z;
        /// <summary>
        /// Возвращает текущий локальный Euler-угол вращаемого объекта.
        /// </summary>
        public Vector3 GetCurrentEulerAngle() => rotatorOffset.localEulerAngles;

        #endregion

        #region Private Methods

        private float ConvertAngle(float currentAngle, float startAngle)
        {
            return (360f - currentAngle) + startAngle;
        }

        private void OnSelectEntered(SelectEnterEventArgs selectArgs)
        {
            _interactor = selectArgs.interactorObject;

            SetDirectInteractorRenderersActive(_interactor, false);

            _shouldGetHandRotation = true;
            _startAngle = 0f;

            OnStartRotation?.Invoke();
        }

        private void OnSelectExited(SelectExitEventArgs selectArgs)
        {
            SetDirectInteractorRenderersActive(selectArgs.interactorObject, true);

            _shouldGetHandRotation = false;
            _requiresStartAngle = true;
            OnStopRotation?.Invoke();
        }

        private void GetRotationDistance(float currentAngle)
        {
            if (_startAngle == currentAngle)
                return;

            var angleDifference = Mathf.Abs(_startAngle - currentAngle);

            if (angleDifference <= angleTolerance)
                return;

            if (_requiresStartAngle)
            {
                _requiresStartAngle = false;
                _startAngle = currentAngle;
                return;
            }

            if (angleDifference > 270f)
            {
                if (ConvertAngle(currentAngle, _startAngle) < angleTolerance)
                    return;
            }

            if (_startAngle < currentAngle)
            {
                RotateControlClockwise();
            }
            else
            {
                RotateClockwise();
            }

            _startAngle = currentAngle;
        }

        private void SetAngleZTargetObject(float angleZ)
        {
            rotatorOffset.localEulerAngles = new Vector3(rotatorOffset.localEulerAngles.x,
                rotatorOffset.localEulerAngles.y, angleZ);

            OnUpdateAngles?.Invoke(angleZ);
        }

        private void RotateClockwise()
        {
            var newAngleZ = rotatorOffset.localEulerAngles.z - snapRotationAmount;
            SetAngleZTargetObject(newAngleZ);
        }

        private void RotateControlClockwise()
        {
            var newAngleZ = rotatorOffset.localEulerAngles.z + snapRotationAmount;
            SetAngleZTargetObject(newAngleZ);
        }

        private void SetDirectInteractorRenderersActive(
            UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor interactor,
            bool isActive)
        {
            if (interactor is not UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor directInteractor)
                return;

            if (!isActive)
            {
                _interactorRendererStates.Clear();

                foreach (var interactorRenderer in directInteractor.GetComponentsInChildren<Renderer>(true))
                {
                    if (interactorRenderer.transform.IsChildOf(transform))
                        continue;

                    _interactorRendererStates[interactorRenderer] = interactorRenderer.enabled;
                    interactorRenderer.enabled = false;
                }

                return;
            }

            foreach (var rendererState in _interactorRendererStates)
            {
                if (rendererState.Key != null)
                    rendererState.Key.enabled = rendererState.Value;
            }

            _interactorRendererStates.Clear();
        }

        #endregion
    }
}









