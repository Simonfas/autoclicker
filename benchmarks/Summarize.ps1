param([Parameter(Mandatory=$true)][string]$Csv,[string]$Output='benchmark-summary.csv',[int]$Seconds=10)
$ErrorActionPreference='Stop'
$culture=[Globalization.CultureInfo]::InvariantCulture
function Numbers($rows,$property) { @($rows | Where-Object { $_.PSObject.Properties.Name -contains $property -and $_.$property -ne '' -and $null -ne $_.$property } | ForEach-Object {[double]::Parse($_.$property,$culture)} | Sort-Object) }
function Median($a) { if($a.Count -eq 0){return ''}; $i=[int][Math]::Floor($a.Count/2); $n=if($a.Count%2){$a[$i]}else{($a[$i-1]+$a[$i])/2}; $n.ToString('0.000000',$culture) }
$data=@(Import-Csv -LiteralPath $Csv)
if(!$data){throw 'No benchmark data'}
$complete=@($data | Where-Object {$_.error -eq 'Duration limit reached' -and [double]::Parse($_.elapsed_seconds,$culture) -ge ($Seconds-0.1)})
if(!$complete){throw 'No completed trials. Raw data is retained.'}
$groups=@('version','os','logical_cpus','mode','target_cps','window','optout_requested','optout_applied')
if($data[0].PSObject.Properties.Name -contains 'highres_requested'){$groups+=@('highres_requested','highres_used')}
$summary=foreach($g in ($complete | Group-Object -Property $groups)) {
    $r=$g.Group[0];$rates=Numbers $g.Group actual_cps;$dev=Numbers $g.Group deviation_pct;$cpu=Numbers $g.Group cpu_total_pct
    [pscustomobject]@{Version=$r.version;OS=$r.os;LogicalCPUs=$r.logical_cpus;Mode=$r.mode;TargetCPS=$r.target_cps;Window=$r.window;OptOutRequested=$r.optout_requested;OptOutApplied=$r.optout_applied;HighResRequested=$r.highres_requested;HighResUsed=$r.highres_used;Runs=$g.Count;MedianActualCPS=(Median $rates);MinActualCPS=$rates[0].ToString('0.000',$culture);MaxActualCPS=$rates[-1].ToString('0.000',$culture);MedianDeviationPct=(Median $dev);MedianCpuTotalPct=(Median $cpu);MedianP50IntervalMs=(Median (Numbers $g.Group p50_interval_ms));MedianP95IntervalMs=(Median (Numbers $g.Group p95_interval_ms));MedianP99IntervalMs=(Median (Numbers $g.Group p99_interval_ms));MedianP99AbsoluteErrorMs=(Median (Numbers $g.Group p99_abs_error_ms));MaxIntervalMs=(@(Numbers $g.Group max_interval_ms) | Select-Object -Last 1);MaxAbsoluteErrorMs=(@(Numbers $g.Group max_abs_error_ms) | Select-Object -Last 1);LostEvents=(($g.Group | Where-Object {$_.lost_events -ne '' -and $null -ne $_.lost_events} | Measure-Object -Property lost_events -Sum).Sum);SkippedSlots=(($g.Group | Measure-Object -Property skipped -Sum).Sum)}
}
$summary | Export-Csv -LiteralPath $Output -NoTypeInformation -Encoding UTF8
Write-Host "Saved $Output. Completed: $($complete.Count); excluded incomplete trials: $($data.Count-$complete.Count). Raw data remains unchanged. Percentiles shown are medians of per-trial percentiles, not pooled percentiles."
