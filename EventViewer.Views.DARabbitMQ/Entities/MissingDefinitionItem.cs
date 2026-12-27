using System.Linq;

using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Import;

using WPF_Core.Entities;

namespace EventViewer.Views.DARabbitMQ.Entities
{
    /// <summary>
    /// Row of the "Missing definitions" popup (design document §6.6): a read-only view of a
    /// <see cref="MissingDefinition"/>. The kind is shown by name, so new kinds appear without changes here.
    /// </summary>
    public class MissingDefinitionItem : NotifyerPropertyChangedBase
    {
        public MissingDefinitionItem(MissingDefinition model)
        {
            Model = model;
        }

        public MissingDefinition Model { get; }

        public string Kind => Model.Kind.ToString();

        public string Name => Model.Name;

        /// <summary>
        /// File, line and struct where the element is used.
        /// </summary>
        public string UsedIn
        {
            get
            {
                string file = string.IsNullOrEmpty(Model.File) ? string.Empty : System.IO.Path.GetFileName(Model.File);
                string text = Model.Line > 0 ? file + "(" + Model.Line + ")" : file;
                if (!string.IsNullOrEmpty(Model.StructName) && Model.StructName != Model.Name)
                    text = string.IsNullOrEmpty(text) ? Model.StructName : text + " - " + Model.StructName;
                return text;
            }
        }

        public string UsedInToolTip => string.IsNullOrEmpty(Model.File) ? UsedIn : Model.File;

        /// <summary>
        /// Events that cannot be generated (or, for a duplicate struct, that use it).
        /// </summary>
        public string Effect
        {
            get
            {
                if (Model.AffectedEvents == null || Model.AffectedEvents.Count == 0)
                    return Model.IsInformational ? "none (informational)" : "none";
                return string.Join(", ", Model.AffectedEvents.Where(e => !string.IsNullOrEmpty(e)));
            }
        }

        /// <summary>
        /// Additional explanation (e.g. where the kept definition of a duplicate struct is).
        /// </summary>
        public string Details => Model.Details;

        public bool IsInformational => MissingDefinitionsPolicy.IsInformationalOnly(Model);

        public bool IsDuplicateStruct => MissingDefinitionsPolicy.IsDuplicateStruct(Model);

        /// <summary>
        /// Missing, Duplicate or Info.
        /// </summary>
        public string Category => IsDuplicateStruct ? "Duplicate" : (Model.IsInformational ? "Info" : "Missing");

        /// <summary>
        /// True when the element can be defined by hand (types and constants).
        /// </summary>
        public bool CanDefine => Model.Kind == MissingDefinitionKind.Type || Model.Kind == MissingDefinitionKind.Constant;
    }
}
