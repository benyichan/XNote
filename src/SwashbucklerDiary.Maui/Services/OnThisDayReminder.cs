using Android.Content;
using Microsoft.Maui.ApplicationModel;
using SwashbucklerDiary.Rcl.Services;

namespace SwashbucklerDiary.Maui.Services
{
    /// <summary>
    /// 某年今日每日提醒（Android 实现）
    /// </summary>
    public class OnThisDayReminder : IOnThisDayReminder
    {
        public async Task<bool> RequestPermissionAsync()
        {
            try
            {
                if (OperatingSystem.IsAndroidVersionAtLeast(33))
                {
                    var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
                    if (status != PermissionStatus.Granted)
                    {
                        status = await Permissions.RequestAsync<Permissions.PostNotifications>();
                    }

                    return status == PermissionStatus.Granted;
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public void EnsureScheduled()
        {
            var context = Platform.CurrentActivity ?? Android.App.Application.Context;
            var settingService = IPlatformApplication.Current?.Services?.GetService<Rcl.Services.ISettingService>();
            var enabled = settingService?.Get(s => s.OnThisDayNotificationEnabled) ?? true;
            OnThisDayNotificationScheduler.EnsureScheduled(context, enabled);
        }

        public void CheckAndNotifyNow()
        {
            // 后台线程执行：避免在 Blazor 渲染上下文里等待数据库查询导致卡顿
            Task.Run(async () =>
            {
                var context = Android.App.Application.Context;
                await OnThisDayNotificationScheduler.CheckAndNotifyAsync(context).ConfigureAwait(false);
            });
        }

        public void Cancel()
        {
            var context = Platform.CurrentActivity ?? Android.App.Application.Context;
            OnThisDayNotificationScheduler.EnsureScheduled(context, false);
        }
    }
}
