# TimeKeeper

A small Windows employee time clock built with C# WinForms, .NET 10, and SQLite.

## Requirements

- 32-bit or 64-bit Windows 10/11
- Visual Studio 2026 or a compatible Visual Studio version with the **.NET desktop development** workload
- .NET 10 SDK when building from source

The project uses `Microsoft.Data.Sqlite.Core` with `SQLitePCLRaw.bundle_e_sqlite3` 3.0.4 so published x86 and x64 builds include a current native SQLite library rather than the vulnerable `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 dependency.

## Run from Visual Studio

1. Open `TimeKeeper.csproj` in Visual Studio.
2. Allow NuGet package restore to complete.
3. Select the `TimeKeeper` project and press `F5`.
4. On first launch, create the administrator password.
5. Log in with employee ID `ADMIN` and that password.
6. Add employees. IDs begin at `001` and increment automatically.

## Employee workflow

1. Enter the assigned employee ID and password.
2. Log in.
3. Confirm the displayed **CLOCK IN** or **CLOCK OUT** action.
4. The login screen resets for the next employee.

## Administrator workflow

- Log in as `ADMIN`.
- Create, activate, or deactivate employees.
- Reset employee passwords.
- Select a report start and end date.
- Export formatted Excel 97-2003 (`.xls`) or modern Excel (`.xlsx`) workbooks containing completed shifts and per-employee totals.
- Export CSV reports as a maximum-compatibility fallback.

Employee deletion is implemented as deactivation so historical time records remain valid. Employee numbers are never reused.

## Local files

The database is stored at:

`%LOCALAPPDATA%\TimeKeeper\timekeeper.db`

Diagnostic logs are stored at:

`%LOCALAPPDATA%\TimeKeeper\Logs`

Back up the database regularly while the application is closed.

## Build the Windows installer (recommended)

The universal installer contains separate self-contained x86 and x64 builds, including the appropriate .NET 10 runtime. The destination computer does **not** need .NET 10, the .NET Framework, Visual Studio, SQLite, or Microsoft Office installed to run TimeKeeper or create reports. A spreadsheet application is needed only to open and print an exported report. Excel 97-2003 `.xls` is the default for older Office installations; `.xlsx` and `.csv` remain available.

### Build-computer requirements

1. Visual Studio with the **.NET desktop development** workload and .NET 10 SDK.
2. [Inno Setup 6](https://jrsoftware.org/isdl.php) installed in its default location.
3. A Windows development PC. The build script produces both architectures regardless of the development PC architecture, provided the .NET 10 SDK is installed.

### One-command build

Open PowerShell in the project folder and run:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\build-installer.ps1 -Version 1.2.0
```

The completed installer is written to:

`artifacts\installer\TimeKeeper-Setup-1.2.0-Windows.exe`

The installer includes `USER_README.txt` and creates a **TimeKeeper User Guide** Start Menu shortcut. See `CODE_SIGNING.md` for optional Authenticode signing instructions. Supplying a trusted certificate thumbprint to `build-installer.ps1` signs both application architectures, Setup, and the generated uninstaller.

See `GITHUB_PUBLISHING.md` for repository cleanup, `.vs` troubleshooting, source publishing, and attaching the generated installer to a GitHub Release.

Copy that installer to the time-clock computer, right-click it, select **Run as administrator**, and follow the setup wizard. It automatically selects the x86 application on 32-bit Windows and the x64 application on 64-bit Windows. The installer creates a Start Menu shortcut and optionally a desktop shortcut.

### Visual Studio publishing alternative

1. Right-click the `TimeKeeper` project and select **Publish**.
2. Publish both included profiles: `WindowsX86.pubxml` and `WindowsX64.pubxml`.
3. The self-contained applications are written beneath `artifacts\publish\win-x86` and `artifacts\publish\win-x64`.
5. Compile `installer\TimeKeeper.iss` in Inno Setup to create the installer.

## Publish a self-contained Windows build manually

Run from the project directory:

```powershell
dotnet publish -c Release -r win-x86 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -o .\artifacts\publish\win-x86
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -o .\artifacts\publish\win-x64
```

Copy the contents of the publish directory to the target Windows workstation. The target does not need a separate .NET installation.

## Installation and upgrades

1. Close TimeKeeper before installing an update.
2. Run the new setup executable as administrator.
3. Install to the existing location. The stable installer application ID causes Inno Setup to treat it as an upgrade.
4. Employee and timekeeping data are preserved because the database is outside the installation directory.

Uninstalling TimeKeeper intentionally leaves the database under `%LOCALAPPDATA%\TimeKeeper`. This prevents an accidental uninstall from erasing time records. Delete that folder manually only when permanent data destruction is explicitly intended and a verified backup exists.

For production distribution, digitally sign both `TimeKeeper.exe` and the setup executable with an Authenticode code-signing certificate to reduce Windows SmartScreen warnings.

## Operational limitations

- Designed for one shared Windows workstation.
- Completed time entries are included in reports; an employee who is still clocked in is not included until clock-out.
- This version does not include breaks, payroll integration, overtime rules, or remote synchronization.
- Windows administrators can access local application files. Use Windows account security and BitLocker where appropriate.
