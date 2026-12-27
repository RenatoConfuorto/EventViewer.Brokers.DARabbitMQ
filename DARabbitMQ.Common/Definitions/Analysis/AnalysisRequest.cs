using System.Collections.Generic;
using DARabbitMQ.Common.Definitions.Customizations;

namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// Input of the header analysis (spec 6.1, 6.5 step 1-2).
    /// </summary>
    public class AnalysisRequest
    {
        /// <summary>
        /// Files (.h/.cpp/.vcxproj) or folders to analyse.
        /// </summary>
        public List<string> SourcePaths { get; set; } = new List<string>();

        /// <summary>
        /// Additional folders searched for #include files.
        /// </summary>
        public List<string> IncludeDirectories { get; set; } = new List<string>();

        /// <summary>
        /// Prefixes of the #define names treated as event codes (spec 6.3).
        /// </summary>
        public List<string> EventPrefixes { get; set; } = new List<string> { "L2L2_", "L2L1_", "L1L2_" };

        /// <summary>
        /// Constants and types defined by hand (spec 6.6).
        /// </summary>
        public List<ManualDefinition> ManualDefinitions { get; set; } = new List<ManualDefinition>();

        /// <summary>
        /// Whether folders are scanned recursively (default false; final behaviour pending).
        /// </summary>
        public bool RecursiveFolderScan { get; set; }
    }
}
