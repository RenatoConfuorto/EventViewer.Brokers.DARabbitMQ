using System;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Import;
using DARabbitMQ.Tests.Support;
using Library_DARabbitMQ.Import;
using Xunit;

namespace DARabbitMQ.Tests.Import
{
    /// <summary>
    /// Handling of the popup results by DefinitionImportWorkflow.
    /// </summary>
    public class DefinitionImportWorkflowTests
    {
        private sealed class FixedResultHost : IImportHost
        {
            private readonly object _result;

            public FixedResultHost(object result)
            {
                _result = result;
            }

            public object OpenPopup(string viewName, object parameters) => _result;

            public T RunWithWait<T>(string title, string text, Func<T> operation) => operation();

            public void ShowMessage(string message, string title)
            {
            }

            public bool AskConfirmation(string message, string title) => true;
        }

        private static DefinitionImportWorkflow Workflow(object popupResult)
        {
            return new DefinitionImportWorkflow(new FixedResultHost(popupResult),
                r => throw new InvalidOperationException("no analysis expected"),
                (p, t) => throw new InvalidOperationException("no generation expected"));
        }

        [Fact]
        public void Run_NullFromSetupPopup_IsACancel()
        {
            using (var log = new LogCapture())
            {
                Assert.False(Workflow(null).Run("AREA", "target.dll"));
                Assert.True(log.Has("DEBUG", "cancelled by the user (source selection)"));
            }
        }

        [Fact]
        public void Run_ResultOfAnotherType_IsReported_NotTakenAsCancel()
        {
            using (var log = new LogCapture())
            {
                var ex = Assert.Throws<InvalidOperationException>(() => Workflow(new GenerationPlan()).Run("AREA", "t.dll"));
                Assert.Contains(typeof(ImportSession).FullName, ex.Message);
                Assert.Contains("DARabbitMQ.Common", ex.Message);
                Assert.False(log.Has("DEBUG", "cancelled by the user"));
            }
        }
    }
}
