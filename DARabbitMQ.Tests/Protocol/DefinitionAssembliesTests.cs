using System;
using System.Reflection;
using DARabbitMQ.Tests.Support;
using Library_DARabbitMQ;
using Library_DARabbitMQ.Protocol;
using Xunit;

namespace DARabbitMQ.Tests.Protocol
{
    /// <summary>
    /// Loading of the definition assemblies of an area by DARabbitMQBrokerService.
    /// </summary>
    public class DefinitionAssembliesTests
    {
        [Fact]
        public void Load_WithoutAssemblies_LeavesEmptyDefinitions_AndWarns()
        {
            using (var log = new LogCapture())
            {
                int registered = 0;
                var svc = new DARabbitMQBrokerService(() => new FakeTransport(), a => new string[0],
                    a => { registered++; return new Assembly[0]; });
                svc.SetArea("NEW_AREA");

                svc.LoadAndRegisterDefinitionAssemblies();

                Assert.NotNull(svc.MessagesDefinitions);
                Assert.Empty(svc.MessagesDefinitions);
                Assert.Same(DefinitionCatalog.Empty, svc.Catalog);
                Assert.Equal(0, registered);
                Assert.True(log.Has("WARN", "no message definitions for area <NEW_AREA> yet: run Update definitions"));
            }
        }

        [Fact]
        public void Load_WithAssemblies_RegistersThem()
        {
            using (new LogCapture())
            {
                string registeredArea = null;
                var svc = new DARabbitMQBrokerService(() => new FakeTransport(), a => new[] { "x.dll" },
                    a => { registeredArea = a; return new Assembly[0]; });
                svc.SetArea("AREA");

                svc.LoadAndRegisterDefinitionAssemblies();

                Assert.Equal("AREA", registeredArea);
                Assert.Empty(svc.MessagesDefinitions);
            }
        }

        [Fact]
        public void Load_RegistrationErrors_AreNotSwallowed()
        {
            using (new LogCapture())
            {
                var svc = new DARabbitMQBrokerService(() => new FakeTransport(), a => new[] { "x.dll" },
                    a => throw new InvalidOperationException("boom"));
                svc.SetArea("AREA");

                Assert.Throws<InvalidOperationException>(() => svc.LoadAndRegisterDefinitionAssemblies());
            }
        }
    }
}
