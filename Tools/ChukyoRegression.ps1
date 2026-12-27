# Standalone 10007 Player. Keep previous trials and the other venues' builds intact.
param(
 [Parameter(Mandatory=$true)][ValidatePattern('^[0-9]+$')][string]$Series,
 [switch]$NoBuild,
 [switch]$ReviewOnly,
 [string]$Python='D:\anaconda3\python.exe'
)
$ErrorActionPreference='Stop'
$source=(Resolve-Path "$PSScriptRoot\..").Path
$qa=Join-Path (Split-Path $source) 'Course-Test\Chukyo'
$step=Join-Path $PSScriptRoot 'ChukyoBuild.ps1'
$track=Join-Path $qa 'Track'
$through=Join-Path $qa 'Stand\Through'
$stand=Join-Path $source 'Assets\Resources\Chukyo\Stand'
$park=Join-Path $source 'Assets\Resources\Chukyo\Links'
function Confirm-ChukyoPlan([string]$Path,[string]$Group){
 if(!(Test-Path -LiteralPath $Path)){New-Item -ItemType Directory -Path $Path -Force|Out-Null}
 foreach($file in Get-ChildItem -LiteralPath "$PSScriptRoot\ChukyoPlans\$Group" -File){
    $dest=Join-Path $Path $file.Name
    if(!(Test-Path -LiteralPath $dest)){Copy-Item -LiteralPath $file.FullName -Destination $dest}
    $ref=[IO.File]::ReadAllText($file.FullName).Replace("`r",'')
    $cur=[IO.File]::ReadAllText($dest).Replace("`r",'')
    if($ref -cne $cur){throw "Plan mismatch. Preserve and reconcile $dest before recording."}
 }
}
Confirm-ChukyoPlan $track Track
Confirm-ChukyoPlan $through Through
function Invoke-ChukyoTrial([string]$Name,[string]$Modes,[string]$Plan,[string]$Shots='',[string]$Extra=''){
 $tag="$Name$Series"+"d$api"
 $cmd='-chukyo-check -chukyo-mode '+$Modes+' -chukyo-plan "'+$Plan+'"'
 if($api -eq 12 -and $Shots){
    $cmd+=' -chukyo-shots '+$Shots
    if($Name -in @('Park','Stands','Tracks','Near')){$cmd=$cmd.Replace("-chukyo-mode $Modes ","-chukyo-mode $Modes,photos ")}
 }else{$cmd+=' -motion-only'}
 & $step -NoBuild -Tag $tag -Api $api -Test "$cmd $Extra" -Window:($Name -eq 'Perf')
}
if(!$ReviewOnly){
 if(Get-ChildItem -LiteralPath $qa -Directory | Where-Object Name -Match "^(Park|Through|Stands|Tracks|Jumps|Select|Perf|Near)$($Series)d1[12]$"){throw 'Choose a fresh series number'}
 if(!$NoBuild){& $step -BuildOnly -Tag "Chukyo$Series"}
 foreach($api in 12,11){
    if([int]$Series -ge 5){
       Invoke-ChukyoTrial Near links "$PSScriptRoot\ChukyoPlans\Near" 'view-near,view-check,near-service-out-mid-1,near-yard-out-mid-1,near-lodge-out-mid-1,near-hedge-out-mid-1,near-hedge-back-mid-2,west-depot-out-mid-2'
    }
    Invoke-ChukyoTrial Park links $park 'view-,public-park-out-mid-1,public-park-back-mid-2,pony-pens-out-start,winner-parade-out-mid-2'
    Invoke-ChukyoTrial Through links $through 'panorama-to-twin-out-mid-2,paddock-to-pegasus-back-mid-1,apron-to-roof-hall-out-end'
    Invoke-ChukyoTrial Stands 'links,spots' $stand 'view-,stop-05,stop-13,twin-seat-5-out-end,panorama-express-out-mid-1,pegasus-seat-3-out-mid-1'
    Invoke-ChukyoTrial Tracks 'laps,branches' $track 'lap-turf-start,lap-dirt-mid-2,pace-turf-mid-4,dirt1400-mid-1,gate-turf1600,view-track-,finish-,overview'
    Invoke-ChukyoTrial Jumps 'jumps,jump-controls' $track 'air-hurdle1,air-hurdle6,press-hurdle1,exit-hurdle6,issue-' '-chukyo-hurdles'
    Invoke-ChukyoTrial Select select $track
    Invoke-ChukyoTrial Perf perf $track
 }
}
& $Python -B -X utf8 "$PSScriptRoot\ChukyoVerify.py" $Series
if($LASTEXITCODE){throw 'Player checks failed'}
foreach($api in 12,11){
 & $Python -B -X utf8 "$PSScriptRoot\ChukyoTrackRecorded.py" "$qa\Survey" $track "$qa\Tracks$($Series)d$api"
 if($LASTEXITCODE){throw 'Ground or rail check failed'}
}
& $Python -B -X utf8 "$PSScriptRoot\ChukyoReview.py" $Series
if($LASTEXITCODE){throw 'Page generation failed'}
