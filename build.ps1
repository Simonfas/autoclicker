param([switch]$Test, [switch]$UiTest)
$ErrorActionPreference = 'Stop'
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'Kunne ikke finde .NET Framework 4.x C#-compileren. Aktivér eller reparer .NET Framework i Windows.'
}
Push-Location -LiteralPath $PSScriptRoot
try {
    $sources = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File | Where-Object {  $_.Name -ne 'EngineTests.cs' -and $_.Name -notmatch '(?i)[._-](old|bak|backup|copy)([._-].*)?\.cs$'  } | Sort-Object Name | ForEach-Object { $_.FullName })
    $resources = @('/resource:languages/en.lang,lang.en', '/resource:languages/da.lang,lang.da')
    $references = @('/reference:System.dll', '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll', '/reference:System.Runtime.Serialization.dll', '/reference:System.Xml.dll', '/reference:System.Core.dll')
    if ($Test -or $UiTest) {
        $testExe = Join-Path ([System.IO.Path]::GetTempPath()) ('sf-autoclicker-tests-' + [Guid]::NewGuid().ToString('N') + '.exe')
        try {
            & $compiler /nologo /codepage:65001 /optimize+ /target:exe "/out:$testExe" /win32manifest:app.manifest @references @resources @sources EngineTests.cs /main:EngineTests
            if ($LASTEXITCODE -ne 0) { throw 'Testkompilering mislykkedes.' }
            if ($Test) {
                & $testExe
                if ($LASTEXITCODE -ne 0) { throw 'Motortest mislykkedes.' }
            }
            if ($UiTest) {
                & $testExe --ui
                if ($LASTEXITCODE -ne 0) { throw 'Profilvinduestest mislykkedes.' }
            }
        } finally { Remove-Item -LiteralPath $testExe -ErrorAction SilentlyContinue }
    }
    & $compiler /nologo /codepage:65001 /optimize+ /target:winexe /platform:anycpu `
        /out:sf-autoclicker.exe /win32manifest:app.manifest `
        @references @resources @sources /main:SfAutoClicker.Program
    if ($LASTEXITCODE -ne 0) { throw "Build mislykkedes med exitkode $LASTEXITCODE." }
    & $compiler /nologo /codepage:65001 /optimize+ /target:exe /platform:anycpu /out:sf-autoclicker-cli.exe /win32manifest:app.manifest @references @resources @sources /main:SfAutoClicker.Cli
    if ($LASTEXITCODE -ne 0) { throw 'CLI compilation failed.' }
    Write-Output "Bygget: $((Resolve-Path -LiteralPath '.\sf-autoclicker.exe').Path)"
} finally { Pop-Location }
