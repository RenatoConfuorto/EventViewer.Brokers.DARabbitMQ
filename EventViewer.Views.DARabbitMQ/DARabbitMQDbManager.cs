using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

using EventViewer.Library.DbManager;
using EventViewer.Views.DARabbitMQ.Entities;

using SQLiteEngine.Helpers;
using SQLiteEngine.Proxy;

namespace EventViewer.Views.DARabbitMQ
{
    /// <summary>
    /// Persists the messages configuration (which messages are subscribed) of the DARabbitMQ broker, per
    /// area. It uses the shared application database through <see cref="DbManagerBase"/>: the table is
    /// created at runtime by <see cref="EnsureRuntimeMigrations"/>, never by <c>TablesScript.sql</c>.
    /// </summary>
    public class DARabbitMQDbManager : DbManagerBase
    {
        private static DARabbitMQDbManager _instance;

        private DARabbitMQDbManager()
        {
            EnsureRuntimeMigrations();
        }

        public static DARabbitMQDbManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new DARabbitMQDbManager();

                return _instance;
            }
        }

        #region Database Migrations

        /// <summary>
        /// Every schema change of the broker goes here, as an idempotent statement.
        /// </summary>
        private void EnsureRuntimeMigrations()
        {
            EnsureMessageConfigurationTable();
        }

        private void EnsureMessageConfigurationTable()
        {
            string createTable = @"
                CREATE TABLE IF NOT EXISTS DARABBITMQ_MessageConfiguration (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AreaValue TEXT NOT NULL,
                    MessageName TEXT NOT NULL,
                    Enabled INTEGER NOT NULL DEFAULT 0,
                    SortOrder INTEGER NOT NULL DEFAULT 0,
                    CONSTRAINT uq_darabbitmq_messageconfiguration UNIQUE (AreaValue, MessageName)
                )";

            Proxy.Execute(createTable);

            Proxy.Execute("CREATE INDEX IF NOT EXISTS idx_darabbitmq_messageconfiguration_areavalue ON DARABBITMQ_MessageConfiguration(AreaValue)");
            Proxy.Execute("CREATE INDEX IF NOT EXISTS idx_darabbitmq_messageconfiguration_sortorder ON DARABBITMQ_MessageConfiguration(SortOrder)");
        }

        #endregion

        #region Messages Configuration

        /// <summary>
        /// Loads the persisted message configuration of an area, ordered as it was saved.
        /// </summary>
        public List<DARabbitMQMessageConfiguration> LoadMessageConfigurations(string areaValue)
        {
            List<DARabbitMQMessageConfiguration> items = new List<DARabbitMQMessageConfiguration>();

            if (string.IsNullOrEmpty(areaValue))
                return items;

            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);

            DataTable table = Proxy.GetDataTable(@"
                SELECT Id, AreaValue, MessageName, Enabled, SortOrder
                FROM DARABBITMQ_MessageConfiguration
                WHERE AreaValue = @AreaValue
                ORDER BY SortOrder, Id", parameters);

            foreach (DataRow row in table.Rows)
            {
                items.Add(new DARabbitMQMessageConfiguration
                {
                    Id = Proxy.ConvertToInt(row["Id"]),
                    AreaValue = Proxy.ConvertToString(row["AreaValue"]),
                    MessageName = Proxy.ConvertToString(row["MessageName"]),
                    IsEnabled = Proxy.ConvertToBoolean(row["Enabled"]),
                    SortOrder = Proxy.ConvertToInt(row["SortOrder"])
                });
            }

            return items;
        }

        /// <summary>
        /// Saves the whole message configuration of an area in a single transaction: every element is
        /// inserted or updated (never duplicated), the enumeration order becomes the stored SortOrder and
        /// the rows of the area that are no longer present are deleted.
        /// </summary>
        public void SaveMessageConfigurations(string areaValue, IEnumerable<DARabbitMQMessageConfiguration> configurations)
        {
            if (string.IsNullOrEmpty(areaValue))
                throw new ArgumentNullException(nameof(areaValue));
            if (configurations == null)
                throw new ArgumentNullException(nameof(configurations));

            List<DARabbitMQMessageConfiguration> items = configurations
                .Where(c => c != null && !string.IsNullOrEmpty(c.MessageName))
                .ToList();

            InTransaction(transaction =>
            {
                DeleteMissingMessageConfigurations(areaValue, items.Select(c => c.MessageName).ToList(), transaction);

                int sort = 0;
                foreach (DARabbitMQMessageConfiguration item in items)
                {
                    item.AreaValue = areaValue;
                    item.SortOrder = sort++;

                    SaveMessageConfigurationRow(item, transaction);
                }
            });
        }

        /// <summary>
        /// Deletes a single message configuration by its Id.
        /// </summary>
        public void DeleteMessageConfiguration(int id)
        {
            InTransaction(transaction =>
            {
                var parameters = Proxy.GetParameters();
                parameters.Add("Id", id);

                Proxy.Execute("DELETE FROM DARABBITMQ_MessageConfiguration WHERE Id = @Id", parameters, transaction);
            });
        }

        /// <summary>
        /// Deletes a single message configuration identified by the (area, message) pair.
        /// </summary>
        public void DeleteMessageConfiguration(string areaValue, string messageName)
        {
            if (string.IsNullOrEmpty(areaValue))
                throw new ArgumentNullException(nameof(areaValue));
            if (string.IsNullOrEmpty(messageName))
                throw new ArgumentNullException(nameof(messageName));

            InTransaction(transaction =>
            {
                var parameters = Proxy.GetParameters();
                parameters.Add("AreaValue", areaValue);
                parameters.Add("MessageName", messageName);

                Proxy.Execute(@"
                    DELETE FROM DARABBITMQ_MessageConfiguration
                    WHERE AreaValue = @AreaValue AND MessageName = @MessageName", parameters, transaction);
            });
        }

        /// <summary>
        /// Deletes the whole message configuration of an area.
        /// </summary>
        public void DeleteMessageConfigurations(string areaValue)
        {
            if (string.IsNullOrEmpty(areaValue))
                throw new ArgumentNullException(nameof(areaValue));

            InTransaction(transaction =>
            {
                DeleteMessageConfigurations(areaValue, transaction);
            });
        }

        private void SaveMessageConfigurationRow(DARabbitMQMessageConfiguration configuration, IDbTransaction trans)
        {
            if (string.IsNullOrEmpty(configuration.AreaValue))
                throw new ArgumentNullException(nameof(configuration.AreaValue));
            if (string.IsNullOrEmpty(configuration.MessageName))
                throw new ArgumentNullException(nameof(configuration.MessageName));

            if (!configuration.Id.HasValue)
                configuration.Id = GetMessageConfigurationId(configuration.AreaValue, configuration.MessageName);

            if (configuration.Id.HasValue)
                UpdateMessageConfigurationRow(configuration, trans);
            else
                configuration.Id = InsertMessageConfigurationRow(configuration, trans);
        }

        private int InsertMessageConfigurationRow(DARabbitMQMessageConfiguration configuration, IDbTransaction trans)
        {
            string statement = @"
                INSERT INTO DARABBITMQ_MessageConfiguration (
                    AreaValue,
                    MessageName,
                    Enabled,
                    SortOrder
                )
                VALUES (
                    @AreaValue,
                    @MessageName,
                    @Enabled,
                    @SortOrder
                )";

            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", configuration.AreaValue);
            parameters.Add("MessageName", configuration.MessageName);
            parameters.Add("Enabled", configuration.IsEnabled ? 1 : 0);
            parameters.Add("SortOrder", configuration.SortOrder);

            Proxy.Execute(statement, parameters, trans);

            return LastInsertId();
        }

        private void UpdateMessageConfigurationRow(DARabbitMQMessageConfiguration configuration, IDbTransaction trans)
        {
            string statement = @"
                UPDATE DARABBITMQ_MessageConfiguration
                SET AreaValue = @AreaValue,
                    MessageName = @MessageName,
                    Enabled = @Enabled,
                    SortOrder = @SortOrder
                WHERE Id = @Id";

            var parameters = Proxy.GetParameters();
            parameters.Add("Id", configuration.Id.Value);
            parameters.Add("AreaValue", configuration.AreaValue);
            parameters.Add("MessageName", configuration.MessageName);
            parameters.Add("Enabled", configuration.IsEnabled ? 1 : 0);
            parameters.Add("SortOrder", configuration.SortOrder);

            Proxy.Execute(statement, parameters, trans);
        }

        private int? GetMessageConfigurationId(string areaValue, string messageName)
        {
            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);
            parameters.Add("MessageName", messageName);

            DataTable table = Proxy.GetDataTable(@"
                SELECT Id
                FROM DARABBITMQ_MessageConfiguration
                WHERE AreaValue = @AreaValue AND MessageName = @MessageName", parameters);

            if (table.Rows.Count == 0)
                return null;

            return Proxy.ConvertToInt(table.Rows[0]["Id"]);
        }

        private void DeleteMessageConfigurations(string areaValue, IDbTransaction trans)
        {
            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);

            Proxy.Execute("DELETE FROM DARABBITMQ_MessageConfiguration WHERE AreaValue = @AreaValue", parameters, trans);
        }

        /// <summary>
        /// Removes the rows of an area whose message is not part of the configuration being saved.
        /// </summary>
        private void DeleteMissingMessageConfigurations(string areaValue, List<string> messageNames, IDbTransaction trans)
        {
            if (messageNames.Count == 0)
            {
                DeleteMessageConfigurations(areaValue, trans);
                return;
            }

            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);

            List<string> placeholders = new List<string>();
            for (int i = 0; i < messageNames.Count; i++)
            {
                string placeholder = $"@MessageName{i}";
                placeholders.Add(placeholder);
                // The placeholder name is generated here, only the value comes from the caller.
                parameters.Add($"MessageName{i}", messageNames[i]);
            }

            Proxy.Execute($@"
                DELETE FROM DARABBITMQ_MessageConfiguration
                WHERE AreaValue = @AreaValue
                  AND MessageName NOT IN ({string.Join(", ", placeholders)})", parameters, trans);
        }

        #endregion
    }
}
