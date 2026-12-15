using Microsoft.Extensions.Logging;
using SqlSugar;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Services
{
    public class DiaryHistoryService : AuxDataService, IDiaryHistoryService
    {
        private const int MaxVersionsPerDiary = 50;
        private const int MaxAgeDays = 90;
        private const int MinIntervalSeconds = 60;

        private readonly ILogger<DiaryHistoryService> _logger;

        public DiaryHistoryService(ISqlSugarClient sqlSugar, ISettingService settingService, ILogger<DiaryHistoryService> logger)
            : base(sqlSugar, settingService)
        {
            _logger = logger;
        }

        public async Task<bool> RecordAsync(Guid diaryId, string? title, string? content, bool force = false)
        {
            if (diaryId == Guid.Empty || string.IsNullOrWhiteSpace(content))
            {
                return false;
            }

            try
            {
                string hash = ComputeContentHash(title, content);
                var context = Context;
                var latest = await context.Queryable<DiaryHistoryModel>()
                    .Where(it => it.DiaryId == diaryId)
                    .OrderByDescending(it => it.CreateTime)
                    .FirstAsync();

                if (latest is not null)
                {
                    // 与上一份快照完全相同：没有变化，不记
                    if (latest.ContentHash == hash)
                    {
                        return false;
                    }

                    // 节流：自动保存很频繁，60 秒内只保留最早的旧版本，避免历史被细碎版本淹没
                    if (!force && (DateTime.Now - latest.CreateTime).TotalSeconds < MinIntervalSeconds)
                    {
                        return false;
                    }
                }

                var model = new DiaryHistoryModel
                {
                    Id = Guid.NewGuid(),
                    DiaryId = diaryId,
                    Title = title,
                    ContentGzip = Compress(content),
                    ContentHash = hash,
                    ContentLength = content.Length,
                    CreateTime = DateTime.Now,
                    UpdateTime = DateTime.Now,
                };

                await context.Insertable(model).ExecuteCommandAsync();
                await CleanupAsync(context, diaryId);
                return true;
            }
            catch (Exception e)
            {
                // 历史记录失败不应阻断正常保存
                _logger.LogWarning(e, "Record diary history fail: {DiaryId}", diaryId);
                return false;
            }
        }

        private static async Task CleanupAsync(ISqlSugarClient context, Guid diaryId)
        {
            DateTime cutoff = DateTime.Now.AddDays(-MaxAgeDays);
            await context.Deleteable<DiaryHistoryModel>()
                .Where(it => it.DiaryId == diaryId && it.CreateTime < cutoff)
                .ExecuteCommandAsync();

            var overflowIds = await context.Queryable<DiaryHistoryModel>()
                .Where(it => it.DiaryId == diaryId)
                .OrderByDescending(it => it.CreateTime)
                .Skip(MaxVersionsPerDiary)
                .Take(10000)
                .Select(it => it.Id)
                .ToListAsync();

            if (overflowIds.Count > 0)
            {
                await context.Deleteable<DiaryHistoryModel>()
                    .Where(it => overflowIds.Contains(it.Id))
                    .ExecuteCommandAsync();
            }
        }

        public async Task<List<DiaryHistoryModel>> GetHistoriesAsync(Guid diaryId)
        {
            try
            {
                return await Context.Queryable<DiaryHistoryModel>()
                    .Where(it => it.DiaryId == diaryId)
                    .OrderByDescending(it => it.CreateTime)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Query diary history fail: {DiaryId}", diaryId);
                return [];
            }
        }

        public async Task<DiaryHistoryModel?> FindAsync(Guid id)
        {
            try
            {
                return await Context.Queryable<DiaryHistoryModel>().InSingleAsync(id);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Find diary history fail: {Id}", id);
                return null;
            }
        }

        public Task<string> GetContentAsync(DiaryHistoryModel history)
        {
            return Task.FromResult(Decompress(history.ContentGzip));
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            try
            {
                return await Context.Deleteable<DiaryHistoryModel>().In(id).ExecuteCommandAsync() > 0;
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Delete diary history fail: {Id}", id);
                return false;
            }
        }

        public async Task ClearAsync(Guid diaryId)
        {
            try
            {
                await Context.Deleteable<DiaryHistoryModel>()
                    .Where(it => it.DiaryId == diaryId)
                    .ExecuteCommandAsync();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Clear diary history fail: {DiaryId}", diaryId);
            }
        }
    }
}
