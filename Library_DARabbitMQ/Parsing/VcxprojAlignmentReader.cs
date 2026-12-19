using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Reads ItemDefinitionGroup/ClCompile/StructMemberAlignment from a .vcxproj for every configuration and platform
    /// (spec 6.2). A configuration without the element uses the MSVC default, 8. Values set in imported .props files or
    /// through /Zp in AdditionalOptions are not read.
    /// </summary>
    internal static class VcxprojAlignmentReader
    {
        /// <summary>
        /// Pack used when StructMemberAlignment is missing or Default.
        /// </summary>
        public const int DefaultPack = 8;

        private static readonly Regex ConditionRegex = new Regex(@"==\s*'([^'|]*)\|([^']*)'", RegexOptions.Compiled);

        /// <summary>
        /// Returns one candidate per configuration/platform.
        /// </summary>
        public static List<PackCandidate> Read(string path)
        {
            XDocument document = XDocument.Load(path);
            XNamespace ns = document.Root?.Name.Namespace ?? XNamespace.None;
            var candidates = new List<PackCandidate>();

            List<Tuple<string, string>> configurations = document.Descendants(ns + "ProjectConfiguration")
                .Select(e => Tuple.Create((string)e.Element(ns + "Configuration"), (string)e.Element(ns + "Platform")))
                .Where(t => t.Item1 != null)
                .ToList();

            List<XElement> groups = document.Descendants(ns + "ItemDefinitionGroup").ToList();
            int? unconditional = groups.Where(g => g.Attribute("Condition") == null)
                .Select(g => ReadAlignment(g, ns)).LastOrDefault(v => v.HasValue);

            var conditioned = new List<Tuple<string, string, int?>>();
            foreach (XElement group in groups.Where(g => g.Attribute("Condition") != null))
            {
                Match match = ConditionRegex.Match((string)group.Attribute("Condition"));
                if (match.Success)
                {
                    conditioned.Add(Tuple.Create(match.Groups[1].Value.Trim(), match.Groups[2].Value.Trim(),
                        ReadAlignment(group, ns)));
                }
            }

            if (configurations.Count == 0)
            {
                configurations = conditioned.Select(c => Tuple.Create(c.Item1, c.Item2)).Distinct().ToList();
            }

            foreach (Tuple<string, string> configuration in configurations)
            {
                int? value = conditioned
                    .Where(c => string.Equals(c.Item1, configuration.Item1, StringComparison.OrdinalIgnoreCase)
                                && string.Equals(c.Item2, configuration.Item2, StringComparison.OrdinalIgnoreCase))
                    .Select(c => c.Item3).LastOrDefault(v => v.HasValue);
                candidates.Add(new PackCandidate
                {
                    Value = value ?? unconditional ?? DefaultPack,
                    File = path,
                    Configuration = configuration.Item1,
                    Platform = configuration.Item2
                });
            }

            if (candidates.Count == 0)
            {
                candidates.Add(new PackCandidate { Value = unconditional ?? DefaultPack, File = path });
            }

            return candidates;
        }

        private static int? ReadAlignment(XElement group, XNamespace ns)
        {
            string text = group.Elements(ns + "ClCompile").Elements(ns + "StructMemberAlignment")
                .Select(e => e.Value.Trim()).LastOrDefault();
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            switch (text)
            {
                case "1Byte": return 1;
                case "2Bytes": return 2;
                case "4Bytes": return 4;
                case "8Bytes": return 8;
                case "16Bytes": return 16;
                default: return DefaultPack;
            }
        }
    }
}
