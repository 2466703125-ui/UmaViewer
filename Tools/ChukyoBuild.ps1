param([string]$Tag='quick',[switch]$NoBuild,[string]$Test='-chukyo-check -chukyo-mode select -motion-only',[int]$Api=11,[string]$Id='10007',[switch]$Window,[switch]$BuildOnly,[switch]$Clean)
$ErrorActionPreference='Stop'
$src=(Resolve-Path -LiteralPath "$PSScriptRoot\..").Path
$base=Split-Path $src
$out=Join-Path $base 'CourseViewer-Integrated-Chukyo'
$qa=Join-Path $base 'Course-Test\Chukyo'
$origin=Join-Path $base 'CourseViewer-Integrated-InfieldLinks'
$unity='C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe'
if(!(Test-Path -LiteralPath $qa)){New-Item -ItemType Directory -Path $qa | Out-Null}
if(!$NoBuild){
 if(Test-Path -LiteralPath "$src\Temp\UnityLockfile"){$handle=[IO.File]::Open("$src\Temp\UnityLockfile","Open","Read","None");$handle.Dispose()}
 $log="$qa\$Tag-build.log"
 $cleanArg=if($Clean){"-chukyo-clean"}else{""}
 $p=Start-Process -FilePath $unity -WorkingDirectory $src -ArgumentList ('-batchmode -job-worker-count 5 -quit -projectPath "{0}" -executeMethod ChukyoBuild.Windows -logFile "{1}" {2}' -f $src,$log,$cleanArg) -WindowStyle Hidden -PassThru
 if(!$p.WaitForExit(900000)){throw "Editor timeout $($p.Id)"}
 if(Select-String -LiteralPath $log -Quiet -Pattern "success && actual == size|There is not enough space|Error writing file|Shader error in 'Course/Chukyo"){throw "Incomplete Player or shader compilation failure. Check $log"}
 if ($p.ExitCode -or !(Select-String -LiteralPath $log -Quiet -SimpleMatch -Pattern '[ChukyoBuild]')){Select-String -LiteralPath $log -Pattern "error CS|Shader error|Exception:|error |failed" | Select-Object -Last 16 | ForEach-Object Line;throw 'Build failed'}
 foreach($f in 'ResourceProfiles.json','Config.json','TOKYO-GEODATA.txt'){if(!(Test-Path "$out\$f") -and (Test-Path "$origin\$f")){Copy-Item -LiteralPath "$origin\$f" -Destination "$out\$f"}}
}
if(Test-Path -LiteralPath "$src\CHUKYO-GEODATA.txt"){Copy-Item -LiteralPath "$src\CHUKYO-GEODATA.txt" -Destination "$out\CHUKYO-GEODATA.txt"}
if(Test-Path -LiteralPath "$src\CHUKYO-MATERIALS.txt"){Copy-Item -LiteralPath "$src\CHUKYO-MATERIALS.txt" -Destination "$out\CHUKYO-MATERIALS.txt"}
if(Test-Path -LiteralPath "$src\HANSHIN_LED_LICENSE.txt"){Copy-Item -LiteralPath "$src\HANSHIN_LED_LICENSE.txt" -Destination "$out\HANSHIN_LED_LICENSE.txt"}
$entry=Join-Path $base '启动中京10007.cmd'
if(!(Test-Path -LiteralPath $entry)){Copy-Item -LiteralPath "$src\Tools\Chukyo10007.cmd" -Destination $entry}
if($BuildOnly){return}
$log="$qa\$Tag-$Api.log"
$mode=if($Window){''}else{'-batchmode'}
$arguments='{0} -noaudio -course {1} -force-d3d{2} -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "{3}" {4} -chukyo-qa "{5}" -chukyo-pass {6}' -f $mode,$Id,$Api,$log,$Test,$qa,$Tag
$p=Start-Process -FilePath "$out\UmaViewer.exe" -WorkingDirectory $out -ArgumentList $arguments -WindowStyle Hidden -PassThru
if(!$p.WaitForExit(600000)){throw "Player timeout $($p.Id)"}
if(!(Test-Path -LiteralPath $log)){throw "No new Player log (exit $($p.ExitCode)). Check for another instance before rerunning."}
Select-String -LiteralPath $log -Pattern 'Exception:|\[Chukyo|\[Course 10007' | Select-Object -Last 20 | ForEach-Object Line
if($p.ExitCode){throw "Player failure $($p.ExitCode)"}
