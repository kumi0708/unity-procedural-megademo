# Uncapped Release benchmark: warm-up, then N full 180 s runs. Results: Reports/Benchmark/run*.{json,csv} and summary.json
param([string]$ProjectPath,[string]$ReportDir,[int]$TimeoutSec=0,[string]$Quality='High',[int]$Runs=3,[int]$Warmup=30,[int]$Duration=180,[string]$Scene,[int]$Width=1920,[int]$Height=1080,[string]$Name='run',[double]$Scale=0)
. "$PSScriptRoot/common.ps1"; . "$PSScriptRoot/player.ps1"
$os=Get-CimInstance Win32_OperatingSystem; $free=[math]::Round($os.FreePhysicalMemory/1MB,2)
$vram = if (Get-Command nvidia-smi -ErrorAction SilentlyContinue) { (& nvidia-smi --query-gpu=memory.used,memory.total,utilization.gpu --format=csv,noheader | Out-String).Trim() } else { 'N/A' }
$rows=@()
for ($i=1; $i -le $Runs; $i++) {
    $a=@('--demo-quality',$Quality,'--demo-benchmark',"Reports/Benchmark/$Name$i.json",'--demo-duration',"$Duration",'--demo-warmup',"$Warmup",'--demo-auto-exit'); if ($Scale -gt 0) { $a+=@('--demo-scale',$Scale.ToString([cultureinfo]::InvariantCulture)) }; if ($Scene) { $a+=@('--demo-scene',$Scene) }
    $limit = if ($TimeoutSec -gt 0) { $TimeoutSec } else { $Warmup+$Duration+240 }
    $res=Join-Path $ProjectPath "Reports/Benchmark/$Name$i.json"; $began=Get-Date
    Invoke-Player 'Release' "bench-$Name$i" $a $limit $Width $Height
    if (-not (Test-Path $res) -or (Get-Item $res).LastWriteTime -lt $began) { throw "run $i has no result: the Player was closed before the measurement ended" }
    $j=Get-Content (Join-Path $ProjectPath "Reports/Benchmark/$Name$i.json") -Raw | ConvertFrom-Json
    foreach($r in $j.rows){ $rows += [pscustomobject]@{ run=$i; scope=$r.scope; fps=[math]::Round($r.avgFps,1); low1=[math]::Round($r.low1Fps,1); p50=[math]::Round($r.p50,2); p95=[math]::Round($r.p95,2); p99=[math]::Round($r.p99,2); cpu=[math]::Round($r.cpuMs,2); gpu=[math]::Round($r.gpuMs,2); gc=[math]::Round($r.gcBytesPerFrame); memMB=[math]::Round($r.memoryMb) } }
}
[ordered]@{ generated=(Get-Date).ToString('o'); quality=$Quality; width=$Width; height=$Height; runs=$Runs; freeRamGBBefore=$free; gpuBefore=$vram; otherUnityProcesses=@(Get-Process Unity -ErrorAction SilentlyContinue).Count; rows=$rows } | ConvertTo-Json -Depth 5 | Out-File (Join-Path $ProjectPath "Reports/Benchmark/summary-$Name.json") -Encoding utf8
$rows | Format-Table -AutoSize | Out-String -Width 200 | Write-Host
