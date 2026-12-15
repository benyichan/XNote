using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Services;

namespace SwashbucklerDiary.Rcl.Pages
{
    public partial class LocalBackupsPage : ImportantComponentBase
    {
        private bool showBackups;

        private bool showRestore;

        private string? restoreFilePath;

        [Inject]
        private IDiaryFileManager DiaryFileManager { get; set; } = default!;

        [Inject]
        private ILogger<LocalBackupsPage> Logger { get; set; } = default!;

        private async Task Backups()
        {
            showBackups = false;
            var flag = await PlatformIntegration.TryStorageWritePermission();
            if (!flag)
            {
                await AlertService.InfoAsync(I18n.T("Please grant permission for storage writing"));
                return;
            }

            AlertService.StartLoading();

            try
            {
                string filePath = await DiaryFileManager.ExportDBAsync(true);
                string name = DiaryFileManager.GetBackupFileName();
                bool isSuccess = await PlatformIntegration.SaveFileAsync(name, filePath);
                if (isSuccess)
                {
                    await AlertService.SuccessAsync(I18n.T("Backup successful"));
                }
            }
            catch (Exception e)
            {
                // 导出/保存异常统一提示，不让异常冒到 ErrorBoundary 整屏报错
                Logger.LogError(e, "Backup fail");
                await AlertService.ErrorAsync(I18n.T("Backup failed"));
            }
            finally
            {
                AlertService.StopLoading();
            }
        }

        private async Task Restore()
        {
            restoreFilePath = string.Empty;
            restoreFilePath = await PlatformIntegration.PickZipFileAsync();
            if (string.IsNullOrEmpty(restoreFilePath))
            {
                return;
            }

            showRestore = true;
        }

        private async Task ConfirmRestore()
        {
            showRestore = false;
            StateHasChanged();

            if (string.IsNullOrEmpty(restoreFilePath))
            {
                await AlertService.ErrorAsync(I18n.T("Restore failed"));
                return;
            }

            AlertService.StartLoading();

            try
            {
                bool flag = await DiaryFileManager.ImportDBAsync(restoreFilePath);
                if (flag)
                {
                    await AlertService.SuccessAsync(I18n.T("Restore successfully"));
                }
                else
                {
                    await AlertService.ErrorAsync(I18n.T("Restore failed"));
                }
            }
            catch (Exception e)
            {
                // 非 zip、损坏的压缩包、包内缺少 .db3 等都会抛异常：给「恢复失败」提示而不是整屏错误页
                Logger.LogError(e, "Restore fail");
                await AlertService.ErrorAsync(I18n.T("Restore failed"));
            }
            finally
            {
                AlertService.StopLoading();
            }
        }
    }

}
