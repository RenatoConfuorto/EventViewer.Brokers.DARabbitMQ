using System;
using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Extracts the event codes (spec 6.3): active numeric object-like #defines whose name starts with one of the
    /// configured prefixes, excluding the *_DIM dimensions and the L2_ACTIVE / L2_NOTACTIVE flags.
    /// </summary>
    internal static class EventCodeExtractor
    {
        private static readonly HashSet<string> ExcludedNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "L2_ACTIVE", "L2_NOTACTIVE"
        };

        /// <summary>
        /// Returns the event defines in source order. A code that cannot be evaluated because of a missing constant is
        /// reported in <paramref name="missing"/> and left out.
        /// </summary>
        public static List<EventDefine> Extract(MacroTable macros, IList<string> prefixes, ExpressionEvaluator evaluator,
            MissingDefinitionCollector missing, List<AnalysisDiagnostic> diagnostics)
        {
            var events = new List<EventDefine>();
            List<string> activePrefixes = (prefixes ?? new List<string>()).Where(p => !string.IsNullOrEmpty(p)).ToList();
            foreach (MacroDefinition macro in macros.All)
            {
                if (!activePrefixes.Any(p => macro.Name.StartsWith(p, StringComparison.Ordinal))
                    || macro.Name.EndsWith("_DIM", StringComparison.Ordinal) || ExcludedNames.Contains(macro.Name)
                    || macro.IsFunctionLike || macro.Body.Count == 0)
                {
                    continue;
                }

                ExpressionResult value = evaluator.Evaluate(macro.Body, macro.DefinedAt, false);
                if (value.Error != null)
                {
                    diagnostics.Add(new AnalysisDiagnostic
                    {
                        Severity = DiagnosticSeverity.Info,
                        Message = "#define " + macro.Name + " is not an integer constant (" + value.Error
                                  + "): not an event code.",
                        File = macro.File,
                        Line = macro.Line
                    });
                    continue;
                }

                if (!value.Success)
                {
                    foreach (string name in value.MissingConstants)
                    {
                        string key = missing.Add(MissingDefinitionKind.Constant, name, macro.File, macro.Line, null);
                        missing.AddAffectedEvent(key, macro.Name);
                    }

                    foreach (string name in value.MissingTypes)
                    {
                        string key = missing.Add(MissingDefinitionKind.Type, name, macro.File, macro.Line, null);
                        missing.AddAffectedEvent(key, macro.Name);
                    }

                    continue;
                }

                events.Add(new EventDefine
                {
                    DefineName = macro.Name,
                    Code = value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    File = macro.File,
                    Line = macro.Line,
                    Comment = macro.Comment,
                    Origin = CodeLinkOrigin.None
                });
            }

            return events;
        }
    }
}
