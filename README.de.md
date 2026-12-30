[English](README.md)

# Umiguri Tools

Windows-Tool, das SUS-Charts in einer [UMIGURI](https://umgr.inonote.jp/)-Installation prüft und repariert.
Eine einzelne EXE ohne Installation, läuft auf jedem Windows 10/11.

## Warum

Project Sekai speichert Master als `#DIFFICULTY 4`. UMIGURI liest 4 als WORLD'S END und zeigt den ganzen Song
dort ohne Stufenauswahl. Mit 5 (ULTIMA) sind alle fünf Stufen wählbar.

| Project Sekai | Easy | Normal | Hard | Expert | Master |
|---|---|---|---|---|---|
| UMIGURI | BASIC (0) | ADVANCED (1) | EXPERT (2) | MASTER (3) | ULTIMA (5) |

## Funktionen

- **Spiel finden:** zuletzt benutzter Ordner, eigener Ordner, laufendes Spiel, Verknüpfungen. Beim ersten Start auch alle lokalen Laufwerke, mit Fortschrittsanzeige. Auch von Hand wählbar.
- **Sprachen:** Englisch (Standard), Japanisch, Deutsch, Koreanisch, Chinesisch (vereinfacht), Französisch. Die Auswahl wird gespeichert.
- **Scannen:** listet pro Song die Stufen mit Level und zählt mappbare, reparierbare, kaputte und doppelte Songs.
- **Mappen:** schreibt `#DIFFICULTY` um. Bei Project-Sekai-Charts mit eindeutigen Dateinamen (`easy` … `master`) werden auch andere falsche Nummern korrigiert.
- **Reparieren:** kopiert Charts, Audio und Cover aus Unterordnern in den Songordner, korrigiert falsche Audio-Einträge und verschiebt Songs, die nicht unter `music\Genre\Song` liegen.
- **Kaputte auslagern:** verschiebt Songs ohne Audio nach `data\_broken-songs`. Der Ordner wird mitgescannt. Sobald das Audio da ist, geht der Song mit „Zurück in music“ zurück.
- **Duplikate:** werden nur markiert, nie gelöscht.
- **Rückgängig:** nimmt den letzten Lauf zurück. Originale liegen in `data\_umiguri-tools-backup`.

Echte WORLD'S-END-Charts bleiben unberührt. Unklare Fälle stehen auf „Prüfen“ und werden nur gemappt, wenn man sie selbst anhakt.
UGC-Charts werden gescannt, aber nicht gemappt.

## Bauen

Braucht nur Windows, der Compiler ist im .NET Framework enthalten.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

Ergebnis: `dist\UmiguriTools.exe`
