using Masa.Blazor;
using Microsoft.AspNetCore.Components;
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

        [Inject]
        private IDiaryService DiaryService { get; set; } = default!;

        [Inject]
        private BreakpointService BreakpointService { get; set; } = default!;

        private DateOnly SelectedDate
        {
            get => GetValue(DateOnly.FromDateTime(DateTime.Now));
            set => SetValue(value);
        }

        private int CurrentYear => DateTime.Now.Year;

        private string CountText
        {
            get
            {
                int count = Groups.Sum(it => it.Diaries.Count);
                return I18n.T("{0} diaries", count);
            }
        }

        private List<OnThisDayGroup> Groups
        {
            get
            {
                var past = allDiaries
                    .Where(it => it.CreateTime.Month == SelectedDate.Month
                        && it.CreateTime.Day == SelectedDate.Day
                        && it.CreateTime.Year < CurrentYear)
                    .OrderByDescending(it => it.CreateTime.Year)
                    .ThenBy(it => it.CreateTime.TimeOfDay)
                    .ToList();

                return past
                    .GroupBy(it => it.CreateTime.Year)
                    .Select(g => new OnThisDayGroup()
                    {
                        Year = g.Key,
                        Label = $"{I18n.T("{0} years ago", CurrentYear - g.Key)} · {g.Key}",
                        Diaries = g.ToList(),
                    })
                    .ToList();
            }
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
            // 个人日记量级下全量查询后在内存按月日过滤（与日历页同款做法，天然排除模板与隐私库隔离）
            allDiaries = await DiaryService.QueryDiariesAsync();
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

            public string Label { get; set; } = string.Empty;

            public List<DiaryModel> Diaries { get; set; } = [];
        }
    }
}
