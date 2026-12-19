using System.Collections.Generic;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Collects the unresolved elements: one <see cref="MissingDefinition"/> per kind and name, located at its first use.
    /// </summary>
    internal sealed class MissingDefinitionCollector
    {
        private readonly Dictionary<string, MissingDefinition> _byKey = new Dictionary<string, MissingDefinition>();

        /// <summary>
        /// Rows in order of first use.
        /// </summary>
        public List<MissingDefinition> Items { get; } = new List<MissingDefinition>();

        /// <summary>
        /// Key identifying a missing element.
        /// </summary>
        public static string KeyOf(MissingDefinitionKind kind, string name)
        {
            return kind + ":" + name;
        }

        /// <summary>
        /// Records a use of a missing element and returns its key.
        /// </summary>
        public string Add(MissingDefinitionKind kind, string name, string file, int line, string structName,
            bool isInformational = false, string details = null)
        {
            string key = KeyOf(kind, name);
            MissingDefinition item;
            if (!_byKey.TryGetValue(key, out item))
            {
                item = new MissingDefinition
                {
                    Kind = kind,
                    Name = name,
                    File = file,
                    Line = line,
                    StructName = structName,
                    IsInformational = isInformational,
                    Details = details
                };
                _byKey.Add(key, item);
                Items.Add(item);
            }
            else if (!isInformational)
            {
                item.IsInformational = false;
            }

            return key;
        }

        /// <summary>
        /// Returns the row with the given key, or null.
        /// </summary>
        public MissingDefinition Find(string key)
        {
            MissingDefinition item;
            return _byKey.TryGetValue(key, out item) ? item : null;
        }

        /// <summary>
        /// Adds an event to the effect of a missing element.
        /// </summary>
        public void AddAffectedEvent(string key, string eventName)
        {
            MissingDefinition item;
            if (_byKey.TryGetValue(key, out item) && !item.AffectedEvents.Contains(eventName))
            {
                item.AffectedEvents.Add(eventName);
            }
        }
    }
}
