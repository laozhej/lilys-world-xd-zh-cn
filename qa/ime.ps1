# Real input-method check (probe mode ime2). Starts the isolated copy windowed through
# run.ps1, switches that window to Microsoft Pinyin and types each stage's keys through
# the Windows input queue. This uses the desktop keyboard, so it first waits for the
# desktop to be idle and only ever sends a key while the game window is in front.
param([string]$Mode='ime2',[int]$Timeout=300,[int]$IdleSeconds=20,[int]$IdleLimit=900,[switch]$KeepMode)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$checks=Join-Path $root '.private\test\game\checks'
if($Mode -notmatch '^ime[0-9]$'){throw 'Expected an ime mode'}
Get-ChildItem -LiteralPath $checks -Filter "$Mode-*.txt" -ErrorAction SilentlyContinue | Remove-Item
Add-Type -AssemblyName System.Drawing
Add-Type -Namespace LilyQA -Name Ime -MemberDefinition @'
[StructLayout(LayoutKind.Sequential)] public struct LASTINPUT { public uint size; public uint time; }
[StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
[StructLayout(LayoutKind.Sequential)] public struct KEY { public ushort vk, scan; public uint flags, time; public System.IntPtr extra; }
[StructLayout(LayoutKind.Explicit, Size=40)] public struct INPUT { [FieldOffset(0)] public uint type; [FieldOffset(8)] public KEY key; }
[DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUT p);
[DllImport("kernel32.dll")] public static extern uint GetTickCount();
[DllImport("user32.dll")] public static extern System.IntPtr GetForegroundWindow();
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr h);
[DllImport("user32.dll")] public static extern bool PostMessage(System.IntPtr h, uint m, System.IntPtr w, System.IntPtr l);
[DllImport("user32.dll")] public static extern System.IntPtr SendMessage(System.IntPtr h, uint m, System.IntPtr w, System.IntPtr l);
[DllImport("user32.dll")] public static extern System.IntPtr GetKeyboardLayout(uint thread);
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(System.IntPtr h, out uint pid);
[DllImport("user32.dll")] public static extern bool GetWindowRect(System.IntPtr h, out RECT r);
[DllImport("imm32.dll")] public static extern System.IntPtr ImmGetDefaultIMEWnd(System.IntPtr h);
[DllImport("user32.dll", SetLastError=true)] public static extern uint SendInput(uint n, INPUT[] p, int size);
public static uint Idle() { var p=new LASTINPUT(); p.size=8; GetLastInputInfo(ref p); return GetTickCount()-p.time; }
public static bool Press(System.IntPtr window, ushort vk, ushort scan, bool down) {
  if(GetForegroundWindow()!=window) return false;
  var i=new INPUT[1]; i[0].type=1; i[0].key.vk=vk; i[0].key.scan=scan; i[0].key.flags=down?0u:2u;
  return SendInput(1,i,40)==1;
}
'@
$limit=(Get-Date).AddSeconds($IdleLimit)
while([LilyQA.Ime]::Idle() -lt $IdleSeconds*1000){
    if((Get-Date) -gt $limit){throw "Desktop was never idle for $IdleSeconds seconds; nothing was started"}
    Start-Sleep -Milliseconds 500
}
$previous=[LilyQA.Ime]::GetForegroundWindow()
$job=Start-Job -ScriptBlock { param($run,$mode,$timeout) & $run -Mode $mode -Timeout $timeout -Windowed } -ArgumentList (Join-Path $PSScriptRoot 'run.ps1'),$Mode,$Timeout
$scan=@{a=0x1E;b=0x30;c=0x2E;d=0x20;e=0x12;f=0x21;g=0x22;h=0x23;i=0x17;j=0x24;k=0x25;l=0x26;m=0x32;n=0x31;o=0x18;p=0x19;q=0x10;r=0x13;s=0x1F;t=0x14;u=0x16;v=0x2F;w=0x11;x=0x2D;y=0x15;z=0x2C}
$script:window=[IntPtr]::Zero
$script:original=[IntPtr]::Zero
function Tap([uint16]$vk,[uint16]$code){
    foreach($down in $true,$false){
        if(![LilyQA.Ime]::Press($script:window,$vk,$code,$down)){throw 'Game window lost the foreground; typing stopped'}
        Start-Sleep -Milliseconds 45
    }
    Start-Sleep -Milliseconds 60
}
function Focus-Game {
    if($script:window -eq [IntPtr]::Zero){$script:window=(Get-Process -Name "lily's world XD").MainWindowHandle}
    if([LilyQA.Ime]::GetForegroundWindow() -ne $script:window){
        [void](New-Object -ComObject WScript.Shell).AppActivate((Get-Process -Name "lily's world XD").Id)
        [void][LilyQA.Ime]::SetForegroundWindow($script:window)
        Start-Sleep -Milliseconds 500
    }
    if([LilyQA.Ime]::GetForegroundWindow() -ne $script:window){throw 'Could not bring the game window to the front'}
    $id=0
    $thread=[LilyQA.Ime]::GetWindowThreadProcessId($script:window,[ref]$id)
    $layout=[LilyQA.Ime]::GetKeyboardLayout($thread)
    if($script:original -eq [IntPtr]::Zero){$script:original=$layout}
    if(($layout.ToInt64() -band 0xFFFF) -ne 0x0804){
        [void][LilyQA.Ime]::PostMessage($script:window,0x50,[IntPtr]0,[IntPtr]0x08040804)
        # The first keys after a switch are lost while the input method starts.
        Start-Sleep -Milliseconds 2500
        $layout=[LilyQA.Ime]::GetKeyboardLayout($thread)
    }
    # Chinese conversion mode (IMC_SETOPENSTATUS, IMC_SETCONVERSIONMODE).
    $ime=[LilyQA.Ime]::ImmGetDefaultIMEWnd($script:window)
    # -KeepMode leaves the input method exactly as the switch made it, like a player's.
    if(!$KeepMode){
        [void][LilyQA.Ime]::SendMessage($ime,0x283,[IntPtr]6,[IntPtr]1)
        [void][LilyQA.Ime]::SendMessage($ime,0x283,[IntPtr]2,[IntPtr]1)
    }
    "layout=0x$($layout.ToInt64().ToString('X')) mode=$([LilyQA.Ime]::SendMessage($ime,0x283,[IntPtr]1,[IntPtr]0))"
}
function Save-Window([string]$name){
    $r=New-Object LilyQA.Ime+RECT
    [void][LilyQA.Ime]::GetWindowRect($script:window,[ref]$r)
    $bmp=New-Object Drawing.Bitmap ($r.right-$r.left),($r.bottom-$r.top)
    $g=[Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($r.left,$r.top,0,0,$bmp.Size)
    $bmp.Save("$checks\$Mode-$name-window.png",[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose();$bmp.Dispose()
}
$done=@{}
try{
    $until=(Get-Date).AddSeconds($Timeout)
    while($job.State -eq 'Running' -and (Get-Date) -lt $until){
        foreach($file in Get-ChildItem -LiteralPath $checks -Filter "$Mode-wait-*.txt"){
            $stage=$file.BaseName.Substring("$Mode-wait-".Length)
            if($done[$stage]){continue}
            $done[$stage]=$true
            $keys=Get-Content -LiteralPath $file.FullName -Raw
            try{
                "$stage $(Focus-Game)"
                Start-Sleep -Milliseconds 300
                foreach($m in [regex]::Matches($keys,'\{(\w+)\}|[a-z]')){
                    switch($m.Groups[1].Value){
                        'SPACE'{Tap 0x20 0x39}
                        'ENTER'{Start-Sleep -Milliseconds 250;Tap 0x0D 0x1C}
                        'SHOT'{Start-Sleep -Milliseconds 700;Save-Window $stage}
                        default{Tap ([uint16][char]$m.Value.ToUpperInvariant()) $scan[$m.Value]}
                    }
                }
            }catch{"$stage stopped: $_"}
            Start-Sleep -Milliseconds 500
            Set-Content -LiteralPath "$checks\$Mode-typed-$stage.txt" -Value 'typed'
        }
        Start-Sleep -Milliseconds 150
    }
}finally{
    if($script:window -ne [IntPtr]::Zero -and $script:original -ne [IntPtr]::Zero){
        [void][LilyQA.Ime]::PostMessage($script:window,0x50,[IntPtr]0,$script:original)
    }
    Wait-Job $job -Timeout 40 | Out-Null
    Receive-Job $job | Where-Object {$_ -match '^(Exit|Test PID)|FAIL|Exception|Timeout'}
    Remove-Job $job -Force
    if($previous -ne [IntPtr]::Zero){[void][LilyQA.Ime]::SetForegroundWindow($previous)}
}
Get-Content -LiteralPath "$checks\$Mode-assert.log"
Get-Content -LiteralPath "$checks\$Mode-bep.log" | Where-Object {$_ -match 'IME '}
