using System;
using System.Text;
using System.Diagnostics;
using System.Windows.Automation;
using System.Threading;
using System.IO;
using System.Runtime.InteropServices;

// Launch the shipping file as an independent process. Never send input to
// another process or approve a prompt that isn't scoped to the QA directory.
internal static class LaunchChecks
{
    delegate bool Visit(IntPtr w,IntPtr data);
    [DllImport("user32.dll")]static extern bool EnumWindows(Visit callback,IntPtr data);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr w,out int id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder text,int count);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint m,IntPtr a,IntPtr b);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
    static Process app;
    static IntPtr Find(string title)
    {
        IntPtr result=IntPtr.Zero;
        EnumWindows((hwnd,p)=>{
            GetWindowThreadProcessId(hwnd,out int id);
            if(id!=app.Id)return true;
            var b=new StringBuilder(200);GetWindowText(hwnd,b,b.Capacity);
            if(b.ToString()!=title)return true;
            result=hwnd;SetWindowPos(hwnd,IntPtr.Zero,-21000,-21000,0,0,0x15);return false;
        },IntPtr.Zero);
        return result;
    }
    static void Wait(Func<bool> ready,string label)
    {
        var watch=Stopwatch.StartNew();
        while(!ready()){
            if(app.HasExited||watch.Elapsed.TotalSeconds>24)throw new Exception("FAIL "+label);
            Thread.Sleep(80);
        }
        Console.WriteLine("PASS "+label);
    }
    static AutomationElement window;
    static AutomationElement Control(string id)=>window.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,id));
    static string Field(string id)=>((ValuePattern)Control(id).GetCurrentPattern(ValuePattern.Pattern)).Current.Value;
    static void Click(string id)=>((InvokePattern)Control(id).GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    static void Check(bool b,string label){if(!b)throw new Exception("FAIL "+label);Console.WriteLine("PASS "+label);}
    static string Quoted(string p)=>"\""+p+"\"";
    static int Main(string[] args)
    {
        Console.OutputEncoding=Encoding.UTF8;
        IntPtr h=IntPtr.Zero;
        string test=Path.GetFullPath(@".private\setup-qa"),game=Path.Combine(test,"模拟游戏 ＆ 新玩家"),
            save=Path.Combine(test,"我的 存档","Saves"),store=Path.Combine(test,"交互测试备份");
        string marker=Path.Combine(game,@"BepInEx\plugins\LilyCN\install.json");
        try{
            if(File.Exists(marker)||!Directory.Exists(game)||!Directory.Exists(save))throw new Exception("Need clean fixtures");
            var target=Path.GetFullPath(args[0]);
            app=Process.Start(new ProcessStartInfo(target,"--game "+Quoted(game)+" --saves "+Quoted(save)+" --backup "+Quoted(store)){
                CreateNoWindow=true,UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden
            });
            Wait(()=>(h=Find("lily's world XD  ·  简体中文补丁"))!=IntPtr.Zero,"standalone GUI starts");
            window=AutomationElement.FromHandle(h);
            bool Ready(string id,string name)=>Control(id) is AutomationElement b&&b.Current.IsEnabled&&b.Current.Name==name;
            Wait(()=>Ready("Primary","安装补丁"),"clean setup ready");
            Check(Field("GameBox")==game && Field("SaveBox")==save && Field("BackupBox")==store,"isolated paths match exactly");
            void Confirm(string button,string title,bool accept){
                if(Field("GameBox")!=game||!Ready(button,title))throw new Exception("Unsafe target");
                Click(button);IntPtr q=IntPtr.Zero;
                Wait(()=>(q=Find(title))!=IntPtr.Zero,"confirmation for "+title);
                var dialog=AutomationElement.FromHandle(q);
                bool matches=false;
                foreach(AutomationElement el in dialog.FindAll(TreeScope.Descendants,Condition.TrueCondition)){
                    if(el.Current.Name.Contains(game)){matches=true;break;}
                }
                if(!matches)throw new Exception("Prompt is not for the isolated copy");
                PostMessage(q,0x111,(IntPtr)(accept?6:7),IntPtr.Zero);
                Wait(()=>Find(title)==IntPtr.Zero,"prompt closed");
            }
            Confirm("Primary","安装补丁",false);
            Check(!File.Exists(marker),"declined installation made no changes");
            Confirm("Primary","安装补丁",true);
            Wait(()=>File.Exists(marker)&&Ready("Primary","校验安装"),"install via primary button");
            Click("Primary");
            Wait(()=>Control("Message").Current.Name.Contains("通过校验"),"verify via primary button");
            Confirm("Remove","卸载补丁",true);
            Wait(()=>!File.Exists(marker)&&Ready("Primary","安装补丁"),"uninstall via GUI");
            PostMessage(h,16,IntPtr.Zero,IntPtr.Zero);
            Check(app.WaitForExit(5000)&&app.ExitCode==0,"standalone GUI exit");
            Console.WriteLine("COMPLETE launch");return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
        finally{
            if(app!=null&&!app.HasExited){
                foreach(var title in new[]{"安装补丁","卸载补丁"}){var q=Find(title);if(q!=IntPtr.Zero)PostMessage(q,16,IntPtr.Zero,IntPtr.Zero);}
                if(h!=IntPtr.Zero)PostMessage(h,16,IntPtr.Zero,IntPtr.Zero);
                if(!app.WaitForExit(3000))Console.WriteLine("Check isolated test PID "+app.Id);
            }
        }
    }
}
