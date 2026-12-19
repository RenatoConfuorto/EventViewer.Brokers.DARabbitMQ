using DARabbitMQ.Common.Constants;

using EventViewer.Contract.Broker;
using EventViewer.Contract.Broker.Attributes;
using EventViewer.Contract.Broker.Interfaces;
using EventViewer.Contract.Logging;

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Library_DARabbitMQ
{
    /// <summary>
    /// Connection parameters of the DARabbitMQ broker (design document §4.1).
    /// </summary>
    /// <remarks>
    /// String format (persisted by the application in the address list):
    /// <c>host[:port];Domain=&lt;domain&gt;;User=&lt;user&gt;;Password=&lt;password&gt;;VHost=&lt;vhost&gt;;Exchange=&lt;exchange&gt;</c>.
    /// Keys are case-insensitive and optional; a missing key keeps its default. Values cannot contain ';'.
    /// A plain <c>host</c> or <c>host:port</c> is accepted too.
    /// </remarks>
    public class DARabbitMQConnectionInfo : ConnectionInfoBase
    {
        private const char SEPARATOR = ';';
        private const char ASSIGN = '=';
        private const string KEY_DOMAIN = "Domain";
        private const string KEY_USER = "User";
        private const string KEY_PASSWORD = "Password";
        private const string KEY_VHOST = "VHost";
        private const string KEY_EXCHANGE = "Exchange";

        public DARabbitMQConnectionInfo()
        {
            ResetDefaults();
        }

        [ConnectionField("Port", "AMQP port of the RabbitMQ server (default 5672)")]
        public int Port { get; set; }

        [ConnectionField("Domain", "Domain of the Danieli middleware: first segment of the routing keys (e.g. FPL2_HYCMLGRT). Required")]
        public string Domain { get; set; }

        [ConnectionField("User name", "RabbitMQ user (default guest)")]
        public string UserName { get; set; }

        [ConnectionField("Password", "RabbitMQ password (default guest)")]
        public string Password { get; set; }

        [ConnectionField("Virtual host", "RabbitMQ virtual host (default /)")]
        public string VirtualHost { get; set; }

        [ConnectionField("Exchange", "Exchange of the middleware (default dca.middleware)")]
        public string ExchangeName { get; set; }

        /// <summary>
        /// Parses the string produced by <see cref="ToString"/>. The fields are reset to their defaults first.
        /// </summary>
        public override IConnectionInfo FromString(string connectionInfo)
        {
            ResetDefaults();
            if (String.IsNullOrWhiteSpace(connectionInfo))
                return this;

            string[] parts = connectionInfo.Split(SEPARATOR);
            ParseHostAndPort(parts[0].Trim());

            for (int i = 1; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0)
                    continue;

                int assign = part.IndexOf(ASSIGN);
                if (assign <= 0)
                {
                    Logger_Manager.LogWarn($"Connection info: invalid part <{(part.Length > 40 ? part.Substring(0, 40) : part)}> ignored");
                    continue;
                }
                SetValue(part.Substring(0, assign).Trim(), part.Substring(assign + 1).Trim());
            }
            return this;
        }

        /// <summary>
        /// Serializes the connection info.
        /// </summary>
        // ATT-001: pending user decision on how the password is stored. For now the password is NOT written (it would
        // end up in clear text in the address list): FromString restores the default one.
        public override string ToString()
        {
            List<string> parts = new List<string>()
            {
                Port == DARabbitMQCnst.DEFAULT_PORT ? (Address ?? String.Empty) : $"{Address}:{Port.ToString(CultureInfo.InvariantCulture)}"
            };
            if (!String.IsNullOrEmpty(Domain))
                parts.Add(KEY_DOMAIN + ASSIGN + Domain);
            AddIfNotDefault(parts, KEY_USER, UserName, DARabbitMQCnst.DEFAULT_USER);
            AddIfNotDefault(parts, KEY_VHOST, VirtualHost, DARabbitMQCnst.DEFAULT_VHOST);
            AddIfNotDefault(parts, KEY_EXCHANGE, ExchangeName, DARabbitMQCnst.DEFAULT_EXCHANGE);
            return String.Join(SEPARATOR.ToString(), parts);
        }

        private void ResetDefaults()
        {
            Address = null;
            Port = DARabbitMQCnst.DEFAULT_PORT;
            Domain = null;
            UserName = DARabbitMQCnst.DEFAULT_USER;
            Password = DARabbitMQCnst.DEFAULT_PASSWORD;
            VirtualHost = DARabbitMQCnst.DEFAULT_VHOST;
            ExchangeName = DARabbitMQCnst.DEFAULT_EXCHANGE;
        }

        private void ParseHostAndPort(string hostAndPort)
        {
            int colon = hostAndPort.LastIndexOf(':');
            if (colon > 0 && hostAndPort.IndexOf(':') == colon)
            {
                if (int.TryParse(hostAndPort.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int port) && port > 0 && port <= 65535)
                    Port = port;
                else
                    Logger_Manager.LogWarn($"Connection info: invalid port in <{hostAndPort}>, default {DARabbitMQCnst.DEFAULT_PORT} used");
                Address = hostAndPort.Substring(0, colon).Trim();
            }
            else
            {
                Address = hostAndPort;
            }
        }

        private void SetValue(string key, string value)
        {
            if (Is(key, KEY_DOMAIN))
                Domain = value;
            else if (Is(key, KEY_USER))
                UserName = value;
            else if (Is(key, KEY_PASSWORD))
                Password = value;
            else if (Is(key, KEY_VHOST))
                VirtualHost = value;
            else if (Is(key, KEY_EXCHANGE))
                ExchangeName = value;
            else
                Logger_Manager.LogWarn($"Connection info: unknown key <{key}> ignored");
        }

        private static bool Is(string key, string expected)
            => String.Equals(key, expected, StringComparison.OrdinalIgnoreCase);

        private static void AddIfNotDefault(List<string> parts, string key, string value, string defaultValue)
        {
            if (!String.IsNullOrEmpty(value) && value != defaultValue)
                parts.Add(key + ASSIGN + value);
        }
    }
}
