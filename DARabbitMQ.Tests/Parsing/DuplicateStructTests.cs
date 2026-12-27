using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Tests.Support;
using Library_DARabbitMQ.Parsing;
using Xunit;

namespace DARabbitMQ.Tests.Parsing
{
    public class DuplicateStructTests
    {
        private static AnalysisResult Analyze()
        {
            using (var dir = new TempDirectory())
            {
                dir.Write("a.h", "#pragma once\n#define L2L2_SAME 0x10 // goes with L2L2_Same_T\n#define L2L2_DIFF 0x11 // goes with L2L2_Diff_T\n"
                    + "#define L2L2_OUTER 0x12 // goes with L2L2_Outer_T\nstruct L2L2_Same_T { int a; short b; };\nstruct L2L2_Diff_T { int a; };\n"
                    + "struct L2L2_Outer_T { int x; L2L2_Diff_T inner; };\n");
                dir.Write("b.h", "#pragma once\nstruct L2L2_Same_T { int a; short b; };\nstruct L2L2_Diff_T { int a; double extra; };\nstruct L2L2_Diff_T { char z; };\n");
                return HeaderAnalyzer.Analyze(new AnalysisRequest { SourcePaths = { dir.Path } });
            }
        }

        [Fact]
        public void IdenticalDuplicate_IsReportedWithLocationAndAffectedEvent()
        {
            var r = Analyze();
            var dups = r.Missing.Where(m => m.Kind == MissingDefinitionKind.DuplicateStruct).ToList();
            Assert.Equal(2, dups.Count);
            var same = dups.Single(m => m.Name == "L2L2_Same_T");
            Assert.EndsWith("b.h", same.File);
            Assert.Equal(2, same.Line);
            Assert.Contains("identical", same.Details);
            Assert.DoesNotContain("DIFFERENT", same.Details);
            Assert.False(same.IsInformational);
            Assert.Equal(new[] { "L2L2_SAME" }, same.AffectedEvents);
        }

        [Fact]
        public void DifferentDuplicates_AreReportedOnceWithNestedAffectedEvents()
        {
            var r = Analyze();
            var diff = r.Missing.Single(m => m.Kind == MissingDefinitionKind.DuplicateStruct && m.Name == "L2L2_Diff_T");
            Assert.EndsWith("b.h", diff.File);
            Assert.Equal(3, diff.Line);
            Assert.Contains("DIFFERENT", diff.Details);
            Assert.Contains("line 4", diff.Details);
            Assert.Equal(new[] { "L2L2_DIFF", "L2L2_OUTER" }, diff.AffectedEvents.OrderBy(x => x));
        }

        [Fact]
        public void FirstDefinitionIsKept_AndEachRepetitionHasADiagnostic()
        {
            var r = Analyze();
            Assert.Single(r.Struct("L2L2_Diff_T").Fields);
            Assert.Equal(3, r.Diagnostics.Count(d => d.Message.Contains("Defined again")));
        }
    }
}
