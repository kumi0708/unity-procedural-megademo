param([string]$ProjectPath,[string]$UnityPath,[string]$ReportDir,[int]$TimeoutSec=3600,[ValidateSet('Release','Development')][string]$Config='Release')
. "$PSScriptRoot/common.ps1"
Invoke-Editor (Resolve-Unity $UnityPath) 'Megademo.Editor.Build.BuildWindows' "build-$Config" @('-mdConfig',$Config) $TimeoutSec
$exe = Join-Path $ProjectPath "Builds/$Config/BeyondTheEditor.exe"
if (-not (Test-Path $exe)) { throw "Missing $exe" }
Write-Host $exe
