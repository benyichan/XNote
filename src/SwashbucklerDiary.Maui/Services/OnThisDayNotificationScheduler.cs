using Android.App;
using Android.Content;
using SwashbucklerDiary.Rcl.Services;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Maui.Services
{
    /// <summary>
    /// 某年今日每日提醒的调度与通知发送（Android AlarmManager + 本地通知）
    /// </summary>
    public static class OnThisDayNotificationScheduler
    {
        public const string ChannelId = "xnote_onthisday";

        private const int RequestCode = 42001;
        private const int NotifyId = 42002;
        private const int ReminderHour = 9;
        private const int ReminderMinute = 0;

        // 通知标题/正文/频道名走 app 当前语言；i18n 服务不可用（极早期启动）时退回英文 key
        private static string Localize(string key, params object[] args)
        {
            var i18n = IPlatformApplication.Current?.Services?.GetService<II18nService>();
            return i18n is null ? key : i18n.T(key, args);
        }

        public static void EnsureChannel(Context context)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                var channel = new NotificationChannel(ChannelId, Localize("On this day"), NotificationImportance.Default);
                channel.Description = Localize("On this day reminder");
                var manager = (NotificationManager)context.GetSystemService(Context.NotificationService)!;
                manager.CreateNotificationChannel(channel);
            }
        }

        /// <summary>
        /// 按设置安排（enabled=false 时取消）次日 09:00 的检查闹钟
        /// </summary>
        public static void EnsureScheduled(Context context, bool enabled)
        {
            var alarmManager = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
            var pi = CreatePendingIntent(context);

            if (!enabled)
            {
                alarmManager.Cancel(pi);
                return;
            }

            // 当天 09:00 未到则排今天，否则排明天；避免每天 9 点前打开 App 时把当天闹钟顶到明天
            var now = DateTime.Now;
            var todayTrigger = DateTime.Today.AddHours(ReminderHour).AddMinutes(ReminderMinute);
            var trigger = now < todayTrigger ? todayTrigger : todayTrigger.AddDays(1);
            var offset = TimeZoneInfo.Local.GetUtcOffset(trigger);
            var triggerMillis = new DateTimeOffset(trigger, offset).ToUnixTimeMilliseconds();

            // 精确闹钟优先：国产 ROM 的宽窗口更容易被系统合并或跳过
            if (OperatingSystem.IsAndroidVersionAtLeast(31) && !alarmManager.CanScheduleExactAlarms())
            {
                alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerMillis, pi);
            }
            else if (OperatingSystem.IsAndroidVersionAtLeast(23))
            {
                alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerMillis, pi);
            }
            else
            {
                alarmManager.SetExact(AlarmType.RtcWakeup, triggerMillis, pi);
            }
        }

        private static PendingIntent CreatePendingIntent(Context context)
        {
            var intent = new Intent(context, typeof(Platforms.Android.OnThisDayBroadcastReceiver));
            var flags = OperatingSystem.IsAndroidVersionAtLeast(31)
                ? PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
                : PendingIntentFlags.UpdateCurrent;
            return PendingIntent.GetBroadcast(context, RequestCode, intent, flags);
        }

        /// <summary>
        /// 读取设置判断提醒是否开启；服务不可用时返回 false，避免在关闭状态下仍被排期
        /// </summary>
        public static bool IsEnabled()
        {
            var settingService = IPlatformApplication.Current?.Services?.GetService<ISettingService>();
            return settingService?.Get(s => s.OnThisDayNotificationEnabled) ?? false;
        }

        /// <summary>
        /// 闹钟触发入口：检查并推送，随后按"当前设置"顺延下一次闹钟（关闭时取消，不再无条件重排）
        /// </summary>
        public static async Task HandleAlarmAsync(Context context)
        {
            try
            {
                await CheckAndNotifyAsync(context).ConfigureAwait(false);
            }
            finally
            {
                EnsureScheduled(context, IsEnabled());
            }
        }

        /// <summary>
        /// 检查今天是否有往年日记并推送；同一天只推一次（OnThisDayLastNotifyDate 去重）。
        /// 除闹钟外，App 启动时也会调用以兜底被 ROM 冻结吞掉的广播。
        /// 全异步实现：广播接收器主线程不再 .Result/.Wait() 阻塞
        /// </summary>
        public static async Task CheckAndNotifyAsync(Context context)
        {
            try
            {
                var services = IPlatformApplication.Current?.Services;
                var settingService = services?.GetService<ISettingService>();
                var diaryService = services?.GetService<IDiaryService>();
                if (settingService is null || diaryService is null) return;

                if (!settingService.Get(s => s.OnThisDayNotificationEnabled)) return;

                var today = DateTime.Now;
                var todayKey = today.ToString("yyyy-MM-dd");
                if (settingService.Get(s => s.OnThisDayLastNotifyDate) == todayKey) return;

                var diaries = await diaryService.QueryDiariesAsync(
                    it => it.CreateTime.Month == today.Month
                       && it.CreateTime.Day == today.Day
                       && it.CreateTime.Year < today.Year).ConfigureAwait(false);

                if (diaries.Count == 0) return;

                var years = diaries.Select(it => it.CreateTime.Year).Distinct().OrderBy(it => it).ToList();
                var parts = years.Select(y => Localize("{0} years ago", today.Year - y));
                var text = $"{string.Join(", ", parts)} · {Localize("{0} diaries", diaries.Count)}";
                Notify(context, text);

                await settingService.SetAsync(s => s.OnThisDayLastNotifyDate, todayKey).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // 静默失败，不打断用户
            }
        }

        private static void Notify(Context context, string text)
        {
            EnsureChannel(context);

            var intent = new Intent(Intent.ActionView,
                global::Android.Net.Uri.Parse($"{SchemeConstants.XNote}://onThisDay"));
            intent.SetPackage(context.PackageName);
            var flags = OperatingSystem.IsAndroidVersionAtLeast(31)
                ? PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
                : PendingIntentFlags.UpdateCurrent;
            var contentIntent = PendingIntent.GetActivity(context, NotifyId, intent, flags);

            var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
                ? new Notification.Builder(context, ChannelId)
                : new Notification.Builder(context);

            builder.SetAutoCancel(true)
                   .SetContentTitle(Localize("On this day"))
                   .SetContentText(text)
                   .SetSmallIcon(Resource.Mipmap.appicon)
                   .SetContentIntent(contentIntent);

            var manager = (NotificationManager)context.GetSystemService(Context.NotificationService)!;
            manager.Notify(NotifyId, builder.Build());
        }
    }
}
