# Release ZIP -> Builds/Package/, then unpacks it to a temporary folder in the project and starts that copy to prove it runs.
param([string]$ProjectPath,[string]$ReportDir,[int]$TimeoutSec=300,[switch]$SkipVerify)
. "$PSScriptRoot/common.ps1"; . "$PSScriptRoot/player.ps1"
$src=Join-Path $ProjectPath 'Builds/Release'; foreach($f in 'BeyondTheEditor.exe','UnityPlayer.dll','BeyondTheEditor_Data'){ if(-not(Test-Path (Join-Path $src $f))){ throw "Release build is incomplete: $f. Run Scripts/build.ps1" } }
$out=Join-Path $ProjectPath 'Builds/Package'; New-Item -ItemType Directory -Force $out | Out-Null
$stage=Join-Path $out 'BeyondTheEditor'; if(Test-Path $stage){ Remove-Item -Recurse -Force $stage }; New-Item -ItemType Directory $stage | Out-Null
Get-ChildItem $src | Where-Object { $_.Name -notmatch 'DoNotShip|BackUpThisFolder|^Reports$' } | Copy-Item -Destination $stage -Recurse
Copy-Item (Join-Path $ProjectPath 'Docs/PLAYER_README.txt') (Join-Path $stage 'README.txt')
$zip=Join-Path $out 'BeyondTheEditor-win64.zip'; if(Test-Path $zip){ Remove-Item $zip }
Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::CreateFromDirectory($stage,$zip,'Optimal',$true)
$raw=(Get-ChildItem $stage -Recurse -File | Measure-Object Length -Sum).Sum; Remove-Item -Recurse -Force $stage
if (-not $SkipVerify) {
    $v=Join-Path $out 'verify'; if(Test-Path $v){ Remove-Item -Recurse -Force $v }; [IO.Compression.ZipFile]::ExtractToDirectory($zip,$v)
    $dir=Join-Path $v 'BeyondTheEditor'; $log=Join-Path $ReportDir 'package-verify.log'
    $p=Start-Process (Join-Path $dir 'BeyondTheEditor.exe') -WorkingDirectory $dir -PassThru -ArgumentList (Format-Args @('-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-logFile',$log,'--demo-time','64','--demo-paused','--demo-capture','check.png','--demo-auto-exit')); $null=$p.Handle
    if(-not $p.WaitForExit($TimeoutSec*1000)){ Stop-Process -Id $p.Id -Force; throw 'package verification timed out' }
    if($p.ExitCode -ne 0 -or -not (Test-Path (Join-Path $dir 'check.png'))){ throw "packaged Player failed (exit $($p.ExitCode)). Log: $log" }
    Copy-Item (Join-Path $dir 'check.png') (Join-Path $ReportDir 'package-verify.png') -Force; Remove-Item -Recurse -Force $v
}
$h=(Get-FileHash $zip -Algorithm SHA256).Hash
[ordered]@{ zip='Builds/Package/BeyondTheEditor-win64.zip'; zipMB=[math]::Round((Get-Item $zip).Length/1MB,1); uncompressedMB=[math]::Round($raw/1MB,1); sha256=$h; verified=(-not $SkipVerify); time=(Get-Date).ToString('o') } | ConvertTo-Json | Out-File (Join-Path $ReportDir 'package.json') -Encoding utf8
Write-Host "package OK: $zip ($([math]::Round((Get-Item $zip).Length/1MB,1)) MB, sha256 $h)"
