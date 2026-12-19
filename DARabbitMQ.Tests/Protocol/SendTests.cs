using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using DARabbitMQ.Tests.Support;
using EventViewer.Contract.Models;
using EventViewer.MessagesDef;
using Library_DARabbitMQ;
using Library_DARabbitMQ.Protocol;
using Xunit;

namespace DARabbitMQ.Tests.Protocol
{
    /// <summary>
    /// Send through DARabbitMQBrokerService with a fake transport (design document §7, ATT-004).
    /// </summary>
    public class SendTests
    {
        private static DARabbitMQBrokerService Connected(FakeTransport fake)
        {
            var svc = new DARabbitMQBrokerService(() => fake);
            typeof(DARabbitMQBrokerService).GetField("_catalog", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(svc, DefinitionCatalog.Build(new[] { typeof(ComDefs_TEST).Assembly }));
            Assert.True(svc.Connect(new DARabbitMQConnectionInfo { Address = "localhost", Domain = "DOM" }));
            return svc;
        }

        private static ComDefs_TEST.EVT_A Full()
        {
            var pos = new ComDefs_TEST.POS { Xyz = new[] { 1, 2, 3 }, Tag = "tag" };
            return new ComDefs_TEST.EVT_A { Id = 7, Pos = pos, List = new[] { pos, pos }, Vals = new[] { 1.5, 2.5, 3.5, 4.5 }, Name = "hello" };
        }

        private static MessageBuffer Buffer(string name, object message, string host = null)
        {
            return new MessageBuffer { Header = new MessageHeader { MessageName = name, Host = host }, Message = message };
        }

        [Fact]
        public void NotConnected_NothingPublished()
        {
            using (var log = new LogCapture())
            {
                var fake = new FakeTransport();
                var svc = new DARabbitMQBrokerService(() => fake);
                svc.Send(Buffer("EVT_A", Full()));
                Assert.Empty(fake.Published);
                Assert.True(log.Has("WARN", "not connected"));

                fake.OpenResult = false;
                Assert.False(svc.Connect(new DARabbitMQConnectionInfo { Address = "localhost", Domain = "DOM" }));
                svc.Send(Buffer("EVT_A", Full()));
                Assert.Empty(fake.Published);
            }
        }

        [Fact]
        public void ManualWriter_TypeNameAsMessageName_UsesTheCatalogCode()
        {
            using (var log = new LogCapture())
            {
                var fake = new FakeTransport();
                DARabbitMQBrokerService svc = Connected(fake);
                ComDefs_TEST.EVT_A full = Full();
                svc.Send(Buffer(typeof(ComDefs_TEST.EVT_A).Name, full));
                var m = fake.Published.Single();
                Assert.Equal("1234", m.Code);
                Assert.Equal("EVNSERVER", m.Group);
                Assert.Equal(string.Empty, m.PlcId);
                Assert.Equal(StructBytes.ToBytes(full), m.Payload);
                Assert.False(log.Has("WARN", "has code"));
            }
        }

        [Fact]
        public void Group_IsTheHost()
        {
            using (new LogCapture())
            {
                var fake = new FakeTransport();
                Connected(fake).Send(Buffer("1234:EVT_A", Full(), " GRP1 "));
                Assert.Equal("GRP1", fake.Published.Single().Group);
            }
        }

        [Fact]
        public void NullNestedArrays_AreZeroFilled_CallerUnchanged()
        {
            using (new LogCapture())
            {
                var fake = new FakeTransport();
                DARabbitMQBrokerService svc = Connected(fake);
                var empty = new ComDefs_TEST.EVT_A { Id = 3 };
                svc.Send(Buffer("EVT_A", empty));
                var m = fake.Published.Single();
                Assert.Equal(Marshal.SizeOf(typeof(ComDefs_TEST.EVT_A)), m.Payload.Length);
                Assert.Equal(3, m.Payload[0]);
                Assert.All(m.Payload.Skip(2), b => Assert.Equal(0, b));
                Assert.Null(empty.Pos.Xyz);
                Assert.Null(empty.List);

                var partial = new ComDefs_TEST.EVT_A { List = new ComDefs_TEST.POS[2] };
                Assert.All(new PayloadCodec().Encode(partial), b => Assert.Equal(0, b));
                Assert.Null(partial.List[0].Xyz);
            }
        }

        [Fact]
        public void NotInCatalog_UsesTheCodePrefixOfTheName_OrIsDropped()
        {
            using (var log = new LogCapture())
            {
                var fake = new FakeTransport();
                DARabbitMQBrokerService svc = Connected(fake);
                var nic = new NotInCatalog { A = 0x01020304, B = 5 };
                svc.Send(Buffer("9999:Something", nic));
                Assert.Equal("9999", fake.Published.Single().Code);
                Assert.Equal(StructBytes.ToBytes(nic), fake.Published.Single().Payload);

                svc.Send(Buffer("NotInCatalog", nic));
                Assert.Single(fake.Published);
                Assert.True(log.Has("ERROR", "no code"));
            }
        }

        [Fact]
        public void CatalogMapWinsOverTheName_WithAWarning()
        {
            using (var log = new LogCapture())
            {
                var fake = new FakeTransport();
                Connected(fake).Send(Buffer("1111:OLD", Full()));
                Assert.Equal("1234", fake.Published.Single().Code);
                Assert.True(log.Has("WARN", "has code <1111>"));
            }
        }

        [Fact]
        public void RawMessage_IsResentWithTheOriginalBytes()
        {
            using (new LogCapture())
            {
                var fake = new FakeTransport();
                DARabbitMQBrokerService svc = Connected(fake);
                byte[] bytes = { 9, 8, 7, 6, 5 };
                svc.Send(Buffer("4321:X", new RawMessage("4321", "RGRP", "X", RawMessageReason.LengthMismatch, bytes), "OTHER"));
                var m = fake.Published.Single();
                Assert.Equal("4321", m.Code);
                Assert.Equal("RGRP", m.Group);
                Assert.Equal(bytes, m.Payload);

                svc.Send(Buffer("5:Y", new RawMessage("5", null, "Y", RawMessageReason.NoDefinition, bytes), "HOSTG"));
                Assert.Equal("HOSTG", fake.Published.Last().Group);
            }
        }

        [Fact]
        public void SendObject_AndNull()
        {
            using (new LogCapture())
            {
                var fake = new FakeTransport();
                DARabbitMQBrokerService svc = Connected(fake);
                svc.Send((object)Full(), "EVT_A");
                Assert.Equal("1234", fake.Published.Single().Code);
                svc.Send(null, null);
                svc.Send((MessageBuffer)null);
                Assert.Single(fake.Published);
            }
        }
    }
}
