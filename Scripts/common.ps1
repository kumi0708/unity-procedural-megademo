# Shared helpers for all Megademo scripts (PowerShell 5.1+). No absolute paths: everything resolves from this file.
Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'
if (-not (Get-Variable ProjectPath -ValueOnly -ErrorAction SilentlyContinue)) { $ProjectPath = Split-Path -Parent $PSScriptRoot }
$ProjectPath = (Resolve-Path $ProjectPath).Path
if (-not (Get-Variable ReportDir -ValueOnly -ErrorAction SilentlyContinue)) { $ReportDir = Join-Path $ProjectPath 'Reports' }
New-Item -ItemType Directory -Force $ReportDir | Out-Null
$ReportDir = (Resolve-Path $ReportDir).Path

function Resolve-Unity([string]$Explicit) {
    if ($Explicit) { if (Test-Path $Explicit) { return $Explicit }; throw "UnityPath not found: $Explicit" }
    $want = ((Get-Content (Join-Path $ProjectPath 'ProjectSettings/ProjectVersion.txt') | Select-Object -First 1) -split ':')[1].Trim()
    if (Get-Command unity -ErrorAction SilentlyContinue) {
        $rows = & unity editors --format json --quiet | Out-String | ConvertFrom-Json
        $items = if ($rows.PSObject.Properties['data']) { $rows.data } else { $rows }
        if ($items.PSObject.Properties['items']) { $items = $items.items }
        foreach ($r in $items) { if ($r.version -eq $want -and $r.location -and (Test-Path $r.location)) { return $r.location } }
    }
    $p = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$want\Editor\Unity.exe"
    if (Test-Path $p) { return $p }
    throw "Unity $want is not installed. Install it with: unity install $want"
}
function Format-Args([string[]]$List) { $List | ForEach-Object { if ($_ -match '[\s"]') { '"' + ($_ -replace '"','\"') + '"' } else { $_ } } }

function Invoke-Logged([string]$Exe, [string[]]$Arguments, [string]$Name, [int]$TimeoutSec) {
    $start = Get-Date
    $p = Start-Process -FilePath $Exe -ArgumentList (Format-Args $Arguments) -PassThru -WindowStyle Hidden
    $null = $p.Handle
    $timedOut = -not $p.WaitForExit($TimeoutSec * 1000)
    if ($timedOut) { & taskkill.exe /PID $p.Id /T /F | Out-Null; $code = 124 } else { $code = $p.ExitCode }
    $rec = [ordered]@{ name=$Name; exe=$Exe; args=$Arguments; start=$start.ToString('o'); end=(Get-Date).ToString('o'); seconds=[math]::Round(((Get-Date)-$start).TotalSeconds,1); exitCode=$code; timedOut=$timedOut }
    $rec | ConvertTo-Json -Depth 4 | Out-File (Join-Path $ReportDir "$Name.run.json") -Encoding utf8
    return $rec
}
function Invoke-Editor([string]$Unity, [string]$Method, [string]$Name, [string[]]$Extra, [int]$TimeoutSec, [switch]$NoGraphics) {
    if (Test-Path (Join-Path $ProjectPath 'Temp/UnityLockfile')) {
        try { $fs = [IO.File]::Open((Join-Path $ProjectPath 'Temp/UnityLockfile'),'Open','ReadWrite','None'); $fs.Close() } catch { throw 'Project is already open in another Unity process. It was not terminated; close it (or stop the preview server) and retry.' }
    }
    $log = Join-Path $ReportDir "$Name.log"
    $a = @('-batchmode','-projectPath',$ProjectPath,'-buildTarget','Win64','-logFile',$log,'-executeMethod',$Method,'-quit')
    if ($NoGraphics) { $a += '-nographics' }
    if ($Extra) { $a += $Extra }
    $r = Invoke-Logged $Unity $a $Name $TimeoutSec
    if ($r.exitCode -ne 0) {
        if (Test-Path $log) { Select-String -Path $log -Pattern 'error CS|Shader error|Exception|Error building|Aborting' | Select-Object -First 25 | ForEach-Object { Write-Host $_.Line } }
        throw "$Name failed (exit $($r.exitCode)). Log: $log"
    }
    Write-Host "$Name OK ($($r.seconds)s)"
}
