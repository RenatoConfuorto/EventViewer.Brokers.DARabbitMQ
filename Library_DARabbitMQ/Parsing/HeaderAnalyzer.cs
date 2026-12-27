using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Analysis of the .h/.cpp sources (spec 6.1-6.6): structs with their layouts, event codes linked to structs,
    /// missing definitions and Pack candidates from .vcxproj files. Pure: it reads files and writes nothing.
    /// </summary>
    internal static class HeaderAnalyzer
    {
        private static readonly string[] SourceExtensions = { ".h", ".hpp", ".cpp" };
        private const string ProjectExtension = ".vcxproj";

        /// <summary>
        /// Runs the analysis.
        /// </summary>
        public static AnalysisResult Analyze(AnalysisRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            var result = new AnalysisResult();
            var missing = new MissingDefinitionCollector();
            var macros = new MacroTable();
            var preprocessor = new Preprocessor(request, macros, result, missing);

            List<string> sources;
            List<string> projects;
            CollectFiles(request, preprocessor.SourceDirectories, result, out sources, out projects);

            foreach (string source in sources)
            {
                preprocessor.ProcessRoot(source);
            }

            foreach (string project in projects)
            {
                ReadProject(project, result);
            }

            var table = new TypeTable();
            new DeclarationParser(preprocessor.Output, table, result, missing).Parse();

            var resolver = new DefinitionResolver(table, macros, request.ManualDefinitions, missing);
            result.Structs = resolver.ResolveAll();
            result.Events = EventCodeExtractor.Extract(macros, request.EventPrefixes, resolver.Evaluator, missing,
                result.Diagnostics);
            CodeStructLinker.Link(result.Events, result.Structs, resolver.FindStruct, missing, result.Diagnostics);
            ReportEventEffects(result, resolver, missing);
            ReportDuplicateCodes(result);

            result.Missing = missing.Items;
            return result;
        }

        private static void CollectFiles(AnalysisRequest request, List<string> sourceDirectories, AnalysisResult result,
            out List<string> sources, out List<string> projects)
        {
            sources = new List<string>();
            projects = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string entry in request.SourcePaths ?? new List<string>())
            {
                if (string.IsNullOrWhiteSpace(entry))
                {
                    continue;
                }

                string path;
                try
                {
                    path = Path.GetFullPath(entry);
                }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException
                                           || ex is PathTooLongException)
                {
                    AddDiagnostic(result, DiagnosticSeverity.Error, "Invalid path: " + ex.Message, entry);
                    continue;
                }

                IEnumerable<string> files;
                if (Directory.Exists(path))
                {
                    // Folder scan: first level only (user decision); the flag is kept but stays false by default.
                    SearchOption option = request.RecursiveFolderScan
                        ? SearchOption.AllDirectories
                        : SearchOption.TopDirectoryOnly;
                    files = Directory.EnumerateFiles(path, "*", option)
                        .Where(f => IsSource(f) || IsProject(f))
                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);
                    AddDirectory(sourceDirectories, path);
                }
                else if (File.Exists(path))
                {
                    files = new[] { path };
                    AddDirectory(sourceDirectories, Path.GetDirectoryName(path));
                }
                else
                {
                    AddDiagnostic(result, DiagnosticSeverity.Error, "File or folder not found.", path);
                    continue;
                }

                foreach (string file in files)
                {
                    if (!seen.Add(file))
                    {
                        continue;
                    }

                    if (IsProject(file))
                    {
                        projects.Add(file);
                    }
                    else
                    {
                        sources.Add(file);
                    }
                }
            }
        }

        private static bool IsSource(string path)
        {
            string extension = Path.GetExtension(path);
            return SourceExtensions.Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsProject(string path)
        {
            return string.Equals(Path.GetExtension(path), ProjectExtension, StringComparison.OrdinalIgnoreCase);
        }

        private static void AddDirectory(List<string> directories, string directory)
        {
            if (!string.IsNullOrEmpty(directory)
                && !directories.Contains(directory, StringComparer.OrdinalIgnoreCase))
            {
                directories.Add(directory);
            }
        }

        private static void ReadProject(string project, AnalysisResult result)
        {
            try
            {
                result.PackCandidates.AddRange(VcxprojAlignmentReader.Read(project));
            }
            catch (Exception ex) when (ex is XmlException || ex is IOException || ex is UnauthorizedAccessException)
            {
                AddDiagnostic(result, DiagnosticSeverity.Warning, "Cannot read the project file: " + ex.Message,
                    project);
            }
        }

        /// <summary>
        /// Fills the effect of the missing definitions and warns about events whose struct is not supported.
        /// </summary>
        private static void ReportEventEffects(AnalysisResult result, DefinitionResolver resolver,
            MissingDefinitionCollector missing)
        {
            var duplicates = new HashSet<string>(
                missing.Items.Where(m => m.Kind == MissingDefinitionKind.DuplicateStruct).Select(m => m.Name),
                StringComparer.Ordinal);

            foreach (EventDefine define in result.Events.Where(e => e.AutoStructName != null))
            {
                StructDefinition definition = resolver.FindStruct(define.AutoStructName);
                if (definition == null)
                {
                    continue;
                }

                foreach (string key in resolver.GetMissingKeys(definition))
                {
                    missing.AddAffectedEvent(key, define.DefineName);
                }

                if (duplicates.Count > 0)
                {
                    var used = new HashSet<string>(StringComparer.Ordinal) { define.AutoStructName };
                    CollectUsedStructs(definition, resolver, used);
                    foreach (string name in used.Where(duplicates.Contains))
                    {
                        missing.AddAffectedEvent(
                            MissingDefinitionCollector.KeyOf(MissingDefinitionKind.DuplicateStruct, name),
                            define.DefineName);
                    }
                }

                if (definition.IsUnsupported)
                {
                    result.Diagnostics.Add(new AnalysisDiagnostic
                    {
                        Severity = DiagnosticSeverity.Warning,
                        Message = "Event " + define.DefineName + ": struct " + definition.Name + " is not supported ("
                                  + definition.Problem + "); the event is delivered as a raw message.",
                        File = define.File,
                        Line = define.Line
                    });
                }
            }
        }

        /// <summary>
        /// Adds the names of the struct and of the structs nested in it, at any depth.
        /// </summary>
        private static void CollectUsedStructs(StructDefinition definition, DefinitionResolver resolver,
            HashSet<string> used)
        {
            if (definition.Name != null)
            {
                used.Add(definition.Name);
            }

            foreach (StructFieldDefinition field in definition.Fields.Where(f => f.NestedStructName != null))
            {
                if (!used.Add(field.NestedStructName))
                {
                    continue;
                }

                StructDefinition nested = resolver.FindStruct(field.NestedStructName);
                if (nested != null)
                {
                    CollectUsedStructs(nested, resolver, used);
                }
            }
        }

        private static void ReportDuplicateCodes(AnalysisResult result)
        {
            foreach (IGrouping<string, EventDefine> group in result.Events.GroupBy(e => e.Code).Where(g => g.Count() > 1))
            {
                result.Diagnostics.Add(new AnalysisDiagnostic
                {
                    Severity = DiagnosticSeverity.Warning,
                    Message = "Code " + group.Key + " is used by several events: "
                              + string.Join(", ", group.Select(e => e.DefineName)) + ".",
                    File = group.First().File,
                    Line = group.First().Line
                });
            }
        }

        private static void AddDiagnostic(AnalysisResult result, DiagnosticSeverity severity, string message,
            string file)
        {
            result.Diagnostics.Add(new AnalysisDiagnostic { Severity = severity, Message = message, File = file });
        }
    }
}
