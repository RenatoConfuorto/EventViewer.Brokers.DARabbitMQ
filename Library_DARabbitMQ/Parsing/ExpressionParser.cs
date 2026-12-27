using System;
using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Recursive-descent parser of an integer constant expression whose macros are already expanded.
    /// </summary>
    internal sealed class ExpressionParser
    {
        private readonly MacroTable _macros;
        private readonly ISymbolResolver _symbols;
        private readonly IDictionary<string, long> _manualConstants;
        private readonly List<Token> _tokens;
        private readonly int _position;
        private readonly bool _preprocessorMode;
        private readonly ExpressionResult _result;

        public ExpressionParser(MacroTable macros, ISymbolResolver symbols, IDictionary<string, long> manualConstants,
            List<Token> tokens, int position, bool preprocessorMode, ExpressionResult result)
        {
            _macros = macros;
            _symbols = symbols;
            _manualConstants = manualConstants;
            _tokens = tokens;
            _position = position;
            _preprocessorMode = preprocessorMode;
            _result = result;
        }

        public int Index { get; private set; }

        private string Peek(int offset = 0)
        {
            int i = Index + offset;
            return i < _tokens.Count ? _tokens[i].Text : null;
        }

        private bool Accept(string text)
        {
            if (Peek() == text)
            {
                Index++;
                return true;
            }

            return false;
        }

        private void Expect(string text)
        {
            if (!Accept(text))
            {
                _result.SetError("expected '" + text + "'");
            }
        }

        public long ParseConditional()
        {
            long condition = ParseBinary(0);
            if (Accept("?"))
            {
                long whenTrue = ParseConditional();
                Expect(":");
                long whenFalse = ParseConditional();
                return condition != 0 ? whenTrue : whenFalse;
            }

            return condition;
        }

        private static readonly string[][] Levels =
        {
            new[] { "||" }, new[] { "&&" }, new[] { "|" }, new[] { "^" }, new[] { "&" },
            new[] { "==", "!=" }, new[] { "<", ">", "<=", ">=" }, new[] { "<<", ">>" },
            new[] { "+", "-" }, new[] { "*", "/", "%" }
        };

        private long ParseBinary(int level)
        {
            if (level >= Levels.Length)
            {
                return ParseUnary();
            }

            long left = ParseBinary(level + 1);
            while (true)
            {
                string op = Peek();
                if (op == null || Array.IndexOf(Levels[level], op) < 0)
                {
                    return left;
                }

                Index++;
                long right = ParseBinary(level + 1);
                left = Apply(op, left, right);
            }
        }

        private long Apply(string op, long a, long b)
        {
            unchecked
            {
                switch (op)
                {
                    case "||": return a != 0 || b != 0 ? 1 : 0;
                    case "&&": return a != 0 && b != 0 ? 1 : 0;
                    case "|": return a | b;
                    case "^": return a ^ b;
                    case "&": return a & b;
                    case "==": return a == b ? 1 : 0;
                    case "!=": return a != b ? 1 : 0;
                    case "<": return a < b ? 1 : 0;
                    case ">": return a > b ? 1 : 0;
                    case "<=": return a <= b ? 1 : 0;
                    case ">=": return a >= b ? 1 : 0;
                    case "<<": return a << (int)b;
                    case ">>": return a >> (int)b;
                    case "+": return a + b;
                    case "-": return a - b;
                    case "*": return a * b;
                    case "/":
                    case "%":
                        if (b == 0)
                        {
                            _result.SetError("division by zero");
                            return 0;
                        }

                        return op == "/" ? a / b : a % b;
                    default:
                        _result.SetError("unsupported operator '" + op + "'");
                        return 0;
                }
            }
        }

        private long ParseUnary()
        {
            string t = Peek();
            if (t == "+")
            {
                Index++;
                return ParseUnary();
            }

            if (t == "-")
            {
                Index++;
                return unchecked(-ParseUnary());
            }

            if (t == "~")
            {
                Index++;
                return ~ParseUnary();
            }

            if (t == "!")
            {
                Index++;
                return ParseUnary() == 0 ? 1 : 0;
            }

            if (t == "sizeof")
            {
                Index++;
                return ParseSizeof();
            }

            if (_preprocessorMode && t == "defined")
            {
                Index++;
                bool paren = Accept("(");
                string name = Peek();
                Index++;
                if (paren)
                {
                    Expect(")");
                }

                return name != null && _macros?.Lookup(name, _position) != null ? 1 : 0;
            }

            if (t == "(" && IsCastAhead())
            {
                // (type) expr: the value is kept as is.
                while (Peek() != ")")
                {
                    Index++;
                }

                Index++;
                return ParseUnary();
            }

            return ParsePrimary();
        }

        private bool IsCastAhead()
        {
            int close = FindClose(Index);
            if (close < 0 || close == Index + 1)
            {
                return false;
            }

            var inner = _tokens.GetRange(Index + 1, close - Index - 1);
            if (inner.Exists(x => x.Kind != TokenKind.Identifier && x.Text != "*"))
            {
                return false;
            }

            if (ExpressionEvaluator.IsTypeKeyword(inner[0].Text))
            {
                return true;
            }

            return _symbols != null && _symbols.IsTypeName(inner);
        }

        private int FindClose(int open)
        {
            int depth = 0;
            for (int i = open; i < _tokens.Count; i++)
            {
                if (_tokens[i].Text == "(")
                {
                    depth++;
                }
                else if (_tokens[i].Text == ")")
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        private long ParseSizeof()
        {
            if (Peek() != "(")
            {
                _result.SetError("sizeof without parentheses is not supported");
                return 0;
            }

            int close = FindClose(Index);
            if (close < 0)
            {
                _result.SetError("unbalanced parentheses in sizeof");
                return 0;
            }

            var inner = _tokens.GetRange(Index + 1, close - Index - 1);
            Index = close + 1;
            if (_symbols == null)
            {
                _result.SetError("sizeof is not supported in preprocessor expressions");
                return 0;
            }

            long? size = _symbols.GetTypeSize(inner, _result);
            return size ?? 0;
        }

        private long ParsePrimary()
        {
            if (Index >= _tokens.Count)
            {
                _result.SetError("unexpected end of expression");
                return 0;
            }

            Token token = _tokens[Index];
            Index++;
            switch (token.Kind)
            {
                case TokenKind.Number:
                    long number;
                    if (!ExpressionEvaluator.TryParseInteger(token.Text, out number))
                    {
                        _result.SetError("not an integer constant: '" + token.Text + "'");
                    }

                    return number;
                case TokenKind.CharLiteral:
                    long c;
                    if (!ExpressionEvaluator.TryParseChar(token.Text, out c))
                    {
                        _result.SetError("invalid character literal " + token.Text);
                    }

                    return c;
                case TokenKind.Identifier:
                    return ResolveIdentifier(token.Text);
                default:
                    if (token.Text == "(")
                    {
                        long value = ParseConditional();
                        Expect(")");
                        return value;
                    }

                    _result.SetError("unexpected token '" + token.Text + "'");
                    return 0;
            }
        }

        private long ResolveIdentifier(string name)
        {
            if (name == "true")
            {
                return 1;
            }

            if (name == "false")
            {
                return 0;
            }

            if (Peek() == "(")
            {
                // Call of a function-like macro or function: not supported.
                int close = FindClose(Index);
                Index = close < 0 ? _tokens.Count : close + 1;
                if (_preprocessorMode)
                {
                    return 0;
                }

                _result.SetError("function-like macro or call '" + name + "(...)' is not supported");
                return 0;
            }

            long value;
            if (_symbols != null && _symbols.TryGetConstant(name, _result, out value))
            {
                return value;
            }

            if (_manualConstants.TryGetValue(name, out value))
            {
                return value;
            }

            if (_preprocessorMode)
            {
                return 0;
            }

            _result.AddMissingConstant(name);
            return 0;
        }
    }
}
