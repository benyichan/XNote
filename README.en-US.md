# XNote

An open-source, cross-platform local diary app. **XNote is a modified version of [SwashbucklerDiary (侠客日记)](https://github.com/Yu-Core/SwashbucklerDiary) v1.31.5**, maintained by benyichan.

> English | [简体中文](./README.md)

**Highlights**: gradient share cards (6 palettes × 10 platform sizes, saved straight to the gallery) · zoomable knowledge graph · wiki links, block references and embeds · revision history · syntax highlighting · 5 switchable launcher icons · On This Day with daily reminders. All data stays local by default.

Landing page source: [`docs/index.html`](./docs/index.html) (point GitHub Pages at `/docs` on `master`).

---

## ✨ What XNote adds

With thanks to [SwashbucklerDiary (侠客日记)](https://github.com/Yu-Core/SwashbucklerDiary) for the open-source foundation, XNote focuses on what happens *after* you write.

### Gradient share cards for every platform

The share dialog turns any diary into a high-resolution card with 6 gradient palettes (Aurora, Mist, Deep sea, Peach, Lime, Dusk), 10 fixed aspect ratios plus auto height, per-item toggles for date/weather-mood-location/tags/footer, auto-fit text and scaled preview. On Android, saving writes directly to the system gallery at `Pictures/XNote`; sharing opens the system share sheet. A 3:4 card exports at 3300×4397 in the device test.

![Share dialog with themes, sizes and palettes](./docs/assets/share-dialog-gradient.png)

![Deep sea 3:4 gradient card](./docs/assets/share-card-3x4.png)

![9:16 portrait preview](./docs/assets/share-dialog-9x16.png)

### Connected knowledge

`[[wiki links]]` are indexed and clickable, block references and embeds reuse atomic content, and the knowledge graph supports pinch- and wheel-zoom, panning, plus zoom buttons. Revision history can preview and restore earlier versions; code blocks get syntax highlighting on both the reading view and the share card.

### Personal touches

Five self-designed launcher icons can be switched at runtime on Android (Mine → App icon). On This Day groups past years on the same date with a home gallery card and a local 09:00 reminder. Random review, privacy mode, tags, weather/mood/location, multi-format export, WebDAV backup and LAN sync are also available, with 12 UI languages.

![Five switchable app icons](./docs/assets/app-icon-styles.png)

---

## ⚖️ License and upstream notice (read first)

This repository follows the upstream license and publishes the **complete source**. No additional restrictions are imposed.

| Item | Details |
| --- | --- |
| License | **GNU Affero General Public License v3.0 (AGPL-3.0)**, same as upstream. Full text: [LICENSE.txt](./LICENSE.txt) |
| Upstream | **Yu-Core/SwashbucklerDiary** v1.31.5 — <https://github.com/Yu-Core/SwashbucklerDiary> |
| Upstream license | AGPL-3.0. Copyright in the original work remains with the original author(s); all upstream copyright notices and the license text are preserved |
| Modification notice | This is a **modified version**, prominently declared here per AGPL-3.0 §5. See "Changes from upstream" below |
| Modified by | benyichan (since 2026-12-08) |
| Complete source | This repository is the complete corresponding source of the modified work; no source files were withheld |
| §13 obligation | If you run a modified version and allow users to interact with it over a network, you must offer those users the corresponding source of your modified version |

- The upstream original READMEs are preserved verbatim in [UPSTREAM.md](./UPSTREAM.md) and [UPSTREAM.en-US.md](./UPSTREAM.en-US.md) for attribution and provenance only.
- `SwashbucklerDiary` remains in namespaces, project names and technical identifiers to preserve compatibility; it is not XNote's user-facing brand.
- "SwashbucklerDiary / 侠客日记" is the upstream project name and belongs to its authors. XNote claims no upstream trademark authorization; it only uses the source code under AGPL-3.0.
- See [NOTICE.md](./NOTICE.md) for the §5(a) modification notice.

---

## Changes from upstream

1. **Brand and identity:** renamed to XNote; Android application id `com.benyi.xnote` (`com.benyi.xnote.debug` for debug), co-installable with the official app; only `xnote://` is registered as URL scheme (legacy schemes are still recognized in-app for old note links); icons, splash, default avatar and signature replaced.
2. **Upstream entry points removed:** upstream update check disabled; ICP number, store-review and sponsor entries removed from the About page; original author contact and sponsor QR codes removed; user agreement and privacy policy rewritten for XNote (fully local, zero collection).
3. **Image sharing reworked:** the share dialog now offers 6 base themes (Minimal / Note / Archival / Letter / Gallery / Night) plus a new gradient theme with 6 gradient palettes, toggles for date, weather-mood-location, tags and footer, 10 platform size presets, 3 text palettes, snapdom hi-res export, direct save to the Android gallery and system sharing (`XNote_yyyyMMdd_HHmmss.png`).
4. **On This Day:** new `/onThisDay` page grouping diaries from previous years on the same month/day, waterfall layout by year; horizontal gallery card on the home page; calendar and settings entry points.
5. **Daily reminder:** a local 09:00 notification ("N years ago, X diaries") with deep link, once-per-day dedupe, no push when there is no data, ROM background-freeze fallback, and an off switch.
6. **Translations:** new UI strings for the above features across 12 languages.
7. **Knowledge network:** wiki-link index, block references/embeds, code highlighting and revision history.
8. **Knowledge graph:** pinch/wheel zoom, panning and zoom buttons with hit-testing in world coordinates.
9. **Launcher icons:** five XNote icons with runtime switching via Android activity-alias (Mine → App icon).

---

## Related documents

- Landing page source: [`docs/index.html`](./docs/index.html) (GitHub Pages: `/docs` on `master`)
- Download and install guide: [`download-guide.md`](./download-guide.md)
- Directory structure: [`directory-structure.md`](./directory-structure.md)
- Preserved upstream READMEs: [`UPSTREAM.md`](./UPSTREAM.md) / [`UPSTREAM.en-US.md`](./UPSTREAM.en-US.md)

---

## Features and tech

Local-first Markdown diary with privacy mode, media attachments, diagrams, tags, weather/mood/location, multi-format export, WebDAV backup and LAN sync — plus XNote's image sharing and On This Day features.

Built with .NET 10, C#, Blazor Hybrid + MAUI, Blazor WebAssembly, Gir.Core, Masa.Blazor, Vditor, SqlSugar and Serilog. Solution files: `SwashbucklerDiary.Maui.slnx`, `SwashbucklerDiary.WebAssembly.slnx`, `SwashbucklerDiary.Gtk.slnx`, `SwashbucklerDiary.Server.slnx`. Most XNote changes live in `src/SwashbucklerDiary.Rcl/`.

Platforms: Android 8.0 (API 26)+, Windows 10 1809+, macOS 12+, Web, Linux (iOS untested, as upstream).

---

## Known issues

- **Inherited dependency advisories:** MySqlConnector 2.2.5 (moderate), SQLitePCLRaw.lib.e_sqlite3 2.1.11 (high). XNote uses the `bundle_green` SQLite driver locally; assess before upgrading.
- Delivered APKs are signed with a local debug key, for verification/self-install only.
- `.github/workflows/` are inherited upstream workflows and are not adapted for XNote.
- New features were verified in a real browser on the WebAssembly build (Playwright); Android real-device acceptance testing is left to users.

---

## License

[GNU AGPL-3.0](./LICENSE.txt) © 2007 Free Software Foundation, Inc.

Upstream copyright belongs to Yu-Core and contributors; modifications copyright benyichan. See [NOTICE.md](./NOTICE.md).
