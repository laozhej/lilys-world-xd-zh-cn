# Real keyboard check for the in-game language keys (probe mode keysreal2).
# Starts the isolated copy windowed through run.ps1, then answers each probe
# stage by posting WM_KEYDOWN/WM_KEYUP for F6, F7 or F8 to the game window. Posted
# messages reach the window without taking the desktop keyboard or focus.
param([string]$Mode='keysreal2',[int]$Timeout=240)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$checks=Join-Path $root '.private\test\game\checks'
if($Mode -notmatch '^keysreal[0-9]$'){throw 'Expected a keysreal mode'}
Get-ChildItem -LiteralPath $checks -Filter "$Mode-*.txt" -ErrorAction SilentlyContinue | Remove-Item
Add-Type -Namespace LilyQA -Name Win -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("user32.dll")]
public static extern bool PostMessage(System.IntPtr hWnd, uint msg, System.IntPtr wParam, System.IntPtr lParam);
'@
$job=Start-Job -ScriptBlock { param($run,$mode,$timeout) & $run -Mode $mode -Timeout $timeout -Windowed } -ArgumentList (Join-Path $PSScriptRoot 'run.ps1'),$Mode,$Timeout
function Send-Key([string]$key,[bool]$down){
    $vk=@{F6=0x75;F7=0x76;F8=0x77}[$key]; $scan=@{F6=0x40;F7=0x41;F8=0x42}[$key]
    $lp=1 -bor ($scan -shl 16)
    if(!$down){$lp=$lp -bor 0xC0000000}
    $hwnd=(Get-Process -Name "lily's world XD").MainWindowHandle
    if($hwnd -eq [IntPtr]::Zero){throw 'No game window'}
    [void][LilyQA.Win]::PostMessage($hwnd,$(if($down){0x100}else{0x101}),[IntPtr]$vk,[IntPtr][long]$lp)
    "$(Get-Date -Format HH:mm:ss.fff) $key $(if($down){'down'}else{'up'})"
}
$actions=[ordered]@{
    'peek-down'={Send-Key F8 $true}
    'peek-up'={Send-Key F8 $false}
    'switch-en'={Send-Key F7 $true; Start-Sleep -Milliseconds 120; Send-Key F7 $false}
    'switch-cn'={Send-Key F7 $true; Start-Sleep -Milliseconds 120; Send-Key F7 $false}
    'assist-on'={Send-Key F6 $true; Start-Sleep -Milliseconds 120; Send-Key F6 $false}
    'assist-off'={Send-Key F6 $true; Start-Sleep -Milliseconds 120; Send-Key F6 $false}
}
try{
    foreach($stage in $actions.Keys){
        $until=(Get-Date).AddSeconds($Timeout)
        while(!(Test-Path -LiteralPath "$checks\$Mode-wait-$stage.txt")){
            if((Get-Date) -gt $until -or $job.State -ne 'Running'){throw "Probe never reached $stage"}
            Start-Sleep -Milliseconds 200
        }
        Start-Sleep -Milliseconds 300
        & $actions[$stage]
        while(!(Test-Path -LiteralPath "$checks\$Mode-done-$stage.txt")){
            if((Get-Date) -gt $until -or $job.State -ne 'Running'){throw "Probe did not finish $stage"}
            Start-Sleep -Milliseconds 200
        }
    }
}finally{
    Wait-Job $job -Timeout ($Timeout+30) | Out-Null
    Receive-Job $job | Where-Object {$_ -match '^(Exit|Test PID)|FAIL|Exception|Timeout'}
    Remove-Job $job -Force
}
Get-Content -LiteralPath "$checks\$Mode-assert.log"
