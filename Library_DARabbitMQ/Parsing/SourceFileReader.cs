using System.IO;
using System.Text;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Reads a source file detecting its encoding: strict UTF-8 (with or without BOM), otherwise Windows-1252
    /// (spec 6.2: EVN_DEFS.h is ANSI, COM_DEFS.h is UTF-8).
    /// </summary>
    internal static class SourceFileReader
    {
        public const string Utf8Name = "UTF-8";
        public const string Utf8BomName = "UTF-8 (BOM)";
        public const string Windows1252Name = "Windows-1252";

        /// <summary>
        /// Reads the file and returns its text; <paramref name="encodingName"/> receives the detected encoding.
        /// </summary>
        public static string Read(string path, out string encodingName)
        {
            byte[] bytes = File.ReadAllBytes(path);
            int offset = 0;
            bool bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
            if (bom)
            {
                offset = 3;
            }

            try
            {
                var strict = new UTF8Encoding(false, true);
                string text = strict.GetString(bytes, offset, bytes.Length - offset);
                encodingName = bom ? Utf8BomName : Utf8Name;
                return text;
            }
            catch (DecoderFallbackException)
            {
                encodingName = Windows1252Name;
                return Encoding.GetEncoding(1252).GetString(bytes);
            }
        }
    }
}
