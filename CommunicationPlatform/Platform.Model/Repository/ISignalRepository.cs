using Platform.Model.Model;

namespace Platform.Model.Repository
{
    /// <summary>
    /// 设备信号仓储：在通用仓储之上补一个按主键批量删除（删除是立即提交的）。
    /// </summary>
    public interface ISignalRepository : IRepositoryBase<DeviceSignal>
    {
        Task<int> DeleteByIdsAsync(IEnumerable<Guid> ids);
    }
}
