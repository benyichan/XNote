using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SwashbucklerDiary.Rcl.Components;
using SwashbucklerDiary.Rcl.Services;

namespace SwashbucklerDiary.Rcl.Extensions
{
    public static partial class ServiceCollectionExtensions
    {
        public static IServiceCollection AddRclDependencyInjection(this IServiceCollection services)
        {
            services.TryAddScoped<InputJSModule>();
            services.TryAddScoped<AudioInterop>();
            services.TryAddScoped<ScreenshotJSModule>();
            services.TryAddScoped<IOnThisDayReminder, NullOnThisDayReminder>();
            // 历史 / 链接索引 / 块索引：无状态封装，按作用域注册（MAUI 单作用域下等同单例，Server 下随请求）
            services.TryAddScoped<IDiaryHistoryService, DiaryHistoryService>();
            services.TryAddScoped<IDiaryLinkService, DiaryLinkService>();
            services.TryAddScoped<IDiaryBlockService, DiaryBlockService>();
            // 桌面图标样式：非 MAUI 宿主（Web/Server 等）使用空实现
            services.TryAddSingleton<IAppIconService, NullAppIconService>();
            return services;
        }
    }
}
