param([string]$ProjectPath,[string]$ReportDir,[int]$TimeoutSec=86400,[string]$Config='Release',[string]$Scene,[double]$Time=-1,[string]$Quality='High',[int]$Width=1920,[int]$Height=1080,[switch]$Fullscreen,[switch]$Hud)
. "$PSScriptRoot/common.ps1"; . "$PSScriptRoot/player.ps1"
$a=@('--demo-quality',$Quality); if($Scene){$a+=@('--demo-scene',$Scene)}; if($Time -ge 0){$a+=@('--demo-time',$Time.ToString([cultureinfo]::InvariantCulture))}; if($Hud){$a+='--demo-hud'}
Invoke-Player $Config 'player' $a $TimeoutSec $Width $Height -Fullscreen:$Fullscreen
