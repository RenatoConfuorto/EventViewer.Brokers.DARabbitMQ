using System;
using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Plc;

namespace DARabbitMQ.Common.Definitions.Merge
{
    /// <summary>
    /// Turns the edited "Event assignment" popup into the customizations to save (spec 6.8): only the differences
    /// from the automatic values, so what the user did not touch follows the new sources.
    /// </summary>
    public static class CustomizationExtractor
    {
        /// <summary>
        /// Extracts the customizations of an area from the edited model.
        /// </summary>
        public static AreaCustomizations Extract(AssignmentModel edited, AnalysisResult analysis,
            AreaImportSettings settings, IEnumerable<ManualDefinition> manualDefinitions)
        {
            if (edited == null)
                throw new ArgumentNullException(nameof(edited));
            if (analysis == null)
                throw new ArgumentNullException(nameof(analysis));

            var defines = new Dictionary<string, EventDefine>(StringComparer.Ordinal);
            foreach (EventDefine d in analysis.Events.Where(d => d != null && d.DefineName != null))
            {
                if (!defines.ContainsKey(d.DefineName))
                    defines[d.DefineName] = d;
            }

            var result = new AreaCustomizations
            {
                Settings = settings ?? new AreaImportSettings(),
                ManualDefinitions = manualDefinitions == null
                    ? new List<ManualDefinition>()
                    : manualDefinitions.Where(m => m != null).ToList()
            };
            var keys = new HashSet<string>(StringComparer.Ordinal);

            foreach (EventRow row in edited.Events.Where(r => r != null && !r.IsDeleted))
            {
                EventCustomization custom;
                if (row.IsManual)
                {
                    custom = ExtractManual(row);
                }
                else
                {
                    EventDefine define;
                    if (row.DefineName != null && defines.TryGetValue(row.DefineName, out define))
                    {
                        custom = ExtractDefine(row, define);
                    }
                    else
                    {
                        // Orphan customization (its #define no longer exists): preserved unchanged until the user
                        // deletes the row (IsDeleted) or reassigns it to another #define (OrphanReassigner, ATT-002),
                        // which deletes the orphan row and moves its values onto the target row.
                        custom = Clone(row.SavedCustomization);
                    }
                }
                if (custom != null && keys.Add(custom.Key))
                    result.Events.Add(custom);
            }

            // A struct assigned to an event in the meantime is no longer ignored.
            var used = new HashSet<string>(edited.Events
                .Where(r => r != null && !r.IsDeleted && !string.IsNullOrWhiteSpace(r.StructName))
                .Select(r => r.StructName), StringComparer.Ordinal);
            result.IgnoredStructs = edited.UnassignedStructs
                .Where(s => s != null && s.Ignored && s.StructName != null && !used.Contains(s.StructName))
                .Select(s => s.StructName)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            return result;
        }

        internal static EventCustomization ExtractDefine(EventRow row, EventDefine define)
        {
            string auto = string.IsNullOrWhiteSpace(define.AutoStructName) ? null : define.AutoStructName;
            string chosen = string.IsNullOrWhiteSpace(row.StructName) ? null : row.StructName;
            var custom = new EventCustomization { Key = define.DefineName, IsManual = false };
            bool changed = false;

            if (!string.Equals(chosen, auto, StringComparison.Ordinal))
            {
                if (chosen == null)
                    custom.StructIsNone = true;
                else
                    custom.StructName = chosen;
                changed = true;
            }
            if (!string.IsNullOrWhiteSpace(row.EventName) &&
                !string.Equals(row.EventName.Trim(), define.DefineName, StringComparison.Ordinal))
            {
                custom.EventName = row.EventName.Trim();
                changed = true;
            }
            if (!row.Import)
            {
                custom.Import = false;
                changed = true;
            }
            if (row.Swap != PlcDefaults.DefaultSwap(define.DefineName))
            {
                custom.Swap = row.Swap;
                changed = true;
            }
            // The default of the PLC buffer follows the struct chosen now.
            if (row.PlcBuffer != PlcDefaults.DefaultPlcBuffer(define.DefineName, chosen))
            {
                custom.PlcBuffer = row.PlcBuffer;
                changed = true;
            }
            return changed ? custom : null;
        }

        private static EventCustomization ExtractManual(EventRow row)
        {
            string chosen = string.IsNullOrWhiteSpace(row.StructName) ? null : row.StructName;
            return new EventCustomization
            {
                Key = EventTypeNaming.GetTypeName(row),
                IsManual = true,
                Code = row.Code == null ? null : EventCodeHelper.Normalize(row.Code),
                StructName = chosen,
                StructIsNone = chosen == null,
                EventName = row.EventName == null ? null : row.EventName.Trim(),
                Import = row.Import,
                Swap = row.Swap,
                PlcBuffer = row.PlcBuffer
            };
        }

        private static EventCustomization Clone(EventCustomization source)
        {
            if (source == null)
                return null;
            return new EventCustomization
            {
                Key = source.Key,
                IsManual = source.IsManual,
                Code = source.Code,
                StructName = source.StructName,
                StructIsNone = source.StructIsNone,
                EventName = source.EventName,
                Import = source.Import,
                Swap = source.Swap,
                PlcBuffer = source.PlcBuffer
            };
        }
    }
}
