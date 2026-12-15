using Microsoft.AspNetCore.Components;
using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Models;
using SwashbucklerDiary.Rcl.Services;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class IconStylePage : ImportantComponentBase
    {
        private readonly IReadOnlyList<AppIconStyle> styles = AppIconStyles.All;

        private string currentKey = AppIconStyles.DefaultKey;

        private AppIconStyle? pendingStyle;

        private bool showSwitch;

        [Inject]
        private IAppIconService IconService { get; set; } = default!;

        protected override void OnInitialized()
        {
            base.OnInitialized();

            currentKey = IconService.GetCurrentKey();
        }

        private static string GetPreviewUrl(AppIconStyle style)
        {
            return $"_content/{Essentials.StaticWebAssets.RclAssemblyName}/{style.PreviewImage}";
        }

        private void OnSelect(AppIconStyle style)
        {
            if (style.Key == currentKey || !IconService.IsSupported)
            {
                return;
            }

            pendingStyle = style;
            showSwitch = true;
        }

        private void OnSwitchVisibleChanged(bool value)
        {
            showSwitch = value;
            if (!value)
            {
                pendingStyle = null;
            }
        }

        private void CancelSwitch()
        {
            showSwitch = false;
            pendingStyle = null;
        }

        private async Task ConfirmSwitchAsync()
        {
            var style = pendingStyle;
            showSwitch = false;
            pendingStyle = null;
            if (style is null)
            {
                return;
            }

            bool success = IconService.SetIcon(style.Key);
            if (!success)
            {
                await AlertService.ErrorAsync(I18n.T("Icon change failed"));
                return;
            }

            // 切换桌面图标会移除当前任务并回到桌面，此处只更新本地选中态
            currentKey = style.Key;
        }
    }
}
