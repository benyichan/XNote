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
            string content = diary.GetDisplayTitleAndContent(false).Content;
            return string.IsNullOrEmpty(content) ? diary.GetDisplayTitleAndContent(false).Title : content;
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
