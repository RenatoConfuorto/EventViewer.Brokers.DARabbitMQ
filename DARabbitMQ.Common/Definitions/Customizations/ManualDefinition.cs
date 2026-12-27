namespace DARabbitMQ.Common.Definitions.Customizations
{
    /// <summary>
    /// A constant or type defined by hand (spec 6.6).
    /// </summary>
    public class ManualDefinition
    {
        /// <summary>
        /// Constant or type.
        /// </summary>
        public ManualDefinitionKind Kind { get; set; }

        /// <summary>
        /// Name of the constant or type.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Base type of a type definition (e.g. char).
        /// </summary>
        public string BaseType { get; set; }

        /// <summary>
        /// Array length of a type definition (e.g. 32 for char[32]).
        /// </summary>
        public int? Length { get; set; }

        /// <summary>
        /// Value of a constant.
        /// </summary>
        public long? Value { get; set; }
    }
}
