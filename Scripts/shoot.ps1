# Development helper: quick captures through the preview server, then one contact sheet.
#   shoot.ps1 -Scene Life -Shots "60,64,64:side,64:close" [-Size 1280x720] [-Name dev]
param([string]$Scene,[string]$Shots,[string]$Name='dev',[string]$Size='1280x720',[int]$Settle=24,[int]$Cols=3,[int]$Debug=0,[string]$Quality='High',[int]$TimeoutSec=900,[string]$ReportDir)
$root=Split-Path -Parent $PSScriptRoot; $dir="Reports/Captures/$Name"; $abs=Join-Path $root $dir; New-Item -ItemType Directory -Force $abs | Out-Null; Get-ChildItem $abs -Filter *.png | Remove-Item
$w,$h=$Size -split 'x'; $list=@($Shots -split ',' | ForEach-Object { $p=$_ -split ':'; $t=[double]::Parse($p[0],[cultureinfo]::InvariantCulture); $c=if($p.Count -gt 1 -and $p[1]){$p[1]}else{'cinematic'}; $s=[ordered]@{ name=("{0:000.0}_{1}" -f $t,$c); time=$t; camera=$c; debug=$Debug }; if($p.Count -gt 2){ $s.gen=[double]::Parse($p[2],[cultureinfo]::InvariantCulture); $s.name+="_g$($p[2])" }; $s })
$plan=Join-Path $root "Reports/$Name.plan.json"; [IO.File]::WriteAllText($plan,([ordered]@{width=[int]$w;height=[int]$h;settle=$Settle;output=$dir;shots=$list}|ConvertTo-Json -Depth 5))
$log=Join-Path $root 'Reports/preview.log'; $from=if(Test-Path $log){(Get-Item $log).Length}else{0}; $sw=[Diagnostics.Stopwatch]::StartNew()
& "$PSScriptRoot/preview.ps1" -Plan $plan -Scene $Scene -Quality $Quality -TimeoutSec $TimeoutSec; $ok=$?
$fs=[IO.File]::Open($log,'Open','Read','ReadWrite'); $null=$fs.Seek($from,'Begin'); $text=(New-Object IO.StreamReader $fs).ReadToEnd(); $fs.Close()
$text -split "`n" | Where-Object { $_ -match 'error CS|Shader error|Exception:|\[Capture\]|\[Boot\]|\[Physics\]|\[Preview\]' -and $_ -notmatch 'Importer' } | Select-Object -Unique -First 25 | ForEach-Object { $_.Trim().Substring(0,[math]::Min(300,$_.Trim().Length)) }
if(@(Get-ChildItem $abs -Filter *.png).Count){ & "$PSScriptRoot/contact.ps1" -Dir $abs -Cols $Cols }; "took $([int]$sw.Elapsed.TotalSeconds)s ok=$ok"
