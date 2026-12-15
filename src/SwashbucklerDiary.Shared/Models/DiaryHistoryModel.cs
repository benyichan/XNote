namespace SwashbucklerDiary.Shared
{
    /// <summary>
    /// 日记修改历史：保存前对旧版本做快照。
    /// 正文以 GZip + Base64 存于 ContentGzip（TEXT），避免历史表体积膨胀。
    /// </summary>
    public class DiaryHistoryModel : BaseModel
    {
        public Guid DiaryId { get; set; }

        public string? Title { get; set; }

        /// <summary>
        /// Base64(GZip(UTF8(Content)))
        /// </summary>
        public string? ContentGzip { get; set; }

        /// <summary>
        /// SHA-256(Title + "\n" + Content)，用于去重与变更判断
        /// </summary>
        public string? ContentHash { get; set; }

        /// <summary>
        /// 原文正文字符数（解压前）
        /// </summary>
        public int ContentLength { get; set; }
    }
}
