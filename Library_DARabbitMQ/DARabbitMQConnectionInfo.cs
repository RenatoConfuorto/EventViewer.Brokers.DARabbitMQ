using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using EventViewer.Contract.Broker;
using EventViewer.Contract.Broker.Attributes;
using EventViewer.Contract.Broker.Interfaces;

namespace Library_DARabbitMQ
{
    public class DARabbitMQConnectionInfo : ConnectionInfoBase
    {
        public override IConnectionInfo FromString(string connectionInfo)
        {
            // Only the address is used. For more fields declare properties with [ConnectionField] and
            // parse/format them here (see the broker guide, "Connection info").
            this.Address = connectionInfo;
            return this;
        }

        public override string ToString()
        {
            return this.Address;
        }
    }
}
