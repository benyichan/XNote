using Microsoft.AspNetCore.Components;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Components
{
    public partial class OnThisDayHomeCard : MyComponentBase
    {
        [Parameter]
        public List<DiaryModel> Value { get; set; } = [];

        [Parameter]
        public EventCallback OnMore { get; set; }

        private string CountText => I18n.T("{0} diaries", Value.Count);

        private static string Excerpt(DiaryModel diary)
        {
            // 之前调了两次 GetDisplayTitleAndContent（每次都做标题截断与去 markdown），一次取值即可
            var (title, content) = diary.GetDisplayTitleAndContent(false);
            return string.IsNullOrEmpty(content) ? title : content;
        }

        private async Task HandleMore()
        {
            if (OnMore.HasDelegate)
            {
                await OnMore.InvokeAsync();
            }
        }

        private void HandleItemClick(DiaryModel diary)
        {
            To($"read/{diary.Id}");
        }
    }
}
