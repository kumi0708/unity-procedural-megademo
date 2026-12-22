# Drives the real application with synthetic mouse / keyboard input, checks every screen and saves back-buffer pictures.
param([string]$ProjectPath,[string]$ReportDir,[int]$TimeoutSec=420,[string]$Config='Release',[string]$Out='Reports/Captures/ui',[int]$Width=1920,[int]$Height=1080)
. "$PSScriptRoot/common.ps1"; . "$PSScriptRoot/player.ps1"
$abs=Join-Path $ProjectPath $Out; if(Test-Path $abs){ Get-ChildItem $abs -Filter *.png | Remove-Item }
try { Invoke-Player $Config "ui-$Height" @('--demo-ui-shots',$Out) $TimeoutSec $Width $Height } finally { $t=Join-Path $abs 'ui.txt'; if(Test-Path $t){ Get-Content $t | Where-Object { $_ -like 'FAIL*' }; "$(@(Get-Content $t | Where-Object { $_ -like 'PASS*' }).Count) checks passed" } }
