using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace DigitalTwinBuilder.Extensions.WireVR.Wires
{
    /// <summary>
    /// Захватываемый конец провода WireVR, подключаемый к входу.
    /// </summary>
    public class WireOutput : UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable
    {   
        #region Fields

        [Header("Output Config")]
        [SerializeField]
        private bool isInitialConnected;

        [SerializeField]
        private GameObject  wireOutputModel;

        [SerializeField]
        private Mesh wireOutputMesh;

        private Transform _parent;

        private readonly System.Collections.Generic.Dictionary<Renderer, bool> _interactorRendererStates = new();

        #endregion

        #region Properties

        public bool IsConnected => isSelected && firstInteractorSelecting is WireInput;
        public bool CanConnect => WireOutputCaptureChecker.Instance.IsGrabbed(this) || isInitialConnected;

        public Mesh WireOutputMesh => wireOutputMesh;

        public Wire CurrentWire { get; set; }

        #endregion

        #region Life Cycle

        protected override void Awake()
        {
            base.Awake();
            _parent = transform.parent;
        }

        #endregion

        #region Public Methods
        /// <summary>
        /// Переключает конец провода в состояние промежуточного узла.
        /// </summary>
        public void ChangeToNode()
        {
            if (wireOutputModel == null)
                wireOutputModel = transform.GetChild(0).gameObject;
                
            wireOutputModel.SetActive(false);
        }

        #endregion

        #region Protected Methods

        protected override void OnSelectEntering(SelectEnterEventArgs selectEnterEventArgs)
        {
            base.OnSelectEntering(selectEnterEventArgs);

            SetDirectInteractorRenderersActive(selectEnterEventArgs.interactorObject, false);
        }
        
        protected override void OnSelectExiting(SelectExitEventArgs selectExitEventArgs)
        {
            base.OnSelectExiting(selectExitEventArgs);

            SetDirectInteractorRenderersActive(selectExitEventArgs.interactorObject, true);
        }

        protected override void OnSelectEntered(SelectEnterEventArgs selectEnterEventArgs)
        {
            base.OnSelectEntered(selectEnterEventArgs);

            transform.SetParent(_parent);
        }

        #endregion

        #region Private Methods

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







