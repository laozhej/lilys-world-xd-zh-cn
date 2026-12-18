using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Runtime.InteropServices;
using BepInEx;
using HarmonyLib;
using I2.Loc;
using LilyCN;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// These hooks belong exclusively to the private QA plugin.
public sealed partial class Probe
{
    [DllImport("/usr/lib/libSystem.B.dylib")]
    private static extern IntPtr _dyld_get_image_header(uint index);

    bool MacIsolated()
    {
        string qa=Environment.GetEnvironmentVariable("LILY_QA_ROOT");
        string home=Environment.GetEnvironmentVariable("CFFIXED_USER_HOME");
        if(string.IsNullOrEmpty(qa) || string.IsNullOrEmpty(home) ||
            !Path.GetFullPath(Application.dataPath).StartsWith(qa+"/lily's world XD.app/Contents",StringComparison.Ordinal) ||
            !Application.persistentDataPath.StartsWith(home+"/Library/Application Support/",StringComparison.Ordinal) ||
            !home.EndsWith("/testhome",StringComparison.Ordinal) ||
            !File.Exists(Path.Combine(qa,"checks","mode.txt")))return false;
        return true;
    }
    static bool SkipExternalAction()=>false;
    void MacTestHooks(Harmony h)
    {
        // Prevent permissions prompts, frame capture, and achievement changes in QA.
        var skip=new HarmonyMethod(typeof(Probe),nameof(SkipExternalAction));
        foreach(var method in new[]{
            AccessTools.Method(typeof(NotepadTyper),"RequestMacAutomationPermission"),
            AccessTools.Method(typeof(NotepadTyper),"Trigger"),
            AccessTools.Method(typeof(RealWebcam),"OnEnable"),
            AccessTools.Method(typeof(Achievements),"UnlockAchievement"),
            AccessTools.Method(typeof(Achievements),"ClearAchievement"),
            AccessTools.Method(typeof(Achievements),"UnlockExpose"),
            AccessTools.Method(typeof(PlatformManager),"UnlockAchievement"),
            AccessTools.Method(typeof(PlatformManager),"ClearAchievement")
        })h.Patch(method,prefix:skip);
        int cpu=Marshal.ReadInt32(_dyld_get_image_header(0),4);
        Assert("native-arm64",cpu==0x0100000c,"Mach-O cputype=0x"+cpu.ToString("x8"));
        Assert("private-home",MacIsolated());
    }
    IEnumerator MacCheck()
    {
        var scene=SceneManager.GetActiveScene().buildIndex;
        bool chinese=LocalizationManager.CurrentLanguage==Plugin.Chinese;
        Assert("mac-scene",scene==(test.StartsWith("qa") ? test[test.Length-1]-'0' : 1),scene.ToString());
        if(scene==2)
        {
            var typer=All<NotepadTyper>().First();
            var primary=AccessTools.Field(typeof(NotepadTyper),"_message").GetValue(typer);
            var others=(Array)AccessTools.Field(typeof(NotepadTyper),"_messages").GetValue(typer);
            var original=AccessTools.Method(typeof(NotepadTyper),"Localize");
            var translations=JObject.Parse(File.ReadAllText(Path.Combine(Paths.PluginPath,"LilyCN","zh-CN.json")))["macNotepad"].ToObject<System.Collections.Generic.Dictionary<string,string>>();
            int n=0;
            foreach(var msg in new[]{primary}.Concat(others.Cast<object>()))
            {
                var text=AccessTools.Field(msg.GetType(),"text");
                string source=(string)text.GetValue(msg);
                var result=(string)original.Invoke(typer,new[]{msg});
                string key;
                using (var sha=System.Security.Cryptography.SHA256.Create())
                    key=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(source))).Replace("-","").ToLowerInvariant();
                if(result==(chinese?translations[key]:source) &&
                   (string)text.GetValue(msg)==source) n++;
            }
            Assert("native-messages",n==5,n+" / 5 (no Apple Events)");
        }
        yield return null;
    }
}
