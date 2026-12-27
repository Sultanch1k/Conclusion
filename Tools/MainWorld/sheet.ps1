param([string]$out,[string]$names,[int]$w=800,[int]$h=450,[string]$dir='D:/CONCLUSION/Checks/Shots/')
Add-Type -AssemblyName System.Drawing
$files=$names.Split(',')
$rows=[math]::Ceiling($files.Count/2)
$b=New-Object Drawing.Bitmap ($w*2),($h*$rows); $g=[Drawing.Graphics]::FromImage($b); $g.InterpolationMode='HighQualityBicubic'
for($i=0;$i -lt $files.Count;$i++){ $m=[Drawing.Image]::FromFile($dir+$files[$i]+'.png'); $g.DrawImage($m,($i%2)*$w,[math]::Floor($i/2)*$h,$w,$h); $m.Dispose() }
$b.Save($dir+$out+'.jpg',[Drawing.Imaging.ImageFormat]::Jpeg)
