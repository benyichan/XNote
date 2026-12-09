using System.Threading.Tasks;

namespace SwashbucklerDiary.Rcl.Services
{
    /// <summary>
    /// 非移动平台的空实现（WebAssembly / Server / Gtk 无本地通知能力）
    /// </summary>
    public class NullOnThisDayReminder : IOnThisDayReminder
    {
        public Task<bool> RequestPermissionAsync() => Task.FromResult(false);

        public void EnsureScheduled()
        {
        }

        public void CheckAndNotifyNow()
        {
        }

        public void Cancel()
        {
        }
    }
}
