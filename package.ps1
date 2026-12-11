param(
    [string]$Repository = '',
    [string]$Thumbprint = '',
    [string]$SignTool = '',
    [string]$ISCC = '',
    [switch]$Sdk
)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    if ($Repository -and ($Repository -cnotmatch '^[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_.-]{1,100}$' -or $Repository.EndsWith('/.') -or $Repository.EndsWith('/..'))) { throw 'Repository must be owner/repository.' }
    if ($Thumbprint -and $Thumbprint -notmatch '^[0-9A-Fa-f]{40}$') { throw 'Invalid certificate thumbprint.' }
    $releaseSource = Get-Content -Raw -LiteralPath 'AppRelease.cs'
    if ($releaseSource -notmatch 'VersionText\s*=\s*"(\d+\.\d+\.\d+)"') { throw 'Version not found.' }
    $version = $Matches[1]
    if (!$ISCC) {
        $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
        if ($cmd) { $ISCC = $cmd.Source }
        else { $ISCC = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe' }
    }
    if (!(Test-Path -LiteralPath $ISCC)) { throw 'Inno Setup 6 not found. Install it or pass -ISCC.' }
    # Hide old website downloads while a new package is being built.
    Set-Content -LiteralPath 'website\release.js' -Encoding UTF8 -Value 'window.SF_RELEASE = {ready:false};'
    if ($Sdk) { & .\build-sdk.ps1 -Test } else { & .\build.ps1 -Test }
    $config = if ($Repository) { $Repository } else { (Get-Content -LiteralPath 'release-repository.txt' -Raw).Trim() }
    Set-Content -LiteralPath 'release-repository.txt' -Value $config -Encoding ASCII
    New-Item -ItemType Directory -Force -Path 'dist' | Out-Null
    # Do not publish a stale installer from a failed previous build.
    Remove-Item -LiteralPath 'dist\SF-Autoclicker-Setup.exe' -ErrorAction SilentlyContinue
    $innoArgs = @("/DAppVersion=$version")
    if ($Thumbprint) {
        & .\sign.ps1 -Path '.\sf-autoclicker.exe' -Thumbprint $Thumbprint -SignTool $SignTool
        & .\sign.ps1 -Path '.\sf-autoclicker-cli.exe' -Thumbprint $Thumbprint -SignTool $SignTool
        # Inno Setup replaces $f with the quoted file path. Sign and verify both installer and uninstaller.
        $script = Join-Path $PSScriptRoot 'sign.ps1'
        $command = 'powershell.exe -NoProfile -ExecutionPolicy Bypass -File $q' + $script + '$q -Thumbprint ' + $Thumbprint
        if ($SignTool) { $command += ' -SignTool $q' + $SignTool + '$q' }
        $command += ' -Path $f'
        $innoArgs += '/DSignedBuild=1'
        $innoArgs += ('/SsfSign=' + $command)
    }
    & $ISCC @innoArgs 'installer\SF-Autoclicker.iss'
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath 'dist\SF-Autoclicker-Setup.exe')) { throw 'Installer build failed.' }
    if ($Thumbprint) {
        foreach ($file in @('sf-autoclicker.exe','sf-autoclicker-cli.exe','dist\SF-Autoclicker-Setup.exe')) {
            $sig = Get-AuthenticodeSignature -LiteralPath $file
            if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $Thumbprint) { throw "Invalid publisher signature: $file" }
        }
    } else { Write-Warning 'Unsigned build. No publisher signature or SmartScreen reputation is claimed.' }
    $portable = Join-Path $PSScriptRoot 'dist\SF-Autoclicker-Portable.zip'
    $stage = Join-Path ([System.IO.Path]::GetTempPath()) ('sf-portable-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $stage | Out-Null
    try {
        Copy-Item -LiteralPath @('sf-autoclicker.exe','sf-autoclicker-cli.exe','release-repository.txt','LICENSE','PRIVACY.md','QUICKSTART.md') -Destination $stage
        Set-Content -LiteralPath (Join-Path $stage 'portable.flag') -Value 'Store application data in data/' -Encoding ASCII
        Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $portable -Force
    } finally { Remove-Item -LiteralPath $stage -Recurse -Force }
    $files = @('SF-Autoclicker-Setup.exe','SF-Autoclicker-Portable.zip')
    $lines = foreach ($name in $files) { $h = Get-FileHash -LiteralPath (Join-Path 'dist' $name) -Algorithm SHA256; "$($h.Hash.ToLowerInvariant())  $name" }
    Set-Content -LiteralPath 'dist\SHA256SUMS.txt' -Value $lines -Encoding ASCII
    $siteConfig = @{repository=$config; version=$version; signed=[bool]$Thumbprint; ready=$true} | ConvertTo-Json -Compress
    $downloads = 'website\downloads'
    New-Item -ItemType Directory -Force -Path $downloads | Out-Null
    foreach ($name in ($files + 'SHA256SUMS.txt')) { Copy-Item -LiteralPath (Join-Path 'dist' $name) -Destination $downloads -Force }
    Set-Content -LiteralPath 'website\release.js' -Encoding UTF8 -Value ('window.SF_RELEASE = ' + $siteConfig + ';')
    Write-Host "Release $version packaged in dist; static website in website."
} finally { Pop-Location }
