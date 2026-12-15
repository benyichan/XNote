namespace SwashbucklerDiary.Shared
{
    /// <summary>
    /// 日记内的可寻址内容块：Obsidian 风格的段落末尾 ` ^blockid`。
    /// 保存日记时解析入库，正文里保留原标记（预览层负责隐藏并挂锚点），
    /// 供 [[标题#^blockid]] 引用与 ![[标题#^blockid]] 嵌入使用。
    /// </summary>
    public class DiaryBlockModel : BaseModel
    {
        public Guid DiaryId { get; set; }

        /// <summary>
        /// 块 Id，统一小写
        /// </summary>
        public string BlockId { get; set; } = string.Empty;

        /// <summary>
        /// 块正文（已去掉末尾的 ^blockid 标记）
        /// </summary>
        public string? Content { get; set; }

        public int SortOrder { get; set; }
    }
}
