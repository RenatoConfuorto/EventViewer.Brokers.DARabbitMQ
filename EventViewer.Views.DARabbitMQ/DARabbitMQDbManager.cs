using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

using DARabbitMQ.Common.Definitions.Customizations;

using EventViewer.Library.DbManager;

namespace EventViewer.Views.DARabbitMQ
{
    /// <summary>
    /// Persists, per area, the import settings, the manual customizations and the snapshot of the last import of
    /// the DARabbitMQ definitions (design document §6.8). It uses the shared application database through
    /// <see cref="DbManagerBase"/>: the tables are created at runtime by <see cref="EnsureRuntimeMigrations"/>,
    /// never by <c>TablesScript.sql</c>. Every statement is filtered by area: other areas are never touched.
    /// </summary>
    public class DARabbitMQDbManager : DbManagerBase
    {
        /// <summary>
        /// Separator of the list columns of DARABBITMQ_ImportSettings (paths and prefixes never contain it).
        /// </summary>
        private const string LIST_SEPARATOR = "\n";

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
        /// Every schema change of the broker goes here, as an idempotent statement. The legacy
        /// DARABBITMQ_MessageConfiguration table of the template is no longer created, but it is not dropped.
        /// </summary>
        private void EnsureRuntimeMigrations()
        {
            EnsureImportSettingsTable();
            EnsureEventCustomizationTable();
            EnsureIgnoredStructTable();
            EnsureManualDefinitionTable();
            EnsureImportSnapshotTable();
        }

        private void EnsureImportSettingsTable()
        {
            Proxy.Execute(@"
                CREATE TABLE IF NOT EXISTS DARABBITMQ_ImportSettings (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AreaValue TEXT NOT NULL,
                    SourcePaths TEXT NOT NULL DEFAULT '',
                    IncludeDirectories TEXT NOT NULL DEFAULT '',
                    EventPrefixes TEXT NOT NULL DEFAULT '',
                    Pack INTEGER NULL,
                    PackSource TEXT NULL,
                    CONSTRAINT uq_darabbitmq_importsettings UNIQUE (AreaValue)
                )");
        }

        private void EnsureEventCustomizationTable()
        {
            Proxy.Execute(@"
                CREATE TABLE IF NOT EXISTS DARABBITMQ_EventCustomization (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AreaValue TEXT NOT NULL,
                    CustomKey TEXT NOT NULL,
                    IsManual INTEGER NOT NULL DEFAULT 0,
                    Code TEXT NULL,
                    StructName TEXT NULL,
                    StructIsNone INTEGER NOT NULL DEFAULT 0,
                    EventName TEXT NULL,
                    ImportFlag INTEGER NULL,
                    CONSTRAINT uq_darabbitmq_eventcustomization UNIQUE (AreaValue, CustomKey)
                )");

            // ATT-007: PLC byte order and PLC buffer flags (NULL = not overridden), added to the existing databases.
            EnsureColumn("DARABBITMQ_EventCustomization", "SwapFlag", "INTEGER NULL");
            EnsureColumn("DARABBITMQ_EventCustomization", "PlcBufferFlag", "INTEGER NULL");
        }

        private void EnsureIgnoredStructTable()
        {
            Proxy.Execute(@"
                CREATE TABLE IF NOT EXISTS DARABBITMQ_IgnoredStruct (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AreaValue TEXT NOT NULL,
                    StructName TEXT NOT NULL,
                    CONSTRAINT uq_darabbitmq_ignoredstruct UNIQUE (AreaValue, StructName)
                )");
        }

        private void EnsureManualDefinitionTable()
        {
            Proxy.Execute(@"
                CREATE TABLE IF NOT EXISTS DARABBITMQ_ManualDefinition (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AreaValue TEXT NOT NULL,
                    Kind TEXT NOT NULL,
                    Name TEXT NOT NULL,
                    BaseType TEXT NULL,
                    Length INTEGER NULL,
                    Value INTEGER NULL,
                    CONSTRAINT uq_darabbitmq_manualdefinition UNIQUE (AreaValue, Kind, Name)
                )");
        }

        private void EnsureImportSnapshotTable()
        {
            Proxy.Execute(@"
                CREATE TABLE IF NOT EXISTS DARABBITMQ_ImportSnapshot (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AreaValue TEXT NOT NULL,
                    Kind TEXT NOT NULL,
                    EntryKey TEXT NOT NULL,
                    Code TEXT NULL,
                    AutoStruct TEXT NULL,
                    Fingerprint TEXT NULL,
                    CONSTRAINT uq_darabbitmq_importsnapshot UNIQUE (AreaValue, Kind, EntryKey)
                )");
        }

        #endregion

        #region Import Settings

        /// <summary>
        /// Loads the import settings of an area; the defaults of <see cref="AreaImportSettings"/> when none are saved.
        /// </summary>
        public AreaImportSettings LoadImportSettings(string areaValue)
        {
            CheckArea(areaValue);

            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);

            DataTable table = Proxy.GetDataTable(@"
                SELECT SourcePaths, IncludeDirectories, EventPrefixes, Pack, PackSource
                FROM DARABBITMQ_ImportSettings
                WHERE AreaValue = @AreaValue", parameters);

            if (table.Rows.Count == 0)
                return new AreaImportSettings();

            DataRow row = table.Rows[0];

            return new AreaImportSettings
            {
                SourcePaths = SplitList(row["SourcePaths"]),
                IncludeDirectories = SplitList(row["IncludeDirectories"]),
                EventPrefixes = SplitList(row["EventPrefixes"]),
                Pack = Proxy.ConvertToNullableInt(row["Pack"]),
                PackSource = ToNullableString(row["PackSource"])
            };
        }

        /// <summary>
        /// Saves (replaces) the import settings of an area.
        /// </summary>
        public void SaveImportSettings(string areaValue, AreaImportSettings settings)
        {
            CheckArea(areaValue);
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            InTransaction(transaction => SaveImportSettings(areaValue, settings, transaction));
        }

        private void SaveImportSettings(string areaValue, AreaImportSettings settings, IDbTransaction trans)
        {
            DeleteAreaRows("DARABBITMQ_ImportSettings", areaValue, trans);

            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);
            parameters.Add("SourcePaths", JoinList(settings.SourcePaths));
            parameters.Add("IncludeDirectories", JoinList(settings.IncludeDirectories));
            parameters.Add("EventPrefixes", JoinList(settings.EventPrefixes));
            parameters.Add("Pack", ToDbValue(settings.Pack));
            parameters.Add("PackSource", ToDbValue(settings.PackSource));

            Proxy.Execute(@"
                INSERT INTO DARABBITMQ_ImportSettings (
                    AreaValue, SourcePaths, IncludeDirectories, EventPrefixes, Pack, PackSource
                )
                VALUES (
                    @AreaValue, @SourcePaths, @IncludeDirectories, @EventPrefixes, @Pack, @PackSource
                )", parameters, trans);
        }

        #endregion

        #region Customizations

        /// <summary>
        /// Loads all the customizations of an area: settings, event overrides, ignored structs and manual definitions.
        /// Lists keep the order they were saved in.
        /// </summary>
        public AreaCustomizations LoadCustomizations(string areaValue)
        {
            CheckArea(areaValue);

            return new AreaCustomizations
            {
                Settings = LoadImportSettings(areaValue),
                Events = LoadEventCustomizations(areaValue),
                IgnoredStructs = LoadIgnoredStructs(areaValue),
                ManualDefinitions = LoadManualDefinitions(areaValue)
            };
        }

        /// <summary>
        /// Replaces all the customizations of an area (settings included) in a single transaction.
        /// </summary>
        public void SaveImportChoices(string areaValue, AreaCustomizations customizations)
        {
            CheckArea(areaValue);
            if (customizations == null)
                throw new ArgumentNullException(nameof(customizations));

            InTransaction(transaction =>
            {
                SaveImportSettings(areaValue, customizations.Settings ?? new AreaImportSettings(), transaction);

                DeleteAreaRows("DARABBITMQ_EventCustomization", areaValue, transaction);
                foreach (EventCustomization item in (customizations.Events ?? new List<EventCustomization>())
                    .Where(e => e != null && !string.IsNullOrEmpty(e.Key)))
                {
                    InsertEventCustomization(areaValue, item, transaction);
                }

                DeleteAreaRows("DARABBITMQ_IgnoredStruct", areaValue, transaction);
                foreach (string structName in (customizations.IgnoredStructs ?? new List<string>())
                    .Where(s => !string.IsNullOrEmpty(s)).Distinct())
                {
                    InsertIgnoredStruct(areaValue, structName, transaction);
                }

                DeleteAreaRows("DARABBITMQ_ManualDefinition", areaValue, transaction);
                foreach (ManualDefinition item in (customizations.ManualDefinitions ?? new List<ManualDefinition>())
                    .Where(d => d != null && !string.IsNullOrEmpty(d.Name)))
                {
                    InsertManualDefinition(areaValue, item, transaction);
                }
            });
        }

        private List<EventCustomization> LoadEventCustomizations(string areaValue)
        {
            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);

            DataTable table = Proxy.GetDataTable(@"
                SELECT CustomKey, IsManual, Code, StructName, StructIsNone, EventName, ImportFlag, SwapFlag, PlcBufferFlag
                FROM DARABBITMQ_EventCustomization
                WHERE AreaValue = @AreaValue
                ORDER BY Id", parameters);

            List<EventCustomization> items = new List<EventCustomization>();
            foreach (DataRow row in table.Rows)
            {
                items.Add(new EventCustomization
                {
                    Key = Proxy.ConvertToString(row["CustomKey"]),
                    IsManual = Proxy.ConvertToBoolean(row["IsManual"]),
                    Code = ToNullableString(row["Code"]),
                    StructName = ToNullableString(row["StructName"]),
                    StructIsNone = Proxy.ConvertToBoolean(row["StructIsNone"]),
                    EventName = ToNullableString(row["EventName"]),
                    Import = ToNullableBool(row["ImportFlag"]),
                    Swap = ToNullableBool(row["SwapFlag"]),
                    PlcBuffer = ToNullableBool(row["PlcBufferFlag"])
                });
            }

            return items;
        }

        private void InsertEventCustomization(string areaValue, EventCustomization item, IDbTransaction trans)
        {
            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);
            parameters.Add("CustomKey", item.Key);
            parameters.Add("IsManual", item.IsManual ? 1 : 0);
            parameters.Add("Code", ToDbValue(item.Code));
            parameters.Add("StructName", ToDbValue(item.StructName));
            parameters.Add("StructIsNone", item.StructIsNone ? 1 : 0);
            parameters.Add("EventName", ToDbValue(item.EventName));
            parameters.Add("ImportFlag", ToDbValue(item.Import));
            parameters.Add("SwapFlag", ToDbValue(item.Swap));
            parameters.Add("PlcBufferFlag", ToDbValue(item.PlcBuffer));

            Proxy.Execute(@"
                INSERT INTO DARABBITMQ_EventCustomization (
                    AreaValue, CustomKey, IsManual, Code, StructName, StructIsNone, EventName, ImportFlag, SwapFlag,
                    PlcBufferFlag
                )
                VALUES (
                    @AreaValue, @CustomKey, @IsManual, @Code, @StructName, @StructIsNone, @EventName, @ImportFlag,
                    @SwapFlag, @PlcBufferFlag
                )", parameters, trans);
        }

        private List<string> LoadIgnoredStructs(string areaValue)
        {
            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);

            DataTable table = Proxy.GetDataTable(@"
                SELECT StructName
                FROM DARABBITMQ_IgnoredStruct
                WHERE AreaValue = @AreaValue
                ORDER BY Id", parameters);

            return table.Rows.Cast<DataRow>().Select(r => Proxy.ConvertToString(r["StructName"])).ToList();
        }

        private void InsertIgnoredStruct(string areaValue, string structName, IDbTransaction trans)
        {
            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);
            parameters.Add("StructName", structName);

            Proxy.Execute(@"
                INSERT INTO DARABBITMQ_IgnoredStruct (AreaValue, StructName)
                VALUES (@AreaValue, @StructName)", parameters, trans);
        }

        private List<ManualDefinition> LoadManualDefinitions(string areaValue)
        {
            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);

            DataTable table = Proxy.GetDataTable(@"
                SELECT Kind, Name, BaseType, Length, Value
                FROM DARABBITMQ_ManualDefinition
                WHERE AreaValue = @AreaValue
                ORDER BY Id", parameters);

            List<ManualDefinition> items = new List<ManualDefinition>();
            foreach (DataRow row in table.Rows)
            {
                if (!Enum.TryParse(Proxy.ConvertToString(row["Kind"]), out ManualDefinitionKind kind))
                    continue;

                items.Add(new ManualDefinition
                {
                    Kind = kind,
                    Name = Proxy.ConvertToString(row["Name"]),
                    BaseType = ToNullableString(row["BaseType"]),
                    Length = Proxy.ConvertToNullableInt(row["Length"]),
                    Value = Proxy.ConvertToNullableLong(row["Value"])
                });
            }

            return items;
        }

        private void InsertManualDefinition(string areaValue, ManualDefinition item, IDbTransaction trans)
        {
            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);
            parameters.Add("Kind", item.Kind.ToString());
            parameters.Add("Name", item.Name);
            parameters.Add("BaseType", ToDbValue(item.BaseType));
            parameters.Add("Length", ToDbValue(item.Length));
            parameters.Add("Value", ToDbValue(item.Value));

            Proxy.Execute(@"
                INSERT INTO DARABBITMQ_ManualDefinition (AreaValue, Kind, Name, BaseType, Length, Value)
                VALUES (@AreaValue, @Kind, @Name, @BaseType, @Length, @Value)", parameters, trans);
        }

        #endregion

        #region Import Snapshot

        /// <summary>
        /// Loads the snapshot of the last import of an area (empty when the area was never imported).
        /// </summary>
        public ImportSnapshot LoadSnapshot(string areaValue)
        {
            CheckArea(areaValue);

            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);

            DataTable table = Proxy.GetDataTable(@"
                SELECT Kind, EntryKey, Code, AutoStruct, Fingerprint
                FROM DARABBITMQ_ImportSnapshot
                WHERE AreaValue = @AreaValue
                ORDER BY Id", parameters);

            ImportSnapshot snapshot = new ImportSnapshot();
            foreach (DataRow row in table.Rows)
            {
                if (!Enum.TryParse(Proxy.ConvertToString(row["Kind"]), out SnapshotEntryKind kind))
                    continue;

                snapshot.Entries.Add(new SnapshotEntry
                {
                    Kind = kind,
                    Key = Proxy.ConvertToString(row["EntryKey"]),
                    Code = ToNullableString(row["Code"]),
                    AutoStructName = ToNullableString(row["AutoStruct"]),
                    Fingerprint = ToNullableString(row["Fingerprint"])
                });
            }

            return snapshot;
        }

        /// <summary>
        /// Replaces the snapshot of an area in a single transaction.
        /// </summary>
        public void SaveSnapshot(string areaValue, ImportSnapshot snapshot)
        {
            CheckArea(areaValue);
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            InTransaction(transaction =>
            {
                DeleteAreaRows("DARABBITMQ_ImportSnapshot", areaValue, transaction);

                foreach (SnapshotEntry entry in (snapshot.Entries ?? new List<SnapshotEntry>())
                    .Where(e => e != null && !string.IsNullOrEmpty(e.Key))
                    .GroupBy(e => new { e.Kind, e.Key })
                    .Select(g => g.Last()))
                {
                    var parameters = Proxy.GetParameters();
                    parameters.Add("AreaValue", areaValue);
                    parameters.Add("Kind", entry.Kind.ToString());
                    parameters.Add("EntryKey", entry.Key);
                    parameters.Add("Code", ToDbValue(entry.Code));
                    parameters.Add("AutoStruct", ToDbValue(entry.AutoStructName));
                    parameters.Add("Fingerprint", ToDbValue(entry.Fingerprint));

                    Proxy.Execute(@"
                        INSERT INTO DARABBITMQ_ImportSnapshot (AreaValue, Kind, EntryKey, Code, AutoStruct, Fingerprint)
                        VALUES (@AreaValue, @Kind, @EntryKey, @Code, @AutoStruct, @Fingerprint)", parameters, transaction);
                }
            });
        }

        #endregion

        #region Helpers

        private static void CheckArea(string areaValue)
        {
            if (string.IsNullOrEmpty(areaValue))
                throw new ArgumentNullException(nameof(areaValue));
        }

        /// <summary>
        /// Deletes the rows of one area. The table name is always a constant of this class, never a caller value.
        /// </summary>
        private void DeleteAreaRows(string tableName, string areaValue, IDbTransaction trans)
        {
            var parameters = Proxy.GetParameters();
            parameters.Add("AreaValue", areaValue);

            Proxy.Execute($"DELETE FROM {tableName} WHERE AreaValue = @AreaValue", parameters, trans);
        }

        private string ToNullableString(object value)
        {
            return value == null || value == DBNull.Value ? null : Proxy.ConvertToString(value);
        }

        private static object ToDbValue(object value)
        {
            return value ?? DBNull.Value;
        }

        private static object ToDbValue(bool? value)
        {
            return value.HasValue ? (object)(value.Value ? 1 : 0) : DBNull.Value;
        }

        private bool? ToNullableBool(object value)
        {
            return value == null || value == DBNull.Value ? (bool?)null : Proxy.ConvertToBoolean(value);
        }

        private static string JoinList(IEnumerable<string> values)
        {
            return values == null
                ? string.Empty
                : string.Join(LIST_SEPARATOR, values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()));
        }

        private List<string> SplitList(object value)
        {
            string text = ToNullableString(value);

            return string.IsNullOrEmpty(text)
                ? new List<string>()
                : text.Split(new[] { LIST_SEPARATOR }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        #endregion
    }
}
