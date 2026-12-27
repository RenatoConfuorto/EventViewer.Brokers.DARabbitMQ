using System.IO;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Tests.Support;
using Library_DARabbitMQ.Parsing;
using Xunit;

namespace DARabbitMQ.Tests.Parsing
{
    public class PreprocessorTests
    {
        [Fact]
        public void Conditionals_SelectTheActiveBranch()
        {
            var r = HeaderFixture.Analyze(string.Join("\n",
                "#define A 4", "#define B (A*2+1)",
                "#if B > 8 && !defined(ZZZ)", "#define C 3", "#elif 1", "#define C 99", "#else", "#define C 100", "#endif",
                "#ifdef ZZZ", "struct Hidden_T { int a; };", "#endif",
                "#ifndef ZZZ", "struct Shown_T { int a[C]; };", "#endif",
                "#if 0", "#if 1", "struct Nested_T { int a; };", "#endif", "#endif"));
            Assert.Equal(new[] { "Shown_T" }, r.Structs.Select(s => s.Name));
            Assert.Equal(new[] { 3 }, r.Struct("Shown_T").Field("a").Dimensions);
        }

        [Fact]
        public void Undef_HidesTheMacro()
        {
            var r = HeaderFixture.Analyze("#define N 2\n#undef N\n#define N 5\nstruct S_T { char c[N]; };");
            Assert.Equal(new[] { 5 }, r.Struct("S_T").Field("c").Dimensions);
        }

        [Fact]
        public void QuotedInclude_IsResolvedFromTheFolderAndTheIncludeDirectories()
        {
            using (var dir = new TempDirectory())
            {
                dir.Write("inc\\other.h", "#pragma once\n#define LEN 6\nstruct Inc_T { char c[LEN]; };");
                dir.Write("src\\local.h", "#define LOCAL 2");
                string main = dir.Write("src\\main.h", "#include \"local.h\"\n#include \"other.h\"\n#include \"other.h\"\n#include <windows.h>\nstruct Main_T { Inc_T i; int a[LOCAL]; };");
                var request = new AnalysisRequest { SourcePaths = { main }, IncludeDirectories = { Path.Combine(dir.Path, "inc") } };
                var r = HeaderAnalyzer.Analyze(request);
                Assert.True(r.Struct("Main_T").IsComplete);
                Assert.Equal(6 + 2 * 4, r.Struct("Main_T").SizeByPack[1]);
                Assert.Equal(1, r.Structs.Count(s => s.Name == "Inc_T"));
                Assert.Contains(r.Files, f => f.Path.EndsWith("other.h") && f.IsIncluded);
                Assert.DoesNotContain(r.Missing, m => m.Kind == MissingDefinitionKind.IncludedFile);
            }
        }

        [Fact]
        public void UnresolvedQuotedInclude_IsAMissingIncludedFile()
        {
            var r = HeaderFixture.Analyze("#include \"nofile.h\"\nstruct A_T { int a; };");
            var m = Assert.Single(r.Missing, x => x.Kind == MissingDefinitionKind.IncludedFile);
            Assert.Equal("nofile.h", m.Name);
            Assert.Equal(1, m.Line);
        }

        [Fact]
        public void PragmaPack_PushPopStack()
        {
            var r = HeaderFixture.Analyze(string.Join("\n",
                "#pragma pack(push, 1)", "struct P1_T { char c; int i; };",
                "#pragma pack(push, 2)", "struct P2_T { char c; int i; };",
                "#pragma pack(pop)", "struct P1b_T { char c; int i; };",
                "#pragma pack(pop)", "struct Natural_T { char c; int i; };",
                "#pragma pack(4)", "struct P4_T { char c; double d; };", "#pragma pack()", "struct Reset_T { char c; double d; };"));
            Assert.Equal(1, r.Struct("P1_T").PragmaPack);
            Assert.Equal(2, r.Struct("P2_T").PragmaPack);
            Assert.Equal(1, r.Struct("P1b_T").PragmaPack);
            Assert.Null(r.Struct("Natural_T").PragmaPack);
            Assert.Equal(4, r.Struct("P4_T").PragmaPack);
            Assert.Null(r.Struct("Reset_T").PragmaPack);
            Assert.Equal(5, r.Struct("P1_T").SizeByPack[8]);
            Assert.Equal(6, r.Struct("P2_T").SizeByPack[8]);
            Assert.Equal(8, r.Struct("Natural_T").SizeByPack[8]);
            Assert.Equal(5, r.Struct("Natural_T").SizeByPack[1]);
            Assert.Equal(12, r.Struct("P4_T").SizeByPack[8]);
            Assert.Equal(16, r.Struct("Reset_T").SizeByPack[8]);
        }

        [Fact]
        public void PragmaPackPopWithoutPush_IsAWarning()
        {
            var r = HeaderFixture.Analyze("#pragma pack(pop)\nstruct A_T { int a; };");
            Assert.Contains(r.Diagnostics, d => d.Severity == DiagnosticSeverity.Warning && d.Message.Contains("pop"));
        }
    }
}
