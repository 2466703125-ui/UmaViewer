# Run in PowerShell 7. The integrated Player is only a read-only configuration source.
[CmdletBinding()]
param(
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Tag='Run',
    [ValidateSet(11,12)][int]$Api=11,
    [string]$Test='-kawasaki-check -motion-only',
    [string]$Editor='C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe',
    [switch]$NoBuild, [switch]$BuildOnly, [switch]$Window, [switch]$Surface, [switch]$Portrait, [switch]$Combined
)
$ErrorActionPreference='Stop'
if($Surface -and $Portrait){throw 'Choose one camera plan.'}
$source=(Get-Item -LiteralPath "$PSScriptRoot\..").FullName
$project=(Get-Item -LiteralPath "$source\..").FullName
$output=Join-Path $project 'CourseViewer-Integrated-Kawasaki'
$qa=Join-Path $project 'Kawasaki-QA'
$method='KawasakiBuild.Windows'
$existing=Join-Path $project 'CourseViewer-Integrated-InfieldLinks'
if($Combined){
    $method='KawasakiBuild.CombinedWindows'
    $existing=$output
    $output=Join-Path $project 'CourseViewer-Kawasaki-2K'
    $qa=Join-Path $qa 'Stair2K'
}
if(!(Test-Path -LiteralPath $qa)){ New-Item -ItemType Directory -Path $qa | Out-Null }
function Start-KawasakiRun([string]$program,[string]$directory,[string]$options,[string]$log){
    $p=Start-Process -FilePath $program -WorkingDirectory $directory -ArgumentList "$options -logFile ""$log""" -WindowStyle Hidden -PassThru
    if(!$p.WaitForExit(1200000)){throw "Timeout, inspect PID $($p.Id) and $log"}
    if($p.ExitCode){
        if(!(Test-Path -LiteralPath $log)){throw "$program returned $($p.ExitCode) before writing $log"}
        Select-String -LiteralPath $log -Pattern 'error CS|Shader error|Exception:|QA\] FAIL|Run\] STOP|BuildFailed|faults=' | ForEach-Object Line
        throw "$program returned $($p.ExitCode). See $log"
    }
}
function Copy-KawasakiNotices {
    $dest=Join-Path $output 'Notices'
    if(!(Test-Path -LiteralPath $dest)){ New-Item -ItemType Directory -Path $dest | Out-Null }
    foreach($f in 'HANSHIN_LED_LICENSE.txt','KAWASAKI.md'){
        if(Test-Path -LiteralPath "$source\$f"){Copy-Item -LiteralPath "$source\$f" -Destination $dest}
    }
    Get-ChildItem -LiteralPath "$source\Assets\ThirdParty\Sapporo" -Filter '*.LICENSE.txt' -File |
        Copy-Item -Destination $dest
}
if(!$NoBuild){
    if(Test-Path -LiteralPath "$source\Temp\UnityLockfile"){throw "Editor is open on $source"}
    $buildLog=Join-Path $qa "$Tag-build.log"
    Start-KawasakiRun $Editor $source "-batchmode -quit -job-worker-count 4 -projectPath ""$source"" -executeMethod $method" $buildLog
    if(!(Select-String -LiteralPath $buildLog -SimpleMatch -Quiet -Pattern '[KawasakiBuild]')){throw "See $buildLog"}
    Copy-KawasakiNotices
    foreach($f in 'ResourceProfiles.json','Config.json'){
        if(!(Test-Path -LiteralPath "$output\$f") -and (Test-Path -LiteralPath "$existing\$f")){
            Copy-Item -LiteralPath "$existing\$f" -Destination "$output\$f"
        }
    }
}
if($BuildOnly){return}
if($Portrait){
    $qa=Join-Path $qa 'Glazing'
    if(!(Test-Path -LiteralPath $qa)){New-Item -ItemType Directory -Path $qa | Out-Null}
    if(!(Test-Path -LiteralPath "$qa\shots.csv")){
        Copy-Item -LiteralPath "$PSScriptRoot\KawasakiRoutes\glass.csv" -Destination "$qa\shots.csv"
    }
    $Test='-kawasaki-check -only portrait -view-filter glass'
}
if($Surface){
    # Keep the moving surface cameras separate from the ordinary route plan.
    $qa=Join-Path $qa 'Refine'
    if(!(Test-Path -LiteralPath "$qa\shots.csv")){
        throw "Generate the camera path first with KawasakiSurfaceCheck.py --plan ""$qa"""
    }
    $Test='-kawasaki-check -photos-only'
}
$mode=if($Window){''}else{'-batchmode'}
$log=Join-Path $qa "$Tag-$Api.log"
$folder=Join-Path $qa $Tag
if($Test.Contains('-kawasaki-check')){
    if((Test-Path -LiteralPath $folder) -and (Get-ChildItem -LiteralPath $folder -Force)){throw "QA label already used. Choose a fresh tag for $folder"}
    # A fresh worktree may not have run Blender. Seed only an empty QA plan,
    # keeping any new survey or custom test inputs in the project directory.
    $reference=Join-Path $PSScriptRoot 'KawasakiRoutes'
    if(!$Surface -and !$Portrait -and !(Test-Path -LiteralPath "$qa\laps.csv") -and !(Test-Path -LiteralPath "$qa\links.csv")){
        Get-ChildItem -LiteralPath $reference -File | Where-Object Extension -In '.csv','.json' |
            Where-Object {!(Test-Path -LiteralPath (Join-Path $qa $_.Name))} |
            Copy-Item -Destination $qa
    }
    $plan=New-Item -ItemType Directory -Path "$folder\plan"
    foreach($file in 'laps.csv','links.csv','shots.csv','rails.csv','probes.csv','HNG2.csv','profile.json'){
        if(Test-Path -LiteralPath "$qa\$file"){Copy-Item -LiteralPath "$qa\$file" -Destination $plan.FullName}
    }
    Get-ChildItem -LiteralPath "$source\Assets\Resources" -Filter 'Kawasaki*' -File |
        Where-Object Extension -NE '.meta' | Get-FileHash -Algorithm SHA256 |
        Export-Csv "$folder\inputs.csv"
}
Start-KawasakiRun "$output\UmaViewer.exe" $output "$mode -noaudio -course 10103 -force-d3d$Api -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 $Test -kawasaki-qa ""$qa"" -kawasaki-pass $Tag" $log
if($Test.Contains('-kawasaki-check') -and !(Select-String -LiteralPath $log -SimpleMatch -Quiet -Pattern '[KawasakiQA] Finish faults=0')){throw "Incomplete run. See $log"}
Select-String -LiteralPath $log -Pattern 'KawasakiBench|KawasakiQA\] Finish|KawasakiSurvey\] completed' | ForEach-Object Line
