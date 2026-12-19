using System;
using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Reads the top-level declarations of the preprocessed stream: structs (struct X {...}; and the typedef forms),
    /// typedefs and enums. Function prototypes and bodies, variables and extern declarations are skipped; namespace and
    /// extern "C" blocks are entered. Unions, bit fields, pointers, classes, templates and inline nested definitions
    /// make the struct unsupported (spec 6.2: outside v1).
    /// </summary>
    internal sealed class DeclarationParser
    {
        private static readonly HashSet<string> Qualifiers = new HashSet<string>(StringComparer.Ordinal)
        {
            "const", "volatile", "mutable", "__unaligned"
        };

        private readonly List<Token> _tokens;
        private readonly TypeTable _table;
        private readonly AnalysisResult _result;
        private readonly MissingDefinitionCollector _missing;
        private int _index;

        public DeclarationParser(List<Token> tokens, TypeTable table, AnalysisResult result,
            MissingDefinitionCollector missing)
        {
            _tokens = tokens;
            _table = table;
            _result = result;
            _missing = missing;
        }

        private Token Current
        {
            get { return _index < _tokens.Count ? _tokens[_index] : null; }
        }

        private string Text(int offset = 0)
        {
            int i = _index + offset;
            return i < _tokens.Count ? _tokens[i].Text : null;
        }

        private bool IsIdentifier(int offset = 0)
        {
            int i = _index + offset;
            return i < _tokens.Count && _tokens[i].Kind == TokenKind.Identifier;
        }

        /// <summary>
        /// Parses the whole stream into the type table.
        /// </summary>
        public void Parse()
        {
            while (_index < _tokens.Count)
            {
                int before = _index;
                ParseTopLevel();
                if (_index == before)
                {
                    _index++;
                }
            }
        }

        private void ParseTopLevel()
        {
            switch (Text())
            {
                case ";":
                case "}":
                    _index++;
                    return;
                case "namespace":
                    _index++;
                    while (_index < _tokens.Count && Text() != "{" && Text() != ";" && Text() != "=")
                    {
                        _index++;
                    }

                    if (Text() == "{")
                    {
                        _index++;
                    }
                    else
                    {
                        SkipDeclaration();
                    }

                    return;
                case "extern":
                    if (Current != null && _index + 1 < _tokens.Count && _tokens[_index + 1].Kind == TokenKind.StringLiteral)
                    {
                        _index += 2;
                        if (Text() == "{")
                        {
                            _index++;
                        }

                        return;
                    }

                    SkipDeclaration();
                    return;
                case "typedef":
                    ParseTypedef();
                    return;
                case "template":
                    ParseTemplate();
                    return;
                case "struct":
                case "union":
                case "class":
                    if (Text(1) == "{" || (IsIdentifier(1) && (Text(2) == "{" || Text(2) == ":")))
                    {
                        if (Text(1) == "{")
                        {
                            // Anonymous struct defining variables only.
                            SkipDeclaration();
                            return;
                        }

                        ParsedStruct parsed = ParseStructDefinition();
                        SkipDeclaration();
                        Register(parsed);
                        return;
                    }

                    SkipDeclaration();
                    return;
                case "enum":
                    if (IsEnumDefinitionAhead())
                    {
                        ParsedEnum parsed = ParseEnumDefinition();
                        _table.AddEnum(parsed, new[] { parsed.Name });
                    }

                    SkipDeclaration();
                    return;
                default:
                    SkipDeclaration();
                    return;
            }
        }

        private bool IsEnumDefinitionAhead()
        {
            int offset = 1;
            if (Text(offset) == "class" || Text(offset) == "struct")
            {
                offset++;
            }

            if (IsIdentifier(offset))
            {
                offset++;
            }

            return Text(offset) == "{" || Text(offset) == ":";
        }

        private void ParseTemplate()
        {
            _index++;
            if (Text() == "<")
            {
                int depth = 0;
                while (_index < _tokens.Count)
                {
                    string t = Text();
                    _index++;
                    if (t == "<")
                    {
                        depth++;
                    }
                    else if (t == ">")
                    {
                        depth--;
                    }
                    else if (t == ">>")
                    {
                        depth -= 2;
                    }

                    if (depth <= 0)
                    {
                        break;
                    }
                }
            }

            if ((Text() == "struct" || Text() == "class" || Text() == "union") && IsIdentifier(1)
                && (Text(2) == "{" || Text(2) == ":"))
            {
                ParsedStruct parsed = ParseStructDefinition();
                parsed.UnsupportedProblem = "template";
                SkipDeclaration();
                Register(parsed);
                return;
            }

            SkipDeclaration();
        }

        /// <summary>
        /// Skips to the end of the current declaration: a ';' at depth 0, or a balanced {...} block (function body,
        /// initializer) optionally followed by ';'.
        /// </summary>
        private void SkipDeclaration()
        {
            int depth = 0;
            while (_index < _tokens.Count)
            {
                string t = Text();
                if (t == "(" || t == "[")
                {
                    depth++;
                }
                else if (t == ")" || t == "]")
                {
                    depth--;
                }
                else if (t == "{" && depth <= 0)
                {
                    _index = FindMatchingBrace(_index) + 1;
                    if (Text() == ";")
                    {
                        _index++;
                    }

                    return;
                }
                else if (t == ";" && depth <= 0)
                {
                    _index++;
                    return;
                }
                else if (t == "}" && depth <= 0)
                {
                    // End of an enclosing block: leave it to the caller.
                    return;
                }

                _index++;
            }
        }

        private int FindMatchingBrace(int open)
        {
            int depth = 0;
            for (int i = open; i < _tokens.Count; i++)
            {
                if (_tokens[i].Text == "{")
                {
                    depth++;
                }
                else if (_tokens[i].Text == "}")
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
            }

            return _tokens.Count - 1;
        }

        /// <summary>
        /// Parses "struct|union|class [Tag] [: bases] { members }" and leaves the index after the closing brace.
        /// </summary>
        private ParsedStruct ParseStructDefinition()
        {
            var parsed = new ParsedStruct { Keyword = Text(), Token = Current };
            _index++;
            if (IsIdentifier())
            {
                parsed.Tag = Text();
                parsed.Name = parsed.Tag;
                _index++;
            }

            if (parsed.Keyword != "struct")
            {
                parsed.UnsupportedProblem = parsed.Keyword;
            }

            if (Text() == ":")
            {
                parsed.UnsupportedProblem = parsed.UnsupportedProblem ?? "inheritance";
                while (_index < _tokens.Count && Text() != "{")
                {
                    _index++;
                }
            }

            int open = _index;
            int close = FindMatchingBrace(open);
            parsed.BodyText = string.Join(" ", _tokens.Skip(open + 1).Take(close - open - 1).Select(t => t.Text));
            _index = open + 1;
            while (parsed.UnsupportedProblem == null && _index < close)
            {
                ParseMember(parsed, close);
            }

            _index = close + 1;
            return parsed;
        }

        private void ParseMember(ParsedStruct parsed, int close)
        {
            string first = Text();
            if (first == ";")
            {
                _index++;
                return;
            }

            if ((first == "public" || first == "private" || first == "protected") && Text(1) == ":")
            {
                parsed.UnsupportedProblem = "access specifier (class)";
                return;
            }

            if (first == "template" || first == "friend" || first == "virtual" || first == "operator"
                || first == "using" || first == "typedef" || first == "static" || first == "~")
            {
                parsed.UnsupportedProblem = "'" + first + "' member";
                return;
            }

            string problem;
            ParsedTypeSpecifier type = ParseTypeSpecifier(out problem);
            if (problem != null)
            {
                parsed.UnsupportedProblem = problem;
                return;
            }

            while (_index < close)
            {
                string t = Text();
                if (t == "*" || t == "&")
                {
                    parsed.UnsupportedProblem = "pointer or reference member";
                    return;
                }

                if (t == ":")
                {
                    parsed.UnsupportedProblem = "bit field";
                    return;
                }

                if (t == "(")
                {
                    parsed.UnsupportedProblem = "function pointer or member function";
                    return;
                }

                if (!IsIdentifier())
                {
                    parsed.UnsupportedProblem = "unexpected token '" + t + "' in a member declaration";
                    return;
                }

                var field = new ParsedField
                {
                    Name = t,
                    Type = type,
                    NameToken = Current,
                    Comment = Current.LineComment
                };
                _index++;
                if (Text() == "(")
                {
                    parsed.UnsupportedProblem = "member function";
                    return;
                }

                while (Text() == "[")
                {
                    List<Token> dimension = ReadBracket();
                    if (dimension.Count == 0)
                    {
                        parsed.UnsupportedProblem = "array without dimension";
                        return;
                    }

                    field.Dimensions.Add(dimension);
                }

                if (Text() == ":")
                {
                    parsed.UnsupportedProblem = "bit field";
                    return;
                }

                if (Text() == "=")
                {
                    // Default member initializer: no effect on the layout.
                    int depth = 0;
                    while (_index < close && !(depth == 0 && (Text() == "," || Text() == ";")))
                    {
                        if (Text() == "(" || Text() == "{" || Text() == "[")
                        {
                            depth++;
                        }
                        else if (Text() == ")" || Text() == "}" || Text() == "]")
                        {
                            depth--;
                        }

                        _index++;
                    }
                }

                parsed.Fields.Add(field);
                if (Text() == ",")
                {
                    _index++;
                    continue;
                }

                if (Text() == ";")
                {
                    _index++;
                    return;
                }

                parsed.UnsupportedProblem = "unexpected token '" + Text() + "' in a member declaration";
                return;
            }
        }

        /// <summary>
        /// Reads the tokens between '[' and the matching ']' and moves after it.
        /// </summary>
        private List<Token> ReadBracket()
        {
            var tokens = new List<Token>();
            int depth = 0;
            _index++;
            while (_index < _tokens.Count)
            {
                string t = Text();
                if (t == "[")
                {
                    depth++;
                }
                else if (t == "]")
                {
                    if (depth == 0)
                    {
                        _index++;
                        break;
                    }

                    depth--;
                }

                tokens.Add(Current);
                _index++;
            }

            return tokens;
        }

        /// <summary>
        /// Parses qualifiers and the type of a member or typedef; the problem is set for constructs outside v1.
        /// </summary>
        private ParsedTypeSpecifier ParseTypeSpecifier(out string problem)
        {
            problem = null;
            var type = new ParsedTypeSpecifier();
            var written = new List<string>();
            SkipQualifiers();
            type.Token = Current;
            string t = Text();
            if (t == "struct" || t == "union" || t == "enum" || t == "class")
            {
                _index++;
                if (Text() == "{" || (IsIdentifier() && Text(1) == "{"))
                {
                    problem = "inline nested " + t + " definition";
                    return type;
                }

                if (!IsIdentifier())
                {
                    problem = "unexpected token after '" + t + "'";
                    return type;
                }

                if (t == "union")
                {
                    problem = "union";
                    return type;
                }

                type.ElaboratedKeyword = t == "class" ? "struct" : t;
                written.Add(t);
                written.Add(Text());
                type.Words.Add(Text());
                _index++;
            }
            else if (t != null && BuiltinTypes.IsKeyword(t))
            {
                while (_index < _tokens.Count && (BuiltinTypes.IsKeyword(Text()) || Qualifiers.Contains(Text())))
                {
                    if (!Qualifiers.Contains(Text()))
                    {
                        written.Add(Text());
                        type.Words.Add(Text());
                    }

                    _index++;
                }
            }
            else if (IsIdentifier())
            {
                written.Add(t);
                type.Words.Add(t);
                _index++;
                if (Text() == "::" || Text() == "<")
                {
                    problem = Text() == "<" ? "template type" : "qualified type name";
                    return type;
                }
            }
            else
            {
                problem = "unexpected token '" + t + "' in a declaration";
                return type;
            }

            SkipQualifiers();
            type.Text = string.Join(" ", written);
            return type;
        }

        private void SkipQualifiers()
        {
            while (_index < _tokens.Count && Qualifiers.Contains(Text()))
            {
                _index++;
            }
        }

        private void ParseTypedef()
        {
            Token typedefToken = Current;
            _index++;
            SkipQualifiers();
            string t = Text();
            if ((t == "struct" || t == "union" || t == "class")
                && (Text(1) == "{" || (IsIdentifier(1) && (Text(2) == "{" || Text(2) == ":"))))
            {
                ParsedStruct parsed = ParseStructDefinition();
                parsed.IsTypedef = true;
                List<string> names = ReadTypedefNames();
                if (names.Count > 0)
                {
                    parsed.Name = names[0];
                }

                if (parsed.Name == null)
                {
                    AddDiagnostic(DiagnosticSeverity.Warning, "Anonymous typedef struct without a name: ignored.",
                        typedefToken);
                    return;
                }

                if (Register(parsed))
                {
                    foreach (string alias in names.Skip(1))
                    {
                        _table.AddStructAlias(alias, parsed.Name);
                    }
                }

                return;
            }

            if ((t == "struct" || t == "class") && IsIdentifier(1))
            {
                // typedef struct Tag Alias;
                string tag = Text(1);
                _index += 2;
                foreach (string alias in ReadTypedefNames())
                {
                    _table.AddStructAlias(alias, tag);
                }

                return;
            }

            if (t == "enum")
            {
                ParsedEnum parsed;
                if (IsEnumDefinitionAhead())
                {
                    parsed = ParseEnumDefinition();
                }
                else
                {
                    _index++;
                    parsed = new ParsedEnum { Name = IsIdentifier() ? Text() : null, Token = typedefToken };
                    if (IsIdentifier())
                    {
                        _index++;
                    }
                }

                List<string> names = ReadTypedefNames();
                _table.AddEnum(parsed, new[] { parsed.Name }.Concat(names));
                return;
            }

            ParseTypedefDeclarators(typedefToken);
        }

        /// <summary>
        /// Reads the names after a typedef struct/enum body up to ';' (pointer names are ignored).
        /// </summary>
        private List<string> ReadTypedefNames()
        {
            var names = new List<string>();
            bool pointer = false;
            while (_index < _tokens.Count && Text() != ";")
            {
                if (Text() == "}")
                {
                    return names;
                }

                if (Text() == "*")
                {
                    pointer = true;
                }
                else if (Text() == ",")
                {
                    pointer = false;
                }
                else if (IsIdentifier() && !pointer && !Qualifiers.Contains(Text()))
                {
                    names.Add(Text());
                }
                else if (Text() == "[" || Text() == "(")
                {
                    SkipDeclaration();
                    return names;
                }

                _index++;
            }

            if (Text() == ";")
            {
                _index++;
            }

            return names;
        }

        private void ParseTypedefDeclarators(Token typedefToken)
        {
            string problem;
            ParsedTypeSpecifier type = ParseTypeSpecifier(out problem);
            if (problem != null)
            {
                AddDiagnostic(DiagnosticSeverity.Info, "Typedef not supported (" + problem + "): ignored.", typedefToken);
                SkipDeclaration();
                return;
            }

            while (_index < _tokens.Count)
            {
                var typedef = new ParsedTypedef { Type = type };
                if (Text() == "*" || Text() == "&")
                {
                    typedef.UnsupportedProblem = "pointer";
                    while (Text() == "*" || Text() == "&" || Qualifiers.Contains(Text()))
                    {
                        _index++;
                    }
                }

                if (Text() == "(")
                {
                    // Function pointer: typedef R (*Name)(args);
                    Token name = null;
                    int open = _index;
                    while (_index < _tokens.Count && Text() != ")")
                    {
                        if (IsIdentifier())
                        {
                            name = Current;
                        }

                        _index++;
                    }

                    _index = open;
                    if (name != null)
                    {
                        _table.AddTypedef(new ParsedTypedef
                        {
                            Name = name.Text, Type = type, Token = name, UnsupportedProblem = "function pointer"
                        });
                    }

                    SkipDeclaration();
                    return;
                }

                if (!IsIdentifier())
                {
                    SkipDeclaration();
                    return;
                }

                typedef.Name = Text();
                typedef.Token = Current;
                _index++;
                while (Text() == "[")
                {
                    List<Token> dimension = ReadBracket();
                    if (dimension.Count == 0)
                    {
                        typedef.UnsupportedProblem = "array without dimension";
                    }
                    else
                    {
                        typedef.Dimensions.Add(dimension);
                    }
                }

                if (typedef.Name != type.Text && !_table.AddTypedef(typedef))
                {
                    AddDiagnostic(DiagnosticSeverity.Info, "Type " + typedef.Name + " already defined: typedef ignored.",
                        typedef.Token);
                }

                if (Text() == ",")
                {
                    _index++;
                    continue;
                }

                SkipDeclaration();
                return;
            }
        }

        /// <summary>
        /// Parses "enum [class] [Name] [: type] { members }" and leaves the index after the closing brace.
        /// </summary>
        private ParsedEnum ParseEnumDefinition()
        {
            var parsed = new ParsedEnum { Token = Current };
            _index++;
            if (Text() == "class" || Text() == "struct")
            {
                _index++;
            }

            if (IsIdentifier())
            {
                parsed.Name = Text();
                _index++;
            }

            while (_index < _tokens.Count && Text() != "{")
            {
                _index++;
            }

            int close = FindMatchingBrace(_index);
            _index++;
            while (_index < close)
            {
                if (!IsIdentifier())
                {
                    _index++;
                    continue;
                }

                var member = new ParsedEnumMember
                {
                    Name = Text(),
                    Token = Current,
                    Owner = parsed,
                    Index = parsed.Members.Count
                };
                _index++;
                if (Text() == "=")
                {
                    _index++;
                    int depth = 0;
                    while (_index < close && !(depth == 0 && Text() == ","))
                    {
                        if (Text() == "(")
                        {
                            depth++;
                        }
                        else if (Text() == ")")
                        {
                            depth--;
                        }

                        member.ValueTokens.Add(Current);
                        _index++;
                    }
                }

                parsed.Members.Add(member);
                if (Text() == ",")
                {
                    _index++;
                }
            }

            _index = close + 1;
            return parsed;
        }

        /// <summary>
        /// Registers a struct; a second definition with the same name keeps the first one. Every repeated definition,
        /// identical or different, is reported as a diagnostic and as a DuplicateStruct row (ATT-002 decision).
        /// </summary>
        private bool Register(ParsedStruct parsed)
        {
            if (parsed.Name == null)
            {
                return false;
            }

            ParsedStruct existing = _table.AddStruct(parsed);
            if (existing == null)
            {
                return true;
            }

            bool identical = existing.BodyText == parsed.BodyText && existing.Keyword == parsed.Keyword;
            string details = "Defined again in " + parsed.Token.File + ", line " + parsed.Token.Line
                             + (identical ? " with an identical definition" : " with a DIFFERENT definition")
                             + "; the first definition (" + existing.Token.File + ", line " + existing.Token.Line
                             + ") is kept.";
            AddDiagnostic(DiagnosticSeverity.Warning, "Struct " + parsed.Name + ": " + details, parsed.Token);

            string key = MissingDefinitionCollector.KeyOf(MissingDefinitionKind.DuplicateStruct, parsed.Name);
            MissingDefinition row = _missing.Find(key);
            if (row == null)
            {
                _missing.Add(MissingDefinitionKind.DuplicateStruct, parsed.Name, parsed.Token.File, parsed.Token.Line,
                    parsed.Name, false, details);
            }
            else
            {
                row.Details += " " + details;
            }

            return false;
        }

        private void AddDiagnostic(DiagnosticSeverity severity, string message, Token token)
        {
            _result.Diagnostics.Add(new AnalysisDiagnostic
            {
                Severity = severity,
                Message = message,
                File = token?.File,
                Line = token?.Line ?? 0
            });
        }
    }
}
