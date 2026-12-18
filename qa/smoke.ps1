$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$test=Join-Path $root '.private\installQA\game'
if((Get-Content -LiteralPath (Join-Path $test "lily's world XD_Data\app.info"))[0] -ne 'LilyCN_Test_02'){throw 'No test profile'}
if(Get-Process -Name "lily's world XD" -ErrorAction SilentlyContinue){throw 'Game is already running'}
if(Test-Path "$test\BepInEx\LogOutput.log"){
    Move-Item -LiteralPath "$test\BepInEx\LogOutput.log" -Destination (Join-Path "$test\.." ("earlier-"+[guid]::NewGuid().ToString('N')+'.log'))
}
Set-Content -LiteralPath "$test\steam_appid.txt" -Value '3195580' -Encoding ascii
$p=Start-Process -FilePath "$test\lily's world XD.exe" -WorkingDirectory $test -WindowStyle Hidden -ArgumentList "-batchmode -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -silent-crashes -logFile ..\smoke.log" -PassThru
$limit=[DateTime]::UtcNow.AddSeconds(42)
while(!$p.HasExited -and [DateTime]::UtcNow -lt $limit){
    if(Test-Path -LiteralPath "$test\BepInEx\LogOutput.log"){
        if(Select-String -Path "$test\BepInEx\LogOutput.log" -Pattern 'scene=1 language=' -Quiet){break}
    }
    Start-Sleep -Milliseconds 300
}
if(!$p.HasExited){& "$PSScriptRoot\close.ps1" $p.Id}
if(!$p.WaitForExit(12000)){throw 'Close failed'}
"Smoke exit $($p.ExitCode)"
Copy-Item -LiteralPath "$test\BepInEx\LogOutput.log" -Destination "$test\..\release-test.log" -Force
Get-Content "$test\..\release-test.log" -Tail 12
if(!(Select-String -LiteralPath "$test\..\release-test.log" -SimpleMatch 'Loading [Lily CN 0.2.1]' -Quiet)){throw 'Expected Lily CN 0.2.1'}
Select-String -Path "$test\..\smoke.log" -Pattern 'Exception:|not found in the|Error  :|Failed to register'
if($p.ExitCode -ne 0 -or !(Select-String -Path "$test\..\release-test.log" -Pattern 'scene=1 language=' -Quiet)){throw 'Smoke did not reach menu'}
