using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Tests.Support;
using Library_DARabbitMQ.Parsing;
using Xunit;

namespace DARabbitMQ.Tests.Samples
{
    /// <summary>
    /// Golden values of the analysis of Material\Samples\EVN_DEFS.h (which includes COM_DEFS.h).
    /// </summary>
    public class SampleGoldenTests
    {
        [Fact]
        public void Structs_153_ThreeTypedef()
        {
            var r = SampleAnalysis.Plain;
            Assert.Equal(153, r.Structs.Count);
            Assert.Equal(3, r.Structs.Count(s => s.IsTypedef));
            Assert.Contains(r.Files, f => f.Path.EndsWith("COM_DEFS.h") && f.IsIncluded);
        }

        [Fact]
        public void Defines_252()
        {
            var request = SampleAnalysis.CreateRequest(false);
            var macros = new MacroTable();
            var pp = new Preprocessor(request, macros, new AnalysisResult(), new MissingDefinitionCollector());
            pp.ProcessRoot(SampleAnalysis.EvnDefs);
            Assert.Equal(252, macros.All.Count);
            Assert.Equal(87, macros.All.Count(m => m.File.EndsWith("EVN_DEFS.h")));
            Assert.Equal(165, macros.All.Count(m => m.File.EndsWith("COM_DEFS.h")));
        }

        [Theory]
        [InlineData("EVN_DEFS.h", 41, 11, 12)]
        [InlineData("COM_DEFS.h", 0, 20, 18)]
        public void EventLinks_ByOrigin(string file, int comment, int name, int none)
        {
            var events = SampleAnalysis.Plain.Events.Where(e => e.File.EndsWith(file)).ToList();
            Assert.Equal(comment, events.Count(e => e.Origin == CodeLinkOrigin.Comment));
            Assert.Equal(name, events.Count(e => e.Origin == CodeLinkOrigin.Name));
            Assert.Equal(none, events.Count(e => e.Origin == CodeLinkOrigin.None));
        }

        [Fact]
        public void Missing_ExactlyFourTypes_PlusInformationalCommentStruct()
        {
            var r = SampleAnalysis.Plain;
            var blocking = r.Missing.Where(m => !m.IsInformational).ToList();
            Assert.Equal(new[] { "ALPHA", "DATEINT", "LONGSTRING", "SHORTSTRING" }, blocking.Select(m => m.Name).OrderBy(n => n));
            Assert.All(blocking, m => Assert.Equal(MissingDefinitionKind.Type, m.Kind));
            var info = Assert.Single(r.Missing, m => m.IsInformational);
            Assert.Equal(MissingDefinitionKind.CommentStruct, info.Kind);
            Assert.Equal("L2L2_YSCoeff_T", info.Name);
            Assert.Equal("L2L2_YSCoeffRes_T", r.Events.Single(e => e.DefineName == "L2L2_YSCOEFF_RES").AutoStructName);
        }

        [Fact]
        public void DuplicateCodes_2121_And_5555()
        {
            var r = SampleAnalysis.Plain;
            var dups = r.Events.GroupBy(e => e.Code).Where(g => g.Count() > 1).ToDictionary(g => g.Key, g => g.Select(e => e.DefineName).OrderBy(n => n).ToArray());
            Assert.Equal(new[] { "2121", "5555" }, dups.Keys.OrderBy(k => k));
            Assert.Equal(new[] { "L2L2_OFFLINE_SETUP_FLAT_REQ", "L2L2_OFFLINE_SETUP_REQ_TM" }, dups["2121"]);
            Assert.Equal(new[] { "L2L2_AK_TREND_BUFFER_REAR", "L2L2_MILL_TREND_BUFFER" }, dups["5555"]);
            Assert.Equal(2, r.Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Warning && d.Message.Contains("used by several events")));
        }

        [Fact]
        public void WithManualDefinitions_AllComplete()
        {
            var r = SampleAnalysis.WithManualDefinitions;
            Assert.Equal(153, r.Structs.Count);
            Assert.All(r.Structs, s => Assert.True(s.IsComplete && !s.IsUnsupported, s.Name + ": " + s.Problem));
            Assert.DoesNotContain(r.Missing, m => !m.IsInformational);
        }

        [Theory]
        [InlineData("L2L2_IdentifRequest_T", 102, 104)]
        [InlineData("L2L2_ProductionEvent_T", 42, 44)]
        [InlineData("L2L2_CoilReport_T", 77664, 77664)]
        [InlineData("L2L2_RTCSimDataRes_T", 1320, 1320)]
        public void WithManualDefinitions_Sizes(string name, int pack1, int pack8)
        {
            var s = SampleAnalysis.WithManualDefinitions.Struct(name);
            Assert.Equal(pack1, s.SizeByPack[1]);
            Assert.Equal(pack8, s.SizeByPack[8]);
        }

        [Fact]
        public void WithManualDefinitions_13StructsDifferBetweenPack1AndNatural()
        {
            var diff = SampleAnalysis.WithManualDefinitions.Structs.Where(s => s.SizeByPack[1] != s.SizeByPack[8]).Select(s => s.Name).ToList();
            Assert.Equal(13, diff.Count);
            Assert.Contains("L2L2_IdentifRequest_T", diff);
            Assert.Contains("L2L2_DynStatus_T", diff);
        }

        [Fact]
        public void Fingerprint_StableAcrossRuns_AndChangesWhenTheLayoutCompletes()
        {
            var again = HeaderAnalyzer.Analyze(SampleAnalysis.CreateRequest(true));
            Assert.Equal(SampleAnalysis.WithManualDefinitions.Structs.Select(s => s.Fingerprint), again.Structs.Select(s => s.Fingerprint));
            Assert.NotEqual(SampleAnalysis.Plain.Struct("L2L2_IdentifRequest_T").Fingerprint,
                SampleAnalysis.WithManualDefinitions.Struct("L2L2_IdentifRequest_T").Fingerprint);
        }
    }
}
