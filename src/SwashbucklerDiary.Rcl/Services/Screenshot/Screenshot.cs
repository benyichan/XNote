using SwashbucklerDiary.Rcl.Essentials;

namespace SwashbucklerDiary.Rcl.Services
{
    public class Screenshot : IScreenshot
    {
        private readonly ScreenshotJSModule _module;

        private readonly IAppFileSystem _appFileSystem;

        private readonly IProxyService _proxyService;

        public Screenshot(ScreenshotJSModule module,
            IAppFileSystem appFileSystem,
            IProxyService proxyService)
        {
            _module = module;
            _appFileSystem = appFileSystem;
            _proxyService = proxyService;
        }

        public async Task<string?> CaptureAsync(string selector, int scale = 2)
        {
            using var stream = await _module.GetScreenshotStream(selector, _proxyService.ProxyUrl, scale);
            if (stream is null) return null;
            // 每次截图用独立临时文件名：固定 "Screenshot.png" 时并发/连续导出会互相覆盖
            return await _appFileSystem.CreateTempFileAsync($"Screenshot_{Guid.NewGuid():N}.png", stream);
        }

        public Task PrepareAsync(string cardSelector, string stageSelector)
        {
            return _module.PrepareShareCard(cardSelector, stageSelector);
        }
    }
}
