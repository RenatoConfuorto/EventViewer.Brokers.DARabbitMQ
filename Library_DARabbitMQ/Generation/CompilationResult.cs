using System.Collections.Generic;

namespace Library_DARabbitMQ.Generation
{
    /// <summary>
    /// Result of <see cref="DefinitionsCompiler.Compile"/>.
    /// </summary>
    internal class CompilationResult
    {
        /// <summary>
        /// True when the assembly was written.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Compiler errors (or the exception raised by the compiler), empty on success.
        /// </summary>
        public List<string> Errors { get; set; } = new List<string>();

        /// <summary>
        /// Compiler warnings.
        /// </summary>
        public List<string> Warnings { get; set; } = new List<string>();
    }
}
