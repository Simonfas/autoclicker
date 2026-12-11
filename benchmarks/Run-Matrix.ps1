param([int]$Seconds=10,[int]$Repeats=3,[switch]$CompareHighResolution,[string]$Output='benchmark-output')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$exe=Join-Path $root 'sf-autoclicker-cli.exe'
if(!(Test-Path $exe)){throw 'Build first.'}
$dir=Join-Path (Join-Path $root $Output) (Get-Date -Format 'yyyyMMdd-HHmmss')
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$envInfo=[ordered]@{Version=(& $exe version);Windows=(Get-CimInstance Win32_OperatingSystem | Select-Object Caption,Version,BuildNumber);CPU=(Get-CimInstance Win32_Processor | Select-Object Name,NumberOfCores,NumberOfLogicalProcessors);RAM=(Get-CimInstance Win32_ComputerSystem | Select-Object TotalPhysicalMemory);PowerPlan=(& powercfg /getactivescheme | Out-String).Trim();Commit=if(Get-Command git -ErrorAction SilentlyContinue){(& git -C $root rev-parse HEAD 2>$null | Out-String).Trim()}else{''};TestSeconds=$Seconds;Repeats=$Repeats;ExeSHA256=(Get-FileHash $exe -Algorithm SHA256).Hash}
$envInfo | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $dir 'environment.json') -Encoding UTF8
Write-Host 'Keep the interactive desktop free. Escape aborts. Close the GUI and other automation.'
$modes=@('scheduler','live'); if($CompareHighResolution){$modes+=@('scheduler-highres','live-highres')}
foreach($mode in $modes){
    $csv=Join-Path $dir "$mode.csv"
    $argList=@('benchmark',$csv,'--seconds',"$Seconds",'--repeats',"$Repeats")
    if($mode.StartsWith('live')){$argList+='--live'}
    if($mode.EndsWith('highres')){$argList+='--highres'}
    & $exe @argList
    if($LASTEXITCODE -ne 0){throw "Matrix incomplete: $mode. Partial data is retained in $dir"}
    & (Join-Path $PSScriptRoot 'Validate-Matrix.ps1') -Csv $csv -Seconds $Seconds -Repeats $Repeats
}
Write-Host "Complete matrix and raw intervals: $dir"
