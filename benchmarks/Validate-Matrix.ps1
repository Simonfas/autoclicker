param([Parameter(Mandatory=$true)][string]$Csv,[int]$Seconds=10,[int]$Repeats=3)
$ErrorActionPreference='Stop'
$rows=@(Import-Csv -LiteralPath $Csv)
if($rows.Count -ne (16*$Repeats)){throw "Expected $(16*$Repeats) rows, found $($rows.Count)."}
$culture=[Globalization.CultureInfo]::InvariantCulture
foreach($rate in @(10,100,500,1000)){foreach($window in @('visible','minimized')){foreach($policy in @('True','False')){
    $cell=@($rows | Where-Object {$_.target_cps -eq "$rate" -and $_.window -eq $window -and $_.optout_requested -eq $policy})
    if($cell.Count -ne $Repeats -or @($cell.repeat | Sort-Object -Unique).Count -ne $Repeats){throw "Missing/duplicate repeats: $rate $window $policy"}
    foreach($r in $cell){
        if([double]::Parse($r.elapsed_seconds,$culture) -lt ($Seconds-0.1) -or $r.error -ne 'Duration limit reached'){throw "Incomplete trial: $rate $window $policy"}
        if([int]$r.repeat -lt 1 -or [int]$r.repeat -gt $Repeats){throw 'Invalid repeat'}
        if($r.optout_requested -eq 'True' -and $r.optout_applied -ne 'True'){Write-Warning 'Requested timer policy was not applied; do not claim opt-out effect.'}
        $on=if($policy -eq 'True'){'on'}else{'off'}
        $raw=Join-Path ($Csv+'.intervals') "$rate-$window-$on-$($r.repeat).csv"
        if(!(Test-Path -LiteralPath $raw)){throw "Missing raw intervals: $raw"}
        $count=if($r.mode -eq 'sendinput'){[int64]$r.received}else{[int64]$r.completed}
        if(@(Import-Csv -LiteralPath $raw).Count -ne $count){throw "Raw sample count differs: $raw"}
    }
}}}
Write-Host "Matrix complete: $($rows.Count) trials; losses and timing errors are retained, not treated as missing data."
