using EventViewer.Contract.Broker;

namespace Library_DARabbitMQ
{
    /// <summary>
    /// Features of the DARabbitMQ broker, inferred by <see cref="BaseBrokerFeatures"/> from the interfaces implemented
    /// in this assembly (design document §2): no manual subscription and no file decoding for the simulation.
    /// </summary>
    public class DARabbitMQBrokerFeatures : BaseBrokerFeatures
    {
        public DARabbitMQBrokerFeatures()
            : base()
        {
        }
    }
}
