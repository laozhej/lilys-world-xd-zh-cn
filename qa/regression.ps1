param([string[]]$Modes=@('proofShip2','proofplain2','layoutpagesShip2','layoutpagesShip4','layoutShipplain2','layoutShipplain4','layoutMore2','qaShip2','qaShip4','qaShip3','qaShip5','qaShip-en2','qaShip-en4','storeEnglish','pocShipRestart','pocShip','focusShip2','facesY2K','facesenglish','facesplain','feedback2','feedback4','feedbackplain2','feedbackplain4','keys2','keys4','assist2','assist4','assistpagesA2','assistpagesB2','assistpagesA4','assistlogin2','assistlogin4'))
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$game=Join-Path $root '.private\test\game'
$plain=Join-Path $game 'BepInEx\plugins\LilyCN\plain-fonts.txt'
$folder=Join-Path $game 'checks'
if((Get-Content -LiteralPath (Join-Path $game "lily's world XD_Data\app.info"))[0] -ne 'LilyCN_Test_02' -or (Test-Path -LiteralPath $plain)){throw 'Expected an isolated QA copy in normal mode'}
foreach($mode in $Modes){
    if($mode -notmatch '^[a-zA-Z0-9-]+$'){throw 'Invalid test mode'}
    $temp=$mode.Contains('plain')
    if($temp){[System.IO.File]::WriteAllText($plain,'QA')}
    try{
        & "$PSScriptRoot\run.ps1" -Mode $mode | Where-Object {$_ -match '^(Exit|Test PID)|FAIL|Exception'}
        $results=Get-Content -LiteralPath "$folder\$mode-assert.log"
        $bep=Get-Content -LiteralPath "$folder\$mode-bep.log"
        $errors=@($results|Where-Object {$_ -notmatch '^PASS '})
        $errors+=@($bep|Where-Object {$_ -match '^\[(Error|Fatal)\s+:|Truncated '})
        if(!($bep -match 'PROBE END') -or !$results -or $errors.Count){
            Write-Warning "$mode unexpected findings $errors"
        }else{Write-Output "$mode passed $(@($results).Count)"}
    }finally{
        if($temp -and (Test-Path -LiteralPath $plain) -and [IO.File]::ReadAllText($plain) -eq 'QA'){
            Move-Item -LiteralPath $plain -Destination (Join-Path $folder ($mode+'-'+[guid]::NewGuid().ToString('N')+'.flag'))
        }
    }
}
