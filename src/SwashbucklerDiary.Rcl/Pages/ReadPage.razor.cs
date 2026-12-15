using Masa.Blazor;
using Microsoft.AspNetCore.Components;
using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Essentials;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Rcl.Models;
using SwashbucklerDiary.Rcl.Services;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class ReadPage : ImportantComponentBase
    {
        private bool showDelete;

        private bool showMenu;

        private bool showShare;

        private bool showShareImage;

        private bool showExport;

        private bool enableMarkdown;

        private bool showSetPrivacy;

        private bool showHighlightSearch;

        private bool? showMoblieOutline = false;

        private bool privacyMode;

        private bool firstLineIndent;

        private bool taskListLineThrough;

        private bool outline;

        private bool rightOutline;

        private bool imageLazy;

        private bool afterFirstQuery;

        private bool highlightSearchAutofocus = true;

        private readonly string scrollContainerId = $"scroll-container-{Guid.NewGuid():N}";

        private string? search;

        private string scrollContainerSelector = string.Empty;

        private string? urlScheme;

        private string? diaryTimeFormat;

        private Guid? defaultTemplateId;

        private DiaryModel diary = new();

        // [[双链]] 解析产物：转换后的展示内容（不回写实体 Content，避免污染存储数据）
        private string? displayContent;

        private MarkdownPreview markdownPreview = default!;

        private ElementReference outlineElement;

        private List<DynamicListItem> menuItems = [];

        private List<DynamicListItem> shareItems = [];

        private List<DiaryModel> exportDiaries = [];

        private readonly string highlightSearchContainerClass = $"search-{Guid.NewGuid():N}";

        [Inject]
        private IDiaryService DiaryService { get; set; } = default!;

        [Inject]
        private IGlobalConfiguration GlobalConfiguration { get; set; } = default!;

        [Inject]
        private BreakpointService BreakpointService { get; set; } = default!;

        [Inject]
        private MasaBlazor MasaBlazor { get; set; } = default!;

        [Inject]
        private IDiaryHistoryService HistoryService { get; set; } = default!;

        [Inject]
        private IDiaryLinkService LinkService { get; set; } = default!;

        [Inject]
        private IDiaryBlockService BlockService { get; set; } = default!;

        [Parameter]
        public Guid Id { get; set; }

        [SupplyParameterFromQuery]
        public string? Query { get; set; }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            scrollContainerSelector = $"#{scrollContainerId}";
            LoadView();
            BreakpointService.BreakpointChanged += HandleBreakpointChange;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (firstRender)
            {
                await UpdateDiary();
                StateHasChanged();
                if (!enableMarkdown)
                {
                    await HandleFirstQuery();
                }
            }
        }

        protected override async ValueTask DisposeAsyncCore()
        {
            await base.DisposeAsyncCore();

            BreakpointService.BreakpointChanged -= HandleBreakpointChange;
        }

        // 从修改历史页还原后返回阅读页：重新拉取日记并刷新双链/嵌入渲染
        protected override async Task OnResume()
        {
            try
            {
                await UpdateDiary();
                StateHasChanged();
            }
            catch (Exception)
            {
                // 刷新失败保留当前展示
            }

            await base.OnResume();
        }

        protected override void ReadSettings()
        {
            base.ReadSettings();

            enableMarkdown = SettingService.Get(s => s.Markdown);
            showSetPrivacy = SettingService.Get(s => s.SetPrivacyDiary);
            firstLineIndent = SettingService.Get(s => s.FirstLineIndent);
            taskListLineThrough = SettingService.Get(s => s.TaskListLineThrough);
            outline = SettingService.Get(s => s.Outline);
            rightOutline = SettingService.Get(s => s.RigthOutline);
            urlScheme = SettingService.Get(s => s.UrlScheme);
            diaryTimeFormat = SettingService.Get(s => s.DiaryTimeFormat);
            imageLazy = SettingService.Get(s => s.ImageLazy);
            string defaultTemplateIdString = SettingService.Get(s => s.DefaultTemplateId);
            if (Guid.TryParse(defaultTemplateIdString, out var defaultTemplateId))
            {
                this.defaultTemplateId = defaultTemplateId;
            }

            privacyMode = SettingService.GetTemp(s => s.PrivacyMode);
        }

        private List<TagModel> Tags => diary.Tags ?? [];

        private bool IsTop => diary.Top;

        private bool IsPrivate => privacyMode;

        private bool ShowTitle => !string.IsNullOrEmpty(diary.Title);

        private bool ShowWeather => !string.IsNullOrEmpty(diary.Weather);

        private bool ShowMood => !string.IsNullOrEmpty(diary.Mood);

        private bool ShowLocation => !string.IsNullOrEmpty(diary.Location);

        private bool ShowAppBar => !showHighlightSearch;

        private string? WeatherIcon => GlobalConfiguration.GetWeatherIcon(diary.Weather!);

        private string? MoodIcon => GlobalConfiguration.GetMoodIcon(diary.Mood!);

        private string? WeatherText => I18n.T(diary.Weather);

        private string? MoodText => I18n.T(diary.Mood);

        private string? LocationText => diary.Location;

        private string TopText() => IsTop ? "Cancel top" : "Top";

        private string MarkdownText() => enableMarkdown ? "Text mode" : "Markdown mode";

        private string MarkdownIcon() => enableMarkdown ? "description" : "markdown";

        private string OutlineText() => outline ? "Hide outline" : "Display outline";

        private string DefaultTemplateText() => defaultTemplateId != diary.Id ? "Set as default template" : "Cancel default template";

        private string PrivateText() => IsPrivate ? "Cancel privacy" : "Set to private";

        private string PrivateIcon() => IsPrivate ? "lock_open" : "lock";

        private async Task UpdateDiary()
        {
            var diary = await DiaryService.FindAsync(Id);
            if (diary is null)
            {
                await NavigateToBack();
                return;
            }

            this.diary = diary;
            await BuildDisplayContentAsync();
        }

        // [[双链]] 渲染解析：全库构建 标题→Id 映射后把 [[标题]] 替换为站内链接；
        // 链接格式与「复制引用」一致，自动融入上游「引用情况」查询与站内跳转
        private async Task BuildDisplayContentAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(diary.Content) || !diary.Content.Contains("[["))
                {
                    displayContent = diary.Content;
                    return;
                }

                var all = await DiaryService.QueryDiariesAsync();
                var titleMap = WikiLinkHelper.BuildTitleMap(all);

                // 嵌入语法 ![[标题#^块]] 需要同步解析块内容：先异步取出用到的块，再交给同步 Transform
                var blockCache = new Dictionary<(Guid, string), string?>();
                if (diary.Content.Contains("![["))
                {
                    foreach (var token in WikiLinkHelper.ParseLinks(diary.Content))
                    {
                        if (!token.IsEmbed || string.IsNullOrEmpty(token.BlockId) || string.IsNullOrEmpty(token.Title))
                        {
                            continue;
                        }

                        if (titleMap.TryGetValue(token.Title, out var targetId))
                        {
                            var key = (targetId, token.BlockId!);
                            if (!blockCache.ContainsKey(key))
                            {
                                blockCache[key] = await BlockService.GetBlockContentAsync(targetId, token.BlockId!);
                            }
                        }
                    }
                }

                displayContent = WikiLinkHelper.Transform(
                    diary.Content,
                    titleMap,
                    urlScheme ?? SchemeConstants.XNote,
                    (targetId, blockId) => blockCache.TryGetValue((targetId, blockId), out var block) ? block : null);
            }
            catch (Exception)
            {
                // 解析失败不影响正文展示，退回原文
                displayContent = diary.Content;
            }
        }

        private void LoadView()
        {
            menuItems =
            [
                new(this, "Copy","content_copy", OnCopy),
                new(this, TopText,"vertical_align_top", OnTopping),
                new(this, "Export","mdi:mdi-export", OpenExportDialog),
                new(this, MarkdownText,MarkdownIcon, ()=> SettingChange(nameof(Setting.Markdown), ref enableMarkdown)),
                new(this, "Copy reference", "format_quote", CopyReference),
                new(this, "Copy link", "mdi:mdi-link-variant", CopyExternalLink),
                new(this, "Look up", "quick_reference_all", OpenSearch),
                new(this, "Referenced situation", "file_export", ReferencedSituation),
                new(this, "Revision history", "history", RevisionHistory),
                new(this, OutlineText, "format_list_bulleted", ()=> SettingChange(nameof(Setting.Outline), ref outline), ()=>enableMarkdown),
                new(this, DefaultTemplateText, "space_dashboard", SetDefaultTemplateAsync, ()=>diary.Template),
                new(this, PrivateText, PrivateIcon, DiaryPrivacyChanged,()=>privacyMode || showSetPrivacy)
            ];

            shareItems =
            [
                new(this, "Text sharing","description", ShareText),
                new(this, "Photo sharing","image", OpenShareImage),
            ];
        }

        private void OpenDeleteDialog()
        {
            showDelete = true;
            StateHasChanged();
        }

        private async Task HandleDelete()
        {
            showDelete = false;
            bool flag = await DiaryService.DeleteAsync(diary);
            if (flag)
            {
                await CleanupAuxiliaryAsync(diary.Id);
                await AlertService.SuccessAsync(I18n.T("Delete successfully"));
                await NavigateToBack();
            }
            else
            {
                await AlertService.ErrorAsync(I18n.T("Delete failed"));
            }
        }

        // 删除日记后清掉它名下的历史版本、块索引，并全量重建链接索引（其他日记指向它的链接退回未解析）
        private async Task CleanupAuxiliaryAsync(Guid diaryId)
        {
            try
            {
                await HistoryService.ClearAsync(diaryId);
                await BlockService.RemoveForDiaryAsync(diaryId);
                await LinkService.RebuildAllAsync();
            }
            catch (Exception)
            {
                // 清理失败不影响删除结果
            }
        }

        private void RevisionHistory()
        {
            To($"history/{diary.Id}");
        }

        private void ToWrite()
        {
            To($"write?DiaryId={Id}", false);
        }

        private async Task OnTopping()
        {
            diary.Top = !diary.Top;
            diary.UpdateTime = DateTime.Now;
            await DiaryService.UpdateAsync(diary, it => new { it.Top, it.UpdateTime });
            StateHasChanged();
        }

        private async Task OnCopy()
        {
            var content = diary.CreateCopyContent();
            await PlatformIntegration.SetClipboardAsync(content);
            await AlertService.SuccessAsync(I18n.T("Copy successfully"));
        }

        private async Task ShareText()
        {
            var content = diary.CreateCopyContent();
            await PlatformIntegration.ShareTextAsync(I18n.T("Share"), content);
            await HandleAchievements(Achievement.Share);
        }

        private void OpenShareImage()
        {
            showShare = false;
            showShareImage = true;
            StateHasChanged();
        }

        private Task SettingChange(string key, ref bool value)
        {
            value = !value;
            return SettingService.SetAsync(key, value);
        }

        private async Task DiaryPrivacyChanged()
        {
            await DiaryService.MovePrivacyDiaryAsync(diary, !privacyMode);
            if (privacyMode)
            {
                await AlertService.SuccessAsync(I18n.T("Removed from privacy mode"));
            }
            else
            {
                await AlertService.SuccessAsync(I18n.T("Moved to privacy mode"));
            }
        }

        private string CounterValue()
        {
            return $"{diary.GetWordCount()} {I18n.T("Word count unit")}";
        }

        private async Task OpenExportDialog()
        {
            var diary = await DiaryService.FindAsync(this.diary.Id); ;
            exportDiaries = [diary];
            showExport = true;
            StateHasChanged();
        }

        private async Task CopyReference()
        {
            // NavigationManager.Uri may not contain hash
            var hash = await JS.EvaluateJavascript<string>("window.location.hash");
            var text = diary.GetReferenceText(I18n, urlScheme, hash);
            await PlatformIntegration.SetClipboardAsync(text);
            await AlertService.SuccessAsync(I18n.T("Copy successfully"));
        }

        private async Task CopyExternalLink()
        {
            string text;
            var hash = await JS.EvaluateJavascript<string>("window.location.hash");
            if (PlatformIntegration.CurrentPlatform.OS == AppOperatingSystem.Browser)
            {
                text = NavigationManager.ToAbsoluteUri($"read/{Id}{hash}").ToString();
            }
            else
            {
                text = $"{urlScheme}://read/{Id}{hash}";
            }

            await PlatformIntegration.SetClipboardAsync(text);
            await AlertService.SuccessAsync(I18n.T("Copy successfully"));
        }

        private async Task HandleFirstQuery()
        {
            if (afterFirstQuery) return;
            afterFirstQuery = true;
            if (string.IsNullOrWhiteSpace(Query)) return;

            await Task.Delay(500);
            search = Query;
            highlightSearchAutofocus = false;
            showHighlightSearch = true;
            StateHasChanged();
        }

        private void OpenSearch()
        {
            highlightSearchAutofocus = true;
            showHighlightSearch = true;
        }

        private async Task ReferencedSituation()
        {
            // 走链接索引（DiaryLinkModel）：保存时已提取 [[标题]] 与 read/{id} 引用，无需每次全表扫正文
            await LinkService.EnsureIndexAsync();
            var ids = await LinkService.GetBacklinkDiaryIdsAsync(diary.Id);
            bool exist = ids.Count > 0;
            if (!exist)
            {
                if (diary.Template)
                {
                    await AlertService.InfoAsync(I18n.T("This template is not referenced"));
                }
                else
                {
                    await AlertService.InfoAsync(I18n.T("This diary is not referenced"));
                }
            }
            else
            {
                To($"referencedDetails/{diary.Id}");
            }
        }

        private async Task SetDefaultTemplateAsync()
        {
            if (defaultTemplateId == diary.Id)
            {
                defaultTemplateId = null;
                await SettingService.RemoveAsync(it => it.DefaultTemplateId);
            }
            else
            {
                defaultTemplateId = diary.Id;
                await SettingService.SetAsync(it => it.DefaultTemplateId, defaultTemplateId.ToString());
            }
        }

        private void HandleBreakpointChange(object? sender, MyBreakpointChangedEventArgs e)
        {
            if (!e.MdAndUpChanged)
            {
                return;
            }

            InvokeAsync(StateHasChanged);
        }
    }
}
