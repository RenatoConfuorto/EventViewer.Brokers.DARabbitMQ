using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Merge;
using Library_DARabbitMQ.Generation;
using Xunit;

namespace DARabbitMQ.Tests.Support
{
    /// <summary>
    /// Synthetic header with L1L2 / L2L1 / L2L2 events for the PLC swap and the PLC buffer envelope (ATT-007), and the
    /// whole pipeline (merge, plan, generated assembly) on it or on the samples.
    /// </summary>
    internal static class PlcFixture
    {
        public const string Header = @"
#define L1L2_ITEM_MSG      1100   // L1L2_ItemMsg_T
#define L1L2_ITEM_MSG_DIM  3
#define L1L2_ONE_MSG       1101   // L1L2_OneMsg_T
#define L1L2_NOSTRUCT      1102
#define L2L1_KINDS         1500   // L2L1_Kinds_T
#define L2L2_PLAIN         2000   // L2L2_Plain_T
struct L1L2_ItemMsg_T { int A; char S[3]; };
struct L1L2_OneMsg_T { double D; short W; };
struct Inner_T { int I; char S[5]; short W; };
struct L2L1_Kinds_T {
    unsigned char B; short S16; WORD U16; int I32; unsigned int U32; float F32;
    double F64; long long I64; char Even[4]; char Odd[5]; int Arr[2]; double DArr[2];
    struct Inner_T Nest; struct Inner_T NestArr[2]; bool Flag; unsigned char Bytes[3];
};
struct L2L2_Plain_T { int X; };
";

        private static readonly Lazy<AnalysisResult> _analysis = new Lazy<AnalysisResult>(() => HeaderFixture.Analyze(Header));

        public static AnalysisResult Analysis
        {
            get { return _analysis.Value; }
        }

        /// <summary>
        /// Merges, plans and compiles; the duplicate codes of the samples (2121, 5555) keep their first event.
        /// </summary>
        public static Assembly Generate(AnalysisResult analysis, AreaCustomizations customizations, int pack,
            out GenerationPlan plan, out AssignmentModel model)
        {
            customizations = customizations ?? new AreaCustomizations();
            model = EventAssignmentMerger.Merge(analysis, customizations, null, pack);
            foreach (IGrouping<string, EventRow> g in model.Events.Where(r => r.Import)
                         .GroupBy(r => EventCodeHelper.Normalize(r.Code)).Where(g => g.Count() > 1))
            {
                foreach (EventRow r in g.Skip(1))
                    r.Import = false;
            }
            InconsistencyDetector.Apply(model.Events);

            IList<Inconsistency> inconsistencies;
            string area = "Plc" + pack + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            Assert.True(GenerationPlanBuilder.TryBuild(area, model, analysis, customizations, out plan, out inconsistencies),
                string.Join(" | ", inconsistencies.Select(i => i.Message)));
            using (var dir = new TempDirectory())
            {
                string dll = Path.Combine(dir.Path, "ComDefs_" + area + ".dll");
                GenerationOutcome o = DefinitionsBuilder.Build(plan, dll);
                Assert.True(o.Success, string.Join(" | ", o.CompilerErrors.Take(5)));
                Assert.Empty(o.SkippedEvents);
                return Assembly.Load(File.ReadAllBytes(dll));
            }
        }

        public static Type ComDefs(Assembly assembly)
        {
            return assembly.GetTypes().Single(t => t.IsClass && t.Name.StartsWith("ComDefs_", StringComparison.Ordinal));
        }

        public static Type EventType(Assembly assembly, string typeName)
        {
            return ComDefs(assembly).GetNestedType(typeName);
        }

        /// <summary>
        /// Value of a property path ("Data.IN_COIL_NO", "Items[3].WIDTH").
        /// </summary>
        public static object Get(object value, string path)
        {
            foreach (string part in path.Split('.'))
            {
                string name = part;
                int index = -1;
                int bracket = part.IndexOf('[');
                if (bracket >= 0)
                {
                    name = part.Substring(0, bracket);
                    index = int.Parse(part.Substring(bracket + 1, part.Length - bracket - 2));
                }
                PropertyInfo p = value.GetType().GetProperty(name);
                Assert.True(p != null, "property " + name + " of " + value.GetType().Name);
                value = p.GetValue(value);
                if (index >= 0)
                    value = ((Array)value).GetValue(index);
            }
            return value;
        }
    }
}
