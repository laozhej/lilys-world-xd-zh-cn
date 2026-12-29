using System;
using System.IO;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Runtime.InteropServices;

// This test harness loads the actual shipping winexe. It is never embedded
// or installed, and no unattended command-line actions exist in the GUI.
internal static class SetupChecks
{
    static Assembly asm;
    static string test;
    static object bundle,service;
    const string Game="lily's world XD", Plugin=@"BepInEx\plugins\LilyCN\";
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static Type T(string n)=>asm.GetType("LilySetup."+n,true);
    static object New(string n,params object[] args)=>Activator.CreateInstance(T(n),All & ~BindingFlags.Static,null,args,null);
    static object Invoke(object target,string n,params object[] args){
        try{return (target as Type??target.GetType()).GetMethod(n,All).Invoke(target is Type?null:target,args);}
        catch(TargetInvocationException e){throw e.InnerException;}
    }
    static object Field(object target,string n)=>target.GetType().GetField(n,All).GetValue(target);
    static void Set(object target,string n,object value)=>target.GetType().GetField(n,All).SetValue(target,value);
    static int passed;
    delegate bool Visit(IntPtr hwnd,IntPtr param);
    [DllImport("user32.dll")]static extern bool EnumThreadWindows(uint tid,Visit f,IntPtr p);
    [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr hwnd,StringBuilder text,int count);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int count);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr param,IntPtr l);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
    static void TestPicker(Window owner,string path,bool accept)
    {
        const string title="Lily CN QA • Native directory dialog";
        var thread=GetCurrentThreadId();int posted=0;
        using(var stop=new CancellationTokenSource()){
            var watch=Task.Run(()=>{
                var tick=Stopwatch.StartNew();
                while(!stop.IsCancellationRequested && tick.Elapsed.TotalSeconds<12){
                    EnumThreadWindows(thread,(h,p)=>{
                        var s=new StringBuilder(120);GetClassName(h,s,s.Capacity);
                        if(s.ToString()!="#32770")return true;
                        GetWindowText(h,s,s.Capacity);
                        if(s.ToString()!=title)return true;
                        SetWindowPos(h,IntPtr.Zero,-18000,-18000,0,0,0x15);
                        if(tick.Elapsed.TotalSeconds>6)PostMessage(h,16,IntPtr.Zero,IntPtr.Zero);
                        else if(tick.Elapsed.TotalMilliseconds>1200 && posted==0){
                            posted++;PostMessage(h,0x111,(IntPtr)(accept?1:2),IntPtr.Zero);
                        }
                        return true;
                    },IntPtr.Zero);
                    Thread.Sleep(20);
                }
            });
            var result=(string)Invoke(T("FolderPicker"),"Select",owner,title,path);
            stop.Cancel();watch.Wait();
            Check(posted>0&&(accept?String.Equals(result,path,StringComparison.OrdinalIgnoreCase):result==null),
                 accept?"native folder selection returned requested path":"native folder selection cancelled");
        }
    }
    static void Check(bool ok,string label){
        if(!ok)throw new InvalidOperationException("FAIL "+label);
        passed++;Console.WriteLine("PASS "+label);
    }
    static string Hash(string path)=>(string)Invoke(T("Storage"),"HashFile",path);
    static void Reject(Action f,string label){
        try{f();}catch(Exception e)when(e is IOException||e is InvalidDataException||e is OperationCanceledException||e is UnauthorizedAccessException){
            Check(true,label);return;
        }
        Check(false,label);
    }
    static object Run(string op,string game,string save,string backup,CancellationToken token=default,IProgress<object> progress=null){
        if(!Path.GetFullPath(game).StartsWith(test+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("QA sandbox only");
        var q=New("Request");Set(q,"Root",game);Set(q,"Saves",save);Set(q,"Store",backup);
        Set(q,"Action",Enum.Parse(T("Operation"),op));
        return Invoke(service,"Run",q,progress,token);
    }
    static void Pump(Func<bool> done){
        var clock=Stopwatch.StartNew();
        do{
            var frame=new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));
            Dispatcher.PushFrame(frame);Thread.Sleep(20);
            if(clock.Elapsed.TotalSeconds>25)throw new Exception("WPF test timeout");
        }while(!done());
    }
    static void Shot(Window window,string name)
    {
        window.UpdateLayout();
        var view=(FrameworkElement)window.Content;
        int w=(int)Math.Ceiling(view.ActualWidth),h=(int)Math.Ceiling(view.ActualHeight);
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bitmap.Render(view);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var f=File.Create(Path.Combine(test,name+".png")))png.Save(f);
        var scroll=(ScrollViewer)window.FindName("Scroll");
        Console.WriteLine($"Layout {name} {w}x{h} extra scroll={scroll.ScrollableHeight}");
    }
    static void TestUi(string game,string saves)
    {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var panel=New("Panel",bundle,Array.Empty<string>());
        var win=(Window)Field(panel,"Window");
        win.WindowStartupLocation=WindowStartupLocation.Manual;win.Top=-18000;win.Left=-18000;
        win.ShowInTaskbar=false;win.ShowActivated=false;win.Show();
        Button B(string n)=>(Button)win.FindName(n);
        TextBox F(string n)=>(TextBox)win.FindName(n);
        TextBlock L(string n)=>(TextBlock)win.FindName(n);
        Pump(()=>B("Primary").IsEnabled||L("Status").Text.StartsWith("请检查")||L("Status").Text.StartsWith("未找到")||L("Status").Text.StartsWith("检测到多个"));
        Console.WriteLine(L("Status").Text+" -- "+L("GameNote").Text);
        Shot(win,"installed");
        if(!String.IsNullOrEmpty(game)){
            Check(F("GameBox").Text.Equals(game,StringComparison.OrdinalIgnoreCase),"game autodetected");
            Check(F("SaveBox").Text.Equals(saves,StringComparison.OrdinalIgnoreCase),"save autodetected");
            Check(B("Primary").IsEnabled&&B("Primary").Content.ToString()=="更新补丁" &&
                L("Status").Text=="可从 0.3.1 升级至 0.4.0","existing 0.3.1 recognized");
            Check(B("Undo").IsVisible && B("Remove").IsVisible,"existing upgrade and uninstall available");
            // The auto-detected Steam installation is a read-only fixture.
            // Only verification is allowed. Upgrades run under .private below.
            Check(B("Verify").IsVisible && B("Verify").IsEnabled,"separate verification available");
            var installed=State(Path.Combine(game,Plugin.TrimEnd('\\')));
            win.Dispatcher.BeginInvoke(new Action(()=>B("Verify").RaiseEvent(new RoutedEventArgs(Button.ClickEvent))));
            Pump(()=>!(bool)Field(panel,"busy") && B("Primary").IsEnabled);
            Console.WriteLine(L("Message").Text);
            Check(L("Message").Text.Contains("通过校验"),"actual verification button");
            Check(Same(installed,State(Path.Combine(game,Plugin.TrimEnd('\\')))),"live installation unchanged");
        }
        TestPicker(win,Path.Combine(test,"我的 存档","Saves"),true);
        TestPicker(win,Path.Combine(test,"模拟游戏 ＆ 新玩家"),false);
        Invoke(panel,"Populate",Array.Empty<string>(),Array.Empty<string>());
        Invoke(panel,"Inspect",false);
        Pump(()=>L("Status").Text.StartsWith("未找到")||L("Status").Text.StartsWith("检测到多个"));
        Check(B("GamePick").IsEnabled && B("SavePick").IsEnabled&&!B("Primary").IsEnabled,"missing paths allow manual picker");
        F("SaveBox").Clear();
        var skip=(CheckBox)win.FindName("Skip");
        Check(skip.IsVisible,"fresh user can declare no saves");
        Shot(win,"picker");
        var other=Path.Combine(test,"模拟游戏 ＆ 新玩家");
        if(Directory.Exists(other)){
            F("GameBox").Text=Path.Combine(other,Game+".exe");
            Pump(()=>L("Status").Text=="已找到游戏，可以安装");
            Check(!B("Primary").IsEnabled,"missing saves require a choice");
            skip.IsChecked=true;skip.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            Check(B("Primary").IsEnabled&&!F("SaveBox").IsEnabled,"first play option enabled");
            skip.IsChecked=false;skip.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            F("SaveBox").Text=Path.Combine(test,"我的 存档","Saves");
            F("BackupBox").Text=Path.Combine(test,"备份区");
            Pump(()=>B("Primary").IsEnabled);
            Check(B("Primary").Content.ToString()=="安装补丁"&&F("GameBox").Text==other,"manual executable selection");
            Shot(win,"fresh");
            win.Width=570;win.Height=490;
            Pump(()=>win.ActualWidth<600);Shot(win,"narrow");
            Invoke(panel,"Populate",new[]{other,game},new[]{saves,Path.Combine(test,"我的 存档","Saves")});
            Invoke(panel,"Inspect",false);
            Check(((ComboBox)win.FindName("Games")).IsVisible && ((ComboBox)win.FindName("Saves")).IsVisible &&
                  !B("Primary").IsEnabled,"multiple candidates require explicit choice");
        }
        win.Close();app.Shutdown();
    }
    static void LocationsTests()
    {
        // A first-edition receipt has two plugin files and is uninstall-only.
        var first=New("Receipt");
        var record=New("Record");
        Set(record,"rel",Plugin+"LilyCN.dll");
        Set(record,"sha","2fabc11cf9a4637f70050659acd9b711425aa76665dbd06bcacb99a0d1e54be1");
        var records=Array.CreateInstance(T("Record"),1);
        records.SetValue(record,0);
        Set(first,"files",records);
        Check((string)Invoke(first,"get_DisplayVersion")=="0.1.0（原标 1.0.0）" &&
              !(bool)Invoke(first,"get_CanUpdate"),"first edition 0.1.0 recognized without direct upgrade");
        var loc=T("Locations");string library=Path.Combine(test,"其他 磁盘 [1] & 用户's 游戏");
        string steam=Path.Combine(test,"模拟 Steam");
        string target=Path.Combine(library,"steamapps","common","自定义目录");
        Directory.CreateDirectory(Path.Combine(steam,"steamapps"));
        Directory.CreateDirectory(Path.Combine(target,Game+@"_Data\Managed"));
        File.WriteAllText(Path.Combine(target,Game+".exe"),"");
        File.WriteAllText(Path.Combine(target,Game+@"_Data\Managed\Assembly-CSharp.dll"),"");
        File.WriteAllText(Path.Combine(target,Game+@"_Data\app.info"),"SonderingEmily");
        string vdf=Path.Combine(steam,"steamapps","libraryfolders.vdf");
        string acf=Path.Combine(library,"steamapps","appmanifest_3195580.acf");
        File.WriteAllText(acf,"\"AppState\"\n{\n\"appid\" \"3195580\"\n\"installdir\" \"自定义目录\"\n}");
        Func<string[]> find=()=>(string[])Invoke(loc,"FindGames",new[]{steam},new string[0]);
        File.WriteAllText(vdf,"\"libraryfolders\"\n{\n\"1\"\n{\n\"path\" \""+library.Replace("\\","\\\\")+"\"\n}\n}");
        Check(find().SequenceEqual(new[]{target}),"Steam multi-library VDF / custom manifest folder");
        File.WriteAllText(vdf,"\"LibraryFolders\" {\"2\" \""+library.Replace('\\','/')+"\"}");
        Check(find().SequenceEqual(new[]{target}),"legacy VDF / forward slashes");
        Check(((string[])Invoke(loc,"FindGames",new[]{steam},new[]{target,target})).Length==1,"deduplicated game candidate");
        File.WriteAllText(acf,"\"appid\" \"3195580\" \"installdir\" \"..\\\\escape\"");
        Check(find().Length==0,"invalid manifest rejected");
        Check(((string[])Invoke(loc,"FindSaves",(object)new[]{Path.Combine(test,"missing")})).Length==0,"new player has no save folder");
        string custom=Path.Combine(test,"我的 存档","Saves");Directory.CreateDirectory(custom);
        File.WriteAllText(Path.Combine(custom,"例子.es3"),"qa-only-save",Encoding.UTF8);
        Check((string)Invoke(loc,"SaveRoot",Path.Combine(custom,"例子.es3"))==custom,"custom save file selection");
        string legacy=Path.Combine(test,Game);Directory.CreateDirectory(Path.Combine(legacy,"Saves"));
        Check((string)Invoke(loc,"SaveRoot",Path.Combine(legacy,"Saves"))==legacy,"includes legacy game save siblings");
        Reject(()=>Invoke(loc,"ValidateGame",target),"wrong game build blocked");
        Reject(()=>Invoke(loc,"SaveRoot",steam),"unrelated directory blocked");
        Reject(()=>Invoke(loc,"SaveRoot",Path.GetPathRoot(test)),"drive root blocked");
        Reject(()=>Invoke(loc,"Child",test,@"..\escape"),"unsafe relative path blocked");
        Reject(()=>Invoke(loc,"Normalize",@"\\unknown\public"),"remote path blocked");
    }
    static Dictionary<string,string> State(string root)=>Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)
        .ToDictionary(x=>x.Substring(root.Length+1),Hash,StringComparer.OrdinalIgnoreCase);
    static bool Same(Dictionary<string,string> a,Dictionary<string,string> b)=>a.Count==b.Count&&a.All(x=>b.TryGetValue(x.Key,out string h)&&x.Value==h);
    static void TestOps()
    {
        string game=Path.Combine(test,"模拟游戏 ＆ 新玩家"),save=Path.Combine(test,"我的 存档","Saves"),store=Path.Combine(test,"备份区");
        string marker=Path.Combine(game,Plugin+"install.json"),dll=Path.Combine(game,Plugin+"LilyCN.dll");
        var baseFiles=State(game);
        Check(!File.Exists(marker),"original clean");
        Reject(()=>Run("Install",game,save,Path.Combine(game,"backup")),"nested game backup blocked");
        Reject(()=>Run("Install",game,save,Path.Combine(save,"backup")),"nested save backup blocked");
        Reject(()=>Run("Install",game,game,store),"game as save source blocked");
        Reject(()=>Run("Install",game,save,store,new CancellationToken(true)),"cancellation");
        Check(Same(baseFiles,State(game)),"preflight leaves game unchanged");
        var result=Run("Install",game,save,store);
        string snap=(string)Field(result,"Backup");
        Check(File.Exists(marker)&&File.Exists(dll),"fresh install");
        Check(Same(State(save),State(Path.Combine(snap,"save"))),"manual saves backup exact");
        Check(Same(baseFiles,State(Path.Combine(snap,"game"))),"full game backup exact");
        Check(Hash(marker)==Hash(Path.Combine(snap,"install.json")),"receipts match");
        Run("Verify",game,save,store);Check(true,"new installation verified");
        Reject(()=>Run("Install",game,save,store),"repeated install blocked");
        Reject(()=>Run("UndoUpdate",game,save,store),"fresh rollback blocked");
        var old=File.ReadAllBytes(dll);
        File.AppendAllText(dll,"QA");
        Reject(()=>Run("Verify",game,save,store),"changed DLL detected");
        Reject(()=>Run("Uninstall",game,save,store),"changed DLL preserved");
        File.WriteAllBytes(dll,old);
        var userFile=Path.Combine(save,"新增.es3");File.WriteAllText(userFile,"updated progress");
        Run("Uninstall",game,save,store);
        Check(File.ReadAllText(userFile)=="updated progress","player progress preserved");
        Check(Same(baseFiles,State(game)),"all original game files restored");
    }
    static void TestUpgrade(string version, string displayVersion, bool chain=false){
        var game=Path.Combine(test,"旧版 升级");
        var save=Path.Combine(test,"我的 存档","Saves");var store=Path.Combine(test,"旧版备份");
        var old=State(game);
        var originalSave=State(save);
        Check(Hash(Path.Combine(game,Plugin+"LilyCN.dll"))==Hash(Path.Combine("release","LilyCN-"+version,"payload","LilyCN.dll")),
            "valid "+version+" fixture");
        Run("Verify",game,save,store);
        var result=Run("Update",game,save,store);
        Check(Same(old,State(Path.Combine((string)Field(result,"Backup"),"game"))),"previous installation backed up");
        Check(Hash(Path.Combine(game,Plugin+"LilyCN.dll"))==Hash(Path.Combine("out","LilyCN.dll")) &&
              Hash(Path.Combine(game,Plugin+"zh-CN.json"))==Hash(Path.Combine("out","zh-CN.json")),
              "updated "+version+" to current plugin and translations");
        Run("Verify",game,save,store);
        Reject(()=>Run("Update",game,save,store),"repeated update rejected");
        var undo=Run("UndoUpdate",game,save,store);
        Check(Same(old,State(game))&&((string)Field(undo,"Text")).Contains("已恢复 "+displayVersion+"。"),"exact undo to "+displayVersion);
        if(chain){
            var prior=Run("UndoUpdate",game,save,store);
            Check(((string)Field(prior,"Text")).Contains("0.1.1（原标 1.1.0）"),"second rollback restores original version");
            Run("Verify",game,save,store);
            Run("Uninstall",game,save,store);
            Check(Same(originalSave,State(save)),"chained rollbacks preserve saves");
            return;
        }
        Run("Update",game,save,store);
        Run("Uninstall",game,save,store);
        Check(!File.Exists(Path.Combine(game,Plugin+"install.json"))&&!File.Exists(Path.Combine(game,"winhttp.dll")),"update then uninstall");
        Check(Same(originalSave,State(save)),"upgrade and uninstall preserve saves");
    }
    sealed class Observer:IProgress<object>
    {
        public Action<int> Tick;
        public int Last;
        public void Report(object value){
            var p=(int)Field(value,"Percent");
            if(p<Last)throw new Exception("Non-monotone progress");
            Last=p;Tick?.Invoke(p);
        }
    }
    static void TestFull(){
        string game=Path.Combine(test,"全量游戏"),save=Path.Combine(test,"我的 存档","Saves"),store=Path.Combine(test,"整包备份");
        var files=State(game);
        Check(files.Count==246 && files.Keys.Sum(n=>new FileInfo(Path.Combine(game,n)).Length)==3043599686L,"full Windows installation baseline");
        var ct=new CancellationTokenSource();
        var report=new Observer{Tick=p=>{if(p>=8)ct.Cancel();}};
        int n=Directory.Exists(store)?Directory.GetDirectories(store).Length:0;
        Reject(()=>Run("Install",game,save,store,ct.Token,report),"cancel during streaming backup");
        Check(report.Last>=8 && Directory.GetDirectories(store).Length==n&&!File.Exists(Path.Combine(game,Plugin+"install.json")),"no partial backup after cancellation");
        var progress=new Observer();
        var result=Run("Install",game,save,store,default,progress);
        string snap=(string)Field(result,"Backup");
        Check(Same(files,State(Path.Combine(snap,"game"))),"all 246 files backed up and compared independently");
        Check(progress.Last==100 && Same(State(save),State(Path.Combine(snap,"save"))),"backup progress complete and saves verified");
        Run("Verify",game,save,store);
        Check(true,"full verification");
        Run("Uninstall",game,save,store);
        Check(Same(files,State(game)),"all 246 files unchanged after uninstall");
    }
    static void TestFailure(){
        string game=Path.Combine(test,"模拟游戏 ＆ 新玩家"),save=Path.Combine(test,"我的 存档","Saves"),store=Path.Combine(test,"冲突备份");
        var files=State(game);string conflict=Path.Combine(game,Plugin+"zh-CN.json");
        var report=new Observer{Tick=p=>{
            if(p==91){Directory.CreateDirectory(Path.GetDirectoryName(conflict));File.WriteAllText(conflict,"QA concurrent file");}
        }};
        Reject(()=>Run("Install",game,save,store,default,report),"new file appeared during install");
        Check(report.Last==91&&File.ReadAllText(conflict)=="QA concurrent file","unrelated file preserved");
        File.Move(conflict,Path.Combine(test,Guid.NewGuid().ToString("N")+".fixture"));
        Check(Same(files,State(game)),"rollback after partial writes");
        var l=(IDictionary)Field(bundle,"Loader");
        foreach(DictionaryEntry e in l){
            var path=Path.Combine(game,(string)e.Key);
            Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,(byte[])e.Value);
        }
        var existing=State(game);
        Run("Install",game,save,store);
        Run("Verify",game,save,store);
        Run("Uninstall",game,save,store);
        Check(Same(existing,State(game)),"pre-existing BepInEx preserved");
        foreach(DictionaryEntry e in l){
            var path=Path.Combine(game,(string)e.Key);
            File.Move(path,Path.Combine(test,Guid.NewGuid().ToString("N")+".fixture"));
        }
        var empty=(string)Invoke(T("Storage"),"Snapshot",game,null,store,null,CancellationToken.None);
        Check(!Directory.Exists(Path.Combine(empty,"save"))&&Same(files,State(Path.Combine(empty,"game"))),"fresh user snapshot without saved game");
    }
    [STAThread]static int Main(string[] args){
        try{
            Console.OutputEncoding=Encoding.UTF8;
            asm=Assembly.LoadFrom(Path.GetFullPath(args[0]));
            test=Path.GetFullPath(@".private\setup-qa");
            Directory.CreateDirectory(test);
            bundle=New("Package");service=New("Maintenance",bundle);
            Check(((IDictionary)Field(bundle,"Plugin")).Count==6,"embedded payload and checksum");
            Check(((IDictionary)Field(bundle,"Loader")).Count==21,"embedded BepInEx files");
            switch(args[1]){
                case "ui":TestUi(args.Length>2?args[2]:"",args.Length>3?args[3]:"");break;
                case "find":LocationsTests();break;
                case "ops":TestOps();break;
                case "upgrade":TestUpgrade("1.1.0","0.1.1（原标 1.1.0）");break;
                case "upgrade120":TestUpgrade("1.2.0","0.2.0（原标 1.2.0）");break;
                case "upgrade121":TestUpgrade("1.2.1","内测版 1.2.1");break;
                case "upgrade122":TestUpgrade("1.2.2","内测版 1.2.2");break;
                case "upgrade021":TestUpgrade("0.2.1","0.2.1");break;
                case "upgrade022":TestUpgrade("0.2.2","0.2.2");break;
                case "upgrade030":TestUpgrade("0.3.0","0.3.0");break;
                case "upgrade031":TestUpgrade("0.3.1","0.3.1");break;
                case "chain":TestUpgrade("1.2.0","0.2.0（原标 1.2.0）",true);break;
                case "full":TestFull();break;
                case "failure":TestFailure();break;
                default:throw new Exception("Invalid test");
            }
            Console.WriteLine("COMPLETE "+args[1]+" "+passed);return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
