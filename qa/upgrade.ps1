# Windows PowerShell 5.1 child processes exercise the same installer used by the cmd files.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$qa=Join-Path $root '.private\installQA'
$game=Join-Path $qa 'game'
$snapshot=Join-Path $qa ('v120-'+[guid]::NewGuid().ToString('N'))
if((Get-Content -LiteralPath (Join-Path $game "lily's world XD_Data\app.info"))[0] -ne 'LilyCN_Test_02'){throw 'Use a fresh isolated QA copy'}
$marker=Join-Path $game 'BepInEx\plugins\LilyCN\install.json'
if(Test-Path -LiteralPath $marker){throw 'Not a fresh QA copy'}
$log=Join-Path $root 'out\installer-report.log'
Set-Content -LiteralPath $log -Value 'Windows PowerShell 5.1   Lily CN 1.2.0   isolated Steam Windows Mono 2.0' -Encoding utf8
function Write-LilyCheck([string]$msg){
    Add-Content -LiteralPath $log -Value "PASS $msg" -Encoding utf8
    Write-Output "PASS $msg"
}
function Invoke-LilyCase([string]$version,[string]$action,[bool]$refusal=$false){
    $script=Join-Path $root "release\LilyCN-$version\LilyCN.ps1"
    $response=& "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -File $script $action -GameDir $game -BackupRoot $snapshot 2>&1
    if(($LASTEXITCODE -eq 0) -eq $refusal){throw "Unexpected result, $version $action $response"}
    if($refusal){Write-LilyCheck "$version $action correctly rejected"}else{Write-LilyCheck "$version $action"}
}
function Get-LilyDirectoryState{
    foreach($f in Get-ChildItem -LiteralPath $game -File -Recurse -Force){
        $f.FullName.Substring($game.Length)+':'+(Get-FileHash -LiteralPath $f.FullName).Hash
    }
}
function Test-LilyState($prior,[string]$label){
    $diff=Compare-Object $prior (Get-LilyDirectoryState)
    if($diff){throw "Mismatch $label $($diff | Select-Object -First 3 | Out-String)"}
    Write-LilyCheck "$label ($($prior.Count) file hashes)"
}
function Test-LilyPayload([string]$version){
    $hashes=Get-Content -LiteralPath "$root\release\LilyCN-$version\payload\hashes.json" -Raw|ConvertFrom-Json
    foreach($p in $hashes.PSObject.Properties){
        if((Get-FileHash -LiteralPath "$game\BepInEx\plugins\LilyCN\$($p.Name)").Hash -ne $p.Value){throw "Wrong $version payload $($p.Name)"}
    }
    Write-LilyCheck "$version payload matches"
}
$initial=Get-LilyDirectoryState
if($initial.Count -ne 246){throw 'Expected 246 stock files in isolated copy'}
Invoke-LilyCase '1.1.0' 'Install'
Invoke-LilyCase '1.2.0' 'Verify'
$old=Get-LilyDirectoryState
Invoke-LilyCase '1.2.0' 'Update'
Test-LilyPayload '1.2.0'
Invoke-LilyCase '1.2.0' 'Verify'
Invoke-LilyCase '1.2.0' 'Update' $true
Invoke-LilyCase '1.2.0' 'UndoUpdate'
Test-LilyPayload '1.1.0'
Test-LilyState $old 'UndoUpdate restored original installation'
Invoke-LilyCase '1.2.0' 'Update'
Invoke-LilyCase '1.2.0' 'Uninstall'
Test-LilyState $initial 'Uninstall after update'
Invoke-LilyCase '1.2.0' 'Install'
Invoke-LilyCase '1.2.0' 'Install' $true
Test-LilyPayload '1.2.0'
Invoke-LilyCase '1.2.0' 'Verify'
& "$PSScriptRoot\smoke.ps1"
Write-LilyCheck 'Standalone launch without QA probe'
Move-Item -LiteralPath "$game\steam_appid.txt" -Destination "$snapshot\qa-only-id.txt"
Invoke-LilyCase '1.2.0' 'Uninstall'
Test-LilyState $initial 'Clean uninstall restored isolated baseline'
