using DARabbitMQ.Common.Constants;

using System.Diagnostics;
using System.Text;

namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// Builds the client name (ServiceName): <c>EventViewer-&lt;PID&gt;</c>. It ends up in the SourceId of the header
    /// and in the routing keys, so it is at most 20 ASCII characters and has no '.'.
    /// </summary>
    internal static class ServiceNameBuilder
    {
        /// <summary>
        /// Name of the current process.
        /// </summary>
        public static string Build()
            => Build(DARabbitMQCnst.SERVICE_NAME_PREFIX, Process.GetCurrentProcess().Id);

        /// <summary>
        /// <paramref name="prefix"/> + <paramref name="processId"/>; the prefix is shortened when the name is too long.
        /// </summary>
        public static string Build(string prefix, int processId)
        {
            string pid = processId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string safePrefix = Sanitize(prefix ?? string.Empty);
            int room = DARabbitMQCnst.SERVICE_NAME_MAX_LENGTH - pid.Length;
            if (room < 0)
                return pid.Substring(0, DARabbitMQCnst.SERVICE_NAME_MAX_LENGTH);
            if (safePrefix.Length > room)
                safePrefix = safePrefix.Substring(0, room);
            return safePrefix + pid;
        }

        /// <summary>
        /// Replaces non ASCII characters, '.', whitespace and AMQP wildcards with '_'.
        /// </summary>
        private static string Sanitize(string value)
        {
            StringBuilder sb = new StringBuilder(value.Length);
            foreach (char c in value)
                sb.Append(c > 32 && c < 127 && c != '.' && c != '*' && c != '#' ? c : '_');
            return sb.ToString();
        }
    }
}
