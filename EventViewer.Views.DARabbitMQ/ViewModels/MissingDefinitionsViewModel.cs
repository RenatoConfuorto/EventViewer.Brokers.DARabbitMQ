using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

using DARabbitMQ.Common.Constants;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Import;

using EventViewer.Contract.Helpers;
using EventViewer.Views.DARabbitMQ.Entities;
using EventViewer.Views.DARabbitMQ.Helpers;
using EventViewer.Views.DARabbitMQ.ViewsMvvm;

using WPF_Core.Attributes;
using WPF_Core.Commands;
using WPF_Core.ViewModels;

namespace EventViewer.Views.DARabbitMQ.ViewModels
{
    /// <summary>
    /// "Missing definitions" popup (design document §6.6). It lists every item of the analysis (missing, duplicate
    /// structs and informational ones, the latter shown dimmed) and lets the user add files or folders, define
    /// constants and types by hand, then analyse again or continue anyway. It returns a
    /// <see cref="MissingDefinitionsResult"/> (null on cancel); the manual definitions are saved with the
    /// customizations when the event assignment is confirmed.
    /// </summary>
    [WindowChromeMode(WPF_Core.Constants.Cnst.WindowChromeMode.Tool)]
    [ViewRef(typeof(MissingDefinitionsView))]
    public class MissingDefinitionsViewModel : PopupViewModelBase
    {
        #region Private Fields
        private string _area;
        private ImportSession _session;
        private AnalysisResult _analysis;
        private MissingDefinitionItem _selectedItem;
        private ManualDefinitionEntity _selectedDefinition;
        private string _selectedAddedPath;
        private MissingDefinitionsResult _result;
        private MissingDefinitionsAction _action = MissingDefinitionsAction.Reanalyze;
        #endregion

        #region Constructor
        public MissingDefinitionsViewModel(object param = null)
            : base(DARabbitMQViewNames.MissingDefinitionsView, param)
        {
        }
        #endregion

        #region Public Properties
        public ObservableCollection<MissingDefinitionItem> Items { get; } = new ObservableCollection<MissingDefinitionItem>();

        public ObservableCollection<ManualDefinitionEntity> ManualDefinitions { get; } =
            new ObservableCollection<ManualDefinitionEntity>();

        public ObservableCollection<string> AddedPaths { get; } = new ObservableCollection<string>();

        public IReadOnlyList<ManualDefinitionKind> DefinitionKinds { get; } =
            new[] { ManualDefinitionKind.Type, ManualDefinitionKind.Constant };

        public string SummaryText
        {
            get
            {
                int missing = Items.Count(i => !i.IsInformational && !i.IsDuplicateStruct);
                int duplicates = Items.Count(i => i.IsDuplicateStruct);
                int info = Items.Count(i => i.IsInformational);
                return string.Format("{0} missing, {1} duplicate structs, {2} informational.", missing, duplicates,
                    info);
            }
        }

        public MissingDefinitionItem SelectedItem
        {
            get => _selectedItem;
            set
            {
                SetProperty(ref _selectedItem, value);
                SetCommandExecutionStatus();
            }
        }

        public ManualDefinitionEntity SelectedDefinition
        {
            get => _selectedDefinition;
            set
            {
                SetProperty(ref _selectedDefinition, value);
                SetCommandExecutionStatus();
            }
        }

        public string SelectedAddedPath
        {
            get => _selectedAddedPath;
            set
            {
                SetProperty(ref _selectedAddedPath, value);
                SetCommandExecutionStatus();
            }
        }
        #endregion

        #region Commands
        public RelayCommand AddFilesCommand { get; private set; }
        public RelayCommand AddFolderCommand { get; private set; }
        public RelayCommand RemoveAddedPathCommand { get; private set; }
        public RelayCommand DefineSelectedCommand { get; private set; }
        public RelayCommand AddTypeCommand { get; private set; }
        public RelayCommand AddConstantCommand { get; private set; }
        public RelayCommand RemoveDefinitionCommand { get; private set; }
        public RelayCommand ReanalyzeCommand { get; private set; }
        public RelayCommand ContinueCommand { get; private set; }
        #endregion

        #region Override Methods
        protected override string GetPopupTitle() => "Missing definitions";

        protected override void GetViewParameter()
        {
            base.GetViewParameter();

            if (!(ViewParam is Dictionary<string, object> dict))
                return;
            if (dict.TryGetValue(DARabbitMQPopupCnst.AREA_PARAM, out object areaObj) && areaObj is string area)
                _area = area;
            if (dict.TryGetValue(DARabbitMQPopupCnst.SESSION_PARAM, out object sessionObj) &&
                sessionObj is ImportSession session)
                _session = session;
            if (dict.TryGetValue(DARabbitMQPopupCnst.ANALYSIS_PARAM, out object analysisObj) &&
                analysisObj is AnalysisResult analysis)
                _analysis = analysis;
        }

        protected override void InitCommands()
        {
            base.InitCommands();

            AddFilesCommand = new RelayCommand(AddFilesCommandExecute);
            AddFolderCommand = new RelayCommand(AddFolderCommandExecute);
            RemoveAddedPathCommand = new RelayCommand(RemoveAddedPathCommandExecute, o => SelectedAddedPath != null);
            DefineSelectedCommand = new RelayCommand(DefineSelectedCommandExecute,
                o => SelectedItem != null && SelectedItem.CanDefine);
            AddTypeCommand = new RelayCommand(o => AddDefinition(ManualDefinitionKind.Type, null));
            AddConstantCommand = new RelayCommand(o => AddDefinition(ManualDefinitionKind.Constant, null));
            RemoveDefinitionCommand = new RelayCommand(RemoveDefinitionCommandExecute, o => SelectedDefinition != null);
            ReanalyzeCommand = new RelayCommand(o => Confirm(MissingDefinitionsAction.Reanalyze));
            ContinueCommand = new RelayCommand(o => Confirm(MissingDefinitionsAction.Continue));
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            // Blocking items first, then duplicates, then informational ones.
            IEnumerable<MissingDefinition> missing = _analysis == null
                ? Enumerable.Empty<MissingDefinition>()
                : _analysis.Missing.Where(m => m != null);
            foreach (MissingDefinitionItem item in missing.Select(m => new MissingDefinitionItem(m))
                         .OrderBy(i => i.IsInformational ? 2 : i.IsDuplicateStruct ? 1 : 0))
                Items.Add(item);

            if (_session != null)
            {
                foreach (ManualDefinition definition in _session.ManualDefinitions.Where(d => d != null))
                    ManualDefinitions.Add(ManualDefinitionEntity.FromModel(definition));
            }
            NotifyPropertyChanged(nameof(SummaryText));
        }

        protected override void SetCommandExecutionStatus()
        {
            base.SetCommandExecutionStatus();

            RemoveAddedPathCommand?.RaiseCanExecuteChanged();
            DefineSelectedCommand?.RaiseCanExecuteChanged();
            RemoveDefinitionCommand?.RaiseCanExecuteChanged();
        }

        protected override bool BeforeOkCommandExecute(object param)
        {
            var definitions = new List<ManualDefinition>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (ManualDefinitionEntity entity in ManualDefinitions)
            {
                ManualDefinition definition = entity.ToModel(out string error);
                if (definition == null)
                {
                    MessageViewHelper.ShowMessage(error, "Missing definitions");
                    return false;
                }
                if (!names.Add(definition.Kind + ":" + definition.Name))
                {
                    MessageViewHelper.ShowMessage(
                        string.Format("{0} is defined more than once.", definition.Name), "Missing definitions");
                    return false;
                }
                definitions.Add(definition);
            }

            _result = new MissingDefinitionsResult
            {
                Action = _action,
                AddedSourcePaths = AddedPaths.ToList(),
                ManualDefinitions = definitions
            };
            return base.BeforeOkCommandExecute(param);
        }

        protected override object GetPopReturnData() => _result;
        #endregion

        #region Private Methods
        /// <summary>
        /// Closes the popup through the OK command of the base class with the chosen action.
        /// </summary>
        private void Confirm(MissingDefinitionsAction action)
        {
            _action = action;
            if (OkCommand != null && OkCommand.CanExecute(null))
                OkCommand.Execute(null);
        }

        private void AddFilesCommandExecute(object obj)
        {
            foreach (string file in FileDialogHelper.PickFiles(FileDialogHelper.SourceFilesFilter, "Header files"))
                AddPath(file);
        }

        private void AddFolderCommandExecute(object obj)
        {
            string folder = FileDialogHelper.PickFolder(
                "Folder of the header files (only the files directly in the folder are read)");
            if (folder != null)
                AddPath(folder);
        }

        private void AddPath(string path)
        {
            bool known = AddedPaths.Any(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)) ||
                         (_session != null && _session.Settings.SourcePaths
                             .Any(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)));
            if (!known)
                AddedPaths.Add(path);
        }

        private void RemoveAddedPathCommandExecute(object obj)
        {
            AddedPaths.Remove(SelectedAddedPath);
            SelectedAddedPath = null;
        }

        private void DefineSelectedCommandExecute(object obj)
        {
            MissingDefinitionItem item = SelectedItem;
            if (item == null)
                return;
            ManualDefinitionKind kind = item.Model.Kind == MissingDefinitionKind.Constant
                ? ManualDefinitionKind.Constant
                : ManualDefinitionKind.Type;
            ManualDefinitionEntity existing = ManualDefinitions.FirstOrDefault(d => d.Kind == kind && d.Name == item.Name);
            SelectedDefinition = existing ?? AddDefinition(kind, item.Name);
        }

        private ManualDefinitionEntity AddDefinition(ManualDefinitionKind kind, string name)
        {
            var entity = new ManualDefinitionEntity
            {
                Kind = kind,
                Name = name,
                BaseType = kind == ManualDefinitionKind.Type ? "char" : null
            };
            ManualDefinitions.Add(entity);
            SelectedDefinition = entity;
            return entity;
        }

        private void RemoveDefinitionCommandExecute(object obj)
        {
            ManualDefinitions.Remove(SelectedDefinition);
            SelectedDefinition = null;
        }
        #endregion
    }
}
