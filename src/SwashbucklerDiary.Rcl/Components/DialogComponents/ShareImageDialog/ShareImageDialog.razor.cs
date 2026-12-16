using Masa.Blazor;
using Masa.Blazor.Core;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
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

        // 渐变卡片的配色方案（仅主题为 gradient 时生效，独立于全局文字配色）
        private string gradientPalette = "aurora";

        // 分享图片尺寸（社交平台比例预设）
        private string sizeId = "auto";

        private bool showDate = true;

        private bool showMeta = true;

        private bool showTags = true;

        private bool showFooter = true;

        private bool enableMarkdown;

        private Dictionary<string, object>? _previewOptions;

        private readonly string cardClass = $"share-image-card-{Guid.NewGuid():N}";

        private readonly string stageClass = $"share-image-stage-{Guid.NewGuid():N}";

        private static readonly (string Id, string Name)[] Themes =
        [
            ("flomo", "Flomo"),
            ("memo", "Memo"),
            ("quote", "Quote"),
            ("archival", "Archival"),
            ("paper", "Paper"),
            ("gallery", "Gallery"),
            ("gradient", "Gradient"),
            ("night", "Night"),
        ];

        // 页脚署名预设：brace=大括号点线（原有）、dash=短横线（flomo 参考图同款）、
        // centered=居中间隔点、stacked=署名+日期两行右对齐、spaced=大写字距
        private static readonly string[] FooterStyles = ["brace", "dash", "centered", "stacked", "spaced"];

        // 文字配色方案：flomo 品牌青绿为基础，衍生靛蓝与琥珀
        private static readonly (string Id, string Name)[] Palettes =
        [
            ("teal", "Teal"),
            ("indigo", "Indigo"),
            ("amber", "Amber"),
        ];

        // 渐变卡片配色：参考流光卡片 / 方寸卡片的深色与浅蓝、浅红、浅绿渐变家族
        private static readonly (string Id, string Name)[] GradientPalettes =
        [
            ("aurora", "Aurora"),
            ("mist", "Mist"),
            ("deep", "Deep sea"),
            ("peach", "Peach"),
            ("lime", "Lime"),
            ("dusk", "Dusk"),
        ];

        // 分享图片尺寸：覆盖主流社交平台的画布比例（auto 保持原有自适应高度）
        private static readonly (string Id, string Ratio, string NameKey, int W, int H)[] Sizes =
        [
            ("auto", "AUTO", "Original", 0, 0),
            ("1x1", "1:1", "Square", 1, 1),
            ("3x4", "3:4", "Xiaohongshu", 3, 4),
            ("3x5", "3:5", "Xiaohongshu long", 3, 5),
            ("4x3", "4:3", "Instagram", 4, 3),
            ("7x5", "7:5", "Pinterest", 7, 5),
            ("9x16", "9:16", "Douyin", 9, 16),
            ("16x9", "16:9", "YouTube", 16, 9),
            ("12x16", "12:16", "Weibo", 12, 16),
            ("210x297", "210:297", "A4 paper", 210, 297),
            ("105x297", "105:297", "PDF two-column", 105, 297),
        ];

        private bool _needPrepare = true;

        private bool IsGradient => theme == "gradient";

        private bool IsDarkGradient => IsGradient && (gradientPalette == "deep" || gradientPalette == "dusk");

        private string GradientClass => IsGradient ? $"sic-grad--{gradientPalette}" : string.Empty;

        private (string Id, string Ratio, string NameKey, int W, int H) CurrentSize =>
            Sizes.FirstOrDefault(it => it.Id == sizeId);

        private bool IsFixedSize => sizeId != "auto" && CurrentSize.W > 0;

        private int CardWidth
        {
            get
            {
                var size = CurrentSize;
                if (size.W <= 0)
                {
                    return 400;
                }

                // 横向比例略加宽，给 16:9 / 4:3 等内容留出更多横向排版空间
                return size.W > size.H ? 440 : 400;
            }
        }

        private string CardSizeStyle => IsFixedSize
            ? $"width:{CardWidth}px;aspect-ratio:{CurrentSize.W} / {CurrentSize.H};"
            : string.Empty;

        private string FixedSizeClass => IsFixedSize ? "sic--fixed-size" : string.Empty;

        // 主题默认文字配色：选主题即整体定调，配色仍可手动微调
        private static readonly Dictionary<string, string> ThemeDefaultPalettes = new()
        {
            ["flomo"] = "teal",
            ["memo"] = "amber",
            ["quote"] = "amber",
            ["archival"] = "amber",
            ["paper"] = "amber",
            ["gallery"] = "teal",
            ["night"] = "indigo",
        };

        [Inject]
        private IThemeService ThemeService { get; set; } = default!;

        private string ContentThemePath => $"_content/{StaticWebAssets.RclAssemblyName}/npm/vditor@3.11.2/dist/css/content-theme";

        private string VditorCdnPath => $"_content/{StaticWebAssets.RclAssemblyName}/npm/vditor@3.11.2";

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

        [Inject]
        private ILogger<ShareImageDialog> Logger { get; set; } = default!;

        [Parameter]
        public DiaryModel Value { get; set; } = new();

        private DiaryModel diary => Value;

        private bool IsArchival => theme == "archival";

        private bool IsQuote => theme == "quote";

        private bool IsMemo => theme == "memo";

        private string ArchivalDate => diary.CreateTime.ToString("MM/dd");

        private string QuoteDate => diary.CreateTime.ToString("yyyy-MM-dd");

        private string ChapterText => $"Chapter. {diaryCount}";

        private string FooterName => string.IsNullOrWhiteSpace(nickname) ? "XNote" : nickname;

        private string footerStyle = "dash";

        private string MemoDateLine => $"{diary.CreateTime:yyyy.MM.dd} / {diaryCount} MEMOS";

        private string GetFooterClass()
        {
            return new CssBuilder()
                .Add("sic-footer")
                .Add($"sic-footer--{footerStyle}", FooterStyles.Contains(footerStyle))
                .ToString();
        }

        private string GetFooterStyleChipClass(string id)
        {
            return new CssBuilder()
                .Add("share-image-dialog__footer-style")
                .Add("share-image-dialog__footer-style--active", footerStyle == id)
                .ToString();
        }

        private static string FooterStyleSymbol(string id) => id switch
        {
            "brace" => "{ }",
            "dash" => "—",
            "centered" => "· ·",
            "stacked" => "≡",
            _ => "A B",
        };

        private string cardThemeClass => $"sic--{theme}";

        private string GetThemeThumbClass(string id)
        {
            return new CssBuilder()
                .Add("share-image-dialog__thumb")
                .Add("share-image-dialog__thumb--active", theme == id)
                .ToString();
        }

        private string GetPaletteDotClass(string id)
        {
            return new CssBuilder()
                .Add("share-image-dialog__palette-dot")
                .Add($"share-image-dialog__palette-dot--{id}", true)
                .Add("share-image-dialog__palette-dot--active", palette == id)
                .ToString();
        }

        private string GetGradientDotClass(string id)
        {
            return new CssBuilder()
                .Add("share-image-dialog__palette-dot")
                .Add("share-image-dialog__palette-dot--gradient")
                .Add($"share-image-dialog__palette-dot--{id}", true)
                .Add("share-image-dialog__palette-dot--active", gradientPalette == id)
                .ToString();
        }

        private string GetSizeChipClass(string id)
        {
            return new CssBuilder()
                .Add("share-image-dialog__size")
                .Add("share-image-dialog__size--active", sizeId == id)
                .ToString();
        }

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

            var gradientSetting = SettingService.Get(s => s.ShareGradientPalette);
            if (!string.IsNullOrWhiteSpace(gradientSetting) && GradientPalettes.Any(it => it.Id == gradientSetting))
            {
                gradientPalette = gradientSetting;
            }

            // 页脚署名预设：进入对话框不读取尺寸持久化（每次默认 AUTO 自适应），署名样式持久化
            var footerSetting = SettingService.Get(s => s.FooterStyle);
            if (!string.IsNullOrWhiteSpace(footerSetting) && FooterStyles.Contains(footerSetting))
            {
                footerStyle = footerSetting;
            }

            _needPrepare = true;
            BuildPreviewOptions();
        }

        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();

            // Chapter 序号：当前库日记总数（flomo 同款「本章页码」）+ [[双链]] 解析映射
            var all = await DiaryService.QueryDiariesAsync();
            diaryCount = all.Count;
            BuildDisplayContent(WikiLinkHelper.BuildTitleMap(all));
            _needPrepare = true;
        }

        private bool _wasVisible;

        protected override void OnParametersSet()
        {
            base.OnParametersSet();

            // 对话框组件常驻不销毁（OnInitialized 只跑一次）：每次打开时重置为默认态
            if (Visible && !_wasVisible)
            {
                ResetToDefaults();
            }

            _wasVisible = Visible;

            BuildPreviewOptions();
            BuildDisplayContent(null);
            _needPrepare = true;
        }

        // 每次进入对话框回到默认：极简主题 + AUTO 自适应尺寸；
        // 配色跟随极简默认（teal）但不写全局文字配色设置，避免影响 App 本体
        private void ResetToDefaults()
        {
            theme = "flomo";
            themeValue = "flomo";
            if (ThemeDefaultPalettes.TryGetValue(theme, out var defaultPalette))
            {
                palette = defaultPalette;
                paletteValue = defaultPalette;
            }
            sizeId = "auto";
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (!_needPrepare || !Visible)
            {
                return;
            }

            _needPrepare = false;
            try
            {
                // 自适应缩放预览 + 固定比例画布内文字自动收缩
                await ScreenshotService.PrepareAsync($".{cardClass}", $".{stageClass}");
            }
            catch (JSException)
            {
                // JSRuntime 不可用/组件尚未挂载时静默
            }
        }

        // [[双链]] 转换：titleMap 为 null 时沿用上次的映射（避免每次参数变化都查库）
        private void BuildDisplayContent(Dictionary<string, Guid>? titleMap)
        {
            if (titleMap is not null)
            {
                _wikiTitleMap = titleMap;
            }

            displayContent = WikiLinkHelper.Transform(diary.Content, _wikiTitleMap, SettingService.Get(s => s.UrlScheme));
        }

        private Dictionary<string, Guid> _wikiTitleMap = [];

        private string? displayContent;

        private void BuildPreviewOptions()
        {
            bool darkCard = theme == "night" || IsDarkGradient;
            string mode = darkCard ? "dark" : "light";
            _previewOptions = new()
            {
                ["mode"] = mode,
                ["theme"] = new Dictionary<string, object?>()
                {
                    { "current", mode },
                    { "path", ContentThemePath },
                    // 分享卡是局部主题：不碰 vditor 文档级唯一的全局 content-theme link
                    // （dark.css 无作用域，会污染首页/阅读页的同名容器），深浅效果由 sic--* 令牌承载
                    { "apply", false },
                },
                ["markdown"] = new Dictionary<string, object?>()
                {
                    ["linkBase"] = MediaResourceManager.MarkdownLinkBase,
                    ["imgPathAllowSpace"] = true
                },
                // 分享卡局部主题（night=dark）下代码高亮跟随卡片而非 App 主题；关闭对话框时恢复
                ["hljs"] = new Dictionary<string, object>()
                {
                    ["enable"] = true,
                    ["style"] = mode == "dark" ? "github-dark" : "github",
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
            // 主题默认配色联动：选主题即整体定调（用户仍可在配色点手动微调）
            // 渐变主题的配色是渐变方案，不覆盖全局文字配色设置
            if (!IsGradient && ThemeDefaultPalettes.TryGetValue(theme, out var defaultPalette))
            {
                HandlePaletteValueChanged(defaultPalette);
            }

            _needPrepare = true;
            BuildPreviewOptions();
        }

        private void HandleGradientChanged(string id)
        {
            if (gradientPalette == id)
            {
                return;
            }

            gradientPalette = id;
            _ = SettingService.SetAsync(s => s.ShareGradientPalette, id);
            _needPrepare = true;
            BuildPreviewOptions();
        }

        private void HandleSizeChanged(string id)
        {
            if (sizeId == id)
            {
                return;
            }

            sizeId = id;
            // 尺寸选择仅当前会话生效：进入对话框始终回到 AUTO 自适应（不持久化）
            _needPrepare = true;
        }

        private void HandleFooterStyleChanged(string id)
        {
            if (footerStyle == id)
            {
                return;
            }

            footerStyle = id;
            _ = SettingService.SetAsync(s => s.FooterStyle, id);
            _needPrepare = true;
        }

        private void ToggleOptions()
        {
            showOptions = !showOptions;
            _needPrepare = true;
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

        protected override async Task InternalVisibleChanged(bool value)
        {
            await base.InternalVisibleChanged(value);

            if (value)
            {
                _needPrepare = true;
                return;
            }

            if (!value)
            {
                // 关闭兜底：把 vditor 全局 content-theme 恢复为 App 当前主题，
                // 防御性地清掉任何可能残留的全局深色样式
                await RestoreContentThemeAsync();
            }
        }

        private async Task RestoreContentThemeAsync()
        {
            try
            {
                string mode = ThemeService.RealTheme == Shared.Theme.Dark ? "dark" : "light";
                await JS.InvokeVoidAsync("restoreVditorContentTheme", mode, ContentThemePath);
                // 高亮样式 link（#vditorHljsStyle）是文档级单例：night 卡片可能把它切到 github-dark，关闭后恢复为 App 当前主题
                await JS.InvokeVoidAsync("setVditorHljsStyle", mode, VditorCdnPath);
            }
            catch (JSException)
            {
                // JSRuntime 不可用/组件已销毁时的静默兜底，仅影响主题外观
            }
        }

        private async Task CaptureAsync()
        {
            // 固定画布按 3x 导出（宽约 1200px+），自适应画布沿用 2x
            var filePath = await ScreenshotService.CaptureAsync($".{cardClass}", IsFixedSize ? 3 : 2);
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
                    await AlertService.SuccessAsync(I18n.T("Saved to album"));
                    await HandleAchievements(Achievement.Export);
                }
                else
                {
                    // 用户取消保存对话框、权限不足或写入失败：此前完全静默，用户会以为已导出成功
                    await AlertService.ErrorAsync(I18n.T("Export failed"));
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
            catch (Exception ex)
            {
                // snapdom 大画布导出可能因内存/脚本异常失败；保存/分享的 IO 异常也在这里兜底，不冒到 ErrorBoundary
                Logger.LogError(ex, "Share image export fail");
                await AlertService.ErrorAsync(I18n.T("Export failed"));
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
