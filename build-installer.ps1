[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+(?:\.\d+)?$')]
    [string]$Version = '1.1.0',

    [string]$CertificateThumbprint = '',

    [ValidateSet('CurrentUser', 'LocalMachine')]
    [string]$CertificateStoreLocation = 'CurrentUser',

    [string]$TimestampUrl = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$projectRoot = $PSScriptRoot
$projectFile = Join-Path $projectRoot 'TimeKeeper.csproj'
$publishRoot = Join-Path $projectRoot 'artifacts\publish'
$installerDirectory = Join-Path $projectRoot 'artifacts\installer'
$installerScript = Join-Path $projectRoot 'installer\TimeKeeper.iss'

function Assert-Command([string]$Name, [string]$InstallationHint) {
    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command '$Name' was not found. $InstallationHint"
    }
}

function Resolve-SignTool {
    $command = Get-Command 'signtool.exe' -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }

    $programFilesBase = if (-not [string]::IsNullOrWhiteSpace(${env:ProgramFiles(x86)})) {
        ${env:ProgramFiles(x86)}
    } else {
        $env:ProgramFiles
    }
    $kitRoot = Join-Path $programFilesBase 'Windows Kits\10\bin'
    $candidates = @(
        if (Test-Path -LiteralPath $kitRoot -PathType Container) {
            Get-ChildItem -Path $kitRoot -Filter 'signtool.exe' -File -Recurse -ErrorAction SilentlyContinue |
                Where-Object { $_.DirectoryName -match '\\(x64|x86)$' } |
                Sort-Object -Property FullName -Descending |
                Select-Object -ExpandProperty FullName
        }
    )

    if ($candidates.Count -eq 0) {
        throw 'SignTool.exe was not found. Add a Windows SDK component through Visual Studio Installer.'
    }

    return $candidates[0]
}

function Invoke-CodeSign([string]$FilePath) {
    $arguments = @('sign', '/fd', 'SHA256', '/sha1', $script:normalizedThumbprint,
        '/tr', $TimestampUrl, '/td', 'SHA256', '/d', 'TimeKeeper Employee Time Clock')
    if ($CertificateStoreLocation -eq 'LocalMachine') { $arguments += '/sm' }
    $arguments += $FilePath

    & $script:signTool @arguments
    if ($LASTEXITCODE -ne 0) { throw "Code signing failed for $FilePath with exit code $LASTEXITCODE." }

    & $script:signTool verify /pa /v $FilePath
    if ($LASTEXITCODE -ne 0) { throw "Signature verification failed for $FilePath with exit code $LASTEXITCODE." }
}

Assert-Command 'dotnet' 'Install the .NET 10 SDK or the .NET desktop development workload in Visual Studio Installer.'

$signRelease = -not [string]::IsNullOrWhiteSpace($CertificateThumbprint)
$normalizedThumbprint = ($CertificateThumbprint -replace '\s', '').ToUpperInvariant()
$signTool = $null

if ($signRelease) {
    if ($normalizedThumbprint -notmatch '^[0-9A-F]{40}$') {
        throw 'CertificateThumbprint must be the 40-character hexadecimal SHA-1 certificate thumbprint shown by the Windows certificate store.'
    }
    if ([string]::IsNullOrWhiteSpace($TimestampUrl)) {
        throw 'TimestampUrl is required when CertificateThumbprint is supplied. Use the certificate authority RFC 3161 timestamp URL.'
    }
    if (-not [Uri]::IsWellFormedUriString($TimestampUrl, [UriKind]::Absolute)) {
        throw 'TimestampUrl must be a valid absolute HTTP or HTTPS URL.'
    }

    $storePath = "Cert:\$CertificateStoreLocation\My\$normalizedThumbprint"
    $certificate = Get-Item -LiteralPath $storePath -ErrorAction SilentlyContinue
    if (-not $certificate) { throw "The signing certificate was not found at $storePath." }
    if (-not $certificate.HasPrivateKey) { throw 'The selected signing certificate does not have an accessible private key.' }
    if ($certificate.NotAfter -le (Get-Date)) { throw "The selected signing certificate expired on $($certificate.NotAfter)." }

    $signTool = Resolve-SignTool
}

$sdkVersion = (& dotnet --version).Trim()
if ($LASTEXITCODE -ne 0 -or -not $sdkVersion.StartsWith('10.')) {
    throw "The .NET 10 SDK is required to build this project. Detected SDK: $sdkVersion"
}

$isccCandidates = @(
    foreach ($basePath in @(${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
        if (-not [string]::IsNullOrWhiteSpace($basePath)) {
            $candidate = Join-Path $basePath 'Inno Setup 6\ISCC.exe'
            if (Test-Path -LiteralPath $candidate -PathType Leaf) {
                $candidate
            }
        }
    }
)

if ($isccCandidates.Count -eq 0) {
    throw 'Inno Setup 6 was not found. Install it from https://jrsoftware.org/isdl.php and run this script again.'
}

$iscc = $isccCandidates[0]
New-Item -ItemType Directory -Force -Path $publishRoot, $installerDirectory | Out-Null

foreach ($runtime in @('win-x86', 'win-x64')) {
    $publishDirectory = Join-Path $publishRoot $runtime
    Write-Host "Publishing TimeKeeper $Version as a self-contained $runtime application..." -ForegroundColor Cyan
    & dotnet publish $projectFile `
        --configuration Release `
        --runtime $runtime `
        --self-contained true `
        -p:Version=$Version `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:PublishTrimmed=false `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        --output $publishDirectory

    if ($LASTEXITCODE -ne 0) { throw "dotnet publish for $runtime failed with exit code $LASTEXITCODE." }

    $executable = Join-Path $publishDirectory 'TimeKeeper.exe'
    if (-not (Test-Path $executable)) { throw "The $runtime executable was not created at $executable." }
    if ($signRelease) { Invoke-CodeSign $executable }
}

Write-Host 'Compiling the Windows installer...' -ForegroundColor Cyan
$isccArguments = @("/DMyAppVersion=$Version")
if ($signRelease) {
    $storeSwitch = if ($CertificateStoreLocation -eq 'LocalMachine') { ' /sm' } else { '' }
    $signCommand = '"' + $signTool + '" sign /fd SHA256 /sha1 ' + $normalizedThumbprint +
        ' /tr "' + $TimestampUrl + '" /td SHA256 /d "TimeKeeper Employee Time Clock"' + $storeSwitch + ' $f'
    $isccArguments += '/DSignRelease=1'
    $isccArguments += "/Stimekeeper=$signCommand"
}
$isccArguments += $installerScript

& $iscc @isccArguments
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE." }

$setupFile = Join-Path $installerDirectory "TimeKeeper-Setup-$Version-Windows.exe"
if (-not (Test-Path $setupFile)) { throw "Installer was not created at $setupFile." }

if ($signRelease) {
    & $signTool verify /pa /v $setupFile
    if ($LASTEXITCODE -ne 0) { throw "Installer signature verification failed with exit code $LASTEXITCODE." }
}

$hash = Get-FileHash -Algorithm SHA256 -Path $setupFile
Write-Host ''
Write-Host 'Installer created successfully:' -ForegroundColor Green
Write-Host $setupFile
Write-Host "SHA-256: $($hash.Hash)"
