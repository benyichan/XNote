namespace SwashbucklerDiary.Shared
{
    public static class SchemeConstants
    {
        public readonly static string[] Schemes = [XNote, SwashbucklerDiary, XiaKeRiJi];

        public const string XNote = "xnote";

        // 保留原版 Scheme，用于解析旧日记内的引用链接（仅在应用内识别，不再向系统注册，避免与官方版冲突）
        public const string SwashbucklerDiary = "swashbucklerdiary";

        public const string XiaKeRiJi = "xiakeriji";
    }
}
