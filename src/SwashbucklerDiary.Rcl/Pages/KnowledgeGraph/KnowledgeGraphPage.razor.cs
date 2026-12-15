using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Rcl.Services;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class KnowledgeGraphPage : ImportantComponentBase
    {
        private const int MaxTitleLength = 18;

        private bool loading = true;

        private bool _refreshing;

        private bool renderPending;

        private ElementReference graphRoot;

        private IJSObjectReference? module;

        private DotNetObjectReference<KnowledgeGraphPage>? dotNetRef;

        private List<(string Id, string Title)> nodes = [];

        private List<(string Source, string Target, bool Embed)> edges = [];

        private int nodeCount => nodes.Count;

        private int edgeCount => edges.Count;

        [Inject]
        private IDiaryService DiaryService { get; set; } = default!;

        [Inject]
        private IDiaryLinkService LinkService { get; set; } = default!;

        [Inject]
        private ILogger<KnowledgeGraphPage> Logger { get; set; } = default!;

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (firstRender)
            {
                await LoadAsync();
                loading = false;
                renderPending = true;
                StateHasChanged();
                return;
            }

            if (renderPending)
            {
                renderPending = false;
                await RenderGraphAsync();
            }
        }

        protected override async ValueTask DisposeAsyncCore()
        {
            await base.DisposeAsyncCore();

            try
            {
                if (module is not null)
                {
                    await module.InvokeVoidAsync("dispose");
                    await module.DisposeAsync();
                }
            }
            catch (Exception)
            {
                // 页面销毁/JS 断开时的静默兜底
            }

            module = null;
            dotNetRef?.Dispose();
            dotNetRef = null;
        }

        private async Task LoadAsync()
        {
            loading = true;
            try
            {
                // 每次打开图谱都全量重建索引：成本低，且能兜住导入/旧数据/跨库迁移后的悬挂链接
                await LinkService.RebuildAllAsync();

                var diaries = await DiaryService.QueryDiariesAsync();
                var nodeList = new List<(string Id, string Title)>(diaries.Count);
                foreach (var diary in diaries)
                {
                    var (title, _) = diary.GetDisplayTitleAndContent(false);
                    title = title.Trim().TrimStart('#').Trim();
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        title = diary.CreateTime.ToString("MM/dd");
                    }
                    else if (title.Length > MaxTitleLength)
                    {
                        title = title[..MaxTitleLength] + "…";
                    }

                    nodeList.Add((diary.Id.ToString(), title));
                }

                var idSet = nodeList.Select(it => it.Id).ToHashSet();
                var rawEdges = await LinkService.GetResolvedEdgesAsync();
                var edgeList = rawEdges
                    .Select(it => (Source: it.SourceId.ToString(), Target: it.TargetId.ToString(), it.IsEmbed))
                    .Where(it => idSet.Contains(it.Source) && idSet.Contains(it.Target) && it.Source != it.Target)
                    .Distinct()
                    .ToList();

                nodes = nodeList;
                edges = edgeList;
            }
            catch (Exception e)
            {
                Logger.LogError(e, "Load knowledge graph fail");
                nodes = [];
                edges = [];
            }
            finally
            {
                loading = false;
            }
        }

        private async Task RenderGraphAsync()
        {
            try
            {
                if (module is null)
                {
                    module = await JS.ImportRclJsModule("js/graph.js");
                    dotNetRef = DotNetObjectReference.Create(this);
                }

                if (nodes.Count == 0)
                {
                    await module.InvokeVoidAsync("dispose");
                    return;
                }

                var jsNodes = nodes.Select(it => new { id = it.Id, title = it.Title }).ToArray();
                var jsEdges = edges.Select(it => new { source = it.Source, target = it.Target, embed = it.Embed }).ToArray();
                await module.InvokeVoidAsync("render", graphRoot, jsNodes, jsEdges, dotNetRef);
            }
            catch (Exception e)
            {
                // 模块加载/JS 初始化失败只记日志，不让页面整屏报错
                Logger.LogError(e, "Render knowledge graph fail");
            }
        }

        private async Task ReloadAsync()
        {
            if (_refreshing)
            {
                return;
            }

            _refreshing = true;
            StateHasChanged();
            try
            {
                await LoadAsync();
                renderPending = true;
            }
            finally
            {
                _refreshing = false;
                StateHasChanged();
            }
        }

        private Task ZoomInAsync() => InvokeGraphJsAsync("zoomIn");

        private Task ZoomOutAsync() => InvokeGraphJsAsync("zoomOut");

        private Task ResetZoomAsync() => InvokeGraphJsAsync("resetView");

        private async Task InvokeGraphJsAsync(string method)
        {
            try
            {
                if (module is not null)
                {
                    await module.InvokeVoidAsync(method);
                }
            }
            catch (Exception e)
            {
                Logger.LogError(e, "Invoke graph js {Method} fail", method);
            }
        }

        [JSInvokable]
        public void OpenDiary(string id)
        {
            if (Guid.TryParse(id, out var diaryId))
            {
                _ = InvokeAsync(() => To($"read/{diaryId}"));
            }
        }
    }
}
