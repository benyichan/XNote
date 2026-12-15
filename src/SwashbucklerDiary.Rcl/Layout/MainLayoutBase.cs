using Masa.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SwashbucklerDiary.Rcl.Essentials;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Rcl.Models;
using SwashbucklerDiary.Rcl.Services;
using System.Globalization;

namespace SwashbucklerDiary.Rcl.Layout
{
    public abstract partial class MainLayoutBase : LayoutComponentBase, IDisposable
    {
        protected bool afterInitConfig;

        protected bool showUpdate;

        protected Release? lastRelease;

        protected readonly List<NavigationButton> navigationButtons = [
            new("Diary", "book", ""),
            new("Calendar", "schedule", "history"),
            new("File", "draft", "fileBrowse"),
            new("Mine",  "person", "mine"),
        ];

        protected IEnumerable<string> permanentPaths = [];

        [Inject]
        protected NavigationManager NavigationManager { get; set; } = default!;

        [Inject]
        protected INavigateController NavigateController { get; set; } = default!;

        [Inject]
        protected II18nService I18n { get; set; } = default!;

        [Inject]
        protected ISettingService SettingService { get; set; } = default!;

        [Inject]
        protected IVersionUpdataManager VersionUpdataManager { get; set; } = default!;

        [Inject]
        protected MasaBlazor MasaBlazor { get; set; } = default!;

        [Inject]
        protected IJSRuntime JSRuntime { get; set; } = default!;

        [Inject]
        protected IGlobalConfiguration GlobalConfiguration { get; set; } = default!;

        [Inject]
        protected IThemeService ThemeService { get; set; } = default!;

        [Inject]
        protected IAppLifecycle AppLifecycle { get; set; } = default!;

        [Inject]
        protected IPlatformIntegration PlatformIntegration { get; set; } = default!;

        [Inject]
        protected IAlertService AlertService { get; set; } = default!;

        [Inject]
        protected IAppLockService AppLockService { get; set; } = default!;

        [Inject]
        protected IOnThisDayReminder OnThisDayReminder { get; set; } = default!;

        [Inject]
        protected ILogger<MainLayoutBase> Logger { get; set; } = default!;

        public void Dispose()
        {
            OnDispose();
            GC.SuppressFinalize(this);
        }

        protected bool IsPermanentPath
            => permanentPaths.Any(it => it == NavigationManager.GetAbsolutePath());

        protected override void OnInitialized()
        {
            base.OnInitialized();

            permanentPaths = navigationButtons.Select(it => NavigationManager.ToAbsoluteUri(it.Href).AbsolutePath).ToList();

            I18n.CultureChanged += HandleLanguageChanged;
            ThemeService.ThemeChanged += HandleThemeChanged;
            SettingService.SettingsChanged += HandleSettingsChanged;
            AppLifecycle.Stopped += HandleAppLifecycleOnStopped;
            AppLifecycle.Activated += HandleActivated;
            NavigateController.OnBackPressed += HandleBackPressed;
            AppLockService.ValidationSucceeded += HandleValidationSucceeded;
            VersionUpdataManager.OnCheckUpdate += HandleCheckUpdate;
        }

        private Task HandleValidationSucceeded(AppLockEventArgs args)
        {
            if (!args.IsAppLaunch)
            {
                return Task.CompletedTask;
            }

            InvokeAsync(DialogNotificationCoreAsync);
            return Task.CompletedTask;
        }

        protected abstract void HandleSchemeActivation(ActivationArguments args, bool replace);

        protected virtual void OnDispose()
        {
            I18n.CultureChanged -= HandleLanguageChanged;
            ThemeService.ThemeChanged -= HandleThemeChanged;
            SettingService.SettingsChanged -= HandleSettingsChanged;
            AppLifecycle.Stopped -= HandleAppLifecycleOnStopped;
            AppLifecycle.Activated -= HandleActivated;
            NavigateController.OnBackPressed -= HandleBackPressed;
            AppLockService.ValidationSucceeded -= HandleValidationSucceeded;
            VersionUpdataManager.OnCheckUpdate -= HandleCheckUpdate;
        }

        protected async Task InternalOnInitializedAsync()
        {
            await InitVersionUpdate();
            await InitConfigAsync();
            StateHasChanged();

            await DialogNotificationAsync();
        }

        protected bool paletteApplied;

        protected virtual async Task InitConfigAsync()
        {
            await GlobalConfiguration.InitializeAsync();
            afterInitConfig = true;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            // 文字配色依赖 JS interop，必须等 WebView JS 环境就绪（Release AOT 下 OnInitializedAsync 阶段调用会静默失败）
            if (firstRender && !paletteApplied)
            {
                paletteApplied = true;
                var palette = SettingService.Get(it => it.TextColorPalette);
                await UpdateBodyPaletteClass(palette);

                // 每次运行刷新某年今日每日检查闹钟（内部会按设置开关决定安排或取消）
                OnThisDayReminder.EnsureScheduled();
                // 兜底：部分国产 ROM 冻结后台进程会跳过闹钟广播，App 启动时补推当天未推过的提醒
                OnThisDayReminder.CheckAndNotifyNow();
            }
        }

        protected void HandleLanguageChanged(object? sender, EventArgs e)
        {
            InvokeAsync(async () =>
            {
                MasaBlazor.RTL = I18n.Culture.TextInfo.IsRightToLeft;
                StateHasChanged();
                await UpdateDocumentProperty(I18n.Culture);
            });
        }

        protected async void HandleThemeChanged(Shared.Theme theme)
        {
            try
            {
                string mode = theme == Shared.Theme.Dark ? "dark" : "light";
                await JSRuntime.EvaluateJavascript($"Vditor.setContentTheme('{mode}', '_content/{StaticWebAssets.RclAssemblyName}/npm/vditor@3.11.2/dist/css/content-theme');");
                // 代码高亮样式是文档级单例，Vditor 只在渲染代码块时自己更新；主题切换时同步换到 github / github-dark
                await JSRuntime.InvokeVoidAsync("setVditorHljsStyle", mode, $"_content/{StaticWebAssets.RclAssemblyName}/npm/vditor@3.11.2");
            }
            catch (Exception e)
            {
                // Vditor 未加载（当前页面无 Markdown 组件）时 EvaluateJavascript 可能抛 JS 异常；
                // async void 不捕获会直接冒到 ErrorBoundary，这里只影响内容主题，静默记日志
                Logger.LogDebug(e, "Set vditor content theme fail");
            }
        }

        protected async Task UpdateDocumentProperty(CultureInfo cultureInfo)
        {
            // When html lang is not English, the vertical position of Chinese characters and icons cannot be aligned
            //await JSRuntime.EvaluateJavascript($"document.documentElement.lang = '{cultureInfo.Name}';");
            // 用 JSON 字面量做 JS 字符串，标题文案里含引号/反斜杠也不会破坏脚本
            string titleLiteral = System.Text.Json.JsonSerializer.Serialize(I18n.T("XNote"));
            await JSRuntime.EvaluateJavascript($"document.title = {titleLiteral};");
            await JSRuntime.EvaluateJavascript($"document.dir = '{(MasaBlazor.RTL ? "rtl" : "ltr")}';");
        }

        protected async Task UpdateBodyPaletteClass(string palette)
        {
            // 白名单：调色板名会拼进 JS 字符串，导入的设置里出现任意文本时不执行
            if (palette is not ("teal" or "indigo" or "amber"))
            {
                return;
            }

            // 文字配色方案：body 根类驱动全局 Markdown 特殊格式着色（阅读页/卡片与图片分享导出一致）
            await JSRuntime.EvaluateJavascript(
                $"document.body.classList.remove('xnote-palette-teal','xnote-palette-indigo','xnote-palette-amber');" +
                $"document.body.classList.add('xnote-palette-{palette}');");
        }

        protected void HandleSettingsChanged()
        {
            InvokeAsync(() =>
            {
                var theme = SettingService.Get(it => it.Theme);
                ThemeService.SetTheme(theme);

                var language = SettingService.Get(it => it.Language);
                I18n.SetCulture(new(language));

                var palette = SettingService.Get(it => it.TextColorPalette);
                _ = UpdateBodyPaletteClass(palette);
            });
        }

        protected async Task DialogNotificationAsync()
        {
            var route = NavigationManager.GetRoute();
            if (route == "/welcome" || route == "/appLock")
            {
                return;
            }

            await DialogNotificationCoreAsync();
        }

        protected virtual async Task DialogNotificationCoreAsync()
        {
            await CheckForUpdates(true);
        }

#if DEBUG
        protected Task CheckForUpdates(bool autoCheck)
        {
            return Task.CompletedTask;
        }
#else
        protected async Task CheckForUpdates(bool autoCheck)
        {
            bool updatePrompt = await SettingService.GetAsync(nameof(Setting.UpdatePrompt), true);

            if (!updatePrompt && autoCheck)
            {
                return;
            }

            int updatePromptIntervalDay = await SettingService.GetAsync(nameof(Setting.UpdatePromptIntervalDay), 1);
            string key = "LastAutoCheckForUpdatesTime";
            DateTime dateTime = await SettingService.GetAsync(key, DateTime.MinValue);
            if (dateTime != DateTime.MinValue
                && (DateTime.Now - dateTime).TotalDays < updatePromptIntervalDay
                && autoCheck)
            {
                return;
            }

            await SettingService.SetAsync(key, DateTime.Now);

            try
            {
                lastRelease = await VersionUpdataManager.GetLastReleaseAsync();
                if (lastRelease is not null)
                {
                    showUpdate = true;
                    await InvokeAsync(StateHasChanged);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e, "VersionUpdate check failed");
            }
        }
#endif

        private async void HandleAppLifecycleOnStopped()
        {
            if (NavigateController.DisableNavigate)
            {
                return;
            }

            string appLockNumberPassword = SettingService.Get(it => it.AppLockNumberPassword);
            string appLockPatternPassword = SettingService.Get(it => it.AppLockPatternPassword);
            bool useAppLock = !string.IsNullOrEmpty(appLockNumberPassword)
                || !string.IsNullOrEmpty(appLockPatternPassword);
            bool lockAppWhenLeave = SettingService.Get(it => it.LockAppWhenLeave);
            if (useAppLock && lockAppWhenLeave)
            {
                var returnUrl = NavigationManager.GetBaseRelativePath();
                NavigationManager.NavigateTo($"appLock?IsAppLaunch=false&returnUrl={Uri.EscapeDataString(returnUrl)}");
            }
        }

        protected void HandleActivated(ActivationArguments? args)
        {
            var route = NavigationManager.GetRoute();
            if (route == "/welcome")
            {
                return;
            }

            if (args is null || args.Data is null)
            {
                return;
            }

            if (NavigateController.DisableNavigate)
            {
                AppLifecycle.ActivationArguments = args;
                return;
            }

            bool replace = route == "/appLock";

            switch (args.Kind)
            {
                case AppActivationKind.Share:
                    HandleShareActivation(args, replace);
                    break;
                case AppActivationKind.Scheme:
                    HandleSchemeActivation(args, replace);
                    break;
                default:
                    break;
            }
        }

        protected void HandleShareActivation(ActivationArguments args, bool replace)
        {
            var route = NavigationManager.GetRoute();
            if (route == "/write")
            {
                return;
            }

            AppLifecycle.ActivationArguments = args;
            To("write", replace: replace);
        }

        protected void To(string uri, bool replace)
        {
            NavigationManager.NavigateTo(uri, new NavigationOptions()
            {
                ReplaceHistoryEntry = replace,
                HistoryEntryState = replace ? "replace" : null
            });
        }

        private async void HandleBackPressed()
        {
            await JSRuntime.HistoryBack();
        }

        protected virtual async Task InitVersionUpdate()
        {
            AlertService.StartLoading(I18n.T("Upgrading and optimizing in progress. Please wait..."));
            await VersionUpdataManager.HandleVersionUpdate();
            AlertService.StopLoading();
        }

        private async void HandleCheckUpdate()
        {
            await CheckForUpdates(false);
        }
    }
}
