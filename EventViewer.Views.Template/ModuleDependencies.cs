using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Template.Common.Constants;
using EventViewer.Views.Template.ViewModels;

using WPF_Core.Dependency;
using WPF_Core.Interfaces.ViewModels;

namespace EventViewer.Views.Template
{
    public class ModuleDependencies : DependencyInjectionBase
    {
        public override void InjectDependencies()
        {
            AddDependency<IPopupViewModelBase, MessagesConfigurationViewModel>(TemplateViewNames.MessagesConfigurationView);
            AddDependency<IPopupViewModelBase, LoadMessagesViewModel>(TemplateViewNames.LoadMessagesView);
        }
    }
}
