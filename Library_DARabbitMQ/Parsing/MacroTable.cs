using System;
using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Object-like macros with their visibility range in the preprocessed stream, so that a lookup made after the whole
    /// stream is built still honours #undef and redefinitions.
    /// </summary>
    internal sealed class MacroTable
    {
        private readonly Dictionary<string, List<MacroDefinition>> _byName =
            new Dictionary<string, List<MacroDefinition>>(StringComparer.Ordinal);

        /// <summary>
        /// Every #define in source order.
        /// </summary>
        public List<MacroDefinition> All { get; } = new List<MacroDefinition>();

        /// <summary>
        /// Adds a definition; returns the definition it hides (redefinition), or null.
        /// </summary>
        public MacroDefinition Define(MacroDefinition definition)
        {
            MacroDefinition previous = Lookup(definition.Name, definition.DefinedAt);
            if (previous != null)
            {
                previous.UndefinedAt = definition.DefinedAt;
            }

            List<MacroDefinition> list;
            if (!_byName.TryGetValue(definition.Name, out list))
            {
                list = new List<MacroDefinition>();
                _byName.Add(definition.Name, list);
            }

            list.Add(definition);
            All.Add(definition);
            return previous;
        }

        /// <summary>
        /// Hides the macro from the given position.
        /// </summary>
        public void Undefine(string name, int position)
        {
            MacroDefinition current = Lookup(name, position);
            if (current != null)
            {
                current.UndefinedAt = position;
            }
        }

        /// <summary>
        /// Returns the definition visible at the given position, or null.
        /// </summary>
        public MacroDefinition Lookup(string name, int position)
        {
            List<MacroDefinition> list;
            if (!_byName.TryGetValue(name, out list))
            {
                return null;
            }

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].DefinedAt <= position && position < list[i].UndefinedAt)
                {
                    return list[i];
                }
            }

            return null;
        }
    }
}
