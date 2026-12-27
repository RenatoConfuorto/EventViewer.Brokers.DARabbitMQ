using System.Globalization;
using System.Text;

namespace Library_DARabbitMQ.Generation
{
    /// <summary>
    /// C# literals for the generated source.
    /// </summary>
    internal static class CSharpLiteral
    {
        /// <summary>
        /// Regular string literal of <paramref name="value"/> (null becomes <c>null</c>).
        /// </summary>
        public static string String(string value)
        {
            if (value == null)
                return "null";

            var sb = new StringBuilder(value.Length + 2);
            sb.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\0': sb.Append("\\0"); break;
                    default:
                        if (c < 32 || c > 126)
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }
}
