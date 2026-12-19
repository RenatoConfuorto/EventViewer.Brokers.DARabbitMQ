using System.Collections.Generic;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Customizations;

namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// A row of the "Event assignment" popup (spec 6.7).
    /// </summary>
    public class EventRow
    {
        /// <summary>
        /// When false the event is not generated.
        /// </summary>
        public bool Import { get; set; }

        /// <summary>
        /// Event code; editable only for manual events.
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// #define name, empty for manual events.
        /// </summary>
        public string DefineName { get; set; }

        /// <summary>
        /// Assigned struct, null for none.
        /// </summary>
        public string StructName { get; set; }

        /// <summary>
        /// Event name (default: #define name).
        /// </summary>
        public string EventName { get; set; }

        /// <summary>
        /// Origin of the struct link.
        /// </summary>
        public CodeLinkOrigin Origin { get; set; }

        /// <summary>
        /// Status compared with the last import (spec 6.8).
        /// </summary>
        public EventRowStatus Status { get; set; }

        /// <summary>
        /// Size in bytes of the struct for each Pack.
        /// </summary>
        public Dictionary<int, int> SizeByPack { get; set; } = new Dictionary<int, int>();

        /// <summary>
        /// True for events created by hand.
        /// </summary>
        public bool IsManual { get; set; }

        /// <summary>
        /// C# type name: #define name, or &lt;Struct&gt;_&lt;Code&gt; for manual events.
        /// </summary>
        public string TypeName { get; set; }

        /// <summary>
        /// Non-blocking warnings.
        /// </summary>
        public List<RowWarning> Warnings { get; set; } = new List<RowWarning>();

        /// <summary>
        /// Blocking inconsistencies.
        /// </summary>
        public List<Inconsistency> Inconsistencies { get; set; } = new List<Inconsistency>();
        /// <summary>
        /// Status computed by the merge, before inconsistencies are applied (CodeConflict reverts to it).
        /// </summary>
        public EventRowStatus MergeStatus { get; set; }
        /// <summary>
        /// True when the user removed the row: a manual event or a saved customization to forget.
        /// </summary>
        public bool IsDeleted { get; set; }
        /// <summary>
        /// Saved customization applied to the row, null when none (kept for orphan rows).
        /// </summary>
        public EventCustomization SavedCustomization { get; set; }

        /// <summary>
        /// True when the payload is in PLC byte order (ATT-007): swapped on receive before decoding, on send after
        /// encoding.
        /// </summary>
        public bool Swap { get; set; }

        /// <summary>
        /// True when the event type is the L1L2 PLC buffer envelope (ATT-007): header, N items of the struct,
        /// trailer. It has an effect only when a struct is assigned.
        /// </summary>
        public bool PlcBuffer { get; set; }

        /// <summary>
        /// Value of the #define &lt;DefineName&gt;_DIM (number of items of the PLC buffer), null when absent (1 item).
        /// </summary>
        public int? BufferDim { get; set; }
    }
}
