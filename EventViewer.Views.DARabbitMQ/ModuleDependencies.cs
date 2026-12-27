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
            // Import popups (design document §8), opened by the broker library through ViewHelper.OpenPopupDialog.
            AddDependency<IPopupViewModelBase, ImportDefinitionsViewModel>(DARabbitMQViewNames.ImportDefinitionsView);
            AddDependency<IPopupViewModelBase, MissingDefinitionsViewModel>(DARabbitMQViewNames.MissingDefinitionsView);
            AddDependency<IPopupViewModelBase, EventAssignmentViewModel>(DARabbitMQViewNames.EventAssignmentView);
        }
    }
}
