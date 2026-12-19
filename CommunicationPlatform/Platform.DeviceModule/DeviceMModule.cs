using Platform.DeviceModule.Views.UserControls;

namespace Platform.DeviceModule
{
    public class DeviceMModule : IModule
    {
        public void OnInitialized(IContainerProvider containerProvider)
        {
        }

        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
            containerRegistry.RegisterForNavigation<UserControl1>();
        }
    }
}