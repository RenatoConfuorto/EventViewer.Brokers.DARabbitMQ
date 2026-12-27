using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Links event codes to structs (spec 6.3): (1) the last *_T identifier of the #define comment, if that struct
    /// exists; (2) otherwise the only struct whose normalized name equals the normalized #define name (upper case,
    /// trailing _T removed, underscores removed); (3) otherwise no struct.
    /// </summary>
    internal static class CodeStructLinker
    {
        private static readonly Regex StructInComment = new Regex(@"\b\w+_T\b", RegexOptions.Compiled);

        /// <summary>
        /// Sets AutoStructName and Origin of every event; a struct cited in a comment that does not exist is reported
        /// as a CommentStruct missing definition (informational when rule 2 resolves the event).
        /// </summary>
        public static void Link(IEnumerable<EventDefine> events, IList<StructDefinition> structs,
            Func<string, StructDefinition> findStruct, MissingDefinitionCollector missing,
            List<AnalysisDiagnostic> diagnostics)
        {
            ILookup<string, StructDefinition> byNormalizedName = structs.ToLookup(s => Normalize(s.Name));
            foreach (EventDefine define in events)
            {
                string cited = null;
                if (!string.IsNullOrEmpty(define.Comment))
                {
                    MatchCollection matches = StructInComment.Matches(define.Comment);
                    if (matches.Count > 0)
                    {
                        cited = matches[matches.Count - 1].Value;
                    }
                }

                StructDefinition byComment = cited != null ? findStruct(cited) : null;
                if (byComment != null)
                {
                    define.AutoStructName = byComment.Name;
                    define.Origin = CodeLinkOrigin.Comment;
                    continue;
                }

                List<StructDefinition> candidates = byNormalizedName[Normalize(define.DefineName)].ToList();
                if (candidates.Count == 1)
                {
                    define.AutoStructName = candidates[0].Name;
                    define.Origin = CodeLinkOrigin.Name;
                }
                else
                {
                    define.AutoStructName = null;
                    define.Origin = CodeLinkOrigin.None;
                    if (candidates.Count > 1)
                    {
                        diagnostics.Add(new AnalysisDiagnostic
                        {
                            Severity = DiagnosticSeverity.Warning,
                            Message = "Event " + define.DefineName + " matches several structs by name ("
                                      + string.Join(", ", candidates.Select(c => c.Name)) + "): not linked.",
                            File = define.File,
                            Line = define.Line
                        });
                    }
                }

                if (cited != null)
                {
                    bool resolved = define.Origin == CodeLinkOrigin.Name;
                    string key = missing.Add(MissingDefinitionKind.CommentStruct, cited, define.File, define.Line, null,
                        resolved);
                    if (!resolved)
                    {
                        missing.AddAffectedEvent(key, define.DefineName);
                    }
                }
            }
        }

        /// <summary>
        /// Upper case, trailing _T removed, underscores removed.
        /// </summary>
        public static string Normalize(string name)
        {
            string upper = name.ToUpperInvariant();
            if (upper.EndsWith("_T", StringComparison.Ordinal))
            {
                upper = upper.Substring(0, upper.Length - 2);
            }

            return upper.Replace("_", string.Empty);
        }
    }
}
