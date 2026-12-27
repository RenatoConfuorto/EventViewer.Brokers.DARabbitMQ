namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// A C/C++ token with its source location.
    /// </summary>
    internal sealed class Token
    {
        /// <summary>
        /// Lexical category.
        /// </summary>
        public TokenKind Kind { get; set; }

        /// <summary>
        /// Text as written in the source.
        /// </summary>
        public string Text { get; set; }

        /// <summary>
        /// Full path of the source file.
        /// </summary>
        public string File { get; set; }

        /// <summary>
        /// 1-based line number.
        /// </summary>
        public int Line { get; set; }

        /// <summary>
        /// 1-based column number.
        /// </summary>
        public int Column { get; set; }

        /// <summary>
        /// Trailing comment of the source line the token belongs to (null when none).
        /// </summary>
        public string LineComment { get; set; }

        /// <summary>
        /// Index of the token in the preprocessed stream: macros are looked up at this position.
        /// </summary>
        public int Position { get; set; }

        /// <summary>
        /// #pragma pack in effect at the token, null for the compiler default.
        /// </summary>
        public int? PragmaPack { get; set; }

        /// <summary>
        /// True when the token is the given punctuator or identifier.
        /// </summary>
        public bool Is(string text)
        {
            return Text == text;
        }

        public override string ToString()
        {
            return Text;
        }
    }
}
