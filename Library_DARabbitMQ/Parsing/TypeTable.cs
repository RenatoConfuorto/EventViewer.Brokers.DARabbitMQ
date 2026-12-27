using System;
using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Registry of the declarations found by the <see cref="DeclarationParser"/>. Struct tags and ordinary names share
    /// one namespace (C++ rules).
    /// </summary>
    internal sealed class TypeTable
    {
        private readonly Dictionary<string, ParsedStruct> _structsByName =
            new Dictionary<string, ParsedStruct>(StringComparer.Ordinal);

        private readonly Dictionary<string, string> _structAliases = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Structs and typedefs in declaration order.
        /// </summary>
        public List<object> Declarations { get; } = new List<object>();

        /// <summary>
        /// Structs in declaration order.
        /// </summary>
        public List<ParsedStruct> Structs { get; } = new List<ParsedStruct>();

        /// <summary>
        /// Typedefs to non-struct types.
        /// </summary>
        public Dictionary<string, ParsedTypedef> Typedefs { get; } =
            new Dictionary<string, ParsedTypedef>(StringComparer.Ordinal);

        /// <summary>
        /// Enums by tag or typedef name.
        /// </summary>
        public Dictionary<string, ParsedEnum> Enums { get; } = new Dictionary<string, ParsedEnum>(StringComparer.Ordinal);

        /// <summary>
        /// Enumerators by name.
        /// </summary>
        public Dictionary<string, ParsedEnumMember> EnumMembers { get; } =
            new Dictionary<string, ParsedEnumMember>(StringComparer.Ordinal);

        /// <summary>
        /// Registers a struct; returns the struct already registered with the same name or tag (the new one is then
        /// not registered), or null.
        /// </summary>
        public ParsedStruct AddStruct(ParsedStruct parsed)
        {
            ParsedStruct existing = FindStruct(parsed.Name);
            if (existing == null && parsed.Tag != null && parsed.Tag != parsed.Name)
            {
                existing = FindStruct(parsed.Tag);
            }

            if (existing != null)
            {
                return existing;
            }

            _structsByName[parsed.Name] = parsed;
            if (parsed.Tag != null)
            {
                _structsByName[parsed.Tag] = parsed;
            }

            Structs.Add(parsed);
            Declarations.Add(parsed);
            return null;
        }

        /// <summary>
        /// Registers an alias of a struct (typedef struct Tag Alias;).
        /// </summary>
        public void AddStructAlias(string alias, string target)
        {
            if (alias != target && !_structsByName.ContainsKey(alias))
            {
                _structAliases[alias] = target;
            }
        }

        /// <summary>
        /// Registers a typedef; false when the name is already used.
        /// </summary>
        public bool AddTypedef(ParsedTypedef typedef)
        {
            if (Typedefs.ContainsKey(typedef.Name) || FindStruct(typedef.Name) != null)
            {
                return false;
            }

            Typedefs.Add(typedef.Name, typedef);
            Declarations.Add(typedef);
            return true;
        }

        /// <summary>
        /// Registers an enum and its members under the given names.
        /// </summary>
        public void AddEnum(ParsedEnum parsed, IEnumerable<string> names)
        {
            foreach (string name in names)
            {
                if (name != null && !Enums.ContainsKey(name))
                {
                    Enums.Add(name, parsed);
                }
            }

            foreach (ParsedEnumMember member in parsed.Members)
            {
                if (!EnumMembers.ContainsKey(member.Name))
                {
                    EnumMembers.Add(member.Name, member);
                }
            }
        }

        /// <summary>
        /// Finds a struct by name, tag or alias.
        /// </summary>
        public ParsedStruct FindStruct(string name)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            while (name != null && seen.Add(name))
            {
                ParsedStruct parsed;
                if (_structsByName.TryGetValue(name, out parsed))
                {
                    return parsed;
                }

                string target;
                name = _structAliases.TryGetValue(name, out target) ? target : null;
            }

            return null;
        }

        /// <summary>
        /// True when the name is a declared type (struct, alias, typedef or enum).
        /// </summary>
        public bool IsDeclaredType(string name)
        {
            return FindStruct(name) != null || _structAliases.ContainsKey(name) || Typedefs.ContainsKey(name)
                   || Enums.ContainsKey(name);
        }
    }
}
