# Run in a dedicated Unity worktree. Build uses the shared parent of this tree.
param(
    [Parameter(Mandatory)][string]$Qa,
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Tag='YodoRun',
    [switch]$NoBuild,
    [switch]$Field,
    [string]$Test='-kyoto-check -sprint -starts',
    [ValidateSet(11,12)][int]$Api=12,
    [switch]$Window,
    [switch]$BuildOnly,
    [string]$ProfileDirectory,
    [string]$Unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe'
)
$ErrorActionPreference='Stop'
$src=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$qa=(Resolve-Path -LiteralPath $Qa).Path
$dir=Split-Path -Parent $src
$folder=if($Field){'CourseViewer-Kyoto-Field'}else{'CourseViewer-Kyoto'}
$method=if($Field){'KyotoBuild.Field'}else{'KyotoBuild.Windows'}
$out=Join-Path $dir $folder
if(!$ProfileDirectory){$ProfileDirectory=Join-Path $dir 'CourseViewer-Integrated-InfieldLinks'}
if(!$BuildOnly -and (Test-Path -LiteralPath "$qa\$Tag")){throw 'Use a new pass name. Inputs and old recordings are preserved.'}
if(!$NoBuild){
    if(Test-Path -LiteralPath "$src\Temp\UnityLockfile"){throw 'Unity project locked'}
    $log="$qa\$Tag-build.log"
    $p=Start-Process -FilePath $unity -WorkingDirectory $src -ArgumentList "-batchmode -quit -projectPath `"$src`" -executeMethod $method -logFile `"$log`"" -WindowStyle Hidden -PassThru
    if(!$p.WaitForExit(900000)){throw "Editor timeout $($p.Id)"}
    if ($p.ExitCode -or (Select-String -LiteralPath $log -Quiet -Pattern 'Shader error in|error CS[0-9]+') -or !(Select-String -LiteralPath $log -Quiet -SimpleMatch -Pattern '[KyotoBuild]')){Select-String -LiteralPath $log -Pattern "error CS|Shader error|Exception:|error |failed" |Select-Object -Last 12|ForEach-Object Line;throw 'failed'}
    foreach($f in 'ResourceProfiles.json','Config.json'){
        if(!(Test-Path -LiteralPath "$out\$f") -and (Test-Path -LiteralPath "$ProfileDirectory\$f")){
            Copy-Item -LiteralPath "$ProfileDirectory\$f" -Destination "$out\$f"
        }
    }
    Copy-Item -LiteralPath "$src\KYOTO_GEODATA.txt" -Destination "$out\KYOTO_GEODATA.txt"
    if(Test-Path -LiteralPath "$qa\Geodata\district.json"){
        New-Item -ItemType Directory -Force -Path "$out\Kyoto-Geodata" | Out-Null
        Copy-Item -LiteralPath "$qa\Geodata\district.json" -Destination "$out\Kyoto-Geodata\district.json"
    }
}
if($BuildOnly){return}
$log="$qa\$Tag-$Api.log"
$mode=if($Window){''}else{'-batchmode'}
$p=Start-Process -FilePath "$out\UmaViewer.exe" -WorkingDirectory $out -ArgumentList "$mode -noaudio -course 10008 -force-d3d$Api -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile `"$log`" $Test -kyoto-qa `"$qa`" -kyoto-pass $Tag" -WindowStyle Hidden -PassThru
if(!$p.WaitForExit(600000)){throw "timeout $($p.Id)"}
Select-String -LiteralPath $log -Pattern 'Exception:|\[Kyoto|\[Course 10008' |Select-Object -Last 12|ForEach-Object Line
if($p.ExitCode -or !(Select-String -LiteralPath $log -Quiet -Pattern '\[KyotoQA\] Finish (selector )?faults=0|\[KyotoBench\] window=2560x1440|\[KyotoSurvey\]')){throw "Player failure $($p.ExitCode)"}
