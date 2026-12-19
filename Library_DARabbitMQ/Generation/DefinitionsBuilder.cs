using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

using DARabbitMQ.Common.Definitions.Assignment;

using EventViewer.Contract.Logging;

namespace Library_DARabbitMQ.Generation
{
    /// <summary>
    /// Generates and compiles the message definitions assembly of an area (design document §6.5 step 5).
    /// The assembly is compiled in a temporary folder and copied over the target only when the compilation succeeds:
    /// on any failure the existing assembly is left untouched.
    /// </summary>
    internal static class DefinitionsBuilder
    {
        /// <summary>
        /// Builds <paramref name="plan"/> into <paramref name="targetDllPath"/>
        /// (<c>PathHelper.GetMessageDefFileName(area)</c>). The generated source is also written next to the assembly,
        /// with the extension <c>.cs</c>, for diagnostics (the application loads only the .dll and .exe files of that
        /// folder). Never throws: errors are reported in the returned outcome.
        /// </summary>
        public static GenerationOutcome Build(GenerationPlan plan, string targetDllPath)
        {
            var outcome = new GenerationOutcome { OutputPath = targetDllPath };
            string tempDirectory = null;
            try
            {
                if (plan == null)
                    throw new ArgumentNullException("plan");
                if (string.IsNullOrWhiteSpace(targetDllPath))
                    throw new ArgumentException("The target path is empty.", "targetDllPath");

                IList<SkippedEvent> skipped;
                IList<string> warnings;
                string source = ComDefsSourceGenerator.Generate(plan, out skipped, out warnings);

                var skippedNames = new HashSet<string>(skipped.Select(s => s.EventName), StringComparer.Ordinal);
                foreach (PlannedEvent ev in plan.Events.Where(e => e != null))
                {
                    if (string.IsNullOrWhiteSpace(ev.StructName))
                        outcome.RawOnlyEvents.Add(ev.EventName);
                    else if (!skippedNames.Contains(ev.EventName))
                        outcome.GeneratedEvents.Add(ev.EventName);
                }
                outcome.SkippedEvents.AddRange(skipped);
                outcome.Warnings.AddRange(warnings);

                string targetDirectory = Path.GetDirectoryName(Path.GetFullPath(targetDllPath));
                Directory.CreateDirectory(targetDirectory);
                WriteSource(source, Path.ChangeExtension(targetDllPath, ".cs"), outcome);

                // Same file name as the target: the assembly name comes from it and identifies the types for
                // BinaryFormatter.
                tempDirectory = Path.Combine(Path.GetTempPath(), "DARabbitMQ.Generation", Guid.NewGuid().ToString("N"));
                string tempDll = Path.Combine(tempDirectory, Path.GetFileName(targetDllPath));

                CompilationResult compiled = DefinitionsCompiler.Compile(source, tempDll);
                outcome.CompilerErrors.AddRange(compiled.Errors);
                outcome.Warnings.AddRange(compiled.Warnings);
                if (!compiled.Success)
                {
                    Logger_Manager.LogError("DARabbitMQ: compilation of " + targetDllPath + " failed." +
                                            Environment.NewLine + string.Join(Environment.NewLine, compiled.Errors));
                    return outcome;
                }

                File.Copy(tempDll, targetDllPath, true);
                outcome.Success = true;
            }
            catch (Exception ex)
            {
                outcome.Success = false;
                outcome.CompilerErrors.Add(ex.GetType().Name + ": " + ex.Message);
                Logger_Manager.LogException(ex);
            }
            finally
            {
                DeleteDirectory(tempDirectory, outcome);
            }
            return outcome;
        }

        private static void WriteSource(string source, string path, GenerationOutcome outcome)
        {
            try
            {
                File.WriteAllText(path, source, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                outcome.Warnings.Add("The generated source could not be written to " + path + ": " + ex.Message);
            }
        }

        private static void DeleteDirectory(string directory, GenerationOutcome outcome)
        {
            if (directory == null || !Directory.Exists(directory))
                return;
            try
            {
                Directory.Delete(directory, true);
            }
            catch (Exception ex)
            {
                outcome.Warnings.Add("The temporary folder " + directory + " could not be deleted: " + ex.Message);
            }
        }
    }
}
