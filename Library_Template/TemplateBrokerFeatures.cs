using EventViewer.Contract.Broker;
using EventViewer.Contract.Broker.Interfaces;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library_Template
{
    public class TemplateBrokerFeatures : BaseBrokerFeatures
    {
        public TemplateBrokerFeatures()
            :base()
        {
            //this.SimulationAllowed = true;
            //this.GroupingAllowed = true;
            //this.MessagesRecordingAllowed = true;
            //this.MessagesCompare = true;
        }
    }
}
