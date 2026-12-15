using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using SwashbucklerDiary.Rcl.Extensions;

namespace SwashbucklerDiary.Rcl.Components
{
    public partial class VditorMarkdownPreview
    {
        private string? previousValue;

        private DotNetObjectReference<object>? _dotNetObjectReference;

        private VditorMarkdownPreviewJSModule? jSModule;

        [Parameter]
        public string? Value { get; set; }

        [Parameter]
        public string? Class { get; set; }

        [Parameter]
        public string? Style { get; set; }

        [Parameter]
        public bool Simple { get; set; }

        [Parameter]
        public bool Optimize { get; set; } = true;

        [Parameter]
        public Dictionary<string, object>? Options { get; set; }

        [Parameter]
        public EventCallback OnAfter { get; set; }

        [Parameter]
        public EventCallback<MouseEventArgs> OnDblClick { get; set; }

        public ElementReference Ref { get; set; }

        [JSInvokable]
        public async Task After()
        {
            if (OnAfter.HasDelegate)
            {
                await OnAfter.InvokeAsync();
            }
        }

        [JSInvokable]
        public void NavigateToReplace(string url)
        {
            NavigationManager.NavigateTo(url, replace: true);
        }

        public async Task RenderLazyLoadingImage()
        {
            if (jSModule is not null)
            {
                await jSModule.RenderLazyLoadingImage(Ref);
            }
        }

        protected override async Task OnParametersSetAsync()
        {
            await base.OnParametersSetAsync();

            if (previousValue != Value)
            {
                previousValue = Value;
                await RenderMarkdown();
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (!IsDisposed && firstRender)
            {
                _dotNetObjectReference = DotNetObjectReference.Create<object>(this);
                jSModule = new(JS);
                await RenderMarkdown();
            }
        }

        protected override async ValueTask DisposeAsyncCore()
        {
            await base.DisposeAsyncCore();

            _dotNetObjectReference?.Dispose();
            await jSModule.TryDisposeAsync();
        }

        private async Task RenderMarkdown()
        {
            if (IsDisposed || jSModule is null || _dotNetObjectReference is null)
            {
                return;
            }

            try
            {
                // Simple（卡片/分享卡）与完整（阅读页）统一走 Vditor.preview 完整管线：
                // 自动渲染数学公式、mermaid（时序/甘特）、脑图、流程图、图表、五线谱、Graphviz
                // 等全部扩展语法；卡片场景 Optimize=false 不启用大纲/锚点副作用
                await jSModule.Preview(_dotNetObjectReference, Ref, Value, Options, Optimize);
            }
            catch (Exception ex) when (ex is JSException
                                    or JSDisconnectedException
                                    or ObjectDisposedException
                                    or TaskCanceledException)
            {
                // 组件销毁/切 @key 重建时在途渲染的收尾竞态：静默终止，不打穿渲染器触发错误对话框
            }
        }
    }
}
