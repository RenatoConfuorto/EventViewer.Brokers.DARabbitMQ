using System;

using EventViewer.Contract.Models;

namespace EventViewer.Views.DARabbitMQ.Entities
{
    public class DARabbitMQMessageConfiguration : WPF_Core.Entities.NotifyerPropertyChangedBase, IMessageConfiguration
    {
        private int? _id;
        public int? Id
        {
            get => _id;
            set
            {
                SetProperty(ref _id, value);
                NotifyPropertyChanged(nameof(IsNew));
            }
        }

        public bool IsNew => !Id.HasValue;

        private string _areaValue;
        public string AreaValue
        {
            get => _areaValue;
            set => SetProperty(ref _areaValue, value);
        }

        private string _messageName;
        public string MessageName
        {
            get => _messageName;
            set => SetProperty(ref _messageName, value);
        }

        private Type _messageType;
        public Type MessageType
        {
            get => _messageType;
            set => SetProperty(ref _messageType, value);
        }

        private bool _isEnabled;
        public bool IsEnabled
        {
            get => _isEnabled;
            set => SetProperty(ref _isEnabled, value);
        }

        private int _sortOrder;
        public int SortOrder
        {
            get => _sortOrder;
            set => SetProperty(ref _sortOrder, value);
        }
    }
}
