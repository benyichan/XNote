using Masa.Blazor;
using Microsoft.AspNetCore.Components;
using SwashbucklerDiary.Rcl.Essentials;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Rcl.Services;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Components
{
    public partial class ShareImageDialog : DialogComponentBase
    {
        private bool showOptions;

        private bool _saving;

        private string theme = "flomo";

        private StringNumber? themeValue = "flomo";

        private string palette = "teal";

        private StringNumber? paletteValue = "teal";

        private bool showDate = true;

        private bool showMeta = true;

        private bool showTags = true;

        private bool showFooter = true;

        private bool enableMarkdown;

        private Dictionary<string, object>? _previewOptions;

        private readonly string cardClass = $"share-image-card-{Guid.NewGuid():N}";

        private static readonly (string Id, string Name)[] Themes =
        [
            ("flomo", "Flomo"),
            ("quote", "Quote"),
            ("archival", "Archival"),
            ("paper", "Paper"),
            ("gallery", "Gallery"),
            ("night", "Night"),
        ];

        // 文字配色方案：flomo 品牌青绿为基础，衍生靛蓝与琥珀
        private static readonly (string Id, string Name)[] Palettes =
        [
            ("teal", "Teal"),
            ("indigo", "Indigo"),
            ("amber", "Amber"),
        ];

        private int diaryCount;

        private string nickname = string.Empty;

        [Inject]
        private IDiaryService DiaryService { get; set; } = default!;

        [Inject]
        private IGlobalConfiguration GlobalConfiguration { get; set; } = default!;

        [Inject]
        private IPlatformIntegration PlatformIntegration { get; set; } = default!;

        [Inject]
        private IMediaResourceManager MediaResourceManager { get; set; } = default!;

        [Inject]
        private IScreenshot ScreenshotService { get; set; } = default!;

        [Parameter]
        public DiaryModel Value { get; set; } = new();

        private DiaryModel diary => Value;

        private bool IsArchival => theme == "archival";

        private bool IsQuote => theme == "quote";

        private string ArchivalDate => diary.CreateTime.ToString("MM/dd");

        private string QuoteDate => diary.CreateTime.ToString("yyyy-MM-dd");

        private string ChapterText => $"Chapter. {diaryCount}";

        private string FooterName => string.IsNullOrWhiteSpace(nickname) ? "XNote" : nickname;

        private string cardThemeClass => $"sic--{theme}";

        private List<TagModel> Tags => diary.Tags ?? [];

        private string DateText
        {
            get
            {
                string date = diary.CreateTime.ToString("yyyy.MM.dd HH:mm");
                string week = I18n.ToWeek(diary.CreateTime);
                return $"{date} {week}";
            }
        }

        private List<string> MetaItems
        {
            get
            {
                List<string> items = [];
                if (!string.IsNullOrEmpty(diary.Weather))
                {
                    items.Add(I18n.T(diary.Weather));
                }

                if (!string.IsNullOrEmpty(diary.Mood))
                {
                    items.Add(I18n.T(diary.Mood));
                }

                if (!string.IsNullOrEmpty(diary.Location))
                {
                    items.Add(diary.Location);
                }

                return items;
            }
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            enableMarkdown = SettingService.Get(s => s.Markdown);
            nickname = SettingService.Get(s => s.NickName);
            // 与 App 本体保持一致：初始配色读全局设置
            var paletteSetting = SettingService.Get(s => s.TextColorPalette);
            if (!string.IsNullOrWhiteSpace(paletteSetting))
            {
                palette = paletteSetting;
                paletteValue = paletteSetting;
            }
            BuildPreviewOptions();
        }

        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();

            // Chapter 序号：当前库日记总数（flomo 同款「本章页码」）
            var all = await DiaryService.QueryDiariesAsync();
            diaryCount = all.Count;
        }

        protected override void OnParametersSet()
        {
            base.OnParametersSet();

            BuildPreviewOptions();
        }

        private void BuildPreviewOptions()
        {
            string mode = theme == "night" ? "dark" : "light";
            _previewOptions = new()
            {
                ["mode"] = mode,
                ["theme"] = new Dictionary<string, object?>()
                {
                    { "current", mode },
                    { "path", $"_content/{StaticWebAssets.RclAssemblyName}/npm/vditor@3.11.2/dist/css/content-theme" }
                },
                ["markdown"] = new Dictionary<string, object?>()
                {
                    ["linkBase"] = MediaResourceManager.MarkdownLinkBase,
                    ["imgPathAllowSpace"] = true
                },
            };
        }

        private void HandleThemeValueChanged(StringNumber? value)
        {
            themeValue = value;
            if (value is null)
            {
                return;
            }

            theme = value.ToString();
            BuildPreviewOptions();
        }

        private void HandlePaletteValueChanged(StringNumber? value)
        {
            paletteValue = value;
            if (value is null)
            {
                return;
            }

            palette = value.ToString();
            // 写回全局设置：App 本体界面与导出保持一致
            _ = SettingService.SetAsync(s => s.TextColorPalette, palette);
        }

        private async Task CaptureAsync()
        {
            var filePath = await ScreenshotService.CaptureAsync($".{cardClass}", 2);
            if (string.IsNullOrEmpty(filePath))
            {
                await AlertService.ErrorAsync(I18n.T("Export failed"));
                return;
            }

            string fileName = $"XNote_{DateTime.Now:yyyyMMdd_HHmmss}.png";

            if (_action == ShareImageAction.Save)
            {
                bool flag = await PlatformIntegration.SaveFileAsync(fileName, filePath);
                if (flag)
                {
                    await AlertService.SuccessAsync(I18n.T("Export successfully"));
                    await HandleAchievements(Achievement.Export);
                }
            }
            else
            {
                await PlatformIntegration.ShareFileAsync(I18n.T("Share"), filePath);
                await HandleAchievements(Achievement.Share);
            }
        }

        private ShareImageAction _action;

        private Task SaveToLocal()
        {
            _action = ShareImageAction.Save;
            return CaptureWithLoadingAsync();
        }

        private Task Share()
        {
            _action = ShareImageAction.Share;
            return CaptureWithLoadingAsync();
        }

        private async Task CaptureWithLoadingAsync()
        {
            if (_saving)
            {
                return;
            }

            _saving = true;
            AlertService.StartLoading();
            try
            {
                await CaptureAsync();
            }
            finally
            {
                _saving = false;
                AlertService.StopLoading();
            }
        }

        private enum ShareImageAction
        {
            Save,
            Share
        }
    }
}
