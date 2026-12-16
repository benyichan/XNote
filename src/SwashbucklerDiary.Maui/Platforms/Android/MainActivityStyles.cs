using Android.App;
using Android.Content.PM;

namespace SwashbucklerDiary.Maui
{
#nullable disable
#pragma warning disable CA1416
    // 桌面图标切换用的 MainLauncher 目标。
    // activity-alias 上的 android:theme 在部分 ROM 上不会作用于系统 SplashScreen
    // （实测 ActivityRecord 的 theme 仍是 @style/Maui.SplashTheme），
    // 因此每种风格使用独立 Activity 类，把主题直接声明在 targetActivity 上。
    // 这些类只作为启动入口，继承 MainActivity 的全部行为。

    [Activity(
#if DEBUG
        Label = "@string/app_name_debug",
#else
        Label = "@string/app_name",
#endif
        Theme = "@style/XNoteSplashCeladon",
        MainLauncher = false,
        Exported = true,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.KeyboardHidden | ConfigChanges.Keyboard | ConfigChanges.FontScale,
        LaunchMode = LaunchMode.SingleTask)]
    public class MainActivityCeladon : MainActivity { }

    [Activity(
#if DEBUG
        Label = "@string/app_name_debug",
#else
        Label = "@string/app_name",
#endif
        Theme = "@style/XNoteSplashIndigo",
        MainLauncher = false,
        Exported = true,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.KeyboardHidden | ConfigChanges.Keyboard | ConfigChanges.FontScale,
        LaunchMode = LaunchMode.SingleTask)]
    public class MainActivityIndigo : MainActivity { }

    [Activity(
#if DEBUG
        Label = "@string/app_name_debug",
#else
        Label = "@string/app_name",
#endif
        Theme = "@style/XNoteSplashSunset",
        MainLauncher = false,
        Exported = true,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.KeyboardHidden | ConfigChanges.Keyboard | ConfigChanges.FontScale,
        LaunchMode = LaunchMode.SingleTask)]
    public class MainActivitySunset : MainActivity { }

    [Activity(
#if DEBUG
        Label = "@string/app_name_debug",
#else
        Label = "@string/app_name",
#endif
        Theme = "@style/XNoteSplashMidnight",
        MainLauncher = false,
        Exported = true,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.KeyboardHidden | ConfigChanges.Keyboard | ConfigChanges.FontScale,
        LaunchMode = LaunchMode.SingleTask)]
    public class MainActivityMidnight : MainActivity { }

    [Activity(
#if DEBUG
        Label = "@string/app_name_debug",
#else
        Label = "@string/app_name",
#endif
        Theme = "@style/XNoteSplashSakura",
        MainLauncher = false,
        Exported = true,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.KeyboardHidden | ConfigChanges.Keyboard | ConfigChanges.FontScale,
        LaunchMode = LaunchMode.SingleTask)]
    public class MainActivitySakura : MainActivity { }
}
