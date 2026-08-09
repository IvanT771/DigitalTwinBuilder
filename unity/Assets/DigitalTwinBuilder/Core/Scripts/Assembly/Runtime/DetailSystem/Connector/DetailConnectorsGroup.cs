using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Connector
{
    /// <summary>
    /// Группирует коннекторы одного типа и сообщает агрегированное состояние.
    /// </summary>
    public class DetailConnectorsGroup
    {
        public enum GroupStatus
        {
            Ready,
            AssemblyProcess,
            Empty
        }

        private readonly Action<GroupStatus, ConnectorTypeNode> _onChangeStatus;
        private readonly List<DetailConnector> _allConnectors = new();
        private int _countConnected;
        private readonly bool _isSingleType;

        public ConnectorTypeNode ConnectorType { get; }

        public List<DetailConnector> Connectors => _allConnectors;

        public DetailConnectorsGroup(
            Action<GroupStatus, ConnectorTypeNode> onChangeStatus,
            ConnectorTypeNode typeNode,
            bool isSingleType = true)
        {
            _onChangeStatus = onChangeStatus;
            ConnectorType = typeNode;
            _isSingleType = isSingleType;
        }

        public void SetActiveConnectorGroup(bool isActive)
        {
            foreach (var connector in _allConnectors)
                connector.SetActiveConnector(isActive);
        }

        public void SetActiveStepMaterial(bool isActive)
        {
            foreach (var connector in _allConnectors)
                connector.SetActiveStepMaterial(isActive);
        }

        public void AddDetail(DetailConnector connector)
        {
            if (_isSingleType && connector.ConnectorType != ConnectorType)
            {
                Debug.LogError("Connector does not belong to this connector type group.");
                return;
            }

            _allConnectors.Add(connector);
            connector.OnChangeStatus.AddListener(ConnectorOnChangeStatus);
        }

        private void ConnectorOnChangeStatus(ConnectionStatus status, DetailConnector detailConnector)
        {
            _countConnected += status == ConnectionStatus.Connected ? 1 : -1;
            _countConnected = Mathf.Clamp(_countConnected, 0, _allConnectors.Count);

            if (_allConnectors.Count == _countConnected)
                _onChangeStatus?.Invoke(GroupStatus.Ready, ConnectorType);
            else if (_countConnected > 0)
                _onChangeStatus?.Invoke(GroupStatus.AssemblyProcess, ConnectorType);
            else
                _onChangeStatus?.Invoke(GroupStatus.Empty, ConnectorType);
        }
    }
}
