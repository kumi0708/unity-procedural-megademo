# Tiles captured PNGs into one sheet so a whole pass can be reviewed at once.
param([string]$Dir,[string]$Filter='*.png',[string]$Out,[int]$Cols=3,[int]$TileWidth=640)
Add-Type -AssemblyName System.Drawing
$f=@(Get-ChildItem $Dir -Filter $Filter | Where-Object { $_.Name -notlike 'sheet*' } | Sort-Object Name); if(-not $f.Count){throw 'no images'}
$i0=[Drawing.Image]::FromFile($f[0].FullName); $th=[int]($TileWidth*$i0.Height/$i0.Width); $i0.Dispose()
$rows=[math]::Ceiling($f.Count/$Cols); $b=New-Object Drawing.Bitmap ($Cols*$TileWidth),($rows*$th); $g=[Drawing.Graphics]::FromImage($b); $g.InterpolationMode='HighQualityBicubic'; $font=New-Object Drawing.Font 'Consolas',12
for($k=0;$k -lt $f.Count;$k++){ $im=[Drawing.Image]::FromFile($f[$k].FullName); $x=($k%$Cols)*$TileWidth; $y=[math]::Floor($k/$Cols)*$th; $g.DrawImage($im,$x,$y,$TileWidth,$th); $g.DrawString($f[$k].BaseName,$font,[Drawing.Brushes]::Black,$x+7,$y+5); $g.DrawString($f[$k].BaseName,$font,[Drawing.Brushes]::Yellow,$x+6,$y+4); $im.Dispose() }
if(-not $Out){$Out=Join-Path $Dir 'sheet.png'}; $b.Save($Out,[Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $b.Dispose(); Write-Host $Out
