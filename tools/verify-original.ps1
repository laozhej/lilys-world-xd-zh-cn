param(
    [string]$Game="F:\Steam\steamapps\common\lily's world XD"
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$backup=Join-Path $root '.private\baseline'
$raw=Import-Csv -LiteralPath "$backup\files.csv"
$differences=@(foreach($r in $raw){
    $actual=Join-Path $Game $r.Name
    $saved=Join-Path "$backup\game" $r.Name
    if(!(Test-Path -LiteralPath $actual) -or (Get-FileHash -LiteralPath $actual).Hash -ne $r.SHA256 -or (Get-FileHash -LiteralPath $saved).Hash -ne $r.SHA256){$r.Name}
})
$gameCount=@(Get-ChildItem -LiteralPath $Game -Force -Recurse -File).Count
$save=Join-Path ([Environment]::GetFolderPath('UserProfile')) "AppData\LocalLow\SonderingEmily\lily's world XD"
$bkSave=Join-Path $backup 'save'
$saveFiles=@(Get-ChildItem -LiteralPath $save -File -Force -Recurse)
$savedCount=@(Get-ChildItem -LiteralPath $bkSave -File -Force -Recurse).Count
$saveDiff=@(foreach($f in $saveFiles){
    $original=Join-Path $bkSave $f.FullName.Substring($save.Length+1)
    if(!(Test-Path -LiteralPath $original) -or (Get-FileHash -LiteralPath $f.FullName).Hash -ne (Get-FileHash -LiteralPath $original).Hash){$f.Name}
})
$current="$root\.private\check-preferences.reg"
& reg.exe export "HKCU\Software\SonderingEmily\lily's world XD" $current /y | Out-Null
if($LASTEXITCODE){throw 'Registry export failed'}
$same=((Get-FileHash -LiteralPath $current).Hash -eq (Get-FileHash -LiteralPath "$backup\prefs.reg").Hash)
if(!$same -or $saveDiff.Count -or $savedCount -ne $saveFiles.Count -or $gameCount -ne $raw.Count -or $differences.Count){throw 'Original files differ. Inspect privately before proceeding.'}
$result=[ordered]@{date=(Get-Date).ToUniversalTime().ToString('o');originalFiles=$gameCount;verifiedBackupFiles=$raw.Count;bytes=($raw|Measure-Object -Property Bytes -Sum).Sum;changedFiles=$differences.Count;changedSaveFiles=$saveDiff.Count;playerPrefsUnchanged=$same;sha256=@{}}
foreach($r in $raw){
    $name=[IO.Path]::GetFileName($r.Name)
    if($name -in @("lily's world XD.exe",'Assembly-CSharp.dll','resources.assets','sharedassets2.assets','level2','level4','globalgamemanagers','globalgamemanagers.assets')){$result.sha256[$name]=$r.SHA256}
}
$result | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 -LiteralPath "$root\out\baseline-check.json"
"Verified $gameCount original/backup files, unchanged saves and preferences."
