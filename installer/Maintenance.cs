using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using static LilySetup.Locations;

namespace LilySetup
{
    internal enum Operation { Install, Update, Verify, UndoUpdate, Uninstall }
    internal sealed class Request
    {
        public string Root, Saves, Store;
        public bool NoSaves;
        public Operation Action;
    }
    internal sealed class Result
    {
        public string Text, Backup;
    }
    internal sealed class Maintenance
    {
        readonly Package package;
        public Maintenance(Package assets){package=assets;}
        static void GameClosed()
        {
            var running=Process.GetProcessesByName(Game);
            foreach(var p in running)p.Dispose();
            if(running.Length!=0)throw new IOException("请先完全退出游戏，再点击重试。");
        }
        static void Check(string path,string sha)
        {
            if(!File.Exists(path))throw new FileNotFoundException("缺少文件，请核实路径或从同版备份恢复。\n"+path);
            if(!Equal.Equals(Storage.HashFile(path),sha))
                throw new InvalidDataException("文件已被更改，为避免覆盖已停止操作。请先保存自己的修改并还原原文件。\n"+path);
        }
        internal Receipt Inspect(string game)
        {
            var root=ValidateGame(game);
            var mark=Child(root,Marker);
            if(!File.Exists(mark))return null;
            var info=Receipt.Read(mark);
            if(!Equal.Equals(info.root,root))throw new InvalidDataException("安装记录对应其他游戏目录。请核实路径和原始备份。");
            var backup=Normalize(info.backup);
            if(Overlaps(root,backup))throw new InvalidDataException("备份路径与游戏目录冲突。");
            var receipt=Child(backup,"install.json");
            if(!File.Exists(receipt))throw new IOException("原安装备份不可用。请恢复备份文件夹或接入原备份盘。\n"+backup);
            Check(receipt,Storage.HashFile(mark));
            ValidateRecords(info);
            return info;
        }
        void ValidateRecords(Receipt info)
        {
            var names=new HashSet<string>(Equal);
            foreach(var f in info.files){
                if(!names.Add(f.rel)||f.sha.Length!=64||!f.sha.All(Uri.IsHexDigit))
                    throw new InvalidDataException("文件清单重复或损坏。");
                if(package.Loader.TryGetValue(f.rel,out var loader)){
                    if(!info.newLoader || !Equal.Equals(f.sha,Storage.HashBytes(loader)))throw new InvalidDataException("加载器与原安装记录不符。");
                }else if(!package.Plugin.ContainsKey(f.rel))throw new InvalidDataException("安装记录包含未知路径。");
            }
            var pluginNames=info.Version=="0.1.0"?new[]{Plugins+"LilyCN.dll",Plugins+"zh-CN.json"}:package.Plugin.Keys.ToArray();
            var expected=new HashSet<string>(pluginNames,Equal);
            if(info.newLoader)expected.UnionWith(package.Loader.Keys);
            if(!names.SetEquals(expected))throw new InvalidDataException("安装记录缺少必要的文件，未进行操作。");
            if(info.Version==Assets.Version)foreach(var f in info.files){
                if(package.Plugin.TryGetValue(f.rel,out var b) && !Equal.Equals(f.sha,Storage.HashBytes(b)))
                    throw new InvalidDataException("安装记录与本版补丁不一致。请保留现有文件。");
            }
        }
        static void CheckInstalled(Receipt info,CancellationToken cancel,bool allowMissing=false)
        {
            foreach(var f in info.files){
                cancel.ThrowIfCancellationRequested();
                string p=Child(info.root,f.rel);
                if(allowMissing&&!File.Exists(p))continue;
                Check(p,f.sha);
            }
        }
        static bool CheckLoader(string root)
        {
            string core=Child(root,@"BepInEx\core\BepInEx.dll");
            if(File.Exists(core)){
                var version=AssemblyName.GetAssemblyName(core).Version;
                if(version.Major!=5||version.Minor!=4||!File.Exists(Child(root,@"BepInEx\core\0Harmony.dll")))
                    throw new InvalidDataException("现有加载器不兼容，请先检查 BepInEx 5.4.x 及 0Harmony.dll。");
                return false;
            }
            foreach(string name in new[]{"winhttp.dll","doorstop_config.ini",".doorstop_version",@"BepInEx\core"}){
                string p=Child(root,name);
                if(File.Exists(p)||Directory.Exists(p)&&Directory.EnumerateFileSystemEntries(p).Any())
                    throw new InvalidDataException("检测到现有加载器文件，无法安全覆盖。\n"+p);
            }
            return true;
        }
        static bool HasOtherMods(string root)
        {
            foreach(var dir in new[]{@"BepInEx\plugins",@"BepInEx\patchers"}){
                var d=Child(root,dir);
                if(Directory.Exists(d) && Storage.Files(d).Any(f=>Equal.Equals(f.Extension,".dll") &&
                       !Equal.Equals(f.FullName,Path.Combine(root,Plugins+"LilyCN.dll"))))return true;
            }
            return false;
        }
        static readonly string[] generated={@"BepInEx\LogOutput.log",@"BepInEx\config\BepInEx.cfg",
            @"BepInEx\cache\chainloader_typeloader.dat",@"BepInEx\cache\harmony_interop_cache.dat"};
        internal Result Run(Request req,IProgress<ProgressInfo> progress,CancellationToken ct)
        {
            bool locked=false;
            using(var gate=new Mutex(false,@"Local\LilyCN-Setup-3195580")){
                try{
                    try{locked=gate.WaitOne(0);}catch(AbandonedMutexException){locked=true;}
                    if(!locked)throw new IOException("另一个汉化安装器正在操作，请稍后再试。");
                    return Execute(req,progress,ct);
                }finally{if(locked)gate.ReleaseMutex();}
            }
        }
        Result Execute(Request req,IProgress<ProgressInfo> progress,CancellationToken ct)
        {
            progress?.Report(new ProgressInfo("检查游戏版本和安装记录…",2));
            var root=GameFolder(req.Root);
            var action=req.Action;
            GameClosed();
            var info=Inspect(root);
            var marker=Child(root,Marker);
            if(action==Operation.Install && info!=null)throw new IOException("已经有安装记录，请使用校验或更新。");
            if(action!=Operation.Install && info==null)throw new IOException("此目录还没有安装记录。");
            var markerHash=info==null?null:Storage.HashFile(marker);
            if(info!=null)CheckInstalled(info,ct,action==Operation.Uninstall);
            if(action==Operation.Verify){
                if(!info.newLoader && CheckLoader(root))throw new IOException("找不到原有的 BepInEx 加载器。");
                progress?.Report(new ProgressInfo("校验完成",100,false));
                return new Result{Text="已通过校验，"+info.files.Length+" 个安装文件与记录一致。",Backup=info.backup};
            }
            ct.ThrowIfCancellationRequested();
            if(action==Operation.Uninstall || action==Operation.UndoUpdate)
                return RemoveOrUndo(info,action,markerHash,progress,ct);
            bool update=action==Operation.Update;
            if(update && !info.CanUpdate)throw new IOException("仅 0.1.1、0.2.0、0.2.1、0.2.2、0.3.0、0.3.1 和内测版 1.2.1、1.2.2 可直接升级。已是最新版时请校验安装。");
            if(!update){
                var pluginDir=Child(root,Plugins.TrimEnd('\\'));
                if(Directory.Exists(pluginDir) && Directory.EnumerateFileSystemEntries(pluginDir).Any(p=>!Equal.Equals(Path.GetFileName(p),"plain-fonts.txt")))
                    throw new IOException("LilyCN 插件文件夹已有文件，无法直接覆盖。请先备份或移出旧插件。");
            }
            if(update&&!info.newLoader&&CheckLoader(root))throw new IOException("找不到安装时使用的加载器。");
            var load=update?info.newLoader:CheckLoader(root);
            string saves=null;
            if(!req.NoSaves)saves=SaveRoot(req.Saves);
            else if(FindSaves(SaveRoots()).Length!=0)
                throw new IOException("已找到存档目录，请先重新识别或选择存档位置。");
            var store=Normalize(req.Store);
            var payload=new Dictionary<string,byte[]>(package.Plugin,Equal);
            if(!update&&load)foreach(var f in package.Loader)payload.Add(f.Key,f.Value);
            var existing=update?info.files.ToDictionary(x=>x.rel,x=>x.sha,Equal):new Dictionary<string,string>(Equal);
            foreach(string rel in payload.Keys){
                string file=Child(root,rel);
                if(!update&&(File.Exists(file)||Directory.Exists(file)))throw new IOException("目标文件已经存在。\n"+file);
            }
            if(update && !Equal.Equals(Path.GetDirectoryName(info.backup),store))
                throw new IOException("为兼容旧版回退记录，请沿用原备份根目录。");
            string pref=update?info.language:Storage.ReadLanguage();
            var snap=Storage.Snapshot(root,saves,store,progress,ct);
            var list=payload.Select(f=>new Record{rel=f.Key,sha=Storage.HashBytes(f.Value)}).ToList();
            if(update)list.AddRange(info.files.Where(x=>package.Loader.ContainsKey(x.rel)));
            var receipt=new Receipt{root=root,backup=snap,newLoader=load,language=pref,files=list.ToArray(),saveSource=saves,
                previousBackup=update?info.backup:null,initialBackup=update?(info.initialBackup??info.previousBackup):null};
            ValidateRecords(receipt);
            byte[] bytes=receipt.Encode();
            Storage.WriteNew(Child(snap,"install.json"),bytes);
            if(update){
                Check(Child(snap,@"game\"+Marker),markerHash);
                foreach(var rel in package.Plugin.Keys)Check(Child(snap,@"game\"+rel),existing[rel]);
            }
            ct.ThrowIfCancellationRequested();
            GameClosed();
            progress?.Report(new ProgressInfo("写入并校验补丁文件…",91,false));
            using(var changes=new Transaction(root)){
                foreach(var f in payload)changes.Set(f.Key,f.Value,update?existing[f.Key]:null);
                changes.Set(Marker,bytes,markerHash);
                CheckInstalled(receipt,CancellationToken.None);
                Check(marker,Storage.HashFile(Child(snap,"install.json")));
                changes.Commit();
            }
            progress?.Report(new ProgressInfo("已完成校验",100,false));
            return new Result{Text=(update?"更新":"安装")+"完成。请通过 Steam 启动游戏。",Backup=snap};
        }
        Result RemoveOrUndo(Receipt info,Operation action,string markerHash,IProgress<ProgressInfo> progress,CancellationToken ct)
        {
            string root=info.root,backup=Normalize(info.backup),initial=backup;
            bool undo=action==Operation.UndoUpdate;
            string referenced=undo?info.previousBackup:(info.initialBackup??info.previousBackup);
            if(!String.IsNullOrEmpty(referenced)){
                initial=Normalize(referenced);
                if(!Equal.Equals(Path.GetDirectoryName(initial),Path.GetDirectoryName(backup))||Equal.Equals(backup,initial))
                    throw new InvalidDataException("旧版本的备份路径无效。");
            }
            var keep=info.newLoader && HasOtherMods(root);
            var prior=new Dictionary<string,byte[]>(Equal);
            Receipt old=null;
            if(undo){
                if(initial==backup)throw new IOException("没有可以撤销的升级记录。");
                string receipt=Child(backup,@"game\"+Marker);
                Check(receipt,Storage.HashFile(Child(initial,"install.json")));
                old=Receipt.Read(receipt);
                ValidateRecords(old);
                if(!info.CanRestore(old) ||
                   !Equal.Equals(old.root,root)||!Equal.Equals(old.backup,initial)||old.newLoader!=info.newLoader)
                    throw new InvalidDataException("上一版安装记录与游戏不匹配。");
                foreach(var f in old.files.Where(x=>package.Plugin.ContainsKey(x.rel))){
                    string source=Child(backup,@"game\"+f.rel);
                    Check(source,f.sha);
                    prior.Add(f.rel,File.ReadAllBytes(source));
                }
                prior.Add(Marker,File.ReadAllBytes(receipt));
            }
            ct.ThrowIfCancellationRequested();
            GameClosed();
            progress?.Report(new ProgressInfo(undo?"正在恢复旧版补丁…":"正在安全卸载补丁…",75,false));
            var removed=Child(backup,"removed-"+Guid.NewGuid().ToString("N").Substring(0,8));
            using(var changes=new Transaction(root)){
                foreach(var f in info.files){
                    if((undo||keep)&&package.Loader.ContainsKey(f.rel))continue;
                    if(undo)changes.Set(f.rel,prior[f.rel],f.sha);
                    else changes.Archive(f.rel,removed,f.sha);
                }
                if(undo){
                    changes.Set(Marker,prior[Marker],markerHash);
                    CheckInstalled(old,CancellationToken.None);
                }else{
                    if(info.newLoader&&!keep)foreach(string rel in generated){
                        if(!File.Exists(Child(initial,@"game\"+rel)))changes.Archive(rel,removed,null);
                    }
                    changes.Archive(Marker,removed,markerHash);
                    Storage.RestoreLanguage(info.language);
                }
                changes.Commit();
            }
            progress?.Report(new ProgressInfo("已完成",100,false));
            return new Result{Text=undo?"已恢复 "+old.DisplayVersion+"。游戏进度保持不变。":
                keep?"卸载完成。已为其他模组保留加载器。":"卸载完成。游戏进度保持不变。",Backup=backup};
        }

        // Stage each replacement on the destination volume. Keep the prior
        // bytes until every checksum succeeds, then retire only owned files.
        sealed class Transaction:IDisposable
        {
            readonly string root,tag="."+Guid.NewGuid().ToString("N");
            readonly Stack<Action> reverse=new Stack<Action>();
            readonly List<string> temps=new List<string>();
            bool committed;
            internal Transaction(string root){this.root=root;}
            internal void Set(string rel,byte[] data,string before)
            {
                string path=Child(root,rel),temp=path+tag+".new",old=path+tag+".old";
                if(File.Exists(temp)||File.Exists(old))throw new IOException("临时文件冲突，请重试。");
                temps.Add(temp);
                Storage.WriteNew(temp,data);
                if(before!=null){
                    Check(path,before);
                    File.Replace(temp,path,old);
                    reverse.Push(()=>File.Replace(old,path,null));
                    temps.Add(old);
                }else{
                    File.Move(temp,path);
                    reverse.Push(()=>File.Delete(path));
                }
                Check(path,Storage.HashBytes(data));
            }
            internal void Archive(string rel,string archive,string before)
            {
                string path=Child(root,rel);
                if(!File.Exists(path))return;
                string dest=Child(archive,rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                string hash=before??Storage.HashFile(path);
                Check(path,hash);
                File.Copy(path,dest,false);
                Check(dest,hash);
                string old=path+tag+".old";
                File.Move(path,old);
                reverse.Push(()=>File.Move(old,path));
                temps.Add(old);
            }
            internal void Commit(){committed=true;}
            public void Dispose(){
                var failures=new List<string>();
                if(!committed)while(reverse.Count>0)try{reverse.Pop()();}catch(Exception e){failures.Add(e.Message);}
                if(failures.Count!=0)throw new IOException("恢复未全部完成。请保留安装目录中的临时文件和备份。\n"+String.Join("\n",failures));
                foreach(var p in temps)try{if(File.Exists(p))File.Delete(p);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
