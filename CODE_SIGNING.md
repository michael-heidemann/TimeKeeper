# TimeKeeper Authenticode signing

The SHA-256 value printed by the build script is a file-integrity checksum. It is not a digital signature and does not identify a publisher to Windows.

## Certificate requirement

For public or external distribution, obtain either:

- Azure Artifact Signing, Microsoft's recommended non-Store signing service; or
- An Authenticode code-signing certificate issued by a certificate authority trusted by Windows.

The automated local workflow below applies to a conventional Authenticode certificate installed in the Windows certificate store, including certificates whose private key is protected by a hardware token or HSM. Azure Artifact Signing uses its own cloud integration and is not selected by a local certificate thumbprint.

## Find a locally installed certificate

Open Visual Studio Developer PowerShell and run:

```powershell
Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
    Select-Object Subject, Thumbprint, NotAfter, HasPrivateKey
```

If the certificate is installed for the computer instead of the current user:

```powershell
Get-ChildItem Cert:\LocalMachine\My -CodeSigningCert |
    Select-Object Subject, Thumbprint, NotAfter, HasPrivateKey
```

The selected certificate must be valid, include the Code Signing enhanced key usage, and have an accessible private key.

## Build and sign automatically

Current-user certificate:

```powershell
.\build-installer.ps1 `
    -Version 1.2.0 `
    -CertificateThumbprint "PASTE_40_CHARACTER_THUMBPRINT" `
    -CertificateStoreLocation CurrentUser `
    -TimestampUrl "PASTE_YOUR_CA_RFC3161_TIMESTAMP_URL"
```

Local-machine certificate:

```powershell
.\build-installer.ps1 `
    -Version 1.2.0 `
    -CertificateThumbprint "PASTE_40_CHARACTER_THUMBPRINT" `
    -CertificateStoreLocation LocalMachine `
    -TimestampUrl "PASTE_YOUR_CA_RFC3161_TIMESTAMP_URL"
```

Use the RFC 3161 timestamp URL documented by the certificate provider. Do not place a certificate private key, token PIN, or PFX password in the source tree or on a command line.

When signing is enabled, the build script signs and verifies:

- `artifacts\publish\win-x86\TimeKeeper.exe`
- `artifacts\publish\win-x64\TimeKeeper.exe`
- the Inno Setup uninstaller generated inside the setup package
- `artifacts\installer\TimeKeeper-Setup-1.2.0-Windows.exe`

## Verify a completed installer

```powershell
Get-AuthenticodeSignature ".\artifacts\installer\TimeKeeper-Setup-1.2.0-Windows.exe" |
    Format-List Status, StatusMessage, SignerCertificate, TimeStamperCertificate
```

The expected status is `Valid`. You can also open the file's Properties dialog and inspect the Digital Signatures tab.

## SmartScreen limitation

A valid trusted signature changes Windows publisher identification from an unknown publisher to the verified certificate subject. It does not guarantee that every newly released file will immediately avoid Microsoft Defender SmartScreen reputation warnings. New certificates and new files may need to establish reputation. Microsoft Store distribution is the clearest route when immediate Store-established trust is required.
