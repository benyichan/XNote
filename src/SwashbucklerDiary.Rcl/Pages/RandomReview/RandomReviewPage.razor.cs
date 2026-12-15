using Masa.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Rcl.Services;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class RandomReviewPage : ImportantComponentBase
    {
        private bool _refreshing;

        private bool afterFirstLoad;

        private int cols = 2;

        private const int ReviewCount = 5;

        private readonly string scrollContainerId = $"scroll-container-{Guid.NewGuid():N}";

        private string scrollContainerSelector = string.Empty;

        private List<DiaryModel> allDiaries = [];

        private List<DiaryModel> ShowDiaries = [];

        [Inject]
        private IDiaryService DiaryService { get; set; } = default!;

        [Inject]
        private BreakpointService BreakpointService { get; set; } = default!;

        [Inject]
        private ILogger<RandomReviewPage> Logger { get; set; } = default!;

        protected override void OnInitialized()
        {
            base.OnInitialized();

            scrollContainerSelector = $"#{scrollContainerId}";
            UpdateCols();
            BreakpointService.BreakpointChanged += HandleBreakpointChange;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (firstRender)
            {
                await LoadAsync();
                Shuffle();
                // 查询失败也要结束"加载中"，落到空态而不是永远转圈
                afterFirstLoad = true;
                StateHasChanged();
            }
        }

        protected override async Task OnResume()
        {
            await LoadAsync();
            RefreshShowDiaries();
            await base.OnResume();
        }

        protected override async ValueTask DisposeAsyncCore()
        {
            await base.DisposeAsyncCore();

            BreakpointService.BreakpointChanged -= HandleBreakpointChange;
        }

        private async Task LoadAsync()
        {
            try
            {
                // 全量查询后内存随机（与某年今日同款做法，天然排除隐私库隔离；模板在 Shuffle 时排除）
                allDiaries = await DiaryService.QueryDiariesAsync();
            }
            catch (Exception e)
            {
                // 查询异常不应抛到渲染器（会弹整屏 ErrorDialog）
                Logger.LogError(e, "Random review load fail");
            }
        }

        // 从阅读页返回时只刷新已展示的 5 条内容（用户可能刚改过），不重新洗牌，避免丢掉正在浏览的这一批
        private void RefreshShowDiaries()
        {
            if (ShowDiaries.Count == 0)
            {
                return;
            }

            var map = new Dictionary<Guid, DiaryModel>();
            foreach (var diary in allDiaries)
            {
                map[diary.Id] = diary;
            }

            var refreshed = new List<DiaryModel>(ShowDiaries.Count);
            foreach (var item in ShowDiaries)
            {
                if (map.TryGetValue(item.Id, out var latest))
                {
                    refreshed.Add(latest);
                }
            }

            if (refreshed.Count < ShowDiaries.Count)
            {
                // 有条目已被删除：从剩余日记里随机补足，保持卡片数量不缩水
                var existingIds = refreshed.Select(it => it.Id).ToHashSet();
                var refill = allDiaries
                    .Where(it => !it.Template && !existingIds.Contains(it.Id))
                    .OrderBy(_ => Guid.NewGuid())
                    .Take(ReviewCount - refreshed.Count);
                refreshed.AddRange(refill);
            }

            ShowDiaries = refreshed;
        }

        private void Shuffle()
        {
            ShowDiaries = allDiaries
                .Where(it => !it.Template)
                .OrderBy(_ => Guid.NewGuid())
                .Take(ReviewCount)
                .ToList();
        }

        private (string Title, string Content) GetDisplay(DiaryModel item)
        {
            return item.GetDisplayTitleAndContent(false);
        }

        // 卡片展示前清理 markdown 语法残留（# 标题符、强调、引用、链接括号等），只留可读文本
        private static string StripHeading(string title)
        {
            return string.IsNullOrWhiteSpace(title) ? string.Empty : title.TrimStart('#').Trim();
        }

        private static string StripMarkdown(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            text = Regex.Replace(text, "^#{1,6}\\s*", string.Empty, RegexOptions.Multiline);
            text = Regex.Replace(text, "\\*\\*|__|==|~~|`", string.Empty);
            text = Regex.Replace(text, "^>\\s?", string.Empty, RegexOptions.Multiline);
            text = Regex.Replace(text, "!?\\[([^\\]]*)\\]\\([^)]*\\)", "$1");
            text = Regex.Replace(text, "^[-*+]\\s+", string.Empty, RegexOptions.Multiline);
            return text.Trim();
        }

        private async Task ShuffleAsync()
        {
            if (_refreshing)
            {
                return;
            }

            // Loading 指示覆盖整个刷新过程：重新拉取全库 + 洗牌，都是真实异步工作，不是摆设
            _refreshing = true;
            StateHasChanged();

            try
            {
                await LoadAsync();
                Shuffle();
            }
            finally
            {
                _refreshing = false;
            }
        }

        private void UpdateCols()
        {
            cols = BreakpointService.Breakpoint.MdAndUp ? 3 : 2;
        }

        private void HandleBreakpointChange(object? sender, MyBreakpointChangedEventArgs e)
        {
            if (!e.MdAndUpChanged)
            {
                return;
            }

            UpdateCols();
            InvokeAsync(StateHasChanged);
        }
    }
}
