# PowerShell 7. Tests only the integrated Windows player, never builds or replaces a venue.
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Tag,
    [ValidateSet(11,12)][int[]]$Apis=@(12,11),
    [ValidateSet('Cycle','Selector','Legacy','Kyoto','Chukyo','Kawasaki','Glass','Runners')][string[]]$Cases=@('Cycle')
)
$ErrorActionPreference='Stop'
$src=(Get-Item -LiteralPath "$PSScriptRoot\..").FullName
$stage=Split-Path $src
$qa=Join-Path $stage 'QA'
$out=Join-Path $stage 'Racecourses-2K'
if(!(Test-Path -LiteralPath "$out\UmaViewer.exe")){throw 'Build HanshinIntegratedBuild.Windows2K first'}
$config=Get-Content -Raw -LiteralPath "$out\Config.json" | ConvertFrom-Json
if($config.DownloadMissingResources -or $config.WorkMode -ne 0){throw 'Tests require local data only'}
$null=New-Item -ItemType Directory -Force -Path $qa

function Invoke-IntegratedTrial([string]$key,[int]$api,[string]$options){
 $log=Join-Path $qa "$Tag-$key-$api.log"
 if(Test-Path -LiteralPath $log){throw "Choose an unused test tag: $key-$api"}
 $cli='-batchmode -noaudio -force-d3d{0} -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "{1}" {2}' -f $api,$log,$options
 $p=Start-Process -FilePath "$out\UmaViewer.exe" -WorkingDirectory $out -WindowStyle Hidden -ArgumentList $cli -PassThru
 "Testing $key-$api PID $($p.Id) $(Get-Date -Format HH:mm:ss)"
 if(!$p.WaitForExit(900000)){throw "timeout $key-$api PID $($p.Id)"}
 if(!(Test-Path -LiteralPath $log)){throw "missing log $key-$api"}
 $end=Select-String -LiteralPath $log -Pattern '\[(Venues2K|ChukyoQA|KawasakiQA|KyotoQA|TokyoQA)\] Finish (selector )?faults=0|\[HanshinNativeCheck\] failures=0'
 $issue=Select-String -LiteralPath $log -Pattern 'Exception:|Shader error|^Crash!!!|^ERROR: Shader|fallback to native|preserving original course|^.*\] (FAILED|FAIL) '
 $end | ForEach-Object Line
 if(!(Select-String -LiteralPath $log -Quiet -Pattern "Version:\s+Direct3D $api(?:\.|\s)")){throw "Unexpected graphics API $log"}
 $issue | Select-Object -First 5 | ForEach-Object Line
 if($p.ExitCode -or !$end -or $issue){"$key-$api exit $($p.ExitCode) check $log";$script:problems++}
}
$script:problems=0

foreach($api in $Apis){
 $name="$Tag-$api"
 foreach($caseName in $Cases){
    $caseDir=Join-Path $qa "$name-$caseName"
    if($caseName -ne 'Kyoto'){$null=New-Item -ItemType Directory -Path $caseDir}
    switch($caseName){
        'Cycle' {
            Invoke-IntegratedTrial Cycle $api ('-course 10001 -sapporo-natural -integrated-2k-check "'+$caseDir+'"')
        }
        'Selector' {
            Invoke-IntegratedTrial KawasakiSelect $api ('-course 10103 -kawasaki-check -test-select -kawasaki-qa "'+$caseDir+'" -kawasaki-pass Kawasaki')
            Invoke-IntegratedTrial KyotoSelect $api ('-course 10008 -kyoto-check -test-select -kyoto-qa "'+$caseDir+'" -kyoto-pass Kyoto')
            Invoke-IntegratedTrial ChukyoSelect $api ('-course 10007 -chukyo-check -motion-only -chukyo-mode select -chukyo-qa "'+$caseDir+'" -chukyo-pass Chukyo')
            Invoke-IntegratedTrial TokyoSelect $api ('-course 10006 -tokyo-check -test-select -tokyo-qa "'+$caseDir+'" -tokyo-pass Tokyo')
        }
        'Legacy' {
            # This older check writes to a fixed directory under its own Player.
            $views=Join-Path $out 'Views\NativeSelector'
            if(Test-Path -LiteralPath $views){throw "Archive $views before running again"}
            Invoke-IntegratedTrial Legacy $api '-course 10001 -sapporo-natural -hanshin-merged-check'
            if(Test-Path -LiteralPath $views){
                if((Resolve-Path -LiteralPath $views).Path -ne "$out\Views\NativeSelector" -or (Get-Item $views).LinkType -or (Get-Item "$out\Views").LinkType){throw "Check capture path"}
                if((Resolve-Path -LiteralPath $caseDir).Path -ne "$stage\QA\$name-Legacy" -or (Get-Item -LiteralPath $caseDir).LinkType -or (Get-Item -LiteralPath $qa).LinkType -or (Test-Path -LiteralPath "$caseDir\NativeSelector")){throw "Check archive path"}
                Move-Item -LiteralPath $views -Destination $caseDir
            }
        }
        'Kyoto' {
            $plan=Join-Path $qa 'Kyoto'
            $fixtures=Join-Path $src 'Tools\IntegratedKyotoPlans'
            $inputs=Get-ChildItem -LiteralPath $fixtures -Recurse -File -Filter '*.csv'
            if($inputs.Count -ne 14){throw "Expected all 14 Kyoto survey files"}
            foreach($inputFile in $inputs){
                $file=Join-Path $plan ([IO.Path]::GetRelativePath($fixtures,$inputFile.FullName))
                if(!(Test-Path -LiteralPath $file)){
                    $null=New-Item -ItemType Directory -Path (Split-Path $file) -Force
                    Copy-Item -LiteralPath $inputFile.FullName -Destination $file
                } elseif((Get-Content -Raw -LiteralPath $file).Replace("`r","") -cne (Get-Content -Raw -LiteralPath $inputFile.FullName).Replace("`r","")){
                    throw "Local Kyoto survey differs from the integrated test plan: $file"
                }
            }
            if(Test-Path -LiteralPath "$plan\$name"){throw "Existing pass $name"}
            Invoke-IntegratedTrial Kyoto $api ('-course 10008 -kyoto-check -kyoto-qa "'+$plan+'" -kyoto-pass '+$name+' -sprint -starts -motion-only -field-test -field-rates -surface-test')
        }
        'Chukyo' {
            foreach($job in @(
                @('Through','links','Tools\ChukyoPlans\Through'),
                @('Stands','links,spots','Assets\Resources\Chukyo\Stand'),
                @('Park','links','Assets\Resources\Chukyo\Links'),
                @('Near','links','Tools\ChukyoPlans\Near'),
                @('Tracks','laps,branches','Tools\ChukyoPlans\Track'),
                @('Jumps','jumps,jump-controls','Tools\ChukyoPlans\Track')
            )){
                $label,$mode,$data=$job
                $more=if($label -eq 'Jumps'){' -chukyo-hurdles'}else{''}
                Invoke-IntegratedTrial $label $api ('-course 10007 -chukyo-check -motion-only -chukyo-mode '+$mode+' -chukyo-plan "'+$src+'\'+$data+'" -chukyo-qa "'+$caseDir+'" -chukyo-pass '+$label+$more)
            }
        }
        'Kawasaki' {
            Get-ChildItem -LiteralPath "$src\Tools\KawasakiRoutes" -File | Copy-Item -Destination $caseDir
            Invoke-IntegratedTrial Kawasaki $api ('-course 10103 -kawasaki-check -motion-only -kawasaki-qa "'+$caseDir+'" -kawasaki-pass World')
        }
        'Runners' {
            $links=Join-Path $src 'Tools\KawasakiRoutes\links.csv'
            Copy-Item -LiteralPath $links -Destination $caseDir
            $rear=Import-Csv -LiteralPath $links | Where-Object run -Like 'rear-*' | Select-Object -ExpandProperty run -Unique
            if($rear.Count -ne 12){throw 'Check the rear gallery, descent and lower passages in both stands'}
            $routes=(@('stand1-4f','stand2-4f','stand1-terrace','stand2-terrace','shop-aisle','underpass','ramp-lawn','park-apron')+$rear) -join ','
            foreach($role in @('1034/00','1028/0002_00_00','1007/00','1009/0001_00_02')){
                $key="Runner"+$role.Split('/')[0]
                Invoke-IntegratedTrial $key $api ('-course 10103 -kawasaki-check -motion-only -kawasaki-qa "'+$caseDir+'" -kawasaki-pass '+$key+' -kawasaki-runner '+$role+' -kawasaki-outfit -only '+$routes)
            }
        }
        'Glass' {
            Copy-Item -LiteralPath "$src\Tools\KawasakiRoutes\glass.csv" -Destination "$caseDir\shots.csv"
            Invoke-IntegratedTrial Glass $api ('-course 10103 -kawasaki-check -only portrait -view-filter glass -kawasaki-qa "'+$caseDir+'" -kawasaki-pass Face')
        }
    }
 }
}
if($script:problems){throw "$script:problems incomplete or failed trial(s)"}
