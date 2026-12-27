using System.Collections.Generic;
using DARabbitMQ.Common.Definitions.Customizations;

namespace DARabbitMQ.Common.Definitions.Import
{
    /// <summary>
    /// Result of the "Missing definitions" popup (spec 6.6).
    /// </summary>
    public class MissingDefinitionsResult
    {
        /// <summary>
        /// Action chosen by the user.
        /// </summary>
        public MissingDefinitionsAction Action { get; set; }

        /// <summary>
        /// Files or folders added.
        /// </summary>
        public List<string> AddedSourcePaths { get; set; } = new List<string>();

        /// <summary>
        /// Constants and types defined by hand.
        /// </summary>
        public List<ManualDefinition> ManualDefinitions { get; set; } = new List<ManualDefinition>();
    }
}
