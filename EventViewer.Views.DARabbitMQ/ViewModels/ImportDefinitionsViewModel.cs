using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

using DARabbitMQ.Common.Constants;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Import;

using EventViewer.Contract.Helpers;
using EventViewer.Contract.Logging;
using EventViewer.Views.DARabbitMQ.Helpers;
using EventViewer.Views.DARabbitMQ.ViewsMvvm;

using WPF_Core.Attributes;
using WPF_Core.Commands;
using WPF_Core.ViewModels;

namespace EventViewer.Views.DARabbitMQ.ViewModels
{
    /// <summary>
    /// "Import definitions" popup (design document §6.5, §8). In Setup mode the user chooses the source files and
    /// folders (first level only), the include folders and the event prefixes; the popup loads settings,
    /// customizations and snapshot of the area and returns an <see cref="ImportSession"/> (nothing is saved here).
    /// In Summary mode it shows the outcome of the generation and, on success, saves the snapshot of the import and
    /// tells the user that the new definitions are loaded after restarting the application.
    /// </summary>
    [WindowChromeMode(WPF_Core.Constants.Cnst.WindowChromeMode.Tool)]
    [ViewRef(typeof(ImportDefinitionsView))]
    public class ImportDefinitionsViewModel : PopupViewModelBase
    {
        #region Private Fields
        private string _area;
        private ImportPopupMode _mode;
        private ImportSession _paramSession;
        private AnalysisResult _analysis;
        private GenerationPlan _plan;
        private GenerationOutcome _outcome;
        private ImportSession _session;

        private string _selectedSourcePath;
        private string _selectedIncludeDirectory;
        private string _eventPrefixesText;
        private string _savedPackText;
        private int _manualDefinitionsCount;
        private int _customizationsCount;

        private bool _success;
        private string _resultTitle;
        private string _resultText;
        #endregion

        #region Constructor
        public ImportDefinitionsViewModel(object param = null)
            : base(DARabbitMQViewNames.ImportDefinitionsView, param)
        {
        }
        #endregion

        #region Public Properties - Setup
        public string Area => _area;

        public bool IsSetup => _mode == ImportPopupMode.Setup;

        public bool IsSummary => _mode == ImportPopupMode.Summary;

        public ObservableCollection<string> SourcePaths { get; } = new ObservableCollection<string>();

        public ObservableCollection<string> IncludeDirectories { get; } = new ObservableCollection<string>();

        public string SelectedSourcePath
        {
            get => _selectedSourcePath;
            set
            {
                SetProperty(ref _selectedSourcePath, value);
                SetCommandExecutionStatus();
            }
        }

        public string SelectedIncludeDirectory
        {
            get => _selectedIncludeDirectory;
            set
            {
                SetProperty(ref _selectedIncludeDirectory, value);
                SetCommandExecutionStatus();
            }
        }

        /// <summary>
        /// Prefixes of the event code #defines, separated by commas.
        /// </summary>
        public string EventPrefixesText
        {
            get => _eventPrefixesText;
            set
            {
                SetProperty(ref _eventPrefixesText, value);
                SetCommandExecutionStatus();
            }
        }

        public string SavedPackText
        {
            get => _savedPackText;
            private set => SetProperty(ref _savedPackText, value);
        }

        public int ManualDefinitionsCount
        {
            get => _manualDefinitionsCount;
            private set => SetProperty(ref _manualDefinitionsCount, value);
        }

        public int CustomizationsCount
        {
            get => _customizationsCount;
            private set => SetProperty(ref _customizationsCount, value);
        }
        #endregion

        #region Public Properties - Summary
        public bool Success
        {
            get => _success;
            private set => SetProperty(ref _success, value);
        }

        public string ResultTitle
        {
            get => _resultTitle;
            private set => SetProperty(ref _resultTitle, value);
        }

        public string ResultText
        {
            get => _resultText;
            private set => SetProperty(ref _resultText, value);
        }

        public ObservableCollection<string> GeneratedEvents { get; } = new ObservableCollection<string>();

        public ObservableCollection<string> RawOnlyEvents { get; } = new ObservableCollection<string>();

        public ObservableCollection<string> SkippedEvents { get; } = new ObservableCollection<string>();

        public ObservableCollection<string> InformationalItems { get; } = new ObservableCollection<string>();

        public ObservableCollection<string> Warnings { get; } = new ObservableCollection<string>();

        public ObservableCollection<string> Errors { get; } = new ObservableCollection<string>();
        #endregion

        #region Commands
        public RelayCommand AddFilesCommand { get; private set; }
        public RelayCommand AddFolderCommand { get; private set; }
        public RelayCommand RemoveSourceCommand { get; private set; }
        public RelayCommand AddIncludeDirectoryCommand { get; private set; }
        public RelayCommand RemoveIncludeDirectoryCommand { get; private set; }
        #endregion

        #region Override Methods
        protected override string GetPopupTitle() =>
            _mode == ImportPopupMode.Summary ? "Import definitions - Summary" : "Import definitions";

        protected override void GetViewParameter()
        {
            base.GetViewParameter();

            if (!(ViewParam is Dictionary<string, object> dict))
                return;
            if (dict.TryGetValue(DARabbitMQPopupCnst.AREA_PARAM, out object areaObj) && areaObj is string area)
                _area = area;
            if (dict.TryGetValue(DARabbitMQPopupCnst.MODE_PARAM, out object modeObj) && modeObj is ImportPopupMode mode)
                _mode = mode;
            if (dict.TryGetValue(DARabbitMQPopupCnst.SESSION_PARAM, out object sessionObj) &&
                sessionObj is ImportSession session)
                _paramSession = session;
            if (dict.TryGetValue(DARabbitMQPopupCnst.ANALYSIS_PARAM, out object analysisObj) &&
                analysisObj is AnalysisResult analysis)
                _analysis = analysis;
            if (dict.TryGetValue(DARabbitMQPopupCnst.PLAN_PARAM, out object planObj) && planObj is GenerationPlan plan)
                _plan = plan;
            if (dict.TryGetValue(DARabbitMQPopupCnst.OUTCOME_PARAM, out object outcomeObj) &&
                outcomeObj is GenerationOutcome outcome)
                _outcome = outcome;
        }

        protected override void InitCommands()
        {
            base.InitCommands();

            AddFilesCommand = new RelayCommand(AddFilesCommandExecute);
            AddFolderCommand = new RelayCommand(AddFolderCommandExecute);
            RemoveSourceCommand = new RelayCommand(RemoveSourceCommandExecute, o => SelectedSourcePath != null);
            AddIncludeDirectoryCommand = new RelayCommand(AddIncludeDirectoryCommandExecute);
            RemoveIncludeDirectoryCommand = new RelayCommand(RemoveIncludeDirectoryCommandExecute,
                o => SelectedIncludeDirectory != null);
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            try
            {
                if (_mode == ImportPopupMode.Summary)
                    InitializeSummary();
                else
                    InitializeSetup();
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
                MessageViewHelper.ShowException(ex, "Import definitions");
            }
        }

        protected override void SetCommandExecutionStatus()
        {
            base.SetCommandExecutionStatus();

            RemoveSourceCommand?.RaiseCanExecuteChanged();
            RemoveIncludeDirectoryCommand?.RaiseCanExecuteChanged();
            OkCommand?.RaiseCanExecuteChanged();
        }

        protected override bool OkCommandCanExecute(object param)
        {
            if (_mode == ImportPopupMode.Summary)
                return true;
            return _session != null && SourcePaths.Count > 0 && ParsePrefixes().Count > 0 &&
                   base.OkCommandCanExecute(param);
        }

        protected override bool BeforeOkCommandExecute(object param)
        {
            if (_mode == ImportPopupMode.Setup)
            {
                List<string> missing = SourcePaths.Where(p => !File.Exists(p) && !Directory.Exists(p)).ToList();
                if (missing.Count > 0)
                {
                    MessageViewHelper.ShowMessage("These files or folders do not exist:" + Environment.NewLine +
                                                  string.Join(Environment.NewLine, missing), "Import definitions");
                    return false;
                }

                // The settings are saved only when the event assignment is confirmed (design document §6.5).
                _session.Settings.SourcePaths = SourcePaths.ToList();
                _session.Settings.IncludeDirectories = IncludeDirectories.ToList();
                _session.Settings.EventPrefixes = ParsePrefixes();
            }
            return base.BeforeOkCommandExecute(param);
        }

        protected override object GetPopReturnData()
        {
            return _mode == ImportPopupMode.Setup ? (object)_session : Success;
        }
        #endregion

        #region Setup
        private void InitializeSetup()
        {
            if (string.IsNullOrWhiteSpace(_area))
                throw new InvalidOperationException("The area of the import is not set.");

            AreaCustomizations customizations = DARabbitMQDbManager.Instance.LoadCustomizations(_area);
            ImportSnapshot snapshot = DARabbitMQDbManager.Instance.LoadSnapshot(_area);
            _session = new ImportSession
            {
                Area = _area,
                Settings = customizations.Settings ?? new AreaImportSettings(),
                Customizations = customizations,
                PreviousSnapshot = snapshot == null || snapshot.Entries.Count == 0 ? null : snapshot,
                ManualDefinitions = customizations.ManualDefinitions.ToList()
            };

            foreach (string path in _session.Settings.SourcePaths)
                SourcePaths.Add(path);
            foreach (string path in _session.Settings.IncludeDirectories)
                IncludeDirectories.Add(path);
            EventPrefixesText = string.Join(", ", _session.Settings.EventPrefixes);
            SavedPackText = _session.Settings.Pack.HasValue
                ? _session.Settings.Pack.Value + (string.IsNullOrWhiteSpace(_session.Settings.PackSource)
                    ? string.Empty
                    : " (" + _session.Settings.PackSource + ")")
                : "not set";
            ManualDefinitionsCount = _session.ManualDefinitions.Count;
            CustomizationsCount = customizations.Events.Count;
            NotifyPropertyChanged(nameof(Area));
            SetCommandExecutionStatus();
        }

        private List<string> ParsePrefixes()
        {
            return (EventPrefixesText ?? string.Empty)
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }

        private void AddFilesCommandExecute(object obj)
        {
            foreach (string file in FileDialogHelper.PickFiles(FileDialogHelper.SourceFilesFilter, "Header files"))
                AddUnique(SourcePaths, file);
            SetCommandExecutionStatus();
        }

        private void AddFolderCommandExecute(object obj)
        {
            string folder = FileDialogHelper.PickFolder(
                "Folder of the header files (only the files directly in the folder are read)");
            if (folder != null)
                AddUnique(SourcePaths, folder);
            SetCommandExecutionStatus();
        }

        private void RemoveSourceCommandExecute(object obj)
        {
            SourcePaths.Remove(SelectedSourcePath);
            SelectedSourcePath = null;
        }

        private void AddIncludeDirectoryCommandExecute(object obj)
        {
            string folder = FileDialogHelper.PickFolder("Folder searched for #include files");
            if (folder != null)
                AddUnique(IncludeDirectories, folder);
        }

        private void RemoveIncludeDirectoryCommandExecute(object obj)
        {
            IncludeDirectories.Remove(SelectedIncludeDirectory);
            SelectedIncludeDirectory = null;
        }

        private static void AddUnique(ObservableCollection<string> list, string path)
        {
            if (!list.Any(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)))
                list.Add(path);
        }
        #endregion

        #region Summary
        private void InitializeSummary()
        {
            GenerationOutcome outcome = _outcome ?? new GenerationOutcome();
            Success = outcome.Success;

            foreach (string name in outcome.GeneratedEvents)
                GeneratedEvents.Add(name);
            foreach (string name in outcome.RawOnlyEvents)
                RawOnlyEvents.Add(name);
            foreach (SkippedEvent skipped in outcome.SkippedEvents)
                SkippedEvents.Add(skipped.EventName + ": " + skipped.Reason);
            foreach (string error in outcome.CompilerErrors)
                Errors.Add(error);
            foreach (string warning in outcome.Warnings)
                Warnings.Add(warning);

            if (_analysis != null)
            {
                foreach (MissingDefinition item in _analysis.Missing.Where(m => m != null))
                    InformationalItems.Add(DescribeMissing(item));
                foreach (AnalysisDiagnostic diagnostic in _analysis.Diagnostics
                             .Where(d => d != null && d.Severity != DiagnosticSeverity.Info))
                    Warnings.Add(diagnostic.Severity + ": " + diagnostic.Message);
            }

            if (Success)
            {
                SaveSnapshot();
                ResultTitle = "Definitions generated";
                ResultText = "The assembly of the area " + _area + " has been written to:" + Environment.NewLine +
                             outcome.OutputPath + Environment.NewLine + Environment.NewLine +
                             "Restart the application to load the new definitions: an assembly already loaded " +
                             "cannot be replaced while the application is running.";
            }
            else
            {
                ResultTitle = "Generation failed";
                ResultText = "The assembly could not be generated: the existing definitions of the area " + _area +
                             " are unchanged.";
            }
        }

        /// <summary>
        /// The snapshot is saved only after a successful generation (design document §6.8).
        /// </summary>
        private void SaveSnapshot()
        {
            if (_plan == null || string.IsNullOrWhiteSpace(_area))
                return;
            try
            {
                DARabbitMQDbManager.Instance.SaveSnapshot(_area, _plan.Snapshot ?? new ImportSnapshot());
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
                Warnings.Add("The snapshot of the import could not be saved: " + ex.Message);
            }
        }

        private static string DescribeMissing(MissingDefinition item)
        {
            string text = MissingDefinitionsPolicy.IsDuplicateStruct(item)
                ? "[Duplicate] "
                : item.IsInformational ? "[Info] " : "[Missing] ";
            text += item.Kind + " " + item.Name;
            if (!string.IsNullOrEmpty(item.StructName) && item.StructName != item.Name)
                text += " in " + item.StructName;
            if (item.AffectedEvents != null && item.AffectedEvents.Count > 0)
                text += " - affects: " + string.Join(", ", item.AffectedEvents);
            if (!string.IsNullOrEmpty(item.Details))
                text += " - " + item.Details;
            return text;
        }
        #endregion
    }
}
