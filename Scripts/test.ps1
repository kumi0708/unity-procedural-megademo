# EditMode / PlayMode / Player tests. The project can only be open in one Editor, so platforms run one after another.
param([string]$ProjectPath,[string]$UnityPath,[string]$ReportDir,[int]$TimeoutSec=1800,[ValidateSet('All','EditMode','PlayMode','Player')][string]$Platform='All',[string]$Filter)
. "$PSScriptRoot/common.ps1"; . "$PSScriptRoot/player.ps1"
$failed = @()
foreach ($pf in 'EditMode','PlayMode') {
    if ($Platform -ne 'All' -and $Platform -ne $pf) { continue }
    $n = $pf.ToLower(); $xml = Join-Path $ReportDir "$n.xml"; if (Test-Path $xml) { Remove-Item $xml }
    # No -quit: the test runner exits by itself, -quit would end it early. Graphics stay on (GPU readback tests).
    $a = @('-batchmode','-projectPath',$ProjectPath,'-buildTarget','Win64','-runTests','-testPlatform',$pf,'-testResults',$xml,'-logFile',(Join-Path $ReportDir "$n.log")); if ($Filter) { $a += @('-testFilter',$Filter) }
    $r = Invoke-Logged (Resolve-Unity $UnityPath) $a $n $TimeoutSec
    if (-not (Test-Path $xml)) { Write-Host "$pf FAILED: no result file (exit $($r.exitCode), timeout $($r.timedOut))"; $failed += $pf; continue }
    $t = ([xml](Get-Content $xml -Raw)).'test-run'
    Write-Host "$pf total=$($t.total) passed=$($t.passed) failed=$($t.failed) skipped=$($t.skipped) ($($r.seconds)s)"
    ([xml](Get-Content $xml -Raw)).SelectNodes("//test-case[@result='Failed']") | ForEach-Object { Write-Host "  FAIL $($_.fullname): $($_.failure.message.InnerText)" }
    if ([int]$t.total -eq 0 -or [int]$t.failed -gt 0 -or $r.exitCode -ne 0) { $failed += $pf }
}
if ($Platform -eq 'All' -or $Platform -eq 'Player') { try { Invoke-Player 'Release' 'smoke' @('--demo-smoke') 300 1280 720; Get-Content (Join-Path $ProjectPath 'Reports/smoke.txt') | Select-String '^FAIL' } catch { Write-Host $_; $failed += 'Player' } }
if ($failed.Count) { Write-Host "FAILED: $($failed -join ', ')"; exit 1 }; Write-Host 'all requested tests passed'
