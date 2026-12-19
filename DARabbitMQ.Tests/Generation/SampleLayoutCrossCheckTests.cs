using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Merge;
using DARabbitMQ.Common.Definitions.Plc;
using DARabbitMQ.Tests.Support;
using EventViewer.Contract.Helpers;
using Library_DARabbitMQ.Generation;
using Xunit;

namespace DARabbitMQ.Tests.Generation
{
    /// <summary>
    /// Layout of the samples checked against the CLR marshaller: the analyzer offsets/sizes, then the whole pipeline
    /// (merge, plan, generated assembly) for pack 1 and 8.
    /// </summary>
    public class SampleLayoutCrossCheckTests
    {
        private static readonly int[] Packs = { 1, 2, 4, 8, 16 };

        [Fact]
        public void AnalyzerLayout_MatchesMarshal_ForEveryPack()
        {
            AnalysisResult r = SampleAnalysis.WithManualDefinitions;
            var code = new StringBuilder("using System; using System.Runtime.InteropServices;\n");
            foreach (int p in Packs)
                foreach (StructDefinition s in r.Structs)
                {
                    code.AppendFormat("[StructLayout(LayoutKind.Sequential, Pack = {0})] public struct {1} {{\n", p, Name(s.Name, p));
                    foreach (StructFieldDefinition f in s.Fields)
                    {
                        int count = f.Dimensions.Aggregate(1, (a, b) => a * b);
                        string type = f.Kind == FieldPrimitiveKind.Struct ? Name(f.NestedStructName, p) : CsType(f.Kind);
                        if (f.Dimensions.Count > 0)
                            code.AppendFormat("  [MarshalAs(UnmanagedType.ByValArray, SizeConst = {0})] public {1}[] f_{2};\n", count, type, f.Name);
                        else
                            code.AppendFormat("  public {0} f_{1};\n", type, f.Name);
                    }
                    code.Append("}\n");
                }

            CompilerResults cr;
            using (var provider = new Microsoft.CSharp.CSharpCodeProvider())
            {
                var options = new CompilerParameters { GenerateInMemory = true };
                options.ReferencedAssemblies.Add("System.dll");
                cr = provider.CompileAssemblyFromSource(options, code.ToString());
            }
            Assert.False(cr.Errors.HasErrors, string.Join("\n", cr.Errors.Cast<CompilerError>().Take(5)));

            var failures = new List<string>();
            foreach (int p in Packs)
                foreach (StructDefinition s in r.Structs)
                {
                    // #pragma pack of the struct is ignored here: the analyzer gives the size for every pack
                    Type t = cr.CompiledAssembly.GetType(Name(s.Name, p));
                    if (Marshal.SizeOf(t) != s.SizeByPack[p])
                        failures.Add(s.Name + " p" + p + " size " + s.SizeByPack[p] + " vs " + Marshal.SizeOf(t));
                    foreach (StructFieldDefinition f in s.Fields)
                    {
                        int off = (int)Marshal.OffsetOf(t, "f_" + f.Name);
                        if (off != f.OffsetByPack[p])
                            failures.Add(s.Name + "." + f.Name + " p" + p + " offset " + f.OffsetByPack[p] + " vs " + off);
                    }
                }
            Assert.Empty(failures);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(8)]
        public void Pipeline_GeneratedTypesMatchTheAnalyzer(int pack)
        {
            AnalysisResult an = SampleAnalysis.WithManualDefinitions;
            var structs = an.Structs.ToDictionary(s => s.Name);
            var cust = new AreaCustomizations();
            AssignmentModel model = EventAssignmentMerger.Merge(an, cust, null, pack);

            // Duplicate codes 2121 and 5555: keep the first event of each.
            var duplicates = model.Events.Where(r => r.Import).GroupBy(r => EventCodeHelper.Normalize(r.Code)).Where(g => g.Count() > 1).ToList();
            Assert.Equal(new[] { "2121", "5555" }, duplicates.Select(g => g.Key).OrderBy(k => k));
            Assert.All(model.Events.Where(r => duplicates.Any(g => g.Contains(r))), r => Assert.Equal(EventRowStatus.CodeConflict, r.Status));
            foreach (var g in duplicates)
                foreach (EventRow r in g.Skip(1))
                    r.Import = false;
            InconsistencyDetector.Apply(model.Events);
            Assert.DoesNotContain(model.Events, r => r.Status == EventRowStatus.CodeConflict);

            GenerationPlan plan;
            IList<Inconsistency> inconsistencies;
            string area = "Samples P" + pack + " " + Guid.NewGuid().ToString("N").Substring(0, 6);
            Assert.True(GenerationPlanBuilder.TryBuild(area, model, an, cust, out plan, out inconsistencies),
                string.Join(" | ", inconsistencies.Select(i => i.Message)));
            Assert.Equal(an.Events.Count - 2, plan.Events.Count);

            using (var dir = new TempDirectory())
            {
                string dll = Path.Combine(dir.Path, "ComDefs_" + area + ".dll");
                GenerationOutcome o = DefinitionsBuilder.Build(plan, dll);
                Assert.True(o.Success, string.Join(" | ", o.CompilerErrors.Take(5)));
                Assert.Empty(o.SkippedEvents);
                Assert.Equal(plan.Events.Count(e => e.StructName != null), o.GeneratedEvents.Count);
                Assert.Equal(plan.Events.Count(e => e.StructName == null), o.RawOnlyEvents.Count);

                Assembly asm = Assembly.Load(File.ReadAllBytes(dll));
                string suffix = area.Replace(' ', '_');
                Type comDefs = asm.GetType("EventViewer.MessagesDef.ComDefs_" + suffix);
                var messages = (Dictionary<Type, string>)comDefs.GetField("MESSAGES_" + suffix).GetValue(null);
                var codes = (Dictionary<string, Type>)comDefs.GetField("CODES_" + suffix).GetValue(null);
                var names = (Dictionary<string, string>)comDefs.GetField("EVENT_NAMES_" + suffix).GetValue(null);
                Assert.Equal(pack, (int)comDefs.GetField("PACK_" + suffix).GetValue(null));
                Assert.Equal(plan.Events.Count, names.Count);
                Assert.Equal(o.GeneratedEvents.Count, codes.Count);
                Assert.Equal(o.GeneratedEvents.Count, messages.Count);
                foreach (PlannedEvent e in plan.Events)
                {
                    Assert.Equal(e.EventName, names[e.Code]);
                    if (e.StructName == null)
                    {
                        Assert.False(codes.ContainsKey(e.Code));
                        continue;
                    }
                    Type t = codes[e.Code];
                    Assert.Equal(e.TypeName, t.Name);
                    Assert.Equal(e.EventName, messages[t]);
                }

                // L1L2 events with a struct are generated as the PLC buffer envelope (ATT-007): the size of the type is
                // the size shown in the popup row.
                var importedRows = model.Events.Where(r => r.Import && r.DefineName != null).ToDictionary(r => r.DefineName);
                var envelopes = plan.Events.Where(e => e.StructName != null && e.PlcBuffer)
                    .ToDictionary(e => e.TypeName, e => PlcEnvelope.Build(e.TypeName, structs[e.StructName], e.BufferCount));
                Assert.Equal(plan.Events.Count(e => e.StructName != null && e.DefineName.StartsWith("L1L2_")), envelopes.Count);
                Assert.True(envelopes.Count > 10);
                var evMap = plan.Events.Where(e => e.StructName != null).ToDictionary(e => e.TypeName, e => e.StructName);
                var failures = new List<string>();
                int arrays = 0;
                foreach (Type t in asm.GetTypes().Where(t => t.IsValueType && !t.IsEnum))
                {
                    string cName;
                    if (!evMap.TryGetValue(t.Name, out cName))
                        cName = t.Name;
                    StructDefinition def;
                    if (!envelopes.TryGetValue(t.Name, out def) && !structs.TryGetValue(cName, out def))
                    {
                        failures.Add("no definition for " + t.Name);
                        continue;
                    }
                    int expected = def.SizeByPack[envelopes.ContainsKey(t.Name) ? pack : def.PragmaPack ?? pack];
                    if (importedRows.ContainsKey(t.Name) && importedRows[t.Name].SizeByPack[pack] != expected)
                        failures.Add(t.Name + " row size " + importedRows[t.Name].SizeByPack[pack] + " vs " + expected);
                    if (Marshal.SizeOf(t) != expected)
                        failures.Add(t.Name + " size " + Marshal.SizeOf(t) + " vs " + expected);
                    foreach (PropertyInfo p in t.GetProperties().Where(p => p.PropertyType.IsArray || p.PropertyType == typeof(string)))
                    {
                        arrays++;
                        if (Utils.GetArrayPropertyLength(p) <= 0)
                            failures.Add(t.Name + "." + p.Name + " length");
                    }
                }
                Assert.Empty(failures);
                Assert.True(arrays > 100);

                // Multi-dimensional arrays are split as DAMS: T name[R][C] -> Name_0 ... Name_{R-1}, each of C elements
                int split = 0;
                foreach (Type t in asm.GetTypes().Where(t => t.IsValueType && !t.IsEnum && !envelopes.ContainsKey(t.Name)))
                {
                    string cName;
                    if (!evMap.TryGetValue(t.Name, out cName))
                        cName = t.Name;
                    foreach (StructFieldDefinition f in structs[cName].Fields.Where(f => f.Dimensions.Count == 2))
                    {
                        string baseName = char.ToUpperInvariant(f.Name[0]) + f.Name.Substring(1);
                        int rows = f.Dimensions[0];
                        for (int i = 0; i < rows; i++)
                        {
                            PropertyInfo p = t.GetProperty(baseName + "_" + i);
                            Assert.True(p != null, t.Name + "." + baseName + "_" + i);
                            Assert.Equal(f.Dimensions[1], Utils.GetArrayPropertyLength(p));
                        }
                        Assert.Null(t.GetProperty(baseName + "_" + rows));
                        Assert.Null(t.GetProperty(baseName));
                        split++;
                    }
                }
                Assert.True(split > 0);
            }
        }

        private static string Name(string name, int pack)
        {
            return "S_" + name + "_P" + pack;
        }

        private static string CsType(FieldPrimitiveKind k)
        {
            switch (k)
            {
                case FieldPrimitiveKind.Int8: return "sbyte";
                case FieldPrimitiveKind.UInt8:
                case FieldPrimitiveKind.Char:
                case FieldPrimitiveKind.Bool8: return "byte";
                case FieldPrimitiveKind.Int16: return "short";
                case FieldPrimitiveKind.UInt16: return "ushort";
                case FieldPrimitiveKind.Int32: return "int";
                case FieldPrimitiveKind.UInt32: return "uint";
                case FieldPrimitiveKind.Int64: return "long";
                case FieldPrimitiveKind.UInt64: return "ulong";
                case FieldPrimitiveKind.Float32: return "float";
                case FieldPrimitiveKind.Float64: return "double";
            }
            throw new InvalidOperationException(k.ToString());
        }
    }
}
