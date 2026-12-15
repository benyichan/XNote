namespace SwashbucklerDiary.Shared
{
    /// <summary>
    /// 日记链接索引：从正文提取 [[标题]] / [[标题#^块]] / ![[...]] 以及站内 read/{id} 引用链接。
    /// 一行一条链接记录；用于反链查询与知识图谱，避免每次全文扫描。
    /// </summary>
    public class DiaryLinkModel : BaseModel
    {
        /// <summary>
        /// 来源日记 Id
        /// </summary>
        public Guid DiaryId { get; set; }

        /// <summary>
        /// 目标日记 Id（按标题解析失败时为 null）
        /// </summary>
        public Guid? TargetId { get; set; }

        /// <summary>
        /// 书写时的原始标题文本（未解析或目标改名后仍可追溯）
        /// </summary>
        public string? TargetTitle { get; set; }

        /// <summary>
        /// 块引用时的块 Id（小写，不含 ^）
        /// </summary>
        public string? TargetBlockId { get; set; }

        public bool IsEmbed { get; set; }

        public bool Resolved { get; set; }
    }
}
