using System.Collections.Generic;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Customizations;

namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// Everything the generator needs to build ComDefs_&lt;area&gt; (spec 6.5 step 5).
    /// </summary>
    public class GenerationPlan
    {
        /// <summary>
        /// Area name.
        /// </summary>
        public string Area { get; set; }

        /// <summary>
        /// Pack of the generated structs.
        /// </summary>
        public int Pack { get; set; } = 8;

        /// <summary>
        /// Events to generate.
        /// </summary>
        public List<PlannedEvent> Events { get; set; } = new List<PlannedEvent>();

        /// <summary>
        /// Result of the analysis.
        /// </summary>
        public AnalysisResult Analysis { get; set; }

        /// <summary>
        /// Customizations to save.
        /// </summary>
        public AreaCustomizations Customizations { get; set; }

        /// <summary>
        /// Snapshot to save after a successful generation.
        /// </summary>
        public ImportSnapshot Snapshot { get; set; }
    }
}
