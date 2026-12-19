using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Customizations
{
    /// <summary>
    /// Import options saved per area (spec 6.5 step 1, 6.2 Pack).
    /// </summary>
    public class AreaImportSettings
    {
        /// <summary>
        /// Files or folders analysed.
        /// </summary>
        public List<string> SourcePaths { get; set; } = new List<string>();

        /// <summary>
        /// Additional include folders.
        /// </summary>
        public List<string> IncludeDirectories { get; set; } = new List<string>();

        /// <summary>
        /// Prefixes of event code #defines.
        /// </summary>
        public List<string> EventPrefixes { get; set; } = new List<string> { "L2L2_", "L2L1_", "L1L2_" };

        /// <summary>
        /// Pack used to generate the structs (default 8 when null).
        /// </summary>
        public int? Pack { get; set; }

        /// <summary>
        /// Origin of the Pack value (e.g. .vcxproj file or manual).
        /// </summary>
        public string PackSource { get; set; }
    }
}
