# lays pictures out on one sheet:  sheet.ps1 out.png columns name name ...
param($out,[int]$cols,[string]$list,[int]$k=330)
Add-Type -AssemblyName System.Drawing; $n=$list.Split(" "); $rows=[math]::Ceiling($n.Count/$cols)
$b=New-Object Drawing.Bitmap ($cols*$k),($rows*$k); $g=[Drawing.Graphics]::FromImage($b); $g.InterpolationMode="HighQualityBicubic"; $f=New-Object Drawing.Font "Arial",13
for($i=0;$i -lt $n.Count;$i++){ $x=($i%$cols)*$k; $y=[math]::Floor($i/$cols)*$k; $p="$PSScriptRoot\Shots\$($n[$i]).png"; if(Test-Path $p){ $m=[Drawing.Image]::FromFile($p); $s=[math]::Min($k/$m.Width,$k/$m.Height); $w=$m.Width*$s; $h=$m.Height*$s; $g.DrawImage($m,[single]($x+($k-$w)/2),[single]($y+($k-$h)/2),[single]$w,[single]$h); $m.Dispose() }; $g.DrawString(($n[$i] -replace "^(item|b)_",""),$f,[Drawing.Brushes]::White,$x+6,$y+4) }
$b.Save("$PSScriptRoot\Shots\$out")
