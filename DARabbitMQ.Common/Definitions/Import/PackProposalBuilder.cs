using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;

namespace DARabbitMQ.Common.Definitions.Import
{
    /// <summary>
    /// Chooses the Pack proposed in the "Event assignment" popup (spec 6.2, ATT-004): the value saved with the area
    /// settings; otherwise the value of the .vcxproj files when they all agree; otherwise, when they differ, the most
    /// frequent value (the user chooses); otherwise the MSVC default 8. A saved value is never replaced: different
    /// .vcxproj values only produce a warning.
    /// </summary>
    public static class PackProposalBuilder
    {
        /// <summary>
        /// Default Pack (MSVC default).
        /// </summary>
        public const int DefaultPack = 8;

        /// <summary>
        /// Values accepted for Pack.
        /// </summary>
        public static readonly IReadOnlyList<int> ValidValues = new[] { 1, 2, 4, 8, 16 };

        /// <summary>
        /// True for 1, 2, 4, 8, 16.
        /// </summary>
        public static bool IsValid(int value)
        {
            return ValidValues.Contains(value);
        }

        /// <summary>
        /// Builds the proposal from the saved value and the candidates of the analysis.
        /// </summary>
        public static PackProposal Build(int? savedPack, string savedSource, IEnumerable<PackCandidate> candidates)
        {
            List<PackCandidate> list = candidates == null
                ? new List<PackCandidate>()
                : candidates.Where(c => c != null && IsValid(c.Value)).ToList();
            var proposal = new PackProposal
            {
                CandidateDescriptions = list.Select(Describe).ToList()
            };
            List<int> distinct = list.Select(c => c.Value).Distinct().OrderBy(v => v).ToList();
            proposal.CandidatesDiffer = distinct.Count > 1;

            if (savedPack.HasValue && IsValid(savedPack.Value))
            {
                proposal.Value = savedPack.Value;
                proposal.Source = string.IsNullOrWhiteSpace(savedSource)
                    ? "saved area settings"
                    : "saved area settings (" + savedSource + ")";
                List<int> different = distinct.Where(v => v != savedPack.Value).ToList();
                if (different.Count > 0)
                {
                    proposal.Warning = string.Format(CultureInfo.InvariantCulture,
                        "The .vcxproj files report Pack {0}, different from the saved value {1}: the saved value is " +
                        "kept, change it if needed.",
                        string.Join(", ", distinct), savedPack.Value);
                }
                return proposal;
            }

            if (distinct.Count == 1)
            {
                proposal.Value = distinct[0];
                proposal.Source = string.Join(", ", list.Select(c => FileName(c.File)).Distinct());
                return proposal;
            }

            if (distinct.Count > 1)
            {
                proposal.Value = list.GroupBy(c => c.Value)
                    .OrderByDescending(g => g.Count())
                    .ThenBy(g => g.Key == DefaultPack ? 0 : 1)
                    .First().Key;
                proposal.Source = "most frequent .vcxproj value";
                proposal.Warning = string.Format(CultureInfo.InvariantCulture,
                    "The .vcxproj files report different Pack values ({0}): choose the one of the project that " +
                    "compiles these headers.", string.Join(", ", distinct));
                return proposal;
            }

            proposal.Value = DefaultPack;
            proposal.Source = "default (MSVC)";
            return proposal;
        }

        private static string Describe(PackCandidate c)
        {
            return string.Format(CultureInfo.InvariantCulture, "Pack {0}: {1} [{2}|{3}]", c.Value, FileName(c.File),
                c.Configuration, c.Platform);
        }

        private static string FileName(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return "?";
            try
            {
                return Path.GetFileName(path);
            }
            catch (ArgumentException)
            {
                return path;
            }
        }
    }
}
