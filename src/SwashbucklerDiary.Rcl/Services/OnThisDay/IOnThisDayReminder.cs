using System.Threading.Tasks;

namespace SwashbucklerDiary.Rcl.Services
{
    /// <summary>
    /// 某年今日每日提醒（平台实现：Android 用 AlarmManager + 本地通知；不支持的平台为空实现）
    /// </summary>
    public interface IOnThisDayReminder
    {
        /// <summary>
        /// 请求通知权限（Android 13+ POST_NOTIFICATIONS 运行时权限；其他平台返回 true）
        /// </summary>
        Task<bool> RequestPermissionAsync();

        /// <summary>
        /// 根据设置安排或取消每日「某年今日」检查
        /// </summary>
        void EnsureScheduled();

        /// <summary>
        /// 立即检查今天是否有往年日记并补推（当日未推过才推）。
        /// 用途：部分国产 ROM 会冻结后台进程导致闹钟广播被系统跳过，App 启动时补一次。
        /// </summary>
        void CheckAndNotifyNow();

        /// <summary>
        /// 取消每日检查
        /// </summary>
        void Cancel();
    }
}
