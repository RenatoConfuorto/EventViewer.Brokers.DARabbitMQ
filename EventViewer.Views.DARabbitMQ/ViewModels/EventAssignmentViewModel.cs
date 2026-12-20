using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;

using DARabbitMQ.Common.Constants;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Import;
using DARabbitMQ.Common.Definitions.Merge;
using DARabbitMQ.Common.Definitions.Plc;

using EventViewer.Contract.Helpers;
using EventViewer.Contract.Logging;
using EventViewer.Views.DARabbitMQ.Entities;
using EventViewer.Views.DARabbitMQ.ViewsMvvm;

using WPF_Core.Attributes;
using WPF_Core.Commands;
using WPF_Core.ViewModels;

namespace EventViewer.Views.DARabbitMQ.ViewModels
{
    /// <summary>
    /// "Event assignment" popup (design document §6.7, §6.8). It shows the events merged from the analysis, the saved
    /// customizations and the snapshot (<see cref="EventAssignmentMerger"/>), lets the user edit them, create events
    /// from unassigned structs, ignore structs, delete or reassign orphan customizations and choose the Pack; the
    /// inconsistencies are recomputed after every edit and block the confirmation. The Swap and PLC buffer flags
    /// (ATT-007) are edited per row; "Swap all on/off" act on every row of the popup, filters ignored. On confirm it saves the
    /// customizations (settings and manual definitions included) in one transaction and returns the
    /// <see cref="GenerationPlan"/>; on cancel nothing is saved.
    /// </summary>
    [ViewRef(typeof(EventAssignmentView))]
    public class EventAssignmentViewModel : PopupViewModelBase
    {
        #region Private Fields
        private static readonly HashSet<string> EditableProperties = new HashSet<string>
        {
            nameof(EventRowEntity.Import), nameof(EventRowEntity.Code), nameof(EventRowEntity.StructChoice),
            nameof(EventRowEntity.EventName), nameof(EventRowEntity.Swap), nameof(EventRowEntity.PlcBuffer)
        };

        private string _area;
        private ImportSession _session;
        private AnalysisResult _analysis;
        private AssignmentModel _model;
        private PackProposal _packProposal;
        private GenerationPlan _plan;
        private bool _updating;

        private readonly Dictionary<string, StructDefinition> _structs =
            new Dictionary<string, StructDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, EventDefine> _defines =
            new Dictionary<string, EventDefine>(StringComparer.Ordinal);

        private int _pack = PackProposalBuilder.DefaultPack;
        private string _filterText;
        private FilterOption _selectedStatusFilter;
        private FilterOption _selectedOriginFilter;
        private bool _onlyProblems;
        private EventRowEntity _selectedRow;
        private EventRowEntity _selectedReassignTarget;
        private UnassignedStructEntity _selectedUnassigned;
        private int _inconsistencyCount;
        private string _inconsistencySummary;
        private string _countsText;
        #endregion

        #region Constructor
        public EventAssignmentViewModel(object param = null)
            : base(DARabbitMQViewNames.EventAssignmentView, param)
        {
        }
        #endregion

        #region Public Properties
        public string Area => _area;

        public ObservableCollection<EventRowEntity> Rows { get; } = new ObservableCollection<EventRowEntity>();

        public ICollectionView RowsView { get; private set; }

        public ObservableCollection<UnassignedStructEntity> UnassignedStructs { get; } =
            new ObservableCollection<UnassignedStructEntity>();

        public ICollectionView UnassignedView { get; private set; }

        /// <summary>
        /// Choices of the Struct column: "(none)" and every struct of the analysis.
        /// </summary>
        public ObservableCollection<string> StructOptions { get; } = new ObservableCollection<string>();

        public IReadOnlyList<int> PackValues => PackProposalBuilder.ValidValues;

        public int Pack
        {
            get => _pack;
            set
            {
                if (!PackProposalBuilder.IsValid(value))
                    return;
                SetProperty(ref _pack, value);
                if (_model != null)
                    _model.Pack = value;
                foreach (EventRowEntity row in Rows)
                    row.Pack = value;
                foreach (UnassignedStructEntity s in UnassignedStructs)
                    s.Pack = value;
                NotifyPropertyChanged(nameof(PackSourceText));
            }
        }

        public string PackSourceText
        {
            get
            {
                if (_packProposal == null)
                    return string.Empty;
                return _pack == _packProposal.Value
                    ? "Proposed: " + _packProposal.Value + " - " + _packProposal.Source
                    : "Chosen by the user (proposed: " + _packProposal.Value + " - " + _packProposal.Source + ")";
            }
        }

        public string PackWarning => _packProposal == null ? null : _packProposal.Warning;

        public bool HasPackWarning => !string.IsNullOrEmpty(PackWarning);

        public string PackCandidatesText => _packProposal == null || _packProposal.CandidateDescriptions.Count == 0
            ? "No .vcxproj among the sources."
            : string.Join(Environment.NewLine, _packProposal.CandidateDescriptions);

        public List<FilterOption> StatusFilters { get; } = new List<FilterOption>();

        public List<FilterOption> OriginFilters { get; } = new List<FilterOption>();

        public string FilterText
        {
            get => _filterText;
            set
            {
                SetProperty(ref _filterText, value);
                RefreshViews();
            }
        }

        public FilterOption SelectedStatusFilter
        {
            get => _selectedStatusFilter;
            set
            {
                SetProperty(ref _selectedStatusFilter, value);
                RefreshViews();
            }
        }

        public FilterOption SelectedOriginFilter
        {
            get => _selectedOriginFilter;
            set
            {
                SetProperty(ref _selectedOriginFilter, value);
                RefreshViews();
            }
        }

        /// <summary>
        /// Shows only the rows with inconsistencies, warnings or orphan customizations.
        /// </summary>
        public bool OnlyProblems
        {
            get => _onlyProblems;
            set
            {
                SetProperty(ref _onlyProblems, value);
                RefreshViews();
            }
        }

        public EventRowEntity SelectedRow
        {
            get => _selectedRow;
            set
            {
                SetProperty(ref _selectedRow, value);
                UpdateReassignTargets();
                SetCommandExecutionStatus();
            }
        }

        /// <summary>
        /// Rows of the existing #defines that can receive the customization of the selected orphan.
        /// </summary>
        public ObservableCollection<EventRowEntity> ReassignTargets { get; } = new ObservableCollection<EventRowEntity>();

        public bool CanReassignSelected => SelectedRow != null && SelectedRow.IsReassignable;

        public EventRowEntity SelectedReassignTarget
        {
            get => _selectedReassignTarget;
            set
            {
                SetProperty(ref _selectedReassignTarget, value);
                SetCommandExecutionStatus();
            }
        }

        public UnassignedStructEntity SelectedUnassigned
        {
            get => _selectedUnassigned;
            set
            {
                SetProperty(ref _selectedUnassigned, value);
                SetCommandExecutionStatus();
            }
        }

        public int InconsistencyCount
        {
            get => _inconsistencyCount;
            private set
            {
                SetProperty(ref _inconsistencyCount, value);
                NotifyPropertyChanged(nameof(HasInconsistencies));
            }
        }

        public bool HasInconsistencies => InconsistencyCount > 0;

        public string InconsistencySummary
        {
            get => _inconsistencySummary;
            private set => SetProperty(ref _inconsistencySummary, value);
        }

        public string CountsText
        {
            get => _countsText;
            private set => SetProperty(ref _countsText, value);
        }
        #endregion

        #region Commands
        public RelayCommand DeleteRowCommand { get; private set; }
        public RelayCommand ReassignCommand { get; private set; }
        public RelayCommand CreateEventCommand { get; private set; }
        public RelayCommand ClearFiltersCommand { get; private set; }
        public RelayCommand SwapAllOnCommand { get; private set; }
        public RelayCommand SwapAllOffCommand { get; private set; }
        #endregion

        #region Override Methods
        protected override string GetPopupTitle() => "Event assignment";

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

            DeleteRowCommand = new RelayCommand(DeleteRowCommandExecute, o => SelectedRow != null && SelectedRow.CanDelete);
            ReassignCommand = new RelayCommand(ReassignCommandExecute,
                o => CanReassignSelected && SelectedReassignTarget != null);
            CreateEventCommand = new RelayCommand(CreateEventCommandExecute, o => SelectedUnassigned != null);
            ClearFiltersCommand = new RelayCommand(ClearFiltersCommandExecute);
            SwapAllOnCommand = new RelayCommand(o => SetSwapOnAllRows(true), o => _model != null);
            SwapAllOffCommand = new RelayCommand(o => SetSwapOnAllRows(false), o => _model != null);
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            try
            {
                Initialize();
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
                MessageViewHelper.ShowException(ex, "Event assignment");
            }
        }

        protected override void SetCommandExecutionStatus()
        {
            base.SetCommandExecutionStatus();

            DeleteRowCommand?.RaiseCanExecuteChanged();
            ReassignCommand?.RaiseCanExecuteChanged();
            CreateEventCommand?.RaiseCanExecuteChanged();
            SwapAllOnCommand?.RaiseCanExecuteChanged();
            SwapAllOffCommand?.RaiseCanExecuteChanged();
            OkCommand?.RaiseCanExecuteChanged();
        }

        protected override bool OkCommandCanExecute(object param)
        {
            return _model != null && InconsistencyCount == 0 && base.OkCommandCanExecute(param);
        }

        /// <summary>
        /// Saves the customizations and builds the plan; the popup stays open when the plan is refused or the
        /// customizations cannot be saved.
        /// </summary>
        protected override bool BeforeOkCommandExecute(object param)
        {
            try
            {
                AreaImportSettings settings = BuildSettings();
                AreaCustomizations customizations = CustomizationExtractor.Extract(_model, _analysis, settings,
                    _session.ManualDefinitions);

                if (!GenerationPlanBuilder.TryBuild(_area, _model, _analysis, customizations, out GenerationPlan plan,
                        out IList<Inconsistency> inconsistencies))
                {
                    MessageViewHelper.ShowMessage("The assembly cannot be generated:" + Environment.NewLine +
                                                  string.Join(Environment.NewLine,
                                                      inconsistencies.Select(i => i.Message)), "Event assignment");
                    Recompute();
                    return false;
                }

                DARabbitMQDbManager.Instance.SaveImportChoices(_area, customizations);
                _session.Settings = settings;
                _session.Customizations = customizations;
                _plan = plan;
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
                MessageViewHelper.ShowException(ex, "Event assignment: the choices could not be saved");
                return false;
            }
            return base.BeforeOkCommandExecute(param);
        }

        protected override object GetPopReturnData() => _plan;
        #endregion

        #region Initialization
        private void Initialize()
        {
            if (_session == null || _analysis == null || string.IsNullOrWhiteSpace(_area))
                throw new InvalidOperationException("The event assignment popup needs the area, the session and the analysis.");

            foreach (StructDefinition s in _analysis.Structs.Where(s => s != null && s.Name != null))
            {
                if (!_structs.ContainsKey(s.Name))
                    _structs[s.Name] = s;
            }
            foreach (EventDefine d in _analysis.Events.Where(d => d != null && d.DefineName != null))
            {
                if (!_defines.ContainsKey(d.DefineName))
                    _defines[d.DefineName] = d;
            }

            _packProposal = PackProposalBuilder.Build(_session.Settings.Pack, _session.Settings.PackSource,
                _analysis.PackCandidates);
            _pack = _packProposal.Value;

            _model = EventAssignmentMerger.Merge(_analysis, _session.Customizations, _session.PreviousSnapshot, _pack);

            StructOptions.Add(EventRowEntity.NoStruct);
            foreach (string name in _structs.Keys.OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
                StructOptions.Add(name);

            foreach (EventRow row in _model.Events.Where(r => !r.IsDeleted))
                Rows.Add(CreateEntity(row));
            foreach (UnassignedStructRow s in _model.UnassignedStructs)
                UnassignedStructs.Add(new UnassignedStructEntity(s, _pack));

            StatusFilters.Add(new FilterOption("All", null));
            foreach (EventRowStatus status in Enum.GetValues(typeof(EventRowStatus)))
                StatusFilters.Add(new FilterOption(status.ToString(), status));
            OriginFilters.Add(new FilterOption("All", null));
            foreach (CodeLinkOrigin origin in Enum.GetValues(typeof(CodeLinkOrigin)))
                OriginFilters.Add(new FilterOption(origin.ToString(), origin));
            _selectedStatusFilter = StatusFilters[0];
            _selectedOriginFilter = OriginFilters[0];

            RowsView = CollectionViewSource.GetDefaultView(Rows);
            RowsView.Filter = FilterRow;
            UnassignedView = CollectionViewSource.GetDefaultView(UnassignedStructs);
            UnassignedView.Filter = FilterUnassigned;

            NotifyPropertyChanged(nameof(Area));
            NotifyPropertyChanged(nameof(RowsView));
            NotifyPropertyChanged(nameof(UnassignedView));
            NotifyPropertyChanged(nameof(Pack));
            NotifyPropertyChanged(nameof(PackSourceText));
            NotifyPropertyChanged(nameof(PackWarning));
            NotifyPropertyChanged(nameof(HasPackWarning));
            NotifyPropertyChanged(nameof(PackCandidatesText));
            NotifyPropertyChanged(nameof(SelectedStatusFilter));
            NotifyPropertyChanged(nameof(SelectedOriginFilter));
            Recompute();
        }

        private EventRowEntity CreateEntity(EventRow row)
        {
            var entity = new EventRowEntity(row, _pack)
            {
                IsReassignable = OrphanReassigner.IsReassignable(row, _analysis)
            };
            entity.PropertyChanged += Row_PropertyChanged;
            return entity;
        }

        private AreaImportSettings BuildSettings()
        {
            AreaImportSettings current = _session.Settings ?? new AreaImportSettings();
            return new AreaImportSettings
            {
                SourcePaths = current.SourcePaths.ToList(),
                IncludeDirectories = current.IncludeDirectories.ToList(),
                EventPrefixes = current.EventPrefixes.ToList(),
                Pack = Pack,
                PackSource = _packProposal != null && Pack == _packProposal.Value ? _packProposal.Source : "user choice"
            };
        }
        #endregion

        #region Edits
        private void Row_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_updating || !(sender is EventRowEntity entity) || !EditableProperties.Contains(e.PropertyName))
                return;

            EventRow row = entity.Row;
            if (e.PropertyName == nameof(EventRowEntity.StructChoice))
                ApplyStructChoice(row);
            else if (e.PropertyName == nameof(EventRowEntity.PlcBuffer))
                ApplySize(row);
            row.TypeName = EventTypeNaming.GetTypeName(row);
            Recompute();
        }

        /// <summary>
        /// After a struct change: size, origin and the "manual choice overrides the automatic struct" warning.
        /// </summary>
        private void ApplyStructChoice(EventRow row)
        {
            ApplySize(row);

            if (row.IsManual || row.DefineName == null || !_defines.TryGetValue(row.DefineName, out EventDefine define))
                return;
            string auto = string.IsNullOrWhiteSpace(define.AutoStructName) ? null : define.AutoStructName;
            bool differs = !string.Equals(row.StructName, auto, StringComparison.Ordinal);
            row.Origin = differs ? CodeLinkOrigin.Manual : (auto == null ? CodeLinkOrigin.None : define.Origin);
            row.Warnings.RemoveAll(w => w.Kind == RowWarningKind.ManualOverridesAuto);
            if (differs)
            {
                row.Warnings.Insert(0, new RowWarning
                {
                    Kind = RowWarningKind.ManualOverridesAuto,
                    Message = string.Format("The manual choice ({0}) is used instead of the automatic struct ({1}).",
                        row.StructName ?? "none", auto ?? "none")
                });
            }
        }

        /// <summary>
        /// Size of the event: the struct, or its PLC buffer envelope (ATT-007).
        /// </summary>
        private void ApplySize(EventRow row)
        {
            StructDefinition chosen = null;
            if (row.StructName != null)
                _structs.TryGetValue(row.StructName, out chosen);
            row.SizeByPack = PlcEnvelope.EventSizeByPack(chosen, row.PlcBuffer, row.BufferDim);
        }

        /// <summary>
        /// "Swap all on" / "Swap all off": every row of the popup, also the ones hidden by the filters (documented
        /// choice, ATT-007).
        /// </summary>
        private void SetSwapOnAllRows(bool value)
        {
            if (_model == null)
                return;
            _updating = true;
            try
            {
                foreach (EventRowEntity row in Rows)
                    row.Swap = value;
            }
            finally
            {
                _updating = false;
            }
            Recompute(true);
        }

        /// <summary>
        /// Applies the inconsistencies again and refreshes rows, unassigned structs and counters.
        /// </summary>
        private void Recompute(bool refreshEditable = false)
        {
            if (_model == null)
                return;
            _updating = true;
            try
            {
                IList<Inconsistency> inconsistencies = InconsistencyDetector.Apply(_model.Events);
                foreach (EventRowEntity row in Rows)
                    row.Refresh(refreshEditable);

                var used = new HashSet<string>(_model.Events
                    .Where(r => !r.IsDeleted && !string.IsNullOrWhiteSpace(r.StructName))
                    .Select(r => r.StructName), StringComparer.Ordinal);
                bool assignedChanged = false;
                foreach (UnassignedStructEntity s in UnassignedStructs)
                {
                    bool assigned = used.Contains(s.StructName);
                    if (s.IsAssigned != assigned)
                    {
                        s.IsAssigned = assigned;
                        assignedChanged = true;
                    }
                }
                if (assignedChanged)
                    RefreshView(UnassignedView);

                InconsistencyCount = inconsistencies.Count;
                InconsistencySummary = inconsistencies.Count == 0
                    ? "No inconsistencies."
                    : string.Format("{0} inconsistencies block the generation:", inconsistencies.Count) +
                      Environment.NewLine + string.Join(Environment.NewLine,
                          inconsistencies.Take(10).Select(i => "- " + i.Message)) +
                      (inconsistencies.Count > 10 ? Environment.NewLine + "..." : string.Empty);
                List<EventRow> live = _model.Events.Where(r => !r.IsDeleted).ToList();
                CountsText = string.Format("{0} events, {1} imported, {2} orphan; {3} unassigned structs",
                    live.Count, live.Count(r => r.Import), live.Count(r => r.MergeStatus == EventRowStatus.Orphan),
                    UnassignedStructs.Count(s => !s.IsAssigned));
            }
            finally
            {
                _updating = false;
            }
            SetCommandExecutionStatus();
        }

        private void DeleteRowCommandExecute(object obj)
        {
            EventRowEntity entity = SelectedRow;
            if (entity == null || !entity.CanDelete)
                return;
            string what = entity.IsManual ? "the manual event " + entity.EventName : "the customization of " + entity.DefineName;
            if (!MessageViewHelper.AskConfirmation("Delete " + what + "? It is removed when the choices are saved.",
                    "Event assignment"))
                return;

            entity.Row.IsDeleted = true;
            entity.PropertyChanged -= Row_PropertyChanged;
            Rows.Remove(entity);
            SelectedRow = null;
            Recompute();
        }

        private void ReassignCommandExecute(object obj)
        {
            EventRowEntity orphan = SelectedRow;
            EventRowEntity target = SelectedReassignTarget;
            if (orphan == null || target == null || !orphan.IsReassignable)
                return;

            OrphanReassigner.Reassign(_model.Events, orphan.Row, target.Row, _analysis, _session.PreviousSnapshot);
            orphan.PropertyChanged -= Row_PropertyChanged;
            Rows.Remove(orphan);
            Recompute(true);
            SelectedRow = target;
        }

        private void CreateEventCommandExecute(object obj)
        {
            UnassignedStructEntity s = SelectedUnassigned;
            if (s == null)
                return;
            if (!EventCodeHelper.IsValid(s.NewCode) || string.IsNullOrWhiteSpace(s.NewName))
            {
                MessageViewHelper.ShowMessage(
                    "Code (a decimal number) and name are both required: without a code the message cannot be recognized.",
                    "Create event");
                return;
            }

            var row = new EventRow
            {
                Import = true,
                Code = EventCodeHelper.Normalize(s.NewCode),
                DefineName = null,
                StructName = s.StructName,
                EventName = s.NewName.Trim(),
                Origin = CodeLinkOrigin.Manual,
                IsManual = true,
                MergeStatus = EventRowStatus.New,
                SizeByPack = new Dictionary<int, int>(s.Row.SizeByPack ?? new Dictionary<int, int>())
            };
            row.TypeName = EventTypeNaming.GetTypeName(row);
            _model.Events.Add(row);
            EventRowEntity entity = CreateEntity(row);
            Rows.Add(entity);
            s.NewCode = null;
            s.NewName = null;
            s.Ignored = false;
            Recompute();
            SelectedRow = entity;
        }

        private void ClearFiltersCommandExecute(object obj)
        {
            _filterText = null;
            _selectedStatusFilter = StatusFilters.FirstOrDefault();
            _selectedOriginFilter = OriginFilters.FirstOrDefault();
            _onlyProblems = false;
            NotifyPropertyChanged(nameof(FilterText));
            NotifyPropertyChanged(nameof(SelectedStatusFilter));
            NotifyPropertyChanged(nameof(SelectedOriginFilter));
            NotifyPropertyChanged(nameof(OnlyProblems));
            RefreshViews();
        }

        private void UpdateReassignTargets()
        {
            ReassignTargets.Clear();
            SelectedReassignTarget = null;
            if (SelectedRow != null && SelectedRow.IsReassignable && _model != null)
            {
                var targets = new HashSet<EventRow>(OrphanReassigner.GetTargets(_model.Events, _analysis));
                foreach (EventRowEntity entity in Rows.Where(r => targets.Contains(r.Row))
                             .OrderBy(r => r.DefineName, StringComparer.OrdinalIgnoreCase))
                    ReassignTargets.Add(entity);
            }
            NotifyPropertyChanged(nameof(CanReassignSelected));
        }
        #endregion

        #region Filters
        private void RefreshViews()
        {
            RefreshView(RowsView);
            RefreshView(UnassignedView);
        }

        /// <summary>
        /// Refreshes a view, first committing the grid cell being edited: WPF refuses Refresh during an
        /// AddNew or EditItem transaction (for example a command clicked while a cell is still in edit mode).
        /// </summary>
        private static void RefreshView(ICollectionView view)
        {
            if (view == null)
                return;
            if (view is IEditableCollectionView editable)
            {
                if (editable.IsAddingNew)
                    editable.CommitNew();
                if (editable.IsEditingItem)
                    editable.CommitEdit();
            }
            view.Refresh();
        }

        private bool FilterRow(object item)
        {
            if (!(item is EventRowEntity row))
                return false;
            if (_selectedStatusFilter?.Value is EventRowStatus status && row.Status != status)
                return false;
            if (_selectedOriginFilter?.Value is CodeLinkOrigin origin && row.Row.Origin != origin)
                return false;
            if (_onlyProblems && !row.HasInconsistencies && !row.HasWarnings && !row.IsReassignable)
                return false;
            return Matches(row.Code) || Matches(row.DefineName) || Matches(row.Row.StructName) ||
                   Matches(row.EventName) || string.IsNullOrWhiteSpace(_filterText);
        }

        private bool FilterUnassigned(object item)
        {
            if (!(item is UnassignedStructEntity s) || s.IsAssigned)
                return false;
            return string.IsNullOrWhiteSpace(_filterText) || Matches(s.StructName);
        }

        private bool Matches(string value)
        {
            return !string.IsNullOrWhiteSpace(_filterText) && value != null &&
                   value.IndexOf(_filterText.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        }
        #endregion
    }
}
