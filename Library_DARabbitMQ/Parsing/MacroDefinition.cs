using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// A #define directive.
    /// </summary>
    internal sealed class MacroDefinition
    {
        /// <summary>
        /// Macro name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Replacement tokens.
        /// </summary>
        public List<Token> Body { get; set; } = new List<Token>();

        /// <summary>
        /// True for function-like macros (not supported: recorded only).
        /// </summary>
        public bool IsFunctionLike { get; set; }

        /// <summary>
        /// File of the directive.
        /// </summary>
        public string File { get; set; }

        /// <summary>
        /// Line of the directive.
        /// </summary>
        public int Line { get; set; }

        /// <summary>
        /// Trailing comment of the directive line.
        /// </summary>
        public string Comment { get; set; }

        /// <summary>
        /// Stream position from which the macro is visible.
        /// </summary>
        public int DefinedAt { get; set; }

        /// <summary>
        /// Stream position at which an #undef (or a redefinition) hides the macro.
        /// </summary>
        public int UndefinedAt { get; set; } = int.MaxValue;

        /// <summary>
        /// Replacement text (tokens joined by a space).
        /// </summary>
        public string BodyText
        {
            get { return string.Join(" ", Body); }
        }
    }
}
