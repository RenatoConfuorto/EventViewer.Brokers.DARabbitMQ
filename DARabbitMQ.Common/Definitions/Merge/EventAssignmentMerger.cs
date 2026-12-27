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
    /// Builds the content of the "Event assignment" popup from the analysis, the saved customizations and the snapshot
    /// of the last import (spec 6.7, 6.8). Values are customization ?? automatic.
    /// </summary>
    public static class EventAssignmentMerger
    {
        /// <summary>
        /// Merges analysis, customizations and snapshot. <paramref name="saved"/> and <paramref name="previous"/>
        /// may be null (first import).
        /// </summary>
        public static AssignmentModel Merge(AnalysisResult analysis, AreaCustomizations saved, ImportSnapshot previous,
            int pack)
        {
            if (analysis == null)
                throw new ArgumentNullException(nameof(analysis));
            saved = saved ?? new AreaCustomizations();

            Dictionary<string, StructDefinition> structs = IndexStructs(analysis);
            Dictionary<string, SnapshotEntry> snapEvents = IndexSnapshot(previous, SnapshotEntryKind.Event);
            Dictionary<string, SnapshotEntry> snapStructs = IndexSnapshot(previous, SnapshotEntryKind.Struct);
            var customs = new Dictionary<string, EventCustomization>(StringComparer.Ordinal);
            foreach (EventCustomization c in saved.Events.Where(c => c != null && !c.IsManual && c.Key != null))
            {
                if (!customs.ContainsKey(c.Key))
                    customs[c.Key] = c;
            }

            var model = new AssignmentModel { Pack = pack };
            var defineNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (EventDefine define in analysis.Events.Where(d => d != null && d.DefineName != null))
            {
                if (!defineNames.Add(define.DefineName))
                    continue;
                EventCustomization custom;
                customs.TryGetValue(define.DefineName, out custom);
                model.Events.Add(BuildDefineRow(define, custom, structs, snapEvents));
            }

            // Customizations whose #define no longer exists: kept as orphan rows (spec 6.8).
            foreach (EventCustomization custom in customs.Values.Where(c => !defineNames.Contains(c.Key)))
                model.Events.Add(BuildOrphanDefineRow(custom, structs, snapEvents));

            var manualKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (EventCustomization custom in saved.Events.Where(c => c != null && c.IsManual))
            {
                EventRow row = BuildManualRow(custom, structs, snapEvents);
                if (manualKeys.Add(row.TypeName))
                    model.Events.Add(row);
            }

            InconsistencyDetector.Apply(model.Events);

            model.UnassignedStructs = BuildUnassigned(analysis, model.Events, saved, previous, snapStructs);
            return model;
        }

        /// <summary>
        /// Builds the row of a #define of <paramref name="analysis"/> with the given customization, as
        /// <see cref="Merge"/> does (used by <see cref="OrphanReassigner"/>).
        /// </summary>
        internal static EventRow BuildDefineRow(EventDefine define, EventCustomization custom, AnalysisResult analysis,
            ImportSnapshot previous)
        {
            return BuildDefineRow(define, custom, IndexStructs(analysis),
                IndexSnapshot(previous, SnapshotEntryKind.Event));
        }

        private static EventRow BuildDefineRow(EventDefine define, EventCustomization custom,
            Dictionary<string, StructDefinition> structs, Dictionary<string, SnapshotEntry> snapEvents)
        {
            string auto = string.IsNullOrWhiteSpace(define.AutoStructName) ? null : define.AutoStructName;
            bool hasOverride = custom != null && (custom.StructIsNone || custom.StructName != null);
            string chosen = hasOverride ? (custom.StructIsNone ? null : custom.StructName) : auto;
            bool overrideDiffers = hasOverride && !string.Equals(chosen, auto, StringComparison.Ordinal);

            var row = new EventRow
            {
                Import = custom == null || !custom.Import.HasValue || custom.Import.Value,
                Code = define.Code,
                DefineName = define.DefineName,
                StructName = chosen,
                EventName = custom != null && !string.IsNullOrWhiteSpace(custom.EventName)
                    ? custom.EventName
                    : define.DefineName,
                Origin = overrideDiffers ? CodeLinkOrigin.Manual : (auto == null ? CodeLinkOrigin.None : define.Origin),
                IsManual = false,
                SavedCustomization = custom,
                Swap = custom != null && custom.Swap.HasValue
                    ? custom.Swap.Value
                    : PlcDefaults.DefaultSwap(define.DefineName),
                PlcBuffer = custom != null && custom.PlcBuffer.HasValue
                    ? custom.PlcBuffer.Value
                    : PlcDefaults.DefaultPlcBuffer(define.DefineName, chosen),
                BufferDim = define.BufferDim
            };
            row.TypeName = EventTypeNaming.GetTypeName(row);
            row.SizeByPack = SizeOf(chosen, structs, row.PlcBuffer, row.BufferDim);

            StructDefinition chosenStruct = Find(chosen, structs);
            SnapshotEntry snap;
            snapEvents.TryGetValue(define.DefineName, out snap);

            if (overrideDiffers)
            {
                row.Warnings.Add(new RowWarning
                {
                    Kind = RowWarningKind.ManualOverridesAuto,
                    Message = string.Format("The manual choice ({0}) is used instead of the automatic struct ({1}).",
                        StructLabel(chosen), StructLabel(auto))
                });
            }

            if (chosen != null && chosenStruct == null)
            {
                // The struct chosen by the user no longer exists: the customization is kept (spec 6.8).
                row.MergeStatus = EventRowStatus.Orphan;
            }
            else if (snap == null)
            {
                row.MergeStatus = EventRowStatus.New;
            }
            else
            {
                bool codeChanged = !EventCodeHelper.AreEqual(snap.Code, define.Code);
                bool autoChanged = !string.Equals(Empty(snap.AutoStructName), Empty(auto), StringComparison.Ordinal);
                bool fingerprintChanged = AddFingerprintWarning(row, snap, chosenStruct);
                if (autoChanged)
                {
                    row.Warnings.Add(new RowWarning
                    {
                        Kind = RowWarningKind.AutoChanged,
                        Message = string.Format("The automatic struct changed from {0} to {1}.",
                            StructLabel(snap.AutoStructName), StructLabel(auto))
                    });
                }
                row.MergeStatus = codeChanged || autoChanged || fingerprintChanged
                    ? EventRowStatus.Modified
                    : EventRowStatus.Unchanged;
            }
            return row;
        }

        private static EventRow BuildOrphanDefineRow(EventCustomization custom,
            Dictionary<string, StructDefinition> structs, Dictionary<string, SnapshotEntry> snapEvents)
        {
            SnapshotEntry snap;
            snapEvents.TryGetValue(custom.Key, out snap);
            bool hasOverride = custom.StructIsNone || custom.StructName != null;
            string chosen = hasOverride
                ? (custom.StructIsNone ? null : custom.StructName)
                : (snap == null || string.IsNullOrWhiteSpace(snap.AutoStructName) ? null : snap.AutoStructName);

            // The row only shows the customization and is not imported (no #define, so no code). The customization is
            // preserved until the user deletes the row or reassigns it to another #define (OrphanReassigner, ATT-002).
            var row = new EventRow
            {
                Import = false,
                Code = snap == null ? null : snap.Code,
                DefineName = custom.Key,
                StructName = chosen,
                EventName = string.IsNullOrWhiteSpace(custom.EventName) ? custom.Key : custom.EventName,
                Origin = hasOverride ? CodeLinkOrigin.Manual : CodeLinkOrigin.None,
                IsManual = false,
                MergeStatus = EventRowStatus.Orphan,
                SavedCustomization = custom,
                Swap = custom.Swap.HasValue ? custom.Swap.Value : PlcDefaults.DefaultSwap(custom.Key),
                PlcBuffer = custom.PlcBuffer.HasValue
                    ? custom.PlcBuffer.Value
                    : PlcDefaults.DefaultPlcBuffer(custom.Key, chosen)
            };
            row.TypeName = EventTypeNaming.GetTypeName(row);
            row.SizeByPack = SizeOf(chosen, structs, row.PlcBuffer, row.BufferDim);
            return row;
        }

        private static EventRow BuildManualRow(EventCustomization custom,
            Dictionary<string, StructDefinition> structs, Dictionary<string, SnapshotEntry> snapEvents)
        {
            string chosen = custom.StructIsNone || string.IsNullOrWhiteSpace(custom.StructName)
                ? null
                : custom.StructName;
            var row = new EventRow
            {
                Import = !custom.Import.HasValue || custom.Import.Value,
                Code = custom.Code,
                DefineName = null,
                StructName = chosen,
                EventName = custom.EventName,
                Origin = CodeLinkOrigin.Manual,
                IsManual = true,
                SavedCustomization = custom,
                Swap = custom.Swap.HasValue && custom.Swap.Value,
                PlcBuffer = custom.PlcBuffer.HasValue && custom.PlcBuffer.Value
            };
            row.TypeName = EventTypeNaming.GetTypeName(row);
            row.SizeByPack = SizeOf(chosen, structs, row.PlcBuffer, row.BufferDim);

            StructDefinition chosenStruct = Find(chosen, structs);
            SnapshotEntry snap;
            snapEvents.TryGetValue(row.TypeName, out snap);
            if (chosen != null && chosenStruct == null)
            {
                row.MergeStatus = EventRowStatus.Orphan;
            }
            else if (snap == null)
            {
                row.MergeStatus = EventRowStatus.New;
            }
            else
            {
                bool codeChanged = !EventCodeHelper.AreEqual(snap.Code, custom.Code);
                bool fingerprintChanged = AddFingerprintWarning(row, snap, chosenStruct);
                row.MergeStatus = codeChanged || fingerprintChanged ? EventRowStatus.Modified : EventRowStatus.Unchanged;
            }
            return row;
        }

        /// <summary>
        /// Adds FingerprintChanged when the struct used at the last import had a different layout (or the event
        /// lost its struct). Returns true when the fingerprint changed.
        /// </summary>
        private static bool AddFingerprintWarning(EventRow row, SnapshotEntry snap, StructDefinition chosenStruct)
        {
            string now = chosenStruct == null ? null : chosenStruct.Fingerprint;
            if (string.Equals(Empty(snap.Fingerprint), Empty(now), StringComparison.Ordinal))
                return false;
            if (!string.IsNullOrEmpty(snap.Fingerprint))
            {
                row.Warnings.Add(new RowWarning
                {
                    Kind = RowWarningKind.FingerprintChanged,
                    Message = "The fields of the struct changed: recordings of this event may not reopen."
                });
            }
            return true;
        }

        private static List<UnassignedStructRow> BuildUnassigned(AnalysisResult analysis, List<EventRow> rows,
            AreaCustomizations saved, ImportSnapshot previous, Dictionary<string, SnapshotEntry> snapStructs)
        {
            var used = new HashSet<string>(rows.Where(r => r.StructName != null).Select(r => r.StructName),
                StringComparer.Ordinal);
            var nested = new HashSet<string>(analysis.Structs
                .Where(s => s != null)
                .SelectMany(s => s.Fields ?? new List<StructFieldDefinition>())
                .Where(f => f != null && f.Kind == FieldPrimitiveKind.Struct && f.NestedStructName != null)
                .Select(f => f.NestedStructName), StringComparer.Ordinal);
            var ignored = new HashSet<string>(saved.IgnoredStructs.Where(n => n != null), StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);

            var result = new List<UnassignedStructRow>();
            foreach (StructDefinition s in analysis.Structs)
            {
                if (s == null || s.Name == null || !seen.Add(s.Name))
                    continue;
                if (!s.IsComplete || s.IsUnsupported || s.IsUsedAsField || nested.Contains(s.Name) ||
                    used.Contains(s.Name))
                    continue;
                result.Add(new UnassignedStructRow
                {
                    StructName = s.Name,
                    SizeByPack = new Dictionary<int, int>(s.SizeByPack ?? new Dictionary<int, int>()),
                    Ignored = ignored.Contains(s.Name),
                    IsNew = previous == null || !snapStructs.ContainsKey(s.Name)
                });
            }
            return result;
        }

        private static Dictionary<string, StructDefinition> IndexStructs(AnalysisResult analysis)
        {
            var result = new Dictionary<string, StructDefinition>(StringComparer.Ordinal);
            foreach (StructDefinition s in analysis.Structs.Where(s => s != null && s.Name != null))
            {
                if (!result.ContainsKey(s.Name))
                    result[s.Name] = s;
            }
            return result;
        }

        private static Dictionary<string, SnapshotEntry> IndexSnapshot(ImportSnapshot snapshot, SnapshotEntryKind kind)
        {
            var result = new Dictionary<string, SnapshotEntry>(StringComparer.Ordinal);
            if (snapshot == null)
                return result;
            foreach (SnapshotEntry e in snapshot.Entries.Where(e => e != null && e.Kind == kind && e.Key != null))
            {
                if (!result.ContainsKey(e.Key))
                    result[e.Key] = e;
            }
            return result;
        }

        private static StructDefinition Find(string name, Dictionary<string, StructDefinition> structs)
        {
            StructDefinition s;
            return name != null && structs.TryGetValue(name, out s) ? s : null;
        }

        /// <summary>
        /// Size by Pack of the event: the PLC buffer envelope when <paramref name="plcBuffer"/>, otherwise the struct.
        /// </summary>
        private static Dictionary<int, int> SizeOf(string name, Dictionary<string, StructDefinition> structs,
            bool plcBuffer, int? bufferDim)
        {
            return PlcEnvelope.EventSizeByPack(Find(name, structs), plcBuffer, bufferDim);
        }

        private static string Empty(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value;
        }

        private static string StructLabel(string name)
        {
            return string.IsNullOrWhiteSpace(name) ? "none" : name;
        }
    }
}
