using Microsoft.AspNetCore.Components;
using SwashbucklerDiary.Rcl.Essentials;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Rcl.Services;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Components
{
    public partial class SimpleMarkdownPreview
    {
        private Dictionary<string, object>? _options;

        [Inject]
        protected II18nService I18n { get; set; } = default!;

        [Inject]
        private IThemeService ThemeService { get; set; } = default!;

        [Inject]
        private ISettingService SettingService { get; set; } = default!;


        [Parameter]
        public string? Value { get; set; }

        [Parameter]
        public string? Class { get; set; }

        [Parameter]
        public string? Style { get; set; }

        [Parameter]
        public Dictionary<string, object>? Options { get; set; }

        [Parameter]
        public bool Optimize { get; set; } = true;

        protected override void OnInitialized()
        {
            base.OnInitialized();

            SetOptions();
        }

        // 文字配色方案（全局设置）：渲染到 DOM 类上，CSS 变量经祖先继承作用于 Markdown 特殊格式
        protected string PaletteClass => $"xnote-palette-{SettingService.Get(s => s.TextColorPalette)}";

        private void SetOptions()
        {
            string mode = ThemeService.RealTheme == Shared.Theme.Dark ? "dark" : "light";

            _options = new()
            {
                ["mode"] = mode,
                ["cdn"] = $"_content/{StaticWebAssets.RclAssemblyName}/npm/vditor@3.11.2",
                ["lang"] = I18n.Culture.ToVditorLang(),
                ["theme"] = new Dictionary<string, object?>()
                {
                    { "current", mode },
                    { "path", $"_content/{StaticWebAssets.RclAssemblyName}/npm/vditor@3.11.2/dist/css/content-theme" }
                },
                // 代码高亮：此前卡片/分享卡未显式配置，依赖 Vditor 默认（固定 light github 样式、不跟随行号设置）
                ["hljs"] = new Dictionary<string, object>()
                {
                    ["enable"] = true,
                    ["lineNumber"] = SettingService.Get(s => s.CodeLineNumber),
                    ["style"] = mode == "dark" ? "github-dark" : "github",
                },
                ["markdown"] = new Dictionary<string, object?>()
                {
                    ["toc"] = true,
                    ["mark"] = true,
                    ["sup"] = true,
                    ["sub"] = true,
                },
                ["math"] = new Dictionary<string, object?>()
                {
                    ["engine"] = "KaTeX",
                    ["inlineDigit"] = false,
                    ["macros"] = new Dictionary<string, object?>(),
                },
                ["render"] = new Dictionary<string, object?>()
                {
                    ["media"] = new Dictionary<string, object?>()
                    {
                        ["enable"] = false,
                    }
                },
            };

            if (Options is not null)
            {
                _options = _options.DeepMerge(Options);
            }
        }
    }
}