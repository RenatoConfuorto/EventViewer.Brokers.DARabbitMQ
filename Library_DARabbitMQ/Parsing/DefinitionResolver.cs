using System;
using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Customizations;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Resolves the parsed declarations into <see cref="StructDefinition"/>s: field types (typedef chains, manual
    /// definitions, builtins), array dimensions, completeness (missing types and constants, propagated to the
    /// structs that contain an incomplete one), layouts and fingerprints. It also answers the expression evaluator for
    /// enum members and sizeof.
    /// </summary>
    internal sealed class DefinitionResolver : ISymbolResolver
    {
        /// <summary>
        /// Pack used by sizeof(struct) in an expression when no #pragma pack is in effect (MSVC default).
        /// </summary>
        public const int DefaultSizeofPack = 8;

        private readonly TypeTable _table;
        private readonly MissingDefinitionCollector _missing;
        private readonly ExpressionEvaluator _evaluator;
        private readonly Dictionary<string, ManualDefinition> _manualTypes =
            new Dictionary<string, ManualDefinition>(StringComparer.Ordinal);

        private readonly Dictionary<ParsedStruct, StructDefinition> _structs =
            new Dictionary<ParsedStruct, StructDefinition>();

        private readonly Dictionary<StructDefinition, HashSet<string>> _structMissing =
            new Dictionary<StructDefinition, HashSet<string>>();

        private readonly HashSet<ParsedStruct> _structsInProgress = new HashSet<ParsedStruct>();
        private readonly Dictionary<string, ResolvedType> _typedefs = new Dictionary<string, ResolvedType>(StringComparer.Ordinal);
        private readonly HashSet<string> _typedefsInProgress = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _manualInProgress = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<ParsedEnumMember, long> _enumValues = new Dictionary<ParsedEnumMember, long>();
        private readonly HashSet<ParsedEnumMember> _enumInProgress = new HashSet<ParsedEnumMember>();

        public DefinitionResolver(TypeTable table, MacroTable macros, IEnumerable<ManualDefinition> manualDefinitions,
            MissingDefinitionCollector missing)
        {
            _table = table;
            _missing = missing;
            var manualConstants = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (ManualDefinition manual in manualDefinitions ?? Enumerable.Empty<ManualDefinition>())
            {
                if (string.IsNullOrWhiteSpace(manual?.Name))
                {
                    continue;
                }

                if (manual.Kind == ManualDefinitionKind.Constant && manual.Value.HasValue)
                {
                    manualConstants[manual.Name.Trim()] = manual.Value.Value;
                }
                else if (manual.Kind == ManualDefinitionKind.Type && !string.IsNullOrWhiteSpace(manual.BaseType))
                {
                    _manualTypes[manual.Name.Trim()] = manual;
                }
            }

            _evaluator = new ExpressionEvaluator(macros, this, manualConstants);
        }

        /// <summary>
        /// Evaluator bound to this resolver (enum members, sizeof, manual constants).
        /// </summary>
        public ExpressionEvaluator Evaluator
        {
            get { return _evaluator; }
        }

        /// <summary>
        /// Resolves every declaration in source order and returns the structs in declaration order.
        /// </summary>
        public List<StructDefinition> ResolveAll()
        {
            foreach (ParsedEnumMember member in _table.EnumMembers.Values)
            {
                var result = new ExpressionResult();
                GetEnumValue(member, result);
                RecordMissing(result, member.Token, null, new HashSet<string>());
            }

            foreach (object declaration in _table.Declarations)
            {
                var typedef = declaration as ParsedTypedef;
                if (typedef != null)
                {
                    ResolveTypedef(typedef);
                }
                else
                {
                    ResolveStruct((ParsedStruct)declaration);
                }
            }

            return _table.Structs.Select(s => _structs[s]).ToList();
        }

        /// <summary>
        /// Finds a resolved struct by name, tag or alias.
        /// </summary>
        public StructDefinition FindStruct(string name)
        {
            ParsedStruct parsed = name == null ? null : _table.FindStruct(name);
            StructDefinition definition;
            return parsed != null && _structs.TryGetValue(parsed, out definition) ? definition : null;
        }

        /// <summary>
        /// Keys of the missing definitions that make the struct incomplete (nested structs included).
        /// </summary>
        public ICollection<string> GetMissingKeys(StructDefinition definition)
        {
            HashSet<string> keys;
            return _structMissing.TryGetValue(definition, out keys) ? (ICollection<string>)keys : new string[0];
        }

        private StructDefinition ResolveStruct(ParsedStruct parsed)
        {
            StructDefinition definition;
            if (_structs.TryGetValue(parsed, out definition))
            {
                return definition;
            }

            if (!_structsInProgress.Add(parsed))
            {
                return null;
            }

            definition = new StructDefinition
            {
                Name = parsed.Name,
                File = parsed.Token.File,
                Line = parsed.Token.Line,
                PragmaPack = parsed.Token.PragmaPack,
                IsTypedef = parsed.IsTypedef
            };
            var missingKeys = new HashSet<string>();
            var problems = new List<string>();
            var unresolved = new HashSet<StructFieldDefinition>();
            if (parsed.UnsupportedProblem != null)
            {
                problems.Add(parsed.UnsupportedProblem + " is not supported");
            }

            foreach (ParsedField parsedField in parsed.Fields)
            {
                StructFieldDefinition field = ResolveField(parsed, parsedField, missingKeys, problems, unresolved);
                definition.Fields.Add(field);
            }

            if (parsed.Fields.Count == 0 && parsed.UnsupportedProblem == null)
            {
                problems.Add("empty struct is not supported");
            }

            definition.IsUnsupported = problems.Count > 0;
            definition.IsComplete = missingKeys.Count == 0;
            var description = new List<string>(problems);
            if (missingKeys.Count > 0)
            {
                description.Add("missing " + string.Join(", ", missingKeys.OrderBy(k => k).Select(DescribeKey)));
            }

            definition.Problem = description.Count > 0 ? string.Join("; ", description) : null;
            _structMissing[definition] = missingKeys;
            _structs[parsed] = definition;
            _structsInProgress.Remove(parsed);

            if (definition.IsComplete && !definition.IsUnsupported)
            {
                LayoutCalculator.Compute(definition, FindStruct);
            }

            definition.Fingerprint = FieldFingerprint.Compute(definition, FindStruct, unresolved);
            return definition;
        }

        private StructFieldDefinition ResolveField(ParsedStruct parsed, ParsedField parsedField,
            HashSet<string> missingKeys, List<string> problems, HashSet<StructFieldDefinition> unresolved)
        {
            var field = new StructFieldDefinition
            {
                Name = parsedField.Name,
                TypeName = parsedField.Type.Text,
                Comment = parsedField.Comment
            };

            ResolvedType type = ResolveSpecifier(parsedField.Type, parsedField.NameToken, parsed.Name);
            var dimensionProblems = new List<string>();
            List<int> dimensions = EvaluateDimensions(parsedField.Dimensions, parsedField.NameToken, parsed.Name,
                missingKeys, dimensionProblems);
            field.Dimensions.AddRange(dimensions);
            field.Dimensions.AddRange(type.Dimensions);
            missingKeys.UnionWith(type.MissingKeys);
            foreach (string problem in dimensionProblems)
            {
                problems.Add("field " + field.Name + ": " + problem);
            }

            if (type.Problem != null)
            {
                problems.Add("field " + field.Name + ": " + type.Problem);
            }

            if (type.Kind == null)
            {
                unresolved.Add(field);
                return field;
            }

            field.Kind = type.Kind.Value;
            if (type.Kind == FieldPrimitiveKind.Struct)
            {
                field.NestedStructName = type.StructName;
                StructDefinition nested = ResolveStruct(_table.FindStruct(type.StructName));
                if (nested == null)
                {
                    problems.Add("field " + field.Name + ": recursive struct " + type.StructName);
                }
                else
                {
                    nested.IsUsedAsField = true;
                    missingKeys.UnionWith(_structMissing[nested]);
                    if (nested.IsUnsupported)
                    {
                        problems.Add("field " + field.Name + ": nested struct " + nested.Name + " is not supported");
                    }
                }
            }

            field.IsCharString = field.Kind == FieldPrimitiveKind.Char && field.Dimensions.Count == 1;
            return field;
        }

        private static string DescribeKey(string key)
        {
            int colon = key.IndexOf(':');
            string kind = key.Substring(0, colon);
            string name = key.Substring(colon + 1);
            return (kind == MissingDefinitionKind.Constant.ToString() ? "constant " : "type ") + name;
        }

        private List<int> EvaluateDimensions(List<List<Token>> expressions, Token site, string structName,
            HashSet<string> missingKeys, List<string> problems)
        {
            var dimensions = new List<int>();
            foreach (List<Token> expression in expressions)
            {
                ExpressionResult result = _evaluator.Evaluate(expression, expression[0].Position, false);
                RecordMissing(result, site, structName, missingKeys);
                string text = string.Join(" ", expression);
                if (result.Error != null)
                {
                    problems.Add("cannot evaluate the dimension [" + text + "] (" + result.Error + ")");
                    dimensions.Add(0);
                }
                else if (!result.Success)
                {
                    dimensions.Add(0);
                }
                else if (result.Value <= 0 || result.Value > int.MaxValue)
                {
                    problems.Add("invalid array dimension [" + text + "] = " + result.Value);
                    dimensions.Add(0);
                }
                else
                {
                    dimensions.Add((int)result.Value);
                }
            }

            return dimensions;
        }

        private void RecordMissing(ExpressionResult result, Token site, string structName, HashSet<string> keys)
        {
            foreach (string name in result.MissingConstants)
            {
                keys.Add(_missing.Add(MissingDefinitionKind.Constant, name, site?.File, site?.Line ?? 0, structName));
            }

            foreach (string name in result.MissingTypes)
            {
                keys.Add(_missing.Add(MissingDefinitionKind.Type, name, site?.File, site?.Line ?? 0, structName));
            }
        }

        /// <summary>
        /// Resolves a type specifier. When <paramref name="site"/> is null the missing names are only returned (the
        /// caller records them), otherwise they are recorded at the site.
        /// </summary>
        private ResolvedType ResolveSpecifier(ParsedTypeSpecifier type, Token site, string structName)
        {
            var resolved = new ResolvedType();
            if (type.IsKeywordType)
            {
                resolved.Kind = BuiltinTypes.FromKeywords(type.Words);
                if (resolved.Kind == null)
                {
                    resolved.Problem = "type '" + type.Text + "' is not supported";
                }

                return resolved;
            }

            string name = type.Words.Count > 0 ? type.Words[0] : null;
            if (name == null)
            {
                resolved.Problem = "missing type";
                return resolved;
            }

            if (type.ElaboratedKeyword == "enum")
            {
                resolved.Kind = FieldPrimitiveKind.Int32;
                return resolved;
            }

            ParsedStruct parsed = _table.FindStruct(name);
            if (parsed != null)
            {
                resolved.Kind = FieldPrimitiveKind.Struct;
                resolved.StructName = parsed.Name;
                return resolved;
            }

            if (type.ElaboratedKeyword == null)
            {
                ParsedTypedef typedef;
                if (_table.Typedefs.TryGetValue(name, out typedef))
                {
                    return Copy(ResolveTypedef(typedef));
                }

                if (_table.Enums.ContainsKey(name))
                {
                    resolved.Kind = FieldPrimitiveKind.Int32;
                    return resolved;
                }

                ManualDefinition manual;
                if (_manualTypes.TryGetValue(name, out manual))
                {
                    return ResolveManual(manual, site, structName);
                }

                FieldPrimitiveKind? windows = BuiltinTypes.FromWindowsName(name);
                if (windows != null)
                {
                    resolved.Kind = windows;
                    return resolved;
                }
            }

            resolved.MissingKeys.Add(site != null
                ? _missing.Add(MissingDefinitionKind.Type, name, site.File, site.Line, structName)
                : MissingDefinitionCollector.KeyOf(MissingDefinitionKind.Type, name));
            return resolved;
        }

        private static ResolvedType Copy(ResolvedType source)
        {
            var copy = new ResolvedType { Kind = source.Kind, StructName = source.StructName, Problem = source.Problem };
            copy.Dimensions.AddRange(source.Dimensions);
            copy.MissingKeys.UnionWith(source.MissingKeys);
            return copy;
        }

        private ResolvedType ResolveTypedef(ParsedTypedef typedef)
        {
            ResolvedType cached;
            if (_typedefs.TryGetValue(typedef.Name, out cached))
            {
                return cached;
            }

            if (!_typedefsInProgress.Add(typedef.Name))
            {
                return new ResolvedType { Problem = "recursive typedef " + typedef.Name };
            }

            ResolvedType resolved;
            if (typedef.UnsupportedProblem != null)
            {
                resolved = new ResolvedType { Problem = typedef.UnsupportedProblem + " type " + typedef.Name };
            }
            else
            {
                ResolvedType baseType = ResolveSpecifier(typedef.Type, typedef.Token, null);
                resolved = new ResolvedType
                {
                    Kind = baseType.Kind,
                    StructName = baseType.StructName,
                    Problem = baseType.Problem
                };
                var problems = new List<string>();
                resolved.Dimensions.AddRange(EvaluateDimensions(typedef.Dimensions, typedef.Token, null,
                    resolved.MissingKeys, problems));
                resolved.Dimensions.AddRange(baseType.Dimensions);
                resolved.MissingKeys.UnionWith(baseType.MissingKeys);
                if (problems.Count > 0)
                {
                    resolved.Problem = "typedef " + typedef.Name + ": " + string.Join("; ", problems);
                }
            }

            _typedefsInProgress.Remove(typedef.Name);
            _typedefs[typedef.Name] = resolved;
            return resolved;
        }

        private ResolvedType ResolveManual(ManualDefinition manual, Token site, string structName)
        {
            if (!_manualInProgress.Add(manual.Name))
            {
                return new ResolvedType { Problem = "recursive manual definition " + manual.Name };
            }

            var type = new ParsedTypeSpecifier { Text = manual.BaseType.Trim() };
            string[] words = type.Text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string word in words)
            {
                if (word == "struct" || word == "enum")
                {
                    type.ElaboratedKeyword = word;
                }
                else if (word != "const" && word != "volatile")
                {
                    type.Words.Add(word);
                }
            }

            ResolvedType resolved = Copy(ResolveSpecifier(type, site, structName));
            if (manual.Length.HasValue && manual.Length.Value > 0)
            {
                resolved.Dimensions.Insert(0, manual.Length.Value);
            }
            else if (manual.Length.HasValue)
            {
                resolved.Problem = "invalid length in the manual definition of " + manual.Name;
            }

            _manualInProgress.Remove(manual.Name);
            return resolved;
        }

        private long GetEnumValue(ParsedEnumMember member, ExpressionResult outer)
        {
            long value;
            if (_enumValues.TryGetValue(member, out value))
            {
                return value;
            }

            if (!_enumInProgress.Add(member))
            {
                outer.SetError("recursive enum value " + member.Name);
                return 0;
            }

            if (member.ValueTokens.Count > 0)
            {
                ExpressionResult result = _evaluator.Evaluate(member.ValueTokens, member.ValueTokens[0].Position, false);
                foreach (string name in result.MissingConstants)
                {
                    outer.AddMissingConstant(name);
                }

                foreach (string name in result.MissingTypes)
                {
                    outer.AddMissingType(name);
                }

                if (result.Error != null)
                {
                    outer.SetError(result.Error);
                }

                value = result.Value;
            }
            else
            {
                value = member.Index == 0 ? 0 : GetEnumValue(member.Owner.Members[member.Index - 1], outer) + 1;
            }

            _enumInProgress.Remove(member);
            _enumValues[member] = value;
            return value;
        }

        /// <inheritdoc />
        public bool TryGetConstant(string name, ExpressionResult result, out long value)
        {
            ParsedEnumMember member;
            if (_table.EnumMembers.TryGetValue(name, out member))
            {
                value = GetEnumValue(member, result);
                return true;
            }

            value = 0;
            return false;
        }

        /// <inheritdoc />
        public bool IsTypeName(IList<Token> tokens)
        {
            if (tokens.Count == 0 || tokens.Any(t => t.Text == "*"))
            {
                return tokens.Count > 0 && IsTypeName(tokens.Where(t => t.Text != "*").ToList());
            }

            if (tokens.Count != 1)
            {
                return false;
            }

            string name = tokens[0].Text;
            return _table.IsDeclaredType(name) || _manualTypes.ContainsKey(name)
                   || BuiltinTypes.FromWindowsName(name) != null;
        }

        /// <inheritdoc />
        public long? GetTypeSize(IList<Token> typeTokens, ExpressionResult result)
        {
            List<Token> tokens = typeTokens.Where(t => t.Text != "const" && t.Text != "volatile").ToList();
            if (tokens.Count == 0)
            {
                result.SetError("empty sizeof");
                return null;
            }

            if (tokens.Any(t => t.Text == "*" || t.Text == "&"))
            {
                result.SetError("sizeof of a pointer is not supported");
                return null;
            }

            var type = new ParsedTypeSpecifier { Text = string.Join(" ", tokens) };
            int start = 0;
            if (tokens[0].Text == "struct" || tokens[0].Text == "enum" || tokens[0].Text == "union"
                || tokens[0].Text == "class")
            {
                type.ElaboratedKeyword = tokens[0].Text == "class" ? "struct" : tokens[0].Text;
                start = 1;
            }

            for (int i = start; i < tokens.Count; i++)
            {
                if (tokens[i].Kind != TokenKind.Identifier)
                {
                    result.SetError("sizeof of an expression is not supported");
                    return null;
                }

                type.Words.Add(tokens[i].Text);
            }

            if (!type.IsKeywordType && type.Words.Count != 1)
            {
                result.SetError("invalid type in sizeof");
                return null;
            }

            ResolvedType resolved = ResolveSpecifier(type, null, null);
            AddMissingKeys(result, resolved.MissingKeys);

            if (resolved.Problem != null)
            {
                result.SetError(resolved.Problem);
            }

            if (resolved.Kind == null || resolved.MissingKeys.Count > 0 || resolved.Problem != null)
            {
                return null;
            }

            long size;
            if (resolved.Kind == FieldPrimitiveKind.Struct)
            {
                ParsedStruct parsed = _table.FindStruct(resolved.StructName);
                StructDefinition definition = ResolveStruct(parsed);
                if (definition == null || definition.IsUnsupported || !definition.IsComplete)
                {
                    if (definition != null)
                    {
                        AddMissingKeys(result, _structMissing[definition]);
                    }

                    result.SetError(definition == null || definition.IsUnsupported
                        ? "sizeof(" + resolved.StructName + ") cannot be computed"
                        : null);
                    return null;
                }

                int pack = typeTokens[0].PragmaPack ?? DefaultSizeofPack;
                size = definition.SizeByPack[pack];
            }
            else
            {
                size = BuiltinTypes.SizeOf(resolved.Kind.Value);
            }

            foreach (int dimension in resolved.Dimensions)
            {
                size *= dimension;
            }

            return size;
        }

        private static void AddMissingKeys(ExpressionResult result, IEnumerable<string> keys)
        {
            foreach (string key in keys)
            {
                string name = key.Substring(key.IndexOf(':') + 1);
                if (key.StartsWith(MissingDefinitionKind.Constant + ":", StringComparison.Ordinal))
                {
                    result.AddMissingConstant(name);
                }
                else
                {
                    result.AddMissingType(name);
                }
            }
        }
    }
}
