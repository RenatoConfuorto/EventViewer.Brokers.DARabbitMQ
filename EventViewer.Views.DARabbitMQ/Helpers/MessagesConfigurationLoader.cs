using System;
using System.Collections.Generic;
using System.Linq;

using EventViewer.Contract.Broker;
using EventViewer.Views.DARabbitMQ.Entities;

namespace EventViewer.Views.DARabbitMQ.Helpers
{
    /// <summary>
    /// Builds the message configuration of an area for the views that show it: the list always comes
    /// from the message definitions of the area while
    /// the enabled state and the persistence data come from the stored configuration.
    /// </summary>
    public static class MessagesConfigurationLoader
    {
        /// <summary>
        /// Loads the configuration of an area. Messages that are no longer declared by the definitions
        /// are dropped; messages never configured before are returned disabled and new.
        /// </summary>
        public static List<DARabbitMQMessageConfiguration> Load(string area)
        {
            List<DARabbitMQMessageConfiguration> configurations = new List<DARabbitMQMessageConfiguration>();

            Dictionary<Type, string> definitions = BrokerFactory.GetDictionaryDefinitions();
            if (definitions == null)
                return configurations;

            // The (AreaValue, MessageName) uniqueness guarantees there are no duplicated keys.
            Dictionary<string, DARabbitMQMessageConfiguration> stored = DARabbitMQDbManager.Instance
                .LoadMessageConfigurations(area)
                .ToDictionary(c => c.MessageName, c => c);

            foreach (KeyValuePair<Type, string> definition in definitions)
            {
                DARabbitMQMessageConfiguration configuration = stored.TryGetValue(definition.Value, out DARabbitMQMessageConfiguration storedConfiguration)
                    ? storedConfiguration
                    : new DARabbitMQMessageConfiguration { AreaValue = area, MessageName = definition.Value };

                // The message type is not persisted: it is resolved here, from the definitions.
                configuration.MessageType = definition.Key;

                configurations.Add(configuration);
            }

            return configurations;
        }
    }
}
