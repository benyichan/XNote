namespace SwashbucklerDiary.Rcl.Models
{
    public sealed record AppIconStyle(string Key, string NameKey, string PreviewImage, string AliasName);

    public static class AppIconStyles
    {
        public const string DefaultKey = "celadon";

        public static readonly IReadOnlyList<AppIconStyle> All = new List<AppIconStyle>
        {
            new("celadon", "Teal", "img/app-icon/celadon.png", "IconCeladon"),
            new("indigo", "Indigo", "img/app-icon/indigo.png", "IconIndigo"),
            new("sunset", "Sunset", "img/app-icon/sunset.png", "IconSunset"),
            new("midnight", "Midnight", "img/app-icon/midnight.png", "IconMidnight"),
            new("sakura", "Sakura", "img/app-icon/sakura.png", "IconSakura"),
        };

        public static AppIconStyle? Find(string? key)
        {
            return All.FirstOrDefault(it => it.Key == key);
        }

        public static bool IsValid(string? key)
        {
            return Find(key) is not null;
        }
    }
}
