using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Connector;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using DigitalTwinBuilder.Extensions.WireVR.DroneDetailsConnection.ConnectionErrorManagers;
using DigitalTwinBuilder.Extensions.WireVR.Wires;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;

namespace DigitalTwinBuilder.Core.Assembly.Runtime
{
    /// <summary>
    /// Управляет runtime-логикой сборки, доступностью коннекторов и прогрессом цифрового двойника.
    /// </summary>
    public class AssemblyBaseLogic : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private AssemblyGraph assemblyGraph;

        [SerializeField]
        private DetailsController detailsController;

        [SerializeField]
        private XRInteractionManager xrInteractionManager;

        private Dictionary<ConnectorTypeNode, DetailConnectorsGroup> _detailsGroup = new();
        private DetailConnector[] _connectors;
        private int _countConnectedConectors = 0;
        private float _progress;
        private bool _isIndependent = false;

        private List<InputManager> _wireInputs;
        private int _countWireConnection = 0;

        #endregion

        #region Properties

        public float Progress
        {
            get { return _progress; }
            set
            {
                _progress = Mathf.Clamp01(value);
                OnChangeAssemblyProgress?.Invoke(_progress);
            }
        }

        #endregion

        #region Events

        public UnityEvent<float> OnChangeAssemblyProgress;
        public UnityEvent<float> OnChangeConnectionProgress;

        #endregion

        #region LifeCycle

        private void Awake()
        {
            InitDetailConnectorsGroup();
            InitWireConnection();
            detailsController.Initialize(assemblyGraph);
        }

        #endregion

        #region Public Methods
        /// <summary>
        /// Разрешает взаимодействие со всеми зависимыми группами коннекторов.
        /// </summary>
        public void ResetAllDependent()
        {
            foreach (var detailGroup in _detailsGroup)
            {
                detailGroup.Value.SetActiveConnectorGroup(true);
            }

            _isIndependent = true;
        }
        /// <summary>
        /// Назначает runtime-логике граф сборки.
        /// </summary>
        public void SetAssemblyGraph(AssemblyGraph assemblyGraph)
        {
            this.assemblyGraph = assemblyGraph;
        }
        /// <summary>
        /// Включает или отключает проверку углов для всех коннекторов.
        /// </summary>
        public void SetAllCheckAngles(bool isActive)
        {
            foreach (var connector in _connectors)
            {
                connector.SetCheckAngles(isActive);
            }
        }
        /// <summary>
        /// Показывает или скрывает step-материал на всех коннекторах.
        /// </summary>
        public void SetAllShowHideSteMat(bool isShow)
        {
            foreach (var connector in _connectors)
            {

                connector.ShowHideStepMaterial(isShow);
            }
        }
        /// <summary>
        /// Запускает автоматическое пошаговое подключение деталей для проверки сборки.
        /// </summary>
        [ContextMenu("Auto build")]
        public void AutoBuild()
        {
            StartCoroutine(AutoBuildWaitt());
        }

        private IEnumerator AutoBuildWaitt()
        {
            foreach (var node in assemblyGraph.nodes)
            {
                foreach (var connector in _detailsGroup[node as ConnectorTypeNode].Connectors)
                {
                    var connectableDetail = detailsController
                        .GetDisconnectedDetail(connector.ConnectorType.GetFirstConnectableDetail());

                    if (connectableDetail != null)
                    {
                        connector.IsAutoBuild = true;
                        connector.SetActiveConnector(true);
                        xrInteractionManager.SelectEnter(connector, connectableDetail as UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable);
                        Debug.Log(connectableDetail.name);

                    }
                    else
                    {
                        Debug.Log("!!!!!!" + connector.ConnectorType);
                        continue;
                    }

                    yield return new WaitForSeconds(1);
                }
            }
        }

        #endregion

        #region Private Methods

        private void InitWireConnection()
        {
            var wires = FindObjectsByType<InputManager>(FindObjectsSortMode.None);
            _wireInputs = new List<InputManager>(wires.Length);

            foreach (var inputManager in wires)
            {
                if (inputManager != null)
                {
                    inputManager.WireInput.onChangeCurrentWireConnected += WireInput_onChangeCurrentWireConnected;
                    _wireInputs.Add(inputManager);
                }
            }

            Debug.Log("Wires count = " + _wireInputs.Count);
        }

        private void WireInput_onChangeCurrentWireConnected(WireInput arg1, Wire arg2, Detail arg3)
        {
            _countWireConnection += arg2 != null ? +1 : -1;
            _countWireConnection = Mathf.Clamp(_countWireConnection, 0, _wireInputs.Count);
            var prog = Mathf.Clamp01((float)_countWireConnection / (float)_wireInputs.Count);

            OnChangeConnectionProgress?.Invoke(prog);
        }

        private void InitDetailConnectorsGroup()
        {
            var allConnectors = FindObjectsByType<DetailConnector>(FindObjectsSortMode.None);
            List<DetailConnector> connectors = new List<DetailConnector>();

            foreach (var connector in allConnectors)
            {
                if (assemblyGraph.nodes.Contains(connector.ConnectorType))
                {
                    connectors.Add(connector);
                }
            }

            _connectors = connectors.ToArray();

            for (int i = 0; i < _connectors.Length; i++)
            {
                if (!assemblyGraph.nodes.Contains(_connectors[i].ConnectorType))
                {
                    Debug.LogError($"Connector type {_connectors[i].ConnectorType.name} not found in assembly graph!!!");
                    continue;
                }

                if (_detailsGroup.ContainsKey(_connectors[i].ConnectorType))
                {
                    _detailsGroup[_connectors[i].ConnectorType].AddDetail(_connectors[i]);
                }
                else
                {
                var detailGroup = new DetailConnectorsGroup(OnChangeDetailGroupStatus, _connectors[i].ConnectorType);
                    detailGroup.AddDetail(_connectors[i]);
                    _detailsGroup.Add(_connectors[i].ConnectorType, detailGroup);
                }

                _connectors[i].OnChangeStatus.AddListener(OnChangeConnectorStatus);
            }

            //По умолчанию запрещаем установку всех деталей
            foreach (var detailGroup in _detailsGroup)
            {
                detailGroup.Value.SetActiveConnectorGroup(false);
            }

            //Разрешаем установку независимых деталей
            foreach (var node in assemblyGraph.nodes)
            {
                if ((node as ConnectorTypeNode).IsIndependent())
                {
                    if (_detailsGroup.ContainsKey(node as ConnectorTypeNode))
                    {
                        _detailsGroup[node as ConnectorTypeNode].SetActiveConnectorGroup(true);
                    }
                }
            }

            //Активируем установку первой детали
            _detailsGroup[(assemblyGraph.nodes[0] as ConnectorTypeNode)].SetActiveConnectorGroup(true);
            _detailsGroup[(assemblyGraph.nodes[0] as ConnectorTypeNode)].SetActiveStepMaterial(true);
        }

        private void OnChangeConnectorStatus(ConnectionStatus status, DetailConnector connector)
        {
            _countConnectedConectors += status == ConnectionStatus.Connected ? 1 : -1;
            _countConnectedConectors = Mathf.Clamp(_countConnectedConectors, 0, _connectors.Length);

            Progress = _countConnectedConectors / (float)_connectors.Length;
        }

        private void OnChangeDetailGroupStatus(DetailConnectorsGroup.GroupStatus status, ConnectorTypeNode connectorType)
        {
            if (_isIndependent)
                return;

            //Разрешаем или запрещаем установку деталей, которые зависят от текущей детали
            foreach (var connector in connectorType.GetDependentConnectors())
            {
                if (_detailsGroup.ContainsKey(connector))
                {
                    _detailsGroup[connector].SetActiveConnectorGroup(status == DetailConnectorsGroup.GroupStatus.Ready);
                    _detailsGroup[connector].SetActiveStepMaterial(status == DetailConnectorsGroup.GroupStatus.Ready);
                }
            }

            //Запрещаем или разрешаем снятие детали от которой зависят другие детали
            foreach (var connected in connectorType.GetDependentConnected())
            {
                if (_detailsGroup.ContainsKey(connected))
                {
                    _detailsGroup[connected].SetActiveConnectorGroup(status == DetailConnectorsGroup.GroupStatus.Empty);
                    _detailsGroup[connected].SetActiveStepMaterial(status == DetailConnectorsGroup.GroupStatus.Empty);
                }
            }

            //Подсвечиваем независимые детали идущие за этим шагом
            foreach (var connected in connectorType.GetIndependentConnectors())
            {
                if (_detailsGroup.ContainsKey(connected))
                {
                    _detailsGroup[connected].SetActiveStepMaterial(true);
                }
            }
        }

        #endregion
    }
}
