using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Models;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class AboutPage : ImportantComponentBase
    {
        private List<List<DynamicListItem>> viewLists = [];

        private string AppVersion => PlatformIntegration.AppVersionString;

        protected override void OnInitialized()
        {
            base.OnInitialized();

            LoadView();
        }

        private void LoadView()
        {
            viewLists =
            [
                [
                    new(this, "User agreement","mdi:mdi-file-document-multiple-outline",() => To("user-agreement")),
                    new(this, "Privacy policy","lock",() => To("privacy-policy")),
                ],
                [
                    new(this, "Open source related","mdi:mdi-xml",() => To("relatedOSP")),
                    new(this, "Log file","mdi:mdi-file-document-edit-outline",() => To("log")),
                ]
            ];
        }
    }
}
