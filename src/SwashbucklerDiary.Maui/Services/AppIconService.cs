using SwashbucklerDiary.Rcl.Models;
using SwashbucklerDiary.Rcl.Services;
#if ANDROID
using Android.Content;
using Android.Content.PM;
#endif

namespace SwashbucklerDiary.Maui.Services
{
    /// <summary>
    /// 桌面图标样式：Android 通过启用/禁用 AndroidManifest 中的 activity-alias 切换启动图标，
    /// 选择结果保存在 Preferences，并在应用启动时与原生组件状态对齐。
    /// </summary>
    public class AppIconService : IAppIconService
    {
        private const string PreferenceKey = "AppIconStyle";

        public bool IsSupported
        {
            get
            {
#if ANDROID
                return true;
#else
                return false;
#endif
            }
        }

        public string GetCurrentKey()
        {
#if ANDROID
            string key = Microsoft.Maui.Storage.Preferences.Default.Get(PreferenceKey, AppIconStyles.DefaultKey);
            return AppIconStyles.IsValid(key) ? key : AppIconStyles.DefaultKey;
#else
            return AppIconStyles.DefaultKey;
#endif
        }

        public bool SetIcon(string key)
        {
#if ANDROID
            var target = AppIconStyles.Find(key);
            if (target is null)
            {
                return false;
            }

            try
            {
                // 先写偏好再切换组件：切换会移除当前任务，极端情况下进程被回收也不丢选择
                string previous = GetCurrentKey();
                Microsoft.Maui.Storage.Preferences.Default.Set(PreferenceKey, target.Key);
                if (!ApplyAlias(target.Key))
                {
                    Microsoft.Maui.Storage.Preferences.Default.Set(PreferenceKey, previous);
                    return false;
                }

                return true;
            }
            catch (Exception e)
            {
                System.Diagnostics.Debug.WriteLine($"Set app icon fail: {e}");
                return false;
            }
#else
            return false;
#endif
        }

        public void SyncSavedIcon()
        {
#if ANDROID
            try
            {
                ApplyAlias(GetCurrentKey());
            }
            catch (Exception e)
            {
                System.Diagnostics.Debug.WriteLine($"Sync app icon fail: {e}");
            }
#endif
        }

#if ANDROID
        private static bool ApplyAlias(string enabledKey)
        {
            var context = Android.App.Application.Context;
            var packageManager = context.PackageManager;
            string? packageName = context.PackageName;
            if (packageManager is null || string.IsNullOrEmpty(packageName))
            {
                return false;
            }

            foreach (var style in AppIconStyles.All)
            {
                var component = new ComponentName(packageName!, $"{packageName}.{style.AliasName}");
                bool shouldEnable = style.Key == enabledKey;
                var current = packageManager.GetComponentEnabledSetting(component);
                // Manifest 里只有默认样式是 enabled=true，其余为 false；Default 状态按清单默认值理解
                bool enabledNow = current == ComponentEnabledState.Enabled
                    || (current == ComponentEnabledState.Default && style.Key == AppIconStyles.DefaultKey);
                if (enabledNow == shouldEnable)
                {
                    continue;
                }

                var desired = shouldEnable
                    ? ComponentEnabledState.Enabled
                    : ComponentEnabledState.Disabled;
                packageManager.SetComponentEnabledSetting(component, desired, ComponentEnableOption.DontKillApp);
            }

            return true;
        }
#endif
    }
}
