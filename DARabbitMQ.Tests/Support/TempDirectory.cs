using System;
using System.IO;

namespace DARabbitMQ.Tests.Support
{
    /// <summary>
    /// Private folder under %TEMP%, deleted on dispose (never under Documents\EventViewer).
    /// </summary>
    internal sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DARabbitMQ.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public string Write(string relativePath, string content)
        {
            string full = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full));
            File.WriteAllText(full, content);
            return full;
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, true);
            }
            catch (IOException)
            {
                // Generated assemblies loaded in the test process may stay locked.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
