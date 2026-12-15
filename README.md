# XNote

一个开源、跨平台的本地日记应用。**XNote 是基于 [侠客日记（SwashbucklerDiary）](https://github.com/Yu-Core/SwashbucklerDiary) v1.31.5 的二次开发版本**，由 benyichan 修改并公开源码。

> 简体中文 | [English](./README.en-US.md)

**特色速览**：渐变分享卡（6 配色 × 10 种平台尺寸，直接存相册）· 知识图谱缩放平移 · 双链与块引用/嵌入 · 修改历史 · 代码高亮 · 5 套可切换桌面图标 · 某年今日与每日提醒。全部数据默认留在本地。

官网落地页源码在 [`docs/index.html`](./docs/index.html)（GitHub Pages 设为 `master` 分支的 `/docs` 目录即可访问）。

---

## ✨ XNote 本体特色功能

感谢 [侠客日记（SwashbucklerDiary）](https://github.com/Yu-Core/SwashbucklerDiary) 提供的开源基础。在这个基础上，XNote 把重点放在「写完之后怎么用好这些文字」：

### 1. 渐变分享卡 + 多平台尺寸

阅读页「分享 → 图片分享」可以把任意一篇日记变成高清卡片：

- **6 套渐变方案**：极光（浅蓝→紫→粉）、晨雾（冷灰白）、深海（深青绿玻璃质感）、蜜桃、青柠、暮紫（深色玻璃）；浅色方案白底内卡，深色方案浅字内卡。
- **10 种画布比例**：1:1 正方形、3:4 小红书、3:5 小红书长文、4:3 Instagram、7:5 Pinterest、9:16 抖音、16:9 YouTube、12:16 微博、210:297 A4 纸、105:297 PDF 双列，外加自适应长图。
- 日期、天气心情地点、标签、落款可逐项开关；预览等比缩放，长文自动收缩字号；固定画布按 3 倍渲染（3:4 实测导出 3300×4397）。
- Android 上点保存**直接写入系统相册** `Pictures/XNote`，不再弹出存储位置选择；也可调起系统分享。文件名 `XNote_yyyyMMdd_HHmmss.png`。

![渐变分享卡对话框：主题、尺寸与配色](./docs/assets/share-dialog-gradient.png)

![深海配色 3:4 小红书渐变分享卡](./docs/assets/share-card-3x4.png)

![9:16 抖音尺寸预览](./docs/assets/share-dialog-9x16.png)

### 2. 知识网络：双链、块引用与知识图谱

- `[[双链]]` 自动解析并生成索引，点击链接直接跳转到对应日记。
- 支持块引用与块嵌入（`![[日记#^块ID]]`），内容原子化复用。
- 知识图谱节点、连线与布局基于本地日记生成；支持**双指捏合 / 滚轮缩放、空白拖动平移**，点节点打开原文，左下角提供放大、缩小、复位按钮。

### 3. 修改历史与 Markdown 排版

- 每次保存保留版本记录，可在修改历史页查看并确认还原。
- Vditor 提供 Markdown 即时渲染、数学公式、流程图等；XNote 为代码块接入代码高亮，并让分享卡中的强调色跟随所选渐变方案。

### 4. 可切换的桌面图标

青绿、靛蓝、暖橙、午夜、樱粉 5 套图标，运行时切换桌面入口（Android activity-alias），应用内提供预览与确认。

![五套 XNote 桌面图标](./docs/assets/app-icon-styles.png)

### 5. 回顾与其它体验

- **某年今日**：按年份聚合往年同月同日日记，首页横滑轻画廊 + 每天 09:00 本地提醒。
- **随机回顾**、隐私模式、标签、天气/心情/位置、多格式导出、WebDAV 备份、局域网同步。
- 12 种界面语言；Android、Windows、macOS、Web、Linux 多端可用（iOS 沿用上游标注，未实测）。

---

## ⚖️ 开源协议与上游声明（请先阅读）

本仓库遵守上游许可证，**完整源码公开**，不附加任何额外限制。

| 项目 | 说明 |
| --- | --- |
| 本项目许可证 | **GNU Affero General Public License v3.0（AGPL-3.0）**，与上游一致。全文见 [LICENSE.txt](./LICENSE.txt) |
| 上游项目 | **Yu-Core/SwashbucklerDiary（侠客日记）** v1.31.5，<https://github.com/Yu-Core/SwashbucklerDiary> |
| 上游许可证 | AGPL-3.0；上游原始代码与版权归原作者所有，本仓库完整保留其版权声明与许可证文本 |
| 修改事实 | 本仓库是**修改版本**，依据 AGPL-3.0 第 5 节在此显著声明；修改内容见下文「相对上游的修改」 |
| 修改者 | benyichan（2026-12-08 起） |
| 完整源码 | 本仓库即修改后的完整对应源码，未剔除任何源文件、未做闭源分发 |
| 第 13 节义务 | 若将修改后的 XNote 用于通过网络向公众提供服务，须向服务使用者提供该修改版的完整源码（AGPL-3.0 §13） |

补充说明：

- 上游原始 README 已**逐字归档**为 [UPSTREAM.md](./UPSTREAM.md) 与 [UPSTREAM.en-US.md](./UPSTREAM.en-US.md)，仅用于来源与版权声明留存，不代表 XNote 的功能或下载渠道。
- `SwashbucklerDiary` 在代码中主要作为命名空间、项目名与技术标识符保留（改动会破坏编译与兼容性），**不是 XNote 面向用户的品牌名称**。
- 「侠客日记 / SwashbucklerDiary」名称及相关权利归上游作者；XNote 为本项目名称。本项目未主张任何上游商标授权，仅依 AGPL-3.0 使用其源代码。
- 依据协议第 4、5、6 节，用户可以复制、修改、再分发本软件，前提是遵守 AGPL-3.0 全部条款，包括保持同协议授权与提供源码。

---

## 相对上游的修改

1. **品牌与身份**：应用名改为 XNote；Android 包名改为 `com.benyi.xnote`（debug 为 `com.benyi.xnote.debug`），可与官方版共存；URL Scheme 仅注册 `xnote://`（旧 scheme 保留应用内识别以兼容老日记里的引用链接）；图标、启动图、默认头像与签名为 XNote 自有素材。
2. **移除上游入口**：关闭上游更新检查（不指向原版 Release）；关于页移除原作者 ICP 备案号、商店好评与赞助入口；移除原作者联系方式与赞助收款码；用户协议与隐私政策按 XNote 实际（纯本地、零收集）重写。
3. **图片分享重做**：阅读页「分享 → 图片分享」改为预览对话框，可实时切换 6 套基础主题（极简 / 便签 / 档案 / 信笺 / 画廊 / 墨夜）与新增的渐变主题（6 套渐变配色），独立控制日期、天气心情地点、标签与落款的显示；新增 10 种社交平台尺寸预设、3 种基础文字配色（青绿 / 靛蓝 / 琥珀），snapdom 高清导出并直接保存到 Android 系统相册或调起系统分享。
4. **某年今日**：新增 `/onThisDay` 页面，聚合往年同月同日日记，按年份倒序分组、瀑布流布局；首页提供横滑轻画廊卡片（无数据自动隐藏）；日历页与设置页提供入口与开关。
5. **某年今日提醒**：每天 09:00 本地推送「N 年前，共 X 篇日记」，点击直达页面；当日只推一次，无往年日记不推；含国产 ROM 后台冻结兜底与开机重排，可在设置中关闭。
6. **多语言**：新增界面文本与上述功能的语言键，覆盖 12 种语言。
7. **知识网络增强**：双链索引、块引用/嵌入、代码高亮、修改历史；
8. **知识图谱**：节点连线可缩放平移，新增放大/缩小/复位按钮与命中坐标换算；
9. **桌面图标**：新增 5 套 XNote 自有图标与 Android activity-alias 运行时切换页面（我的 → 应用图标）。

---

## 功能

沿用上游的本地优先体验：Markdown 即时渲染、数据全部存储在本地、隐私模式、图片/音频/视频、公式与图表、标签与天气心情位置、多格式导出、WebDAV 备份、局域网同步。XNote 在此基础上增加了上述图片分享与「某年今日」能力。

- 支持平台：Android 8.0（API 26）+、Windows 10 1809+、macOS 12+、Web、Linux（iOS 未实测，沿用上游标注）。
- 支持语言：ar-EG、de-DE、en-US、es-ES、fr-FR、ja-JP、ko-KR、pt-BR、ru-RU、vi-VN、zh-CN、zh-TW。

---

## 相关文档

- 官网落地页源码：[`docs/index.html`](./docs/index.html)（GitHub Pages 指向 `master` 分支 `/docs`）
- 下载与安装指南：[`download-guide.md`](./download-guide.md)
- 项目目录结构：[`directory-structure.md`](./directory-structure.md)
- 上游原始 README：[`UPSTREAM.md`](./UPSTREAM.md) / [`UPSTREAM.en-US.md`](./UPSTREAM.en-US.md)

---

## 技术栈与源码结构

沿用上游架构：.NET 10 / C# / Blazor Hybrid + MAUI（Android）、Blazor WebAssembly、Gir.Core、Masa.Blazor、Vditor、SqlSugar、Serilog。

仓库根目录提供多个解决方案文件：

- `SwashbucklerDiary.Maui.slnx` — MAUI 应用（Android 等平台）
- `SwashbucklerDiary.WebAssembly.slnx` — WebAssembly 版
- `SwashbucklerDiary.Gtk.slnx` — GTK 桌面版
- `SwashbucklerDiary.Server.slnx` — Server 版
- `src/SwashbucklerDiary.Rcl/` — 共享 Razor 组件库（XNote 主要改动所在）

构建需 .NET 10 SDK 与对应工作负载（移动开发 / wasm-tools 等），打开上述 `.slnx` 构建即可；上游环境说明见 [UPSTREAM.md](./UPSTREAM.md)，项目结构见 [directory-structure.md](./directory-structure.md)。

---

## 已知事项

- **依赖告警（上游既有，本轮未修改）**：MySqlConnector 2.2.5（中危）、SQLitePCLRaw.lib.e_sqlite3 2.1.11（高危）。XNote 本地 SQLite 实际使用 `bundle_green` 驱动，升级前请自行评估。
- **APK 签名**：已交付 APK 使用本机 debug 密钥签名，仅用于验证与自安装，不代表发布级签名。
- **CI 配置**：`.github/workflows/` 为上游遗留 workflow，尚未针对 XNote 适配；Fork 后如需自动构建请自行修改。
- 新功能已在 WebAssembly 版经真实浏览器（Playwright）验证；Android 真机验收仍以使用者实测为准。

---

## 许可

[GNU AGPL-3.0](./LICENSE.txt) © 2007 Free Software Foundation, Inc.

上游版权归 Yu-Core 及原作者所有；修改部分版权归 benyichan。参见 [NOTICE.md](./NOTICE.md)。
