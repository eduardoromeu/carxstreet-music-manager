#Requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\src\CarXStreetMusicManager'
$manifest = [xml](Get-Content -LiteralPath (Join-Path $project 'Package.appxmanifest') -Raw)
$publisher = $manifest.Package.Identity.Publisher
$friendlyName = 'CarX Street Music Manager - Local MSIX'

# Never add a trust anchor or export a private key. Installation is a separate step.
$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
    Where-Object {
        $_.Subject -eq $publisher -and $_.FriendlyName -eq $friendlyName -and
        $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date)
    } | Sort-Object NotAfter -Descending | Select-Object -First 1

if (-not $cert) {
    $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $publisher `
        -FriendlyName $friendlyName -CertStoreLocation Cert:\CurrentUser\My `
        -KeyExportPolicy NonExportable -HashAlgorithm SHA256 -NotAfter (Get-Date).AddYears(1)
}

$props = @"
<Project>
  <PropertyGroup>
    <PackageCertificateThumbprint>$($cert.Thumbprint)</PackageCertificateThumbprint>
  </PropertyGroup>
</Project>
"@
Set-Content -LiteralPath (Join-Path $project 'Signing.props.user') -Value $props -Encoding UTF8
Write-Output "Local MSIX signing enabled: $($cert.Thumbprint) (expires $($cert.NotAfter))"
