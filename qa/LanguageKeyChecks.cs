using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BepInEx;
using I2.Loc;
using LilyCN;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;
using Yarn.Unity.Example;

// 0.2.3 in-game language keys. keys2/keys4 drive LanguageKeys.Step, the same
// per-frame logic real key presses reach through LanguageKeys.Update, with the
// listener paused so batch mode's empty keyboard cannot interfere. keysreal2
// runs windowed and waits for qa/keys.ps1 to post real F6/F7/F8 key messages.
public sealed partial class Probe
{
    static string Saved => PlayerPrefs.GetString("I2 Language","");
    static string Now => LocalizationManager.CurrentLanguage;
    static LanguageKeys[] Listeners() => Resources.FindObjectsOfTypeAll<LanguageKeys>().Where(x=>x).ToArray();
    static Dictionary<int,string> Labels()
    {
        var map=new Dictionary<int,string>();
        // What the player sees: drawn text, font, the size after auto-sizing, spacing and box.
        // The taskbar clock changes by itself and is left out.
        foreach(var t in All<TextMeshProUGUI>().Where(t=>t.isActiveAndEnabled && !PathOf(t).EndsWith("TaskbarClock/TimeLabel",StringComparison.Ordinal)))
        {
            var r=t.rectTransform.rect;
            map[t.GetInstanceID()]=$"{PathOf(t)} | {Drawn(t).Replace("\n","|")} | {t.font?.name} {t.fontSize:F2} " +
                $"space={t.lineSpacing:F2} margin={t.margin} {t.alignment} {r.width:F1}x{r.height:F1}";
        }
        return map;
    }
    // Labels present in both snapshots whose text, font or layout differ.
    List<int> Differ(string label,Dictionary<int,string> a,Dictionary<int,string> b,HashSet<int> skip)
    {
        var diff=a.Keys.Where(k=>b.ContainsKey(k) && !skip.Contains(k) && a[k]!=b[k]).ToList();
        foreach(var k in diff.Take(8))Logger.LogInfo($"Diff {label}\n  A {a[k]}\n  B {b[k]}");
        int added=b.Keys.Count(k=>!a.ContainsKey(k)), gone=a.Keys.Count(k=>!b.ContainsKey(k));
        Logger.LogInfo($"Compare {label} common={a.Keys.Count(b.ContainsKey)} differ={diff.Count} added={added} gone={gone} skipped={skip.Count}");
        return diff;
    }
    static int ZhCount(Dictionary<int,string> m) => m.Values.Count(v=>Zh(v.Split(new[]{" | "},StringSplitOptions.None)[1]));
    IEnumerator Settle()
    {
        // I2 localizes one frame later from its coroutine; TMP re-meshes after that.
        for(int i=0;i<4;i++)yield return null;
        yield return new WaitForSecondsRealtime(.25f);
    }
    // Frame cost of one key step: the call itself plus the worst of the next frames.
    float lastCall, lastFrame;
    IEnumerator Timed(bool sw,bool peek)
    {
        var watch=Stopwatch.StartNew();
        LanguageKeys.Step(sw,peek);
        lastCall=(float)watch.Elapsed.TotalMilliseconds;
        lastFrame=0;
        for(int i=0;i<6;i++){yield return null;lastFrame=Math.Max(lastFrame,Time.unscaledDeltaTime*1000);}
        yield return Settle();
    }
    static JObject yarnTables;
    bool YarnIs(bool cn,out string detail)
    {
        if(yarnTables==null)yarnTables=(JObject)JObject.Parse(File.ReadAllText(Path.Combine(Paths.PluginPath,"LilyCN","zh-CN.json")))["yarn"];
        // A provider's project can stay empty until its runner starts (scene 4's
        // SecLink); the runner on the same object names the project then.
        YarnProject Project(TextLineProvider p)=>p.YarnProject?p.YarnProject:p.GetComponent<DialogueRunner>()?.yarnProject;
        var providers=All<TextLineProvider>().Where(p=>Project(p) && yarnTables[Project(p).name.Replace(" ","")]!=null).ToArray();
        string want=cn?"zh-CN":"en-US";
        int wrong=providers.Count(p=>p.textLanguageCode!=want);
        string line="";
        var first=providers.FirstOrDefault();
        if(first)
        {
            var project=Project(first);
            var table=(JObject)yarnTables[project.name.Replace(" ","")];
            var id=table.Properties().First(p=>!string.IsNullOrEmpty((string)p.Value) && Zh((string)p.Value)).Name;
            var old=first.YarnProject;
            first.YarnProject=project;
            line=first.GetLocalizedLine(new Yarn.Line{ID=id,Substitutions=Array.Empty<string>()})?.RawText??"";
            first.YarnProject=old;
        }
        detail=$"providers={providers.Length} wrong={wrong} line={Clip(line,40)}";
        return providers.Length>0 && wrong==0 && Zh(line)==cn;
    }
    IEnumerator KeysRoute(int scene)
    {
        var listeners=Listeners();
        Assert("keys-listener",listeners.Length==1 && listeners[0].isActiveAndEnabled,$"count={listeners.Length}");
        if(listeners.Length!=1)yield break;
        var host=listeners[0];
        host.enabled=false;
        if(Now!=Plugin.Chinese){Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.6f);}
        Assert("keys-start",Now==Plugin.Chinese && Saved==Plugin.Chinese,$"now={Now} saved={Saved}");

        // Start screen: a button clicked during a peek becomes the saved choice.
        LanguageKeys.Step(false,true);
        yield return Settle();
        Assert("keys-boot-peek",Now==Plugin.English && Saved==Plugin.Chinese && LanguageKeys.Peeking,$"now={Now} saved={Saved}");
        yield return Shot("boot-peek");
        Switch(Plugin.English);
        yield return new WaitForSecondsRealtime(.4f);
        LanguageKeys.Step(false,true);
        yield return Settle();
        Assert("keys-button-during-peek",Now==Plugin.English && Saved==Plugin.English && !LanguageKeys.Peeking,$"now={Now} saved={Saved}");
        LanguageKeys.Step(false,false);
        yield return Settle();
        Assert("keys-button-kept",Now==Plugin.English && Saved==Plugin.English,$"now={Now} saved={Saved}");
        LanguageKeys.Step(true,false);
        yield return Settle();
        Assert("keys-boot-switch",Now==Plugin.Chinese && Saved==Plugin.Chinese,$"now={Now} saved={Saved}");

        yield return Guard("load",Explore(scene));
        if(SceneManager.GetActiveScene().buildIndex!=scene)yield break;
        var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(ok){if(!RealClick(ok))ok.onClick.Invoke();yield return new WaitForSecondsRealtime(.8f);}
        listeners=Listeners();
        Assert("keys-survives-load",listeners.Length==1 && listeners[0]==host,$"count={listeners.Length}");
        host.enabled=false;

        // Labels that change on their own (clock, typing effects) are not language effects.
        var a=Labels();
        yield return new WaitForSecondsRealtime(1.5f);
        var cn=Labels();
        var moving=new HashSet<int>(a.Keys.Where(k=>cn.ContainsKey(k) && a[k]!=cn[k]));
        bool yarn_y0=YarnIs(true,out string y0);
        Assert("keys-scene-chinese",ZhCount(cn)>0 && yarn_y0,$"labels={cn.Count} zh={ZhCount(cn)} moving={moving.Count} {y0}");
        yield return Shot("cn");
        float idle=0;
        for(int i=0;i<6;i++){yield return null;idle=Math.Max(idle,Time.unscaledDeltaTime*1000);}

        // Hold F8: everything that was translated shows the original, nothing is saved.
        yield return Timed(false,true);
        float peekCall=lastCall,peekFrame=lastFrame;
        var peek=Labels();
        bool yarn_y1=YarnIs(false,out string y1);
        Assert("keys-peek",Now==Plugin.English && Saved==Plugin.Chinese && LanguageKeys.Peeking && yarn_y1,
            $"now={Now} saved={Saved} zh={ZhCount(peek)}/{peek.Count} {y1}");
        Assert("keys-peek-display",ZhCount(peek)<ZhCount(cn)/4,$"zh before={ZhCount(cn)} during={ZhCount(peek)}");
        foreach(var v in peek.Values.Where(v=>Zh(v.Split(new[]{" | "},StringSplitOptions.None)[1])).Take(12))Logger.LogInfo("Peek still Chinese "+Clip(v,140));
        yield return Shot("peek");
        LanguageKeys.Step(false,true);
        LanguageKeys.Step(true,true);
        yield return Settle();
        Assert("keys-switch-ignored-while-peeking",Now==Plugin.English && Saved==Plugin.Chinese && LanguageKeys.Peeking,$"now={Now} saved={Saved}");

        // Release F8: every label returns to its exact Chinese text, font and layout.
        yield return Timed(false,false);
        float backCall=lastCall,backFrame=lastFrame;
        var back=Labels();
        var d1=Differ("peek-release",cn,back,moving);
        bool yarn_y2=YarnIs(true,out string y2);
        Assert("keys-release",Now==Plugin.Chinese && Saved==Plugin.Chinese && !LanguageKeys.Peeking && yarn_y2 && d1.Count==0,
            $"now={Now} saved={Saved} differ={d1.Count} {y2}");
        Logger.LogInfo($"Timing scene={scene} idle-frame={idle:F1}ms peek-call={peekCall:F1}ms peek-frame={peekFrame:F1}ms release-call={backCall:F1}ms release-frame={backFrame:F1}ms labels={cn.Count}");
        Assert("keys-timing",peekFrame<1000 && backFrame<1000,$"idle={idle:F0}ms peek={peekCall:F0}+{peekFrame:F0}ms release={backCall:F0}+{backFrame:F0}ms");

        // F7: saved switch, identical to the peek view, then back.
        yield return Timed(true,false);
        float switchFrame=lastFrame;
        var en=Labels();
        var d2=Differ("peek-vs-switch",peek,en,moving);
        bool yarn_y3=YarnIs(false,out string y3);
        Assert("keys-switch-english",Now==Plugin.English && Saved==Plugin.English && yarn_y3 && d2.Count==0,
            $"now={Now} saved={Saved} same-as-peek={d2.Count==0} frame={switchFrame:F0}ms {y3}");
        yield return Shot("switch-en");
        yield return Timed(true,false);
        var again=Labels();
        var d3=Differ("switch-back",cn,again,moving);
        bool yarn_y4=YarnIs(true,out string y4);
        Assert("keys-switch-chinese",Now==Plugin.Chinese && Saved==Plugin.Chinese && yarn_y4 && d3.Count==0,
            $"now={Now} saved={Saved} differ={d3.Count} {y4}");

        // Losing focus mid-peek (Alt+Tab) ends the peek.
        LanguageKeys.Step(false,true);
        yield return Settle();
        host.SendMessage("OnApplicationFocus",false);
        yield return Settle();
        Assert("keys-focus-loss",Now==Plugin.Chinese && Saved==Plugin.Chinese && !LanguageKeys.Peeking,$"now={Now} saved={Saved}");
        LanguageKeys.Step(false,false);

        // Rapid taps of F8, one frame apart, settle back to the same screen.
        for(int i=0;i<10;i++){LanguageKeys.Step(false,true);yield return null;LanguageKeys.Step(false,false);yield return null;}
        yield return Settle();
        var rapid=Labels();
        var d4=Differ("rapid",cn,rapid,moving);
        Assert("keys-rapid",Now==Plugin.Chinese && Saved==Plugin.Chinese && !LanguageKeys.Peeking && d4.Count==0,$"differ={d4.Count}");
        // Rapid F7 presses end where an even count should.
        for(int i=0;i<6;i++){LanguageKeys.Step(true,false);yield return null;}
        yield return Settle();
        var even=Labels();
        var d5=Differ("rapid-switch",cn,even,moving);
        Assert("keys-rapid-switch",Now==Plugin.Chinese && Saved==Plugin.Chinese && d5.Count==0,$"differ={d5.Count}");
        yield return Shot("end");
        if(scene==2)yield return Guard("chat",ChatTrip());
        if(scene==2)yield return Guard("seclink",SecLinkTrip());
        // A dense web page with Chinese-only layout rules (auto-size, margins).
        yield return Guard("page",PageTrip(scene==2?"iriswangmailer.com/notes-on-rage":"theradiantpath.com/lilyhan/seraphine"));
        host.enabled=true;
    }
    // Delivered chat bubbles follow the language; the saved history text does not.
    IEnumerator ChatTrip()
    {
        var runner=All<DialogueRunner>().First(r=>r.yarnProject && r.yarnProject.name=="Phone Chat Program");
        var helper=runner.GetComponent<PhoneChatDialogueHelper>();
        Show(helper.bubbleParent);
        yield return new WaitForSecondsRealtime(2.5f);
        var dataType=HarmonyLib.AccessTools.Inner(typeof(PhoneChatDialogueHelper),"ChatMessageData");
        var field=HarmonyLib.AccessTools.Field(dataType,"message");
        TextMeshProUGUI Deliver(string id)
        {
            var l=runner.lineProvider.GetLocalizedLine(new Yarn.Line{ID=id,Substitutions=Array.Empty<string>()});
            l.Text=runner.Dialogue.ParseMarkup(l.RawText);
            helper.RunLine(l,()=>{});
            var last=helper.bubbleParent.GetComponentsInChildren(dataType,true).Last();
            return last.GetComponentInChildren<TextMeshProUGUI>(true);
        }
        string Stored(TextMeshProUGUI t)=>(field.GetValue(t.GetComponentInParent(dataType)) as PhoneChatDialogueHelper.ChatMessage)?.text;
        Dictionary<int,string> Bubbles()=>helper.bubbleParent.GetComponentsInChildren(dataType,true)
            .Select(c=>c.GetComponentInChildren<TextMeshProUGUI>(true)).Where(t=>t).ToDictionary(t=>t.GetInstanceID(),t=>t.text);
        string[] Options()=>helper.optionsContainer && helper.optionsContainer.activeInHierarchy?
            helper.optionsContainer.GetComponentsInChildren<OptionView>().Select(o=>Drawn(o.GetComponentInChildren<TextMeshProUGUI>())).ToArray():new string[0];

        // A bubble rebuilt the way the game restores saved history (CreateBubbleFromHistory).
        if(yarnTables==null)yarnTables=(JObject)JObject.Parse(File.ReadAllText(Path.Combine(Paths.PluginPath,"LilyCN","zh-CN.json")))["yarn"];
        var named=((JObject)yarnTables["PhoneChatProgram"]).Properties().Select(p=>p.Name)
            .First(id=>{var en=runner.yarnProject.baseLocalization.GetLocalizedString(id)??"";
                return en.StartsWith("Them:",StringComparison.Ordinal) && en.Length>40;});
        var rebuild=HarmonyLib.AccessTools.Method(typeof(PhoneChatDialogueHelper),"CreateBubbleFromHistory");
        bool optionsShown=helper.optionsContainer && helper.optionsContainer.activeSelf;
        var made=rebuild.Invoke(helper,new object[]{new PhoneChatDialogueHelper.ChatMessage{lineID=named,text="(history)",messageType=PhoneChatDialogueHelper.MessageType.Dialogue}}) as GameObject;
        if(optionsShown)helper.optionsContainer.SetActive(true);  // the rebuild hides pending options
        var history=made?made.GetComponentInChildren<TextMeshProUGUI>(true):null;
        string historyCn=history?history.text:"";
        Assert("chat-history-bubble",history && Zh(historyCn) && historyCn.Contains(":"),$"id={named} text={Clip(historyCn,40)}");

        var first=Deliver(PhoneSample);
        yield return new WaitForSecondsRealtime(.6f);
        if(optionsShown)helper.optionsContainer.SetActive(true);
        string firstCn=first.text, firstStored=Stored(first);
        var cn=Bubbles();
        var cnOptions=Options();
        Assert("chat-chinese",Zh(firstCn) && cn.Values.Count(Zh)>0,$"bubbles={cn.Count} zh={cn.Values.Count(Zh)} options={cnOptions.Length} line={Clip(firstCn,40)}");
        yield return Shot("chat-cn");

        yield return Timed(false,true);
        var peek=Bubbles();
        var peekOptions=Options();
        Assert("chat-peek",!Zh(first.text) && peek.Values.Count(Zh)==0 && peekOptions.All(o=>!Zh(o)) && Stored(first)==firstStored,
            $"zh={peek.Values.Count(Zh)}/{peek.Count} options-zh={peekOptions.Count(Zh)}/{peekOptions.Length} line={Clip(first.text,40)} stored-unchanged={Stored(first)==firstStored}");
        foreach(var v in peek.Values.Where(Zh).Take(6))Logger.LogInfo("Chat peek still Chinese "+Clip(v,100));
        // A line that arrives during the peek shows in English, then follows the release.
        var during=Deliver(PhoneSample);
        yield return new WaitForSecondsRealtime(.6f);
        string duringText=during.text;
        yield return Shot("chat-peek");

        yield return Timed(false,false);
        var back=Bubbles();
        var backOptions=Options();
        int differ=cn.Keys.Count(k=>back.ContainsKey(k) && back[k]!=cn[k]);
        Assert("chat-release",differ==0 && first.text==firstCn && Stored(first)==firstStored && cnOptions.SequenceEqual(backOptions),
            $"differ={differ} options-same={cnOptions.SequenceEqual(backOptions)}");
        Assert("chat-history-round-trip",history && history.text==historyCn && back.ContainsKey(history.GetInstanceID()) &&
            peek.TryGetValue(history.GetInstanceID(),out var hp) && !Zh(hp) && hp.Contains(":"),
            $"peek={Clip(peek.TryGetValue(history.GetInstanceID(),out var p2)?p2:"",40)} back={Clip(history?history.text:"",40)}");
        Assert("chat-arrived-during-peek",!Zh(duringText) && Zh(during.text) && during.text==firstCn && !Zh(Stored(during)),
            $"during={Clip(duringText,30)} after={Clip(during.text,30)} stored={Clip(Stored(during),30)}");
        yield return Shot("chat-back");
        Hide("IrisMessengerParent");
    }
    // SecLink uses the same chat helper inside the browser.
    IEnumerator SecLinkTrip()
    {
        yield return Browse("seclink.com/1087409");
        var sec=All<DialogueRunner>().Where(r=>r.yarnProject && r.yarnProject.name=="SeclinkChat").OrderByDescending(x=>x.isActiveAndEnabled).First();
        var view=sec.GetComponent<PhoneChatDialogueHelper>();
        Show(sec);
        yield return new WaitForSecondsRealtime(.8f);
        Show(view.bubbleParent);
        view.SetChatPaused(false);
        yield return new WaitForSecondsRealtime(2.5f);
        var l=sec.lineProvider.GetLocalizedLine(new Yarn.Line{ID=SecLinkSample,Substitutions=Array.Empty<string>()});
        l.Text=sec.Dialogue.ParseMarkup(l.RawText);
        view.RunLine(l,()=>{});
        yield return new WaitForSecondsRealtime(.6f);
        var dataType=HarmonyLib.AccessTools.Inner(typeof(PhoneChatDialogueHelper),"ChatMessageData");
        Dictionary<int,string> Bubbles()=>view.bubbleParent.GetComponentsInChildren(dataType,true)
            .Select(c=>c.GetComponentInChildren<TextMeshProUGUI>(true)).Where(t=>t).ToDictionary(t=>t.GetInstanceID(),t=>t.text);
        var cn=Bubbles();
        Assert("seclink-chinese",cn.Count>0 && cn.Values.Count(Zh)>0 && Zh(cn.Values.Last()),$"bubbles={cn.Count} zh={cn.Values.Count(Zh)} last={Clip(cn.Values.LastOrDefault(),50)}");
        yield return Shot("seclink-cn");
        yield return Timed(false,true);
        var peek=Bubbles();
        Assert("seclink-peek",peek.Count==cn.Count && peek.Values.Count(Zh)==0,$"zh={peek.Values.Count(Zh)}/{peek.Count} last={Clip(peek.Values.LastOrDefault(),50)}");
        yield return Shot("seclink-peek");
        yield return Timed(false,false);
        var back=Bubbles();
        int differ=cn.Keys.Count(k=>!back.ContainsKey(k) || back[k]!=cn[k]);
        Assert("seclink-release",differ==0,$"differ={differ}");
    }
    IEnumerator PageTrip(string addr)
    {
        yield return Browse(addr);
        yield return new WaitForSecondsRealtime(.8f);
        var a=Labels();
        yield return new WaitForSecondsRealtime(1.5f);
        var cn=Labels();
        var moving=new HashSet<int>(a.Keys.Where(k=>cn.ContainsKey(k) && a[k]!=cn[k]));
        Assert("page-chinese",ZhCount(cn)>20 && Now==Plugin.Chinese,$"{addr} labels={cn.Count} zh={ZhCount(cn)} moving={moving.Count}");
        yield return Shot("page-cn");
        yield return Timed(false,true);
        float peekCall=lastCall,peekFrame=lastFrame;
        var peek=Labels();
        Assert("page-peek",Now==Plugin.English && Saved==Plugin.Chinese && ZhCount(peek)<ZhCount(cn)/4,$"zh before={ZhCount(cn)} during={ZhCount(peek)}");
        foreach(var v in peek.Values.Where(v=>Zh(v.Split(new[]{" | "},StringSplitOptions.None)[1])).Take(12))Logger.LogInfo("Page peek still Chinese "+Clip(v,140));
        yield return Shot("page-peek");
        yield return Timed(false,false);
        float backCall=lastCall,backFrame=lastFrame;
        var back=Labels();
        var d=Differ("page-release",cn,back,moving);
        Assert("page-release",Now==Plugin.Chinese && Saved==Plugin.Chinese && d.Count==0,$"differ={d.Count}");
        Logger.LogInfo($"Timing page={addr} labels={cn.Count} peek-call={peekCall:F1}ms peek-frame={peekFrame:F1}ms release-call={backCall:F1}ms release-frame={backFrame:F1}ms");
        Assert("page-timing",peekFrame<1000 && backFrame<1000,$"labels={cn.Count} peek={peekCall:F0}+{peekFrame:F0}ms release={backCall:F0}+{backFrame:F0}ms");
        yield return Shot("page-back");
    }

    // Windowed run. qa/keys.ps1 posts WM_KEYDOWN/WM_KEYUP to the game window; each
    // stage writes a marker file the script waits for before sending the next key.
    IEnumerator RealKeys(int scene)
    {
        if(Now!=Plugin.Chinese){Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.6f);}
        yield return Guard("load",Explore(scene));
        var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(ok){if(!RealClick(ok))ok.onClick.Invoke();yield return new WaitForSecondsRealtime(.8f);}
        var listeners=Listeners();
        Assert("real-listener",listeners.Length==1 && listeners[0].isActiveAndEnabled,$"count={listeners.Length} focus={Application.isFocused}");
        var stages=new (string name,Func<bool> done)[]{
            ("peek-down",()=>Now==Plugin.English && Saved==Plugin.Chinese && LanguageKeys.Peeking),
            ("peek-up",()=>Now==Plugin.Chinese && Saved==Plugin.Chinese && !LanguageKeys.Peeking),
            ("switch-en",()=>Now==Plugin.English && Saved==Plugin.English),
            ("switch-cn",()=>Now==Plugin.Chinese && Saved==Plugin.Chinese),
            ("assist-on",()=>Assist.On && PlayerPrefs.GetInt(AssistPref,0)==1),
            ("assist-off",()=>!Assist.On && PlayerPrefs.GetInt(AssistPref,0)==0),
        };
        foreach(var s in stages)
        {
            File.WriteAllText(Path.Combine(folder,test+"-wait-"+s.name+".txt"),"ready");
            float until=Time.realtimeSinceStartup+25;
            while(!s.done() && Time.realtimeSinceStartup<until)yield return null;
            yield return Settle();
            Assert("real-"+s.name,s.done(),$"now={Now} saved={Saved} peeking={LanguageKeys.Peeking} focus={Application.isFocused}");
            if(s.name=="peek-down")yield return Shot("real-peek");
            if(s.name.StartsWith("assist"))yield return WindowShot("real-"+s.name);
            File.WriteAllText(Path.Combine(folder,test+"-done-"+s.name+".txt"),"done");
            if(!s.done())yield break;
        }
        yield return Shot("real-end");
    }
    // The assist notice is drawn over the finished frame, so take the whole window.
    IEnumerator WindowShot(string name)
    {
        yield return new WaitForEndOfFrame();
        var frame=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(folder,test+"-"+name+".png"),frame.EncodeToPNG());
        Destroy(frame);
    }
}
