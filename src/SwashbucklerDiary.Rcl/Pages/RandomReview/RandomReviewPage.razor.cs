using Masa.Blazor;
using Microsoft.AspNetCore.Components;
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
                afterFirstLoad = true;
                StateHasChanged();
            }
        }

        protected override async Task OnResume()
        {
            await LoadAsync();
            Shuffle();
            await base.OnResume();
        }

        protected override async ValueTask DisposeAsyncCore()
        {
            await base.DisposeAsyncCore();

            BreakpointService.BreakpointChanged -= HandleBreakpointChange;
        }

        private async Task LoadAsync()
        {
            // 全量查询后内存随机（与某年今日同款做法，天然排除隐私库隔离；模板在 Shuffle 时排除）
            allDiaries = await DiaryService.QueryDiariesAsync();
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
            _refreshing = true;
            try
            {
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
