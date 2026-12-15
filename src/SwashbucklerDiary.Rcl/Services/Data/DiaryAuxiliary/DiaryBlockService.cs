using Microsoft.Extensions.Logging;
using SqlSugar;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Services
{
    public class DiaryBlockService : AuxDataService, IDiaryBlockService
    {
        private readonly ILogger<DiaryBlockService> _logger;

        public DiaryBlockService(ISqlSugarClient sqlSugar, ISettingService settingService, ILogger<DiaryBlockService> logger)
            : base(sqlSugar, settingService)
        {
            _logger = logger;
        }

        public async Task RebuildForDiaryAsync(Guid diaryId, string? content)
        {
            try
            {
                var context = Context;
                await context.Deleteable<DiaryBlockModel>()
                    .Where(it => it.DiaryId == diaryId)
                    .ExecuteCommandAsync();

                var blocks = WikiLinkHelper.ExtractBlocks(content);
                if (blocks.Count == 0)
                {
                    return;
                }

                var models = new List<DiaryBlockModel>(blocks.Count);
                for (int i = 0; i < blocks.Count; i++)
                {
                    models.Add(new DiaryBlockModel
                    {
                        Id = Guid.NewGuid(),
                        DiaryId = diaryId,
                        BlockId = blocks[i].BlockId,
                        Content = blocks[i].Content,
                        SortOrder = i,
                        CreateTime = DateTime.Now,
                        UpdateTime = DateTime.Now,
                    });
                }

                await context.Insertable(models).ExecuteCommandAsync();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Rebuild diary blocks fail: {DiaryId}", diaryId);
            }
        }

        public async Task RebuildAllAsync(IEnumerable<DiaryModel> diaries)
        {
            try
            {
                var context = Context;
                await context.Deleteable<DiaryBlockModel>().ExecuteCommandAsync();

                var models = new List<DiaryBlockModel>();
                var now = DateTime.Now;
                foreach (var diary in diaries)
                {
                    var blocks = WikiLinkHelper.ExtractBlocks(diary.Content);
                    for (int i = 0; i < blocks.Count; i++)
                    {
                        models.Add(new DiaryBlockModel
                        {
                            Id = Guid.NewGuid(),
                            DiaryId = diary.Id,
                            BlockId = blocks[i].BlockId,
                            Content = blocks[i].Content,
                            SortOrder = i,
                            CreateTime = now,
                            UpdateTime = now,
                        });
                    }
                }

                if (models.Count > 0)
                {
                    await context.Insertable(models).ExecuteCommandAsync();
                }
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Rebuild all diary blocks fail");
            }
        }

        public async Task RemoveForDiaryAsync(Guid diaryId)
        {
            try
            {
                await Context.Deleteable<DiaryBlockModel>()
                    .Where(it => it.DiaryId == diaryId)
                    .ExecuteCommandAsync();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Remove diary blocks fail: {DiaryId}", diaryId);
            }
        }

        public async Task<string?> GetBlockContentAsync(Guid diaryId, string blockId)
        {
            if (string.IsNullOrWhiteSpace(blockId))
            {
                return null;
            }

            try
            {
                string normalized = blockId.Trim().ToLowerInvariant();
                var block = await Context.Queryable<DiaryBlockModel>()
                    .Where(it => it.DiaryId == diaryId && it.BlockId == normalized)
                    .FirstAsync();
                return block?.Content;
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Get diary block fail: {DiaryId} ^{BlockId}", diaryId, blockId);
                return null;
            }
        }

        public async Task<Dictionary<string, string>> GetBlocksAsync(Guid diaryId)
        {
            var result = new Dictionary<string, string>();
            try
            {
                var blocks = await Context.Queryable<DiaryBlockModel>()
                    .Where(it => it.DiaryId == diaryId)
                    .OrderBy(it => it.SortOrder)
                    .ToListAsync();
                foreach (var block in blocks)
                {
                    if (!string.IsNullOrEmpty(block.BlockId) && block.Content is not null)
                    {
                        result[block.BlockId] = block.Content;
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Get diary blocks fail: {DiaryId}", diaryId);
            }

            return result;
        }
    }
}
