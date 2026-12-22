param([string]$ProjectPath,[string]$UnityPath,[string]$ReportDir,[int]$TimeoutSec=1800)
. "$PSScriptRoot/common.ps1"
Invoke-Editor (Resolve-Unity $UnityPath) 'Megademo.Editor.Generation.GenerateAll' 'generate' @() $TimeoutSec
