# Menu thumbnails, cropped and scaled from real captures. No image comes from anywhere else.
#   screenshot.ps1 -Plan Scripts/capture-thumbs.json; thumbs.ps1   (c1..c7 = chapters, s1..s11 = places to explore)
param([string]$Dir='Reports/Captures/thumbs-player')
$root=Split-Path -Parent $PSScriptRoot; $out=Join-Path $root 'Assets/StreamingAssets/Thumbs'; New-Item -ItemType Directory -Force $out | Out-Null; Add-Type -AssemblyName System.Drawing
$map=[ordered]@{ c1='005.0_cinematic'; c2='034.0_cinematic'; c3='064.0_cinematic'; c4='095.0_cinematic'; c5='118.0_cinematic'; c6='148.0_cinematic'; c7='174.0_cinematic'; s1='010.5_free1'; s2='014.0_cinematic'; s3='021.5_cinematic'; s4='034.0_cinematic'; s5='042.0_coast'; s6='064.0_side'; s7='095.0_cinematic'; s8='118.0_cinematic'; s9='146.0_cinematic'; s10='165.0_cinematic'; s11='174.0_cinematic' }
$enc=[Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'; $ep=New-Object Drawing.Imaging.EncoderParameters 1; $ep.Param[0]=New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality),([long]88)
foreach($k in $map.Keys){ $p=Join-Path (Join-Path $root $Dir) ($map[$k]+'.png'); if(-not(Test-Path $p)){ throw "missing capture $p" }; $im=[Drawing.Image]::FromFile($p); $b=New-Object Drawing.Bitmap 480,270; $g=[Drawing.Graphics]::FromImage($b); $g.InterpolationMode='HighQualityBicubic'; $g.DrawImage($im,0,0,480,270); $b.Save((Join-Path $out "$k.jpg"),$enc,$ep); $g.Dispose(); $b.Dispose(); $im.Dispose() }
"$($map.Count) thumbnails -> $out"
[IO.File]::WriteAllText((Join-Path $out 'index.txt'),((Get-ChildItem $out -Filter *.jpg | Sort-Object Name | ForEach-Object { "$($_.Name) $((Get-FileHash $_.FullName -Algorithm SHA256).Hash)" }) -join "`n")+"`n")
