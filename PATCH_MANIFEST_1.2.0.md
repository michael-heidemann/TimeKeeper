# TimeKeeper 1.2.0 Office compatibility patch

## Purpose

Adds a genuine Excel 97-2003 `.xls` report format for the older Office workstation while preserving the modern `.xlsx` report and adding CSV fallback.

## Application changes

- `AdminForm.cs` — changes **Export Excel** to **Export Report** and adds `.xls`, `.xlsx`, and `.csv` choices.
- `ReportExporter.cs` — new isolated report-writing component for BIFF8 `.xls`, Open XML `.xlsx`, and UTF-8 CSV. NPOI alignment and border enums are explicitly aliased to prevent collisions with the WinForms enum names.
- `TimeKeeper.csproj` — updates the application to 1.2.0 and adds NPOI 2.7.6.
- `app.manifest` — updates the assembly identity to 1.2.0.0.

## Build and installer changes

- `build-installer.ps1` — defaults to version 1.2.0.
- `installer/TimeKeeper.iss` — defaults to version 1.2.0.
- `CODE_SIGNING.md` — updates example output paths and commands to 1.2.0.
- `GITHUB_PUBLISHING.md` — updates release commands, tag, and asset name to 1.2.0.

## Documentation changes

- `README.md` — documents the three report formats and Office independence.
- `USER_README.txt` — tells the administrator to use `.xls` on older Office.
- `REPORT_COMPATIBILITY.md` — root-cause analysis and compatibility test procedure.
- `RELEASE_NOTES_1.2.0.md` — complete release and upgrade notes.

## Unchanged data

This patch contains no database migration. The existing database under `%LOCALAPPDATA%\TimeKeeper` remains in place when 1.2.0 is installed over 1.1.0.

## Build command

```powershell
cd "C:\Users\Administrator\source\repos\TimeKeeper"

powershell.exe -NoProfile -ExecutionPolicy Bypass `
    -File ".\build-installer.ps1" `
    -Version "1.2.0"
```

Expected installer:

```text
artifacts\installer\TimeKeeper-Setup-1.2.0-Windows.exe
```
