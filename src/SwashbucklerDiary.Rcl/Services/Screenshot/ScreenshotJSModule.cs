using Microsoft.JSInterop;
using SwashbucklerDiary.Rcl.Components;

namespace SwashbucklerDiary.Rcl.Services
{
    public class ScreenshotJSModule : CustomJSModule
    {
        public ScreenshotJSModule(IJSRuntime js) : base(js, "js/screenshot.js")
        {
        }

        public async Task<Stream?> GetScreenshotStream(string selector, string proxyUrl, int scale = 2)
        {
            var dataReference = await InvokeAsync<IJSStreamReference>("getScreenshotStream", selector, proxyUrl, scale);
            if (dataReference is null) return null;
            return await dataReference.OpenReadStreamAsync(maxAllowedSize: 30_000_000);
        }

        public async Task PrepareShareCard(string cardSelector, string stageSelector)
        {
            await InvokeVoidAsync("prepareShareCard", cardSelector, stageSelector);
        }
    }
}
