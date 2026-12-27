using System.Collections.Generic;
using System.Linq;

namespace EventViewer.Views.DARabbitMQ.Helpers
{
    /// <summary>
    /// File and folder pickers of the import popups. They live in the views module: the broker library never shows
    /// WPF dialogs.
    /// </summary>
    public static class FileDialogHelper
    {
        /// <summary>
        /// Filter of the source files read by the parser.
        /// </summary>
        public const string SourceFilesFilter =
            "C/C++ sources and projects (*.h;*.hpp;*.cpp;*.vcxproj)|*.h;*.hpp;*.cpp;*.vcxproj|All files (*.*)|*.*";

        /// <summary>
        /// Asks for one or more files; empty when cancelled.
        /// </summary>
        public static List<string> PickFiles(string filter, string title)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Multiselect = true,
                Filter = filter,
                FilterIndex = 1,
                Title = title
            };
            return dialog.ShowDialog() == true ? dialog.FileNames.ToList() : new List<string>();
        }

        /// <summary>
        /// Asks for a folder; null when cancelled.
        /// </summary>
        public static string PickFolder(string description)
        {
            using (var dialog = new System.Windows.Forms.FolderBrowserDialog { Description = description })
            {
                return dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK ? dialog.SelectedPath : null;
            }
        }
    }
}
