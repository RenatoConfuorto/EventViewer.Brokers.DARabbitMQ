using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// A logical source line (continuations joined, block comments removed).
    /// </summary>
    internal sealed class SourceLine
    {
        /// <summary>
        /// 1-based number of the first physical line.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Text of the logical line, comments included.
        /// </summary>
        public string Text { get; set; }

        /// <summary>
        /// Tokens of the line.
        /// </summary>
        public List<Token> Tokens { get; } = new List<Token>();

        /// <summary>
        /// Trailing comment of the line (text after //, or a block comment closing the line), null when none.
        /// </summary>
        public string Comment { get; set; }

        /// <summary>
        /// True when the line is a preprocessor directive.
        /// </summary>
        public bool IsDirective
        {
            get { return Tokens.Count > 0 && Tokens[0].Text == "#"; }
        }
    }
}
