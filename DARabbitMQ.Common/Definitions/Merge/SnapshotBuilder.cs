using System;
using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;

namespace DARabbitMQ.Common.Definitions.Merge
{
    /// <summary>
    /// Builds the snapshot of an import (spec 6.8), saved after a successful generation and used by the next merge to
    /// compute the row status.
    /// </summary>
    public static class SnapshotBuilder
    {
        /// <summary>
        /// Builds the snapshot. When the plan carries the analysis, every #define is recorded (imported or not), with
        /// the fingerprint of the struct chosen for it (customization ?? automatic), plus every manual event of the
        /// customizations and every struct of the analysis. Without the analysis only the planned events are recorded.
        /// </summary>
        public static ImportSnapshot Build(GenerationPlan plan)
        {
            if (plan == null)
                throw new ArgumentNullException(nameof(plan));

            var snapshot = new ImportSnapshot();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var structs = new Dictionary<string, StructDefinition>(StringComparer.Ordinal);
            if (plan.Analysis != null)
            {
                foreach (StructDefinition s in plan.Analysis.Structs.Where(s => s != null && s.Name != null))
                {
                    if (!structs.ContainsKey(s.Name))
                        structs[s.Name] = s;
                }
            }

            if (plan.Analysis == null)
            {
                foreach (PlannedEvent e in plan.Events.Where(e => e != null))
                {
                    string key = e.DefineName ?? e.TypeName;
                    if (key != null && keys.Add(key))
                        snapshot.Entries.Add(EventEntry(key, e.Code, null, e.StructName, structs));
                }
                return snapshot;
            }

            var customs = new Dictionary<string, EventCustomization>(StringComparer.Ordinal);
            List<EventCustomization> saved = plan.Customizations == null
                ? new List<EventCustomization>()
                : plan.Customizations.Events.Where(c => c != null && c.Key != null).ToList();
            foreach (EventCustomization c in saved.Where(c => !c.IsManual))
            {
                if (!customs.ContainsKey(c.Key))
                    customs[c.Key] = c;
            }

            foreach (EventDefine d in plan.Analysis.Events.Where(d => d != null && d.DefineName != null))
            {
                if (!keys.Add(d.DefineName))
                    continue;
                string auto = string.IsNullOrWhiteSpace(d.AutoStructName) ? null : d.AutoStructName;
                string chosen = auto;
                EventCustomization c;
                if (customs.TryGetValue(d.DefineName, out c) && (c.StructIsNone || c.StructName != null))
                    chosen = c.StructIsNone ? null : c.StructName;
                snapshot.Entries.Add(EventEntry(d.DefineName, EventCodeHelper.Normalize(d.Code), auto, chosen,
                    structs));
            }

            foreach (EventCustomization c in saved.Where(c => c.IsManual))
            {
                string chosen = c.StructIsNone || string.IsNullOrWhiteSpace(c.StructName) ? null : c.StructName;
                string key = EventTypeNaming.GetManualTypeName(chosen, c.Code);
                if (keys.Add(key))
                {
                    snapshot.Entries.Add(EventEntry(key, EventCodeHelper.Normalize(c.Code), null, chosen,
                        structs));
                }
            }

            foreach (StructDefinition s in structs.Values)
            {
                snapshot.Entries.Add(new SnapshotEntry
                {
                    Kind = SnapshotEntryKind.Struct,
                    Key = s.Name,
                    Fingerprint = s.Fingerprint
                });
            }
            return snapshot;
        }

        private static SnapshotEntry EventEntry(string key, string code, string autoStruct, string chosenStruct,
            Dictionary<string, StructDefinition> structs)
        {
            StructDefinition s;
            string fingerprint = chosenStruct != null && structs.TryGetValue(chosenStruct, out s) ? s.Fingerprint : null;
            return new SnapshotEntry
            {
                Kind = SnapshotEntryKind.Event,
                Key = key,
                Code = code,
                AutoStructName = autoStruct,
                Fingerprint = fingerprint
            };
        }
    }
}
