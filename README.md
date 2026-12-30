[Deutsch](README.de.md)

# Umiguri Tools

Windows tool that checks and repairs SUS charts in an [UMIGURI](https://umgr.inonote.jp/en/) installation.
A single EXE, nothing to install, runs on any 64-bit Windows 10/11.

## Why

Project Sekai stores Master as `#DIFFICULTY 4`. UMIGURI reads 4 as WORLD'S END and shows the whole song there,
without a difficulty selection. With 5 (ULTIMA) all five difficulties can be selected.

| Project Sekai | Easy | Normal | Hard | Expert | Master |
|---|---|---|---|---|---|
| UMIGURI | BASIC (0) | ADVANCED (1) | EXPERT (2) | MASTER (3) | ULTIMA (5) |

## Features

- **Find the game:** last used folder, own folder, running game, shortcuts. On the first start also all local drives, with a progress bar. A folder can be chosen by hand.
- **Languages:** English (default), Japanese, German, Korean, Chinese (simplified), French. The choice is saved.
- **Scan:** lists the difficulties and levels of each song and counts mappable, repairable, broken and duplicate songs.
- **Map:** rewrites `#DIFFICULTY`. For Project Sekai charts with clear file names (`easy` … `master`) other wrong numbers are corrected too.
- **Repair:** copies charts, audio and covers from subfolders into the song folder, corrects wrong audio entries and moves songs that are not at `music\Genre\Song`.
- **Move out broken:** moves songs without audio to `data\_broken-songs`. That folder is scanned too. Once the audio is there, "Back to music" returns the song.
- **Duplicates:** are only marked, never deleted.
- **Undo:** takes back the last run. Originals are kept in `data\_umiguri-tools-backup`.

Real WORLD'S END charts are left alone. Unclear cases are marked "Needs a look" and are mapped only if you check them yourself.
UGC charts are scanned but not mapped.

## Build

Needs only Windows, the compiler is part of the .NET Framework.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

Result: `dist\UmiguriTools.exe`

All UI texts are in `src/Lang.cs`.
