# Read-only environment report -> Reports/environment.json. Contains no account data or tokens.
param([string]$ProjectPath,[string]$UnityPath,[string]$ReportDir,[int]$TimeoutSec=60)
. "$PSScriptRoot/common.ps1"
$r = [ordered]@{ generated=(Get-Date).ToString('o') }
$cli = Get-Command unity -ErrorAction SilentlyContinue
$r.unityCli = if ($cli) { [ordered]@{ path=$cli.Source; version=(& unity --version | Out-String).Trim() } } else { $null }
$r.licensed = $false
if ($cli) { try { $lic = & unity license --format json --quiet | Out-String | ConvertFrom-Json; $r.licenseProducts = @($lic.data.items | ForEach-Object { $_.product } | Select-Object -Unique); $r.licensed = $r.licenseProducts.Count -gt 0 } catch { $r.licenseError = 'could not query' } }
try { $u = Resolve-Unity $UnityPath; $r.editor = [ordered]@{ path=$u; ok=$true; windowsSupport=(Test-Path (Join-Path (Split-Path $u) 'Data/PlaybackEngines/windowsstandalonesupport')) } } catch { $r.editor = [ordered]@{ ok=$false; fix=$_.Exception.Message } }
$r.projectPath = $ProjectPath
$r.projectVersion = (Get-Content (Join-Path $ProjectPath 'ProjectSettings/ProjectVersion.txt') | Select-Object -First 1)
$lock = Join-Path $ProjectPath 'Packages/packages-lock.json'
if (Test-Path $lock) { $d=(Get-Content $lock -Raw | ConvertFrom-Json).dependencies; $r.packages=[ordered]@{}; foreach($n in 'com.unity.render-pipelines.high-definition','com.unity.render-pipelines.core','com.unity.visualeffectgraph','com.unity.burst','com.unity.test-framework','com.unity.inputsystem'){ if($d.PSObject.Properties[$n]){ $r.packages[$n]=$d.$n.version } }; $r.urpPresent = [bool]$d.PSObject.Properties['com.unity.render-pipelines.universal'] }
$os=Get-CimInstance Win32_OperatingSystem; $cpu=Get-CimInstance Win32_Processor | Select-Object -First 1
$r.windows="$($os.Caption) $($os.Version)"; $r.cpu=$cpu.Name; $r.cores=$cpu.NumberOfCores; $r.ramGB=[math]::Round($os.TotalVisibleMemorySize/1MB,1); $r.freeRamGB=[math]::Round($os.FreePhysicalMemory/1MB,1)
$r.gpus=@(Get-CimInstance Win32_VideoController | ForEach-Object { [ordered]@{ name=$_.Name; driver=$_.DriverVersion } })
if (Get-Command nvidia-smi -ErrorAction SilentlyContinue) { $r.nvidia = (& nvidia-smi --query-gpu=name,memory.total,memory.used,driver_version --format=csv,noheader | Out-String).Trim() }
$log = Join-Path $ReportDir 'player.log'
$r.playerCapabilities = if (Test-Path $log) { $m = Select-String -Path $log -Pattern '^\[Caps\] (.*)$' | Select-Object -First 1; if ($m) { $m.Matches[0].Groups[1].Value } else { 'unknown' } } else { 'unknown: run Scripts/run.ps1 once' }
$r.freeDiskGB=[math]::Round((Get-PSDrive (Split-Path -Qualifier $ProjectPath).TrimEnd(':')).Free/1GB,1)
$r.unityProcesses=@(Get-Process Unity -ErrorAction SilentlyContinue | ForEach-Object { $_.Id })
$r.projectLockFile=Test-Path (Join-Path $ProjectPath 'Temp/UnityLockfile')
$r | ConvertTo-Json -Depth 6 | Out-File (Join-Path $ReportDir 'environment.json') -Encoding utf8
$bad = @(); if (-not $cli) { $bad += 'Unity CLI not on PATH' }; if (-not $r.editor.ok) { $bad += $r.editor.fix }; if (-not $r.licensed) { $bad += 'No Unity license found: run "unity auth login" yourself, then retry' }
if ($bad.Count) { $bad | ForEach-Object { Write-Host "NG  $_" }; exit 1 }; Write-Host 'doctor OK -> Reports/environment.json'
