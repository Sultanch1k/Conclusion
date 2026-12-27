Add-Type -AssemblyName System.Drawing
$f=Get-ChildItem D:\CONCLUSION\Tools\Characters\out\icons\*.png; $b=New-Object Drawing.Bitmap 1440,960; $g=[Drawing.Graphics]::FromImage($b); $g.Clear([Drawing.Color]::FromArgb(58,78,76)); $i=0
foreach($x in $f){$m=[Drawing.Image]::FromFile($x.FullName);$g.DrawImage($m,($i%9)*160,[math]::Floor($i/9)*160,160,160);$g.DrawString($x.BaseName,(New-Object Drawing.Font 'Arial',9),[Drawing.Brushes]::White,($i%9)*160,[math]::Floor($i/9)*160);$m.Dispose();$i++}
$b.Save('D:\CONCLUSION\Checks\Shots\icons.png')
