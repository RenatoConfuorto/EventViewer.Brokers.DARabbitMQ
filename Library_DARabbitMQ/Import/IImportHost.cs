using System;

namespace Library_DARabbitMQ.Import
{
    /// <summary>
    /// User interface services used by <see cref="DefinitionImportWorkflow"/>. The application implementation
    /// (<see cref="ApplicationImportHost"/>) opens the popups of the views module by name and shows the wait window;
    /// a test can substitute it to drive the workflow without WPF.
    /// </summary>
    public interface IImportHost
    {
        /// <summary>
        /// Opens a modal popup of the views module and returns its result (null when cancelled).
        /// </summary>
        object OpenPopup(string viewName, object parameters);

        /// <summary>
        /// Runs a long operation showing a wait window; returns default(T) when the operation throws (the error has
        /// already been shown).
        /// </summary>
        T RunWithWait<T>(string title, string text, Func<T> operation);

        /// <summary>
        /// Shows an information message.
        /// </summary>
        void ShowMessage(string message, string title);

        /// <summary>
        /// Asks a yes/no question.
        /// </summary>
        bool AskConfirmation(string message, string title);
    }
}
