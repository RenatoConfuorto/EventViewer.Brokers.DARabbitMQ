namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Lexical category of a <see cref="Token"/>.
    /// </summary>
    internal enum TokenKind
    {
        Identifier,
        Number,
        CharLiteral,
        StringLiteral,
        Punctuator
    }
}
