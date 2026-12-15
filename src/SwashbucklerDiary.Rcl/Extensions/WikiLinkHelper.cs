using System.Text;
using System.Text.RegularExpressions;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Extensions
{
    // [[双链]] 渲染解析：把 [[标题]] 替换为指向目标日记的应用内链接（{scheme}://read/{id}）。
    // 该链接格式与「复制引用」一致，因此双链自动融入上游的「引用情况」查询与站内跳转
    // （渲染层 JS handleUrlScheme 会剥掉 scheme 前缀成 read/{id} 站内路由）。
    // 未匹配到目标的链接保持原样（目标日记可能尚未创建）。
    // 语法规格：
    //   [[标题]]             → 链接到日记
    //   [[标题|别名]]        → 链接文本使用别名
    //   [[标题#^blockid]]    → 链接到日记内的块锚点（#xnote-block-<id>）
    //   ![[标题#^blockid]]   → 嵌入块内容（引用样式展示）
    // 段落末尾的 ` ^blockid` 为块 ID 标记（见 ExtractBlocks），正文保留原标记，预览层隐藏。
    public static partial class WikiLinkHelper
    {
        // 同时匹配 [[...]] 与 ![[...]]（嵌入语法）
        [GeneratedRegex(@"!?\[\[([^\[\]\n]+)\]\]")]
        private static partial Regex WikiLinkRegex();

        // 段落末尾块 ID 标记：`some text ^blockid`
        [GeneratedRegex(@"(?:^|\s)\^([A-Za-z0-9][A-Za-z0-9_-]*)\s*$")]
        private static partial Regex BlockMarkerRegex();

        // 站内引用链接（scheme://read/{id}、](read/{id})、URL 编码形态 %2Fread%2F{id}）
        [GeneratedRegex(@"(?:://|\(|%2F)read/([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})", RegexOptions.IgnoreCase)]
        private static partial Regex DirectReferenceRegex();

        public record WikiLinkToken(string Raw, string Title, string? Alias, string? BlockId, bool IsEmbed);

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

        /// <summary>
        /// 解析正文中的全部 [[...]] / ![[...]] 标记，按出现顺序返回（不去重）。
        /// </summary>
        public static List<WikiLinkToken> ParseLinks(string? content)
        {
            var result = new List<WikiLinkToken>();
            if (string.IsNullOrEmpty(content) || !content.Contains("[["))
            {
                return result;
            }

            foreach (Match match in WikiLinkRegex().Matches(content))
            {
                result.Add(ParseToken(match));
            }

            return result;
        }

        private static WikiLinkToken ParseToken(Match match)
        {
            string raw = match.Value;
            bool isEmbed = raw.StartsWith('!');
            string inner = match.Groups[1].Value.Trim();

            string? alias = null;
            int pipeIndex = inner.IndexOf('|');
            if (pipeIndex >= 0)
            {
                alias = inner[(pipeIndex + 1)..].Trim();
                inner = inner[..pipeIndex].Trim();
                if (alias.Length == 0)
                {
                    alias = null;
                }
            }

            string title = inner;
            string? blockId = null;
            int hashIndex = inner.IndexOf('#');
            if (hashIndex >= 0)
            {
                title = inner[..hashIndex].Trim();
                string anchor = inner[(hashIndex + 1)..].Trim();
                if (anchor.StartsWith('^') && anchor.Length > 1)
                {
                    blockId = anchor[1..].Trim().ToLowerInvariant();
                }
            }

            return new WikiLinkToken(raw, title, alias, blockId, isEmbed);
        }

        // 链接文本里的 markdown 特殊字符转义，避免标题中的 * _ ` < > 被渲染成样式或 HTML 标签
        private static string EscapeLinkText(string text)
        {
            return text
                .Replace("\\", "\\\\")
                .Replace("*", "\\*")
                .Replace("_", "\\_")
                .Replace("`", "\\`")
                .Replace("<", "\\<")
                .Replace(">", "\\>");
        }

        public static string Transform(
            string? content,
            IReadOnlyDictionary<string, Guid> titleMap,
            string urlScheme,
            Func<Guid, string, string?>? blockResolver = null)
        {
            if (string.IsNullOrEmpty(content) || titleMap.Count == 0 || !content.Contains("[["))
            {
                return content ?? string.Empty;
            }

            return WikiLinkRegex().Replace(content, match =>
            {
                var token = ParseToken(match);
                if (string.IsNullOrEmpty(token.Title) || !titleMap.TryGetValue(token.Title, out var id))
                {
                    return match.Value;
                }

                string display = string.IsNullOrEmpty(token.Alias) ? token.Title : token.Alias!;

                if (!string.IsNullOrEmpty(token.BlockId))
                {
                    // 嵌入块：把块正文以引用块样式内联展示；取不到块内容时降级为普通块链接
                    if (token.IsEmbed && blockResolver is not null)
                    {
                        string? block = blockResolver(id, token.BlockId);
                        if (!string.IsNullOrWhiteSpace(block))
                        {
                            return BuildEmbedQuote(display, token.BlockId, block);
                        }
                    }

                    string blockDisplay = string.IsNullOrEmpty(token.Alias) ? $"{token.Title} › ^{token.BlockId}" : token.Alias!;
                    return $"[{EscapeLinkText(blockDisplay)}]({urlScheme}://read/{id}#xnote-block-{token.BlockId})";
                }

                return $"[{EscapeLinkText(display)}]({urlScheme}://read/{id})";
            });
        }

        private static string BuildEmbedQuote(string display, string blockId, string blockContent)
        {
            var builder = new StringBuilder();
            builder.Append("> **").Append(EscapeLinkText(display)).Append("** `^").Append(blockId).Append('`');
            builder.Append('\n').Append("> ");
            var lines = blockContent.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append('\n').Append("> ");
                }

                builder.Append(lines[i]);
            }

            builder.Append("\n\n");
            return builder.ToString();
        }

        /// <summary>
        /// 提取正文中的可寻址块：以空行分隔的段落，最后一行末尾带 ` ^blockid` 时算一个块。
        /// 返回 (小写块 Id, 去掉标记后的块正文)，按出现顺序；重复块 Id 只保留首个。
        /// 围栏代码块内不解析标记。
        /// </summary>
        public static List<(string BlockId, string Content)> ExtractBlocks(string? content)
        {
            var result = new List<(string BlockId, string Content)>();
            if (string.IsNullOrWhiteSpace(content))
            {
                return result;
            }

            var seen = new HashSet<string>();
            var lines = content.Replace("\r\n", "\n").Split('\n');
            var chunk = new List<string>();
            bool inFence = false;

            void Flush()
            {
                if (chunk.Count == 0)
                {
                    return;
                }

                string text = string.Join("\n", chunk).Trim();
                chunk.Clear();
                if (text.Length == 0)
                {
                    return;
                }

                Match match = BlockMarkerRegex().Match(text);
                if (!match.Success)
                {
                    return;
                }

                string blockId = match.Groups[1].Value.ToLowerInvariant();
                string body = text[..match.Index].TrimEnd();
                if (body.Length == 0 || !seen.Add(blockId))
                {
                    return;
                }

                result.Add((blockId, body));
            }

            foreach (string line in lines)
            {
                string trimmed = line.TrimStart();
                bool isFenceLine = trimmed.StartsWith("```") || trimmed.StartsWith("~~~");
                if (isFenceLine)
                {
                    inFence = !inFence;
                    chunk.Add(line);
                    continue;
                }

                if (!inFence && string.IsNullOrWhiteSpace(line))
                {
                    Flush();
                    continue;
                }

                chunk.Add(line);
            }

            Flush();
            return result;
        }

        /// <summary>
        /// 提取正文中直接写入的站内引用链接目标 Id（兼容「复制引用」/旧版链接，不依赖 [[ ]] 语法）。
        /// </summary>
        public static List<Guid> ExtractDirectReferenceIds(string? content)
        {
            var result = new List<Guid>();
            if (string.IsNullOrEmpty(content) || content.IndexOf("read/", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return result;
            }

            foreach (Match match in DirectReferenceRegex().Matches(content))
            {
                if (Guid.TryParse(match.Groups[1].Value, out var id) && !result.Contains(id))
                {
                    result.Add(id);
                }
            }

            return result;
        }

        /// <summary>
        /// 判断正文是否引用了指定日记：只认站内引用链接形态（scheme://read/{id}、](read/{id})），
        /// 且 id 后不能紧跟十六进制字符或 '-'，避免 read/{id} 作为更长 id 的前缀被误命中；
        /// 不再用裸 Contains("read/{id}")（正文里偶然出现同样子串也会算引用）。
        /// 上游「复制引用」带 #hash 后缀（scheme://read/{id}#...）同样命中。
        /// </summary>
        public static bool ContainsReference(string? content, Guid targetId)
        {
            if (string.IsNullOrEmpty(content) || content.IndexOf("read/", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            string id = Regex.Escape(targetId.ToString());
            string pattern = $@"(?:://|\(|%2F)read/{id}(?![0-9a-fA-F-])";
            return Regex.IsMatch(content, pattern, RegexOptions.IgnoreCase);
        }
    }
}
