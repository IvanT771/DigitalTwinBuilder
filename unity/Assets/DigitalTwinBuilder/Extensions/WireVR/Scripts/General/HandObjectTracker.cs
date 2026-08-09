using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;

namespace DigitalTwinBuilder.Extensions.WireVR.General
{
    /// <summary>
    /// Отслеживает последний объект, захваченный XR-рукой.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor))]
    public class HandObjectTracker : MonoBehaviour
    {
        #region Fields

        private UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor _interactor;

        private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable _lastCapturedObject;

        #endregion

        #region Life Cycle

        private void Awake()
        {
            _interactor = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor>();
        }

        private void OnEnable()
        {
            _interactor.selectEntered.AddListener(OnSelectEntered);
            _interactor.hoverEntered.AddListener(OnHoverEnter);
            _interactor.hoverExited.AddListener(OnHoverExited);
        }


        private void OnDisable()
        {
            _interactor.selectEntered.RemoveListener(OnSelectEntered);
            _interactor.hoverEntered.RemoveListener(OnHoverEnter);
            _interactor.hoverExited.RemoveListener(OnHoverExited);
        }

        #endregion

        #region Public Methods
        /// <summary>
        /// Проверяет, был ли указанный объект последним захваченным рукой.
        /// </summary>
        public bool IsLastCapturedObject(UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grabInteractable)
        {
            return _lastCapturedObject == grabInteractable;
        }

        #endregion

        #region Private Methods

        private void OnHoverEnter(HoverEnterEventArgs arg0)
        {
            if (arg0.interactableObject is ConnectableDetail detail)
            {
                if (detail.isSelected)
                    return;

                detail.Highlight.enabled = true;
            }
        }

        private void OnHoverExited(HoverExitEventArgs arg0)
        {
            if (arg0.interactableObject is ConnectableDetail detail)
            {
                detail.Highlight.enabled = false;
            }
        }

        private void OnSelectEntered(SelectEnterEventArgs selectEnterEventArgs)
        {
            if (selectEnterEventArgs.interactableObject is UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable)
                _lastCapturedObject = (UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable)selectEnterEventArgs.interactableObject;

            if (selectEnterEventArgs.interactableObject is ConnectableDetail detail)
            {
                detail.Highlight.enabled = false;
            }
        }

        #endregion
    }
}









