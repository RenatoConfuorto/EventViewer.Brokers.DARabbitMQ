using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Symbols the expression evaluator cannot know by itself: enum members and type sizes.
    /// </summary>
    internal interface ISymbolResolver
    {
        /// <summary>
        /// Value of an enum member; false when the name is not an enum member.
        /// </summary>
        bool TryGetConstant(string name, ExpressionResult result, out long value);

        /// <summary>
        /// True when the tokens look like a type name (used for sizeof and casts).
        /// </summary>
        bool IsTypeName(IList<Token> tokens);

        /// <summary>
        /// Size of a type for sizeof; null when it cannot be computed (the reason is recorded in the result).
        /// </summary>
        long? GetTypeSize(IList<Token> typeTokens, ExpressionResult result);
    }
}
