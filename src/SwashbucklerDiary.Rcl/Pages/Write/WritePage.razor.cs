using Masa.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Essentials;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Rcl.Models;
using SwashbucklerDiary.Rcl.Services;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class WritePage : ImportantComponentBase
    {
        private static readonly string cssHref = $"_content/{Rcl.Essentials.StaticWebAssets.RclAssemblyName}/css/extend/masa-blazor-extend-enqueued-snackbars-write.css";

        private bool showMenu;

        private bool showSelectTag;

        private bool showWeather;

        private bool showMood;

        private bool showLocation;

        private bool showDate;

        private bool showTime;

        private bool showTemplate;

        private bool enableTitle;

        private bool enableMarkdown = true;

        private bool overlay;

        private bool autofocus = true;

        private bool launchActivation;

        private bool showIconText;

        private bool showOtherInfo;

        private bool waitSelectTemplate = true;

        private bool outline;

        private bool? showMoblieOutline = false;

        private int editAutoSave;

        private UseTemplateKind useTemplateMethod;

        private bool selectTemplateWhenCreate;

        private bool showReference;

        private string? diaryTimeFormat;

        private Guid? defaultTemplateId;

        private string? diaryInsertTimeFormat;

        private string? urlScheme;

        private PeriodicTimer? timer;

        // 自动保存（PeriodicTimer）、切后台（Stopped）、返回（HistoryAction）会并发触发保存，串行化避免交错写库与误删
        private readonly SemaphoreSlim saveLock = new(1, 1);

        private MarkdownEdit markdownEdit = default!;

        private TextareaEdit textareaEdit = default!;

        private List<DynamicListItem> menuItems = [];

        private DiaryEditMode diaryEditMode = DiaryEditMode.Add;

        private DiaryModel diary = new()
        {
            Tags = [],
            Resources = []
        };

        private List<TagModel> tags = [];

        [Inject]
        private IDiaryService DiaryService { get; set; } = default!;

        [Inject]
        private ITagService TagService { get; set; } = default!;

        [Inject]
        private IGlobalConfiguration GlobalConfiguration { get; set; } = default!;

        [Inject]
        private IAppLifecycle AppLifecycle { get; set; } = default!;

        [Inject]
        private IMediaResourceManager MediaResourceManager { get; set; } = default!;

        [Inject]
        private BreakpointService BreakpointService { get; set; } = default!;

        [Inject]
        private ILogger<WritePage> Logger { get; set; } = default!;

        [Inject]
        private IDiaryHistoryService HistoryService { get; set; } = default!;

        [Inject]
        private IDiaryLinkService LinkService { get; set; } = default!;

        [Inject]
        private IDiaryBlockService BlockService { get; set; } = default!;

        // 最近一次成功落库的 Title/Content 快照：自动保存时内容未变则跳过历史快照与索引重建
        private string? lastSavedSnapshot;

        [SupplyParameterFromQuery]
        private Guid? TagId { get; set; }

        [SupplyParameterFromQuery]
        private Guid? DiaryId { get; set; }

        [SupplyParameterFromQuery]
        private DateOnly? CreateDate { get; set; }

        [SupplyParameterFromQuery]
        private bool Template { get; set; }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            LoadView();
            AppLifecycle.Stopped += LeaveAppSaveDiary;
            AppLifecycle.Resumed += ResumeApp;
            AppLifecycle.Activated += HandleActivated;
            NavigateController.AddHistoryAction(LeavePageSaveDiary, false);
            BreakpointService.BreakpointChanged += HandleBreakpointChange;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (firstRender)
            {
                await InitDiary();
                await InitTags();
                await InitTemplate();

                InitCreateTime();
                StateHasChanged();

                _ = CreateTimer();
            }
        }

        protected override async ValueTask DisposeAsyncCore()
        {
            await base.DisposeAsyncCore();

            AppLifecycle.Stopped -= LeaveAppSaveDiary;
            AppLifecycle.Resumed -= ResumeApp;
            AppLifecycle.Activated -= HandleActivated;
            BreakpointService.BreakpointChanged -= HandleBreakpointChange;
            timer?.Dispose();
        }

        protected override void ReadSettings()
        {
            base.ReadSettings();

            enableTitle = SettingService.Get(s => s.Title);
            enableMarkdown = SettingService.Get(s => s.Markdown);
            editAutoSave = SettingService.Get(s => s.EditAutoSave);
            showIconText = SettingService.Get(s => s.DiaryIconText);
            showOtherInfo = SettingService.Get(s => s.OtherInfo);
            useTemplateMethod = (UseTemplateKind)SettingService.Get(it => it.UseTemplateMethod);
            selectTemplateWhenCreate = SettingService.Get(it => it.SelectTemplateWhenCreate);
            outline = SettingService.Get(it => it.Outline);
            diaryTimeFormat = SettingService.Get(it => it.DiaryTimeFormat);
            urlScheme = SettingService.Get(s => s.UrlScheme);
            string defaultTemplateIdString = SettingService.Get(s => s.DefaultTemplateId);
            if (Guid.TryParse(defaultTemplateIdString, out var defaultTemplateId))
            {
                this.defaultTemplateId = defaultTemplateId;
            }

            diaryInsertTimeFormat = SettingService.Get(it => it.DiaryInsertTimeFormat);
        }

        private List<TagModel> SelectedTags
        {
            get => diary.Tags!;
            set => diary.Tags = value;
        }

        private DateOnly SelectedDate
        {
            get => DateOnly.FromDateTime(diary.CreateTime);
            set => diary.CreateTime = value.ToDateTime(SelectedTime);
        }

        private TimeOnly SelectedTime
        {
            get => TimeOnly.FromDateTime(diary.CreateTime);
            set => diary.CreateTime = SelectedDate.ToDateTime(value);
        }

        private string WeatherIcon => GetWeatherIcon(diary.Weather);

        private string MoodIcon => GetMoodIcon(diary.Mood);

        private string WeatherText =>
            string.IsNullOrEmpty(diary.Weather) ? I18n.T("Weather")! : I18n.T(diary.Weather)!;

        private string MoodText =>
            string.IsNullOrEmpty(diary.Mood) ? I18n.T("Mood")! : I18n.T(diary.Mood)!;

        private string LocationText =>
            string.IsNullOrEmpty(diary.Location) ? I18n.T("Location") : diary.Location;

        private string TitleSwitchText() => enableTitle ? "Close title" : "Open title";

        private string MarkdownSwitchText() => enableMarkdown ? "Text mode" : "Markdown mode";

        private string MarkdownSwitchIcon() => enableMarkdown ? "description" : "markdown";

        private string OtherInfoSwitchText() => showOtherInfo ? "Hide other information" : "Display other information";

        private string TemplateSwitchText() => diary.Template ? "Switch to Diary" : "Switch to Template";

        private string TemplateSwitchIcon() => diary.Template ? "book" : "space_dashboard";

        private string OutlineText() => outline ? "Hide outline" : "Display outline";

        private async Task InitTags()
        {
            tags = await TagService.QueryAsync();

            if (DiaryId is not null || TagId is not Guid tagId)
            {
                return;
            }

            var tag = tags.Find(it => it.Id == tagId);
            if (tag is null)
            {
                return;
            }

            SelectedTags.Add(tag);
        }

        private async Task InitDiary()
        {
            if (DiaryId is not Guid diaryId)
            {
                return;
            }

            diaryEditMode = DiaryEditMode.Update;
            var diary = await DiaryService.FindAsync(diaryId);
            if (diary is null)
            {
                return;
            }

            this.diary = diary;
            lastSavedSnapshot = BuildSnapshot(diary);
        }

        private void InitCreateTime()
        {
            if (DiaryId is not null || CreateDate is not DateOnly createDate)
            {
                return;
            }

            SelectedDate = createDate;
        }

        private async Task InitTemplate()
        {
            waitSelectTemplate = false;

            if (DiaryId is not null)
            {
                return;
            }

            if (Template)
            {
                this.diary.Template = true;
                return;
            }

            if (this.defaultTemplateId is Guid defaultTemplateId)
            {
                var template = await DiaryService.FindAsync(defaultTemplateId);
                if (template is not null && template.Template)
                {
                    await UseTemplate(template, UseTemplateKind.Cover);
                    return;
                }
            }

            if (selectTemplateWhenCreate)
            {
                waitSelectTemplate = true;
                showTemplate = true;
                autofocus = false;
            }
        }

        private void LoadView()
        {
            menuItems =
            [
                new(this, TitleSwitchText, "title", ()=> SettingChange(nameof(Setting.Title), ref enableTitle)),
                new(this, MarkdownSwitchText, MarkdownSwitchIcon, ()=> SettingChange(nameof(Setting.Markdown), ref enableMarkdown)),
                new(this, OtherInfoSwitchText, "info", ()=> SettingChange(nameof(Setting.OtherInfo), ref showOtherInfo)),
                new(this, TemplateSwitchText, TemplateSwitchIcon, ()=> diary.Template = !diary.Template),
                new(this, "Reference diary", "format_quote", ()=> showReference = true),
                new(this, OutlineText, "format_list_bulleted", ()=> SettingChange(nameof(Setting.Outline), ref outline), ()=>enableMarkdown),
            ];
        }

        private void RemoveSelectedTag(TagModel tag)
        {
            int index = SelectedTags.IndexOf(tag);
            if (index > -1)
            {
                SelectedTags.RemoveAt(index);
            }
        }

        private async void LeaveAppSaveDiary()
        {
            timer?.Dispose();
            try
            {
                await SaveDiaryAsync(true);
            }
            catch (Exception e)
            {
                Logger.LogError(e, "LeaveAppSaveDiary");
            }
        }

        private async Task LeavePageSaveDiary()
        {
            NavigateController.RemoveHistoryAction(LeavePageSaveDiary);
            timer?.Dispose();
            try
            {
                await SaveDiaryAsync();
            }
            catch (Exception e)
            {
                Logger.LogError(e, "LeavePageSaveDiary");
            }
        }

        private void ResumeApp()
        {
            _ = CreateTimer();
        }

        private async Task SaveDiaryAsync(bool background = false)
        {
            await saveLock.WaitAsync();
            try
            {
                if (enableMarkdown)
                {
                    // 编辑器尚未就绪时 GetValueAsync 返回 null，此时绝不能把 null 当作"用户清空了内容"，
                    // 否则 Update 模式会进入删除分支把已有日记删掉；跳过本次保存，等下一轮自动保存
                    if (markdownEdit is null || !markdownEdit.IsInitialized)
                    {
                        return;
                    }

                    if (!background)
                    {
                        overlay = true;
                        await InvokeAsync(StateHasChanged);
                    }

                    try
                    {
                        // https://github.com/Vanessa219/vditor/issues/1307
                        // https://github.com/Vanessa219/vditor/issues/574
                        await Task.Delay(120);
                        string? content = await markdownEdit.GetValueAsync();
                        if (content is null)
                        {
                            return;
                        }

                        diary.Content = content;
                    }
                    finally
                    {
                        if (!background)
                        {
                            overlay = false;
                            await InvokeAsync(StateHasChanged);
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(diary.Content))
                {
                    if (diaryEditMode == DiaryEditMode.Update)
                    {
                        // 删除成功后再切换为 Add 模式，避免删除失败时下一次保存重复插入
                        bool isDeleted = await DiaryService.DeleteAsync(diary);
                        if (isDeleted)
                        {
                            diaryEditMode = DiaryEditMode.Add;
                            lastSavedSnapshot = null;
                            await CleanupAuxiliaryAsync(diary.Id);
                        }
                    }

                    return;
                }

                diary.Resources = MediaResourceManager.GetDiaryResources(diary.Content);
                diary.UpdateTime = DateTime.Now;
                string snapshot = BuildSnapshot(diary);
                if (diaryEditMode == DiaryEditMode.Add)
                {
                    diaryEditMode = DiaryEditMode.Update;
                    bool isSuccess = await DiaryService.AddAsync(diary);

                    if (!isSuccess)
                    {
                        await AlertService.ErrorAsync(I18n.T("Add failed"));
                    }
                    else
                    {
                        _ = HandleAchievements(background, DiaryEditMode.Add);
                        // 新增日记可能让别的日记里早已写下的 [[标题]] 变得可解析：全量重建链接索引
                        await IndexDiaryAsync(diary, true);
                        lastSavedSnapshot = snapshot;
                    }
                }
                else
                {
                    bool changed = lastSavedSnapshot is null || lastSavedSnapshot != snapshot;
                    bool titleChanged = false;
                    if (changed)
                    {
                        // 覆盖前把库里的旧版本记入修改历史（60 秒节流 + 同 hash 去重由服务内部处理）
                        titleChanged = await RecordHistoryBeforeUpdateAsync(diary);
                    }

                    bool isSuccess = await DiaryService.UpdateIncludesAsync(diary);
                    if (!isSuccess)
                    {
                        await AlertService.ErrorAsync(I18n.T("Change failed"));
                    }
                    else
                    {
                        _ = HandleAchievements(background, DiaryEditMode.Update);
                        if (changed)
                        {
                            // 标题变了会影响全库 [[标题]] 解析；只改正文时重建本篇即可
                            await IndexDiaryAsync(diary, titleChanged);
                            lastSavedSnapshot = snapshot;
                        }
                    }
                }
            }
            finally
            {
                saveLock.Release();
            }
        }

        private static string BuildSnapshot(DiaryModel diary)
        {
            return (diary.Title ?? string.Empty) + "\u0001" + (diary.Content ?? string.Empty);
        }

        // 保存覆盖前：读库里旧版本，与即将写入的内容不同则记一条历史快照；返回标题是否发生变化
        private async Task<bool> RecordHistoryBeforeUpdateAsync(DiaryModel newDiary)
        {
            try
            {
                var old = await DiaryService.FindAsync(newDiary.Id);
                if (old is null)
                {
                    return false;
                }

                if (old.Title == newDiary.Title && old.Content == newDiary.Content)
                {
                    return false;
                }

                await HistoryService.RecordAsync(old.Id, old.Title, old.Content);
                return old.Title != newDiary.Title;
            }
            catch (Exception e)
            {
                Logger.LogWarning(e, "Record history before update fail");
                return false;
            }
        }

        // 保存成功后：重建该日记的块索引与链接索引（异常在服务内消化，不阻断保存）
        // rebuildAllLinks = true 时全量重建链接索引（新增 / 标题变化会影响别的日记的 [[标题]] 解析）
        private async Task IndexDiaryAsync(DiaryModel savedDiary, bool rebuildAllLinks = false)
        {
            try
            {
                await BlockService.RebuildForDiaryAsync(savedDiary.Id, savedDiary.Content);
                if (rebuildAllLinks)
                {
                    await LinkService.RebuildAllAsync();
                }
                else
                {
                    await LinkService.RebuildForDiaryAsync(savedDiary);
                }
            }
            catch (Exception e)
            {
                Logger.LogWarning(e, "Index diary fail");
            }
        }

        private async Task CleanupAuxiliaryAsync(Guid diaryId)
        {
            try
            {
                await HistoryService.ClearAsync(diaryId);
                await BlockService.RemoveForDiaryAsync(diaryId);
                // 删除日记后全量重建链接索引：其他日记里指向它的链接退回未解析状态
                await LinkService.RebuildAllAsync();
            }
            catch (Exception e)
            {
                Logger.LogWarning(e, "Cleanup diary auxiliary fail");
            }
        }

        private void HandleBreakpointChange(object? sender, BreakpointChangedEventArgs e)
        {
            StateHasChanged();
        }

        private string GetWeatherIcon(string? key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return "sunny";
            }

            return GlobalConfiguration.GetWeatherIcon(key);
        }

        private string GetMoodIcon(string? key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return "mdi:mdi-emoticon-happy-outline";
            }

            return GlobalConfiguration.GetMoodIcon(key);
        }

        private string CounterValue()
        {
            return $"{diary.GetWordCount()} {I18n.T("Word count unit")}";
        }

        private async Task HandleAchievements(bool background, DiaryEditMode diaryEditMode)
        {
            List<string> messages = [];
            if (diaryEditMode == DiaryEditMode.Add)
            {
                var messages1 = await AchievementService.UpdateUserState(Achievement.Diary);
                messages.AddRange(messages1);
            }

            if (!background)
            {
                var alldiaries = await DiaryService.QueryDiariesAsync();
                var wordCount = alldiaries.GetWordCount();
                var messages2 = await AchievementService.UpdateUserState(Achievement.Word, wordCount);
                messages.AddRange(messages2);
                await AlertAchievements(messages);
            }
        }

        private Task SettingChange(string key, ref bool value)
        {
            value = !value;
            return SettingService.SetAsync(key, value);
        }

        private async Task InsertTimestamp()
        {
            string dateTimeNow = DateTime.Now.ToString(diaryInsertTimeFormat);
            await InsertValueAsync(dateTimeNow);
        }

        private async Task InsertValueAsync(string value)
        {
            if (enableMarkdown)
            {
                await markdownEdit.InsertValueAsync(value);
            }
            else
            {
                await textareaEdit.InsertValueAsync(value);
            }
        }

        private async Task CreateTimer()
        {
            if (editAutoSave == 0)
            {
                return;
            }

            timer = new PeriodicTimer(TimeSpan.FromSeconds(editAutoSave));
            while (await timer.WaitForNextTickAsync())
            {
                try
                {
                    await SaveDiaryAsync(true);
                }
                catch (Exception e)
                {
                    // 单次自动保存失败不应终止后续定时器循环
                    Logger.LogError(e, "Auto save diary fail");
                }
            }
        }

        private async Task HandleAppActivation()
        {
            if (launchActivation)
            {
                return;
            }

            launchActivation = true;
            var args = AppLifecycle.ActivationArguments;
            await HandleActivatedAsync(args);
            AppLifecycle.ActivationArguments = null;
        }

        private void HandleActivated(ActivationArguments? args)
        {
            _ = HandleActivatedAsync(args);
        }

        private async Task HandleActivatedAsync(ActivationArguments? args)
        {
            if (args is null || args.Data is null)
            {
                return;
            }

            if (args.Kind == AppActivationKind.Share)
            {
                await HandleShare((ShareActivationArguments)args.Data);
            }
        }

        private async Task HandleShare(ShareActivationArguments? args)
        {
            if (args is null || args.Data is null)
            {
                return;
            }

            AlertService.StartLoading();

            try
            {
                string? insertContent = null;
                if (args.Kind == ShareActivationKind.Text)
                {
                    insertContent = args.Data as string;
                }
                else if (args.Kind == ShareActivationKind.FilePaths)
                {
                    var filePaths = (List<string?>)args.Data;
                    insertContent = await MediaResourceManager.CreateMediaFilesInsertContentAsync(filePaths);
                }

                if (insertContent is not null)
                {
                    await InsertValueAsync(insertContent);
                }
            }
            finally
            {
                AlertService.StopLoading();
            }
        }

        private Task UseTemplate(DiaryModel template)
            => UseTemplate(template, this.useTemplateMethod);

        private async Task UseTemplate(DiaryModel template, UseTemplateKind useTemplateMethod)
        {
            showTemplate = false;

            if (useTemplateMethod == UseTemplateKind.Cover)
            {
                diary.Title = template.Title;
                diary.Content = template.Content;
                diary.Weather = template.Weather;
                diary.Mood = template.Mood;
                diary.Location = template.Location;
                diary.Tags = [.. template.Tags ?? []];
            }
            else if (useTemplateMethod == UseTemplateKind.Insert)
            {
                if (!string.IsNullOrEmpty(template.Content))
                {
                    await InsertValueAsync(template.Content);
                }

                diary.Tags = (diary.Tags ?? []).Union(template.Tags ?? []).ToList();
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

        private async Task InsertReferenceAsync(DiaryModel value)
        {
            showReference = false;
            var text = value.GetReferenceText(I18n, urlScheme);
            await InsertValueAsync(text);
        }
    }
}
