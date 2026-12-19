using Platform.Client.Models.Query;
using Platform.Model.Model;
using Platform.Shared.Extension;
using Platform.Shared.Util;
using PropertyChanged;
using System.Collections.ObjectModel;
using System.Linq.Expressions;

namespace Platform.Model.Query
{
    [AddINotifyPropertyChangedInterface]
    internal class DeviceQuery : BindableBase, IQuery<Device>
    {
        public DateTime? StartTime { get; set; } = DateTime.Now.Date.AddDays(-7);

        public DateTime? EndTime { get; set; } = DateTime.Now.Date;

        public string? Name { get; set; }

        public DeviceTypes? DeviceType { get; set; }

        public ProtocolTypes? ProtocolType { get; set; }

        public ObservableCollection<EnumItem> DeviceItems
        {
            get;
        } = EnumHelper.GetEnumItems<DeviceTypes>().ToObservableCollection();

        public ObservableCollection<EnumItem> ProtocolItems
        {
            get;
        } = EnumHelper.GetEnumItems<ProtocolTypes>().ToObservableCollection();

        public Expression<Func<Device, bool>> ToExpression()
        {
            return this.CreateBuilder<Device>().AddContains(nameof(Name), Name)
                .AddEqual(nameof(DeviceType), DeviceType)
                .AddEqual(nameof(ProtocolType), ProtocolType)
                .AddGreaterThanOrEqual(nameof(StartTime), StartTime, "CreateTime")
                .Build();
        }
    }
}