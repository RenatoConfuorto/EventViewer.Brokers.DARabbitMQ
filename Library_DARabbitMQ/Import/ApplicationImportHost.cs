using System;

using EventViewer.Contract.Helpers;

namespace Library_DARabbitMQ.Import
{
    /// <summary>
    /// <see cref="IImportHost"/> of the application: popups through <see cref="ViewHelper.OpenPopupDialog"/> (the
    /// broker library never shows WPF dialogs itself), wait window through <see cref="Utils.RunOperationWithWait{T}"/>.
    /// </summary>
    public class ApplicationImportHost : IImportHost
    {
        public object OpenPopup(string viewName, object parameters)
        {
            return ViewHelper.OpenPopupDialog(viewName, parameters);
        }

        public T RunWithWait<T>(string title, string text, Func<T> operation)
        {
            return Utils.RunOperationWithWait<T>(title, text, operation);
        }

        public void ShowMessage(string message, string title)
        {
            MessageViewHelper.ShowMessage(message, title);
        }

        public bool AskConfirmation(string message, string title)
        {
            return MessageViewHelper.AskConfirmation(message, title);
        }
    }
}
