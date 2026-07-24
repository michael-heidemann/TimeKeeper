# Publishing TimeKeeper to GitHub

## Why Visual Studio failed

Files beneath `.vs/TimeKeeper/FileContentIndex` are transient Visual Studio search-index files. They can be created, renamed, locked, or removed while Git is scanning them. They are workstation-specific and must never be committed.

The repository `.gitignore` excludes:

- `.vs/` and `*.vsidx`
- `bin/`, `obj/`, and `TestResults/`
- `artifacts/` and `publish/`
- local SQLite databases
- Visual Studio user settings

The `artifacts` directory is intentionally excluded because installers are generated release binaries. Upload the final setup executable as a GitHub Release asset instead.

## Repair an existing local repository

Close Visual Studio, open PowerShell in the TimeKeeper project directory, and run:

```powershell
git status
git rm -r --cached --ignore-unmatch .vs bin obj artifacts publish TestResults
git add .gitignore
git add .
git status
```

Review the staged files. There must be no `.vs`, `.vsidx`, database, `bin`, `obj`, or `artifacts` content.

Commit:

```powershell
git commit -m "Release TimeKeeper 1.1.0 source"
```

Inspect the configured remote:

```powershell
git remote -v
```

If the GitHub repository is already configured:

```powershell
git branch -M main
git push -u origin main
```

If no remote exists, create an empty repository on GitHub without adding a README, license, or `.gitignore`, then run:

```powershell
git remote add origin https://github.com/OWNER/REPOSITORY.git
git branch -M main
git push -u origin main
```

Replace `OWNER/REPOSITORY` with the actual GitHub owner and repository name.

## Upload the installer as a GitHub Release

Build the installer locally:

```powershell
.\build-installer.ps1 -Version 1.1.0
```

The output is:

```text
artifacts\installer\TimeKeeper-Setup-1.1.0-Windows.exe
```

Using the GitHub website:

1. Open the repository.
2. Select **Releases**.
3. Select **Draft a new release**.
4. Create tag `v1.1.0`.
5. Set the title to `TimeKeeper 1.1.0`.
6. Attach `TimeKeeper-Setup-1.1.0-Windows.exe`.
7. Add the SHA-256 checksum to the release notes.
8. Publish the release.

Using GitHub CLI after `gh auth login`:

```powershell
gh release create v1.1.0 `
    ".\artifacts\installer\TimeKeeper-Setup-1.1.0-Windows.exe" `
    --title "TimeKeeper 1.1.0" `
    --notes "Adds formatted Excel reporting with automatic refresh, employee totals, print layout, and page numbering."
```

## Release checklist

- Source tree contains no employee database or exported reports.
- `dotnet list TimeKeeper.csproj package --vulnerable --include-transitive` reports no vulnerable packages.
- Debug functional tests pass.
- Release rebuild succeeds.
- Both `win-x86` and `win-x64` publish outputs are created.
- Universal installer is tested on a clean Windows account or test computer.
- SHA-256 is recalculated after the final build or signing operation.
