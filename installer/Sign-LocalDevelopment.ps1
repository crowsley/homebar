param([Parameter(Mandatory)][string]$InstallPath)

$cert = Get-ChildItem Cert:\CurrentUser\My |
    Where-Object {
        $_.Subject -eq 'CN=Home Bar Local Development' -and
        $_.HasPrivateKey -and
        $_.NotAfter -gt (Get-Date)
    } |
    Sort-Object NotAfter -Descending |
    Select-Object -First 1

if (-not $cert) { exit 0 }

foreach ($file in @('HomeBar.exe', 'unins000.exe')) {
    $path = Join-Path $InstallPath $file
    if (Test-Path -LiteralPath $path) {
        $signature = Set-AuthenticodeSignature -LiteralPath $path -Certificate $cert -HashAlgorithm SHA256
        if ($signature.Status -ne 'Valid') {
            throw "Local signing failed for $file`: $($signature.StatusMessage)"
        }
    }
}
