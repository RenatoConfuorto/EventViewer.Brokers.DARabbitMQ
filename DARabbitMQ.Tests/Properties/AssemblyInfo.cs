using System.Reflection;
using System.Runtime.InteropServices;
using Xunit;

[assembly: AssemblyTitle("DARabbitMQ.Tests")]
[assembly: AssemblyDescription("Unit tests of the DARabbitMQ broker")]
[assembly: AssemblyProduct("DARabbitMQ.Tests")]
[assembly: ComVisible(false)]
[assembly: Guid("4d48d923-1157-446b-a089-4684066f7810")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

// Logger_Manager is static: the tests that capture the log must not run in parallel.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
