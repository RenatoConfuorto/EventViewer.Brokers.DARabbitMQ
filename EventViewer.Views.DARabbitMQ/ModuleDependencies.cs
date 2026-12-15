using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DARabbitMQ.Common.Constants;
using EventViewer.Views.DARabbitMQ.ViewModels;

using WPF_Core.Dependency;
using WPF_Core.Interfaces.ViewModels;

namespace EventViewer.Views.DARabbitMQ
{
    public class ModuleDependencies : DependencyInjectionBase
    {
        public override void InjectDependencies()
        {
            AddDependency<IPopupViewModelBase, MessagesConfigurationViewModel>(DARabbitMQViewNames.MessagesConfigurationView);
            AddDependency<IPopupViewModelBase, LoadMessagesViewModel>(DARabbitMQViewNames.LoadMessagesView);
        }
    }
}
