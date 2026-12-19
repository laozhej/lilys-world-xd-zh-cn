using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;
using static LilySetup.Locations;

[assembly: AssemblyTitle("lily's world XD 简体中文补丁安装器")]
[assembly: AssemblyProduct("Lily CN")]
[assembly: AssemblyDescription("Steam Windows 2.0 简体中文补丁")]
[assembly: AssemblyVersion("0.2.2.0")]
[assembly: AssemblyFileVersion("0.2.2.0")]
[assembly: AssemblyInformationalVersion("0.2.2")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]
namespace LilySetup
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try{
                var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
                var panel=new Panel(new Package(),args);
                return app.Run(panel.Window);
            }catch(Exception ex){
                MessageBox.Show("无法启动安装器。\n"+ex.GetBaseException().Message,"Lily CN",MessageBoxButton.OK,MessageBoxImage.Error);
                return 1;
            }
        }
    }

    internal sealed class Panel
    {
        internal readonly Window Window;
        readonly Maintenance service;
        readonly Package package;
        readonly TextBox game,save,backup;
        readonly TextBlock status,message,gameNote,saveNote,backupNote;
        readonly ComboBox games,saves;
        readonly CheckBox skip;
        readonly Button main,open,undo,remove,verify,detect,cancel,savePick,backupPick;
        readonly ProgressBar bar;
        readonly DispatcherTimer debounce;
        readonly string[] args;
        Operation? requested;
        Operation action;
        Receipt info;
        string currentBackup,validGame;
        bool scanning,busy,changing,started,canCancel,closed;
        int generation;
        CancellationTokenSource source;

        T Get<T>(string key) where T:class=>Window.FindName(key) as T ?? throw new InvalidDataException("缺少控件 "+key);
        static Visibility Show(bool visible)=>visible?Visibility.Visible:Visibility.Collapsed;
        static Brush Ink(string color)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        static string Title(Operation action)
        {
            switch(action){
                case Operation.Update:return "更新补丁";
                case Operation.Verify:return "校验安装";
                case Operation.UndoUpdate:return "撤销升级";
                case Operation.Uninstall:return "卸载补丁";
                default:return "安装补丁";
            }
        }
        internal Panel(Package package,string[] args)
        {
            this.package=package;this.args=args;
            service=new Maintenance(package);
            using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("Window.xaml"))
                Window=(Window)XamlReader.Load(data);
            Window.Height=Math.Min(Window.Height,Math.Max(Window.MinHeight,SystemParameters.WorkArea.Height-36));
            Window.Width=Math.Min(Window.Width,Math.Max(Window.MinWidth,SystemParameters.WorkArea.Width-28));
            game=Get<TextBox>("GameBox");save=Get<TextBox>("SaveBox");backup=Get<TextBox>("BackupBox");
            status=Get<TextBlock>("Status");message=Get<TextBlock>("Message");
            gameNote=Get<TextBlock>("GameNote");saveNote=Get<TextBlock>("SaveNote");backupNote=Get<TextBlock>("BackupNote");
            skip=Get<CheckBox>("Skip");main=Get<Button>("Primary");open=Get<Button>("OpenBackup");
            undo=Get<Button>("Undo");remove=Get<Button>("Remove");verify=Get<Button>("Verify");
            detect=Get<Button>("Detect");cancel=Get<Button>("Cancel");bar=Get<ProgressBar>("Progress");
            savePick=Get<Button>("SavePick");backupPick=Get<Button>("BackupPick");
            games=Get<ComboBox>("Games");saves=Get<ComboBox>("Saves");
            Get<TextBlock>("VersionText").Text="v"+Assets.Version;
            debounce=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(410)};
            debounce.Tick+=async (_,__)=>{debounce.Stop();await Inspect();};
            Window.Loaded+=async (_,__)=>{if(!started){started=true;await Detect(true);}};
            Window.Closing+=(_,e)=>{
                if(busy){
                    e.Cancel=true;
                    if(canCancel)Cancel();
                    else MessageBox.Show(Window,"正在完成文件校验，请稍候。","Lily CN",MessageBoxButton.OK,MessageBoxImage.Information);
                }
            };
            Window.Closed+=(_,__)=>{closed=true;debounce.Stop();};
            Get<Button>("GamePick").Click+=(_,__)=>Browse(game,"选择包含 "+Exe+" 的游戏目录");
            savePick.Click+=(_,__)=>Browse(save,"选择 Saves 或含有 .es3 的存档目录");
            backupPick.Click+=(_,__)=>Browse(backup,"选择用于新建备份的目录");
            Get<Button>("About").Click+=(_,__)=>About();
            games.SelectionChanged+=(_,__)=>{if(!changing && games.SelectedItem is string s)game.Text=s;};
            saves.SelectionChanged+=(_,__)=>{if(!changing && saves.SelectedItem is string s)save.Text=s;};
            game.TextChanged+=(_,__)=>{
                if(changing||busy)return;
                generation++;validGame=null;info=null;currentBackup=null;
                status.Text="检查所选游戏目录…";
                gameNote.Text="请选包含 "+Exe+" 的文件夹。";
                status.Foreground=Ink("#564A82");
                debounce.Stop();debounce.Start();Controls();
            };
            save.TextChanged+=(_,__)=>{if(!changing){skip.IsChecked=false;SaveStatus();Controls();}};
            backup.TextChanged+=(_,__)=>{if(!changing)Controls();};
            skip.Click+=(_,__)=>{SaveStatus();Controls();};
            detect.Click+=async (_,__)=>await Detect(false);
            main.Click+=async (_,__)=>await Execute(action);
            undo.Click+=async (_,__)=>await Execute(Operation.UndoUpdate);
            verify.Click+=async (_,__)=>await Execute(Operation.Verify);
            remove.Click+=async (_,__)=>await Execute(Operation.Uninstall);
            cancel.Click+=(_,__)=>Cancel();
            open.Click+=(_,__)=>{
                try{
                    if(!Directory.Exists(currentBackup))throw new DirectoryNotFoundException("找不到这份备份。");
                    RejectLinks(currentBackup);
                    Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
                        "\""+Normalize(currentBackup)+"\""){UseShellExecute=false});
                }catch(Exception e){Message(e.Message,true);}
            };
            foreach(var field in new[]{game,save,backup}){
                field.PreviewDragOver+=(_,e)=>{
                    e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
                    e.Handled=true;
                };
                field.PreviewDrop+=(_,e)=>{
                    e.Handled=true;
                    if(field.IsReadOnly||busy||scanning)return;
                    if(e.Data.GetData(DataFormats.FileDrop) is string[] f && f.Length==1){
                        string v=f[0];
                        if(File.Exists(v)&&((field==game&&Equal.Equals(Path.GetFileName(v),Exe))||
                           (field==save&&Equal.Equals(Path.GetExtension(v),".es3"))))v=Path.GetDirectoryName(v);
                        field.Text=v;
                    }
                };
                field.GotKeyboardFocus+=(_,__)=>field.SelectAll();
                field.TextChanged+=(_,__)=>field.ToolTip=field.Text;
            }
        }
        void Message(string text,bool error=false)
        {
            message.Text=text;message.Foreground=Ink(error?"#9E274E":"#504875");
        }
        void Browse(TextBox box,string title)
        {
            try{
                var choice=FolderPicker.Select(Window,title,box.Text);
                if(!String.IsNullOrEmpty(choice))box.Text=choice;
            }catch(Exception e){Message("无法打开文件夹选择器，可直接粘贴路径。"+e.Message,true);}
        }
        static void SelectList(ComboBox combo,string[] items)
        {
            combo.ItemsSource=items;combo.SelectedIndex=-1;combo.Visibility=Show(items.Length>1);
        }
        void SaveStatus()
        {
            bool none=skip.IsChecked==true;
            save.IsEnabled=!none;savePick.IsEnabled=!none;
            save.ToolTip=save.Text;
            saveNote.Foreground=Ink("#6F6B87");
            if(none){saveNote.Text="未生成存档时只备份游戏和已有偏好设置。";return;}
            if(String.IsNullOrWhiteSpace(save.Text)){
                saveNote.Text=saves.Items.Count>1?"检测到多个存档位置，请从列表选择。":
                    skip.Visibility==Visibility.Visible?"未找到存档。请选择 Saves 文件夹，或确认首次游玩尚无存档。":
                    "请重新识别，或手动选择一个存档文件夹。";
                saveNote.Foreground=Ink("#905419");return;
            }
            saveNote.Text="仅用于备份，不会改变原存档位置。也可拖入 .es3 存档文件。";
        }
        async Task Detect(bool initial)
        {
            if(busy||scanning)return;
            scanning=true;generation++;debounce.Stop();requested=null;
            status.Text="正在识别 Steam 游戏库与存档…";status.Foreground=Ink("#564A82");
            Get<StackPanel>("Inputs").IsEnabled=false;Controls();
            try{
                var state=await Task.Run(()=>new{Roots=DetectGames(),Saves=FindSaves(SaveRoots())});
                if(closed)return;
                Populate(state.Roots,state.Saves);changing=true;
                if(initial){
                    for(int i=0;i<args.Length;i++){
                        string key=args[i].ToLowerInvariant().TrimStart('-','/');
                        if(key=="action" && i+1<args.Length){
                            if(Enum.TryParse(args[++i],true,out Operation preset)&&Enum.IsDefined(typeof(Operation),preset))requested=preset;
                        }else if((key=="game"||key=="gamedir")&&i+1<args.Length)game.Text=args[++i];
                        else if((key=="saves"||key=="savedir")&&i+1<args.Length)save.Text=args[++i];
                        else if((key=="backup"||key=="backuproot")&&i+1<args.Length)backup.Text=args[++i];
                        else if(i==0||i==2)game.Text=args[i];
                    }
                }
                SaveStatus();
            }catch(Exception){
                changing=true;game.Text="";save.Text="";backup.Text=DefaultBackup;
                skip.Visibility=Visibility.Visible;SaveStatus();
            }finally{
                changing=false;scanning=false;
                Get<StackPanel>("Inputs").IsEnabled=true;
            }
            if(!closed)await Inspect();
        }
        void Populate(string[] roots,string[] saveDirs)
        {
            changing=true;
            try{
                SelectList(games,roots);SelectList(saves,saveDirs);
                game.Text=roots.Length==1?roots[0]:"";
                save.Text=saveDirs.Length==1?saveDirs[0]:"";
                backup.Text=DefaultBackup;skip.IsChecked=false;skip.Visibility=Show(saveDirs.Length==0);
                SaveStatus();
            }finally{changing=false;}
        }
        async Task Inspect(bool preserve=false)
        {
            int token=++generation;
            string input=game.Text;
            validGame=null;info=null;currentBackup=null;
            status.Foreground=Ink("#564A82");Controls();
            if(!preserve)Message("安装或更新前，请先退出游戏。");
            if(String.IsNullOrWhiteSpace(input)){
                status.Text=games.Items.Count>1?"检测到多个游戏目录，请从列表选择":"未找到游戏，请手动选择目录";
                gameNote.Text="请选择包含 "+Exe+" 的文件夹，或将游戏 EXE 拖到输入框。";
                return;
            }
            try{
                var result=await Task.Run(()=>service.Inspect(input));
                if(closed||token!=generation)return;
                validGame=GameFolder(input);info=result;
                changing=true;
                game.Text=validGame;game.ToolTip=validGame;
                if(info!=null){
                    currentBackup=Normalize(info.backup);backup.Text=Path.GetDirectoryName(currentBackup);
                    if(String.IsNullOrWhiteSpace(save.Text)&&!String.IsNullOrWhiteSpace(info.saveSource)&&Directory.Exists(info.saveSource)&&
                        !SaveRoots().Contains(info.saveSource,Equal)&&!args.Any(x=>x.ToLowerInvariant().Contains("save"))){
                        save.Text=info.saveSource;skip.IsChecked=false;SaveStatus();
                    }
                }
                backup.ToolTip=backup.Text;
                changing=false;
                status.Foreground=Ink("#26695D");
                status.Text=info==null?"已找到游戏，可以安装":info.Version==Assets.Version?"已安装最新版  "+Assets.Version:
                    info.CanUpdate?"可从 "+info.DisplayVersion+" 升级至 "+Assets.Version:"已安装 "+info.DisplayVersion;
                gameNote.Text="已验证 Steam Windows 版 2.0，游戏文件与支持的版本一致。";
                if(info!=null && !preserve)
                    Message(info.Version==Assets.Version?"可校验已安装的文件。通过 Steam 启动游戏即可使用中文。":
                        info.Version=="0.1.0"?"请先卸载首版 0.1.0（原标 1.0.0），再安装新版。":"本版采用新的版本编号。更新会保留存档和语言选项，可在此撤销升级。");
            }catch(Exception e){
                if(token!=generation||closed)return;
                status.Text="请检查游戏目录";status.Foreground=Ink("#9E274E");
                gameNote.Text=e.GetBaseException().Message;
            }finally{
                changing=false;
                if(token==generation)Controls();
            }
        }
        void Controls()
        {
            bool ready=validGame!=null&&!scanning&&!busy;
            bool installed=info!=null;
            bool upgradable=installed&&info.CanUpdate;
            bool canUndo=installed && !String.IsNullOrEmpty(info.previousBackup);
            action=!installed?Operation.Install:upgradable?Operation.Update:Operation.Verify;
            if(requested.HasValue && installed &&
                (requested==Operation.Verify||requested==Operation.Uninstall||requested==Operation.UndoUpdate&&canUndo))
                action=requested.Value;
            main.Content=Title(action);main.IsEnabled=ready;
            if(action==Operation.Install||action==Operation.Update)
                main.IsEnabled=ready && !String.IsNullOrWhiteSpace(backup.Text) && (skip.IsChecked==true || !String.IsNullOrWhiteSpace(save.Text));
            detect.IsEnabled=!busy&&!scanning;
            verify.Visibility=Show(ready&&installed&&action!=Operation.Verify);
            undo.Visibility=Show(ready&&canUndo&&action!=Operation.UndoUpdate);
            remove.Visibility=Show(ready&&installed&&action!=Operation.Uninstall);
            open.Visibility=Show(!busy&&!scanning&&!String.IsNullOrEmpty(currentBackup));
            cancel.Visibility=Show(busy&&canCancel);
            backup.IsReadOnly=installed;backupPick.IsEnabled=!installed;
            backupNote.Text=installed?"沿用原安装记录的备份位置。点击“打开备份”查看本次备份。":
                "自动备份游戏、存档与偏好设置。请预留至少 4 GB 空间。";
        }
        void Cancel()
        {
            if(!busy||!canCancel)return;
            source?.Cancel();
            cancel.IsEnabled=false;Message("正在停止备份，请稍候…");
        }
        async Task Execute(Operation op)
        {
            if(busy||scanning||validGame==null)return;
            var req=new Request{Action=op,Root=validGame,Saves=save.Text,NoSaves=skip.IsChecked==true,Store=backup.Text};
            try{
                string note;
                if(op==Operation.Install||op==Operation.Update){
                    string s=req.NoSaves?"尚无存档，此次跳过存档备份。":SaveRoot(req.Saves);
                    note="游戏目录\n"+req.Root+"\n\n存档备份来源\n"+s+"\n\n备份位置\n"+Normalize(req.Store)+
                        "\n\n安装器将先创建完整备份，校验后再写入补丁。是否继续？";
                }else if(op==Operation.UndoUpdate)note="将补丁恢复到上一次升级前的版本，保留当前存档和游戏进度。\n\n"+req.Root+"\n\n是否继续？";
                else if(op==Operation.Uninstall)note="将移除当前中文补丁，保留游戏存档和已有备份。\n\n"+req.Root+"\n\n是否继续？";
                else note=null;
                if(note!=null && MessageBox.Show(Window,note,Title(op),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            }catch(Exception e){Message(e.Message,true);Get<ScrollViewer>("Scroll").ScrollToBottom();return;}
            busy=true;canCancel=true;source=new CancellationTokenSource();cancel.IsEnabled=true;
            Get<StackPanel>("Inputs").IsEnabled=false;bar.Visibility=Visibility.Visible;bar.Value=0;Controls();
            Get<ScrollViewer>("Scroll").ScrollToBottom();
            var current=source;
            var progress=new Progress<ProgressInfo>(p=>{
                if(current!=source||current.IsCancellationRequested)return;
                Message(p.Message);bar.Value=p.Percent;canCancel=p.Cancellable;cancel.Visibility=Show(canCancel);
                main.Content=p.Percent+"%";
            });
            Result result=null;string failure=null;
            try{result=await Task.Run(()=>service.Run(req,progress,current.Token));}
            catch(OperationCanceledException){failure="已取消操作。没有改动游戏文件。";}
            catch(Exception e){failure=e is UnauthorizedAccessException?"当前用户没有读写权限，请检查游戏和备份目录的访问权限。":e.GetBaseException().Message;}
            finally{
                current.Dispose();source=null;busy=false;canCancel=false;requested=null;
                Get<StackPanel>("Inputs").IsEnabled=true;bar.Visibility=Visibility.Collapsed;
            }
            await Inspect(true);
            if(closed)return;
            if(result!=null){
                currentBackup=result.Backup;Message(result.Text);Controls();
            }else Message(failure,true);
            Get<ScrollViewer>("Scroll").ScrollToBottom();
        }
        void About()
        {
            var tabs=new TabControl();
            foreach(string file in new[]{"使用说明.txt","Font-Licenses.txt","BepInEx-LICENSE.txt","NotoSansSC-OFL.txt"}){
                if(!package.Texts.TryGetValue(file,out var content))continue;
                var text=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Text=content,FontSize=14,
                    FontFamily=Window.FontFamily,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                    VerticalContentAlignment=VerticalAlignment.Top,Padding=new Thickness(14),BorderThickness=new Thickness(0)};
                tabs.Items.Add(new TabItem{Header=file.Split('.')[0],Content=text,Padding=new Thickness(9,5,9,5)});
            }
            var dialog=new Window{Owner=Window,WindowStartupLocation=WindowStartupLocation.CenterOwner,
                FontFamily=Window.FontFamily,Title="补丁说明与许可",Width=Math.Min(740,Window.ActualWidth),
                Height=Math.Min(540,Window.ActualHeight),Content=tabs,Background=Ink("#F8F8FE")};
            dialog.ShowDialog();
        }
    }
}
