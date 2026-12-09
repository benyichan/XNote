using Microsoft.AspNetCore.Components;
using SwashbucklerDiary.Rcl.Extensions;
using SwashbucklerDiary.Rcl.Services;
using SwashbucklerDiary.Shared;

namespace SwashbucklerDiary.Rcl.Components
{
    public partial class OnThisDayCard : CardComponentBase<DiaryModel>
    {
        private string? title;

        private string? text;

        private string? weatherIcon;

        private string? moodIcon;

        private DiaryModel? previousValue;

        [Inject]
        private IGlobalConfiguration GlobalConfiguration { get; set; } = default!;

        [Parameter]
        public EventCallback<DiaryModel> OnClick { get; set; }

        protected override void OnParametersSet()
        {
            base.OnParametersSet();

            SetContent();
        }

        private void SetContent()
        {
            if (previousValue != Value)
            {
                previousValue = Value;
                (title, text) = Value.GetDisplayTitleAndContent(false);
                weatherIcon = string.IsNullOrWhiteSpace(Value.Weather) ? null : GlobalConfiguration.GetWeatherIcon(Value.Weather);
                moodIcon = string.IsNullOrWhiteSpace(Value.Mood) ? null : GlobalConfiguration.GetMoodIcon(Value.Mood);
            }
        }

        private async Task HandleOnClick()
        {
            if (OnClick.HasDelegate)
            {
                await OnClick.InvokeAsync(Value);
            }
        }
    }
}
