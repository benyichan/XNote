namespace SwashbucklerDiary.Rcl.Services
{
    public interface IScreenshot
    {
        /// <summary>
        /// 截图
        /// </summary>
        /// <param name="selector">元素选择器</param>
        /// <param name="scale">缩放倍数，默认 2（高清）</param>
        /// <returns>文件路径</returns>
        Task<string?> CaptureAsync(string selector, int scale = 2);

        /// <summary>
        /// 预处理分享卡片：自适应缩放预览 + 固定画布内文字自动收缩
        /// </summary>
        Task PrepareAsync(string cardSelector, string stageSelector);
    }
}
