param([Parameter(Mandatory=$true)][string]$Repository, [string]$Version='', [string]$Identifier='Simonfas.SFAutoclicker')
$ErrorActionPreference='Stop'
if (!$Version) { $source = Get-Content -Raw (Join-Path (Split-Path $PSScriptRoot -Parent) 'AppRelease.cs'); if ($source -notmatch 'VersionText\s*=\s*"(\d+\.\d+\.\d+)"') { throw 'Version missing' }; $Version = $Matches[1] }
if($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$' -or $Version -notmatch '^\d+\.\d+\.\d+$' -or $Identifier -notmatch '^[A-Za-z0-9.-]+$'){throw 'Invalid arguments'}
$root=Split-Path $PSScriptRoot -Parent
$setup=Join-Path $root 'dist\SF-Autoclicker-Setup.exe'
$zip=Join-Path $root 'dist\SF-Autoclicker-Portable.zip'
$setupHash=(Get-FileHash $setup -Algorithm SHA256).Hash
$zipHash=(Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
$url="https://github.com/$Repository"
$base="$url/releases/download/v$Version"
$out=Join-Path $PSScriptRoot 'generated'; New-Item -ItemType Directory -Force $out | Out-Null
@"
PackageIdentifier: $Identifier
PackageVersion: $Version
PackageLocale: en-US
Publisher: SF Autoclicker
PackageName: SF Autoclicker
License: MIT
LicenseUrl: $url/blob/v$Version/LICENSE
ShortDescription: Local mouse and keyboard automation for Windows.
PackageUrl: $url
InstallerType: inno
Installers:
- Architecture: x86
  InstallerUrl: $base/SF-Autoclicker-Setup.exe
  InstallerSha256: $setupHash
ManifestType: singleton
ManifestVersion: 1.6.0
"@ | Set-Content -Encoding UTF8 (Join-Path $out "$Identifier.yaml")
@{version=$Version;description='Local mouse and keyboard automation for Windows';homepage=$url;license='MIT';url="$base/SF-Autoclicker-Portable.zip";hash=$zipHash;persist='data';bin=@('sf-autoclicker.exe','sf-autoclicker-cli.exe');shortcuts=@(,@('sf-autoclicker.exe','SF Autoclicker'))} | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 (Join-Path $out 'sf-autoclicker.json')
Write-Host "Generated manifests in $out. Verify released URLs and run winget validate before submission."
