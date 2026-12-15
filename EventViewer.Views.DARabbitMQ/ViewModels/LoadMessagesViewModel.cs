using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

using DARabbitMQ.Common.Constants;

using EventViewer.Contract.Constants;
using EventViewer.Contract.Helpers;
using EventViewer.Contract.Models;
using EventViewer.Views.DARabbitMQ.Decoders;
using EventViewer.Views.DARabbitMQ.Entities;
using EventViewer.Views.DARabbitMQ.Helpers;
using EventViewer.Views.DARabbitMQ.ViewsMvvm;

using WPF_Core.Attributes;
using WPF_Core.Commands;
using WPF_Core.ViewModels;

namespace EventViewer.Views.DARabbitMQ.ViewModels
{
    /// <summary>
    /// Loads recorded messages from files, to be replayed by the simulation.
    /// The file format is handled by a <see cref="DecoderBase"/>: see <see cref="DARabbitMQDecoder"/>.
    /// </summary>
    [WindowChromeMode(WPF_Core.Constants.Cnst.WindowChromeMode.Tool)]
    [ViewRef(typeof(LoadMessagesView))]
    public class LoadMessagesViewModel : PopupViewModelBase
    {
        #region Private Fields
        private string _area;

        /// <summary>
        /// Decoded messages, ordered by reception time as the simulation expects them.
        /// </summary>
        private readonly SortedList<long, MessageBuffer> _decodedMessages = new SortedList<long, MessageBuffer>();

        private string _selectedFile;
        private bool _isDecoding;
        private int _decodedMessagesCount;
        private bool _isProgressVisible;
        private int _progressValue;
        private int _progressMaximum;
        #endregion

        #region Public Properties
        public ObservableCollection<string> Files { get; } = new ObservableCollection<string>();

        public ObservableCollection<IMessageConfiguration> Messages { get; } = new ObservableCollection<IMessageConfiguration>();

        public string SelectedFile
        {
            get => _selectedFile;
            set
            {
                SetProperty(ref _selectedFile, value);
                SetCommandExecutionStatus();
            }
        }

        public int DecodedMessagesCount
        {
            get => _decodedMessagesCount;
            private set => SetProperty(ref _decodedMessagesCount, value);
        }

        public bool IsProgressVisible
        {
            get => _isProgressVisible;
            private set => SetProperty(ref _isProgressVisible, value);
        }

        public int ProgressValue
        {
            get => _progressValue;
            private set => SetProperty(ref _progressValue, value);
        }

        public int ProgressMaximum
        {
            get => _progressMaximum;
            private set => SetProperty(ref _progressMaximum, value);
        }
        #endregion

        #region Commands
        public RelayCommand SelectFilesCommand { get; private set; }
        public RelayCommand DecodeCommand { get; private set; }
        public RelayCommand DeleteFileCommand { get; private set; }
        public RelayCommand CleanListCommand { get; private set; }
        public RelayCommand SelectAllCommand { get; private set; }
        public RelayCommand RemoveAllCommand { get; private set; }
        public RelayCommand ResetInitialCommand { get; private set; }
        #endregion

        #region Constructor
        public LoadMessagesViewModel(object param = null)
            : base(DARabbitMQViewNames.LoadMessagesView, param)
        {
        }
        #endregion

        #region Override Methods
        protected override string GetPopupTitle() => "Load Messages";

        protected override void GetViewParameter()
        {
            base.GetViewParameter();

            if (ViewParam is Dictionary<string, object> dict
                && dict.TryGetValue(DARabbitMQPopupCnst.AREA_PARAM, out object areaObj)
                && areaObj is string area)
                _area = area;
        }

        protected override void InitCommands()
        {
            base.InitCommands();

            SelectFilesCommand = new RelayCommand(SelectFilesCommandExecute, NotDecodingCanExecute);
            DecodeCommand = new RelayCommand(DecodeCommandExecute, NotDecodingCanExecute);
            DeleteFileCommand = new RelayCommand(DeleteFileCommandExecute, DeleteFileCommandCanExecute);
            CleanListCommand = new RelayCommand(CleanListCommandExecute, NotDecodingCanExecute);
            SelectAllCommand = new RelayCommand(SelectAllCommandExecute);
            RemoveAllCommand = new RelayCommand(RemoveAllCommandExecute);
            ResetInitialCommand = new RelayCommand(ResetInitialCommandExecute);
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            LoadMessages();
        }

        protected override void SetCommandExecutionStatus()
        {
            base.SetCommandExecutionStatus();

            SelectFilesCommand?.RaiseCanExecuteChanged();
            DecodeCommand?.RaiseCanExecuteChanged();
            DeleteFileCommand?.RaiseCanExecuteChanged();
            CleanListCommand?.RaiseCanExecuteChanged();
        }

        protected override object GetPopReturnData() => _decodedMessages.Values.ToList();
        #endregion

        #region Messages selection
        private void LoadMessages()
        {
            Messages.Clear();

            foreach (DARabbitMQMessageConfiguration configuration in MessagesConfigurationLoader.Load(_area))
                Messages.Add(configuration);
        }

        private void SelectAllCommandExecute(object obj)
        {
            foreach (IMessageConfiguration message in Messages)
                message.IsEnabled = true;
        }

        private void RemoveAllCommandExecute(object obj)
        {
            foreach (IMessageConfiguration message in Messages)
                message.IsEnabled = false;
        }

        private void ResetInitialCommandExecute(object obj) => LoadMessages();
        #endregion

        #region Files management
        private void SelectFilesCommandExecute(object obj)
        {
            try
            {
                Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog()
                {
                    Multiselect = true,
                    // TODO: restrict the filter to the file formats the decoder understands.
                    Filter = "All Files (*.*)|*.*",
                    FilterIndex = 1
                };

                if (dialog.ShowDialog() != true)
                    return;

                foreach (string file in dialog.FileNames)
                    AddFile(file);
            }
            catch (Exception ex)
            {
                MessageViewHelper.ShowException(ex);
            }
        }

        private void AddFile(string file)
        {
            if (Files.Contains(file))
            {
                MessageViewHelper.ShowMessage($"File is already present in the list:\n{file}", "File already present");
                return;
            }

            Files.Add(file);
        }

        private void DeleteFileCommandExecute(object obj)
        {
            Files.Remove(SelectedFile);
            SelectedFile = null;
        }

        private bool DeleteFileCommandCanExecute(object obj) => !_isDecoding && SelectedFile != null;

        private void CleanListCommandExecute(object obj)
        {
            Files.Clear();
            SelectedFile = null;
        }

        private bool NotDecodingCanExecute(object obj) => !_isDecoding;
        #endregion

        #region Decoding
        private void DecodeCommandExecute(object obj)
        {
            if (Files.Count == 0)
            {
                MessageViewHelper.ShowMessage("Select a file to decode", "File missing");
                return;
            }

            List<string> files = Files.ToList();
            List<IMessageConfiguration> messages = Messages.ToList();

            SetDecodingStatus(true);

            Task.Run(() => Decode(files, messages));
        }

        /// <summary>
        /// Runs the decoding out of the UI thread and fills the decoded messages buffer.
        /// </summary>
        private void Decode(List<string> files, List<IMessageConfiguration> messages)
        {
            const string operation = "Decode Files";

            try
            {
                // TODO: when the broker has several file formats, choose the decoder here.
                DecoderBase decoder = new DARabbitMQDecoder(messages);

                decoder.ProgressInitialized += Decoder_ProgressInitialized;
                decoder.ProgressChanged += Decoder_ProgressChanged;

                try
                {
                    _decodedMessages.Clear();

                    foreach (MessageBuffer message in decoder.Decode(files))
                        AddDecodedMessage(message);
                }
                finally
                {
                    decoder.ProgressInitialized -= Decoder_ProgressInitialized;
                    decoder.ProgressChanged -= Decoder_ProgressChanged;
                }

                DecodedMessagesCount = _decodedMessages.Count;

                List<string> warnings = decoder.Warnings.ToList();
                if (warnings.Count > 0)
                    MessageViewHelper.ShowMessage($"Operation completed with warnings:\n{String.Join("\n", warnings)}", operation);
                else
                    MessageViewHelper.ShowMessage("Operation Completed", operation);
            }
            catch (Exception ex)
            {
                MessageViewHelper.ShowException(ex);
            }
            finally
            {
                IsProgressVisible = false;
                SetDecodingStatus(false);
            }
        }

        /// <summary>
        /// Adds a decoded message to the buffer, keeping it ordered by reception time. Messages
        /// received within the same tick are kept by shifting the key, so none of them is lost.
        /// </summary>
        private void AddDecodedMessage(MessageBuffer message)
        {
            while (_decodedMessages.Count >= LibraryCnst.MAX_MESSAGES)
                _decodedMessages.RemoveAt(0);

            long ticks = message.Header.ReceivedDate.Ticks;
            while (_decodedMessages.ContainsKey(ticks))
                ticks++;

            _decodedMessages.Add(ticks, message);
        }

        private void Decoder_ProgressInitialized(object sender, int maximum)
        {
            ProgressMaximum = maximum;
            ProgressValue = 0;
            IsProgressVisible = true;
        }

        private void Decoder_ProgressChanged(object sender, int value) => ProgressValue = value;

        private void SetDecodingStatus(bool isDecoding)
        {
            _isDecoding = isDecoding;
            SetCommandExecutionStatus();
        }
        #endregion
    }
}
