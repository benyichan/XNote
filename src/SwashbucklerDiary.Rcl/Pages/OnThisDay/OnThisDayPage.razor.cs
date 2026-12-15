using Masa.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Services;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class OnThisDayPage : ImportantComponentBase
    {
        private bool showDatePicker;

        private bool afterFirstLoad;

        private int cols = 2;

        private readonly string scrollContainerId = $"scroll-container-{Guid.NewGuid():N}";

        private string scrollContainerSelector = string.Empty;

        private List<DiaryModel> allDiaries = [];

        // 按「所选日期」过滤分组的结果缓存：只在日期变化或数据重新加载时重建，而不是每次渲染都全量过滤 + 本地化
        private List<OnThisDayGroup> groups = [];

        [Inject]
        private IDiaryService DiaryService { get; set; } = default!;

        [Inject]
        private BreakpointService BreakpointService { get; set; } = default!;

        [Inject]
        private ILogger<OnThisDayPage> Logger { get; set; } = default!;

        private DateOnly SelectedDate
        {
            get => GetValue(DateOnly.FromDateTime(DateTime.Now));
            set
            {
                SetValue(value);
                RebuildGroups();
            }
        }

        private int CurrentYear => DateTime.Now.Year;

        private string CountText
        {
            get
            {
                int count = groups.Sum(it => it.Diaries.Count);
                return I18n.T("{0} diaries", count);
            }
        }

        // 标签随当前语言实时计算（语言切换后无需重建分组也能生效）
        private string GroupLabel(OnThisDayGroup group)
        {
            return $"{I18n.T("{0} years ago", CurrentYear - group.Year)} · {group.Year}";
        }

        private void RebuildGroups()
        {
            var date = SelectedDate;
            int currentYear = CurrentYear;
            groups = allDiaries
                .Where(it => it.CreateTime.Month == date.Month
                    && it.CreateTime.Day == date.Day
                    && it.CreateTime.Year < currentYear)
                .OrderByDescending(it => it.CreateTime.Year)
                .ThenBy(it => it.CreateTime.TimeOfDay)
                .GroupBy(it => it.CreateTime.Year)
                .Select(g => new OnThisDayGroup()
                {
                    Year = g.Key,
                    Diaries = g.ToList(),
                })
                .ToList();
        }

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
                afterFirstLoad = true;
                StateHasChanged();
            }
        }

        protected override async Task OnResume()
        {
            await LoadAsync();
            await base.OnResume();
        }

        protected override void RegisterWatchers(PropertyWatcher watcher)
        {
            base.RegisterWatchers(watcher);

            watcher.Watch<DateOnly>(nameof(SelectedDate), () => StateHasChanged(), immediate: false);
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
                // 个人日记量级下全量查询后在内存按月日过滤（与日历页同款做法，天然排除模板与隐私库隔离）
                allDiaries = await DiaryService.QueryDiariesAsync();
            }
            catch (Exception e)
            {
                Logger.LogError(e, "On this day load fail");
            }

            RebuildGroups();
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

        private class OnThisDayGroup
        {
            public int Year { get; set; }

            public List<DiaryModel> Diaries { get; set; } = [];
        }
    }
}
