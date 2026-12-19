using System;
using System.Collections.Generic;
using System.Linq;

using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Plc;

using WPF_Core.Entities;

namespace EventViewer.Views.DARabbitMQ.Entities
{
    /// <summary>
    /// Editable row of the "Event assignment" grid (design document §6.7), a wrapper of <see cref="EventRow"/>: the
    /// edits are written to the row and notified through <see cref="NotifyerPropertyChangedBase.PropertyChanged"/>
    /// (Import, Code, StructChoice, EventName, Swap, PlcBuffer), so the view model can recompute the inconsistencies; the computed
    /// columns are refreshed by <see cref="Refresh"/>.
    /// </summary>
    public class EventRowEntity : NotifyerPropertyChangedBase
    {
        /// <summary>
        /// Label of the "no struct" choice.
        /// </summary>
        public const string NoStruct = "(none)";

        private int _pack;
        private bool _isReassignable;

        public EventRowEntity(EventRow row, int pack)
        {
            Row = row ?? throw new ArgumentNullException(nameof(row));
            _pack = pack;
        }

        public EventRow Row { get; }

        public bool Import
        {
            get => Row.Import;
            set
            {
                if (Row.Import == value)
                    return;
                Row.Import = value;
                NotifyPropertyChanged(nameof(Import));
            }
        }

        /// <summary>
        /// Event code; editable only for manual events.
        /// </summary>
        public string Code
        {
            get => Row.Code;
            set
            {
                if (!IsManual || Row.Code == value)
                    return;
                Row.Code = value;
                NotifyPropertyChanged(nameof(Code));
            }
        }

        public string DefineName => Row.DefineName;

        /// <summary>
        /// Struct chosen in the combo box; <see cref="NoStruct"/> for none.
        /// </summary>
        public string StructChoice
        {
            get => string.IsNullOrWhiteSpace(Row.StructName) ? NoStruct : Row.StructName;
            set
            {
                string name = string.IsNullOrWhiteSpace(value) || value == NoStruct ? null : value;
                if (Row.StructName == name)
                    return;
                // The default of the PLC buffer follows the struct (ATT-007): a flag the user did not change follows it
                bool followsDefault = Row.PlcBuffer == PlcDefaults.DefaultPlcBuffer(Row.DefineName, Row.StructName);
                Row.StructName = name;
                if (followsDefault)
                    PlcBuffer = PlcDefaults.DefaultPlcBuffer(Row.DefineName, name);
                NotifyPropertyChanged(nameof(StructChoice));
                NotifyPropertyChanged(nameof(HasStruct));
            }
        }

        public bool HasStruct => !string.IsNullOrWhiteSpace(Row.StructName);

        /// <summary>
        /// PLC byte order (ATT-007).
        /// </summary>
        public bool Swap
        {
            get => Row.Swap;
            set
            {
                if (Row.Swap == value)
                    return;
                Row.Swap = value;
                NotifyPropertyChanged(nameof(Swap));
            }
        }

        /// <summary>
        /// L1L2 PLC buffer envelope (ATT-007); it has an effect only with a struct.
        /// </summary>
        public bool PlcBuffer
        {
            get => Row.PlcBuffer;
            set
            {
                if (Row.PlcBuffer == value)
                    return;
                Row.PlcBuffer = value;
                NotifyPropertyChanged(nameof(PlcBuffer));
            }
        }

        public string EventName
        {
            get => Row.EventName;
            set
            {
                if (Row.EventName == value)
                    return;
                Row.EventName = value;
                NotifyPropertyChanged(nameof(EventName));
            }
        }

        public string Origin => Row.Origin.ToString();

        public EventRowStatus Status => Row.Status;

        public string TypeName => Row.TypeName;

        public bool IsManual => Row.IsManual;

        public bool IsOrphan => Row.MergeStatus == EventRowStatus.Orphan;

        /// <summary>
        /// True for an orphan customization whose #define no longer exists (it can be reassigned).
        /// </summary>
        public bool IsReassignable
        {
            get => _isReassignable;
            set => SetProperty(ref _isReassignable, value);
        }

        /// <summary>
        /// Manual events and orphan rows can be deleted.
        /// </summary>
        public bool CanDelete => IsManual || IsOrphan;

        public bool IsDeleted => Row.IsDeleted;

        /// <summary>
        /// Pack used for <see cref="Size"/>.
        /// </summary>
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

        /// <summary>
        /// Size in bytes of the event (the PLC buffer envelope when <see cref="PlcBuffer"/>) for the current Pack; null
        /// without struct.
        /// </summary>
        public int? Size
        {
            get
            {
                int size;
                return Row.SizeByPack != null && Row.SizeByPack.TryGetValue(_pack, out size) ? size : (int?)null;
            }
        }

        public bool HasInconsistencies => Row.Inconsistencies != null && Row.Inconsistencies.Count > 0;

        public bool HasWarnings => Row.Warnings != null && Row.Warnings.Count > 0;

        /// <summary>
        /// Explanation of the inconsistencies and warnings of the row.
        /// </summary>
        public string Notes
        {
            get
            {
                IEnumerable<string> lines = (Row.Inconsistencies ?? new List<Inconsistency>()).Select(i => i.Message)
                    .Concat((Row.Warnings ?? new List<RowWarning>()).Select(w => w.Message));
                if (IsReassignable)
                    lines = lines.Concat(new[] { "The #define no longer exists: reassign or delete the customization." });
                return string.Join(Environment.NewLine, lines.Where(l => !string.IsNullOrEmpty(l)));
            }
        }

        /// <summary>
        /// Notifies the computed columns after the row has been changed by the view model; the editable ones too
        /// when <paramref name="includeEditable"/> (not during an edit, to leave the edited cell alone).
        /// </summary>
        public void Refresh(bool includeEditable)
        {
            if (includeEditable)
            {
                NotifyPropertyChanged(nameof(Import));
                NotifyPropertyChanged(nameof(Code));
                NotifyPropertyChanged(nameof(StructChoice));
                NotifyPropertyChanged(nameof(EventName));
                NotifyPropertyChanged(nameof(Swap));
                NotifyPropertyChanged(nameof(PlcBuffer));
            }
            NotifyPropertyChanged(nameof(HasStruct));
            NotifyPropertyChanged(nameof(Origin));
            NotifyPropertyChanged(nameof(Status));
            NotifyPropertyChanged(nameof(TypeName));
            NotifyPropertyChanged(nameof(IsOrphan));
            NotifyPropertyChanged(nameof(CanDelete));
            NotifyPropertyChanged(nameof(IsDeleted));
            NotifyPropertyChanged(nameof(Size));
            NotifyPropertyChanged(nameof(HasInconsistencies));
            NotifyPropertyChanged(nameof(HasWarnings));
            NotifyPropertyChanged(nameof(Notes));
        }
    }
}
