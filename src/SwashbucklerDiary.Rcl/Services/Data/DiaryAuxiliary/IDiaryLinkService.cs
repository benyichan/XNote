using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Services
{
    public interface IDiaryLinkService
    {
        /// <summary>
        /// 重建单篇日记的出链索引（[[标题]] / [[标题#^块]] / ![[...]] 与站内 read/{id} 链接）。
        /// 调用时机：日记保存成功后（此时库里已是最新内容，标题映射也最新）。
        /// </summary>
        Task RebuildForDiaryAsync(DiaryModel diary);

        /// <summary>
        /// 全量重建链接索引（导入/历史遗留数据兜底）。
        /// </summary>
        Task RebuildAllAsync();

        /// <summary>
        /// 索引为空但库里有日记时自动全量重建一次（懒加载兜底）；索引已有数据时直接返回。
        /// </summary>
        Task EnsureIndexAsync();

        Task RemoveForDiaryAsync(Guid diaryId);

        Task<List<DiaryLinkModel>> GetOutgoingAsync(Guid diaryId);

        Task<List<DiaryLinkModel>> GetBacklinksAsync(Guid diaryId);

        /// <summary>
        /// 去重后的来源日记 Id（排除自引用），用于「被引用情况」页。
        /// </summary>
        Task<HashSet<Guid>> GetBacklinkDiaryIdsAsync(Guid diaryId);

        /// <summary>
        /// 全部已解析的出链边，用于知识图谱。
        /// </summary>
        Task<List<(Guid SourceId, Guid TargetId, bool IsEmbed)>> GetResolvedEdgesAsync();
    }
}
