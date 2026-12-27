using System.Collections.Generic;
using System.Text;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Splits a C/C++ source into logical lines of tokens. Block comments are removed; the trailing comment of each line
    /// is kept on <see cref="SourceLine.Comment"/> (it links #defines to structs and documents struct fields).
    /// </summary>
    internal static class Tokenizer
    {
        private static readonly string[] Punctuators3 = { "...", "<<=", ">>=" };

        private static readonly string[] Punctuators2 =
        {
            "<<", ">>", "<=", ">=", "==", "!=", "&&", "||", "##", "->", "::", "++", "--",
            "+=", "-=", "*=", "/=", "%=", "&=", "|=", "^="
        };

        /// <summary>
        /// Tokenizes a whole file.
        /// </summary>
        public static List<SourceLine> Tokenize(string text, string file)
        {
            var result = new List<SourceLine>();
            string[] physical = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            bool inBlockComment = false;

            for (int index = 0; index < physical.Length; index++)
            {
                int number = index + 1;
                var builder = new StringBuilder(physical[index]);

                // Line splicing: a backslash at the end of the line joins the next one.
                while (EndsWithBackslash(builder) && index + 1 < physical.Length)
                {
                    builder.Length = TrimEndLength(builder) - 1;
                    index++;
                    builder.Append(' ').Append(physical[index]);
                }

                var line = new SourceLine { Number = number, Text = builder.ToString() };
                inBlockComment = TokenizeLine(line, file, inBlockComment);
                result.Add(line);
            }

            return result;
        }

        private static bool EndsWithBackslash(StringBuilder builder)
        {
            int length = TrimEndLength(builder);
            return length > 0 && builder[length - 1] == '\\';
        }

        private static int TrimEndLength(StringBuilder builder)
        {
            int length = builder.Length;
            while (length > 0 && (builder[length - 1] == ' ' || builder[length - 1] == '\t'))
            {
                length--;
            }

            return length;
        }

        private static bool TokenizeLine(SourceLine line, string file, bool inBlockComment)
        {
            string text = line.Text;
            int i = 0;
            string lastBlockComment = null;
            int tokensAtLastBlockComment = -1;

            while (i < text.Length)
            {
                if (inBlockComment)
                {
                    int end = text.IndexOf("*/", i, System.StringComparison.Ordinal);
                    if (end < 0)
                    {
                        return true;
                    }

                    i = end + 2;
                    inBlockComment = false;
                    continue;
                }

                char c = text[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
                {
                    line.Comment = text.Substring(i + 2).Trim();
                    return false;
                }

                if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
                {
                    int end = text.IndexOf("*/", i + 2, System.StringComparison.Ordinal);
                    if (end < 0)
                    {
                        return true;
                    }

                    lastBlockComment = text.Substring(i + 2, end - i - 2).Trim();
                    tokensAtLastBlockComment = line.Tokens.Count;
                    i = end + 2;
                    continue;
                }

                int start = i;
                TokenKind kind;
                if (char.IsLetter(c) || c == '_' || c == '$')
                {
                    while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_' || text[i] == '$'))
                    {
                        i++;
                    }

                    kind = TokenKind.Identifier;
                }
                else if (char.IsDigit(c) || (c == '.' && i + 1 < text.Length && char.IsDigit(text[i + 1])))
                {
                    i = ScanNumber(text, i);
                    kind = TokenKind.Number;
                }
                else if (c == '\'' || c == '"')
                {
                    i = ScanQuoted(text, i, c);
                    kind = c == '\'' ? TokenKind.CharLiteral : TokenKind.StringLiteral;
                }
                else
                {
                    i += PunctuatorLength(text, i);
                    kind = TokenKind.Punctuator;
                }

                line.Tokens.Add(new Token
                {
                    Kind = kind,
                    Text = text.Substring(start, i - start),
                    File = file,
                    Line = line.Number,
                    Column = start + 1
                });
            }

            // A block comment closing the line counts as its trailing comment.
            if (line.Comment == null && lastBlockComment != null && tokensAtLastBlockComment == line.Tokens.Count
                && tokensAtLastBlockComment > 0)
            {
                line.Comment = lastBlockComment;
            }

            return inBlockComment;
        }

        private static int ScanNumber(string text, int i)
        {
            while (i < text.Length)
            {
                char c = text[i];
                if (char.IsLetterOrDigit(c) || c == '_' || c == '.')
                {
                    i++;
                }
                else if ((c == '+' || c == '-') && (text[i - 1] == 'e' || text[i - 1] == 'E' || text[i - 1] == 'p'
                         || text[i - 1] == 'P') && !IsHexPrefixed(text, i))
                {
                    i++;
                }
                else
                {
                    break;
                }
            }

            return i;
        }

        private static bool IsHexPrefixed(string text, int i)
        {
            int start = i;
            while (start > 0 && (char.IsLetterOrDigit(text[start - 1]) || text[start - 1] == '.'))
            {
                start--;
            }

            return i - start > 2 && text[start] == '0' && (text[start + 1] == 'x' || text[start + 1] == 'X')
                   && text[i - 1] != 'p' && text[i - 1] != 'P';
        }

        private static int ScanQuoted(string text, int i, char quote)
        {
            i++;
            while (i < text.Length)
            {
                if (text[i] == '\\')
                {
                    i += 2;
                    continue;
                }

                if (text[i] == quote)
                {
                    return i + 1;
                }

                i++;
            }

            return text.Length;
        }

        private static int PunctuatorLength(string text, int i)
        {
            foreach (string p in Punctuators3)
            {
                if (string.CompareOrdinal(text, i, p, 0, 3) == 0)
                {
                    return 3;
                }
            }

            foreach (string p in Punctuators2)
            {
                if (string.CompareOrdinal(text, i, p, 0, 2) == 0)
                {
                    return 2;
                }
            }

            return 1;
        }
    }
}
