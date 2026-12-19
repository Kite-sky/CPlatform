using PropertyChanged;
using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.DeviceModule.ViewModels.UserControls
{
    [AddINotifyPropertyChangedInterface]
    public class UserControl1ViewModel : BindableBase
    {
        public string Title { get; set; } = "UserControl1ViewModel";
    }
}