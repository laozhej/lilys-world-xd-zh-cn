param(
    [ValidateSet('Before','After')][string]$Phase,
    [string]$Game="F:\Steam\steamapps\common\lily's world XD"
)
# Read-only control for a machine where a prior patch is already installed.
# No player names, save paths, preferences or save hashes enter the public report.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$manifest=Import-Csv -LiteralPath "$root\.private\baseline\files.csv"
if($manifest.Count -ne 246){throw 'Unexpected baseline'}
$record="$root\.private\installed-control-040.json"
$result="$root\out\qa040\baseline-check.json"
$saves=Join-Path ([Environment]::GetFolderPath('UserProfile')) "AppData\LocalLow\SonderingEmily\lily's world XD"
$originals=[ordered]@{}
# The game may be uninstalled on the test machine. Its saves, language preference and
# whatever Steam left in the folder are still compared.
$present=Test-Path -LiteralPath (Join-Path $Game "lily's world XD.exe")
foreach($file in $manifest){
    if(!$present){break}
    $path=Join-Path $Game $file.Name
    if((Get-FileHash -LiteralPath $path).Hash -ne $file.SHA256){throw 'Original game file changed'}
    $name=[IO.Path]::GetFileName($file.Name)
    if($name -in @("lily's world XD.exe",'Assembly-CSharp.dll','resources.assets','sharedassets2.assets','level2','level4','globalgamemanagers','globalgamemanagers.assets')){
        $originals[$name]=$file.SHA256
    }
}
function Get-LilyDirectoryDigest([string]$Path){
    $data=foreach($f in Get-ChildItem -LiteralPath $Path -Force -Recurse -File | Sort-Object FullName){
        if($f.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected redirected file'}
        $f.FullName.Substring($Path.Length)+':'+(Get-FileHash -LiteralPath $f.FullName).Hash
    }
    $algorithm=[Security.Cryptography.SHA256]::Create()
    try{
        [Convert]::ToBase64String($algorithm.ComputeHash([Text.Encoding]::UTF8.GetBytes(($data -join "\n"))))
    }finally{$algorithm.Dispose()}
}
$key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey("Software\SonderingEmily\lily's world XD")
try{
    $language=if($key){$key.GetValue('I2 Language_h3293684300')}
    $sha=[Security.Cryptography.SHA256]::Create()
    try{$languageHash=[Convert]::ToBase64String($sha.ComputeHash([byte[]]@($language)))}finally{$sha.Dispose()}
}finally{if($key){$key.Dispose()}}
$control=[ordered]@{installed="$present";plugin=Get-LilyDirectoryDigest $(if($present){"$Game\BepInEx\plugins\LilyCN"}else{$Game});saves=Get-LilyDirectoryDigest $saves;language=$languageHash}
if($Phase -eq 'Before'){
    if(Test-Path -LiteralPath $record){throw 'Existing pre-test control, compare with After'}
    $control|ConvertTo-Json|Set-Content -Encoding utf8 -LiteralPath $record
    "Recorded private control: game installed=$present, saves and language preference."
}elseif($Phase -eq 'After'){
    $before=Get-Content -LiteralPath $record -Raw |ConvertFrom-Json
    foreach($k in $control.Keys){if($control[$k] -cne $before.$k){throw "The control changed during testing: $k"}}
    $report=[ordered]@{date=(Get-Date).ToUniversalTime().ToString('o');gameInstalled=$present;originalFiles=$(if($present){$manifest.Count}else{0});bytes=$(if($present){($manifest|Measure-Object -Property Bytes -Sum).Sum}else{0});changedFiles=0;installedPatchUnchanged=$(if($present){$true}else{$null});changedSaveFiles=0;languageUnchanged=$true;sha256=$originals}
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($result))
    $report | ConvertTo-Json -Depth 4 | Set-Content -Encoding utf8 -LiteralPath $result
    "Verified unchanged: game installed=$present, game folder, saves and language preference."
}else{throw 'Specify Before or After'}
