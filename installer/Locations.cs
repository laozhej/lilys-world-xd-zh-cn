using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;
using Microsoft.Win32;

namespace LilySetup
{
    internal static class Locations
    {
        internal const string Game="lily's world XD", Company="SonderingEmily", AppId="3195580";
        internal const string Exe=Game+".exe", Data=Game+"_Data", AssemblyFile=Data+@"\Managed\Assembly-CSharp.dll";
        internal const string Plugins=@"BepInEx\plugins\LilyCN\", Marker=Plugins+"install.json";
        internal const string ExeHash="8ffabc052b5927237f99e51917335c614ccc4380ca6f7495907dbad1989d1941";
        internal const string AssemblyHash="d38da087e123ec5f636f12f1f8b5039828c7d0386dab69ecac72e6ba5da19657";
        internal static readonly StringComparer Equal=StringComparer.OrdinalIgnoreCase;
        internal static string DefaultBackup=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LilyCN","Backups");
        internal static string Normalize(string value)
        {
            var s=(value??"").Trim().Trim('"').Trim().Replace('/','\\');
            if(s.Length<3 || s[1]!=':' || s[2]!='\\' || !char.IsLetter(s[0]) || s.IndexOf(':',2)>=0)
                throw new InvalidDataException("请选择本机磁盘上的完整文件夹路径。");
            var p=Path.GetFullPath(s).TrimEnd('\\');
            if(p.Length<=2)throw new InvalidDataException("请选择具体的文件夹，不能直接选择整个磁盘。");
            return p;
        }
        internal static bool Under(string child,string parent)=>Equal.Equals(child,parent) ||
            child.StartsWith(parent+"\\",StringComparison.OrdinalIgnoreCase);
        internal static bool Overlaps(string a,string b)=>Under(a,b)||Under(b,a);
        internal static void RejectLinks(string fullPath)
        {
            for(var p=fullPath;!String.IsNullOrEmpty(p)&&p.Length>3;p=Path.GetDirectoryName(p)){
                try{
                    if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
                        throw new InvalidDataException("发现目录链接或重定向，请改选实际路径。\n"+p);
                }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
            }
        }
        internal static string Child(string root,string rel)
        {
            if(String.IsNullOrEmpty(rel)||Path.IsPathRooted(rel)||rel.IndexOf(':')>=0||
               rel.Split('\\','/').Any(n=>n==""||n=="."||n==".."))throw new InvalidDataException("发现无效文件路径。");
            string p=Path.GetFullPath(Path.Combine(root,rel));
            if(!Under(p,root)||Equal.Equals(p,root))throw new InvalidDataException("文件路径超出目标文件夹。");
            RejectLinks(p);
            return p;
        }
        internal static string GameFolder(string value)
        {
            string p=Normalize(value);
            if(Equal.Equals(Path.GetFileName(p),Exe)||Equal.Equals(Path.GetFileName(p),Data))p=Path.GetDirectoryName(p);
            return Normalize(p);
        }
        internal static bool IsGame(string root)
        {
            try{
                return File.Exists(Path.Combine(root,Exe)) && File.Exists(Path.Combine(root,AssemblyFile)) &&
                    File.Exists(Path.Combine(root,Data,"app.info"));
            }catch{return false;}
        }
        internal static string ValidateGame(string input)
        {
            if(String.IsNullOrWhiteSpace(input))throw new InvalidDataException("未找到游戏。请选择包含 "+Exe+" 的文件夹。");
            var root=GameFolder(input);
            if(!IsGame(root))throw new InvalidDataException("未找到完整的游戏文件。请选择包含 "+Exe+" 的文件夹。");
            RejectLinks(root);
            var company=File.ReadLines(Child(root,Data+@"\app.info"),Encoding.UTF8).FirstOrDefault();
            if(company!=Company)throw new InvalidDataException("未识别游戏开发者信息。请检查游戏目录。");
            if(Storage.HashFile(Child(root,Exe))!=ExeHash || Storage.HashFile(Child(root,AssemblyFile))!=AssemblyHash)
                throw new InvalidDataException("游戏版本不匹配。本补丁适用于 Steam Windows 64 位版 2.0，请先检查游戏版本和完整性。");
            return root;
        }
        static string Reg(RegistryHive hive,RegistryView view,string key,string name)
        {
            try{
                using(var root=RegistryKey.OpenBaseKey(hive,view))
                using(var k=root.OpenSubKey(key))return k?.GetValue(name) as string;
            }catch{return null;}
        }
        internal static string[] DetectGames()
        {
            var steam=new List<string>();var direct=new List<string>();
            foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
            foreach(var view in new[]{RegistryView.Registry32,RegistryView.Registry64}){
                foreach(var name in new[]{"SteamPath","InstallPath"})steam.Add(Reg(hive,view,@"Software\Valve\Steam",name));
                direct.Add(Reg(hive,view,@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Steam App "+AppId,"InstallLocation"));
            }
            steam.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
            steam.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Steam"));
            foreach(var drive in DriveInfo.GetDrives()){
                try{
                    if(drive.DriveType!=DriveType.Fixed || !drive.IsReady)continue;
                    steam.Add(Path.Combine(drive.Name,"Steam"));steam.Add(Path.Combine(drive.Name,"SteamLibrary"));
                }catch(IOException){}
            }
            direct.Add(AppDomain.CurrentDomain.BaseDirectory);
            direct.Add(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Game));
            return FindGames(steam,direct);
        }
        static string ReadVdf(string p)
        {
            try{
                if(File.Exists(p) && new FileInfo(p).Length<=4194304)return File.ReadAllText(p,Encoding.UTF8);
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return "";
        }
        // Steam's current library objects use "path"; older files stored the
        // path as the value of a numeric key. Never crawl libraries or drives.
        static readonly Regex pairs=new Regex(@"""(?<key>[^""\r\n]{1,90})""\s*""(?<value>[^""\r\n]{1,2048})""",
            RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(500));
        static IEnumerable<string> Values(string file,string key)
        {
            var results=new List<string>();
            try{
                foreach(Match m in pairs.Matches(ReadVdf(file))){
                    var name=m.Groups["key"].Value;
                    if(Equal.Equals(name,key)||key=="path" && name.All(char.IsDigit)){
                        var v=m.Groups["value"].Value.Replace(@"\\",@"\");
                        if(key!="path" || v.Length>=3 && v[1]==':')results.Add(v);
                    }
                }
            }catch(RegexMatchTimeoutException){}
            return results;
        }
        internal static string[] FindGames(IEnumerable<string> steam,IEnumerable<string> direct)
        {
            var found=new List<string>();var libraries=new HashSet<string>(Equal);
            void AddGame(string p){
                if(String.IsNullOrWhiteSpace(p))return;
                try{
                    p=GameFolder(p);
                    if(IsGame(p) && !found.Contains(p,Equal))found.Add(p);
                }catch(ArgumentException){}catch(IOException){}catch(InvalidDataException){}catch(NotSupportedException){}
            }
            foreach(var p in direct)AddGame(p);
            foreach(string p in steam.Where(x=>!String.IsNullOrWhiteSpace(x)).Distinct(Equal)){
                try{
                    var install=Normalize(p);
                    libraries.Add(install);
                    foreach(var dir in new[]{"steamapps","config"})
                        foreach(var item in Values(Path.Combine(install,dir,"libraryfolders.vdf"),"path"))
                            try{libraries.Add(Normalize(item));}catch(InvalidDataException){}catch(ArgumentException){}catch(IOException){}
                }catch(ArgumentException){}catch(InvalidDataException){}catch(IOException){}catch(NotSupportedException){}
            }
            foreach(string lib in libraries){
                string apps=Path.Combine(lib,"steamapps");
                var manifest=Path.Combine(apps,"appmanifest_"+AppId+".acf");
                if(Values(manifest,"appid").Contains(AppId)){
                    foreach(string name in Values(manifest,"installdir"))
                        if(name.IndexOfAny(Path.GetInvalidFileNameChars())<0 && name!=".." && name!=".")
                            AddGame(Path.Combine(apps,"common",name));
                }
                AddGame(Path.Combine(apps,"common",Game));
            }
            return found.ToArray();
        }

        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath(ref Guid folder,uint flags,IntPtr token,out IntPtr path);
        internal static string[] SaveRoots()
        {
            var low=new List<string>();
            Guid id=new Guid("A520A1A4-1780-4FF6-BD18-167343C5AF16");
            IntPtr p=IntPtr.Zero;
            try{
                if(SHGetKnownFolderPath(ref id,0x4000,IntPtr.Zero,out p)==0 && p!=IntPtr.Zero)
                    low.Add(Marshal.PtrToStringUni(p));
            }finally{if(p!=IntPtr.Zero)Marshal.FreeCoTaskMem(p);}
            low.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow"));
            var parent=Directory.GetParent(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            if(parent!=null)low.Add(Path.Combine(parent.FullName,"LocalLow"));
            return low.Where(x=>!String.IsNullOrWhiteSpace(x)).Select(x=>Path.Combine(x,Company,Game)).Distinct(Equal).ToArray();
        }
        internal static string[] FindSaves(IEnumerable<string> roots)
        {
            return roots.Where(Directory.Exists).Select(x=>Directory.Exists(Path.Combine(x,"Saves"))?Path.Combine(x,"Saves"):x)
                .Distinct(Equal).ToArray();
        }
        internal static string SaveRoot(string value)
        {
            var path=Normalize(value);
            if(File.Exists(path) && Equal.Equals(Path.GetExtension(path),".es3"))path=Path.GetDirectoryName(path);
            if(!Directory.Exists(path))throw new InvalidDataException("未找到这个存档文件夹。请重新选择，或确认还没有存档。");
            RejectLinks(path);
            // The displayed Saves directory and its sibling legacy records
            // belong to the same game. Do not include an unrelated parent.
            if(Equal.Equals(Path.GetFileName(path),"Saves") && Equal.Equals(Path.GetFileName(Path.GetDirectoryName(path)),Game))
                path=Path.GetDirectoryName(path);
            if(!Equal.Equals(Path.GetFileName(path),Game) && !Equal.Equals(Path.GetFileName(path),"Saves") &&
                !Directory.Exists(Path.Combine(path,"Saves")) && !Directory.EnumerateFiles(path,"*.es3").Any())
                throw new InvalidDataException("未识别到存档。请选游戏的 Saves 文件夹、其上级游戏目录或包含 .es3 的目录。");
            return Normalize(path);
        }
    }
}
