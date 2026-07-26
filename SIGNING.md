# Signing Home Bar for Windows

This guide explains how developers can sign Home Bar safely and how users can
check a downloaded release. Local testing and public distribution have
different trust requirements.

## Why signing matters

An Authenticode signature lets Windows verify who published an executable and
whether it changed after signing. Smart App Control may block a new unsigned
build even when its installer completed successfully because Windows evaluates
the installer, application, uninstaller, and other loaded binaries separately.

Smart App Control currently requires RSA-based signatures. Public releases need
a code-signing identity issued by a trusted provider or a managed trusted
signing service. A self-signed certificate is only for controlled development
machines where its root was deliberately trusted.

## Public releases

### 1. Obtain a trusted signing identity

Use one of these approaches:

- a Windows code-signing certificate from a publicly trusted certificate
  authority
- Microsoft Trusted Signing or another managed Authenticode signing service
- Microsoft Store distribution with its applicable package-signing process

Confirm that the option supports RSA and Windows Authenticode. Check its current
identity-verification, hardware-key, geographic, pricing, and CI requirements
before purchase.

### 2. Protect the private key

- Never commit a `.pfx`, private key, password, access token, or signing
  credential to Git.
- Prefer a hardware-protected key or managed signing service.
- Restrict release signing to protected tags and trusted maintainers.
- If CI permits a PFX, keep it and its password in encrypted secrets, use a
  temporary runner location, and delete it immediately after signing.
- Rotate or revoke the certificate promptly if compromise is suspected.

### 3. Sign every executable component

For Home Bar, sign in this order:

1. Publish `HomeBar.exe`.
2. Sign and verify `HomeBar.exe`.
3. Build the installer around that signed executable.
4. Sign and verify `HomeBar-Setup-x.y.z.exe`.
5. Sign the generated uninstaller where the installer technology supports it.
6. Create the portable ZIP from signed application files.
7. Publish SHA-256 digests with the release.

Do not modify a signed file afterward. Any binary change invalidates its
signature and requires signing again.

### 4. Use SHA-256 and a timestamp

`signtool.exe` comes with the Windows SDK. Replace the example timestamp URL
with the RFC 3161 service supplied by the signing provider:

```powershell
signtool sign `
  /fd SHA256 `
  /tr "https://timestamp.example.com" `
  /td SHA256 `
  /a `
  "artifacts\release\HomeBar.exe"
```

Sign the completed installer too:

```powershell
signtool sign `
  /fd SHA256 `
  /tr "https://timestamp.example.com" `
  /td SHA256 `
  /a `
  "artifacts\installer\HomeBar-Setup-1.0.5.exe"
```

Always timestamp public releases. A valid timestamp allows Windows to continue
validating a signature after the signing certificate expires.

### 5. Verify before publishing

Verify every released executable:

```powershell
signtool verify /pa /all /v "artifacts\release\HomeBar.exe"
signtool verify /pa /all /v "artifacts\installer\HomeBar-Setup-1.0.5.exe"
```

PowerShell provides a second check:

```powershell
Get-AuthenticodeSignature "artifacts\release\HomeBar.exe" |
  Select-Object Status, StatusMessage, SignerCertificate, TimeStamperCertificate
```

The status must be `Valid`, the publisher must match the expected release
identity, and the timestamp must be present. Treat warnings as release failures.

## GitHub Actions

The release workflow should sign after publishing the application and again
after building the installer. Use the official action or command supplied by
the selected signing provider.

If a PFX-based certificate is permitted, keep these as GitHub Actions secrets:

- `WINDOWS_SIGNING_PFX_BASE64`
- `WINDOWS_SIGNING_PFX_PASSWORD`

Decode the PFX into the runner's temporary directory, sign and verify the
artifacts, and delete it in an `always()` cleanup step. Never print secrets,
certificate material, or password-bearing arguments to the workflow log.

Hardware-backed certificates are commonly non-exportable. Use the provider's
cloud-signing integration or a locked-down self-hosted runner rather than
copying such a key into a hosted runner.

## Local self-signed testing

Home Bar 1.0.5 and later includes an opt-in development convenience. If the
installing Windows account already owns a valid private certificate with this
exact subject:

```text
CN=Home Bar Local Development
```

the installer signs the newly installed `HomeBar.exe` and uninstaller before
launch. Without that certificate, the step exits without changing the install.

This is only for a controlled test computer. It does not sign the GitHub
download, establish public reputation, or trust Home Bar on another computer.

### Create the local development certificate

Run PowerShell as Administrator on the test computer:

```powershell
$cert = New-SelfSignedCertificate `
  -Type CodeSigningCert `
  -Subject "CN=Home Bar Local Development" `
  -CertStoreLocation "Cert:\CurrentUser\My" `
  -KeyAlgorithm RSA `
  -KeyLength 3072 `
  -HashAlgorithm SHA256 `
  -KeyExportPolicy NonExportable `
  -NotAfter (Get-Date).AddYears(2)

foreach ($name in "Root", "TrustedPublisher") {
  $store = [Security.Cryptography.X509Certificates.X509Store]::new(
    $name,
    [Security.Cryptography.X509Certificates.StoreLocation]::LocalMachine)
  $store.Open([Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
  $store.Add($cert)
  $store.Close()
}
```

Trusting a private root is security-sensitive. Only do this on a computer you
control, keep the private key non-exportable, and remove it when testing ends.
Never ask ordinary Home Bar users to install this development certificate.

### Remove the development trust

First uninstall Home Bar or reinstall a properly signed public release. Then
remove the matching certificate from:

- Current User > Personal > Certificates
- Local Computer > Trusted Root Certification Authorities > Certificates
- Local Computer > Trusted Publishers > Certificates

Use `certlm.msc` and `certmgr.msc`, verify the subject and thumbprint carefully,
and delete only the intended `Home Bar Local Development` certificate.

## User verification checklist

Download Home Bar only from:

```text
https://github.com/crowsley/homebar/releases
```

Before running a public release:

1. Open the file's **Properties**.
2. Confirm the **Digital Signatures** tab is present.
3. Open **Details** and confirm Windows reports a valid signature.
4. Confirm the publisher matches the Home Bar release identity.
5. Compare the file's SHA-256 digest with the digest shown on GitHub.

Calculate a digest with:

```powershell
Get-FileHash ".\HomeBar-Setup-1.0.5.exe" -Algorithm SHA256
```

Do not disable Smart App Control or antivirus protection merely to run an
unexpected or unverifiable download. Report signature problems through the
bug-report form. Report suspected compromise privately according to
[SECURITY.md](SECURITY.md).

## Microsoft references

- [Sign your app for Smart App Control compliance](https://learn.microsoft.com/windows/apps/develop/smart-app-control/code-signing-for-smart-app-control)
- [Test app signatures with Smart App Control](https://learn.microsoft.com/windows/apps/develop/smart-app-control/test-your-app-with-smart-app-control)
- [SignTool documentation](https://learn.microsoft.com/windows/win32/seccrypto/signtool)
- [Time stamping Authenticode signatures](https://learn.microsoft.com/windows/win32/seccrypto/time-stamping-authenticode-signatures)
- [Smart App Control FAQ](https://support.microsoft.com/windows/smart-app-control-frequently-asked-questions)
