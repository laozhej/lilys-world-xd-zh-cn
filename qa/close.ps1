param([int]$TestPid)
$proc=Get-Process -Id $TestPid -ErrorAction SilentlyContinue
if(!$proc){return}
$qaRoot=Split-Path -Parent $PSScriptRoot
if ($proc.Path -notin @("$qaRoot\.private\test\game\lily's world XD.exe","$qaRoot\.private\installQA\game\lily's world XD.exe")){throw 'Not the test copy'}
Add-Type -TypeDefinition @"
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class LilyQaWindow
{
    delegate bool Handler(IntPtr window,IntPtr data);
    [DllImport("user32")] static extern bool EnumWindows(Handler handler,IntPtr data);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr w,out uint pid);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,StringBuilder s,int n);
    [DllImport("user32")] static extern bool PostMessage(IntPtr w,uint msg,IntPtr p1,IntPtr p2);
    [DllImport("user32")] public static extern bool PostThreadMessage(int id,uint msg,IntPtr a,IntPtr b);
    public static void CloseTest(uint pid) {
        EnumWindows((w,d)=>{
            uint x; GetWindowThreadProcessId(w,out x);
            if(x==pid) {
                var s=new StringBuilder(256); GetClassName(w,s,256);
                if(s.ToString()=="UnityWndClass") Console.WriteLine("Close test window: "+PostMessage(w,16,IntPtr.Zero,IntPtr.Zero));
            }
            return true;
        },IntPtr.Zero);
    }
}
"@
[LilyQaWindow]::CloseTest($TestPid)
if(!$proc.WaitForExit(1800)){
    $main=$proc.Threads | Sort-Object StartTime | Select-Object -First 1
    [LilyQaWindow]::PostThreadMessage($main.Id,18,[IntPtr]::Zero,[IntPtr]::Zero)
}
$proc.WaitForExit(8500)
