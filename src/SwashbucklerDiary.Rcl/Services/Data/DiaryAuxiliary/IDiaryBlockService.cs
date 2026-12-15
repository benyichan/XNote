using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Services
{
    public interface IDiaryBlockService
    {
        /// <summary>
        /// 重建单篇日记的块索引（段落末尾 ` ^blockid`）。
        /// </summary>
        Task RebuildForDiaryAsync(Guid diaryId, string? content);

        Task RebuildAllAsync(IEnumerable<DiaryModel> diaries);

        Task RemoveForDiaryAsync(Guid diaryId);

        /// <summary>
        /// 按日记 Id + 块 Id 取块正文（去掉 ^id 标记），不存在返回 null。
        /// </summary>
        Task<string?> GetBlockContentAsync(Guid diaryId, string blockId);

        Task<Dictionary<string, string>> GetBlocksAsync(Guid diaryId);
    }
}
