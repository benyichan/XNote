using System.Text.RegularExpressions;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Extensions
{
    // [[双链]] 渲染解析：把 [[标题]] 替换为指向目标日记的应用内链接（{scheme}://read/{id}）。
    // 该链接格式与「复制引用」一致，因此双链自动融入上游的「引用情况」查询与站内跳转
    // （渲染层 JS handleUrlScheme 会剥掉 scheme 前缀成 read/{id} 站内路由）。
    // 未匹配到目标的链接保持原样（目标日记可能尚未创建）。
    public static partial class WikiLinkHelper
    {
        [GeneratedRegex(@"\[\[([^\[\]\n]+)\]\]")]
        private static partial Regex WikiLinkRegex();

        // 用「显示标题」口径构建映射：普通日记的 Title 字段通常为空（标题是显示时从 Content 首行提取），
        // 用户书写 [[标题]] 引用的也是看到的标题
        public static Dictionary<string, Guid> BuildTitleMap(IEnumerable<DiaryModel> diaries)
        {
            return diaries
                .Where(it => !it.Template)
                .Select(it => (Diary: it, Display: it.GetDisplayTitleAndContent(false).Title))
                .Where(x => !string.IsNullOrWhiteSpace(x.Display))
                .GroupBy(x => x.Display!.Trim())
                .ToDictionary(g => g.Key, g => g.OrderBy(it => it.Diary.CreateTime).Last().Diary.Id);
        }

        public static string Transform(string? content, IReadOnlyDictionary<string, Guid> titleMap, string urlScheme)
        {
            if (string.IsNullOrEmpty(content) || titleMap.Count == 0 || !content.Contains("[["))
            {
                return content ?? string.Empty;
            }

            return WikiLinkRegex().Replace(content, match =>
            {
                var title = match.Groups[1].Value.Trim();
                if (titleMap.TryGetValue(title, out var id))
                {
                    return $"[{title}]({urlScheme}://read/{id})";
                }

                return match.Value;
            });
        }
    }
}
