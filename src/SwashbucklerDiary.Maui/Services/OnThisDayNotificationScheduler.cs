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
        public const string ChannelName = "某年今日";

        private const int RequestCode = 42001;
        private const int NotifyId = 42002;
        private const int ReminderHour = 9;
        private const int ReminderMinute = 0;

        public static void EnsureChannel(Context context)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Default);
                channel.Description = "往年今天的日记提醒";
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

            var trigger = DateTime.Today.AddDays(1).AddHours(ReminderHour).AddMinutes(ReminderMinute);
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
        /// 闹钟触发入口：检查并推送，随后顺延次日闹钟
        /// </summary>
        public static void HandleAlarm(Context context)
        {
            try
            {
                CheckAndNotify(context);
            }
            finally
            {
                EnsureScheduled(context, true);
            }
        }

        /// <summary>
        /// 检查今天是否有往年日记并推送；同一天只推一次（OnThisDayLastNotifyDate 去重）。
        /// 除闹钟外，App 启动时也会调用以兜底被 ROM 冻结吞掉的广播。
        /// </summary>
        public static void CheckAndNotify(Context context)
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

                var diaries = diaryService.QueryDiariesAsync(
                    it => it.CreateTime.Month == today.Month
                       && it.CreateTime.Day == today.Day
                       && it.CreateTime.Year < today.Year).Result;

                if (diaries.Count == 0) return;

                var years = diaries.Select(it => it.CreateTime.Year).Distinct().OrderBy(it => it).ToList();
                var text = string.Join("、", years.Select(y => $"{today.Year - y} 年前")) + $"，共 {diaries.Count} 篇日记";
                Notify(context, text);

                settingService.SetAsync(s => s.OnThisDayLastNotifyDate, todayKey).Wait();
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
                   .SetContentTitle("某年今日")
                   .SetContentText(text)
                   .SetSmallIcon(Resource.Mipmap.appicon)
                   .SetContentIntent(contentIntent);

            var manager = (NotificationManager)context.GetSystemService(Context.NotificationService)!;
            manager.Notify(NotifyId, builder.Build());
        }
    }
}
