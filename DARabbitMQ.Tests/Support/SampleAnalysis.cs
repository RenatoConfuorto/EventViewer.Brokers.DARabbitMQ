using System;
using System.IO;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Customizations;
using Library_DARabbitMQ.Parsing;

namespace DARabbitMQ.Tests.Support
{
    /// <summary>
    /// Analysis of Material\Samples\EVN_DEFS.h (copied to the output folder), with and without the manual definitions
    /// ALPHA=char[32], SHORTSTRING=char[64], LONGSTRING=char[256], DATEINT=int. Computed once.
    /// </summary>
    internal static class SampleAnalysis
    {
        private static readonly Lazy<AnalysisResult> _plain = new Lazy<AnalysisResult>(() => Analyze(false));
        private static readonly Lazy<AnalysisResult> _manual = new Lazy<AnalysisResult>(() => Analyze(true));

        public static string SamplesDirectory
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Samples"); }
        }

        public static string EvnDefs
        {
            get { return Path.Combine(SamplesDirectory, "EVN_DEFS.h"); }
        }

        public static AnalysisResult Plain
        {
            get { return _plain.Value; }
        }

        public static AnalysisResult WithManualDefinitions
        {
            get { return _manual.Value; }
        }

        public static AnalysisRequest CreateRequest(bool manual)
        {
            var request = new AnalysisRequest { SourcePaths = { EvnDefs } };
            if (manual)
            {
                request.ManualDefinitions.Add(new ManualDefinition { Kind = ManualDefinitionKind.Type, Name = "ALPHA", BaseType = "char", Length = 32 });
                request.ManualDefinitions.Add(new ManualDefinition { Kind = ManualDefinitionKind.Type, Name = "SHORTSTRING", BaseType = "char", Length = 64 });
                request.ManualDefinitions.Add(new ManualDefinition { Kind = ManualDefinitionKind.Type, Name = "LONGSTRING", BaseType = "char", Length = 256 });
                request.ManualDefinitions.Add(new ManualDefinition { Kind = ManualDefinitionKind.Type, Name = "DATEINT", BaseType = "int" });
            }
            return request;
        }

        private static AnalysisResult Analyze(bool manual)
        {
            return HeaderAnalyzer.Analyze(CreateRequest(manual));
        }
    }
}
