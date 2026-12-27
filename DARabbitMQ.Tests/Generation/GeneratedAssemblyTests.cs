using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Formatters.Binary;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Tests.Support;
using EventViewer.Contract.Helpers;
using Library_DARabbitMQ.Generation;
using Xunit;

namespace DARabbitMQ.Tests.Generation
{
    /// <summary>
    /// DefinitionsBuilder on a synthetic header: names, types, split of multi-dimensional arrays, maps, failures.
    /// </summary>
    public class GeneratedAssemblyTests
    {
        private const string Header = @"
struct Pos_T {
    int x; // x ""quoted"" coord
    float y;
};
struct Scalars_T {
    signed char a_i8; // lower-case name
    int event;
    int value;
    float diameter;
    float Diameter;
    bool Flag;
    unsigned long long U64;
};
struct Arrays_T {
    char Name[20];
    int Vals[3];
    short Grid[2][3]; // 2D numeric
    char Labels[3][8];
    unsigned char Bits[4];
    struct Pos_T Pts[2];
    struct Pos_T Origin;
    double D;
    unsigned char Tail;
};
#pragma pack(push, 1)
struct Packed_T { char C; int I; double D; };
#pragma pack(pop)
struct Bad_T { MISSING_T m; };
";

        private static PlannedEvent E(string code, string type, string structName, string name = null)
        {
            return new PlannedEvent { Code = code, TypeName = type, DefineName = type, StructName = structName, EventName = name ?? type };
        }

        private static GenerationPlan Plan(string area, int pack, AnalysisResult analysis)
        {
            return new GenerationPlan
            {
                Area = area,
                Pack = pack,
                Analysis = analysis,
                Events = new List<PlannedEvent>
                {
                    E("100", "L2L2_SCALARS", "Scalars_T"),
                    E("101", "L2L2_ARRAYS", "Arrays_T", "Arrays Renamed"),
                    E("102", "L2L2_SHARED_A", "Pos_T"),
                    E("103", "L2L2_SHARED_B", "Pos_T"),
                    E("104", "L2L2_NOSTRUCT", null, "No \"struct\" event"),
                    E("105", "L2L2_PACKED", "Packed_T"),
                    E("106", "L2L2_BAD", "Bad_T"),
                }
            };
        }

        private static string NewArea()
        {
            return "Gen " + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        private static Assembly ResolveLoaded(object sender, ResolveEventArgs e)
        {
            return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.FullName == e.Name);
        }

        [Fact]
        public void Build_ProducesTheExpectedAssembly()
        {
            var analysis = HeaderFixture.Analyze(Header);
            string area = NewArea();
            string cls = "ComDefs_" + area.Replace(' ', '_');
            using (var dir = new TempDirectory())
            {
                string target = Path.Combine(dir.Path, area, "ComDefs_" + area + ".dll");
                GenerationOutcome o = DefinitionsBuilder.Build(Plan(area, 8, analysis), target);
                Assert.True(o.Success, string.Join(" | ", o.CompilerErrors));
                Assert.True(File.Exists(target));
                Assert.True(File.Exists(Path.ChangeExtension(target, ".cs")));
                Assert.Equal(new[] { "L2L2_SCALARS", "Arrays Renamed", "L2L2_SHARED_A", "L2L2_SHARED_B", "L2L2_PACKED" }, o.GeneratedEvents);
                Assert.Equal(new[] { "No \"struct\" event" }, o.RawOnlyEvents);
                Assert.Equal("L2L2_BAD", Assert.Single(o.SkippedEvents).EventName);

                Assembly asm = Assembly.LoadFrom(target);
                Assert.Equal("ComDefs_" + area, asm.GetName().Name);
                Type comDefs = asm.GetType("EventViewer.MessagesDef." + cls);
                Assert.NotNull(comDefs);
                string suffix = area.Replace(' ', '_');
                var messages = (Dictionary<Type, string>)comDefs.GetField("MESSAGES_" + suffix).GetValue(null);
                var codes = (Dictionary<string, Type>)comDefs.GetField("CODES_" + suffix).GetValue(null);
                var names = (Dictionary<string, string>)comDefs.GetField("EVENT_NAMES_" + suffix).GetValue(null);
                Func<string, Type> T = comDefs.GetNestedType;

                Assert.Equal(5, messages.Count);
                Assert.Equal("Arrays Renamed", messages[T("L2L2_ARRAYS")]);
                Assert.Equal(5, codes.Count);
                Assert.Equal(T("L2L2_ARRAYS"), codes["101"]);
                Assert.False(codes.ContainsKey("104"));
                Assert.False(codes.ContainsKey("106"));
                Assert.Equal(7, names.Count);
                Assert.Equal("No \"struct\" event", names["104"]);
                Assert.Equal("L2L2_BAD", names["106"]);
                Assert.Equal(8, (int)comDefs.GetField("PACK_" + suffix).GetValue(null));

                Assert.Equal(T("L2L2_SHARED_A").GetProperties().Select(p => p.Name), T("L2L2_SHARED_B").GetProperties().Select(p => p.Name));

                foreach (var pair in new[] { Tuple.Create("L2L2_SCALARS", "Scalars_T"), Tuple.Create("L2L2_ARRAYS", "Arrays_T"), Tuple.Create("L2L2_SHARED_A", "Pos_T"), Tuple.Create("L2L2_PACKED", "Packed_T") })
                {
                    StructDefinition def = analysis.Struct(pair.Item2);
                    Type t = T(pair.Item1);
                    Assert.Equal(def.SizeByPack[def.PragmaPack ?? 8], Marshal.SizeOf(t));
                    Assert.True(t.IsSerializable);
                    Assert.Equal(def.PragmaPack ?? 8, t.StructLayoutAttribute.Pack);
                    Assert.Equal(CharSet.Ansi, t.StructLayoutAttribute.CharSet);
                }

                Type sc = T("L2L2_SCALARS");
                Assert.Equal("SByte A_i8,Int32 Event,Int32 Value,Single Diameter,Single Diameter_2,Boolean Flag,UInt64 U64",
                    string.Join(",", sc.GetProperties().Select(p => p.PropertyType.Name + " " + p.Name)));
                Assert.Equal("lower-case name", sc.GetProperty("A_i8").GetCustomAttribute<DescriptionAttribute>().Description);
                Assert.Equal("x \"quoted\" coord", T("Pos_T").GetProperty("X").GetCustomAttribute<DescriptionAttribute>().Description);
                var flag = sc.GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Single(f => f.FieldType == typeof(bool));
                Assert.Equal(UnmanagedType.U1, flag.GetCustomAttribute<MarshalAsAttribute>().Value);

                // ATT-003: multi-dimensional arrays split as DAMS (NAME_0 ... one member per row)
                Type ar = T("L2L2_ARRAYS");
                Assert.Equal("String Name,Int32[] Vals,Int16[] Grid_0,Int16[] Grid_1,String Labels_0,String Labels_1,String Labels_2,Byte[] Bits,Pos_T[] Pts,Pos_T Origin,Double D,Byte Tail",
                    string.Join(",", ar.GetProperties().Select(p => p.PropertyType.Name + " " + p.Name)));
                Assert.Equal("2D numeric", ar.GetProperty("Grid_1").GetCustomAttribute<DescriptionAttribute>().Description);

                var lengths = new Dictionary<string, int> { { "Name", 20 }, { "Vals", 3 }, { "Grid_0", 3 }, { "Grid_1", 3 }, { "Labels_0", 8 }, { "Labels_2", 8 }, { "Bits", 4 }, { "Pts", 2 } };
                foreach (var kv in lengths)
                    Assert.Equal(kv.Value, Utils.GetArrayPropertyLength(ar.GetProperty(kv.Key)));
                foreach (Type t in messages.Keys)
                    foreach (PropertyInfo p in t.GetProperties())
                        Utils.GetArrayPropertyLength(p);

                // Memory layout: Grid_1 follows Grid_0 (row-major)
                object v = Activator.CreateInstance(ar);
                ar.GetProperty("Name").SetValue(v, "COIL123");
                ar.GetProperty("Grid_0").SetValue(v, new short[] { 1, 2, 3 });
                ar.GetProperty("Grid_1").SetValue(v, new short[] { 4, 5, 6 });
                ar.GetProperty("Labels_1").SetValue(v, "bb");
                ar.GetProperty("Tail").SetValue(v, (byte)0xAB);
                byte[] raw = StructBytes.ToBytes(v);
                int grid = (int)Marshal.OffsetOf(ar, ar.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)[2].Name);
                Assert.Equal(analysis.Struct("Arrays_T").Field("Grid").OffsetByPack[8], grid);
                Assert.Equal(new short[] { 1, 2, 3, 4, 5, 6 }, Enumerable.Range(0, 6).Select(i => BitConverter.ToInt16(raw, grid + 2 * i)));
                Assert.Equal((byte)'C', raw[0]);
                Assert.Equal(0xAB, raw[raw.Length - 8]);

                AppDomain.CurrentDomain.AssemblyResolve += ResolveLoaded;
                try
                {
                    var bf = new BinaryFormatter();
                    using (var ms = new MemoryStream())
                    {
                        bf.Serialize(ms, v);
                        ms.Position = 0;
                        object back = bf.Deserialize(ms);
                        Assert.Equal(raw, StructBytes.ToBytes(back));
                    }
                }
                finally
                {
                    AppDomain.CurrentDomain.AssemblyResolve -= ResolveLoaded;
                }
            }
        }

        [Fact]
        public void Pack1_SizesFollowThePack()
        {
            var analysis = HeaderFixture.Analyze(Header);
            string area = NewArea();
            using (var dir = new TempDirectory())
            {
                string target = Path.Combine(dir.Path, "ComDefs_" + area + ".dll");
                GenerationOutcome o = DefinitionsBuilder.Build(Plan(area, 1, analysis), target);
                Assert.True(o.Success, string.Join(" | ", o.CompilerErrors));
                Type comDefs = Assembly.LoadFrom(target).GetType("EventViewer.MessagesDef.ComDefs_" + area.Replace(' ', '_'));
                Assert.Equal(analysis.Struct("Scalars_T").SizeByPack[1], Marshal.SizeOf(comDefs.GetNestedType("L2L2_SCALARS")));
                Assert.Equal(analysis.Struct("Arrays_T").SizeByPack[1], Marshal.SizeOf(comDefs.GetNestedType("L2L2_ARRAYS")));
                Assert.NotEqual(analysis.Struct("Arrays_T").SizeByPack[1], analysis.Struct("Arrays_T").SizeByPack[8]);
            }
        }

        [Fact]
        public void Failure_LeavesTheExistingAssemblyUntouched()
        {
            var analysis = HeaderFixture.Analyze(Header);
            string area = NewArea();
            using (var dir = new TempDirectory())
            using (new LogCapture())
            {
                string target = Path.Combine(dir.Path, "ComDefs_" + area + ".dll");
                Assert.True(DefinitionsBuilder.Build(Plan(area, 8, analysis), target).Success);
                byte[] before = File.ReadAllBytes(target);
                DateTime stamp = File.GetLastWriteTimeUtc(target);

                GenerationOutcome invalid = DefinitionsBuilder.Build(Plan(area, 3, analysis), target);
                Assert.False(invalid.Success);
                Assert.NotEmpty(invalid.CompilerErrors);
                Assert.Equal(before, File.ReadAllBytes(target));
                Assert.Equal(stamp, File.GetLastWriteTimeUtc(target));

                using (new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    GenerationOutcome locked = DefinitionsBuilder.Build(Plan(area, 1, analysis), target);
                    Assert.False(locked.Success);
                    Assert.NotEmpty(locked.CompilerErrors);
                }
                Assert.Equal(before, File.ReadAllBytes(target));
                Assert.False(DefinitionsBuilder.Build(null, target).Success);
            }
        }

        [Fact]
        public void Compiler_ReportsErrorsOfBrokenSource()
        {
            using (var dir = new TempDirectory())
            {
                CompilationResult r = DefinitionsCompiler.Compile("namespace X { class Y { int z = ; } }", Path.Combine(dir.Path, "Broken.dll"));
                Assert.False(r.Success);
                Assert.NotEmpty(r.Errors);
                Assert.False(File.Exists(Path.Combine(dir.Path, "Broken.dll")));
            }
        }
    }
}
