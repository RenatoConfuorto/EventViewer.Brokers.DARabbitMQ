using DARabbitMQ.Common.Constants;

using EventViewer.Contract.Logging;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Maps of the loaded definition assemblies (<see cref="GeneratedAssemblyCnst"/>): code -> type, type -> code,
    /// code -> event name and type -> event name. Immutable: a new catalog replaces the old one.
    /// Assemblies without the maps give an empty catalog.
    /// </summary>
    internal sealed class DefinitionCatalog
    {
        private readonly Dictionary<string, Type> _typesByCode = new Dictionary<string, Type>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _codesByTypeName = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _eventNamesByCode = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<Type, string> _messages = new Dictionary<Type, string>();
        private readonly HashSet<string> _swapCodes = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// "ComDefs_": the class name of an area without the area.
        /// </summary>
        private static readonly string COMDEFS_PREFIX = GeneratedAssemblyCnst.ComDefsClassName("A").Substring(0, GeneratedAssemblyCnst.ComDefsClassName("A").Length - 1);

        public static DefinitionCatalog Empty { get; } = new DefinitionCatalog();

        private DefinitionCatalog()
        {
        }

        /// <summary>
        /// Type -> event name of all the assemblies (the <c>MESSAGES_&lt;A&gt;</c> maps).
        /// </summary>
        public IReadOnlyDictionary<Type, string> Messages => _messages;

        /// <summary>
        /// Number of codes with a type.
        /// </summary>
        public int CodeCount => _typesByCode.Count;

        public static DefinitionCatalog Build(IEnumerable<Assembly> assemblies)
        {
            DefinitionCatalog catalog = new DefinitionCatalog();
            if (assemblies == null)
                return catalog;

            foreach (Assembly assembly in assemblies.Where(a => a != null))
            {
                foreach (Type comDefs in GetTypes(assembly).Where(IsComDefs))
                    catalog.Add(comDefs);
            }
            return catalog;
        }

        public bool TryGetType(string code, out Type type)
        {
            type = null;
            return code != null && _typesByCode.TryGetValue(code, out type);
        }

        /// <summary>
        /// Code of a message type, matched by full name (the type of a recording may come from another load of the assembly).
        /// </summary>
        public bool TryGetCode(Type type, out string code)
        {
            code = null;
            return type?.FullName != null && _codesByTypeName.TryGetValue(type.FullName, out code);
        }

        /// <summary>
        /// Event name of a code, also for the events without struct.
        /// </summary>
        public bool TryGetEventName(string code, out string eventName)
        {
            eventName = null;
            if (code == null)
                return false;
            if (_eventNamesByCode.TryGetValue(code, out eventName) && !String.IsNullOrEmpty(eventName))
                return true;
            return _typesByCode.TryGetValue(code, out Type type) && _messages.TryGetValue(type, out eventName);
        }

        /// <summary>
        /// True when the payload of the code is in PLC byte order (<c>SWAP_&lt;A&gt;</c>, ATT-007); false for the
        /// assemblies generated before the map existed.
        /// </summary>
        public bool IsSwapped(string code) => code != null && _swapCodes.Contains(code);

        /// <summary>
        /// Number of codes in PLC byte order.
        /// </summary>
        public int SwapCount => _swapCodes.Count;

        private static bool IsComDefs(Type type)
            => type.IsClass
            && type.Namespace == GeneratedAssemblyCnst.NAMESPACE
            && type.Name.StartsWith(COMDEFS_PREFIX, StringComparison.Ordinal)
            && type.Name.Length > COMDEFS_PREFIX.Length;

        private void Add(Type comDefs)
        {
            // The suffix is already a sanitized area name
            string area = comDefs.Name.Substring(COMDEFS_PREFIX.Length);

            if (ReadField(comDefs, GeneratedAssemblyCnst.MessagesField(area)) is Dictionary<Type, string> messages)
            {
                foreach (KeyValuePair<Type, string> m in messages.Where(m => m.Key != null))
                    _messages[m.Key] = m.Value;
            }

            if (ReadField(comDefs, GeneratedAssemblyCnst.CodesField(area)) is Dictionary<string, Type> codes)
            {
                foreach (KeyValuePair<string, Type> c in codes.Where(c => c.Key != null && c.Value != null))
                {
                    if (_typesByCode.ContainsKey(c.Key))
                        Logger_Manager.LogWarn($"Code <{c.Key}> defined more than once in the definitions: <{_typesByCode[c.Key].FullName}> kept");
                    else
                        _typesByCode.Add(c.Key, c.Value);

                    if (c.Value.FullName != null && !_codesByTypeName.ContainsKey(c.Value.FullName))
                        _codesByTypeName.Add(c.Value.FullName, c.Key);
                }
            }

            if (ReadField(comDefs, GeneratedAssemblyCnst.EventNamesField(area)) is Dictionary<string, string> names)
            {
                foreach (KeyValuePair<string, string> n in names.Where(n => n.Key != null && !_eventNamesByCode.ContainsKey(n.Key)))
                    _eventNamesByCode.Add(n.Key, n.Value);
            }

            // Absent in the assemblies generated before ATT-007: no code is swapped
            if (ReadField(comDefs, GeneratedAssemblyCnst.SwapField(area)) is IEnumerable<string> swapCodes)
            {
                foreach (string code in swapCodes.Where(c => c != null))
                    _swapCodes.Add(code);
            }
        }

        private static object ReadField(Type owner, string name)
        {
            try
            {
                return owner.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
            }
            catch (Exception ex)
            {
                Logger_Manager.LogWarn($"Cannot read {owner.FullName}.{name}: {ex.Message}");
                return null;
            }
        }

        private static IEnumerable<Type> GetTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.Where(t => t != null);
            }
            catch (Exception ex)
            {
                Logger_Manager.LogWarn($"Cannot read the types of <{assembly.FullName}>: {ex.Message}");
                return Enumerable.Empty<Type>();
            }
        }
    }
}
