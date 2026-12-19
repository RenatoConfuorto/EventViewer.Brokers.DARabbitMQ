using System.Linq;
using DARabbitMQ.Tests.Support;
using Library_DARabbitMQ.Parsing;
using Xunit;

namespace DARabbitMQ.Tests.Parsing
{
    public class VcxprojAlignmentReaderTests
    {
        private const string Project =
            "<?xml version=\"1.0\"?><Project xmlns=\"http://schemas.microsoft.com/developer/msbuild/2003\">" +
            "<ItemGroup Label=\"ProjectConfigurations\">" +
            "<ProjectConfiguration Include=\"Debug|x64\"><Configuration>Debug</Configuration><Platform>x64</Platform></ProjectConfiguration>" +
            "<ProjectConfiguration Include=\"Release|x64\"><Configuration>Release</Configuration><Platform>x64</Platform></ProjectConfiguration>" +
            "</ItemGroup>" +
            "<ItemDefinitionGroup Condition=\"'$(Configuration)|$(Platform)'=='Debug|x64'\"><ClCompile><StructMemberAlignment>1Byte</StructMemberAlignment></ClCompile></ItemDefinitionGroup>" +
            "<ItemDefinitionGroup Condition=\"'$(Configuration)|$(Platform)'=='Release|x64'\"><ClCompile></ClCompile></ItemDefinitionGroup>" +
            "</Project>";

        [Fact]
        public void OneByte_IsOne_AndMissingIsTheDefault8()
        {
            using (var dir = new TempDirectory())
            {
                var candidates = VcxprojAlignmentReader.Read(dir.Write("p.vcxproj", Project));
                Assert.Equal(2, candidates.Count);
                var debug = candidates.Single(c => c.Configuration == "Debug");
                var release = candidates.Single(c => c.Configuration == "Release");
                Assert.Equal("x64", debug.Platform);
                Assert.Equal(1, debug.Value);
                Assert.Equal(VcxprojAlignmentReader.DefaultPack, release.Value);
                Assert.Equal(8, release.Value);
            }
        }

        [Fact]
        public void ProjectInAnalyzedFolder_GivesPackCandidates()
        {
            using (var dir = new TempDirectory())
            {
                dir.Write("p.vcxproj", Project);
                dir.Write("a.h", "struct A_T { int a; };");
                var result = HeaderAnalyzer.Analyze(new DARabbitMQ.Common.Definitions.Analysis.AnalysisRequest { SourcePaths = { dir.Path } });
                Assert.Equal(2, result.PackCandidates.Count);
                Assert.Single(result.Structs);
            }
        }
    }
}
