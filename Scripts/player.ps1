# Dot-sourced: starts the built Player, waits, checks exit code and log.
function Invoke-Player([string]$Config,[string]$Name,[string[]]$DemoArgs,[int]$TimeoutSec,[int]$Width=1920,[int]$Height=1080,[switch]$Fullscreen) {
    $exe = Join-Path $ProjectPath "Builds/$Config/BeyondTheEditor.exe"
    if (-not (Test-Path $exe)) { throw "Build first: Scripts/build.ps1 -Config $Config" }
    $log = Join-Path $ReportDir "$Name.log"; $status = Join-Path $ProjectPath 'Reports/player-status.json'; if (Test-Path $status) { Remove-Item $status }
    $a = @('-screen-width',"$Width",'-screen-height',"$Height",'-screen-fullscreen',$(if($Fullscreen){'1'}else{'0'}),'-logFile',$log) + $DemoArgs
    $start = Get-Date
    $p = Start-Process -FilePath $exe -ArgumentList (Format-Args $a) -WorkingDirectory $ProjectPath -PassThru; $null=$p.Handle
    if (-not $p.WaitForExit($TimeoutSec*1000)) { Stop-Process -Id $p.Id -Force; throw "$Name timed out after $TimeoutSec s. Log: $log" }
    [ordered]@{ name=$Name; args=$a; start=$start.ToString('o'); seconds=[math]::Round(((Get-Date)-$start).TotalSeconds,1); exitCode=$p.ExitCode } | ConvertTo-Json | Out-File (Join-Path $ReportDir "$Name.run.json") -Encoding utf8
    if ($p.ExitCode -ne 0) { Select-String -Path $log -Pattern 'Exception|error|\[Args\]|anomal' | Select-Object -First 20 | ForEach-Object { Write-Host $_.Line }; throw "$Name failed (exit $($p.ExitCode)). Log: $log" }
    if ((Test-Path $status) -and -not (Get-Content $status -Raw | ConvertFrom-Json).ok) { throw "$Name reported failure in player-status.json" }
    Write-Host "$Name OK ($([math]::Round(((Get-Date)-$start).TotalSeconds,1))s)"
}
