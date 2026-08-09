using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using System.Collections.Generic;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem
{
    /// <summary>
    /// Отслеживает подключенные и свободные детали текущей сборки.
    /// </summary>
    public class DetailsController : MonoBehaviour
    {
        #region Fields

        private Dictionary<Detail, List<ConnectableDetail>> _disconnectedDetails = new();
        private Dictionary<Detail, List<ConnectableDetail>> _connectedDetails = new();

        #endregion

        #region Public Methods

        /// <summary>
        /// Инициализирует объект переданными зависимостями и данными.
        /// </summary>
        public void Initialize(AssemblyGraph assemblyGraph)
        {
            var allDetailsInWorld = FindObjectsByType<ConnectableDetail>(FindObjectsSortMode.None);
            foreach (var detail in allDetailsInWorld)
            {
                if (assemblyGraph.ContainsDetailInNodes(detail.TypeDetail))
                {
                    AddDetail(detail);
                }
            }
        }

        /// <summary>
        /// Возвращает свободную деталь указанного типа.
        /// </summary>
        public ConnectableDetail GetDisconnectedDetail(Detail typeDetail)
        {
            if (_disconnectedDetails.ContainsKey(typeDetail))
            {
                var connectableDetails = _disconnectedDetails[typeDetail];

                if (connectableDetails.Count > 0)
                {
                    var connectableDetail = connectableDetails[connectableDetails.Count - 1];
                    _disconnectedDetails[typeDetail].Remove(connectableDetail);
                    return connectableDetail;
                }

                return null;
            }
            else
            {
                return null;
            }
        }

        #endregion

        #region Private Methods

        private void AddDetail(ConnectableDetail connectableDetail)
        {
            if (connectableDetail.Status == ConnectionStatus.Connected)
            {
                AddDetailInDictionary(connectableDetail, _connectedDetails);
            }
            else if (connectableDetail.Status == ConnectionStatus.Disconnected)
            {
                AddDetailInDictionary(connectableDetail, _disconnectedDetails);
            }

            connectableDetail.OnChangeStatus.AddListener(OnChangeDetailStatus);
        }

        private void OnChangeDetailStatus(ConnectionStatus status, ConnectableDetail connectableDetail)
        {
            if (connectableDetail.Status == ConnectionStatus.Connected)
            {
                if (_disconnectedDetails.ContainsKey(connectableDetail.TypeDetail))
                    _disconnectedDetails[connectableDetail.TypeDetail].Remove(connectableDetail);

                AddDetailInDictionary(connectableDetail, _connectedDetails);
            }
            else if (connectableDetail.Status == ConnectionStatus.Disconnected)
            {
                if (_connectedDetails.ContainsKey(connectableDetail.TypeDetail))
                    _connectedDetails[connectableDetail.TypeDetail].Remove(connectableDetail);

                AddDetailInDictionary(connectableDetail, _disconnectedDetails);
            }
        }

        private void AddDetailInDictionary(ConnectableDetail connectableDetail,
            Dictionary<Detail, List<ConnectableDetail>> dictionary)
        {
            if (!dictionary.ContainsKey(connectableDetail.TypeDetail))
            {
                dictionary.Add(connectableDetail.TypeDetail, new());
            }

            dictionary[connectableDetail.TypeDetail].Add(connectableDetail);
        }

        #endregion
    }
}
