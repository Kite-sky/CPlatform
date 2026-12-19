using PropertyChanged;

namespace Platform.Client.ViewModels.UserControls
{
    [AddINotifyPropertyChangedInterface]
    public class DashboardViewModel : BindableBase
    {
        public string Title { get; set; } = "首页管理123";
        public DelegateCommand x { get; set; }

        public DashboardViewModel()
        {
            x = new DelegateCommand(test);
        }

        private void test()
        {
            throw new NotImplementedException();
        }
    }
}