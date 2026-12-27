using System;
using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Assignment;

namespace DARabbitMQ.Common.Definitions.Merge
{
    /// <summary>
    /// Blocking inconsistencies of the "Event assignment" popup (spec 6.4, 6.7). Only imported, not deleted rows
    /// are checked. Event names are compared trimmed and case-insensitively (two names differing only by case are
    /// indistinguishable for the user); C# type names are compared case-sensitively. The same struct used by
    /// different codes is not an inconsistency.
    /// </summary>
    public static class InconsistencyDetector
    {
        /// <summary>
        /// Key of a row: the #define name, or the C# type name for manual events (spec 6.8).
        /// </summary>
        public static string GetRowKey(EventRow row)
        {
            if (row == null)
                return null;
            return row.IsManual ? EventTypeNaming.GetTypeName(row) : row.DefineName;
        }

        /// <summary>
        /// True when the row takes part in the generation checks.
        /// </summary>
        public static bool IsChecked(EventRow row)
        {
            return row != null && row.Import && !row.IsDeleted;
        }

        /// <summary>
        /// Finds the inconsistencies among the imported rows.
        /// </summary>
        public static IList<Inconsistency> Detect(IEnumerable<EventRow> rows)
        {
            return DetectCore(rows, null);
        }

        /// <summary>
        /// Recomputes the inconsistencies and writes them on the rows: every row gets its own list, the status
        /// goes back to <see cref="EventRow.MergeStatus"/> and becomes CodeConflict for rows sharing a code.
        /// Call it after every edit of the popup.
        /// </summary>
        public static IList<Inconsistency> Apply(IEnumerable<EventRow> rows)
        {
            List<EventRow> list = rows == null ? new List<EventRow>() : rows.Where(r => r != null).ToList();
            var byRow = new Dictionary<EventRow, List<Inconsistency>>();
            IList<Inconsistency> result = DetectCore(list, byRow);
            foreach (EventRow row in list)
            {
                List<Inconsistency> own;
                row.Inconsistencies = byRow.TryGetValue(row, out own) ? own : new List<Inconsistency>();
                row.Status = row.Inconsistencies.Any(i => i.Kind == InconsistencyKind.DuplicateCode)
                    ? EventRowStatus.CodeConflict
                    : row.MergeStatus;
            }
            return result;
        }

        private static IList<Inconsistency> DetectCore(IEnumerable<EventRow> rows,
            Dictionary<EventRow, List<Inconsistency>> byRow)
        {
            var result = new List<Inconsistency>();
            if (rows == null)
                return result;
            List<EventRow> checkedRows = rows.Where(IsChecked).ToList();

            foreach (EventRow row in checkedRows)
            {
                string label = Describe(row);
                if (!EventCodeHelper.IsValid(row.Code))
                {
                    string message = string.IsNullOrWhiteSpace(row.Code)
                        ? string.Format("Event {0} has no code: the message cannot be recognized.", label)
                        : string.Format("Event {0} has an invalid code '{1}'.", label, row.Code);
                    Add(result, byRow, InconsistencyKind.ManualMissingCode, message, new[] { row });
                }
                if (string.IsNullOrWhiteSpace(row.EventName))
                {
                    Add(result, byRow, InconsistencyKind.ManualMissingName,
                        string.Format("Event {0} has no name.", label), new[] { row });
                }
            }

            foreach (IGrouping<string, EventRow> group in checkedRows
                .Where(r => EventCodeHelper.IsValid(r.Code))
                .GroupBy(r => EventCodeHelper.Normalize(r.Code), StringComparer.Ordinal))
            {
                if (group.Count() < 2)
                    continue;
                Add(result, byRow, InconsistencyKind.DuplicateCode,
                    string.Format("Code {0} is used by {1} imported events ({2}): disable Import on all but one.",
                        group.Key, group.Count(), string.Join(", ", group.Select(Describe))),
                    group);
            }

            foreach (IGrouping<string, EventRow> group in checkedRows
                .Where(r => !string.IsNullOrWhiteSpace(r.EventName))
                .GroupBy(r => r.EventName.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                if (group.Count() < 2)
                    continue;
                Add(result, byRow, InconsistencyKind.DuplicateName,
                    string.Format("Event name '{0}' is used by {1} imported events (case is ignored).",
                        group.Key, group.Count()),
                    group);
            }

            foreach (IGrouping<string, EventRow> group in checkedRows
                .GroupBy(EventTypeNaming.GetTypeName, StringComparer.Ordinal))
            {
                if (group.Count() < 2)
                    continue;
                Add(result, byRow, InconsistencyKind.DuplicateTypeName,
                    string.Format("C# type name '{0}' is produced by {1} imported events.", group.Key, group.Count()),
                    group);
            }

            return result;
        }

        private static void Add(List<Inconsistency> result, Dictionary<EventRow, List<Inconsistency>> byRow,
            InconsistencyKind kind, string message, IEnumerable<EventRow> involved)
        {
            List<EventRow> rows = involved.ToList();
            var inconsistency = new Inconsistency
            {
                Kind = kind,
                Message = message,
                RelatedKeys = rows.Select(GetRowKey).ToList()
            };
            result.Add(inconsistency);
            if (byRow == null)
                return;
            foreach (EventRow row in rows)
            {
                List<Inconsistency> own;
                if (!byRow.TryGetValue(row, out own))
                {
                    own = new List<Inconsistency>();
                    byRow[row] = own;
                }
                own.Add(inconsistency);
            }
        }

        private static string Describe(EventRow row)
        {
            if (!string.IsNullOrWhiteSpace(row.EventName))
                return row.EventName.Trim();
            if (!string.IsNullOrWhiteSpace(row.DefineName))
                return row.DefineName;
            return EventTypeNaming.GetTypeName(row);
        }
    }
}
