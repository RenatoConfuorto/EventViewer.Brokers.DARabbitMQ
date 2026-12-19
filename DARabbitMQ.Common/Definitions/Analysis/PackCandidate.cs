namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// A StructMemberAlignment value read from a .vcxproj (spec 6.2).
    /// </summary>
    public class PackCandidate
    {
        /// <summary>
        /// Pack value (8 when the element is missing).
        /// </summary>
        public int Value { get; set; }

        /// <summary>
        /// .vcxproj file.
        /// </summary>
        public string File { get; set; }

        /// <summary>
        /// Build configuration.
        /// </summary>
        public string Configuration { get; set; }

        /// <summary>
        /// Build platform.
        /// </summary>
        public string Platform { get; set; }
    }
}
