using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Customizations;
using Library_DARabbitMQ.Parsing;

namespace DARabbitMQ.Tests.Support
{
    /// <summary>
    /// Analyzes synthetic C sources written to a temporary folder.
    /// </summary>
    internal static class HeaderFixture
    {
        public static AnalysisResult Analyze(string source, params ManualDefinition[] manual)
        {
            using (var dir = new TempDirectory())
            {
                string file = dir.Write("test.h", source);
                var request = new AnalysisRequest { SourcePaths = { file } };
                request.ManualDefinitions.AddRange(manual);
                return HeaderAnalyzer.Analyze(request);
            }
        }

        public static StructDefinition Struct(this AnalysisResult result, string name)
        {
            return result.Structs.Single(s => s.Name == name);
        }

        public static StructFieldDefinition Field(this StructDefinition definition, string name)
        {
            return definition.Fields.Single(f => f.Name == name);
        }
    }
}
