using System.Collections.Generic;
using DARabbitMQ.Common.Definitions.Customizations;

namespace DARabbitMQ.Common.Definitions.Import
{
    /// <summary>
    /// State passed to the import popups of an area (spec 6.5).
    /// </summary>
    public class ImportSession
    {
        /// <summary>
        /// Area name.
        /// </summary>
        public string Area { get; set; }

        /// <summary>
        /// Import options.
        /// </summary>
        public AreaImportSettings Settings { get; set; } = new AreaImportSettings();

        /// <summary>
        /// Saved customizations.
        /// </summary>
        public AreaCustomizations Customizations { get; set; } = new AreaCustomizations();

        /// <summary>
        /// Snapshot of the last import, null on the first import.
        /// </summary>
        public ImportSnapshot PreviousSnapshot { get; set; }

        /// <summary>
        /// Manual definitions in use.
        /// </summary>
        public List<ManualDefinition> ManualDefinitions { get; set; } = new List<ManualDefinition>();
    }
}
