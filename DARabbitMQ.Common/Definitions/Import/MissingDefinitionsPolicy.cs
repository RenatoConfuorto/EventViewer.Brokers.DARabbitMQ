using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;

namespace DARabbitMQ.Common.Definitions.Import
{
    /// <summary>
    /// When the "Missing definitions" popup is shown (spec 6.6, ATT-002): only when at least one item prevents a
    /// generation or at least one struct is defined more than once (every duplicate is reported to the user).
    /// Informational items alone do not open it: they are listed in the final summary.
    /// </summary>
    public static class MissingDefinitionsPolicy
    {
        /// <summary>
        /// True for an item reporting a struct defined more than once.
        /// </summary>
        public static bool IsDuplicateStruct(MissingDefinition item)
        {
            return item != null && item.Kind == MissingDefinitionKind.DuplicateStruct;
        }

        /// <summary>
        /// True for an item that only informs the user (it prevents nothing and is not a duplicate struct).
        /// </summary>
        public static bool IsInformationalOnly(MissingDefinition item)
        {
            return item != null && item.IsInformational && !IsDuplicateStruct(item);
        }

        /// <summary>
        /// True when the popup must be shown for these items.
        /// </summary>
        public static bool RequiresPopup(IEnumerable<MissingDefinition> items)
        {
            return items != null && items.Any(i => i != null && (!i.IsInformational || IsDuplicateStruct(i)));
        }
    }
}
