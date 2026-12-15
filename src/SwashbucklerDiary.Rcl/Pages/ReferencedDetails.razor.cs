using Microsoft.AspNetCore.Components;
using SwashbucklerDiary.Rcl.Services;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class ReferencedDetails
    {
        private readonly string scrollContainerId = $"scroll-container-{Guid.NewGuid():N}";

        private string scrollContainerSelector = string.Empty;

        [Inject]
        private IDiaryLinkService LinkService { get; set; } = default!;

        [Parameter]
        public Guid Id { get; set; }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            scrollContainerSelector = $"#{scrollContainerId}";
        }

        protected override async Task UpdateDiariesAsync()
        {
            // 走链接索引取来源日记 Id，再按 Id 回填带标签/资源的日记对象（与列表页展示字段一致）
            await LinkService.EnsureIndexAsync();
            var ids = await LinkService.GetBacklinkDiaryIdsAsync(Id);
            if (ids.Count == 0)
            {
                Diaries = [];
                return;
            }

            var all = await DiaryService.QueryDiariesAsync();
            Diaries = all.Where(it => ids.Contains(it.Id)).ToList();
        }
    }
}