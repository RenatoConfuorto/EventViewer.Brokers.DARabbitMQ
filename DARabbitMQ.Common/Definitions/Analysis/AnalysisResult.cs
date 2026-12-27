using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// Output of the header analysis (spec 6.2-6.6).
    /// </summary>
    public class AnalysisResult
    {
        /// <summary>
        /// Files read by the parser.
        /// </summary>
        public List<SourceFileInfo> Files { get; set; } = new List<SourceFileInfo>();

        /// <summary>
        /// Structs found in the sources.
        /// </summary>
        public List<StructDefinition> Structs { get; set; } = new List<StructDefinition>();

        /// <summary>
        /// Event code #defines found in the sources.
        /// </summary>
        public List<EventDefine> Events { get; set; } = new List<EventDefine>();

        /// <summary>
        /// Unresolved elements (spec 6.6).
        /// </summary>
        public List<MissingDefinition> Missing { get; set; } = new List<MissingDefinition>();

        /// <summary>
        /// Pack values read from .vcxproj files (spec 6.2).
        /// </summary>
        public List<PackCandidate> PackCandidates { get; set; } = new List<PackCandidate>();

        /// <summary>
        /// Messages produced by the analysis.
        /// </summary>
        public List<AnalysisDiagnostic> Diagnostics { get; set; } = new List<AnalysisDiagnostic>();
    }
}
