using Microsoft.AspNetCore.Components;
using SwashbucklerDiary.Rcl.Services;

namespace SwashbucklerDiary.Rcl.Components
{
    public partial class SettingSwitch
    {
        [Inject]
        private ISettingService SettingService { get; set; } = default!;

        [Parameter]
        public bool Value { get; set; }

        [Parameter]
        public EventCallback<bool> ValueChanged { get; set; }

        [EditorRequired]
        [Parameter]
        public string SettingKey { get; set; } = string.Empty;

        [Parameter]
        public EventCallback<(string, bool)> OnChange { get; set; }

        private async Task HandleOnChange(bool value)
        {
            // 先持久化设置，再执行调用方的附加逻辑（例如通知开关需要读取刚写入的设置来决定是否排期）
            await SettingService.SetAsync(SettingKey, value);

            if (OnChange.HasDelegate)
            {
                await OnChange.InvokeAsync((SettingKey, value));
            }
        }
    }
}