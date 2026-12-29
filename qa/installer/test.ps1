# Requires the previously verified local baseline. Only the QA copy is writable.
# Native UI tests use an interactive desktop. Keep the game closed during this run.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Set-Location -LiteralPath $root
$qa=[IO.Path]::GetFullPath((Join-Path $root '.private\setup-qa'))
$game="lily's world XD"
$baseline=Join-Path $root '.private\baseline\game'
$originals=Get-ChildItem -LiteralPath $baseline -Recurse -File -Force
if($originals.Count -ne 246 -or ($originals|Measure-Object -Property Length -Sum).Sum -ne 3043599686){throw 'Expected the original baseline'}
if(Get-Process -Name $game -ErrorAction SilentlyContinue){throw 'Close the game before QA'}
[void][IO.Directory]::CreateDirectory($qa)
if((Get-Item -LiteralPath $qa -Force).LinkType -or (Get-ChildItem -LiteralPath $qa -Recurse -Force -Attributes ReparsePoint)){throw 'Use a physical test directory'}
foreach($sample in '模拟游戏 ＆ 新玩家','旧版 升级','全量游戏'){
    $dest=Join-Path $qa $sample
    if(Test-Path -LiteralPath (Join-Path $dest 'BepInEx\plugins\LilyCN\install.json')){throw 'Prior test still installed'}
    $files=if($sample -eq '全量游戏'){$originals}else{$originals|Where-Object {$_.Name -in @("$game.exe",'Assembly-CSharp.dll','app.info')}}
    foreach($file in $files){
        $target=Join-Path $dest $file.FullName.Substring($baseline.Length+1)
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        if(!(Test-Path -LiteralPath $target)){[IO.File]::Copy($file.FullName,$target,$false)}
        if((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash){throw 'Fixture differs from baseline'}
    }
}
python -X utf8 tools/setup.py --qa
if($LASTEXITCODE){throw 'Build failed'}
$exe=(Get-Item -LiteralPath 'out/setup/LilyCN-0.4.0-Setup.exe').FullName
$report=[ordered]@{installedGame=[bool]$env:LILY_GAME;sha256=(Get-FileHash -LiteralPath $exe).Hash.ToLowerInvariant();bytes=(Get-Item -LiteralPath $exe).Length;checks=[ordered]@{};passed=0}
$fixtures=@{upgrade='1.1.0';upgrade120='1.2.0';upgrade121='1.2.1';upgrade122='1.2.2';upgrade021='0.2.1';upgrade022='0.2.2';upgrade030='0.3.0';upgrade031='0.3.1';chain='1.1.0'}
foreach($case in 'find','ui','ops','failure','full','upgrade','upgrade120','upgrade121','upgrade122','upgrade021','upgrade022','upgrade030','upgrade031','chain','launch'){
    if($fixtures.ContainsKey($case)){
        $version=$fixtures[$case]
        & "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -File ".\release\LilyCN-$version\LilyCN.ps1" Install -GameDir "$qa\旧版 升级" -BackupRoot "$qa\旧版备份"
        if($LASTEXITCODE){throw "Failed to stage $version"}
        if($case -eq 'chain'){
            & "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -File .\release\LilyCN-1.2.0\LilyCN.ps1 Update -GameDir "$qa\旧版 升级" -BackupRoot "$qa\旧版备份"
            if($LASTEXITCODE){throw 'Failed to stage a 1.1.0 to 1.2.0 update'}
        }
    }
    $file=Join-Path $qa "$case.log"
    if($case -eq 'launch'){
        & .\out\setup\LaunchChecks.exe $exe | Tee-Object -FilePath $file
    }elseif($case -eq 'ui'){
        # Without LILY_GAME (game not installed here) the window checks run, but detection of a live install does not.
        if(!$env:LILY_GAME){Write-Warning 'LILY_GAME is not set: detection of an installed game is not checked'}
        $expectedSave=Join-Path ([Environment]::GetFolderPath('UserProfile')) "AppData\LocalLow\SonderingEmily\$game\Saves"
        & .\out\setup\SetupChecks.exe $exe ui "$env:LILY_GAME" $expectedSave | Tee-Object -FilePath $file
    }else{
        & .\out\setup\SetupChecks.exe $exe $case | Tee-Object -FilePath $file
    }
    if($LASTEXITCODE -or !(Select-String -LiteralPath $file -Pattern "^COMPLETE $case" -Quiet)){throw "Failed $case"}
    $success=@(Get-Content -LiteralPath $file -Encoding utf8 |Where-Object {$_ -match '^PASS '})
    $report.checks[$case]=$success
    $report.passed+=$success.Count
}
if($report.sha256 -ne (Get-FileHash -LiteralPath $exe).Hash){throw 'Setup file changed during testing'}
$report|ConvertTo-Json -Depth 5|Set-Content -LiteralPath 'evidence/0.4.0/setup-tests.json' -Encoding utf8
"All $($report.passed) installer checks passed"
