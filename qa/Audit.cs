using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Newtonsoft.Json.Linq;
using I2.Loc;
using LilyCN;

public sealed partial class Probe
{
    // Non-invasive audit. Report direct text matches separately from a replay
    // of an original value through the real label's preprocessor.
    void Audit(int scene)
    {
        string prefix="level"+scene+":";
        bool cn=LocalizationManager.CurrentLanguage==Plugin.Chinese;
        var input=JArray.Parse(File.ReadAllText(Path.Combine(folder,"audit.json")));
        var labels=All<TextMeshProUGUI>().Where(t=>t.gameObject.scene.buildIndex==scene)
            .ToLookup(t=>PathOf(t).Replace("(Clone)",""),StringComparer.Ordinal);
        var result=new List<string>();
        var counts=new Dictionary<string,int>();
        foreach(JObject row in input)
        {
            string key=(string)row["key"];
            if(!key.StartsWith(prefix,StringComparison.Ordinal))continue;
            string path=(string)row["path"],en=(string)row["en"],zh=(string)row["zh"];
            var matches=labels[path].OrderByDescending(t=>t.text==en).ToArray();
            var t=matches.FirstOrDefault();
            string state;
            if(!t)state="unresolved";
            else if(zh=="" || zh==en)state="unchanged";
            else
            {
                string now=t.text;
                string got=t.textPreprocessor?.PreprocessText(en)??en;
                state=got!=(cn?zh:en)?"miss":now==en?"direct":"replay";
            }
            counts[state]=counts.TryGetValue(state,out int n)?n+1:1;
            result.Add(key+"\t"+state+"\t"+(t && t.isActiveAndEnabled?"active":"inactive"));
        }
        string brief=string.Join(" ",counts.OrderBy(i=>i.Key).Select(i=>i.Key+"="+i.Value));
        Logger.LogInfo($"Audit level{scene} cn={cn} {brief}");
        File.WriteAllLines(Path.Combine(folder,test+"-"+scene+"-audit.tsv"),result.ToArray());
    }
    void AuditPrefabs()
    {
        var input=JArray.Parse(File.ReadAllText(Path.Combine(folder,"audit.json")));
        var labels=Resources.FindObjectsOfTypeAll<TextMeshProUGUI>().Where(t=>t&&!t.gameObject.scene.IsValid())
            .ToLookup(t=>PathOf(t),StringComparer.Ordinal);
        var engine=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="LilyCN").GetType("LilyCN.Display");
        var result=new List<string>();
        var counts=new Dictionary<string,int>();
        foreach(JObject row in input)
        {
            string key=(string)row["key"];
            if(!key.StartsWith("sharedassets2.assets:",StringComparison.Ordinal))continue;
            string path=(string)row["path"],en=(string)row["en"],zh=(string)row["zh"];
            var t=labels[path].FirstOrDefault(x=>x.text==en);
            string state;
            if(!t)state="unresolved";
            else if(zh=="" || zh==en)state="unchanged";
            else
            {
                var proc=(ITextPreprocessor)Activator.CreateInstance(engine,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance,null,new object[]{t},null);
                if(key=="sharedassets2.assets:5170")
                {
                    Assert("invitation-private",!StreamerModeManager.ResolveAdminNameEnabled() &&
                        proc.PreprocessText(en)==zh.Replace("[admin name]","Stephen"));
                    Assert("invitation-name",proc.PreprocessText(en.Replace("[admin name]","QA_01"))==
                        zh.Replace("[admin name]","QA_01"));
                    zh=zh.Replace("[admin name]","Stephen");
                }
                state=proc.PreprocessText(t.text)==zh?"prefab":"miss";
            }
            counts[state]=counts.TryGetValue(state,out int n)?n+1:1;
            result.Add(key+"\t"+state+"\tasset");
        }
        Logger.LogInfo("Audit prefabs "+string.Join(" ",counts.OrderBy(i=>i.Key).Select(i=>i.Key+"="+i.Value)));
        File.WriteAllLines(Path.Combine(folder,test+"-prefab-audit.tsv"),result.ToArray());
    }
    void DynamicTest()
    {
        var restart=All<TextMeshProUGUI>().Where(x=>x.text=="Restart").ToArray();
        foreach(var kind in new[]{"FakeSettingsParent","Quiz"})
        {
            var buttons=restart.Where(x=>PathOf(x).Contains("/"+kind+"/")).ToArray();
            var caption=kind=="Quiz"?"重新开始":"重启";
            Assert("restart-"+kind,buttons.Length>0 && buttons.All(x=>x.textPreprocessor?.PreprocessText(x.text)==caption));
        }
        var t=All<TextMeshProUGUI>().First(x=>x.textPreprocessor!=null && x.name=="AboutAlexDesc");
        string[] samples={"Score: 123", "<s>Grab paints.</s>", "1234p (Native)", "<b>OPERATING SYSTEM:</b> Windows\n<b>SESSION LENGTH:</b> 02:03:04\n<b>LOCAL TIME:</b> 11:12\n\n<b>Status:</b> Active\n<b>YOU ARE BEING OBSERVED</b>"};
        foreach(string s in samples)
        {
            string v=t.textPreprocessor.PreprocessText(s);
            Assert("dynamic-format",Zh(v) && (!s.Contains("02:03") || v.Contains("02:03:04")),Clip(v));
        }
        var f=All<FlavorTextBox>().FirstOrDefault();
        if(f){
            var method=HarmonyLib.AccessTools.Method(typeof(FlavorTextBox),"Open");
            object[] args={"This is a painting"};
            Show(f);
            method.Invoke(f,args);
            string full=(string)HarmonyLib.AccessTools.Field(typeof(FlavorTextBox),"fullText").GetValue(f);
            Assert("flavor-typing",Zh(full),Clip(full));
            f.HideImmediate();
        }
        var j=All<JournalController>().FirstOrDefault();
        if(j){
            var m=new JournalController.LilyMessage{ID="LookPretty",message="do i look pretty?",usesTypewriter=true};
            var e=(System.Collections.IEnumerator)HarmonyLib.AccessTools.Method(typeof(JournalController),"PlayMessageWithTypewriter").Invoke(j,new object[]{m});
            string old=j.textMeshPro.text;
            e.MoveNext();
            Assert("journal-typing",Zh(j.textMeshPro.text) && m.message=="do i look pretty?",j.textMeshPro.text);
            j.textMeshPro.text=old;
            j.isTyping=false;
        }
    }
}
