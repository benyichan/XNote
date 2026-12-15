namespace SwashbucklerDiary.Rcl.Services
{
    public interface IAppIconService
    {
        bool IsSupported { get; }

        string GetCurrentKey();

        bool SetIcon(string key);

        void SyncSavedIcon();
    }
}
