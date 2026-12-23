# Captures stills/sequences with the real Player. -Plan uses a JSON plan, otherwise one shot from -Time/-Camera.
param([string]$ProjectPath,[string]$ReportDir,[int]$TimeoutSec=600,[string]$Config='Release',[string]$Plan,[double]$Time=64,[string]$Camera='cinematic',[string]$Quality='High',[string]$Out,[int]$Width=1920,[int]$Height=1080,[double]$Scale=0)
. "$PSScriptRoot/common.ps1"; . "$PSScriptRoot/player.ps1"
$a=@('--demo-quality',$Quality,'--demo-auto-exit'); if ($Scale -gt 0) { $a += @('--demo-scale',$Scale.ToString([cultureinfo]::InvariantCulture)) }
if ($Plan) { $a += @('--demo-capture-plan',(Resolve-Path $Plan).Path) }
else { if (-not $Out) { $Out = "Reports/Captures/shot_$($Time)_$Camera.png" }; $a += @('--demo-time',$Time.ToString([cultureinfo]::InvariantCulture),'--demo-camera',$Camera,'--demo-paused','--demo-capture',$Out) }
Invoke-Player $Config 'capture' $a $TimeoutSec $Width $Height
