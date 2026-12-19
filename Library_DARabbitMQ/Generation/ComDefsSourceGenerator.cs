using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

using DARabbitMQ.Common.Constants;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Plc;

namespace Library_DARabbitMQ.Generation
{
    /// <summary>
    /// Builds the C# source of the message definitions assembly of an area (design document §6, "contratto di uscita"):
    /// <code>
    /// namespace EventViewer.MessagesDef {
    ///   public class ComDefs_&lt;A&gt; {
    ///     nested structs ...; one struct per event ...;
    ///     public static readonly Dictionary&lt;Type, string&gt; MESSAGES_&lt;A&gt;;    // type → event name
    ///     public static readonly Dictionary&lt;string, Type&gt; CODES_&lt;A&gt;;       // code → type
    ///     public static readonly Dictionary&lt;string, string&gt; EVENT_NAMES_&lt;A&gt;; // code → name, every event
    ///     public const int PACK_&lt;A&gt; = P;
    ///     public static readonly HashSet&lt;string&gt; SWAP_&lt;A&gt;;               // codes in PLC byte order
    ///   } }
    /// </code>
    /// An event with the PLC buffer flag (ATT-007) is generated as the envelope of <see cref="PlcEnvelope"/>: six
    /// WORD header fields, <c>Items</c> (ByValArray of N body structs, the body generated as nested type) and the
    /// trailer WORD.
    /// The source is C# 5 (CodeDom compiler). Every framework type is written with <c>global::</c>, so a C struct
    /// named like a framework type (<c>Type</c>, <c>Description</c>, ...) cannot hide it.
    /// </summary>
    internal static class ComDefsSourceGenerator
    {
        /// <summary>
        /// Suffix of a nested struct whose C name is already used by an event type (or another generated name).
        /// </summary>
        public const string NestedStructSuffix = "_Struct";

        private static readonly HashSet<int> ValidPacks = new HashSet<int> { 1, 2, 4, 8, 16 };

        /// <summary>
        /// Generates the source of <paramref name="plan"/>. Events whose struct is missing, incomplete or unsupported
        /// are returned in <paramref name="skipped"/>: they are not generated as types but keep their name in
        /// EVENT_NAMES (they arrive as RawMessage). Throws <see cref="ArgumentException"/> for an invalid plan.
        /// </summary>
        public static string Generate(GenerationPlan plan, out IList<SkippedEvent> skipped)
        {
            IList<string> warnings;
            return Generate(plan, out skipped, out warnings);
        }

        /// <summary>
        /// As <see cref="Generate(GenerationPlan, out IList{SkippedEvent})"/>, also returning the warnings (duplicate
        /// codes or struct names ignored).
        /// </summary>
        public static string Generate(GenerationPlan plan, out IList<SkippedEvent> skipped, out IList<string> warnings)
        {
            if (plan == null)
                throw new ArgumentNullException("plan");
            if (!ValidPacks.Contains(plan.Pack))
                throw new ArgumentException("Invalid Pack " + plan.Pack + ": expected 1, 2, 4, 8 or 16.", "plan");

            skipped = new List<SkippedEvent>();
            warnings = new List<string>();
            string area = plan.Area;
            string className = GeneratedAssemblyCnst.ComDefsClassName(area);

            Dictionary<string, StructDefinition> structs = IndexStructs(plan, warnings);

            // Names already taken inside ComDefs_<A> (a nested type cannot have the name of a member).
            var usedNames = new HashSet<string>(StringComparer.Ordinal)
            {
                className,
                GeneratedAssemblyCnst.MessagesField(area),
                GeneratedAssemblyCnst.CodesField(area),
                GeneratedAssemblyCnst.EventNamesField(area),
                GeneratedAssemblyCnst.PackConst(area),
                GeneratedAssemblyCnst.SwapField(area)
            };

            var validation = new Dictionary<string, string>(StringComparer.Ordinal);
            var generated = new List<PlannedEvent>();
            foreach (PlannedEvent ev in plan.Events)
            {
                if (ev == null || string.IsNullOrWhiteSpace(ev.StructName))
                    continue;

                string problem = Validate(ev.StructName, structs, validation, new Stack<string>());
                if (problem == null && !IdentifierHelper.IsValidIdentifier(ev.TypeName))
                    problem = "the type name '" + ev.TypeName + "' is not a valid C# identifier";
                if (problem == null && usedNames.Contains(ev.TypeName))
                    problem = "the type name '" + ev.TypeName + "' is already used in the generated assembly";

                if (problem != null)
                {
                    skipped.Add(new SkippedEvent { EventName = ev.EventName, Reason = problem });
                    continue;
                }
                usedNames.Add(ev.TypeName);
                generated.Add(ev);
            }

            // Nested structs: generated once each, in order of first use, under their C name.
            var nestedNames = new Dictionary<string, string>(StringComparer.Ordinal);
            var nestedOrder = new List<string>();
            var eventDefinitions = new Dictionary<PlannedEvent, StructDefinition>();
            foreach (PlannedEvent ev in generated)
            {
                StructDefinition def = EventDefinition(ev, structs[ev.StructName]);
                eventDefinitions.Add(ev, def);
                CollectNested(def, structs, nestedNames, nestedOrder, usedNames);
            }

            Func<string, string> resolve = name => nestedNames[name];

            var sb = new StringBuilder();
            sb.AppendLine("// <auto-generated>");
            sb.AppendLine("// Message definitions of the area " + CSharpLiteral.String(area) +
                          ", generated by the DARabbitMQ broker. Do not edit.");
            sb.AppendLine("// </auto-generated>");
            sb.Append("namespace ").AppendLine(GeneratedAssemblyCnst.NAMESPACE);
            sb.AppendLine("{");
            sb.Append("    public class ").AppendLine(className);
            sb.AppendLine("    {");

            foreach (string cName in nestedOrder)
            {
                StructDefinition def = structs[cName];
                StructSourceWriter.Write(sb, "        ", nestedNames[cName], def, PackOf(def, plan), resolve);
                sb.AppendLine();
            }

            foreach (PlannedEvent ev in generated)
            {
                StructDefinition def = eventDefinitions[ev];
                StructSourceWriter.Write(sb, "        ", ev.TypeName, def, ev.PlcBuffer ? plan.Pack : PackOf(def, plan),
                    resolve);
                sb.AppendLine();
            }

            WriteDictionaries(sb, plan, generated, warnings);

            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static Dictionary<string, StructDefinition> IndexStructs(GenerationPlan plan, IList<string> warnings)
        {
            var structs = new Dictionary<string, StructDefinition>(StringComparer.Ordinal);
            if (plan.Analysis == null || plan.Analysis.Structs == null)
                return structs;

            foreach (StructDefinition def in plan.Analysis.Structs)
            {
                if (def == null || string.IsNullOrEmpty(def.Name))
                    continue;
                if (structs.ContainsKey(def.Name))
                {
                    warnings.Add("Struct '" + def.Name + "' is defined more than once: the first definition is used.");
                    continue;
                }
                structs.Add(def.Name, def);
            }
            return structs;
        }

        /// <summary>
        /// Returns null when the struct and every struct it contains can be generated, otherwise the reason.
        /// </summary>
        private static string Validate(string name, Dictionary<string, StructDefinition> structs,
            Dictionary<string, string> cache, Stack<string> path)
        {
            string cached;
            if (cache.TryGetValue(name, out cached))
                return cached;
            if (path.Contains(name))
                return "struct '" + name + "' contains itself";

            StructDefinition def;
            string problem = null;
            if (!structs.TryGetValue(name, out def))
                problem = "struct '" + name + "' not found";
            else if (def.IsUnsupported)
                problem = "struct '" + name + "' is not supported" + Detail(def.Problem);
            else if (!def.IsComplete)
                problem = "struct '" + name + "' is incomplete" + Detail(def.Problem);
            else if (def.Fields == null || def.Fields.Count == 0)
                problem = "struct '" + name + "' has no fields";
            else if (def.PragmaPack.HasValue && !ValidPacks.Contains(def.PragmaPack.Value))
                problem = "struct '" + name + "' has an invalid #pragma pack(" + def.PragmaPack.Value + ")";
            else
            {
                path.Push(name);
                foreach (StructFieldDefinition field in def.Fields)
                {
                    string nested = null;
                    if (field.Kind == FieldPrimitiveKind.Struct && !string.IsNullOrEmpty(field.NestedStructName))
                    {
                        string nestedProblem = Validate(field.NestedStructName, structs, cache, path);
                        if (nestedProblem != null)
                        {
                            problem = "struct '" + name + "', field '" + field.Name + "': " + nestedProblem;
                            break;
                        }
                        nested = field.NestedStructName;
                    }

                    FieldMapping mapping;
                    string fieldProblem;
                    if (!CSharpTypeMapper.TryMap(field, nested, out mapping, out fieldProblem))
                    {
                        problem = "struct '" + name + "': " + fieldProblem;
                        break;
                    }
                }
                path.Pop();
            }

            cache[name] = problem;
            return problem;
        }

        private static string Detail(string problem)
        {
            return string.IsNullOrWhiteSpace(problem) ? string.Empty : " (" + problem.Trim() + ")";
        }

        private static void CollectNested(StructDefinition def, Dictionary<string, StructDefinition> structs,
            Dictionary<string, string> nestedNames, List<string> nestedOrder, ISet<string> usedNames)
        {
            foreach (StructFieldDefinition field in def.Fields)
            {
                if (field.Kind != FieldPrimitiveKind.Struct || nestedNames.ContainsKey(field.NestedStructName))
                    continue;

                string name = IdentifierHelper.Sanitize(field.NestedStructName);
                if (!IdentifierHelper.IsValidIdentifier(name))
                    name = "_" + name; // C# keyword
                if (usedNames.Contains(name))
                    name += NestedStructSuffix;
                nestedNames.Add(field.NestedStructName, IdentifierHelper.MakeUnique(name, usedNames));
                nestedOrder.Add(field.NestedStructName);
                CollectNested(structs[field.NestedStructName], structs, nestedNames, nestedOrder, usedNames);
            }
        }

        /// <summary>
        /// Fields of the event type: the struct, or its PLC buffer envelope (laid out with the Pack of the area).
        /// </summary>
        private static StructDefinition EventDefinition(PlannedEvent ev, StructDefinition body)
        {
            return ev.PlcBuffer ? PlcEnvelope.Build(ev.TypeName, body, Math.Max(1, ev.BufferCount)) : body;
        }

        private static int PackOf(StructDefinition def, GenerationPlan plan)
        {
            return def.PragmaPack.HasValue ? def.PragmaPack.Value : plan.Pack;
        }

        private static void WriteDictionaries(StringBuilder sb, GenerationPlan plan, List<PlannedEvent> generated,
            IList<string> warnings)
        {
            string area = plan.Area;
            const string Dictionary = "global::System.Collections.Generic.Dictionary";
            const string Type = "global::System.Type";

            // MESSAGES_<A>: type → event name.
            sb.Append("        public static readonly ").Append(Dictionary).Append("<").Append(Type).Append(", string> ")
                .Append(GeneratedAssemblyCnst.MessagesField(area)).Append(" = new ").Append(Dictionary).Append("<")
                .Append(Type).AppendLine(", string>");
            sb.AppendLine("        {");
            foreach (PlannedEvent ev in generated)
            {
                sb.Append("            { typeof(").Append(IdentifierHelper.Escape(ev.TypeName)).Append("), ")
                    .Append(CSharpLiteral.String(ev.EventName)).AppendLine(" },");
            }
            sb.AppendLine("        };");
            sb.AppendLine();

            // CODES_<A>: code → type, generated events only.
            var codes = new HashSet<string>(StringComparer.Ordinal);
            sb.Append("        public static readonly ").Append(Dictionary).Append("<string, ").Append(Type).Append("> ")
                .Append(GeneratedAssemblyCnst.CodesField(area)).Append(" = new ").Append(Dictionary)
                .Append("<string, ").Append(Type).AppendLine(">");
            sb.AppendLine("        {");
            foreach (PlannedEvent ev in generated)
            {
                if (ev.Code == null || !codes.Add(ev.Code))
                    continue;
                sb.Append("            { ").Append(CSharpLiteral.String(ev.Code)).Append(", typeof(")
                    .Append(IdentifierHelper.Escape(ev.TypeName)).AppendLine(") },");
            }
            sb.AppendLine("        };");
            sb.AppendLine();

            // EVENT_NAMES_<A>: code → event name, every imported event.
            codes.Clear();
            sb.Append("        public static readonly ").Append(Dictionary).Append("<string, string> ")
                .Append(GeneratedAssemblyCnst.EventNamesField(area)).Append(" = new ").Append(Dictionary)
                .AppendLine("<string, string>");
            sb.AppendLine("        {");
            foreach (PlannedEvent ev in plan.Events)
            {
                if (ev == null)
                    continue;
                if (ev.Code == null)
                {
                    warnings.Add("Event '" + ev.EventName + "' has no code: it cannot be recognized.");
                    continue;
                }
                if (!codes.Add(ev.Code))
                {
                    warnings.Add("Code " + ev.Code + " is used by more than one event: event '" + ev.EventName +
                                 "' is ignored.");
                    continue;
                }
                sb.Append("            { ").Append(CSharpLiteral.String(ev.Code)).Append(", ")
                    .Append(CSharpLiteral.String(ev.EventName)).AppendLine(" },");
            }
            sb.AppendLine("        };");
            sb.AppendLine();

            sb.Append("        public const int ").Append(GeneratedAssemblyCnst.PackConst(area)).Append(" = ")
                .Append(plan.Pack.ToString(CultureInfo.InvariantCulture)).AppendLine(";");
            sb.AppendLine();

            // SWAP_<A>: codes in PLC byte order (ATT-007), every imported event with the flag (also the ones without
            // struct: they arrive as RawMessage with the payload unchanged).
            const string HashSet = "global::System.Collections.Generic.HashSet";
            codes.Clear();
            sb.Append("        public static readonly ").Append(HashSet).Append("<string> ")
                .Append(GeneratedAssemblyCnst.SwapField(area)).Append(" = new ").Append(HashSet)
                .AppendLine("<string>");
            sb.AppendLine("        {");
            foreach (PlannedEvent ev in plan.Events)
            {
                if (ev == null || !ev.Swap || ev.Code == null || !codes.Add(ev.Code))
                    continue;
                sb.Append("            ").Append(CSharpLiteral.String(ev.Code)).AppendLine(",");
            }
            sb.AppendLine("        };");
        }
    }
}
