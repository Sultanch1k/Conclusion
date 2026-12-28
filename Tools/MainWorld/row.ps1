# Several pictures in one grid: -names a,b,c -cols 5
param([string]$out,[string]$names,[int]$w=560,[int]$h=720,[int]$cols=5,[string]$dir='D:/CONCLUSION/Checks/Shots/')
Add-Type -AssemblyName System.Drawing
$files=$names.Split(',')
$rows=[math]::Ceiling($files.Count/$cols)
$b=New-Object Drawing.Bitmap ($w*$cols),($h*$rows); $g=[Drawing.Graphics]::FromImage($b); $g.InterpolationMode='HighQualityBicubic'
for($i=0;$i -lt $files.Count;$i++){ $m=[Drawing.Image]::FromFile($dir+$files[$i]+'.png'); $g.DrawImage($m,($i%$cols)*$w,[math]::Floor($i/$cols)*$h,$w,$h); $m.Dispose() }
$b.Save($dir+$out+'.jpg',[Drawing.Imaging.ImageFormat]::Jpeg)
