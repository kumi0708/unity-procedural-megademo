param([string]$ProjectPath,[string]$UnityPath,[string]$ReportDir,[int]$TimeoutSec=2400)
. "$PSScriptRoot/common.ps1"
$u = Resolve-Unity $UnityPath
# Pass 1 resolves packages, compiles and writes settings; pass 2 restarts with the new input backend / HDRP active.
Invoke-Editor $u 'Megademo.Editor.Setup.Configure' 'setup1' @() $TimeoutSec
Invoke-Editor $u 'Megademo.Editor.Generation.GenerateAll' 'setup2' @() $TimeoutSec
