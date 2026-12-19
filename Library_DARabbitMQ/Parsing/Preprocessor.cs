using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Minimal C preprocessor: object-like #define/#undef, conditionals (undefined symbols are 0), #include "x",
    /// #pragma once and #pragma pack. Produces a single token stream; the macro table is shared by all the files of an
    /// analysis. Macros are not expanded in the stream: expressions expand them at their position.
    /// </summary>
    internal sealed class Preprocessor
    {
        private static readonly Regex IncludeRegex = new Regex("^\\s*#\\s*include\\s*([<\"])([^>\"]*)[>\"]",
            RegexOptions.Compiled);

        private readonly AnalysisRequest _request;
        private readonly MacroTable _macros;
        private readonly ExpressionEvaluator _evaluator;
        private readonly AnalysisResult _result;
        private readonly MissingDefinitionCollector _missing;
        private readonly HashSet<string> _processed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _pragmaOnce = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _includeStack = new List<string>();
        private readonly Stack<int?> _packStack = new Stack<int?>();
        private int? _pack;

        public Preprocessor(AnalysisRequest request, MacroTable macros, AnalysisResult result,
            MissingDefinitionCollector missing)
        {
            _request = request;
            _macros = macros;
            _result = result;
            _missing = missing;
            _evaluator = new ExpressionEvaluator(macros, null, null);
        }

        /// <summary>
        /// Preprocessed tokens of all the files.
        /// </summary>
        public List<Token> Output { get; } = new List<Token>();

        /// <summary>
        /// Folders searched for quoted includes after the folder of the including file and the include directories.
        /// </summary>
        public List<string> SourceDirectories { get; } = new List<string>();

        /// <summary>
        /// Preprocesses a file given by the user (a translation unit). A file already reached through an #include is
        /// skipped.
        /// </summary>
        public void ProcessRoot(string path)
        {
            string full = Path.GetFullPath(path);
            if (_processed.Contains(full))
            {
                AddDiagnostic(DiagnosticSeverity.Info, "File already read through an #include: skipped.", full, 0);
                return;
            }

            _pack = null;
            _packStack.Clear();
            ProcessFile(full, false);
        }

        private void ProcessFile(string path, bool isIncluded)
        {
            string encoding;
            string text;
            try
            {
                text = SourceFileReader.Read(path, out encoding);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                AddDiagnostic(DiagnosticSeverity.Error, "Cannot read the file: " + ex.Message, path, 0);
                return;
            }

            _processed.Add(path);
            if (!_result.Files.Any(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase)))
            {
                _result.Files.Add(new SourceFileInfo { Path = path, EncodingName = encoding, IsIncluded = isIncluded });
            }

            _includeStack.Add(path);
            var conditions = new Stack<ConditionalState>();
            foreach (SourceLine line in Tokenizer.Tokenize(text, path))
            {
                bool active = conditions.Count == 0 || conditions.Peek().Active;
                if (line.IsDirective)
                {
                    HandleDirective(line, path, conditions, active);
                }
                else if (active)
                {
                    foreach (Token token in line.Tokens)
                    {
                        token.Position = Output.Count;
                        token.PragmaPack = _pack;
                        token.LineComment = line.Comment;
                        Output.Add(token);
                    }
                }
            }

            if (conditions.Count > 0)
            {
                AddDiagnostic(DiagnosticSeverity.Warning, "Unterminated conditional directive (missing #endif).", path,
                    0);
            }

            _includeStack.RemoveAt(_includeStack.Count - 1);
        }

        private void HandleDirective(SourceLine line, string path, Stack<ConditionalState> conditions, bool active)
        {
            if (line.Tokens.Count < 2)
            {
                return;
            }

            string name = line.Tokens[1].Text;
            List<Token> args = line.Tokens.Skip(2).ToList();
            switch (name)
            {
                case "ifdef":
                case "ifndef":
                {
                    bool parentActive = active;
                    bool defined = args.Count > 0 && _macros.Lookup(args[0].Text, Output.Count) != null;
                    bool value = name == "ifdef" ? defined : !defined;
                    conditions.Push(new ConditionalState(parentActive, parentActive && value));
                    return;
                }
                case "if":
                {
                    bool value = active && EvaluateCondition(args, line);
                    conditions.Push(new ConditionalState(active, value));
                    return;
                }
                case "elif":
                {
                    if (conditions.Count == 0)
                    {
                        AddDiagnostic(DiagnosticSeverity.Warning, "#elif without #if.", path, line.Number);
                        return;
                    }

                    ConditionalState state = conditions.Peek();
                    if (state.ParentActive && !state.BranchTaken)
                    {
                        state.Active = EvaluateCondition(args, line);
                        state.BranchTaken = state.Active;
                    }
                    else
                    {
                        state.Active = false;
                    }

                    return;
                }
                case "else":
                {
                    if (conditions.Count == 0)
                    {
                        AddDiagnostic(DiagnosticSeverity.Warning, "#else without #if.", path, line.Number);
                        return;
                    }

                    ConditionalState state = conditions.Peek();
                    state.Active = state.ParentActive && !state.BranchTaken;
                    state.BranchTaken = true;
                    return;
                }
                case "endif":
                    if (conditions.Count == 0)
                    {
                        AddDiagnostic(DiagnosticSeverity.Warning, "#endif without #if.", path, line.Number);
                    }
                    else
                    {
                        conditions.Pop();
                    }

                    return;
            }

            if (!active)
            {
                return;
            }

            switch (name)
            {
                case "define":
                    HandleDefine(line, args, path);
                    break;
                case "undef":
                    if (args.Count > 0)
                    {
                        _macros.Undefine(args[0].Text, Output.Count);
                    }

                    break;
                case "include":
                    HandleInclude(line, path);
                    break;
                case "pragma":
                    HandlePragma(args, path, line.Number);
                    break;
                default:
                    AddDiagnostic(DiagnosticSeverity.Info, "Directive #" + name + " ignored.", path, line.Number);
                    break;
            }
        }

        private bool EvaluateCondition(List<Token> args, SourceLine line)
        {
            ExpressionResult value = _evaluator.Evaluate(args, Output.Count, true);
            if (value.Error != null)
            {
                AddDiagnostic(DiagnosticSeverity.Warning,
                    "Cannot evaluate the condition (" + value.Error + "): treated as false.", line.Tokens[0].File,
                    line.Number);
                return false;
            }

            return value.Value != 0;
        }

        private void HandleDefine(SourceLine line, List<Token> args, string path)
        {
            if (args.Count == 0 || args[0].Kind != TokenKind.Identifier)
            {
                AddDiagnostic(DiagnosticSeverity.Warning, "Invalid #define.", path, line.Number);
                return;
            }

            Token nameToken = args[0];
            bool functionLike = args.Count > 1 && args[1].Text == "("
                                && args[1].Column == nameToken.Column + nameToken.Text.Length;
            var definition = new MacroDefinition
            {
                Name = nameToken.Text,
                IsFunctionLike = functionLike,
                File = path,
                Line = line.Number,
                Comment = line.Comment,
                DefinedAt = Output.Count,
                Body = args.Skip(1).ToList()
            };

            if (functionLike)
            {
                AddDiagnostic(DiagnosticSeverity.Warning,
                    "Function-like macro " + definition.Name + " is not supported: ignored in expressions.", path,
                    line.Number);
            }

            MacroDefinition previous = _macros.Define(definition);
            if (previous != null && previous.BodyText != definition.BodyText)
            {
                AddDiagnostic(DiagnosticSeverity.Warning,
                    "Macro " + definition.Name + " redefined (previous definition in " + previous.File + ", line "
                    + previous.Line + ").", path, line.Number);
            }
        }

        private void HandleInclude(SourceLine line, string path)
        {
            Match match = IncludeRegex.Match(line.Text);
            if (!match.Success)
            {
                AddDiagnostic(DiagnosticSeverity.Warning, "Unsupported #include form.", path, line.Number);
                return;
            }

            string name = match.Groups[2].Value.Trim();
            if (match.Groups[1].Value == "<")
            {
                AddDiagnostic(DiagnosticSeverity.Info, "System include <" + name + "> ignored.", path, line.Number);
                return;
            }

            string resolved = ResolveInclude(name, path);
            if (resolved == null)
            {
                _missing.Add(MissingDefinitionKind.IncludedFile, name, path, line.Number, null);
                return;
            }

            if (_pragmaOnce.Contains(resolved))
            {
                return;
            }

            if (_includeStack.Contains(resolved, StringComparer.OrdinalIgnoreCase))
            {
                AddDiagnostic(DiagnosticSeverity.Warning, "Recursive #include of " + name + " ignored.", path,
                    line.Number);
                return;
            }

            ProcessFile(resolved, true);
        }

        private string ResolveInclude(string name, string includingFile)
        {
            var candidates = new List<string> { Path.GetDirectoryName(includingFile) };
            candidates.AddRange(_request.IncludeDirectories ?? new List<string>());
            candidates.AddRange(SourceDirectories);
            foreach (string dir in candidates)
            {
                if (string.IsNullOrEmpty(dir))
                {
                    continue;
                }

                try
                {
                    string candidate = Path.GetFullPath(Path.Combine(dir, name));
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException
                                           || ex is PathTooLongException)
                {
                    // Invalid path: try the next folder.
                }
            }

            return null;
        }

        private void HandlePragma(List<Token> args, string path, int lineNumber)
        {
            if (args.Count == 0)
            {
                return;
            }

            if (args[0].Text == "once")
            {
                _pragmaOnce.Add(path);
                return;
            }

            if (args[0].Text != "pack")
            {
                return;
            }

            // pack(n) | pack(push[, id][, n]) | pack(pop[, id | n]) | pack()
            List<string> parts = args.Skip(1).Where(t => t.Text != "(" && t.Text != ")" && t.Text != ",")
                .Select(t => t.Text).ToList();
            if (parts.Count == 0)
            {
                _pack = null;
                return;
            }

            if (parts[0] == "push")
            {
                _packStack.Push(_pack);
                int value;
                string number = parts.Skip(1).FirstOrDefault(p => int.TryParse(p, out value));
                if (number != null)
                {
                    SetPack(int.Parse(number), path, lineNumber);
                }

                return;
            }

            if (parts[0] == "pop")
            {
                if (_packStack.Count == 0)
                {
                    AddDiagnostic(DiagnosticSeverity.Warning, "#pragma pack(pop) without push.", path, lineNumber);
                    _pack = null;
                }
                else
                {
                    _pack = _packStack.Pop();
                }

                return;
            }

            if (parts[0] == "show")
            {
                return;
            }

            int n;
            if (int.TryParse(parts[0], out n))
            {
                SetPack(n, path, lineNumber);
            }
            else
            {
                AddDiagnostic(DiagnosticSeverity.Warning, "Unsupported #pragma pack form.", path, lineNumber);
            }
        }

        private void SetPack(int value, string path, int lineNumber)
        {
            if (value == 1 || value == 2 || value == 4 || value == 8 || value == 16)
            {
                _pack = value;
            }
            else
            {
                AddDiagnostic(DiagnosticSeverity.Warning, "Invalid #pragma pack value " + value + ".", path,
                    lineNumber);
            }
        }

        private void AddDiagnostic(DiagnosticSeverity severity, string message, string file, int line)
        {
            _result.Diagnostics.Add(new AnalysisDiagnostic
            {
                Severity = severity,
                Message = message,
                File = file,
                Line = line
            });
        }
    }
}
