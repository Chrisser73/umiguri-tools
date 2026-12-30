<p align="center">
  <b>English</b> · <a href="README.ja.md">日本語</a>
</p>

<p align="center">
  <img src="docs/images/banner.png" alt="Umiguri Tools" width="880">
</p>

<p align="center">
  <b>Checks, repairs and converts the charts in your <a href="https://umgr.inonote.jp/en/">UMIGURI NEXT</a> song folder.</b><br>
  One small EXE for Windows. Nothing to install, and every change can be undone.
</p>

<div align="center">

[![Buy Me a Coffee](https://img.shields.io/badge/Buy_Me_a_Coffee-Ko--fi-967B69?style=for-the-badge&logo=ko-fi&logoColor=white&labelColor=4F3727&color=F6D55C)](https://ko-fi.com/crysercore)

### [⬇ Download UmiguriTools.exe](https://github.com/Chrisser73/umiguri-tools/releases/latest/download/UmiguriTools.exe)

[Features](#features) · [Getting Started](#getting-started) · [Difficulties](#difficulties) · [Good to Know](#good-to-know) · [Build](#build) · [License](#license)

</div>

<p align="center">
  <img src="docs/images/screenshot.png" alt="Song list with format, status, missing content and levels" width="880">
</p>

<p align="center">
  <img src="docs/images/repair.png" alt="Details of a song with the planned repair" width="880"><br>
  <sub>Before you click, you see what Repair will do. The songs in the pictures are made up.</sub>
</p>

## Features

- 🔍 **Scan:** finds your game and shows format, status, levels and missing content of every song.
- 🎯 **Map difficulties:** moves wrongly numbered charts from WORLD'S END to ULTIMA, so all levels can be selected.
- 🔧 **Repair:** brings back missing audio, covers and charts, fixes wrong entries and keeps the genre.
- 🔄 **Convert SUS to UGC:** converts many songs at once, with the correct difficulties.
- 🎤 **Switch audio:** picks another audio file for all charts of a song, for example another vocal version.
- 📦 **Move out broken songs:** parks songs without audio outside the music folder until they are complete.
- 👻 **Show moved out:** lists the parked songs in grey. **Back to music** returns them to their old place and checks them again.
- 🗑️ **Delete:** takes the checked songs out of the library, after a clear Yes or No.
- 👯 **Find duplicates:** marks songs you have twice. It never deletes them on its own.
- ↩️ **Undo:** takes back the last run. The originals are kept in a backup.
- 🌐 **Six languages:** English, 日本語, Deutsch, 한국어, 简体中文, Français.

## Getting Started

1. Download [UmiguriTools.exe](https://github.com/Chrisser73/umiguri-tools/releases/latest/download/UmiguriTools.exe) and start it. It needs 64-bit Windows 10 or 11.
2. The tool looks for the game on its own. If it does not find it, use **Choose folder**.
3. Check the songs you want to change and click an action. The tool explains it and asks before it starts.
4. Restart UMIGURI.

> [!NOTE]
> The EXE is not signed, so Windows may show a SmartScreen warning at the first start.

All versions are on the [release page](https://github.com/Chrisser73/umiguri-tools/releases).

## Difficulties

Many SUS charts with the levels Easy to Master store Master as `#DIFFICULTY 4`. UMIGURI reads 4 as WORLD'S END and shows the whole song there. **Map** changes it to 5:

| Chart | Easy | Normal | Hard | Expert | Master |
|---|---|---|---|---|---|
| UMIGURI | BASIC (0) | ADVANCED (1) | EXPERT (2) | MASTER (3) | ULTIMA (5) |

Real WORLD'S END charts are left alone. Unclear cases are marked **Needs a look** and only change if you check them yourself.

## Good to Know

- **Conversion** follows the output of Margrete 1.9.3. A song is converted completely or not at all: if a note could get lost, its SUS files stay.
- **Switching audio** keeps the offset. The notes only match if both versions have the same timing.
- **Backups** are in `data\_umiguri-tools-backup`, songs that were moved out are in `data\_broken-songs`.
- **Deleted songs** stay in the backup folder until you delete that folder yourself. They take up disk space until then.
- **Songs** belong in `data\music\Genre\Song`. Repair moves folders that are somewhere else.

## Build

Windows is all you need, the C# compiler ships with it.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

The result is `dist\UmiguriTools.exe`. All texts of the tool are in `src/Lang.cs`.

## License

[MIT](LICENSE)

Umiguri Tools is an unofficial fan project and not affiliated with the makers of UMIGURI. It contains neither the game nor any songs.
