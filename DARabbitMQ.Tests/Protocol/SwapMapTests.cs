using System;
using System.Linq;
using System.Reflection;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Tests.Support;
using Library_DARabbitMQ.Protocol;
using Xunit;

namespace DARabbitMQ.Tests.Protocol
{
    /// <summary>
    /// PLC byte order (ATT-007): the swap map of a generated type, kind by kind (8/16/32/64-bit, strings with even and
    /// odd length, nested structs, arrays of values and of structs) and the codec round trip.
    /// </summary>
    public class SwapMapTests
    {
        private static readonly Lazy<Type> _kinds = new Lazy<Type>(() =>
        {
            GenerationPlan plan;
            AssignmentModel model;
            return PlcFixture.EventType(PlcFixture.Generate(PlcFixture.Analysis, null, 1, out plan, out model), "L2L1_KINDS");
        });

        private static Type Kinds
        {
            get { return _kinds.Value; }
        }

        private static int Offset(string field)
        {
            return PlcFixture.Analysis.Struct("L2L1_Kinds_T").Field(field).OffsetByPack[1];
        }

        [Fact]
        public void Map_ListsEveryValueToSwap_WithTheAnalyzerOffsets()
        {
            SwapMap map = SwapMap.For(Kinds);
            Assert.Same(map, SwapMap.For(Kinds));
            Assert.Equal(PlcFixture.Analysis.Struct("L2L1_Kinds_T").SizeByPack[1], map.Size);

            int nest = Offset("Nest");
            int nestArr = Offset("NestArr");
            var expected = new[]
            {
                new SwapOperation(Offset("I32"), SwapKind.Word32, 1),
                new SwapOperation(Offset("U32"), SwapKind.Word32, 1),
                new SwapOperation(Offset("F32"), SwapKind.Word32, 1),
                new SwapOperation(Offset("F64"), SwapKind.Word64, 1),
                new SwapOperation(Offset("I64"), SwapKind.Word64, 1),
                new SwapOperation(Offset("Even"), SwapKind.BytePairs, 4),
                new SwapOperation(Offset("Odd"), SwapKind.BytePairs, 5),
                new SwapOperation(Offset("Arr"), SwapKind.Word32, 2),
                new SwapOperation(Offset("DArr"), SwapKind.Word64, 2),
                new SwapOperation(nest, SwapKind.Word32, 1),
                new SwapOperation(nest + 4, SwapKind.BytePairs, 5),
                new SwapOperation(nestArr, SwapKind.Word32, 1),
                new SwapOperation(nestArr + 4, SwapKind.BytePairs, 5),
                new SwapOperation(nestArr + 11, SwapKind.Word32, 1),
                new SwapOperation(nestArr + 15, SwapKind.BytePairs, 5),
            };
            Assert.Equal(expected.Select(o => o.ToString()).OrderBy(s => s),
                map.Operations.Select(o => o.ToString()).OrderBy(s => s));
        }

        [Fact]
        public void Apply_ChangesOnlyThe32And64BitValuesAndTheStrings_AndIsItsOwnInverse()
        {
            SwapMap map = SwapMap.For(Kinds);
            byte[] original = Enumerable.Range(0, map.Size).Select(i => (byte)i).ToArray();
            byte[] b = map.ApplyToCopy(original);

            Func<string, int, byte[]> at = (f, n) => b.Skip(Offset(f)).Take(n).ToArray();
            Func<int, int[], byte[]> bytes = (start, order) => order.Select(i => (byte)(start + i)).ToArray();

            // 8 and 16-bit values unchanged
            Assert.Equal(original.Take(Offset("I32")), b.Take(Offset("I32")));
            // 32-bit: the two 16-bit halves exchanged
            Assert.Equal(bytes(Offset("I32"), new[] { 2, 3, 0, 1 }), at("I32", 4));
            Assert.Equal(bytes(Offset("F32"), new[] { 2, 3, 0, 1 }), at("F32", 4));
            Assert.Equal(bytes(Offset("Arr") + 4, new[] { 2, 3, 0, 1 }), b.Skip(Offset("Arr") + 4).Take(4));
            // 64-bit: the four 16-bit words in reverse order
            Assert.Equal(bytes(Offset("F64"), new[] { 6, 7, 4, 5, 2, 3, 0, 1 }), at("F64", 8));
            Assert.Equal(bytes(Offset("DArr") + 8, new[] { 6, 7, 4, 5, 2, 3, 0, 1 }), b.Skip(Offset("DArr") + 8).Take(8));
            // strings: bytes exchanged in pairs, the odd trailing byte unchanged
            Assert.Equal(bytes(Offset("Even"), new[] { 1, 0, 3, 2 }), at("Even", 4));
            Assert.Equal(bytes(Offset("Odd"), new[] { 1, 0, 3, 2, 4 }), at("Odd", 5));
            // nested struct and second element of the array of structs
            int second = Offset("NestArr") + 11;
            Assert.Equal(bytes(second, new[] { 2, 3, 0, 1 }), b.Skip(second).Take(4));
            Assert.Equal(bytes(second + 4, new[] { 1, 0, 3, 2, 4 }), b.Skip(second + 4).Take(5));
            Assert.Equal(original.Skip(second + 9).Take(2), b.Skip(second + 9).Take(2)); // short W
            // bool and byte array unchanged
            Assert.Equal(original.Skip(Offset("Flag")), b.Skip(Offset("Flag")));

            map.Apply(b);
            Assert.Equal(original, b);
        }

        [Fact]
        public void Apply_IgnoresValuesBeyondTheBuffer()
        {
            SwapMap map = SwapMap.For(Kinds);
            byte[] shortBuffer = Enumerable.Range(0, Offset("I32") + 6).Select(i => (byte)i).ToArray();
            byte[] b = map.ApplyToCopy(shortBuffer);
            Assert.Equal(new byte[] { 7, 8, 5, 6 }.Select(x => (byte)(x + Offset("I32") - 5)), b.Skip(Offset("I32")).Take(4));
            Assert.Equal(shortBuffer.Skip(Offset("U32")), b.Skip(Offset("U32")));
        }

        [Fact]
        public void Codec_EncodeSwapsAfterEncoding_DecodeSwapsBeforeDecoding()
        {
            object v = Activator.CreateInstance(Kinds);
            Action<string, object> set = (p, x) => Kinds.GetProperty(p).SetValue(v, x);
            set("S16", (short)0x1122);
            set("I32", 0x11223344);
            set("F32", 1270f);
            set("F64", 2.06);
            set("I64", 0x0102030405060708L);
            set("Even", "TEST"); // char[4]: 3 chars and the terminator
            set("Odd", "COIL3014"); // longer than the field: truncated by the marshaller
            set("Arr", new[] { 1, -2 });
            set("DArr", new[] { 1.5, -2.5 });
            set("Bytes", new byte[] { 1, 2, 3 });

            var codec = new PayloadCodec();
            byte[] natural = codec.Encode(v);
            byte[] plc = codec.Encode(v, true);
            Assert.Equal(SwapMap.For(Kinds).ApplyToCopy(natural), plc);
            Assert.Equal(new byte[] { 0x22, 0x11, 0x44, 0x33 }, plc.Skip(Offset("I32")).Take(4));
            Assert.Equal(new byte[] { 0x22, 0x11 }, plc.Skip(Offset("S16")).Take(2));
            // 08 07 | 06 05 | 04 03 | 02 01 -> words in reverse order
            Assert.Equal(new byte[] { 0x02, 0x01, 0x04, 0x03, 0x06, 0x05, 0x08, 0x07 }, plc.Skip(Offset("I64")).Take(8));
            Assert.Equal((byte)'E', plc[Offset("Even")]);

            DecodeResult back = codec.Decode(plc, Kinds, true);
            Assert.True(back.Success, back.Error);
            Assert.Equal(natural, StructBytes.ToBytes(back.Message));
            Assert.Equal(0x11223344, PlcFixture.Get(back.Message, "I32"));
            Assert.Equal(2.06, PlcFixture.Get(back.Message, "F64"));
            Assert.Equal("TES", PlcFixture.Get(back.Message, "Even"));

            // Without the flag the PLC bytes are decoded as they are
            DecodeResult raw = codec.Decode(plc, Kinds);
            Assert.NotEqual(0x11223344, PlcFixture.Get(raw.Message, "I32"));
            Assert.Equal(natural, codec.Encode(v));
        }
    }
}
