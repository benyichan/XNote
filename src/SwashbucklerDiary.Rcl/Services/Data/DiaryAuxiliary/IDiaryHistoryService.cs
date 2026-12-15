using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Services
{
    public interface IDiaryHistoryService
    {
        /// <summary>
        /// 记录旧版本快照。内容/标题未变化（hash 相同）跳过；非强制时 60 秒内最多记一次，避免自动保存刷屏。
        /// </summary>
        Task<bool> RecordAsync(Guid diaryId, string? title, string? content, bool force = false);

        Task<List<DiaryHistoryModel>> GetHistoriesAsync(Guid diaryId);

        Task<DiaryHistoryModel?> FindAsync(Guid id);

        Task<string> GetContentAsync(DiaryHistoryModel history);

        Task<bool> DeleteAsync(Guid id);

        Task ClearAsync(Guid diaryId);
    }
}
