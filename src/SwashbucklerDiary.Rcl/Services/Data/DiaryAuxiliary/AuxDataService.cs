using SqlSugar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace SwashbucklerDiary.Rcl.Services
{
    /// <summary>
    /// 新增辅助表（历史/链接索引/块索引）的公共基座：
    /// 与 BaseRepository 同口径，按「隐私模式」开关把读写路由到主库或隐私库，
    /// 这样历史快照、链接索引不会跨库泄漏隐私日记内容。
    /// </summary>
    public abstract class AuxDataService
    {
        private readonly ISqlSugarClient _sqlSugar;
        private readonly ISettingService _settingService;

        protected AuxDataService(ISqlSugarClient sqlSugar, ISettingService settingService)
        {
            _sqlSugar = sqlSugar;
            _settingService = settingService;
        }

        protected ISqlSugarClient Context => _sqlSugar.AsTenant().GetConnection(
            _settingService.GetTemp(it => it.PrivacyMode)
                ? SQLiteConstants.PrivacyDatabaseFilename
                : SQLiteConstants.MainDatabaseFilename);

        protected static string ComputeContentHash(string? title, string? content)
        {
            byte[] bytes = Encoding.UTF8.GetBytes((title ?? string.Empty) + "\n" + (content ?? string.Empty));
            return Convert.ToHexString(SHA256.HashData(bytes));
        }

        protected static string Compress(string content)
        {
            using var output = new MemoryStream();
            using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
            {
                byte[] raw = Encoding.UTF8.GetBytes(content);
                gzip.Write(raw, 0, raw.Length);
            }

            return Convert.ToBase64String(output.ToArray());
        }

        protected static string Decompress(string? compressed)
        {
            if (string.IsNullOrEmpty(compressed))
            {
                return string.Empty;
            }

            try
            {
                byte[] raw = Convert.FromBase64String(compressed);
                using var input = new MemoryStream(raw);
                using var gzip = new GZipStream(input, CompressionMode.Decompress);
                using var reader = new StreamReader(gzip, Encoding.UTF8);
                return reader.ReadToEnd();
            }
            catch
            {
                // 历史数据损坏时按空内容处理，不影响页面其余部分
                return string.Empty;
            }
        }
    }
}
