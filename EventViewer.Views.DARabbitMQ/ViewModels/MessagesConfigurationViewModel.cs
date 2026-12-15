using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

using DARabbitMQ.Common.Constants;

using EventViewer.Contract.Helpers;
using EventViewer.Contract.Models;
using EventViewer.Views.DARabbitMQ.Entities;
using EventViewer.Views.DARabbitMQ.Helpers;
using EventViewer.Views.DARabbitMQ.ViewsMvvm;

using WPF_Core.Attributes;
using WPF_Core.ViewModels;

namespace EventViewer.Views.DARabbitMQ.ViewModels
{
    /// <summary>
    /// Lets the user choose which DARabbitMQ messages are subscribed for an area.
    /// The list is always built from the message definitions of the area; the enabled state comes
    /// from the configuration passed by the caller or, when none is passed, from the database.
    /// </summary>
    [WindowChromeMode(WPF_Core.Constants.Cnst.WindowChromeMode.Tool)]
    [ViewRef(typeof(MessagesConfigurationView))]
    public class MessagesConfigurationViewModel : PopupViewModelBase
    {
        #region Private Fields
        private string _area;
        private bool _saveConfiguration;
        private List<IMessageConfiguration> _providedMessages;

        /// <summary>
        /// Guards the revert of <see cref="IMessageConfiguration.IsEnabled"/> done when the limit is
        /// reached, which raises the change notification a second time.
        /// </summary>
        private bool _updatingEnabledState;

        private string _enabledMessagesDescription;
        #endregion

        #region Public Properties
        public ObservableCollection<IMessageConfiguration> Messages { get; } = new ObservableCollection<IMessageConfiguration>();

        public string EnabledMessagesDescription
        {
            get => _enabledMessagesDescription;
            private set => SetProperty(ref _enabledMessagesDescription, value);
        }
        #endregion

        #region Constructor
        public MessagesConfigurationViewModel(object param = null)
            : base(DARabbitMQViewNames.MessagesConfigurationView, param)
        {
        }
        #endregion

        #region Override Methods
        protected override string GetPopupTitle() => "Messages Configuration";

        protected override void GetViewParameter()
        {
            base.GetViewParameter();

            if (!(ViewParam is Dictionary<string, object> dict))
                return;

            if (dict.TryGetValue(DARabbitMQPopupCnst.AREA_PARAM, out object areaObj) && areaObj is string area)
                _area = area;

            if (dict.TryGetValue(DARabbitMQPopupCnst.SAVE_CONFIGURATION_PARAM, out object saveObj) && saveObj is bool save)
                _saveConfiguration = save;

            if (dict.TryGetValue(DARabbitMQPopupCnst.MESSAGES_PARAM, out object messagesObj)
                && messagesObj is IEnumerable<IMessageConfiguration> messages)
                _providedMessages = messages.Where(m => m != null).ToList();
        }

        protected override void OnInitialized()
        {
            // The base constructor consumes the view parameters, so the configuration can be built
            // only after it has run.
            base.OnInitialized();

            LoadMessages();
        }

        /// <summary>
        /// Returns the chosen configuration and, when the caller asked for it, stores it.
        /// <c>PopupViewModelBase.OkCommandExecute</c> is not overridable, but it is the only caller
        /// of this method and it sets <c>IsOperationConfirmed</c> before calling it: a cancelled
        /// popup never gets here, so nothing can be stored by mistake.
        /// </summary>
        protected override object GetPopReturnData()
        {
            if (_saveConfiguration && IsOperationConfirmed)
                SaveMessages();

            return Messages.ToList();
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Builds the configuration list from the message definitions of the area, applying the
        /// enabled state of the configuration provided by the caller or of the stored one.
        /// Messages that are no longer declared by the definitions are dropped, as the legacy view
        /// did.
        /// </summary>
        private void LoadMessages()
        {
            foreach (DARabbitMQMessageConfiguration configuration in MessagesConfigurationLoader.Load(_area))
            {
                if (_providedMessages != null)
                    configuration.IsEnabled = _providedMessages.Any(m => m.MessageName == configuration.MessageName && m.IsEnabled);

                configuration.PropertyChanged += OnMessageConfigurationChanged;
                Messages.Add(configuration);
            }

            UpdateEnabledMessagesDescription();
        }

        private void SaveMessages()
        {
            DARabbitMQDbManager.Instance.SaveMessageConfigurations(_area, Messages.OfType<DARabbitMQMessageConfiguration>());
        }

        /// <summary>
        /// Enforces the maximum number of subscribable messages: enabling a message over the limit
        /// is refused and reverted, as the legacy view did.
        /// </summary>
        private void OnMessageConfigurationChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_updatingEnabledState || e.PropertyName != nameof(IMessageConfiguration.IsEnabled))
                return;

            if (sender is IMessageConfiguration configuration
                && configuration.IsEnabled
                && GetEnabledMessagesCount() > DARabbitMQCnst.MAX_SUBSCRIBES)
            {
                _updatingEnabledState = true;
                try
                {
                    configuration.IsEnabled = false;
                    MessageViewHelper.ShowMessage("Cannot enable this message, max allowed message limit reached");
                }
                finally
                {
                    _updatingEnabledState = false;
                }
            }

            UpdateEnabledMessagesDescription();
        }

        /// <summary>
        /// Number of subscriptions the enabled messages take, including the ones DARabbitMQ reserves for
        /// itself.
        /// </summary>
        private int GetEnabledMessagesCount()
            => DARabbitMQCnst.RESERVED_SUBSCRIBES + Messages.Count(m => m.IsEnabled);

        private void UpdateEnabledMessagesDescription()
            => EnabledMessagesDescription = $"Subscribed messages: {GetEnabledMessagesCount()} / {DARabbitMQCnst.MAX_SUBSCRIBES}";
        #endregion
    }
}
