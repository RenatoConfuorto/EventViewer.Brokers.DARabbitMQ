using System;
using System.Collections.Generic;
using System.Linq;

using DARabbitMQ.Common.Constants;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Import;

using EventViewer.Contract.Logging;

using Library_DARabbitMQ.Generation;
using Library_DARabbitMQ.Parsing;

namespace Library_DARabbitMQ.Import
{
    /// <summary>
    /// Import of the message definitions of an area (design document §6.5): sources (Setup popup), analysis,
    /// "Missing definitions" popup when needed, "Event assignment" popup (which saves the customizations), generation
    /// of the assembly and final summary (which saves the snapshot). Cancelling at any step leaves the assembly and
    /// the saved customizations unchanged; a failed generation leaves the existing assembly untouched.
    /// </summary>
    public class DefinitionImportWorkflow
    {
        private const string Title = "Update message definitions";

        private readonly IImportHost _host;
        private readonly Func<AnalysisRequest, AnalysisResult> _analyze;
        private readonly Func<GenerationPlan, string, GenerationOutcome> _build;

        /// <summary>
        /// Workflow on the application user interface, with the real analyzer and generator.
        /// </summary>
        public DefinitionImportWorkflow()
            : this(new ApplicationImportHost())
        {
        }

        /// <summary>
        /// Workflow on the given user interface, with the real analyzer and generator.
        /// </summary>
        public DefinitionImportWorkflow(IImportHost host)
            : this(host, HeaderAnalyzer.Analyze, DefinitionsBuilder.Build)
        {
        }

        /// <summary>
        /// Workflow with substitutable analysis and generation (tests).
        /// </summary>
        public DefinitionImportWorkflow(IImportHost host, Func<AnalysisRequest, AnalysisResult> analyze,
            Func<GenerationPlan, string, GenerationOutcome> build)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _analyze = analyze ?? throw new ArgumentNullException(nameof(analyze));
            _build = build ?? throw new ArgumentNullException(nameof(build));
        }

        /// <summary>
        /// Runs the import. Returns true only when a new assembly has been written to
        /// <paramref name="targetDllPath"/>; false on cancel or failure.
        /// </summary>
        public bool Run(string area, string targetDllPath)
        {
            if (string.IsNullOrWhiteSpace(area))
                throw new ArgumentException("The area is empty.", nameof(area));

            // 1. Sources and options; the popup loads settings, customizations and snapshot of the area.
            var session = OpenPopup<ImportSession>(DARabbitMQViewNames.ImportDefinitionsView, new Dictionary<string, object>
            {
                { DARabbitMQPopupCnst.AREA_PARAM, area },
                { DARabbitMQPopupCnst.MODE_PARAM, ImportPopupMode.Setup }
            });
            if (session == null)
                return Cancelled(area, "source selection");
            session.Area = area;

            // 2-3. Analysis and "Missing definitions" until the user continues.
            AnalysisResult analysis = AnalyzeUntilAccepted(session);
            if (analysis == null)
                return Cancelled(area, "analysis");

            // 4. Event assignment: on confirm the popup saves the customizations and returns the plan.
            var plan = OpenPopup<GenerationPlan>(DARabbitMQViewNames.EventAssignmentView, new Dictionary<string, object>
            {
                { DARabbitMQPopupCnst.AREA_PARAM, area },
                { DARabbitMQPopupCnst.SESSION_PARAM, session },
                { DARabbitMQPopupCnst.ANALYSIS_PARAM, analysis }
            });
            if (plan == null)
                return Cancelled(area, "event assignment");

            // 5. Generation (in a temporary folder, copied over the target only on success) and summary.
            Logger_Manager.LogInfo(string.Format("DARabbitMQ: generating {0} events for area <{1}> into {2}",
                plan.Events.Count, area, targetDllPath));
            GenerationOutcome outcome = _host.RunWithWait(Title, "Generating and compiling the definitions...",
                () => _build(plan, targetDllPath));
            if (outcome == null)
            {
                outcome = new GenerationOutcome { Success = false, OutputPath = targetDllPath };
                outcome.CompilerErrors.Add("The generation stopped with an unexpected error.");
            }

            _host.OpenPopup(DARabbitMQViewNames.ImportDefinitionsView, new Dictionary<string, object>
            {
                { DARabbitMQPopupCnst.AREA_PARAM, area },
                { DARabbitMQPopupCnst.MODE_PARAM, ImportPopupMode.Summary },
                { DARabbitMQPopupCnst.SESSION_PARAM, session },
                { DARabbitMQPopupCnst.ANALYSIS_PARAM, analysis },
                { DARabbitMQPopupCnst.PLAN_PARAM, plan },
                { DARabbitMQPopupCnst.OUTCOME_PARAM, outcome }
            });

            if (outcome.Success)
                Logger_Manager.LogInfo(string.Format("DARabbitMQ: definitions of area <{0}> regenerated", area));
            else
                Logger_Manager.LogWarn(string.Format("DARabbitMQ: generation of area <{0}> failed: {1}", area,
                    string.Join(" | ", outcome.CompilerErrors)));
            return outcome.Success;
        }

        /// <summary>
        /// Runs the analysis and shows the "Missing definitions" popup while it is needed. Returns null on cancel.
        /// </summary>
        private AnalysisResult AnalyzeUntilAccepted(ImportSession session)
        {
            while (true)
            {
                AnalysisResult analysis = Analyze(session);
                if (analysis == null)
                    return null;
                if (!ConfirmDiagnostics(analysis))
                    return null;
                if (!MissingDefinitionsPolicy.RequiresPopup(analysis.Missing))
                    return analysis;

                var result = OpenPopup<MissingDefinitionsResult>(DARabbitMQViewNames.MissingDefinitionsView,
                    new Dictionary<string, object>
                    {
                        { DARabbitMQPopupCnst.AREA_PARAM, session.Area },
                        { DARabbitMQPopupCnst.SESSION_PARAM, session },
                        { DARabbitMQPopupCnst.ANALYSIS_PARAM, analysis }
                    });
                if (result == null)
                    return null;

                bool changed = Apply(session, result);
                if (result.Action == MissingDefinitionsAction.Reanalyze)
                    continue;

                // Continue anyway: the analysis must reflect the definitions just entered, but the popup is not
                // shown again.
                if (!changed)
                    return analysis;
                analysis = Analyze(session);
                if (analysis == null || !ConfirmDiagnostics(analysis))
                    return null;
                return analysis;
            }
        }

        private AnalysisResult Analyze(ImportSession session)
        {
            var request = new AnalysisRequest
            {
                SourcePaths = session.Settings.SourcePaths.ToList(),
                IncludeDirectories = session.Settings.IncludeDirectories.ToList(),
                EventPrefixes = session.Settings.EventPrefixes.ToList(),
                ManualDefinitions = session.ManualDefinitions.ToList(),
                // Folders: first level only (ATT-002).
                RecursiveFolderScan = false
            };
            return _host.RunWithWait(Title, "Analysing the header files...", () => _analyze(request));
        }

        /// <summary>
        /// Errors of the analysis (files not found, unreadable...) are shown before going on.
        /// </summary>
        private bool ConfirmDiagnostics(AnalysisResult analysis)
        {
            List<AnalysisDiagnostic> errors = analysis.Diagnostics
                .Where(d => d != null && d.Severity == DiagnosticSeverity.Error)
                .ToList();
            if (errors.Count == 0)
                return true;

            string text = string.Join(Environment.NewLine, errors.Take(20).Select(Describe));
            if (errors.Count > 20)
                text += Environment.NewLine + string.Format("... and {0} more.", errors.Count - 20);
            return _host.AskConfirmation("The analysis reported errors:" + Environment.NewLine + text +
                                         Environment.NewLine + Environment.NewLine + "Continue anyway?", Title);
        }

        /// <summary>
        /// Applies the choices of the "Missing definitions" popup to the session; true when something changed.
        /// </summary>
        private static bool Apply(ImportSession session, MissingDefinitionsResult result)
        {
            bool changed = false;
            foreach (string path in result.AddedSourcePaths.Where(p => !string.IsNullOrWhiteSpace(p)))
            {
                if (session.Settings.SourcePaths.Any(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)))
                    continue;
                session.Settings.SourcePaths.Add(path);
                changed = true;
            }

            List<ManualDefinition> definitions = result.ManualDefinitions.Where(d => d != null).ToList();
            if (!SameDefinitions(session.ManualDefinitions, definitions))
            {
                session.ManualDefinitions = definitions;
                changed = true;
            }
            return changed;
        }

        private static bool SameDefinitions(List<ManualDefinition> a, List<ManualDefinition> b)
        {
            if (a.Count != b.Count)
                return false;
            for (int i = 0; i < a.Count; i++)
            {
                ManualDefinition x = a[i];
                ManualDefinition y = b[i];
                if (x.Kind != y.Kind || x.Name != y.Name || x.BaseType != y.BaseType || x.Length != y.Length ||
                    x.Value != y.Value)
                    return false;
            }
            return true;
        }

        private static string Describe(AnalysisDiagnostic d)
        {
            if (string.IsNullOrEmpty(d.File))
                return d.Message;
            return d.Line > 0
                ? string.Format("{0}({1}): {2}", d.File, d.Line, d.Message)
                : string.Format("{0}: {1}", d.File, d.Message);
        }

        /// <summary>
        /// Opens a popup and returns its result; null means the user cancelled. A result of another type is not a
        /// cancel: it happens when the types exchanged with the views module come from two different copies of
        /// DARabbitMQ.Common (same name, different assembly), and is reported instead of being taken as a cancel.
        /// </summary>
        private T OpenPopup<T>(string viewName, Dictionary<string, object> parameters) where T : class
        {
            object result = _host.OpenPopup(viewName, parameters);
            if (result == null || result is T)
                return result as T;

            Type actual = result.GetType();
            throw new InvalidOperationException(string.Format(
                "The popup {0} returned {1} from {2}, expected {3} from {4}. If the names match, DARabbitMQ.Common " +
                "is loaded twice: it must be declared only by the views module.",
                viewName, actual.FullName, DescribeAssembly(actual), typeof(T).FullName, DescribeAssembly(typeof(T))));
        }

        private static string DescribeAssembly(Type type)
        {
            string location = type.Assembly.IsDynamic ? null : type.Assembly.Location;
            return string.IsNullOrEmpty(location) ? type.Assembly.FullName : location;
        }

        private static bool Cancelled(string area, string step)
        {
            Logger_Manager.LogDebug(string.Format(
                "Message definitions update on Area <{0}> cancelled by the user ({1})", area, step));
            return false;
        }
    }
}
