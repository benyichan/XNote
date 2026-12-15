using Android.App;
using Android.Content;
using SwashbucklerDiary.Maui.Services;

namespace SwashbucklerDiary.Maui.Platforms.Android
{
    /// <summary>
    /// 某年今日提醒接收器：闹钟触发时检查往年今天日记并发通知；开机完成时重排次日闹钟
    /// </summary>
    [BroadcastReceiver(Enabled = true, Exported = false)]
    [IntentFilter([Intent.ActionBootCompleted])]
    public class OnThisDayBroadcastReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context is null) return;

            if (intent?.Action == Intent.ActionBootCompleted)
            {
                // 开机后闹钟已丢失，仅按当前设置重排（不立即推送，避免重启即打扰）
                OnThisDayNotificationScheduler.EnsureScheduled(context, OnThisDayNotificationScheduler.IsEnabled());
                return;
            }

            _ = OnThisDayNotificationScheduler.HandleAlarmAsync(context);
        }
    }
}
