param(
    [Parameter(Mandatory=$true)][string]$Path,
    [Parameter(Mandatory=$true)][ValidatePattern('^[0-9A-Fa-f]{40}$')][string]$Thumbprint,
    [string]$SignTool,
    [string]$TimestampUrl = 'http://timestamp.digicert.com'
)
$ErrorActionPreference = 'Stop'
if (!$SignTool) {
    $cmd = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if ($cmd) { $SignTool = $cmd.Source }
    else {
        $sdk = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
        $found = Get-ChildItem -LiteralPath $sdk -Filter signtool.exe -File -Recurse -ErrorAction SilentlyContinue |
            Where-Object { $_.Directory.Name -eq 'x64' } | Sort-Object FullName -Descending | Select-Object -First 1
        if ($found) { $SignTool = $found.FullName }
    }
}
if (!$SignTool -or !(Test-Path -LiteralPath $SignTool)) { throw 'SignTool not found. Install the Windows SDK or pass -SignTool.' }
$file = (Resolve-Path -LiteralPath $Path).Path
& $SignTool sign /s My /sha1 $Thumbprint /fd SHA256 /tr $TimestampUrl /td SHA256 $file
if ($LASTEXITCODE -ne 0) { throw 'Signing failed.' }
& $SignTool verify /pa /v /tw $file
if ($LASTEXITCODE -ne 0) { throw 'Signature verification failed.' }
