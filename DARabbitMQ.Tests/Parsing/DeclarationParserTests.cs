using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Tests.Support;
using Xunit;

namespace DARabbitMQ.Tests.Parsing
{
    public class DeclarationParserTests
    {
        [Fact]
        public void StructForms_PlainTypedefAndAlias()
        {
            var r = HeaderFixture.Analyze(string.Join("\n",
                "struct Plain_T { int a; };",
                "typedef struct Tag_ { int a; struct Plain_T p; } TagT, *PTagT;",
                "typedef struct { short s; } Anon_T;",
                "typedef struct Tag_ TagAlias;",
                "struct User_T { TagAlias t; Anon_T a; Plain_T p; };"));
            Assert.False(r.Struct("Plain_T").IsTypedef);
            Assert.True(r.Structs.Single(s => s.Name == "TagT" || s.Name == "Tag_").IsTypedef);
            Assert.True(r.Struct("Anon_T").IsTypedef);
            var user = r.Struct("User_T");
            Assert.True(user.IsComplete);
            Assert.All(user.Fields, f => Assert.Equal(FieldPrimitiveKind.Struct, f.Kind));
            Assert.Equal(8 + 2 + 4, user.SizeByPack[1]);
        }

        [Fact]
        public void PrimitiveTypes_AndMultipleDeclarators()
        {
            var s = HeaderFixture.Analyze("struct S_T { unsigned short w, w2[2]; long long l; unsigned char uc; bool b; float f; double d; signed char sc; unsigned int u; };").Struct("S_T");
            Assert.Equal(new[] { "w", "w2", "l", "uc", "b", "f", "d", "sc", "u" }, s.Fields.Select(f => f.Name));
            Assert.Equal(FieldPrimitiveKind.UInt16, s.Field("w").Kind);
            Assert.Equal(new[] { 2 }, s.Field("w2").Dimensions);
            Assert.Equal(FieldPrimitiveKind.Int64, s.Field("l").Kind);
            Assert.Equal(FieldPrimitiveKind.UInt8, s.Field("uc").Kind);
            Assert.Equal(FieldPrimitiveKind.Bool8, s.Field("b").Kind);
            Assert.Equal(FieldPrimitiveKind.Float32, s.Field("f").Kind);
            Assert.Equal(FieldPrimitiveKind.Float64, s.Field("d").Kind);
            Assert.Equal(FieldPrimitiveKind.Int8, s.Field("sc").Kind);
            Assert.Equal(FieldPrimitiveKind.UInt32, s.Field("u").Kind);
        }

        [Fact]
        public void NestedStructs_AndTwoDimensionalArrays()
        {
            var r = HeaderFixture.Analyze("struct Pos_T { int x; float y; };\nstruct Outer_T { struct Pos_T p[2][3]; char names[3][8]; short grid[2][5]; };");
            var o = r.Struct("Outer_T");
            Assert.Equal("Pos_T", o.Field("p").NestedStructName);
            Assert.Equal(new[] { 2, 3 }, o.Field("p").Dimensions);
            Assert.Equal(new[] { 3, 8 }, o.Field("names").Dimensions);
            Assert.Equal(FieldPrimitiveKind.Char, o.Field("names").Kind);
            Assert.False(o.Field("names").IsCharString); // only one-dimensional char arrays are strings
            Assert.Equal(new[] { 2, 5 }, o.Field("grid").Dimensions);
            Assert.Equal(6 * 8 + 24 + 20, o.SizeByPack[8]);
            Assert.True(r.Struct("Pos_T").IsUsedAsField);
        }

        [Fact]
        public void TypedefCharArray_BecomesACharString()
        {
            var f = HeaderFixture.Analyze("typedef char STR20[20];\nstruct S_T { STR20 name; STR20 list[3]; };").Struct("S_T");
            Assert.Equal(new[] { 20 }, f.Field("name").Dimensions);
            Assert.True(f.Field("name").IsCharString);
            Assert.Equal(new[] { 3, 20 }, f.Field("list").Dimensions);
            Assert.Equal(FieldPrimitiveKind.Char, f.Field("list").Kind);
            Assert.Equal(80, f.SizeByPack[1]);
        }

        [Fact]
        public void EnumsAndSizeof_AreEvaluated()
        {
            var s = HeaderFixture.Analyze(string.Join("\n",
                "enum E { E0, E1 = 4, E2 };", "typedef enum { X0 = 'A', X1 } XE;",
                "struct P_T { char c; double d; };",
                "struct Z_T { int a[E2]; XE e; enum E e2; char q[sizeof(struct P_T)]; char r[sizeof(int) * 2]; };")).Struct("Z_T");
            Assert.True(s.IsComplete, s.Problem);
            Assert.Equal(new[] { 5 }, s.Field("a").Dimensions);
            Assert.Equal(FieldPrimitiveKind.Int32, s.Field("e").Kind);
            Assert.Equal(FieldPrimitiveKind.Int32, s.Field("e2").Kind);
            Assert.Equal(new[] { 16 }, s.Field("q").Dimensions);
            Assert.Equal(new[] { 8 }, s.Field("r").Dimensions);
        }

        [Theory]
        [InlineData("struct U_T { int a : 3; };")]
        [InlineData("struct U_T { union { int x; float y; } u; };")]
        [InlineData("struct U_T { int *p; };")]
        public void UnsupportedMembers_MarkTheStructUnsupported(string source)
        {
            var s = HeaderFixture.Analyze(source).Struct("U_T");
            Assert.True(s.IsUnsupported);
            Assert.False(string.IsNullOrEmpty(s.Problem));
        }

        [Fact]
        public void UnknownTypeAndConstant_AreMissingDefinitions_ThenManualDefinitionsComplete()
        {
            const string source = "struct M_T { MISSING m; int k[UNDEF_CONST]; };";
            var r = HeaderFixture.Analyze(source);
            Assert.False(r.Struct("M_T").IsComplete);
            Assert.Contains(r.Missing, m => m.Kind == MissingDefinitionKind.Type && m.Name == "MISSING");
            Assert.Contains(r.Missing, m => m.Kind == MissingDefinitionKind.Constant && m.Name == "UNDEF_CONST");

            var r2 = HeaderFixture.Analyze(source,
                new ManualDefinition { Kind = ManualDefinitionKind.Type, Name = "MISSING", BaseType = "char", Length = 10 },
                new ManualDefinition { Kind = ManualDefinitionKind.Constant, Name = "UNDEF_CONST", Value = 3 });
            var s = r2.Struct("M_T");
            Assert.True(s.IsComplete, s.Problem);
            Assert.Equal(10 + 12, s.SizeByPack[1]);
            Assert.DoesNotContain(r2.Missing, m => !m.IsInformational);
        }

        [Fact]
        public void NonStructDeclarations_AreIgnored()
        {
            var r = HeaderFixture.Analyze("class K { public: int a; };\nint func(int a) { return a; }\nextern int g;\nstruct A_T { int a; };");
            Assert.True(r.Struct("A_T").IsComplete);
        }

        [Fact]
        public void EventDefine_LinkedByCommentAndByName()
        {
            var r = HeaderFixture.Analyze(string.Join("\n",
                "#define L2L2_SYNTH 0x10 // goes with L2L2_Other_T", "struct L2L2_Other_T { int a; };",
                "#define L2L2_BYNAME 17", "struct L2L2_ByName_T { int a; };",
                "#define L2L2_NONE 18"));
            var synth = r.Events.Single(e => e.DefineName == "L2L2_SYNTH");
            Assert.Equal("16", synth.Code);
            Assert.Equal("L2L2_Other_T", synth.AutoStructName);
            Assert.Equal(CodeLinkOrigin.Comment, synth.Origin);
            var byName = r.Events.Single(e => e.DefineName == "L2L2_BYNAME");
            Assert.Equal("L2L2_ByName_T", byName.AutoStructName);
            Assert.Equal(CodeLinkOrigin.Name, byName.Origin);
            Assert.Equal(CodeLinkOrigin.None, r.Events.Single(e => e.DefineName == "L2L2_NONE").Origin);
        }
    }
}
