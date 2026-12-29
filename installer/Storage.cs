using System;
using System.IO;
using System.Collections.Generic;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Diagnostics;
using System.Threading;
using Microsoft.Win32;

namespace LilySetup
{
    [DataContract]
    internal sealed class Record
    {
        [DataMember]public string rel;
        [DataMember]public string sha;
    }
    [DataContract]
    internal sealed class Receipt
    {
        [DataMember]public int schema=1;
        [DataMember]public string root;
        [DataMember]public string backup;
        [DataMember]public bool newLoader;
        [DataMember]public string language;
        [DataMember]public Record[] files;
        [DataMember(EmitDefaultValue=false)]public string previousBackup;
        // After consecutive updates, undo targets the preceding version while
        // generated loader files must be compared to the pre-install snapshot.
        [DataMember(EmitDefaultValue=false)]public string initialBackup;
        [DataMember(EmitDefaultValue=false)]public string saveSource;
        public byte[] Encode()
        {
            using(var ms=new MemoryStream()){
                new DataContractJsonSerializer(typeof(Receipt)).WriteObject(ms,this);
                return ms.ToArray();
            }
        }
        public static Receipt Read(string path)
        {
            if(new FileInfo(path).Length>128*1024)throw new InvalidDataException("安装记录异常。");
            using(var ms=new MemoryStream(Encoding.UTF8.GetBytes(File.ReadAllText(path,Encoding.UTF8)))){
                try{
                    var r=(Receipt)new DataContractJsonSerializer(typeof(Receipt)).ReadObject(ms);
                    if(r==null||r.schema!=1||String.IsNullOrWhiteSpace(r.root)||String.IsNullOrWhiteSpace(r.backup)||
                       r.files==null||r.files.Length==0||r.files.Any(f=>f==null||String.IsNullOrEmpty(f.rel)||String.IsNullOrEmpty(f.sha)))
                        throw new SerializationException();
                    return r;
                }catch(SerializationException){throw new InvalidDataException("无法读取安装记录，请保留原文件并检查备份。");}
            }
        }
        // The public numbering restarted at 0.x. Rollback must follow build
        // chronology even when the previous version number is higher.
        static readonly string[] upgradeOrder={"0.1.1","0.2.0","1.2.1","1.2.2","0.2.1","0.2.2","0.3.0","0.3.1",Assets.Version};
        public bool CanUpdate => Version!=Assets.Version && Array.IndexOf(upgradeOrder,Version)>=0;
        public bool CanRestore(Receipt previous) => previous.CanUpdate &&
            Array.IndexOf(upgradeOrder,previous.Version)<Array.IndexOf(upgradeOrder,Version);
        public string DisplayVersion
        {
            get{
                string version=Version;
                switch(version){
                    case "0.1.0":return version+"（原标 1.0.0）";
                    case "0.1.1":return version+"（原标 1.1.0）";
                    case "0.2.0":return version+"（原标 1.2.0）";
                    case "1.2.1":
                    case "1.2.2":return "内测版 "+version;
                    default:return version;
                }
            }
        }
        public string Version
        {
            get{
                var hash=files.FirstOrDefault(f=>Locations.Equal.Equals(f.rel,Locations.Plugins+"LilyCN.dll"))?.sha.ToLowerInvariant();
                switch(hash){
                    case "2fabc11cf9a4637f70050659acd9b711425aa76665dbd06bcacb99a0d1e54be1":return "0.1.0"; // First build was originally marked 1.0.0.
                    case "50828311ea1fc5322ac8fa55edbdbd9f7e50ac106411ac2b560b85a01062607d":return "0.1.1";
                    case "49bb0b7069755606e0063bc20e91f68dd5dcdd7e4c2adce018069ee58e958ce7":return "0.2.0";
                    case "7bcb91b2186e62327b848b1435566d6f4c938c1aeffb135545c5e395932a7f91":return "1.2.1";
                    case "e9f2ebf5acdca6902599f0ebdc72af9bd01e29bbd40a7d4330bd10cb80ff3b05":return "1.2.2";
                    case "824f7f2c8619e926bd5e850f51c041e9fa7f58ac3631f523244262bfd11bccf0":return "0.2.1";
                    case "8e5f63ebecd9a5e748d96d38ea8bd67fab7edbad49d718155bf7d897d3d30eec":return "0.2.2";
                    case "49bdc4caf287c373441b4ba93abbcaf483ef537da02f596bd1e2e67e35fb293c":return "0.3.0";
                    case "5b173e9d755a61c224cf6f49a8067147984ffa9d116ea7f9ed7b1a448e6b0cc2":return "0.3.1";
                    case Assets.PluginHash:return Assets.Version;
                    default:throw new InvalidDataException("无法确认已安装补丁的版本。请先核实安装记录。");
                }
            }
        }
    }

    internal sealed class Package
    {
        internal readonly Dictionary<string,byte[]> Plugin=new Dictionary<string,byte[]>(Locations.Equal);
        internal readonly Dictionary<string,byte[]> Loader=new Dictionary<string,byte[]>(Locations.Equal);
        internal readonly Dictionary<string,string> Texts=new Dictionary<string,string>();
        internal Package()
        {
            var a=Assembly.GetExecutingAssembly();
            using(var stream=a.GetManifestResourceStream("Payload"))
            {
                if(stream==null||Storage.Hash(stream)!=Assets.ArchiveHash)throw new InvalidDataException("内嵌安装包校验失败，请重新获取安装器。");
                stream.Position=0;
                using(var zip=new ZipArchive(stream,ZipArchiveMode.Read))
                foreach(var entry in zip.Entries){
                    var bytes=Read(entry);
                    if(entry.FullName=="BepInEx.zip"){
                        using(var z=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read))
                        foreach(var e in z.Entries){
                            string n=e.FullName.Replace('/','\\');
                            if(n=="changelog.txt"||e.Name=="")continue;
                            if(n.Contains("..") || !(n.StartsWith(@"BepInEx\core\",StringComparison.Ordinal)
                                ||n=="winhttp.dll"||n=="doorstop_config.ini"||n==".doorstop_version"))
                                throw new InvalidDataException("加载器文件清单无效。");
                            Loader.Add(n,Read(e));
                        }
                    }else if(entry.FullName.StartsWith("docs/"))Texts.Add(entry.Name,Encoding.UTF8.GetString(bytes).TrimStart('\ufeff'));
                    else {
                        Plugin.Add(Locations.Plugins+entry.Name,bytes);
                        if(entry.Name=="Font-Licenses.txt")Texts.Add(entry.Name,Encoding.UTF8.GetString(bytes).TrimStart('\ufeff'));
                    }
                }
            }
            if(Plugin.Count!=6||Loader.Count!=21||Storage.HashBytes(Plugin[Locations.Plugins+"LilyCN.dll"])!=Assets.PluginHash)
                throw new InvalidDataException("内嵌文件清单不完整。");
        }
        static byte[] Read(ZipArchiveEntry entry){
            using(var st=entry.Open())using(var ms=new MemoryStream()){st.CopyTo(ms);return ms.ToArray();}
        }
    }
    internal sealed class ProgressInfo
    {
        public readonly string Message;
        public readonly int Percent;
        public readonly bool Cancellable;
        public ProgressInfo(string message,int percent,bool cancellable=true)
        {Message=message;Percent=percent;Cancellable=cancellable;}
    }
    internal static class Storage
    {
        const string RegistryPath=@"Software\"+Locations.Company+@"\"+Locations.Game;
        const string Pref="I2 Language_h3293684300";
        static string Hex(byte[] hash)=>BitConverter.ToString(hash).Replace("-","").ToLowerInvariant();
        internal static string Hash(Stream stream){using(var hash=SHA256.Create())return Hex(hash.ComputeHash(stream));}
        internal static string HashFile(string p){using(var f=File.OpenRead(p))return Hash(f);}
        internal static string HashBytes(byte[] b){using(var m=new MemoryStream(b))return Hash(m);}
        internal static IEnumerable<FileInfo> Files(string root)
        {
            Locations.RejectLinks(root);
            var dir=new DirectoryInfo(root);
            foreach(var f in dir.EnumerateFileSystemInfos()){
                if((f.Attributes&FileAttributes.ReparsePoint)!=0)
                    throw new InvalidDataException("备份源包含链接，请检查目录。\n"+f.FullName);
                if(f is FileInfo file)yield return file;
                else if(f is DirectoryInfo)foreach(var inner in Files(f.FullName))yield return inner;
            }
        }
        internal static void WriteNew(string file,byte[] data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            using(var fs=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                fs.Write(data,0,data.Length);
                fs.Flush(true);
            }
            if(HashFile(file)!=HashBytes(data))throw new IOException("文件写入校验失败。\n"+file);
        }
        internal static string ReadLanguage()
        {
            using(var k=Registry.CurrentUser.OpenSubKey(RegistryPath)){
                object b=k?.GetValue(Pref);
                if(b==null)return null;
                if(!(b is byte[]))throw new InvalidDataException("游戏语言偏好格式异常，请先检查游戏设置。");
                return Convert.ToBase64String((byte[])b);
            }
        }
        internal static void RestoreLanguage(string value)
        {
            var b=ReadLanguage();
            if(b==null||b==value)return;
            string current=Encoding.UTF8.GetString(Convert.FromBase64String(b)).TrimEnd('\0');
            if(current!="Chinese (Simplified)"&&current!="English (United States)")return;
            using(var k=Registry.CurrentUser.OpenSubKey(RegistryPath,true)){
                if(k==null)return;
                if(value==null)k.DeleteValue(Pref,false);
                else k.SetValue(Pref,Convert.FromBase64String(value),RegistryValueKind.Binary);
            }
        }
        static void ExportRegistry(string snapshot)
        {
            using(var k=Registry.CurrentUser.OpenSubKey(RegistryPath))if(k==null)return;
            string p=Locations.Child(snapshot,"preferences.reg");
            var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"reg.exe"),
                "export \"HKCU\\"+RegistryPath+"\" \""+p+"\""){
                    UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden
                };
            using(var proc=Process.Start(start)){
                if(!proc.WaitForExit(30000)||proc.ExitCode!=0||!File.Exists(p)||new FileInfo(p).Length<10)
                    throw new IOException("无法备份当前用户的游戏偏好。");
            }
        }
        public static string Size(long length)=>length<1024*1024?(length/1024.0).ToString("0.0")+" KB":
            length<1024L*1024*1024?(length/(1024.0*1024)).ToString("0.0")+" MB":(length/(1024.0*1024*1024)).ToString("0.00")+" GB";
        static string Csv(string value)=>"\""+value.Replace("\"","\"\"")+"\"";
        static string CopyChecked(FileInfo file,string dest,byte[] buffer,Action<int> progress,CancellationToken cancel)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            using(var input=file.Open(FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var hash=SHA256.Create()){
                if(input.Length!=file.Length)throw new IOException("备份源发生了变化，请关闭游戏后重试。");
                using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,FileOptions.SequentialScan)){
                    int n;
                    while((n=input.Read(buffer,0,buffer.Length))>0){
                        cancel.ThrowIfCancellationRequested();
                        hash.TransformBlock(buffer,0,n,null,0);output.Write(buffer,0,n);
                        progress(n);
                    }
                    output.Flush();
                }
                hash.TransformFinalBlock(Array.Empty<byte>(),0,0);
                var original=Hex(hash.Hash);
                using(var read=File.OpenRead(dest))
                using(var check=SHA256.Create()){
                    int n;
                    while((n=read.Read(buffer,0,buffer.Length))>0){
                        cancel.ThrowIfCancellationRequested();
                        check.TransformBlock(buffer,0,n,null,0);progress(n);
                    }
                    check.TransformFinalBlock(Array.Empty<byte>(),0,0);
                    if(original!=Hex(check.Hash))throw new IOException("备份校验失败。\n"+dest);
                }
                return original;
            }
        }
        internal static string Snapshot(string root,string saves,string store,IProgress<ProgressInfo> progress,CancellationToken cancel)
        {
            Locations.RejectLinks(store);
            if(Locations.Overlaps(root,store) || saves!=null && (Locations.Overlaps(saves,root)||Locations.Overlaps(saves,store)))
                throw new InvalidDataException("游戏、存档和备份目录必须互相独立，不能选相同或互相包含的文件夹。");
            var originals=Files(root).ToList();
            var savesList=saves==null?new List<FileInfo>():Files(saves).ToList();
            long total=originals.Sum(x=>x.Length)+savesList.Sum(x=>x.Length);
            var drive=new DriveInfo(Path.GetPathRoot(store));
            if(drive.AvailableFreeSpace<total+32L*1024*1024)throw new IOException(
                "备份盘空间不足，需要约 "+Size(total)+"。请改选其他备份目录。");
            if(new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace<24L*1024*1024)
                throw new IOException("游戏所在磁盘空间不足。");
            string snap=Locations.Child(store,DateTime.Now.ToString("yyyyMMdd-HHmmss-")+Guid.NewGuid().ToString("N").Substring(0,10));
            if(Directory.Exists(snap))throw new IOException("备份目录已存在，请重试。");
            cancel.ThrowIfCancellationRequested();
            Directory.CreateDirectory(snap);
            long processed=0;int previous=-1;
            byte[] buffer=new byte[1024*1024];
            void CopyList(List<FileInfo> list,string source,string dir,string name,string message){
                var csv=new StringBuilder("\"name\",\"sha\"\r\n");
                foreach(var file in list){
                    cancel.ThrowIfCancellationRequested();
                    string rel=file.FullName.Substring(source.Length+1);
                    string dest=Locations.Child(snap,dir+"\\"+rel);
                    var sha=CopyChecked(file,dest,buffer,n=>{
                        processed+=n;
                        int pc=5+(int)(processed*82/Math.Max(1,total*2));
                        if(pc!=previous){
                            previous=pc;
                            progress?.Report(new ProgressInfo(message+"   "+Size(processed/2)+" / "+Size(total),pc));
                        }
                    },cancel);
                    csv.Append(Csv(rel)).Append(',').Append(Csv(sha)).Append("\r\n");
                }
                File.WriteAllText(Locations.Child(snap,name),csv.ToString(),new UTF8Encoding(true));
            }
            try{
                CopyList(originals,root,"game","baseline.csv","正在备份并校验游戏");
                if(saves!=null)CopyList(savesList,saves,"save","saves.csv","正在备份并校验存档");
                cancel.ThrowIfCancellationRequested();
                ExportRegistry(snap);
                cancel.ThrowIfCancellationRequested();
                return snap;
            }catch{
                // Only this random, as-yet-uncommitted snapshot belongs to the
                // operation. Never follow links or delete a completed backup.
                try{
                    if(Locations.Under(snap,store) && !File.Exists(Path.Combine(snap,"install.json"))){
                        foreach(var f in Files(snap).ToArray())f.Delete();
                        RemoveEmpty(snap);
                    }
                }catch{}
                throw;
            }
        }
        static void RemoveEmpty(string dir){
            Locations.RejectLinks(dir);
            foreach(var child in Directory.GetDirectories(dir))RemoveEmpty(child);
            Directory.Delete(dir,false);
        }
    }
}
