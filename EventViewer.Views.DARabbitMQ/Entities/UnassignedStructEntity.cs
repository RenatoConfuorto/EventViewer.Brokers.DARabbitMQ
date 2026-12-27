using System;

using DARabbitMQ.Common.Definitions.Assignment;

using WPF_Core.Entities;

namespace EventViewer.Views.DARabbitMQ.Entities
{
    /// <summary>
    /// Row of the "Unassigned structs" list of the "Event assignment" popup (design document §6.7), a wrapper of
    /// <see cref="UnassignedStructRow"/>: the struct can be ignored or used to create an event (code and name
    /// mandatory).
    /// </summary>
    public class UnassignedStructEntity : NotifyerPropertyChangedBase
    {
        private int _pack;
        private bool _isAssigned;
        private string _newCode;
        private string _newName;

        public UnassignedStructEntity(UnassignedStructRow row, int pack)
        {
            Row = row ?? throw new ArgumentNullException(nameof(row));
            _pack = pack;
        }

        public UnassignedStructRow Row { get; }

        public string StructName => Row.StructName;

        public bool IsNew => Row.IsNew;

        public bool Ignored
        {
            get => Row.Ignored;
            set
            {
                if (Row.Ignored == value)
                    return;
                Row.Ignored = value;
                NotifyPropertyChanged(nameof(Ignored));
            }
        }

        /// <summary>
        /// True when an event of the popup uses the struct: it is then hidden from the list.
        /// </summary>
        public bool IsAssigned
        {
            get => _isAssigned;
            set => SetProperty(ref _isAssigned, value);
        }

        /// <summary>
        /// Code of the event to create.
        /// </summary>
        public string NewCode
        {
            get => _newCode;
            set => SetProperty(ref _newCode, value);
        }

        /// <summary>
        /// Name of the event to create.
        /// </summary>
        public string NewName
        {
            get => _newName;
            set => SetProperty(ref _newName, value);
        }

        public int Pack
        {
            get => _pack;
            set
            {
                if (_pack == value)
                    return;
                _pack = value;
                NotifyPropertyChanged(nameof(Size));
            }
        }

        public int? Size
        {
            get
            {
                int size;
                return Row.SizeByPack != null && Row.SizeByPack.TryGetValue(_pack, out size) ? size : (int?)null;
            }
        }
    }
}
