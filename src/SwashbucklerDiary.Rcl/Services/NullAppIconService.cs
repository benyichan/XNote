using SwashbucklerDiary.Rcl.Models;

namespace SwashbucklerDiary.Rcl.Services
{
    public sealed class NullAppIconService : IAppIconService
    {
        public bool IsSupported => false;

        public string GetCurrentKey() => AppIconStyles.DefaultKey;

        public bool SetIcon(string key) => false;

        public void SyncSavedIcon()
        {
        }
    }
}
