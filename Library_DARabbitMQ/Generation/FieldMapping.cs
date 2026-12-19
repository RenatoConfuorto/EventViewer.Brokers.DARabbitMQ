namespace Library_DARabbitMQ.Generation
{
    /// <summary>
    /// C# representation of a C struct field, produced by <see cref="CSharpTypeMapper"/>.
    /// </summary>
    internal class FieldMapping
    {
        /// <summary>
        /// C# type of each generated property (for example <c>int</c>, <c>int[]</c>, <c>string</c>).
        /// </summary>
        public string TypeName { get; set; }

        /// <summary>
        /// Arguments of the <c>MarshalAs</c> attribute of the backing field, null when none is needed.
        /// </summary>
        public string MarshalAsArguments { get; set; }

        /// <summary>
        /// Number of string properties a multi-dimensional char array is split into (ATT-003): 0 when the field is
        /// generated as one property.
        /// </summary>
        public int StringCount { get; set; }
    }
}
