using System.Collections.Generic;
using DARabbitMQ.Tests.Support;
using EventViewer.Contract.Models;
using Library_DARabbitMQ;
using Library_DARabbitMQ.Protocol;
using Library_DARabbitMQ.Transport;
using Xunit;

namespace DARabbitMQ.Tests.Protocol
{
    /// <summary>
    /// Connection life cycle of DARabbitMQBrokerService with a fake transport.
    /// </summary>
    public class BrokerServiceTests
    {
        private static DARabbitMQConnectionInfo Info(string text = "localhost;Domain=DOM")
        {
            return (DARabbitMQConnectionInfo)new DARabbitMQConnectionInfo().FromString(text);
        }

        [Fact]
        public void Connect_PassesTheSettings_WithConstantCredentials()
        {
            using (new LogCapture())
            {
                var fake = new FakeTransport();
                var svc = new DARabbitMQBrokerService(() => fake);
                Assert.True(svc.Connect(Info(" host:5673;Domain= D1 ;User=u;Password=p")));
                Assert.True(svc.IsConnected);
                Assert.Equal("host", fake.Settings.Host);
                Assert.Equal(5673, fake.Settings.Port);
                Assert.Equal("D1", fake.Settings.Domain);
                Assert.Equal("guest", fake.Settings.UserName);
                Assert.Equal("guest", fake.Settings.Password);
                Assert.Equal("/", fake.Settings.VirtualHost);
                Assert.Equal("dca.middleware", fake.Settings.ExchangeName);
                svc.Dispose();
            }
        }

        [Fact]
        public void Connect_WithoutDomain_Fails()
        {
            using (new LogCapture())
            {
                int created = 0;
                var svc = new DARabbitMQBrokerService(() => { created++; return new FakeTransport(); });
                Assert.False(svc.Connect(Info("localhost")));
                Assert.Equal(0, created);
                Assert.False(svc.IsConnected);
            }
        }

        [Fact]
        public void Disconnect_RaisesNoConnectionDown()
        {
            using (new LogCapture())
            {
                var fake = new FakeTransport();
                var svc = new DARabbitMQBrokerService(() => fake);
                int down = 0;
                svc.ConnectionDown += (s, e) => down++;
                Assert.True(svc.Connect(Info()));
                svc.Disconnect();
                Assert.True(fake.Closed);
                Assert.False(svc.IsConnected);
                Assert.Equal(0, down);
            }
        }

        [Fact]
        public void ConnectionLostAndRestored_RaiseDownThenUpOnce()
        {
            using (new LogCapture())
            {
                var fake = new FakeTransport();
                var svc = new DARabbitMQBrokerService(() => fake);
                int down = 0, up = 0;
                svc.ConnectionDown += (s, e) => down++;
                svc.ConnectionUp += (s, e) => up++;
                Assert.True(svc.Connect(Info()));
                fake.RaiseConnectionEstablished();
                Assert.Equal(0, up);
                fake.RaiseConnectionLost();
                fake.RaiseConnectionEstablished();
                fake.RaiseConnectionEstablished();
                Assert.Equal(1, down);
                Assert.Equal(1, up);
                svc.Disconnect();
            }
        }

        [Fact]
        public void ReceivedMessages_AreDeliveredOnlyFromTheCurrentTransport()
        {
            using (new LogCapture())
            {
                var transports = new List<FakeTransport>();
                var svc = new DARabbitMQBrokerService(() => { var t = new FakeTransport(); transports.Add(t); return t; });
                var received = new List<MessageBuffer>();
                svc.MessageReceived += (s, m) => received.Add(m);
                Assert.True(svc.Connect(Info()));
                Assert.True(svc.Connect(Info()));
                transports[0].Receive(new TransportMessage { Code = "1", Group = "G", Payload = new byte[1] });
                Assert.Empty(received);
                transports[1].Receive(new TransportMessage { Code = "1", Group = "G", Payload = new byte[1] });
                var raw = Assert.IsType<RawMessage>(Assert.Single(received).Message);
                Assert.Equal(RawMessageReason.NoDefinition, raw.Reason);
                svc.Disconnect();
            }
        }
    }
}
