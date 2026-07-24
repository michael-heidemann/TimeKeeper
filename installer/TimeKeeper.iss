#ifndef MyAppVersion
  #define MyAppVersion "1.1.0"
#endif

#define MyAppName "TimeKeeper"
#define MyAppPublisher "TimeKeeper"
#define MyAppExeName "TimeKeeper.exe"
#define PublishX64Directory "..\artifacts\publish\win-x64"
#define PublishX86Directory "..\artifacts\publish\win-x86"

[Setup]
AppId={{7A27B6A4-7E9E-41B1-A1E2-CADAC0C6B498}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\TimeKeeper
DefaultGroupName=TimeKeeper
DisableProgramGroupPage=yes
OutputDir=..\artifacts\installer
OutputBaseFilename=TimeKeeper-Setup-{#MyAppVersion}-Windows
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x86compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\{#MyAppExeName}
SetupLogging=yes
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription=TimeKeeper Employee Time Clock Setup
VersionInfoProductName={#MyAppName}
#ifdef SignRelease
SignTool=timekeeper
SignedUninstaller=yes
SignToolRetryCount=3
SignToolMinimumTimeBetween=1000
#else
SignedUninstaller=no
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "{#PublishX64Directory}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: ShouldInstallX64
Source: "{#PublishX86Directory}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: ShouldInstallX86
Source: "..\USER_README.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\TimeKeeper"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{autoprograms}\TimeKeeper User Guide"; Filename: "{app}\USER_README.txt"
Name: "{autodesktop}\TimeKeeper"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch TimeKeeper"; Flags: nowait postinstall skipifsilent

[Code]
function ShouldInstallX64(): Boolean;
begin
  Result := Is64BitInstallMode;
end;

function ShouldInstallX86(): Boolean;
begin
  Result := not Is64BitInstallMode;
end;
