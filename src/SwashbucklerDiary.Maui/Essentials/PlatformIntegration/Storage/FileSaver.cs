using CommunityToolkit.Maui.Storage;
#if ANDROID
using Android.Content;
using Android.OS;
using Android.Provider;
using Android.Net;
#endif

namespace SwashbucklerDiary.Maui.Essentials
{
#pragma warning disable CA1416
    public partial class PlatformIntegration
    {
        public Task<bool> SaveFileAsync(string sourceFilePath)
        {
            var fileName = Path.GetFileName(sourceFilePath);
            return SaveFileAsync(fileName, sourceFilePath);
        }

        public async Task<bool> SaveFileAsync(string name, string sourceFilePath)
        {
            if (!File.Exists(sourceFilePath))
            {
                return false;
            }

#if ANDROID
            // 图片直接存入系统相册（Pictures/XNote），不再弹系统文件选择器
            if (IsImageFile(sourceFilePath))
            {
                var saved = await SaveImageToGalleryAsync(name, sourceFilePath).ConfigureAwait(false);
                if (saved)
                {
                    return true;
                }
                // 回退到系统文件保存（部分旧系统/异常情况）
            }
#endif

            using FileStream stream = File.OpenRead(sourceFilePath);
            //Cannot save an existing file
            //https://github.com/CommunityToolkit/Maui/issues/1049
            var isSuccess = await SaveFileAsync(name, stream).ConfigureAwait(false);
            return isSuccess;
        }

        public async Task<bool> SaveFileAsync(string name, Stream stream)
        {
            FileSaverResult? fileSaverResult = await MainThread.InvokeOnMainThreadAsync(() =>
            {
                return FileSaver.Default.SaveAsync(name, stream, default);
            }).ConfigureAwait(false);

            return fileSaverResult.IsSuccessful;
        }

#if ANDROID
        private static bool IsImageFile(string path)
        {
            var ext = Path.GetExtension(path).ToLowerInvariant();
            return ext is ".png" or ".jpg" or ".jpeg" or ".webp" or ".gif" or ".bmp";
        }

        private static string GetImageMimeType(string name)
        {
            var ext = Path.GetExtension(name).ToLowerInvariant();
            return ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                _ => "image/png",
            };
        }

        private static async Task<bool> SaveImageToGalleryAsync(string name, string sourceFilePath)
        {
            try
            {
                var context = Android.App.Application.Context;
                var resolver = context.ContentResolver;
                var mimeType = GetImageMimeType(name);
                var relativeDir = $"{Android.OS.Environment.DirectoryPictures}/XNote";

                if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
                {
                    var values = new ContentValues();
                    values.Put("_display_name", name);
                    values.Put("mime_type", mimeType);
                    values.Put("relative_path", relativeDir);
                    values.Put("is_pending", 1);

                    var uri = resolver.Insert(MediaStore.Images.Media.ExternalContentUri!, values);
                    if (uri is null)
                    {
                        return false;
                    }

                    try
                    {
                        using var input = File.OpenRead(sourceFilePath);
                        using var output = resolver.OpenOutputStream(uri);
                        if (output is null)
                        {
                            resolver.Delete(uri, null, null);
                            return false;
                        }

                        await input.CopyToAsync(output).ConfigureAwait(false);
                        await output.FlushAsync().ConfigureAwait(false);
                    }
                    catch
                    {
                        resolver.Delete(uri, null, null);
                        throw;
                    }

                    var done = new ContentValues();
                    done.Put("is_pending", 0);
                    resolver.Update(uri, done, null, null);
                    return true;
                }

                // Android 9 及以下：直接写入公共 Pictures 目录并通知媒体库扫描
#pragma warning disable CS0618
                var dir = System.IO.Path.Combine(Android.OS.Environment.GetExternalStoragePublicDirectory(Android.OS.Environment.DirectoryPictures)!.AbsolutePath, "XNote");
#pragma warning restore CS0618
                Directory.CreateDirectory(dir);
                var targetPath = System.IO.Path.Combine(dir, name);
                using (var input = File.OpenRead(sourceFilePath))
                using (var output = File.Open(targetPath, FileMode.Create, FileAccess.Write))
                {
                    await input.CopyToAsync(output).ConfigureAwait(false);
                }

                Android.Media.MediaScannerConnection.ScanFile(context, [targetPath], [mimeType], null);
                return true;
            }
            catch
            {
                return false;
            }
        }
#endif
    }
}
