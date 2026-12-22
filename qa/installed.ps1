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
$record="$root\.private\installed-control-031.json"
$result="$root\out\qa031\baseline-check.json"
$saves=Join-Path ([Environment]::GetFolderPath('UserProfile')) "AppData\LocalLow\SonderingEmily\lily's world XD"
$originals=[ordered]@{}
foreach($file in $manifest){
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
$control=[ordered]@{plugin=Get-LilyDirectoryDigest "$Game\BepInEx\plugins\LilyCN";saves=Get-LilyDirectoryDigest $saves;language=$languageHash}
if($Phase -eq 'Before'){
    if(Test-Path -LiteralPath $record){throw 'Existing pre-test control, compare with After'}
    $control|ConvertTo-Json|Set-Content -Encoding utf8 -LiteralPath $record
    'Recorded private control for 246 original files, live plugin, saves and language preference.'
}elseif($Phase -eq 'After'){
    $before=Get-Content -LiteralPath $record -Raw |ConvertFrom-Json
    foreach($k in $control.Keys){if($control[$k] -cne $before.$k){throw "The control changed during testing: $k"}}
    $report=[ordered]@{date=(Get-Date).ToUniversalTime().ToString('o');originalFiles=$manifest.Count;bytes=($manifest|Measure-Object -Property Bytes -Sum).Sum;changedFiles=0;installedPatchUnchanged=$true;changedSaveFiles=0;languageUnchanged=$true;sha256=$originals}
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($result))
    $report | ConvertTo-Json -Depth 4 | Set-Content -Encoding utf8 -LiteralPath $result
    'Verified 246 original files, unchanged installed patch, saves and language preference.'
}else{throw 'Specify Before or After'}
