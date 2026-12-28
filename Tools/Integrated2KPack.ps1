# Run after HanshinIntegratedBuild.Windows2K. External local data stays outside Git.
param(
    [Parameter(Mandatory)][string]$ProfileDirectory,
    [Parameter(Mandatory)][string]$TokyoNotice,
    [Parameter(Mandatory)][string]$KyotoDistrict
)
$ErrorActionPreference='Stop'
$src=(Get-Item -LiteralPath "$PSScriptRoot\..").FullName
$stage=Split-Path $src
$out=Join-Path $stage 'Racecourses-2K'
if(!(Test-Path -LiteralPath "$out\UmaViewer.exe") -or (Get-Item -LiteralPath $out).LinkType){throw "Check player output $out"}
$files=[ordered]@{
    'Config.json'="$ProfileDirectory\Config.json"
    'ResourceProfiles.json'="$ProfileDirectory\ResourceProfiles.json"
    'TOKYO-GEODATA.txt'=$TokyoNotice
    'Kyoto-Geodata\district.json'=$KyotoDistrict
}
foreach($name in 'CHUKYO-GEODATA.txt','CHUKYO-MATERIALS.txt','HANSHIN_LED_LICENSE.txt','KYOTO_GEODATA.txt'){
    $files[$name]=Join-Path $src $name
}
foreach($name in 'KAWASAKI.md','KAWASAKI-RUNNERS.md','KYOTO_YODO.md','CHUKYO.md'){
    $files["Notices\$name"]=Join-Path $src $name
}
foreach($license in Get-ChildItem -LiteralPath "$src\Assets\ThirdParty\Sapporo" -Filter '*.LICENSE.txt' -File){
    $files["Notices\$($license.Name)"]=$license.FullName
}
foreach($item in $files.GetEnumerator()){
    $dest=Join-Path $out $item.Key
    if($item.Key -in 'Config.json','ResourceProfiles.json' -and (Test-Path -LiteralPath $dest)){continue}
    $parent=Split-Path $dest
    $null=New-Item -ItemType Directory -Force -Path $parent
    if((Get-Item -LiteralPath $parent).LinkType){throw "Check redirect $parent"}
    if(!(Test-Path -LiteralPath $dest)){
        Copy-Item -LiteralPath $item.Value -Destination $dest
    }
    if((Get-FileHash -LiteralPath $dest).Hash -ne (Get-FileHash -LiteralPath $item.Value).Hash){
        throw "Different data in $dest. Check before replacing it."
    }
}
"Checked $($files.Count) companion files in $out"
