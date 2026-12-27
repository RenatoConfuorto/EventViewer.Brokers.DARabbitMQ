using System;
using System.Collections.Generic;
using System.Globalization;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Evaluates C integer constant expressions (64-bit): literals, operators, parentheses, casts, sizeof, macros
    /// (expanded recursively with cycle detection), enum members and manual constants.
    /// </summary>
    internal sealed class ExpressionEvaluator
    {
        private readonly MacroTable _macros;
        private readonly ISymbolResolver _symbols;
        private readonly IDictionary<string, long> _manualConstants;

        public ExpressionEvaluator(MacroTable macros, ISymbolResolver symbols, IDictionary<string, long> manualConstants)
        {
            _macros = macros;
            _symbols = symbols;
            _manualConstants = manualConstants ?? new Dictionary<string, long>();
        }

        /// <summary>
        /// Evaluates the tokens with the macros visible at <paramref name="position"/>. In preprocessor mode
        /// (#if/#elif) <c>defined</c> is supported and undefined identifiers are 0.
        /// </summary>
        public ExpressionResult Evaluate(IList<Token> tokens, int position, bool preprocessorMode)
        {
            var result = new ExpressionResult();
            var expanded = new List<Token>();
            Expand(tokens, position, preprocessorMode, new HashSet<string>(StringComparer.Ordinal), expanded, result);
            if (result.Error != null)
            {
                return result;
            }

            if (expanded.Count == 0)
            {
                result.SetError("empty expression");
                return result;
            }

            var parser = new ExpressionParser(_macros, _symbols, _manualConstants, expanded, position, preprocessorMode,
                result);
            long value = parser.ParseConditional();
            if (parser.Index < expanded.Count)
            {
                result.SetError("unexpected token '" + expanded[parser.Index].Text + "'");
            }

            result.Value = value;
            return result;
        }

        private void Expand(IList<Token> tokens, int position, bool preprocessorMode, HashSet<string> active,
            List<Token> output, ExpressionResult result)
        {
            for (int i = 0; i < tokens.Count; i++)
            {
                Token token = tokens[i];
                if (preprocessorMode && token.Text == "defined")
                {
                    // The operand of defined is not expanded.
                    output.Add(token);
                    int j = i + 1;
                    if (j < tokens.Count && tokens[j].Text == "(")
                    {
                        output.Add(tokens[j]);
                        j++;
                        if (j < tokens.Count)
                        {
                            output.Add(tokens[j]);
                            j++;
                        }

                        if (j < tokens.Count && tokens[j].Text == ")")
                        {
                            output.Add(tokens[j]);
                        }
                        else
                        {
                            j--;
                        }
                    }
                    else if (j < tokens.Count)
                    {
                        output.Add(tokens[j]);
                    }
                    else
                    {
                        j--;
                    }

                    i = j;
                    continue;
                }

                if (token.Kind == TokenKind.Identifier && !active.Contains(token.Text))
                {
                    MacroDefinition macro = _macros?.Lookup(token.Text, position);
                    if (macro != null && !macro.IsFunctionLike)
                    {
                        active.Add(token.Text);
                        Expand(macro.Body, position, preprocessorMode, active, output, result);
                        active.Remove(token.Text);
                        continue;
                    }
                }
                else if (token.Kind == TokenKind.Identifier && active.Contains(token.Text)
                         && _macros?.Lookup(token.Text, position) != null)
                {
                    result.SetError("recursive macro '" + token.Text + "'");
                    return;
                }

                output.Add(token);
            }
        }

        /// <summary>
        /// Parses an integer literal (decimal, hex, octal, binary; U/L/i64 suffixes).
        /// </summary>
        public static bool TryParseInteger(string text, out long value)
        {
            value = 0;
            string t = text;
            if (t.EndsWith("i64", StringComparison.OrdinalIgnoreCase))
            {
                t = t.Substring(0, t.Length - 3);
            }

            bool hex = t.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
            while (t.Length > 0 && (t[t.Length - 1] == 'u' || t[t.Length - 1] == 'U' || t[t.Length - 1] == 'l'
                                    || t[t.Length - 1] == 'L'))
            {
                t = t.Substring(0, t.Length - 1);
            }

            try
            {
                if (hex)
                {
                    ulong u;
                    if (!ulong.TryParse(t.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture,
                            out u))
                    {
                        return false;
                    }

                    value = unchecked((long)u);
                    return true;
                }

                if (t.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
                {
                    value = unchecked((long)Convert.ToUInt64(t.Substring(2), 2));
                    return true;
                }

                if (t.Length > 1 && t[0] == '0')
                {
                    value = unchecked((long)Convert.ToUInt64(t, 8));
                    return true;
                }

                ulong d;
                if (!ulong.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out d))
                {
                    return false;
                }

                value = unchecked((long)d);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        internal static bool TryParseChar(string text, out long value)
        {
            value = 0;
            int start = text.IndexOf('\'');
            int end = text.LastIndexOf('\'');
            if (start < 0 || end <= start)
            {
                return false;
            }

            string body = text.Substring(start + 1, end - start - 1);
            int i = 0;
            bool any = false;
            while (i < body.Length)
            {
                long c;
                if (body[i] == '\\' && i + 1 < body.Length)
                {
                    char e = body[i + 1];
                    i += 2;
                    switch (e)
                    {
                        case 'n': c = 10; break;
                        case 't': c = 9; break;
                        case 'r': c = 13; break;
                        case 'a': c = 7; break;
                        case 'b': c = 8; break;
                        case 'f': c = 12; break;
                        case 'v': c = 11; break;
                        case 'x':
                            int hs = i;
                            while (i < body.Length && Uri.IsHexDigit(body[i]))
                            {
                                i++;
                            }

                            c = i > hs ? Convert.ToInt64(body.Substring(hs, i - hs), 16) : 0;
                            break;
                        default:
                            if (e >= '0' && e <= '7')
                            {
                                int os = i - 1;
                                while (i < body.Length && i - os < 3 && body[i] >= '0' && body[i] <= '7')
                                {
                                    i++;
                                }

                                c = Convert.ToInt64(body.Substring(os, i - os), 8);
                            }
                            else
                            {
                                c = e;
                            }

                            break;
                    }
                }
                else
                {
                    c = body[i];
                    i++;
                }

                value = (value << 8) | (c & 0xFF);
                any = true;
            }

            return any;
        }

        internal static bool IsTypeKeyword(string text)
        {
            return BuiltinTypes.IsKeyword(text) || text == "struct" || text == "enum" || text == "union"
                   || text == "const" || text == "volatile";
        }
    }
}
