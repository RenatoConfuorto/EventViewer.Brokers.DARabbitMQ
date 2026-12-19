namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// A source file read by the parser (spec 6.2, encoding).
    /// </summary>
    public class SourceFileInfo
    {
        /// <summary>
        /// Full path of the file.
        /// </summary>
        public string Path { get; set; }

        /// <summary>
        /// Detected encoding (UTF-8 or Windows-1252).
        /// </summary>
        public string EncodingName { get; set; }

        /// <summary>
        /// True when the file was reached through an #include.
        /// </summary>
        public bool IsIncluded { get; set; }
    }
}
