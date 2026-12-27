using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace EventViewer.MessagesDef
{
    /// <summary>
    /// Hand-written definitions with the shape of a generated assembly (found by DefinitionCatalog.Build).
    /// </summary>
    public class ComDefs_TEST
    {
        [Serializable, StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Ansi)]
        public struct POS
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] private int[] _xyz;
            public int[] Xyz { get { return _xyz; } set { _xyz = value; } }
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 8)] private string _tag;
            public string Tag { get { return _tag; } set { _tag = value; } }
        }

        [Serializable, StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Ansi)]
        public struct EVT_A
        {
            private short _id;
            public short Id { get { return _id; } set { _id = value; } }
            private POS _pos;
            public POS Pos { get { return _pos; } set { _pos = value; } }
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)] private POS[] _list;
            public POS[] List { get { return _list; } set { _list = value; } }
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] private double[] _vals;
            public double[] Vals { get { return _vals; } set { _vals = value; } }
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)] private string _name;
            public string Name { get { return _name; } set { _name = value; } }
        }

        public static readonly Dictionary<Type, string> MESSAGES_TEST = new Dictionary<Type, string> { { typeof(EVT_A), "EVT_A" } };
        public static readonly Dictionary<string, Type> CODES_TEST = new Dictionary<string, Type> { { "1234", typeof(EVT_A) }, { "4444", typeof(object) } };
        public static readonly Dictionary<string, string> EVENT_NAMES_TEST = new Dictionary<string, string> { { "1234", "EVT_A" }, { "777", "NO_STRUCT" } };
        // "4444" maps to a type that cannot be marshalled: DecodeError.
        public const int PACK_TEST = 1;
    }
}
