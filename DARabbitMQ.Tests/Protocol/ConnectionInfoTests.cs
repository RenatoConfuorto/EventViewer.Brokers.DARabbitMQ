using DARabbitMQ.Tests.Support;
using Library_DARabbitMQ;
using Xunit;

namespace DARabbitMQ.Tests.Protocol
{
    public class ConnectionInfoTests
    {
        private static DARabbitMQConnectionInfo Parse(string text)
        {
            return (DARabbitMQConnectionInfo)new DARabbitMQConnectionInfo().FromString(text);
        }

        [Fact]
        public void Defaults()
        {
            var ci = Parse("localhost");
            Assert.Equal("localhost", ci.Address);
            Assert.Equal(5672, ci.Port);
            Assert.Null(ci.Domain);
            Assert.Equal("/", ci.VirtualHost);
            Assert.Equal("dca.middleware", ci.ExchangeName);
            Assert.Equal("localhost", ci.ToString());
        }

        [Fact]
        public void FullString_RoundTrips()
        {
            var ci = Parse("h:5673;domain=D1;VHost=/v;Exchange=ex");
            Assert.Equal("h", ci.Address);
            Assert.Equal(5673, ci.Port);
            Assert.Equal("D1", ci.Domain);
            Assert.Equal("/v", ci.VirtualHost);
            Assert.Equal("ex", ci.ExchangeName);
            Assert.Equal("h:5673;Domain=D1;VHost=/v;Exchange=ex", ci.ToString());
            Assert.Equal(ci.ToString(), Parse(ci.ToString()).ToString());
        }

        [Fact]
        public void LegacyCredentials_AreIgnoredSilently_AndNeverWritten()
        {
            using (var log = new LogCapture())
            {
                var ci = Parse("h:5673;Domain=D;User=u;Password=secret;VHost=v");
                Assert.Equal("h:5673;Domain=D;VHost=v", ci.ToString());
                Assert.DoesNotContain(log.Lines, l => l.Contains("unknown key"));
                Assert.DoesNotContain(log.Lines, l => l.Contains("secret"));
            }
            Assert.Null(typeof(DARabbitMQConnectionInfo).GetProperty("UserName"));
            Assert.Null(typeof(DARabbitMQConnectionInfo).GetProperty("Password"));
        }

        [Fact]
        public void InvalidPartsAndPort_AreWarnings()
        {
            using (var log = new LogCapture())
            {
                var ci = Parse("h:abc;junk;Foo=1;Domain=D");
                Assert.Equal("h", ci.Address);
                Assert.Equal(5672, ci.Port);
                Assert.Equal("D", ci.Domain);
                Assert.True(log.Has("WARN", "invalid port"));
                Assert.True(log.Has("WARN", "invalid part"));
                Assert.True(log.Has("WARN", "unknown key"));
            }
        }

        [Fact]
        public void FromString_ResetsPreviousValues()
        {
            var ci = new DARabbitMQConnectionInfo();
            ci.FromString("a:1;Domain=X;VHost=v");
            ci.FromString("");
            Assert.Null(ci.Address);
            Assert.Null(ci.Domain);
            Assert.Equal(5672, ci.Port);
            Assert.Equal("/", ci.VirtualHost);
        }
    }
}
