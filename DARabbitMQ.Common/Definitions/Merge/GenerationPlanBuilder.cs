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
    /// Builds the generation plan from the confirmed "Event assignment" popup (spec 6.5 step 5, 6.7). The plan is
    /// refused while an inconsistency remains.
    /// </summary>
    public static class GenerationPlanBuilder
    {
        /// <summary>
        /// Builds the plan; throws <see cref="InvalidOperationException"/> when inconsistencies remain.
        /// </summary>
        public static GenerationPlan Build(string area, AssignmentModel edited, AnalysisResult analysis,
            AreaCustomizations customizations)
        {
            GenerationPlan plan;
            IList<Inconsistency> inconsistencies;
            if (!TryBuild(area, edited, analysis, customizations, out plan, out inconsistencies))
            {
                throw new InvalidOperationException("The assembly cannot be generated: " +
                    string.Join(" ", inconsistencies.Select(i => i.Message)));
            }
            return plan;
        }

        /// <summary>
        /// Builds the plan; returns false, with the remaining inconsistencies and a null plan, when it is refused.
        /// </summary>
        public static bool TryBuild(string area, AssignmentModel edited, AnalysisResult analysis,
            AreaCustomizations customizations, out GenerationPlan plan, out IList<Inconsistency> inconsistencies)
        {
            if (edited == null)
                throw new ArgumentNullException(nameof(edited));
            if (analysis == null)
                throw new ArgumentNullException(nameof(analysis));

            plan = null;
            inconsistencies = InconsistencyDetector.Detect(edited.Events);
            if (inconsistencies.Count > 0)
                return false;

            var defines = new HashSet<string>(analysis.Events.Where(d => d != null && d.DefineName != null)
                .Select(d => d.DefineName), StringComparer.Ordinal);
            var structs = new HashSet<string>(analysis.Structs.Where(s => s != null && s.Name != null)
                .Select(s => s.Name), StringComparer.Ordinal);

            plan = new GenerationPlan
            {
                Area = area,
                Pack = edited.Pack,
                Analysis = analysis,
                Customizations = customizations
            };

            foreach (EventRow row in edited.Events.Where(InconsistencyDetector.IsChecked))
            {
                // Orphan customization of a #define no longer in the sources: nothing to generate.
                if (!row.IsManual && (row.DefineName == null || !defines.Contains(row.DefineName)))
                    continue;

                // A chosen struct that no longer exists cannot be generated: the event arrives as RawMessage.
                // Incomplete or unsupported structs are left to the generator, which reports them.
                string structName = string.IsNullOrWhiteSpace(row.StructName) || !structs.Contains(row.StructName)
                    ? null
                    : row.StructName;

                plan.Events.Add(new PlannedEvent
                {
                    Code = EventCodeHelper.Normalize(row.Code),
                    EventName = row.EventName.Trim(),
                    TypeName = EventTypeNaming.GetTypeName(row),
                    StructName = structName,
                    DefineName = row.IsManual ? null : row.DefineName,
                    Swap = row.Swap,
                    PlcBuffer = row.PlcBuffer && structName != null,
                    BufferCount = PlcDefaults.BufferCount(row.BufferDim)
                });
            }

            plan.Snapshot = SnapshotBuilder.Build(plan);
            return true;
        }
    }
}
