using Microsoft.Extensions.Logging;
using SqlSugar;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Services
{
    public class DiaryLinkService : AuxDataService, IDiaryLinkService
    {
        private readonly ILogger<DiaryLinkService> _logger;

        public DiaryLinkService(ISqlSugarClient sqlSugar, ISettingService settingService, ILogger<DiaryLinkService> logger)
            : base(sqlSugar, settingService)
        {
            _logger = logger;
        }

        private async Task<List<DiaryModel>> LoadDiariesAsync()
        {
            // 只取建索引需要的标量列，避免导航属性（Tags/Resources）参与查询
            return await Context.Queryable<DiaryModel>()
                .Where(it => !it.Template)
                .Select(it => new DiaryModel
                {
                    Id = it.Id,
                    CreateTime = it.CreateTime,
                    Title = it.Title,
                    Content = it.Content,
                    Template = it.Template,
                })
                .ToListAsync();
        }

        private static List<DiaryLinkModel> BuildRows(DiaryModel diary, IReadOnlyDictionary<string, Guid> titleMap, DateTime now)
        {
            var rows = new List<DiaryLinkModel>();
            if (string.IsNullOrWhiteSpace(diary.Content))
            {
                return rows;
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var token in WikiLinkHelper.ParseLinks(diary.Content))
            {
                // 同文档块引用 [[#^id]] 不属于跨日记链接，不建索引
                if (string.IsNullOrEmpty(token.Title))
                {
                    continue;
                }

                bool resolved = titleMap.TryGetValue(token.Title, out Guid targetId);
                string key = resolved
                    ? $"{targetId:N}|{token.BlockId}|{token.IsEmbed}"
                    : $"title:{token.Title}|{token.BlockId}|{token.IsEmbed}";
                if (!seen.Add(key))
                {
                    continue;
                }

                rows.Add(new DiaryLinkModel
                {
                    Id = Guid.NewGuid(),
                    DiaryId = diary.Id,
                    TargetId = resolved ? targetId : null,
                    TargetTitle = token.Title,
                    TargetBlockId = token.BlockId,
                    IsEmbed = token.IsEmbed,
                    Resolved = resolved,
                    CreateTime = now,
                    UpdateTime = now,
                });
            }

            // 兼容「复制引用」/旧版 read/{id} 链接（不经 [[ ]] 语法）
            foreach (Guid targetId in WikiLinkHelper.ExtractDirectReferenceIds(diary.Content))
            {
                string key = $"{targetId:N}||False";
                if (!seen.Add(key))
                {
                    continue;
                }

                rows.Add(new DiaryLinkModel
                {
                    Id = Guid.NewGuid(),
                    DiaryId = diary.Id,
                    TargetId = targetId,
                    TargetTitle = null,
                    TargetBlockId = null,
                    IsEmbed = false,
                    Resolved = true,
                    CreateTime = now,
                    UpdateTime = now,
                });
            }

            return rows;
        }

        public async Task RebuildForDiaryAsync(DiaryModel diary)
        {
            try
            {
                var context = Context;
                await context.Deleteable<DiaryLinkModel>()
                    .Where(it => it.DiaryId == diary.Id)
                    .ExecuteCommandAsync();

                var diaries = await LoadDiariesAsync();
                // 以传入的 diary 为准（可能刚保存、也可能标题映射尚未刷新）
                var index = diaries.FindIndex(it => it.Id == diary.Id);
                if (index >= 0)
                {
                    diaries[index] = diary;
                }
                else
                {
                    diaries.Add(diary);
                }

                var titleMap = WikiLinkHelper.BuildTitleMap(diaries);
                var rows = BuildRows(diary, titleMap, DateTime.Now);

                // 标题解析为「自己」的自引用照常保留（被引用情况页会排除自己），图谱里再忽略
                if (rows.Count > 0)
                {
                    await context.Insertable(rows).ExecuteCommandAsync();
                }
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Rebuild diary links fail: {DiaryId}", diary.Id);
            }
        }

        public async Task RebuildAllAsync()
        {
            try
            {
                var context = Context;
                await context.Deleteable<DiaryLinkModel>().ExecuteCommandAsync();

                var diaries = await LoadDiariesAsync();
                if (diaries.Count == 0)
                {
                    return;
                }

                var titleMap = WikiLinkHelper.BuildTitleMap(diaries);
                var now = DateTime.Now;
                var rows = new List<DiaryLinkModel>();
                foreach (var diary in diaries)
                {
                    rows.AddRange(BuildRows(diary, titleMap, now));
                }

                if (rows.Count > 0)
                {
                    await context.Insertable(rows).ExecuteCommandAsync();
                }
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Rebuild all diary links fail");
            }
        }

        public async Task EnsureIndexAsync()
        {
            try
            {
                var context = Context;
                int linkCount = await context.Queryable<DiaryLinkModel>().CountAsync();
                if (linkCount > 0)
                {
                    return;
                }

                int diaryCount = await context.Queryable<DiaryModel>()
                    .Where(it => !it.Template)
                    .CountAsync();
                if (diaryCount == 0)
                {
                    return;
                }

                await RebuildAllAsync();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Ensure diary link index fail");
            }
        }

        public async Task RemoveForDiaryAsync(Guid diaryId)
        {
            try
            {
                await Context.Deleteable<DiaryLinkModel>()
                    .Where(it => it.DiaryId == diaryId)
                    .ExecuteCommandAsync();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Remove diary links fail: {DiaryId}", diaryId);
            }
        }

        public async Task<List<DiaryLinkModel>> GetOutgoingAsync(Guid diaryId)
        {
            try
            {
                return await Context.Queryable<DiaryLinkModel>()
                    .Where(it => it.DiaryId == diaryId)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Get outgoing links fail: {DiaryId}", diaryId);
                return [];
            }
        }

        public async Task<List<DiaryLinkModel>> GetBacklinksAsync(Guid diaryId)
        {
            try
            {
                return await Context.Queryable<DiaryLinkModel>()
                    .Where(it => it.TargetId == diaryId)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Get backlinks fail: {DiaryId}", diaryId);
                return [];
            }
        }

        public async Task<HashSet<Guid>> GetBacklinkDiaryIdsAsync(Guid diaryId)
        {
            var links = await GetBacklinksAsync(diaryId);
            return links
                .Where(it => it.DiaryId != diaryId)
                .Select(it => it.DiaryId)
                .ToHashSet();
        }

        public async Task<List<(Guid SourceId, Guid TargetId, bool IsEmbed)>> GetResolvedEdgesAsync()
        {
            try
            {
                var links = await Context.Queryable<DiaryLinkModel>()
                    .Where(it => it.TargetId != null)
                    .ToListAsync();
                return links
                    .Where(it => it.TargetId.HasValue && it.TargetId.Value != it.DiaryId)
                    .Select(it => (it.DiaryId, it.TargetId!.Value, it.IsEmbed))
                    .Distinct()
                    .ToList();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Get resolved links fail");
                return [];
            }
        }
    }
}
