# Draw the board from the same three course polylines used in Blender.
# Windows only. Font outlines are rasterised locally. No outside feed.
param([Parameter(Mandatory=$true)][string]$Field)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Split-Path -Parent $PSScriptRoot
$atlas=[Drawing.Bitmap]::new(2048,1024)
$gfx=[Drawing.Graphics]::FromImage($atlas)
$gfx.SmoothingMode='AntiAlias'
$gfx.TextRenderingHint='AntiAliasGridFit'
function BoardInk([string]$hex){[Drawing.ColorTranslator]::FromHtml("#$hex")}
function BoardRect($x,$y,$w,$h,$hex){
 $brush=[Drawing.SolidBrush]::new((BoardInk $hex))
 $gfx.FillRectangle($brush,[single]$x,[single]$y,[single]$w,[single]$h)
 $brush.Dispose()
}
function BoardLabel($s,$x,$y,$size,$ink='E6F2E9',$font='Yu Gothic'){
 $f=[Drawing.Font]::new($font,[single]$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
 $brush=[Drawing.SolidBrush]::new((BoardInk $ink))
 $fmt=[Drawing.StringFormat]::new()
 $fmt.Alignment='Center'
 $fmt.LineAlignment='Center'
 $fmt.FormatFlags='NoWrap'
 $gfx.DrawString([string]$s,$f,$brush,[Drawing.PointF]::new([single]$x,[single]$y),$fmt)
 $fmt.Dispose()
 $brush.Dispose()
 $f.Dispose()
}
$gold='FFD458'
$teal='72E5BB'
$white='EEF4F0'
$bg='081623'
$gfx.Clear((BoardInk $bg))
BoardRect 0 0 1056 496 '0D3535'
BoardRect 0 0 1056 82 '09604B'
BoardRect 0 79 1056 4 $gold
BoardLabel '阪 神 競 馬 場' 214 42 53
BoardLabel 'HANSHIN  RACECOURSE' 734 47 38 $white Arial
$track=(Get-Content -Raw -LiteralPath $Field -Encoding utf8 | ConvertFrom-Json).profiles
foreach($name in 'outer','inner','dirt'){
 $ink=@{outer='F4FAED';inner='65DEB6';dirt='E6AE63'}[$name]
 [Drawing.PointF[]]$arr=foreach($p in $track.$name){
  $u=.95246*$p[0]-.30465*$p[1]
  $n=.30465*$p[0]+.95246*$p[1]
  [Drawing.PointF]::new((518-.96*$u),(296+.625*$n))
 }
 $pen=[Drawing.Pen]::new((BoardInk $ink),7)
 $gfx.DrawPolygon($pen,$arr)
 $pen.Dispose()
 if($name -eq 'outer'){
  $x=$arr[0].X
  $y=$arr[0].Y
  BoardRect ($x-5) ($y-16) 10 35 'FF745F'
  BoardLabel 'GOAL' $x ($y-42) 25 'FFD458' Arial
 }
}
BoardLabel 'コ ー ス 案 内' 489 257 40 $white
BoardLabel 'COURSE  GUIDE' 489 302 22 '94DDC2' Arial
BoardRect 0 426 1056 70 '071F24'
BoardLabel '━ 芝 外回り' 186 462 32 $white
BoardLabel '━ 芝 内回り' 533 462 32 $teal
BoardLabel '━ ダート' 873 462 32 'E6AE63'
BoardRect 1056 0 996 82 '14304C'
BoardRect 1056 79 992 4 '7DA6C3'
BoardLabel '走 行 計 測' 1224 43 43 $white
BoardLabel 'TRAINING' 1464 46 27 $gold Arial
BoardLabel 'TIME' 1638 45 28 $teal Arial
BoardRect 1077 101 944 130 '102735'
BoardLabel '距離' 1137 169 34 $teal
BoardLabel 'm' 1494 184 38 $white Arial
BoardLabel '速度' 1602 169 34 $teal
BoardLabel 'km/h' 1956 184 34 $white Arial
BoardLabel '区間タイム' 1203 299 32 $white
BoardLabel '100 m  /  秒' 1203 345 26 '9DC2D4'
foreach($i in 0..2){
 $x=1340+225*$i
 BoardRect $x 252 216 147 '102735'
 BoardRect $x 252 216 4 (@($gold,'4E8DBD','4E8DBD')[$i])
 BoardLabel (@('直近','前 回','前々回')[$i]) ($x+108) 283 27 $white
}
BoardRect 1057 426 992 70 '142B42'
BoardLabel '設定距離' 1173 462 32 '91C3DC'
BoardLabel 'm' 1701 464 33 $white Arial
BoardLabel '天候' 1825 461 31 '91C3DC'
foreach($i in 0..3){
 BoardLabel (@('晴','曇','雨','雪')[$i]) (64+128*$i) 584 55 $gold
 BoardLabel (@('芝','芝・内','芝・外','ダート')[$i]) (128+256*$i) 720 45 $teal
}
foreach($i in 0..10){
 BoardLabel (@('0','1','2','3','4','5','6','7','8','9','–')[$i]) (48+96*$i) 894 126 'FFFFFF' 'Consolas'
}
$dest=Join-Path $root 'Assets\Resources\HanshinVisionAtlas.bytes'
$gfx.Dispose()
$atlas.Save($dest,[Drawing.Imaging.ImageFormat]::Png)
$atlas.Dispose()
Get-Item -LiteralPath $dest |Select-Object FullName,Length
