using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Services;
using SwashbucklerDiary.Shared;
using System.Text.RegularExpressions;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class DiaryHistoryPage : ImportantComponentBase
    {
        private readonly string scrollContainerId = $"scroll-container-{Guid.NewGuid():N}";

        private string scrollContainerSelector = string.Empty;

        private bool loading = true;

        private bool showRestore;

        private Guid? expandedId;

        private List<DiaryHistoryModel> histories = [];

        private readonly Dictionary<Guid, string> contents = [];

        private DiaryHistoryModel? pendingRestore;

        [Parameter]
        public Guid Id { get; set; }

        [Inject]
        private IDiaryService DiaryService { get; set; } = default!;

        [Inject]
        private IDiaryHistoryService HistoryService { get; set; } = default!;

        [Inject]
        private IDiaryLinkService LinkService { get; set; } = default!;

        [Inject]
        private IDiaryBlockService BlockService { get; set; } = default!;

        [Inject]
        private IMediaResourceManager MediaResourceManager { get; set; } = default!;

        [Inject]
        private ILogger<DiaryHistoryPage> Logger { get; set; } = default!;

        protected override void OnInitialized()
        {
            base.OnInitialized();

            scrollContainerSelector = $"#{scrollContainerId}";
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (firstRender)
            {
                await LoadAsync();
                StateHasChanged();
            }
        }

        private async Task LoadAsync()
        {
            loading = true;
            try
            {
                histories = await HistoryService.GetHistoriesAsync(Id);
                contents.Clear();
                foreach (var history in histories)
                {
                    contents[history.Id] = await HistoryService.GetContentAsync(history);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e, "Load diary history fail");
                histories = [];
            }
            finally
            {
                loading = false;
            }
        }

        private void ToggleExpand(Guid historyId)
        {
            expandedId = expandedId == historyId ? null : historyId;
        }

        private string GetLengthText(DiaryHistoryModel item)
        {
            int length = contents.TryGetValue(item.Id, out var content) ? content.Length : item.ContentLength;
            return $"{length} {I18n.T("Word count unit")}";
        }

        private string GetExcerpt(DiaryHistoryModel item)
        {
            if (!contents.TryGetValue(item.Id, out var content) || string.IsNullOrEmpty(content))
            {
                return string.Empty;
            }

            if (expandedId == item.Id)
            {
                return content;
            }

            string text = StripMarkdown(content);
            return text.Length <= 180 ? text : text[..180] + "…";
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
            return text.Trim();
        }

        private void OnRestore(DiaryHistoryModel item)
        {
            pendingRestore = item;
            showRestore = true;
        }

        private async Task ConfirmRestore()
        {
            showRestore = false;
            var history = pendingRestore;
            pendingRestore = null;
            if (history is null)
            {
                return;
            }

            try
            {
                var diary = await DiaryService.FindAsync(Id);
                if (diary is null)
                {
                    await AlertService.ErrorAsync(I18n.T("Restore failed"));
                    return;
                }

                string content = contents.TryGetValue(history.Id, out var cached) && !string.IsNullOrEmpty(cached)
                    ? cached
                    : await HistoryService.GetContentAsync(history);
                if (string.IsNullOrEmpty(content))
                {
                    await AlertService.ErrorAsync(I18n.T("Restore failed"));
                    return;
                }

                // 还原前先把当前版本强制记入历史，避免误操作丢内容
                await HistoryService.RecordAsync(diary.Id, diary.Title, diary.Content, force: true);

                diary.Title = history.Title;
                diary.Content = content;
                diary.UpdateTime = DateTime.Now;
                diary.Resources = MediaResourceManager.GetDiaryResources(diary.Content);

                bool isSuccess = await DiaryService.UpdateIncludesAsync(diary);
                if (!isSuccess)
                {
                    await AlertService.ErrorAsync(I18n.T("Restore failed"));
                    return;
                }

                // 内容/标题变了：重建块索引并全量重建链接索引，阅读页与图谱立即生效
                await BlockService.RebuildForDiaryAsync(diary.Id, diary.Content);
                await LinkService.RebuildAllAsync();

                await AlertService.SuccessAsync(I18n.T("Restore successfully"));
                await NavigateToBack();
            }
            catch (Exception e)
            {
                Logger.LogError(e, "Restore diary history fail");
                await AlertService.ErrorAsync(I18n.T("Restore failed"));
            }
        }
    }
}
