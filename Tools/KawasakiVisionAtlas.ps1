# Kawasaki timing. Use the surveyed closed left-handed routes.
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
BoardRect 0 0 1056 496 '0A274B'
BoardRect 0 0 1056 82 '0857AD'
BoardRect 0 79 1056 4 $gold
BoardLabel '川 崎 競 馬 場' 214 42 53
BoardLabel 'KAWASAKI   KEIBA' 734 47 38 $white Arial
$routes=Import-Csv -LiteralPath $Field
$arr=[Drawing.PointF[]]@(foreach($p in ($routes|Where-Object run -eq 'inner')){
 [Drawing.PointF]::new((498-1.67*[double]$p.x),(233+1.61*[double]$p.z))
})
$pen=[Drawing.Pen]::new((BoardInk 'F4C584'),9)
$gfx.DrawPolygon($pen,$arr)
$pen.Dispose()
BoardRect ($arr[0].X-5) ($arr[0].Y-15) 10 32 'FF745F'
BoardLabel 'GOAL' $arr[0].X ($arr[0].Y-38) 26 'FFD458' Arial
BoardLabel 'スパーキング ナイター' 454 214 37 $white
BoardLabel 'K A W A S A K I' 454 261 26 '82C6FF' Arial
BoardRect 0 426 1056 70 '071F24'
BoardLabel 'ダート  1200 m' 186 462 34 $white
BoardLabel '左 回 り' 533 462 32 $teal
BoardLabel '直 線  300 m' 873 462 32 'F4C584'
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
 BoardLabel (@('芝','芝','芝','ダート')[$i]) (128+256*$i) 720 45 $teal
}
foreach($i in 0..10){
 BoardLabel (@('0','1','2','3','4','5','6','7','8','9','–')[$i]) (48+96*$i) 894 126 'FFFFFF' 'Consolas'
}
$dest=Join-Path $root 'Assets\Resources\KawasakiVisionAtlas.bytes'
$gfx.Dispose()
$atlas.Save($dest,[Drawing.Imaging.ImageFormat]::Png)
$atlas.Dispose()
Get-Item -LiteralPath $dest |Select-Object FullName,Length
