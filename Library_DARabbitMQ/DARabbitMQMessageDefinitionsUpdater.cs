using EventViewer.Contract.Broker.Interfaces.Features;
using EventViewer.Contract.Helpers;
using EventViewer.Contract.Logging;

using Microsoft.Win32;

using System;
using System.Threading.Tasks;

namespace Library_DARabbitMQ
{
    /// <summary>
    /// Generates the message definitions of an area from a file chosen by the user. It reports its
    /// progress through the three events, so the application can show a progress bar.
    /// The generated assembly must be written to <c>PathHelper.GetMessageDefFileName(area)</c> and must
    /// expose the <c>ComDefs_&lt;area&gt;</c> class described in <see cref="DARabbitMQBrokerService.GetMessageDefinitions"/>.
    /// A broker that cannot generate definitions simply does not provide this class.
    /// </summary>
    public class DARabbitMQMessageDefinitionsUpdater : IMessageDefinitionUpdater
    {
        public event EventHandler<int> ProgressInitialized;
        public event EventHandler<int> ProgressChanged;
        public event EventHandler ProgressCompleted;

        public bool UpdateMessageDefinition(string area)
        {
            var ofg = new OpenFileDialog();

            // ShowDialog() must be called once: calling it again would open a second dialog.
            if (ofg.ShowDialog() != true)
            {
                Logger_Manager.LogDebug($"Message definitions update on Area <{area}> cancelled by the user");
                return false;
            }
            string sFileName = ofg.FileName;

            if (string.IsNullOrEmpty(sFileName))
            {
                Logger_Manager.LogDebug($"Message definitions update: No file selected");
                return false;
            }

            if (Utils.IsFileLocked(PathHelper.GetMessageDefFileName(area)))
            {
                Logger_Manager.LogWarn($"Definition file for Area <{area}> is locked by another process, update aborted");
                MessageViewHelper.ShowMessage("Definition file is locked by another process, impossible to update", "");
            }
            else
            {
                Logger_Manager.LogInfo($"Selected file to update messages on Area <{area}>: {sFileName}");

                Task.Run(() =>
                {
                    try
                    {
                        // TODO: read the file and generate the definitions assembly for the area.
                        // Call ProgressInitialized?.Invoke(this, total) once the amount of work is known and
                        // ProgressChanged?.Invoke(this, done) while working.
                        throw new NotImplementedException("DARabbitMQMessageDefinitionsUpdater is not implemented.");
                    }
                    catch (Exception ex)
                    {
                        MessageViewHelper.ShowException(ex, "Error while updating the message definitions");
                    }
                    finally
                    {
                        ProgressCompleted?.Invoke(this, EventArgs.Empty);
                    }
                });
            }

            return true;
        }
    }
}
