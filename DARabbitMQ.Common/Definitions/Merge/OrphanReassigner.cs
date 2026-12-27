using System;
using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;

namespace DARabbitMQ.Common.Definitions.Merge
{
    /// <summary>
    /// Reassignment of an orphan customization (spec 6.8, ATT-002 Q20): the customization saved for a #define that no
    /// longer exists (e.g. a renamed #define) is moved onto another existing #define. The target row takes the
    /// customized values of the orphan (struct choice or "none", event name, Import, Swap and PLC buffer flags; values the orphan did not
    /// customize keep the current ones of the target), its origin, status and warnings are recomputed as by the
    /// merge, the orphan row is deleted and the inconsistencies are applied again. On confirm,
    /// <see cref="CustomizationExtractor"/> saves the values under the key of the target only.
    /// </summary>
    public static class OrphanReassigner
    {
        /// <summary>
        /// True for an orphan row whose #define is no longer in the sources (the rows that can be reassigned).
        /// </summary>
        public static bool IsReassignable(EventRow row, AnalysisResult analysis)
        {
            return row != null && !row.IsManual && !row.IsDeleted && row.SavedCustomization != null &&
                   FindDefine(row.DefineName, analysis) == null;
        }

        /// <summary>
        /// Rows that can receive the customization of an orphan: the not deleted rows of the #defines of the analysis.
        /// </summary>
        public static IList<EventRow> GetTargets(IEnumerable<EventRow> rows, AnalysisResult analysis)
        {
            if (rows == null || analysis == null)
                return new List<EventRow>();
            return rows.Where(r => r != null && !r.IsManual && !r.IsDeleted &&
                                   FindDefine(r.DefineName, analysis) != null)
                .ToList();
        }

        /// <summary>
        /// Moves the customization of <paramref name="orphan"/> onto <paramref name="target"/> (updated in place) and
        /// deletes the orphan row; <paramref name="rows"/> are all the rows of the popup, used to apply the
        /// inconsistencies again.
        /// </summary>
        public static void Reassign(IList<EventRow> rows, EventRow orphan, EventRow target, AnalysisResult analysis,
            ImportSnapshot previous)
        {
            if (rows == null)
                throw new ArgumentNullException(nameof(rows));
            if (analysis == null)
                throw new ArgumentNullException(nameof(analysis));
            if (!IsReassignable(orphan, analysis))
                throw new ArgumentException("The row is not an orphan customization.", nameof(orphan));
            EventDefine define = target == null || target.IsManual || target.IsDeleted
                ? null
                : FindDefine(target.DefineName, analysis);
            if (define == null)
                throw new ArgumentException("The target is not a #define of the sources.", nameof(target));

            // Current values of the target (including unsaved edits), then the customized values of the orphan.
            EventCustomization custom = CustomizationExtractor.ExtractDefine(target, define) ??
                                        new EventCustomization { Key = define.DefineName };
            EventCustomization moved = orphan.SavedCustomization;
            if (moved.StructIsNone)
            {
                custom.StructIsNone = true;
                custom.StructName = null;
            }
            else if (moved.StructName != null)
            {
                custom.StructIsNone = false;
                custom.StructName = moved.StructName;
            }
            if (!string.IsNullOrWhiteSpace(moved.EventName))
                custom.EventName = moved.EventName;
            if (moved.Import.HasValue)
                custom.Import = moved.Import;
            if (moved.Swap.HasValue)
                custom.Swap = moved.Swap;
            if (moved.PlcBuffer.HasValue)
                custom.PlcBuffer = moved.PlcBuffer;
            custom.Key = define.DefineName;
            custom.IsManual = false;

            EventRow rebuilt = EventAssignmentMerger.BuildDefineRow(define, custom, analysis, previous);
            target.Import = rebuilt.Import;
            target.Code = rebuilt.Code;
            target.StructName = rebuilt.StructName;
            target.EventName = rebuilt.EventName;
            target.Origin = rebuilt.Origin;
            target.MergeStatus = rebuilt.MergeStatus;
            target.SizeByPack = rebuilt.SizeByPack;
            target.TypeName = rebuilt.TypeName;
            target.Warnings = rebuilt.Warnings;
            target.Swap = rebuilt.Swap;
            target.PlcBuffer = rebuilt.PlcBuffer;
            target.BufferDim = rebuilt.BufferDim;
            target.SavedCustomization = custom;

            orphan.IsDeleted = true;
            InconsistencyDetector.Apply(rows);
        }

        private static EventDefine FindDefine(string defineName, AnalysisResult analysis)
        {
            if (defineName == null || analysis == null)
                return null;
            return analysis.Events.FirstOrDefault(d => d != null &&
                                                       string.Equals(d.DefineName, defineName, StringComparison.Ordinal));
        }
    }
}
