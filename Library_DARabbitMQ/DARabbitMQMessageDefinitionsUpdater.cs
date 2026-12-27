using EventViewer.Contract.Broker.Interfaces.Features;
using EventViewer.Contract.Helpers;
using EventViewer.Contract.Logging;

using Library_DARabbitMQ.Import;

using System;

namespace Library_DARabbitMQ
{
    /// <summary>
    /// Generates the message definitions of an area from the C headers of the DA project (design document §6.5).
    /// The application calls it on the UI thread while disconnected; the dialogs are the popups of the views module,
    /// opened by name through <see cref="DefinitionImportWorkflow"/>. The generated assembly is written to
    /// <c>PathHelper.GetMessageDefFileName(area)</c> and exposes the <c>ComDefs_&lt;area&gt;</c> class described in
    /// <see cref="DARabbitMQBrokerService.GetMessageDefinitions"/>. The application loads the new definitions only
    /// after a restart (the summary popup says so).
    /// </summary>
    public class DARabbitMQMessageDefinitionsUpdater : IMessageDefinitionUpdater
    {
        // Required by IProgressReporter: the progress is shown by the wait windows of the workflow instead.
#pragma warning disable CS0067
        public event EventHandler<int> ProgressInitialized;
        public event EventHandler<int> ProgressChanged;
#pragma warning restore CS0067
        public event EventHandler ProgressCompleted;

        /// <summary>
        /// Runs the import; false when the user cancels or the generation fails.
        /// </summary>
        public bool UpdateMessageDefinition(string area)
        {
            string target = PathHelper.GetMessageDefFileName(area);
            try
            {
                if (Utils.IsFileLocked(target))
                {
                    Logger_Manager.LogWarn($"Definition file for Area <{area}> is locked by another process, update aborted");
                    MessageViewHelper.ShowMessage("Definition file is locked by another process, impossible to update", "");
                    return false;
                }

                return new DefinitionImportWorkflow().Run(area, target);
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
                MessageViewHelper.ShowException(ex, "Error while updating the message definitions");
                return false;
            }
            finally
            {
                ProgressCompleted?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
