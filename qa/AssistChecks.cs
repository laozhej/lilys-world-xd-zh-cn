using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using BepInEx;
using I2.Loc;
using LilyCN;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;
using Yarn.Unity.Example;

// 0.4.0 Chinese-only clues and assist mode. assist2/assist4 drive Assist.Press, the
// step a real F6 press reaches, with the key listener paused. assistpagesA2, B2 and A4
// check and photograph the pages that carry a clue, in both modes. assistlogin2/4 type
// the Chinese answers into the game's own boxes and submit them.
public sealed partial class Probe
{
    const string AssistPref="LilyCN Assist";
    static JObject clueData;
    static JObject ClueData()=>clueData??(clueData=JObject.Parse(File.ReadAllText(Path.Combine(Paths.PluginPath,"LilyCN","zh-CN.json"))));
    static Dictionary<string,string> Clues()=>ClueData()["clues"].ToObject<Dictionary<string,string>>();
    static string Shown(TMP_Text t)=>t.textPreprocessor?.PreprocessText(t.text)??t.text;
    static string ClipEnd(string s)=>s.Length>70?s.Substring(s.Length-70):s;
    IEnumerator SetAssist(bool on)
    {
        if(Assist.On!=on)Assist.Press();
        yield return Settle();
    }
    IEnumerator AssistRoute(int scene)
    {
        var host=Listeners().First();
        host.enabled=false;
        if(Now!=Plugin.Chinese){Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.6f);}
        if(Assist.On)Assist.Press();
        Assert("assist-default",!Assist.On && PlayerPrefs.GetInt(AssistPref,0)==0,$"on={Assist.On}");
        yield return Guard("load",Explore(scene));
        if(SceneManager.GetActiveScene().buildIndex!=scene)yield break;
        host=Listeners().First();
        host.enabled=false;
        var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(ok){if(!RealClick(ok))ok.onClick.Invoke();yield return new WaitForSecondsRealtime(.8f);}
        foreach(var obj in All<Transform>().Where(x=>x.name.StartsWith("Recyclebinparent",StringComparison.OrdinalIgnoreCase)))obj.gameObject.SetActive(false);
        if(test.StartsWith("assistlogin"))
        {
            yield return Guard("logins",AssistLogins(scene));
            host.enabled=true;
            yield break;
        }
        if(test.StartsWith("assistpages"))
        {
            yield return Guard("pages",AssistPages(scene));
            host.enabled=true;
            yield break;
        }
        yield return Guard("labels",AssistLabels(scene));
        yield return Guard("modes",AssistModes());
        if(scene==2)
        {
            yield return Guard("calculator",AssistCalculator());
            yield return Guard("playlist",AssistPlaylist());
            yield return Guard("maze",AssistMaze());
            yield return Guard("chat",AssistChat());
        }
        if(scene==4)yield return Guard("screenshot",AssistScreenshot());
        yield return Guard("answers",AssistAnswers());
        yield return SetAssist(false);
        Assert("assist-end",!Assist.On && PlayerPrefs.GetInt(AssistPref,0)==0);
        host.enabled=true;
    }
    // Every label in the scene, visible or not: which clue texts does it carry, and does
    // the switch change exactly those labels and nothing else?
    IEnumerator AssistLabels(int scene)
    {
        var clues=Clues();
        var labels=All<TextMeshProUGUI>().Where(t=>!string.IsNullOrEmpty(t.text) && !PathOf(t).EndsWith("TaskbarClock/TimeLabel",StringComparison.Ordinal)).ToArray();
        var plain=labels.ToDictionary(t=>t,Shown);
        var source=labels.ToDictionary(t=>t,t=>t.text);
        yield return SetAssist(true);
        int wrong=0,changed=0,moved=0;
        var seen=new Dictionary<string,List<string>>();
        foreach(var t in labels.Where(t=>t))
        {
            string now=Shown(t),was=plain[t];
            if(t.text!=source[t])moved++;
            bool context=was!=now && now.StartsWith(was+"（",StringComparison.Ordinal);
            string want=clues.TryGetValue(was,out var both)?both:was;
            if(now!=want && !(context && PathOf(t).Contains("/MusicPlayerParent/"))){wrong++;Logger.LogInfo($"Assist unexpected {PathOf(t)} {Clip(was,60)} -> {Clip(now,60)}");}
            if(now==was)continue;
            changed++;
            if(!seen.TryGetValue(was,out var paths))seen.Add(was,paths=new List<string>());
            paths.Add(PathOf(t));
        }
        File.WriteAllText(Path.Combine(folder,test+"-clues-seen.json"),JsonConvert.SerializeObject(seen,Formatting.Indented));
        Assert("assist-labels",wrong==0 && changed>0 && moved==0,$"labels={labels.Length} changed={changed} texts={seen.Count} wrong={wrong} source-changed={moved}");
        yield return SetAssist(false);
        int differ=labels.Count(t=>t && Shown(t)!=plain[t]);
        Assert("assist-round-trip",differ==0,$"differ={differ}");
    }
    IEnumerator AssistModes()
    {
        var a=Labels();
        yield return new WaitForSecondsRealtime(1.2f);
        var cn=Labels();
        var moving=new HashSet<int>(a.Keys.Where(k=>cn.ContainsKey(k) && a[k]!=cn[k]));
        var watch=System.Diagnostics.Stopwatch.StartNew();
        bool pressed=Assist.Press();
        float call=(float)watch.Elapsed.TotalMilliseconds,frame=0;
        var notice=Resources.FindObjectsOfTypeAll<TextMeshProUGUI>().FirstOrDefault(t=>t && t.name=="Message" && t.transform.root.GetComponent<LanguageKeys>());
        for(int i=0;i<6;i++){yield return null;frame=Math.Max(frame,Time.unscaledDeltaTime*1000);}
        Assert("assist-press",pressed && Assist.On && PlayerPrefs.GetInt(AssistPref,0)==1,$"call={call:F0}ms frame={frame:F0}ms");
        Assert("assist-timing",call+frame<1000);
        var root=notice?notice.GetComponentInParent<Canvas>():null;
        Assert("assist-notice",root && root.isActiveAndEnabled && notice.text.Contains("已开启") && !root.GetComponent<GraphicRaycaster>() && notice.textInfo.characterCount==notice.text.Length,
            notice?$"{notice.text} chars={notice.textInfo.characterCount} order={root.sortingOrder}":"missing");
        // F8 shows English whatever the mode; F6 does nothing until it is released.
        LanguageKeys.Step(false,true);
        yield return Settle();
        Assert("assist-during-peek",!Assist.Press() && Assist.On && Now==Plugin.English);
        LanguageKeys.Step(false,false);
        yield return Settle();
        Assert("assist-after-peek",Assist.On && Now==Plugin.Chinese);
        LanguageKeys.Step(true,false);
        yield return Settle();
        Assert("assist-in-english",!Assist.Press() && Assist.On && Now==Plugin.English);
        LanguageKeys.Step(true,false);
        yield return Settle();
        // The saved choice is what the next start reads.
        AccessTools.Property(typeof(Assist),"On").SetValue(null,false);
        AccessTools.Method(typeof(Assist),"Load").Invoke(null,null);
        Assert("assist-saved",Assist.On);
        yield return SetAssist(false);
        Assert("assist-notice-off",notice && notice.text.Contains("已关闭"),notice?notice.text:"missing");
        yield return new WaitForSecondsRealtime(3.2f);
        Assert("assist-notice-gone",root && !root.gameObject.activeSelf);
        var back=Labels();
        var d=Differ("assist-back",cn,back,moving);
        Assert("assist-restore",d.Count==0,$"differ={d.Count}");
    }
    IEnumerator Both(string name,TMP_Text t,string plain,string both)
    {
        yield return SetAssist(false);
        string p=Drawn(t);
        yield return Shot(name+"-plain");
        yield return SetAssist(true);
        string b=Drawn(t);
        yield return Shot(name+"-assist");
        Assert("clue-"+name,p==plain && b==both,$"plain={Clip(p,60)} assist={Clip(b,60)}");
        yield return SetAssist(false);
    }
    IEnumerator AssistCalculator()
    {
        var c=All<Calculator>().First();
        Show(c);yield return null;
        c.OnClearPressed();foreach(var s in "0140")c.OnNumberPressed(s.ToString());
        c.OnEqualsPressed();yield return new WaitForSecondsRealtime(.35f);
        yield return Both("calculator",c.displayText,"俄亥俄州","俄亥俄州（Ohio）");
        c.OnClearPressed();
        Hide("CalculatorParent");
    }
    IEnumerator AssistPlaylist()
    {
        var titles=All<TextMeshProUGUI>().Where(t=>t.name=="TitleArtistText" && PathOf(t).Contains("/MusicPlayerParent/Content/SongsList/")).OrderBy(PathOf,StringComparer.Ordinal).ToArray();
        Show(titles[0]);
        yield return new WaitForSecondsRealtime(.6f);
        string all=string.Join("|",titles.Select(Drawn));
        Assert("clue-playlist",all=="看到这里了|太棒了|拍摄日期|连衣裙|红色|照片曝光|秘密|解开了",all);
        Assert("playlist-source",titles.All(t=>!Zh(t.text)),string.Join("|",titles.Select(t=>t.text)));
        yield return SetAssist(true);
        var tall=titles.Where(t=>{t.ForceMeshUpdate();return t.textInfo.lineCount!=1 || t.isTextTruncated;}).Select(Drawn).ToArray();
        Assert("playlist-one-line",tall.Length==0 && titles.All(t=>Drawn(t).Contains("（")),string.Join("|",tall));
        yield return SetAssist(false);
        var button=titles[2].GetComponentInParent<Button>();
        button.onClick.Invoke();
        yield return new WaitForSecondsRealtime(.5f);
        var chosen=All<TextMeshProUGUI>().Where(t=>PathOf(t).Contains("/MusicPlayerParent/") && t.name.StartsWith("SelectedSong",StringComparison.Ordinal)).ToArray();
        Logger.LogInfo("Selected song labels "+string.Join(" ; ",chosen.Select(t=>PathOf(t).Substring(PathOf(t).IndexOf("Content"))+"="+t.text+"/"+Drawn(t))));
        var label=chosen.First(t=>t.name=="SelectedSongText");
        yield return Both("playlist-song",label,"拍摄日期","拍摄日期（Date Of）");
        foreach(var a in All<AudioSource>().Where(a=>a.isPlaying))a.Stop();
        Hide("MusicPlayerParent");
    }
    // The karaoke song is named only in an English screenshot, so Chinese text covers its page.
    IEnumerator AssistScreenshot()
    {
        var pictures=All<Image>().Where(i=>i.GetComponents<MonoBehaviour>().Any(m=>m.GetType().Name=="PictureText")).ToArray();
        Assert("screenshot-found",pictures.Length>0,string.Join(" ; ",pictures.Select(PathOf)));
        foreach(var picture in pictures)
        {
            string name="screenshot"+Array.IndexOf(pictures,picture);
            var before=picture.sprite;
            var shown=Reveal(picture);
            if(!before || before.name!="s1")picture.sprite=pictures.Select(p=>p.sprite).First(s=>s && s.name=="s1");
            yield return new WaitForSecondsRealtime(.4f);
            var page=picture.transform.Find("Lily CN page");
            var label=page?page.GetComponentInChildren<TextMeshProUGUI>(true):null;
            Assert(name+"-shown",page && page.gameObject.activeInHierarchy);
            if(!label)continue;
            foreach(bool on in new[]{false,true})
            {
                yield return SetAssist(on);
                string text=Drawn(label);
                Assert(name+(on?"-assist":"-plain"),text.Contains(on?"《舞会皇后》（Dancing Queen）":"《舞会皇后》。") && text.EndsWith("跟我说起了",StringComparison.Ordinal) &&
                    label.preferredHeight<=label.rectTransform.rect.height && !label.isTextTruncated,$"size={label.fontSize:F1} height={label.preferredHeight:F0}/{label.rectTransform.rect.height:F0} {Clip(text,40)}");
                yield return Shot(name+(on?"-assist":"-plain"));
            }
            yield return SetAssist(false);
            LanguageKeys.Step(false,true);
            yield return Settle();
            Assert(name+"-english",!page.gameObject.activeSelf);
            yield return Shot(name+"-english");
            LanguageKeys.Step(false,false);
            yield return Settle();
            Assert(name+"-back",page.gameObject.activeSelf);
            picture.sprite=null;
            yield return null;yield return null;
            Assert(name+"-other-picture",!page.gameObject.activeSelf);
            picture.sprite=before;
            Conceal(shown);
        }
    }
    IEnumerator AssistMaze()
    {
        var word=All<TextMeshProUGUI>().First(t=>PathOf(t).EndsWith("/ScaryMazeRudimentaryParent/Game/Reveal/Text (TMP)",StringComparison.Ordinal));
        var shown=Reveal(word);
        yield return new WaitForSecondsRealtime(.4f);
        // the title screen lies over the first level until Start is pressed
        var game=word.transform;while(game.name!="Game")game=game.parent;
        var cover=game.parent.Find("Start");
        // without a mouse on the path the game would end at once
        var rules=game.GetComponent<MouseMazeGameUI>();
        if(rules)rules.enabled=false;
        if(cover)cover.gameObject.SetActive(false);
        game.gameObject.SetActive(true);
        yield return Both("maze",word,"紫外线灯","紫外线灯（black light）");
        Assert("maze-visible",word.isActiveAndEnabled && !word.isTextTruncated);
        if(cover)cover.gameObject.SetActive(true);
        if(rules)rules.enabled=true;
        Conceal(shown);
    }
    IEnumerator AssistChat()
    {
        var runner=All<DialogueRunner>().First(r=>r.yarnProject && r.yarnProject.name=="Phone Chat Program");
        var helper=runner.GetComponent<PhoneChatDialogueHelper>();
        Show(helper.bubbleParent);
        yield return new WaitForSecondsRealtime(2f);
        var dataType=AccessTools.Inner(typeof(PhoneChatDialogueHelper),"ChatMessageData");
        var clues=Clues();
        var ids=((JObject)ClueData()["yarn"]["PhoneChatProgram"]).Properties().Where(p=>clues.ContainsKey((string)p.Value)).Select(p=>p.Name).ToArray();
        int right=0,history=0;
        var rebuild=AccessTools.Method(typeof(PhoneChatDialogueHelper),"CreateBubbleFromHistory");
        var made=new List<TextMeshProUGUI>();
        foreach(var id in ids)
        {
            var l=runner.lineProvider.GetLocalizedLine(new Yarn.Line{ID=id,Substitutions=Array.Empty<string>()});
            l.Text=runner.Dialogue.ParseMarkup(l.RawText);
            helper.RunLine(l,()=>{});
            made.Add(helper.bubbleParent.GetComponentsInChildren(dataType,true).Last().GetComponentInChildren<TextMeshProUGUI>(true));
            // the same line as the game rebuilds it from a save
            var old=rebuild.Invoke(helper,new object[]{new PhoneChatDialogueHelper.ChatMessage{lineID=id,text="(history)",messageType=PhoneChatDialogueHelper.MessageType.Dialogue}}) as GameObject;
            made.Add(old.GetComponentInChildren<TextMeshProUGUI>(true));
        }
        yield return new WaitForSecondsRealtime(.6f);
        var before=made.Select(Shown).ToArray();
        var heights=made.Select(t=>t.rectTransform.rect.height).ToArray();
        yield return Shot("chat-plain");
        yield return SetAssist(true);
        int cut=0;
        for(int i=0;i<made.Count;i++)
        {
            string now=Shown(made[i]);
            if(clues.TryGetValue(before[i],out var both) && now==both){if(i%2==0)right++;else history++;}
            else Logger.LogInfo($"Chat clue {ids[i/2]} form={i%2} {Clip(before[i],60)} -> {Clip(now,60)}");
            if(made[i].isActiveAndEnabled){made[i].ForceMeshUpdate();if(made[i].preferredHeight>made[i].rectTransform.rect.height+1)cut++;}
        }
        yield return Shot("chat-assist");
        Assert("clue-chat",ids.Length>0 && right==ids.Length && history==ids.Length && cut==0,$"lines={ids.Length} live={right} history={history} taller-than-bubble={cut}");
        yield return SetAssist(false);
        int differ=made.Where((t,i)=>Shown(t)!=before[i] || Math.Abs(t.rectTransform.rect.height-heights[i])>.5f).Count();
        Assert("clue-chat-back",differ==0,$"differ={differ}");
        Hide("IrisMessengerParent");
    }
    // Both spellings pass the game's own checks in either mode.
    IEnumerator AssistAnswers()
    {
        var match=Private(typeof(UniversalLogin),"MatchesPassword");
        bool P(string typed,params string[] list)=>(bool)match.Invoke(null,new object[]{typed.ToLower(),true,"123",list.ToList()});
        var field=Private(typeof(UniversalLogin),"AnswerFieldMatches");
        var login=Activator.CreateInstance(AccessTools.Inner(typeof(UniversalLogin),"Login"));
        foreach(var f in new[]{"answerContainsMatch","answerIgnorePunctuation","answerIgnoreExtraSpaces"})Traverse.Create(login).Field(f).SetValue(true);
        bool F(string typed,params string[] list)=>(bool)field.Invoke(null,new object[]{login,typed,list.ToList()});
        var recovery=Private(typeof(ForgotPasswordRadiant),"HasMatch");
        bool R(string typed)=>(bool)recovery.Invoke(null,new object[]{new[]{"Evelyn Tan","evelyntan"},typed});
        foreach(bool on in new[]{false,true})
        {
            yield return SetAssist(on);
            string mode=on?"-assist":"-plain";
            Assert("answers-password"+mode,P("美即是痛","beautyispain") && P("beautyispain","beautyispain") && P("BeautyIsPain","beautyispain") && !P("美","beautyispain") && !P("痛即是美","beautyispain"));
            Assert("answers-lily"+mode,P("来找我123","comefindme123") && P("来找我１２３","comefindme123") && P("comefindme123","comefindme123") && !P("来找我","comefindme123") && !P("来找我124","comefindme123"));
            Assert("answers-quiz"+mode,F("舞会皇后","dancing queen","dancingqueen") && F("舞蹈皇后","dancing queen","dancingqueen") && F("Dancing Queen","dancing queen","dancingqueen") && !F("皇后","dancing queen","dancingqueen"));
            Assert("answers-leader"+mode,R("伊芙琳·谭") && R("伊芙琳谭") && R("伊夫林·谭") && R("谭伊芙琳") && R("evelyn tan") && !R("伊芙") && !R("谭"));
        }
        // Whatever a clue shows by default must itself be an accepted answer.
        var rows=ClueData()["answers"].ToArray();
        bool Listed(string en,string zh)=>rows.Any(r=>((string)r["en"])==en && r["zh"].Any(z=>(string)z==zh));
        var pairs=new[]{("the kite runner","追风筝的人"),("teleportation","瞬间移动"),("spoon buddy","勺子搭档"),("dancing queen","舞会皇后"),("liposuction","吸脂"),
            ("ohio","俄亥俄"),("black light","紫外线灯"),("calabasas","卡拉巴萨斯"),("beautyispain","美即是痛"),("comefindme123","来找我123")};
        var missing=pairs.Where(x=>!Listed(x.Item1,x.Item2)).Select(x=>x.Item2).ToArray();
        Assert("answers-shown",missing.Length==0,string.Join(",",missing));
        yield return SetAssist(false);
    }
    // Pages with clues, in groups (assistpagesA2, B2, A4) so each run stays short. Emoji
    // must draw as pictures, and neither mode may add an overlap English does not have.
    IEnumerator AssistPages(int scene)
    {
        string group=test.Substring("assistpages".Length,1);
        var found=0;
        var clues=Clues();
        foreach(string row in File.ReadAllLines(Path.Combine(folder,"clues"+scene+".txt")).Where(l=>l.StartsWith(group+"|",StringComparison.Ordinal)))
        {
            var parts=row.Split('|');
            string addr=parts[1],name=parts[2];
            yield return Browse(addr);
            var site=All<Website>().Where(x=>x.ContainsPageAddress(addr)).OrderByDescending(x=>x.isActiveAndEnabled).ThenByDescending(x=>x.name.Contains("(Clone)")).FirstOrDefault();
            var page=site?.pages.FirstOrDefault(p=>p.pageAddresses.Contains(addr))?.pagePrefab;
            Assert("page-"+name,page && page.activeInHierarchy,addr);
            if(!page)continue;
            var root=(RectTransform)page.transform;
            LanguageKeys.Step(false,true);
            yield return Settle();
            Canvas.ForceUpdateCanvases();
            var original=new HashSet<string>(Overlaps(root,name+"-english").Select(i=>string.Join("|",i)));
            LanguageKeys.Step(false,false);
            yield return Settle();
            var labels=page.GetComponentsInChildren<TextMeshProUGUI>().Where(t=>t.isActiveAndEnabled && clues.ContainsKey(Shown(t))).ToArray();
            found+=labels.Length;
            foreach(bool on in new[]{false,true})
            {
                yield return SetAssist(on);
                string tag=name+(on?"-assist":"-plain");
                Canvas.ForceUpdateCanvases();
                int pictures=0,raw=0;
                foreach(var t in page.GetComponentsInChildren<TextMeshProUGUI>().Where(t=>t.isActiveAndEnabled))
                {
                    int tags=System.Text.RegularExpressions.Regex.Matches(Shown(t),"<sprite ").Count;
                    if(tags==0)continue;
                    t.ForceMeshUpdate();
                    int drawn=t.textInfo.characterInfo.Take(t.textInfo.characterCount).Count(c=>c.elementType==TMP_TextElementType.Sprite);
                    pictures+=drawn;
                    if(drawn!=tags || t.GetParsedText().Contains("<sprite"))raw++;
                }
                Assert("sprites-"+tag,raw==0,$"pictures={pictures} wrong-labels={raw}");
                var extra=Overlaps(root,tag).Where(i=>!original.Contains(string.Join("|",i)) && !knownOverlaps.Any(k=>k[0]==name && i[1].EndsWith(k[1],StringComparison.Ordinal) && i[2].EndsWith(k[2],StringComparison.Ordinal))).ToList();
                Assert("layout-"+tag,extra.Count==0,$"clues={labels.Length} english={original.Count} new={extra.Count} "+string.Join(" ; ",extra.Take(3).Select(i=>i[0]+" "+ClipEnd(i[1])+" / "+ClipEnd(i[2]))));
                var cut=labels.Where(t=>t.isTextTruncated || t.isTextOverflowing && t.overflowMode!=TextOverflowModes.Overflow).ToArray();
                Assert("fits-"+tag,cut.Length==0,string.Join(" ; ",cut.Select(t=>ClipEnd(PathOf(t)))));
                // One picture for each part of the page that shows a clue.
                var scroll=page.GetComponentsInChildren<ScrollRect>().Where(s=>s.isActiveAndEnabled && s.content && s.viewport).OrderByDescending(s=>s.content.rect.height).FirstOrDefault();
                if(!scroll){yield return Shot(tag);continue;}
                float view=scroll.viewport.rect.height,range=scroll.content.rect.height-view,last=float.NegativeInfinity;
                int n=0;
                foreach(float top in labels.Where(t=>t.transform.IsChildOf(scroll.content)).Select(t=>{
                    var r=t.rectTransform;
                    return scroll.content.rect.yMax-scroll.content.InverseTransformPoint(r.TransformPoint(new Vector3(0,r.rect.yMax,0))).y;}).DefaultIfEmpty(0).OrderBy(y=>y))
                {
                    if(top<last+view*.6f)continue;
                    last=top;
                    scroll.verticalNormalizedPosition=range<=1?1:1f-Mathf.Clamp01((top-view*.12f)/range);
                    Canvas.ForceUpdateCanvases();
                    yield return null;
                    yield return Shot(tag+"-"+n++);
                }
                scroll.verticalNormalizedPosition=1;
            }
            yield return SetAssist(false);
            // Passwords sit in a panel that opens only after the right answer. Open it alone.
            var hidden=page.GetComponentsInChildren<TextMeshProUGUI>(true).Where(t=>!t.isActiveAndEnabled && clues.ContainsKey(Shown(t))).ToArray();
            for(int n=0;n<hidden.Length;n++)
            {
                var t=hidden[n];
                var form=t.GetComponentInParent<ForgotPasswordRadiant>(true);
                bool login=form && form.loginPanel && form.loginPanel.activeSelf;
                if(login)form.loginPanel.SetActive(false);
                var shown=Reveal(t);
                // Some of these belong to page versions the game never lays out, where English
                // runs past the box as well. Chinese may not need more room than English there. A
                // quarter of a line is allowed, since the two fonts round line height differently.
                LanguageKeys.Step(false,true);
                yield return Settle();
                t.ForceMeshUpdate();
                float room=Math.Max(t.rectTransform.rect.height,t.preferredHeight)+t.fontSize*.25f;
                LanguageKeys.Step(false,false);
                yield return Settle();
                foreach(bool on in new[]{false,true})
                {
                    yield return SetAssist(on);
                    string text=Drawn(t);
                    Assert($"hidden-{name}-{n}{(on?"-assist":"-plain")}",t.isActiveAndEnabled && !t.isTextTruncated && t.preferredHeight<=room,
                        $"lines={t.textInfo.lineCount} height={t.preferredHeight:F0} room={room:F0} {Clip(text,60)}");
                    yield return Shot($"{name}-hidden{n}{(on?"-assist":"-plain")}");
                }
                yield return SetAssist(false);
                Conceal(shown);
                if(login)form.loginPanel.SetActive(true);
                found++;
            }
        }
        Assert("pages-clues",found>0,"labels="+found);
    }
    // The game's own submit path: fill the box, submit, and see whether it lets the player in.
    IEnumerator Submit(string name,Func<UniversalLogin.Login,bool> which,Action<UniversalLogin.Login,bool> fill)
    {
        var attempt=Private(typeof(UniversalLogin),"AttemptLogin");
        var owner=All<UniversalLogin>().SelectMany(u=>u.loginList.Select(l=>new{u,l})).Where(x=>which(x.l))
            .OrderByDescending(x=>x.u.isActiveAndEnabled).ThenByDescending(x=>PathOf(x.u).Contains("(Clone)")).FirstOrDefault();
        Assert("login-found-"+name,owner!=null);
        if(owner==null)yield break;
        // open the window first, as a player would; the component wires itself up when shown
        Show(owner.u);
        var box=owner.l.passwordInput?owner.l.passwordInput:owner.l.answerFields.Select(f=>f.inputField).First();
        Show(box);
        yield return new WaitForSecondsRealtime(.5f);
        owner.l.successfulLogin=false;
        fill(owner.l,false);
        attempt.Invoke(owner.u,new object[]{owner.l,false});
        yield return new WaitForSecondsRealtime(.3f);
        bool wrong=owner.l.successfulLogin;
        fill(owner.l,true);
        attempt.Invoke(owner.u,new object[]{owner.l,false});
        yield return new WaitForSecondsRealtime(.5f);
        Assert("login-"+name,!wrong && owner.l.successfulLogin,$"wrong-answer-rejected={!wrong} accepted={owner.l.successfulLogin} assist={Assist.On}");
    }
    IEnumerator AssistLogins(int scene)
    {
        bool Has(UniversalLogin.Login l,string word)=>l.correctPasswords!=null && l.correctPasswords.Contains(word);
        if(scene==2)
        {
            yield return Submit("studyguide",l=>Has(l,"kiterunner"),(l,ok)=>l.passwordInput.text=ok?"追风筝的人":"追风筝");
            yield return Submit("secretfolder",l=>Has(l,"teleportation"),(l,ok)=>l.passwordInput.text=ok?"瞬间移动":"飞行");
            // Forgotten password: e-mail, the leader's real name, then the password shown on the page.
            yield return Browse("theradiantpath.com/membersarea/forgotpassword");
            var form=All<ForgotPasswordRadiant>().Where(f=>f.loginAcceptedAnswers.Contains("drfelixwhitmore@gmail.com")).OrderByDescending(f=>f.isActiveAndEnabled).First();
            Show(form);
            yield return new WaitForSecondsRealtime(.3f);
            form.loginInput.text="drfelixwhitmore@gmail.com";form.ValidateLogin();
            yield return new WaitForSecondsRealtime(.3f);
            form.securityInput.text="伊芙琳·谭";form.ValidateSecurity();
            yield return new WaitForSecondsRealtime(.5f);
            var label=form.unlockedPwPanel.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(t=>t.text.Contains("beautyispain"));
            Assert("recovery-opened",form.unlockedPwPanel.activeInHierarchy && label);
            if(label)
            {
                yield return SetAssist(true);
                label.ForceMeshUpdate();
                Assert("recovery-one-line",label.textInfo.lineCount==1 && !label.isTextTruncated,$"lines={label.textInfo.lineCount} size={label.fontSize:F1}");
            }
            if(label)yield return Both("recovery",label,"你的密码是“美即是痛”。","你的密码是“美即是痛”（beautyispain）。");
            yield return Browse("theradiantpath.com/membersarea");
            yield return Submit("whitmore",l=>Has(l,"beautyispain"),(l,ok)=>{l.usernameInput.text="drfelixwhitmore@gmail.com";l.passwordInput.text=ok?"美即是痛":"美即是美";});
        }
        else
        {
            yield return Browse("lilybfftest.com");
            string[] right={"勺子搭档","舞会皇后","猫"},bad={"勺子搭档","皇后","猫"};
            yield return Submit("bfftest",l=>l.answerFields!=null && l.answerFields.Any(f=>f.acceptedAnswers.Contains("dancing queen")),
                (l,ok)=>{for(int i=0;i<3;i++)l.answerFields[i].inputField.text=(ok?right:bad)[i];});
            var label=All<TextMeshProUGUI>().Where(t=>t.name=="Congratsanswer").OrderByDescending(t=>t.isActiveAndEnabled).First();
            yield return Both("bfftest-password",label,"我只好改了密码。\nradiantlilyhan@hotmail.com\n密码：来找我123","我只好改了密码。\nradiantlilyhan@hotmail.com\n密码：来找我123（comefindme123）");
            yield return Browse("theradiantpath.com/membersarea");
            yield return Submit("lily",l=>Has(l,"comefindme123"),(l,ok)=>{l.usernameInput.text="radiantlilyhan@hotmail.com";l.passwordInput.text=ok?"来找我123":"来找我";});
        }
    }
}
