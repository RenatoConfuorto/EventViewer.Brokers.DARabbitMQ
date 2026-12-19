using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Customizations
{
    /// <summary>
    /// All the customizations of an area, saved in the database (spec 6.8).
    /// </summary>
    public class AreaCustomizations
    {
        /// <summary>
        /// Import options.
        /// </summary>
        public AreaImportSettings Settings { get; set; } = new AreaImportSettings();

        /// <summary>
        /// Event overrides and manual events.
        /// </summary>
        public List<EventCustomization> Events { get; set; } = new List<EventCustomization>();

        /// <summary>
        /// Structs the user chose to ignore.
        /// </summary>
        public List<string> IgnoredStructs { get; set; } = new List<string>();

        /// <summary>
        /// Constants and types defined by hand.
        /// </summary>
        public List<ManualDefinition> ManualDefinitions { get; set; } = new List<ManualDefinition>();
    }
}
