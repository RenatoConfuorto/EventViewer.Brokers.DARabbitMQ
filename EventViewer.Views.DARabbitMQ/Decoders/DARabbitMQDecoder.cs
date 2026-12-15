using System;
using System.Collections.Generic;

using EventViewer.Contract.Models;

namespace EventViewer.Views.DARabbitMQ.Decoders
{
    /// <summary>
    /// Decodes the files recorded by the broker (or by an external tool) into messages that the
    /// simulation can replay. Add one decoder per file format: the Load messages view creates the one it
    /// needs and hands it the messages the user enabled.
    /// Progress is reported in whatever unit is convenient (files, lines, bytes).
    /// </summary>
    public class DARabbitMQDecoder : DecoderBase
    {
        public DARabbitMQDecoder(IEnumerable<IMessageConfiguration> messages)
            : base(messages)
        {
        }

        public override IEnumerable<MessageBuffer> Decode(IReadOnlyList<string> files)
        {
            ClearWarnings();
            InitProgress(files.Count);

            int readFiles = 0;

            foreach (string file in files)
            {
                // TODO: parse the file. For each recorded message:
                //   - resolve its type with GetMessageType(messageName): null means the message is
                //     disabled or unknown, so skip it;
                //   - build the message object (for example Marshal.PtrToStructure for a binary layout);
                //   - on a problem call AddWarning(messageName, "...") (one warning per message is kept);
                //   - return it:
                //
                //   yield return new MessageBuffer()
                //   {
                //       Message = message,
                //       Header = new MessageHeader()
                //       {
                //           MessageName = messageName,
                //           ReceivedDate = receivedDate,
                //           // Filters read these fields, so they must never be null.
                //           Source = String.Empty,
                //           Host = String.Empty,
                //           IpAdd = String.Empty
                //       }
                //   };

                ReportProgress(++readFiles);
            }

            yield break;
        }
    }
}
