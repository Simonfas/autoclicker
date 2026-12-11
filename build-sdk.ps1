param([switch]$Test)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install the .NET SDK before using this build path.' }
    foreach($part in @('App','CLI')) {
        $project=Get-ChildItem -LiteralPath "sdk/$part" -Filter '*.csproj' | Select-Object -First 1
        & dotnet build $project.FullName -c Release
        if($LASTEXITCODE -ne 0){throw "SDK build failed: $part"}
        $name=if($part -eq 'App'){'sf-autoclicker.exe'}else{'sf-autoclicker-cli.exe'}
        Copy-Item -LiteralPath "sdk/$part/bin/Release/net48/$name" -Destination . -Force
    }
    if($Test){ & dotnet test sdk/Tests/SF.Autoclicker.Tests.csproj -c Release; if($LASTEXITCODE -ne 0){throw 'xUnit tests failed'} }
} finally { Pop-Location }
