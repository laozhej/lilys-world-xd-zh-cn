using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using BepInEx;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;
using Yarn.Unity.Example;
using Newtonsoft.Json.Linq;
using LilyCN;

public sealed partial class Probe
{
#if LILY_MAC
    const string PhoneSample="line:73d25e43", SecLinkSample="line:8f331f08";
#else
    const string PhoneSample="line:7e6b60bd", SecLinkSample="line:488e9d08";
#endif
    static bool Zh(string s)=>s!=null && s.Any(c=>c>=0x4e00 && c<=0x9fff);
    static string Clip(string s,int length=80)=>String.IsNullOrEmpty(s)?"(empty)":s.Substring(0,Math.Min(length,s.Length)).Replace("\r","").Replace("\n","|");
    static string Drawn(TMP_Text t)
    {
        if(!t)return "";
        if(t.isActiveAndEnabled)
        {
            t.ForceMeshUpdate();
            return t.GetParsedText();
        }
        return t.textPreprocessor?.PreprocessText(t.text)??t.text;
    }
    static void Show(Component c)
    {
        var stack=new Stack<GameObject>();
        for(var t=c.transform;t;t=t.parent)stack.Push(t.gameObject);
        foreach(var go in stack) if(!go.activeSelf)go.SetActive(true);
    }
    static GameObject Named(string n)=>Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(x=>x && x.scene.IsValid() && x.name==n);
    static void Hide(string name)
    {
        var go=Named(name);
        if(go)go.SetActive(false);
    }
    IEnumerator Guard(string label,IEnumerator step)
    {
        while(true)
        {
            object value;
            try { if(!step.MoveNext())break; value=step.Current; }
            catch(Exception e){Assert(label,false,e.ToString());yield break;}
            if(value is IEnumerator child && !(child is CustomYieldInstruction))yield return Guard(label,child);
            else yield return value;
        }
    }
    void FontTest()
    {
        var data=JObject.Parse(File.ReadAllText(Path.Combine(Paths.PluginPath,"LilyCN","zh-CN.json")));
        string all=data["glyphs"].Value<string>();
        var source=LocalizationManager.Sources.First(s=>s.GetTermData("Chinese")!=null);
        int cn=source.GetLanguageIndex(Plugin.Chinese);
        var font=source.FindAsset("LilyCN NotoSansSC SDF") as TMP_FontAsset;
        int anchors=source.mTerms.Count(t=>(int)t.TermType==9 && t.Languages[cn]==font.name);
        int misses=all.Count(x=>!font.HasCharacter(x));
        Assert("multi-atlas",font.isMultiAtlasTexturesEnabled && font.atlasTextureCount>1 && misses==0 && anchors==14,
            $"chars={all.Length} missing={misses} textures={font.atlasTextureCount} resources={anchors}");
        var terms=(JObject)data["i2"];int checkedTerms=0;
        foreach(var r in terms.Properties())if(source.mTerms.Any(t=>t.Term==r.Name && t.Languages[cn]==(string)r.Value))checkedTerms++;
        Assert("I2",checkedTerms==352,$"checked={checkedTerms} code={source.mLanguages[cn].Code}");
    }
    IEnumerator Exercise(int scene,bool chinese)
    {
        if(LocalizationManager.CurrentLanguage!=(chinese?Plugin.Chinese:Plugin.English))
        {
            Switch(chinese?Plugin.Chinese:Plugin.English);
            yield return new WaitForSecondsRealtime(.5f);
        }
        yield return Guard("font-test",FontStep());
        yield return Guard("load",Explore(scene));
        if(SceneManager.GetActiveScene().buildIndex!=scene)yield break;
        if(scene==5){
            LogButtons();
            Switch(Plugin.English);yield return new WaitForSecondsRealtime(.5f);yield return Shot("reset-en");
            Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.5f);yield return Shot("reset-cn");
            yield break;
        }
        if(scene==3){
            var t=All<TextMeshProUGUI>().First(x=>PathOf(x).Contains("Credits button"));
            Assert("credits",Zh(Drawn(t)),Clip(Drawn(t)));
            var btn=t.GetComponentInParent<Button>();
            if(btn){btn.onClick.Invoke();yield return new WaitForSecondsRealtime(1.1f);yield return Shot("credits");}
            yield break;
        }
        var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(ok){if(!RealClick(ok))ok.onClick.Invoke();yield return new WaitForSecondsRealtime(.6f);}
        yield return Guard("yarn",DialogueTest(scene,chinese));
        yield return Guard("video",Videos(scene,chinese));
        if(!chinese)yield break;
        if(scene==2)
        {
            yield return Guard("calculator",CalculatorTest());
            foreach(Type t in new[]{typeof(AudioPlayer),typeof(VoicePlay),typeof(MeditationPlayer),typeof(VoicePlayIris),typeof(VoiceNotePlayer)})
                yield return Guard("audio-"+t.Name,AudioTest(t));
            yield return Guard("consoles",ConsoleTest());
        }
        if(scene==4)yield return Guard("audio-VoicePlayerThree",AudioTest(typeof(VoicePlayerThree)));
        yield return Guard("phone",Voicemail());
        if(scene==2){
            yield return Guard("palster",Palster());
            AuditPrefabs(); DynamicTest();
        }
    }
    IEnumerator FontStep(){FontTest();yield break;}
    IEnumerator DialogueTest(int scene,bool chinese)
    {
        var expected=(JObject)JObject.Parse(File.ReadAllText(Path.Combine(Paths.PluginPath,"LilyCN","zh-CN.json")))["yarn"];
        var runners=All<DialogueRunner>().Where(r=>r.yarnProject).ToArray();
        int checkedLines=0,wrong=0,parsed=0;
        var parser=runners.First(r=>r.isActiveAndEnabled || r.yarnProject!=null).Dialogue;
        parser.LanguageCode=chinese?"zh-CN":"en-US";
        foreach(var p in Resources.FindObjectsOfTypeAll<YarnProject>())
        {
            var runner=runners.FirstOrDefault(r=>r.yarnProject==p);
            var provider=runner?.lineProvider as TextLineProvider;
            if(!provider)provider=runner?.GetComponent<TextLineProvider>();
            if(!provider)provider=All<TextLineProvider>().First();
            var old=provider.YarnProject;
            provider.YarnProject=p;
            var table=(JObject)expected[p.name.Replace(" ","")];
            foreach(var prop in table.Properties())
            {
                var line=provider.GetLocalizedLine(new Yarn.Line{ID=prop.Name,Substitutions=Array.Empty<string>()});
                var en=p.baseLocalization.GetLocalizedString(prop.Name);
                var answer=chinese?(string)prop.Value:en;
                if(line==null || line.TextID!=prop.Name || line.RawText!=answer || string.IsNullOrEmpty(en))wrong++;
                try {
                    var marked=parser.ParseMarkup(line.RawText);
                    if(!String.IsNullOrEmpty(marked.Text))parsed++;
                } catch(Exception e){Logger.LogWarning("Yarn parse "+prop.Name+" "+e.Message);}
                checkedLines++;
            }
            provider.YarnProject=old;
            Logger.LogInfo("Checked all providers for "+p.name+" count="+table.Count);
        }
        Assert("Yarn-parse",parsed==checkedLines,$"parsed={parsed} total={checkedLines}");
        Assert("Yarn-lookup",wrong==0 && checkedLines==(scene==2?739:199),$"zh={chinese} checked={checkedLines} wrong={wrong}");
        if(scene==2)
        {
            var runner=runners.First(r=>r.yarnProject.name=="Phone Chat Program");
            var helper=runner.GetComponent<PhoneChatDialogueHelper>();
            Show(helper.bubbleParent);
            yield return null;
            var history=helper.bubbleParent.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(x=>x.name=="LilyIrisEarlyConvo");
            if(history){
                string prev=Drawn(history);
                Assert("history-language",Zh(prev)==chinese && prev.Contains("lilypad89"),Clip(prev));
            }
            yield return new WaitForSecondsRealtime(2);
            var option=helper.optionsContainer.GetComponentsInChildren<OptionView>(true).FirstOrDefault(x=>x.isActiveAndEnabled && x.IsInteractable());
            if(option) {
                var o=option.GetComponentInChildren<TextMeshProUGUI>();
                Assert("PhoneChat-option",o && Zh(Drawn(o))==chinese,Clip(Drawn(o)));
                option.InvokeOptionSelected();
                yield return new WaitForSecondsRealtime(4.5f);
            }
            var labels=helper.bubbleParent.GetComponentsInChildren<TextMeshProUGUI>(true);
            var live=labels.Where(t=>PathOf(t).Contains("Clone") && t.text.Contains("irislovesdogs")).ToArray();
            foreach(var item in live.Take(4))Logger.LogInfo($"Phone actual {item.isActiveAndEnabled} {Clip(Drawn(item))}");
            Assert("PhoneChat-auto",live.Any(t=>Zh(t.text)==chinese),$"count={live.Length} active={live.Count(t=>t.isActiveAndEnabled)}");
            if(live.Length==0)
            {
                var l=runner.lineProvider.GetLocalizedLine(new Yarn.Line{ID=PhoneSample,Substitutions=Array.Empty<string>()});
                l.Text=runner.Dialogue.ParseMarkup(l.RawText);
                helper.RunLine(l,()=>{});
                yield return new WaitForSecondsRealtime(.5f);
                var t=helper.bubbleParent.GetComponentsInChildren<TextMeshProUGUI>(true).Last(t=>t.text.Contains("irislovesdogs"));
                Assert("PhoneChat-RunLine",Zh(Drawn(t))==chinese && t.isActiveAndEnabled,Clip(Drawn(t)));
            }
            yield return Shot("dialogue");
            Hide("IrisMessengerParent");
        }
        yield return Browse("seclink.com/1087409");
        var sec=All<DialogueRunner>().Where(r=>r.yarnProject && r.yarnProject.name=="SeclinkChat").OrderByDescending(x=>x.isActiveAndEnabled).First();
        var view=sec.GetComponent<PhoneChatDialogueHelper>();
        Show(sec);
        yield return new WaitForSecondsRealtime(.8f);
        if(view && view.bubbleParent)
        {
            Show(view.bubbleParent); view.SetChatPaused(false);
            yield return new WaitForSecondsRealtime(2.5f);
            var t=view.bubbleParent.GetComponentsInChildren<TextMeshProUGUI>(true).LastOrDefault(x=>x.text.Contains("<b>Alex</b>")&&PathOf(x).Contains("Clone"));
            if(!t && sec.lineProvider)
            {
                var line=sec.lineProvider.GetLocalizedLine(new Yarn.Line{ID=SecLinkSample,Substitutions=Array.Empty<string>()});
                line.Text=sec.Dialogue.ParseMarkup(line.RawText);
                view.RunLine(line,()=>{});
                yield return new WaitForSecondsRealtime(.5f);
                t=view.bubbleParent.GetComponentsInChildren<TextMeshProUGUI>(true).LastOrDefault(x=>x.text.Contains("<b>Alex</b>") && PathOf(x).Contains("Clone"));
            }
            Logger.LogInfo("sec state="+sec.isActiveAndEnabled+" node="+sec.CurrentNodeName+" provider="+sec.lineProvider?.LocaleCode+" children="+view.bubbleParent.childCount+" texts="+string.Join("/",view.bubbleParent.GetComponentsInChildren<TextMeshProUGUI>(true).Where(q=>q.isActiveAndEnabled).Select(q=>Clip(q.text,30)).Take(10)));
            Assert("SecLink-bubble",t && Zh(Drawn(t))==chinese && t.isActiveAndEnabled,t?Clip(Drawn(t)):"no bubble");
            yield return Shot("seclink");
        }
        Hide("BrowserParent"); Hide("DuplicateSceneBrowserParent");
    }
    IEnumerator Videos(int scene,bool chinese)
    {
        var vs=All<VideoSubtitles>();
        int n=0;
        foreach(var v in vs)
        {
            n+=v.subtitles.Count(x=>!String.IsNullOrWhiteSpace(x.chineseText));
            var f=v.subtitles[0];
            AccessTools.Method(typeof(VideoSubtitles),"UpdateSubtitleAtTime").Invoke(v,new object[]{(f.startTime+f.endTime)/2});
            Assert("video-cue",v.subtitleText.text==(chinese?f.chineseText:f.englishText),v.videoPlayer?.clip?.name+" "+Clip(v.subtitleText.text));
        }
        Assert("video-rows",n==(scene==2?109:123),$"rows={n} players={vs.Length}");
        var selected=vs.First(x=>x.subtitles.Length==(scene==2?8:29));
        Show(selected);
        Show(selected.subtitleText);
        yield return new WaitForSecondsRealtime(.45f);
        var player=selected.videoPlayer;
        player.Play();
        float deadline=Time.realtimeSinceStartup+8;
        while((!player.isPlaying || player.time<.22 || String.IsNullOrEmpty(selected.subtitleText.text)) && Time.realtimeSinceStartup<deadline)yield return null;
        string rendered=Drawn(selected.subtitleText);
        Assert("video-playing",player.isPlaying && rendered.Length>0 && Zh(rendered)==chinese,$"time={player.time:F2} text={Clip(rendered)}");
        yield return Shot("video");
        player.Stop();
        Hide("IrisThreatParent");Hide("finalevideo");
    }
    IEnumerator CalculatorTest()
    {
        var c=All<Calculator>().First();
        Show(c);yield return null;
        c.OnClearPressed();c.OnNumberPressed("1");c.OnOperatorPressed("+");c.OnNumberPressed("2");c.OnEqualsPressed();
        Assert("calculator-math",c.displayText.text=="3",c.displayText.text);
        c.OnClearPressed();foreach(var s in "0140")c.OnNumberPressed(s.ToString());
        c.OnEqualsPressed();yield return new WaitForSecondsRealtime(.35f);
        Logger.LogInfo($"Calc before: raw={c.displayText.text} font={c.displayText.font.name} fs={c.displayText.fontSize} active={c.displayText.isActiveAndEnabled} chars={c.displayText.textInfo.characterCount} mode={c.displayText.overflowMode} bounds={c.displayText.rectTransform.rect} truncated={c.displayText.isTextTruncated}");
        Assert("calculator-puzzle",Zh(Drawn(c.displayText)),Clip(Drawn(c.displayText)));
        yield return Shot("calculator");
        Hide("CalculatorParent");
    }
    IEnumerator AudioTest(Type t)
    {
        if(t==typeof(VoiceNotePlayer)) yield return Browse("flutter.com/theradiantpath");
        if(t==typeof(VoicePlayerThree))yield return Browse("theradiantpath.com/lilyhan/private/lilymedia/584");
        var x=Resources.FindObjectsOfTypeAll(t).OfType<MonoBehaviour>().OrderByDescending(o=>o.isActiveAndEnabled).ThenByDescending(o=>PathOf(o).Contains("Clone")).First(c=>c.enabled && c.gameObject.scene.IsValid() && t.GetField("subtitleText").GetValue(c) is TMP_Text);
        var label=(TMP_Text)t.GetField("subtitleText").GetValue(x);
        var audio=(AudioSource)t.GetField("audioSource").GetValue(x);
        Show(x); Show(audio); Show(label);
        yield return new WaitForSecondsRealtime(.45f);
        if(!x.isActiveAndEnabled || !audio.isActiveAndEnabled){Show(x);Show(audio);Show(label);yield return new WaitForSecondsRealtime(.3f);}
        Logger.LogInfo($"audio state {x.name} enabled={x.isActiveAndEnabled} active={audio.isActiveAndEnabled} path={PathOf(x)}");
        var dict=t.GetField("subtitleDictionary")?.GetValue(x) as IDictionary;
        if(dict!=null)
        {
            int n=0,filled=0;
            foreach(Array a in dict.Values)foreach(var v in a){n++;if(!String.IsNullOrEmpty((string)v.GetType().GetField("chineseText").GetValue(v)))filled++;}
            Assert("tracks-"+t.Name,(test.StartsWith("stock")?filled<n:filled==n) && n>0,$"{filled}/{n}");
        }
        else if(x is VoiceNotePlayer vp)
        {
            int count=vp.subtitlesSet1.Concat(vp.subtitlesSet2).Concat(vp.subtitlesSet3).Count(i=>!String.IsNullOrEmpty(i.chineseText));
            Assert("voice-note-rows",count==8,count.ToString());
        }
        if(x is VoiceNotePlayer note)Logger.LogInfo($"note: enabled={x.isActiveAndEnabled} label={label.isActiveAndEnabled} audio={audio.isActiveAndEnabled} set={note.activeSubtitles} clip={note.voiceClip?.name} path={PathOf(x)}");
        if(x is VoiceNotePlayer){
            Canvas.ForceUpdateCanvases();
            var scroll=label.GetComponentInParent<ScrollRect>();
            if(scroll && scroll.content && scroll.viewport){
                var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,label.rectTransform);
                float dy=scroll.content.rect.height-scroll.viewport.rect.height;
                if(dy>0)scroll.verticalNormalizedPosition=Mathf.Clamp01(scroll.verticalNormalizedPosition+(scroll.viewport.rect.center.y-bounds.center.y)/dy);
                scroll.StopMovement();
            }
        }
        audio.Stop();audio.time=0;
        AccessTools.Method(t,"TogglePlayPause").Invoke(x,null);
        float deadline=Time.realtimeSinceStartup+6;
        while((!audio.isPlaying || audio.time<.15f || (!test.StartsWith("stock") && !Zh(label.text))) && Time.realtimeSinceStartup<deadline)yield return null;
        Assert("audio-playing-"+t.Name,audio.isPlaying && (test.StartsWith("stock")?!Zh(Drawn(label)):Zh(Drawn(label))), $"time={audio.time:F2} text={Clip(Drawn(label))}");
        yield return Shot(t.Name);
        audio.Stop();
        foreach(var name in new[]{"VoicePlayerParent","SimonVAParent","ActualSecretDiaryParent","IrisParent","BrowserParent","DuplicateSceneBrowserParent"})Hide(name);
    }
    IEnumerator ConsoleTest()
    {
        var c=All<ConsoleHackAnimationLocalized>().First();
        Show(c);
        // Both commands are typed one character at a time. Wait for the end of the upload path.
        float deadline=Time.realtimeSinceStartup+30;
        do { yield return null; }
        while(!c.consoleText.text.Contains(":/lily_backup\"") && Time.realtimeSinceStartup<deadline);
        string commands=c.consoleText.text;
        Assert("console-hack",commands.Contains("用户") && commands.Contains("--remote=radiantpath-server.net --target=LILY-PC")
            && commands.Contains("--destination=\"radiantpath-server.net:/lily_backup\""));
        Hide("CommandPromptStartParent");
        var d=All<ConsoleTransferInterrupted>().First();
        Show(d);yield return new WaitForSecondsRealtime(.5f);
        Assert("console-interrupted",Zh(d.consoleText.text) && d.consoleText.text.Contains("--target=mainframe.net --authkey="));
        yield return Shot("console");
        Hide("CommandPromptFinishParent");
    }
    IEnumerator Voicemail()
    {
        yield return Browse("callnow.com");
        var d=All<PhoneDialer>().OrderByDescending(x=>x.isActiveAndEnabled).ThenByDescending(x=>PathOf(x).Contains("Clone")).First();
        Show(d);yield return new WaitForSecondsRealtime(.5f);
        d.Clear();d.AddDigit("1");d.Call();
        Assert("dial-error",Zh(Drawn(d.errorText)),Clip(Drawn(d.errorText)));
        var a=d.voicemailAudioObject.GetComponent<AudioSource>();
        Show(a);foreach(char digit in d.targetNumber)d.AddDigit(digit.ToString());
        d.Call();yield return new WaitForSecondsRealtime(.5f);
        Assert("voicemail",a.isPlaying && Zh(Drawn(d.subtitleText)) && d.voicemailSubtitles.Count(x=>!String.IsNullOrEmpty(x.chineseText))==9,Clip(Drawn(d.subtitleText)));
        yield return Shot("phone");
        // An in-game dialogue can dismiss the CallNow tab at about 5.6 s.
        // Sample audio playback inside the first spoken cue, not by wall time.
        var cue=d.voicemailSubtitles[1];
        float deadline=Time.realtimeSinceStartup+9f;
        while(a.isPlaying && a.time<cue.startTime+.08f && Time.realtimeSinceStartup<deadline)yield return null;
        string spoken=Drawn(d.subtitleText);
        Assert("vm-speech",a.isPlaying && a.time>=cue.startTime && a.time<=cue.endTime &&
            d.subtitleText.isActiveAndEnabled && spoken==cue.chineseText && Zh(spoken),$"time={a.time:F3} "+Clip(spoken));
        yield return Shot("message");
        d.HangUp();
        Hide("BrowserParent"); Hide("DuplicateSceneBrowserParent");
    }
    IEnumerator Browse(string addr)
    {
        var browser=Named("BrowserParent")??Named("DuplicateSceneBrowserParent");
        if(browser) Show(browser.transform);
        yield return new WaitForSecondsRealtime(.5f);
        var bar=All<AddressBarSystem>().OrderByDescending(x=>x.isActiveAndEnabled).First();
        Show(bar);
        string start=addr.StartsWith("seclink.")?"seclink.com":addr.StartsWith("palster.")?"palster.com":addr.StartsWith("theradiant")?"theradiantpath.com":addr;
        bar.OpenInNewTab(start);
        yield return new WaitForSecondsRealtime(1.5f);
        var site=All<Website>().Where(x=>x.ContainsPageAddress(addr)).OrderByDescending(x=>x.isActiveAndEnabled).ThenByDescending(x=>x.name.Contains("(Clone)")).FirstOrDefault();
        if(site){
            Show(site);
            var item=site.pages.FirstOrDefault(p=>p.pageAddresses.Contains(addr));
            if(addr.StartsWith("theradiant"))foreach(var r in site.pages.Where(p=>p.pagePrefab && p.pagePrefab.name.Contains("LilyPic"))) Logger.LogInfo("Voice parent page: "+r.pageAddresses[0]);
            if(site.MainTabID=="Palster" || site.MainTabID=="Secret Chat"){
                var lm=All<LoginManager>().FirstOrDefault();
                if(lm)lm.SetSiteLoggedIn(site.MainTabID,true,true);
            }
            site.SwitchPages(addr,false,true);
            yield return new WaitForSecondsRealtime(.65f);
            Logger.LogInfo("QA site="+site.name+" active="+site.isActiveAndEnabled+" page="+item?.pagePrefab?.name+" visible="+item?.pagePrefab?.activeInHierarchy);
        }
        Logger.LogInfo("QA browser: "+addr+" active="+bar.isActiveAndEnabled);
    }
    IEnumerator Palster()
    {
        yield return Browse("palster.com/profiles/alexm");
        var targetSite=All<Website>().Where(s=>s.MainTabID=="Palster" && s.isActiveAndEnabled).OrderByDescending(x=>x.name.Contains("Clone")).First();
        foreach(var p in targetSite.pages)
            if(p.pagePrefab && p.pagePrefab.name.Contains("PalsterLogin"))p.pagePrefab.SetActive(false);
        var t=targetSite.GetComponentsInChildren<TextMeshProUGUI>(true).Where(x=>x.name=="AboutAlexDesc" && PathOf(x).Contains("/AlexPalster/")).OrderByDescending(x=>x.isActiveAndEnabled).First();
        Logger.LogInfo("post "+PathOf(t)+" active="+t.isActiveAndEnabled);
        Show(t);yield return new WaitForSecondsRealtime(.6f);
        foreach(var p in targetSite.pages.Where(x=>x.pagePrefab && x.pagePrefab.activeInHierarchy))
            Logger.LogInfo("Visible Palster page: "+p.pagePrefab.name);
        Assert("Palster",t.isActiveAndEnabled && Zh(Drawn(t)), Clip(Drawn(t)));
        yield return Shot("palster");
    }
}
