# Additional visitor walk plus normal, glancing and reverse contact tests.
param(
    [Parameter(Mandatory=$true)][string]$QA,
    [string]$Tag='check',
    [string]$Python='python',
    [string]$Player=(Join-Path $PSScriptRoot '..\..\CourseViewer-Integrated-TokyoFuchu\UmaViewer.exe')
)
$ErrorActionPreference='Stop'
if($Tag -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use a simple result label'}
$QA=(Resolve-Path -LiteralPath $QA).Path
$Player=(Resolve-Path -LiteralPath $Player).Path
$folder=Join-Path $QA 'Excursion\journey'
& $Python -B -X utf8 (Join-Path $PSScriptRoot 'TokyoExcursion.py') $QA
if($LASTEXITCODE){throw 'Failed to assemble the public walk'}
foreach($angle in 0,10,-10,180){
    $scope=if($angle -eq 0){'visitor,return,jump -walk-jump'}else{'jump'}
    $key="${Tag}_$angle"
    $log=Join-Path $folder "$key.log"
    $arguments='-batchmode -noaudio -course 10006 -force-d3d11 -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -tokyo-check -motion-only -only '+$scope+' -approach-deg '+$angle+' -tokyo-pass '+$key+' -tokyo-qa "'+$folder+'" -logFile "'+$log+'"'
    $p=Start-Process -FilePath $Player -WorkingDirectory (Split-Path -Parent $Player) -WindowStyle Hidden -PassThru -ArgumentList $arguments
    if(!$p.WaitForExit(180000)){throw "Test timeout ($($p.Id))"}
    Select-String -LiteralPath $log -Pattern 'Exception:|\[TokyoIssue\]|\[TokyoQA\] (FAILED|Finish|OK visitor|OK return)' |ForEach-Object Line
    if($p.ExitCode -or !(Select-String -LiteralPath $log -Pattern '[TokyoQA] Finish faults=0' -SimpleMatch -Quiet)){
        throw "Player reported a failure. See $log"
    }
}
