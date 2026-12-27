using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Formatters.Binary;
using DARabbitMQ.Tests.Support;
using EventViewer.Contract.Models;
using EventViewer.MessagesDef;
using Library_DARabbitMQ.Protocol;
using Library_DARabbitMQ.Transport;
using Xunit;

namespace DARabbitMQ.Tests.Protocol
{
    /// <summary>
    /// Received messages: header mapping (design document §5) and RawMessage reasons.
    /// </summary>
    public class MessageBufferFactoryTests
    {
        private static readonly DefinitionCatalog Catalog = DefinitionCatalog.Build(new[] { typeof(ComDefs_TEST).Assembly });

        private static ComDefs_TEST.EVT_A Sample()
        {
            var pos = new ComDefs_TEST.POS { Xyz = new[] { 1, 2, 3 }, Tag = "tag" };
            return new ComDefs_TEST.EVT_A { Id = 7, Pos = pos, List = new[] { pos, pos }, Vals = new[] { 1.5, 2.5, 3.5, 4.5 }, Name = "hello" };
        }

        private static TransportMessage Received(string code, byte[] payload)
        {
            return new TransportMessage { Code = code, Group = "GRP", SourceId = "SRC", Domain = "DOM", RoutingKey = "DOM.GRP." + code, Payload = payload };
        }

        [Fact]
        public void Catalog_IsBuiltFromTheComDefsClass()
        {
            Type t;
            Assert.True(Catalog.TryGetType("1234", out t));
            Assert.Equal(typeof(ComDefs_TEST.EVT_A), t);
            string code;
            Assert.True(Catalog.TryGetCode(typeof(ComDefs_TEST.EVT_A), out code));
            Assert.Equal("1234", code);
            string name;
            Assert.True(Catalog.TryGetEventName("777", out name));
            Assert.Equal("NO_STRUCT", name);
        }

        [Fact]
        public void KnownCode_IsDecoded_AndTheHeaderIsMapped()
        {
            using (new LogCapture())
            {
                ComDefs_TEST.EVT_A sent = Sample();
                MessageBuffer b = new MessageBufferFactory(new PayloadCodec()).Create(Received("1234", StructBytes.ToBytes(sent)), Catalog);
                Assert.Equal("1234:EVT_A", b.Header.MessageName);
                Assert.Equal((short)1234, b.Header.MessageCode);
                Assert.Equal("GRP", b.Header.Host);
                Assert.Equal("SRC", b.Header.Source);
                Assert.Equal(string.Empty, b.Header.IpAdd);
                Assert.True((DateTime.Now - b.Header.ReceivedDate).TotalMinutes < 1);
                var d = Assert.IsType<ComDefs_TEST.EVT_A>(b.Message);
                Assert.Equal(7, d.Id);
                Assert.Equal("hello", d.Name);
                Assert.Equal(sent.Vals, d.Vals);
                Assert.Equal("tag", d.List[1].Tag);
                Assert.Equal(new[] { 1, 2, 3 }, d.Pos.Xyz);
            }
        }

        [Fact]
        public void UnknownCode_IsRawNoDefinition()
        {
            using (new LogCapture())
            {
                MessageBuffer b = new MessageBufferFactory(new PayloadCodec()).Create(Received("99999", new byte[] { 1, 2 }), Catalog);
                var raw = Assert.IsType<RawMessage>(b.Message);
                Assert.Equal(RawMessageReason.NoDefinition, raw.Reason);
                Assert.Equal("99999", b.Header.MessageName);
                Assert.Equal((short)0, b.Header.MessageCode);
                Assert.Equal("0102", raw.Payload.Replace(" ", string.Empty).Replace("-", string.Empty));
                Assert.Equal(2, raw.PayloadLength);
            }
        }

        [Fact]
        public void EventWithoutStruct_IsRawWithItsName()
        {
            using (new LogCapture())
            {
                MessageBuffer b = new MessageBufferFactory(new PayloadCodec()).Create(Received("777", new byte[3]), Catalog);
                var raw = Assert.IsType<RawMessage>(b.Message);
                Assert.Equal(RawMessageReason.EventWithoutStruct, raw.Reason);
                Assert.Equal("NO_STRUCT", raw.EventName);
                Assert.Equal("777:NO_STRUCT", b.Header.MessageName);
                Assert.Equal("GRP", raw.Group);
            }
        }

        [Fact]
        public void ShorterAndLongerPayloads_AreRawLengthMismatch_WarnOnceThenDebug()
        {
            using (var log = new LogCapture())
            {
                var factory = new MessageBufferFactory(new PayloadCodec());
                int size = Marshal.SizeOf(typeof(ComDefs_TEST.EVT_A));
                foreach (int length in new[] { 3, size + 1, size - 1 })
                {
                    var raw = Assert.IsType<RawMessage>(factory.Create(Received("1234", new byte[length]), Catalog).Message);
                    Assert.Equal(RawMessageReason.LengthMismatch, raw.Reason);
                    Assert.Equal(length, raw.PayloadLength);
                    Assert.Equal(length, raw.GetPayloadBytes().Length);
                }
                Assert.Equal(1, log.Count("WARN", "not decoded as EVT_A"));
                Assert.Equal(2, log.Count("DEBUG", "not decoded as EVT_A"));
                Assert.Equal(1, log.Count("WARN", "Payload of EVT_A"));
            }
        }

        [Fact]
        public void TypeThatCannotBeMarshalled_IsRawDecodeError()
        {
            using (new LogCapture())
            {
                var raw = Assert.IsType<RawMessage>(new MessageBufferFactory(new PayloadCodec()).Create(Received("4444", new byte[4]), Catalog).Message);
                Assert.Equal(RawMessageReason.DecodeError, raw.Reason);
            }
        }

        [Fact]
        public void RawMessage_BinaryFormatterRoundTrip_AndPayloadIsCopied()
        {
            byte[] bytes = { 9, 8, 7 };
            var raw = new RawMessage("4321", "G", "EV", RawMessageReason.LengthMismatch, bytes);
            bytes[0] = 0;
            Assert.Equal(new byte[] { 9, 8, 7 }, raw.GetPayloadBytes());
            raw.GetPayloadBytes()[1] = 0;
            Assert.Equal(new byte[] { 9, 8, 7 }, raw.GetPayloadBytes());

            var buffer = new MessageBuffer { Header = new MessageHeader { MessageName = "4321:EV", Host = "G" }, Message = raw };
            var bf = new BinaryFormatter();
            using (var ms = new MemoryStream())
            {
                bf.Serialize(ms, buffer);
                ms.Position = 0;
                var back = (MessageBuffer)bf.Deserialize(ms);
                var r = Assert.IsType<RawMessage>(back.Message);
                Assert.Equal("4321", r.Code);
                Assert.Equal("G", r.Group);
                Assert.Equal("EV", r.EventName);
                Assert.Equal(RawMessageReason.LengthMismatch, r.Reason);
                Assert.Equal(new byte[] { 9, 8, 7 }, r.GetPayloadBytes());
                Assert.Equal(raw.ToString(), r.ToString());
            }
        }

        [Fact]
        public void Codec_DecodeOfEncode_IsIdentity()
        {
            var codec = new PayloadCodec();
            ComDefs_TEST.EVT_A full = Sample();
            byte[] bytes = codec.Encode(full);
            Assert.Equal(StructBytes.ToBytes(full), bytes);
            var d = (ComDefs_TEST.EVT_A)codec.Decode(bytes, full.GetType()).Message;
            Assert.Equal(full.Vals, d.Vals);
            Assert.Equal(full.Pos.Xyz, d.Pos.Xyz);
            Assert.Equal(full.List.Select(p => p.Tag), d.List.Select(p => p.Tag));
        }
    }
}
