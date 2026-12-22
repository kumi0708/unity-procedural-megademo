# Development loop: keeps one headless-window Editor (real GPU) alive and feeds it requests through .preview/.
#   preview.ps1 -Start            start the server       preview.ps1 -Stop   ask it to exit
#   preview.ps1 -Plan x.json      import changes, enter play mode, capture, leave play mode
param([string]$ProjectPath,[string]$UnityPath,[string]$ReportDir,[int]$TimeoutSec=300,[switch]$Start,[switch]$Stop,[string]$Plan,[string]$Scene='',[string]$Quality='High')
. "$PSScriptRoot/common.ps1"
$dir = Join-Path $ProjectPath '.preview'; New-Item -ItemType Directory -Force $dir | Out-Null
$req=Join-Path $dir 'request.json'; $res=Join-Path $dir 'result.json'; $pidf=Join-Path $dir 'pid'
if ($Start) {
    Remove-Item $req,$res -ErrorAction SilentlyContinue
    $p = Start-Process (Resolve-Unity $UnityPath) -PassThru -WindowStyle Hidden -ArgumentList (Format-Args @('-batchmode','-projectPath',$ProjectPath,'-buildTarget','Win64','-force-d3d12','-logFile',(Join-Path $ReportDir 'preview.log'),'-executeMethod','Megademo.Editor.Rendering.StartPreview'))
    $p.Id | Out-File $pidf -Encoding ascii; Write-Host "preview server pid $($p.Id)"; exit 0
}
Remove-Item $res -ErrorAction SilentlyContinue
if ($Stop) { '{"command":"exit"}' | Out-File "$req.tmp" -Encoding ascii; Move-Item -Force "$req.tmp" $req; exit 0 }
@{ command='capture'; plan=(Resolve-Path $Plan).Path; scene=$Scene; quality=$Quality } | ConvertTo-Json | Out-File "$req.tmp" -Encoding ascii; Move-Item -Force "$req.tmp" $req
$end=(Get-Date).AddSeconds($TimeoutSec); $id=[int](Get-Content $pidf)
while (-not (Test-Path $res)) { if ((Get-Date) -gt $end) { throw 'preview timeout' }; if (-not (Get-Process -Id $id -ErrorAction SilentlyContinue)) { throw 'preview server is not running' }; Start-Sleep -Milliseconds 200 }
Start-Sleep -Milliseconds 100; $r = Get-Content $res -Raw | ConvertFrom-Json; Write-Host $r.message; if (-not $r.ok) { exit 1 }
