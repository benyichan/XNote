# XNote 下载与安装指南

> XNote 是基于侠客日记（SwashbucklerDiary）v1.31.5 的二次开发版本，Android 包名 `com.benyi.xnote`，可与官方版共存安装。源码与许可证见 [README.md](./README.md)。

## Android（当前主要交付平台）

- 在本仓库 [Releases](https://github.com/benyichan/XNote/releases) 下载最新 `XNote-v*-Signed.apk`。当前本地验收版本为 `XNote-v0.1.3-Signed.apk`（约 88 MB，Android 8.0 / API 26 及以上）。
- 安装前在系统中允许「未知来源应用」安装；首次启动需阅读并同意 XNote 的用户协议与隐私政策。
- 已交付 APK 使用本地 debug 证书签名，适合自安装与验证，**不代表发布级签名**。如从旧版 XNote 覆盖安装失败（签名不同），需先卸载旧版；卸载会清除本机日记数据，请先备份。
- 同签名的后续版本覆盖安装会保留数据。

XNote v0.1.3 包含：渐变分享卡（6 配色 × 10 平台尺寸）、知识图谱缩放平移、双链与块引用/嵌入、修改历史、代码高亮、5 套可切换桌面图标、某年今日与提醒，以及 Android 图片直接保存到相册。

## 其它平台

源码保留上游的多目标解决方案：`SwashbucklerDiary.WebAssembly.slnx`（Web）、`SwashbucklerDiary.Gtk.slnx`（Linux/GTK）、`SwashbucklerDiary.Maui.slnx`（Windows/macOS/Android）与 `SwashbucklerDiary.Server.slnx`。需自行用 .NET 10 SDK 与对应工作负载构建；这些目标尚未随本次 XNote 改动逐端打包验收。

- Windows：可自行构建 MSIX 或绿色 zip，需要 MAUI / Windows 工作负载。
- macOS / Linux：需对应 MAUI / Gir.Core 工作负载。
- Web：可用 `dotnet publish src/SwashbucklerDiary.WebAssembly/SwashbucklerDiary.WebAssembly.csproj -c Release` 发布静态站点。
- iOS：沿用上游标注，未做真机验证。

## 数据与隐私

- 日记数据默认保存在设备本地 SQLite 库；XNote 不上传、不收集用户内容。
- 可用 WebDAV 备份与局域网同步，在应用设置中自行配置。
- AGPL-3.0 §13：若将修改版用于向公众提供网络服务，须向使用者提供完整对应源码。
