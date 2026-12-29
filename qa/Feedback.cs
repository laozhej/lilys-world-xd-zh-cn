using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity.Example;
using LilyCN;
using Newtonsoft.Json;

// 0.2.2 player feedback: typed answers, room inspection lines and page layout.
public sealed partial class Probe
{
    static List<GameObject> Reveal(Component c)
    {
        var shown=new List<GameObject>();
        var stack=new Stack<GameObject>();
        for(var t=c.transform;t;t=t.parent)stack.Push(t.gameObject);
        foreach(var go in stack)if(!go.activeSelf){go.SetActive(true);shown.Add(go);}
        return shown;
    }
    static void Conceal(List<GameObject> shown)
    {
        for(int i=shown.Count-1;i>=0;i--)if(shown[i])shown[i].SetActive(false);
    }
    static MethodInfo Private(Type t,string name)=>AccessTools.Method(t,name);
    static Type Answers=>typeof(Plugin).Assembly.GetType("LilyCN.Answers");

    IEnumerator FeedbackRoute(int scene)
    {
        if(LocalizationManager.CurrentLanguage!=Plugin.Chinese){Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.5f);}
        if(scene==2)yield return Guard("start-password",StartPassword());
        yield return Explore(scene);
        var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(ok){if(!RealClick(ok))ok.onClick.Invoke();yield return new WaitForSecondsRealtime(.6f);}
        foreach(var obj in All<Transform>().Where(x=>x.name.StartsWith("Recyclebinparent",StringComparison.OrdinalIgnoreCase)))obj.gameObject.SetActive(false);
        bool checks=!test.Contains("pages") && !test.Contains("scan");
        if(scene==2 && checks)
        {
            yield return Guard("chat-answers",ChatAnswers());
            yield return Guard("login-answers",LoginAnswers());
            yield return Guard("flavor",FlavorLines());
            yield return Guard("popups",Popups());
        }
        if(test.Contains("scan"))
        {
            yield return Guard("scan-cn",ScanPages("cn"));
            LocalizationManager.SetLanguageAndCode(Plugin.English,"en-US",false,true);
            yield return new WaitForSecondsRealtime(1f);
            yield return Guard("scan-en",ScanPages("en"));
            LocalizationManager.SetLanguageAndCode(Plugin.Chinese,"zh-CN",false,true);
            yield return new WaitForSecondsRealtime(.5f);
            yield break;
        }
        string list=Path.Combine(folder,"feedback"+scene+".txt");
        if(File.Exists(list))foreach(string line in File.ReadAllLines(list))
        {
            var parts=line.Split('|');
            if(parts.Length<2)continue;
            yield return Guard("page-"+parts[1],FeedbackPage(parts[0],parts[1]));
        }
        if(scene==2 && checks)yield return Guard("laptop",LaptopAnswer());
    }
    IEnumerator StartPassword()
    {
        var start=All<StartScreen>().FirstOrDefault();
        Assert("start-screen",start!=null && start.rightPassword=="cat",start?.rightPassword);
        var loose=AccessTools.Method(Answers,"Loose");
        bool L(string typed,params string[] expected)=>(bool)loose.Invoke(null,new object[]{typed,expected});
        Assert("start-cat",L("猫","cat") && L(" Cat ","cat") && L("ｃａｔ","cat") && !L("狗","cat") && !L("dog","cat"));
        yield break;
    }
    IEnumerator ChatAnswers()
    {
        var word=Private(typeof(PhoneChatDialogueHelper),"ContainsAsWholeWord");
        bool W(string a,string b)=>(bool)word.Invoke(null,new object[]{a,b});
        // The game's ASCII behaviour must stay exactly the same.
        Assert("word-ascii",W("ohio","ohio") && W("it says Ohio!","ohio") && !W("ohios","ohio") && !W("xohio","ohio") &&
            W("post op notes","post op") && !W("lipos","lipo") && W("4/8/68","4/8/68"));
        Assert("word-cjk",W("答案是ohio吧","ohio") && W("Ｏｈｉｏ","ohio") && W("1968年4月8日","1968") &&
            W("是吸脂术后注意事项","吸脂") && W("E。Tan","e.tan") && !W("吸烟","吸脂"));
        var helper=All<PhoneChatDialogueHelper>().FirstOrDefault(h=>h.variableStorage);
        Assert("phone-helper",helper!=null);
        if(helper==null)yield break;
        var keywords=Traverse.Create(helper).Field("correctKeywords").GetValue<List<string>>();
        var saved=keywords.ToList();
        helper.SetCorrectAnswers("liposuction, aftercare, post-operative, instructions, post-op, post op, postop, lipo");
        Assert("keywords-lipo",keywords.Contains("liposuction") && keywords.Contains("吸脂") && keywords.Contains("术后"),string.Join(",",keywords));
        helper.SetCorrectAnswers("calabasas");
        Assert("keywords-city",keywords.Contains("卡拉巴萨斯"),string.Join(",",keywords));
        helper.SetCorrectAnswers("melanielove19");
        Assert("keywords-unchanged",keywords.Count==1 && keywords[0]=="melanielove19",string.Join(",",keywords));
        keywords.Clear();keywords.AddRange(saved);
        var storage=helper.variableStorage;
        var last=Traverse.Create(helper).Field("lastPlayerAnswer");
        string savedAnswer=last.GetValue<string>();
        storage.TryGetValue("$stripCorrectAnswer",out string savedStrip);
        storage.TryGetValue("$stripCorrectAnswerCount",out float savedCount);
        string Strip(string answer,string list)
        {
            last.SetValue(answer);
            helper.StripForCorrectAnswers(list);
            storage.TryGetValue("$stripCorrectAnswer",out string s);
            return s;
        }
        const string dates="4/8/68,04/08/1968,4/8/1968,4-8-1968,4-8-68,04-08-68,04-08-1968,April 8,1968";
        const string secret="maze, teleportation, teleport, diet, exercise, work out, simon, boyd";
        Assert("strip-calculator",Strip("我觉得是计算器","0140,calculator")=="calculator");
        Assert("strip-english",Strip("the calculator","0140,calculator")=="calculator" && Strip("0140","0140,calculator")=="0140");
        Assert("strip-date",Strip("1968年4月8日",dates)=="1968" && Strip("生日是4月8日",dates)=="April 8");
        Assert("strip-secret",Strip("里面有瞬间移动",secret)=="teleportation" && Strip("迷宫游戏的说明",secret)=="maze");
        const string glyphs="number, numbers, #, num, numberal, code, symbol, digit, figure,ohio";
        Assert("strip-two-words",Strip("数字密码",glyphs)=="number" && Strip("奇怪的符号和数字",glyphs)=="number" && Strip("一串密码",glyphs)=="code" && Strip("饮食记录里有迷宫游戏的说明",secret)=="maze");
        Assert("strip-none",Strip("不知道",secret)=="");
        last.SetValue(savedAnswer);
        storage.SetValue("$stripCorrectAnswer",savedStrip??"");
        storage.SetValue("$stripCorrectAnswerCount",savedCount);
        var input=helper.inputField;
        Assert("chat-input",input!=null);
        if(input)
        {
            string before=input.text;
            var help=AccessTools.Method(Answers,"Help");
            input.text="帮助";help.Invoke(null,new object[]{helper});
            bool asked=input.text=="help";
            input.text="帮我看看这个";help.Invoke(null,new object[]{helper});
            bool kept=input.text=="帮我看看这个";
            input.text=before;
            Assert("help-alias",asked && kept);
        }
        yield break;
    }
    IEnumerator LoginAnswers()
    {
        var match=Private(typeof(UniversalLogin),"MatchesPassword");
        bool P(string typed,params string[] list)=>(bool)match.Invoke(null,new object[]{typed.ToLower(),true,"123",list.ToList()});
        string[] etan={"etan","e tan","e. tan","tane","e-tan"};
        string[] book={"thekiterunner","kiterunner","kite runner","the kite runner"};
        string[] power={"teleportation","location","teleport","tele port","relocate","travel"};
        string[] birth={"april 8, 1968","april 8 1968","4/8/1968","4/8/68","04/08/1968","481968"};
        string[] code={"20030325","2003-3-25","3-25-2003","2003 3 25"};
        Assert("login-original",P("E. Tan",etan) && P("kiterunner",book) && P("teleport",power) && P("4/8/1968",birth) && P("20030325",code));
        Assert("login-punctuation",P("E.Tan",etan) && P(" e.tan ",etan) && P("ＥＴａｎ",etan) && P("E。Tan",etan));
        Assert("login-chinese",P("追风筝的人",book) && P("《追风筝的人》",book) && P("瞬间移动",power));
        Assert("login-dates",P("1968年4月8日",birth) && P("1968-04-08",birth) && P("2003年3月25日",code) && P("19680408",birth) && P("1968 4 8",birth) && P("1968 04 08",birth) &&
            P("3月25日","0325") && P("3月25号","0325") && !P("3月26日","0325") && !P("19680804",birth) && !P("19681340",birth));
        Assert("login-wrong",!P("E Tam",etan) && !P("风筝",book) && !P("飞行",power) && !P("1968年8月4日",birth) && !P("",etan));
        var user=Private(typeof(UniversalLogin),"MatchesUsername");
        Assert("login-user",(bool)user.Invoke(null,new object[]{"lilypad088＠hotmail.com",true,"x",new List<string>{"lilypad088@hotmail.com"}}) &&
            !(bool)user.Invoke(null,new object[]{"lilypad089@hotmail.com",true,"x",new List<string>{"lilypad088@hotmail.com"}}));
        var field=Private(typeof(UniversalLogin),"AnswerFieldMatches");
        var login=Activator.CreateInstance(AccessTools.Inner(typeof(UniversalLogin),"Login"));
        Traverse.Create(login).Field("answerContainsMatch").SetValue(true);
        Traverse.Create(login).Field("answerIgnorePunctuation").SetValue(true);
        Traverse.Create(login).Field("answerIgnoreExtraSpaces").SetValue(true);
        bool F(string typed,params string[] list)=>(bool)field.Invoke(null,new object[]{login,typed,list.ToList()});
        Assert("quiz-answers",F("spoon buddy","spoon buddy","spoon buddies") && F("我们是勺子搭档","spoon buddy","spoon buddies") &&
            F("猫","cat","kitty","feline") && F("Spoon-Buddy","spoon buddy") && F("舞后","dancing queen","dancingqueen") && !F("狗","cat","kitty","feline") &&
            !F("熊猫","cat","kitty","feline") && !F("猫头鹰","cat","kitty","feline") && F("当然是猫啦","cat","kitty","feline"));
        var recovery=Private(typeof(ForgotPasswordRadiant),"HasMatch");
        Assert("recovery",(bool)recovery.Invoke(null,new object[]{new[]{"Evelyn Tan","evelyntan"},"evelyn.tan"}) &&
            !(bool)recovery.Invoke(null,new object[]{new[]{"Evelyn Tan","evelyntan"},"emma tan"}));
        yield break;
    }
    IEnumerator FlavorLines()
    {
        var want=new Dictionary<string,string>{{"Doortext","你还没准备好离开。"},{"outsidetext","你必须待在屋里。"},{"Polaroidtext","笑一个！"},{"LampFlavortext","灯泡该换了。"}};
        var triggers=All<FlavorTextTrigger_UI>().Where(t=>t.localizedTemplate && want.ContainsKey(t.localizedTemplate.name)).ToArray();
        Assert("flavor-triggers",triggers.Select(t=>t.localizedTemplate.name).Distinct().Count()==want.Count,"found="+triggers.Length);
        foreach(var name in want.Keys)
        {
            var trigger=triggers.FirstOrDefault(t=>t.localizedTemplate.name==name);
            if(!trigger)continue;
            var box=trigger.textBox;
            var shown=Reveal(box);
            if(box.IsOpen)box.HideImmediate();
            trigger.OnPointerClick(null);
            yield return new WaitForSecondsRealtime(1.2f);
            string drawn=Drawn(box.textLabel);
            Logger.LogInfo($"Flavor {name} trigger={PathOf(trigger)} box={PathOf(box)} label={PathOf(box.textLabel)} template={Clip(trigger.localizedTemplate.text)} fallback={Clip(trigger.fallbackEnglish)} open={box.IsOpen} voicemail={PhoneObjectiveController.IsVoicemailPlaying} full={Clip(Traverse.Create(box).Field("fullText").GetValue<string>())}");
            Assert("flavor-"+name,drawn==want[name],drawn);
            if(name=="Doortext")yield return Shot("flavor-door");
            box.HideImmediate();
            Conceal(shown);
        }
    }
    IEnumerator Popups()
    {
        foreach(var item in new[]{"QuizWarning Parent|quizwarning","EvelynTanSurgeryParent|surgery"})
        {
            var p=item.Split('|');
            var root=All<RectTransform>().FirstOrDefault(x=>x.name==p[0]);
            if(!root){Assert("popup-"+p[1],false,"missing");continue;}
            var shown=Reveal(root);
            root.SetAsLastSibling();
            yield return new WaitForSecondsRealtime(.5f);
            CheckLayout(p[1],Overlaps(root,p[1]));
            yield return Shot(p[1]);
            Conceal(shown);
        }
    }
    IEnumerator LaptopAnswer()
    {
        var w=All<WhereDidYouFind>().FirstOrDefault(x=>x.inputField && x.incorrectObject);
        Assert("laptop-box",w!=null);
        if(!w)yield break;
        bool right=w.correctObject && w.correctObject.activeSelf,wrong=w.incorrectObject.activeSelf;
        string text=w.inputField.text;
        bool Try(string typed){w.inputField.text=typed;w.CheckAnswer();return !w.incorrectObject.activeSelf;}
        Assert("laptop-answers",Try("in a dumpster") && Try("在垃圾箱里捡的") && !Try("在路边捡的"));
        w.inputField.text=text;
        if(w.correctObject)w.correctObject.SetActive(right);
        w.incorrectObject.SetActive(wrong);
    }
    IEnumerator FeedbackPage(string addr,string name)
    {
        yield return Browse(addr);
        yield return new WaitForSecondsRealtime(.5f);
        var site=All<Website>().Where(x=>x.ContainsPageAddress(addr)).OrderByDescending(x=>x.isActiveAndEnabled).ThenByDescending(x=>x.name.Contains("(Clone)")).FirstOrDefault();
        var page=site?.pages.FirstOrDefault(p=>p.pageAddresses.Contains(addr))?.pagePrefab;
        Assert("page-"+name,page && page.activeInHierarchy,addr);
        if(!page)yield break;
        CheckLayout(name,Overlaps((RectTransform)page.transform,name));
        var scroll=page.GetComponentsInChildren<ScrollRect>().Where(s=>s.isActiveAndEnabled && s.content && s.viewport)
            .OrderByDescending(s=>s.content.rect.height).FirstOrDefault();
        if(!scroll){yield return Shot(name);yield break;}
        float view=Math.Max(1,scroll.viewport.rect.height);
        int steps=Math.Max(1,Math.Min(7,(int)Math.Ceiling(scroll.content.rect.height/view*1.25f)));
        for(int i=0;i<=steps;i++)
        {
            scroll.verticalNormalizedPosition=1f-(float)i/steps;
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return Shot(name+"-"+i);
        }
        scroll.verticalNormalizedPosition=1;
    }
    // Every page of every site in the scene, without screenshots.
    IEnumerator ScanPages(string tag)
    {
        var sites=All<Website>().Where(w=>w.pages!=null && w.pages.Any(p=>p.pagePrefab && p.pageAddresses!=null && p.pageAddresses.Count>0)).ToArray();
        int n=0;
        foreach(var site in sites)
        {
            var pages=site.pages.Where(p=>p.pagePrefab && p.pageAddresses!=null && p.pageAddresses.Count>0 && p.pageAddresses[0].Contains(".")).ToArray();
            if(pages.Length==0)continue;
            yield return Browse(pages[0].pageAddresses[0]);
            foreach(var p in pages)
            {
                if(!site || !p.pagePrefab)continue;
                Show(site);
                site.SwitchPages(p.pageAddresses[0],false,true);
                yield return null;yield return null;
                if(!p.pagePrefab.activeInHierarchy)continue;
                Canvas.ForceUpdateCanvases();
                string name=tag+"_"+System.Text.RegularExpressions.Regex.Replace(p.pageAddresses[0],"[^A-Za-z0-9]+","_");
                Overlaps((RectTransform)p.pagePrefab.transform,name);
                n++;
            }
        }
        Logger.LogInfo($"Scan {tag} pages={n}");
    }
    // Overlaps that are part of the original design or invisible in the game.
    static readonly string[][] knownOverlaps={
        new[]{"surgery","/SaveButton/Text (TMP)","/EvelynTanSurgeryParent/Left"},   // button over the photo frame, as in English
        new[]{"llfaq","/Banner/Text (TMP)","/FAQ/ContainerForBg/Text (TMP)"},      // guestbook banner hidden under the FAQ banner
        new[]{"job","/Whiterectangle/Text (TMP)","/Content/white"},                 // inner panel shorter than the card behind it
    };
    void CheckLayout(string name,List<string[]> found)
    {
        var left=found.Where(i=>!knownOverlaps.Any(k=>k[0]==name && i[1].EndsWith(k[1],StringComparison.Ordinal) && i[2].EndsWith(k[2],StringComparison.Ordinal))).ToList();
        Assert("layout-"+name,left.Count==0,"found="+found.Count+" "+string.Join(" | ",left.Take(3).Select(i=>i[0]+" "+Clip(i[1].Substring(Math.Max(0,i[1].Length-50)),50)+" / "+Clip(i[2].Substring(Math.Max(0,i[2].Length-40)),40))));
    }
    // Report text whose drawn glyphs cross another text, a picture that is
    // not its background, or the edge of the panel that contains it.
    List<string[]> Overlaps(RectTransform root,string name)
    {
        Rect Box(RectTransform r)
        {
            var c=new Vector3[4];r.GetWorldCorners(c);
            var a=root.InverseTransformPoint(c[0]);var b=root.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(Math.Min(a.x,b.x),Math.Min(a.y,b.y),Math.Max(a.x,b.x),Math.Max(a.y,b.y));
        }
        Rect? Ink(TMP_Text t)
        {
            t.ForceMeshUpdate();
            var info=t.textInfo;
            var chars=info.characterInfo.Take(info.characterCount).Where(c=>c.isVisible).ToArray();
            if(chars.Length==0)return null;
            var lo=root.InverseTransformPoint(t.rectTransform.TransformPoint(new Vector3(chars.Min(c=>c.bottomLeft.x),chars.Min(c=>c.bottomLeft.y),0)));
            var hi=root.InverseTransformPoint(t.rectTransform.TransformPoint(new Vector3(chars.Max(c=>c.topRight.x),chars.Max(c=>c.topRight.y),0)));
            return Rect.MinMaxRect(Math.Min(lo.x,hi.x),Math.Min(lo.y,hi.y),Math.Max(lo.x,hi.x),Math.Max(lo.y,hi.y));
        }
        bool Cross(Rect a,Rect b,float pad)=>a.xMin+pad<b.xMax && b.xMin+pad<a.xMax && a.yMin+pad<b.yMax && b.yMin+pad<a.yMax;
        bool Inside(Rect inner,Rect outer,float pad)=>inner.xMin>=outer.xMin-pad && inner.xMax<=outer.xMax+pad && inner.yMin>=outer.yMin-pad && inner.yMax<=outer.yMax+pad;
        var texts=root.GetComponentsInChildren<TextMeshProUGUI>().Where(t=>t.isActiveAndEnabled && !string.IsNullOrWhiteSpace(t.text) && t.color.a>.05f)
            .Select(t=>new{t,ink=Ink(t)}).Where(x=>x.ink.HasValue).ToArray();
        var pictures=root.GetComponentsInChildren<Graphic>().Where(g=>g.isActiveAndEnabled && !(g is TMP_Text) && g.color.a>.05f &&
            (g is RawImage || g is Image) && !g.GetComponent<Mask>() && !g.GetComponent<RectMask2D>() && !g.GetComponent<ScrollRect>())
            .Select(g=>new{g,box=Box(g.rectTransform)}).Where(x=>x.box.width>1 && x.box.height>1).ToArray();
        File.WriteAllText(Path.Combine(folder,test+"-"+name+"-texts.json"),JsonConvert.SerializeObject(texts.Select(x=>new{
            path=PathOf(x.t),text=Clip(Drawn(x.t),50),rect=Box(x.t.rectTransform).ToString(),ink=x.ink.Value.ToString(),
            size=x.t.fontSize,auto=x.t.enableAutoSizing,min=x.t.fontSizeMin,max=x.t.fontSizeMax,mode=x.t.overflowMode.ToString(),
            wrap=x.t.enableWordWrapping,spacing=x.t.lineSpacing,para=x.t.paragraphSpacing,margin=x.t.margin.ToString(),
            lines=x.t.textInfo.lineCount,preferred=x.t.preferredHeight,height=x.t.rectTransform.rect.height,width=x.t.rectTransform.rect.width,
            font=x.t.font?x.t.font.name:"",fitter=x.t.GetComponent<ContentSizeFitter>()!=null,group=x.t.transform.parent&&x.t.transform.parent.GetComponent<LayoutGroup>()!=null}),Formatting.Indented));
        var issues=new List<object>();
        var found=new List<string[]>();
        for(int i=0;i<texts.Length;i++)
        {
            var a=texts[i];
            for(int j=i+1;j<texts.Length;j++)
            {
                var b=texts[j];
                if(a.t.transform.IsChildOf(b.t.transform) || b.t.transform.IsChildOf(a.t.transform))continue;
                if(!Cross(a.ink.Value,b.ink.Value,2))continue;
                issues.Add(new{kind="text-text",a=PathOf(a.t),b=PathOf(b.t),ta=Clip(Drawn(a.t),40),tb=Clip(Drawn(b.t),40)});
                found.Add(new[]{"text-text",PathOf(a.t),PathOf(b.t)});
            }
            foreach(var p in pictures)
            {
                if(p.g.transform.IsChildOf(a.t.transform) || !Cross(a.ink.Value,p.box,2))continue;
                bool parent=a.t.transform.IsChildOf(p.g.transform);
                if(Inside(a.ink.Value,p.box,3))continue;
                issues.Add(new{kind=parent?"text-leaves-panel":"text-picture",a=PathOf(a.t),b=PathOf(p.g),ta=Clip(Drawn(a.t),40),
                    ink=a.ink.Value.ToString(),box=p.box.ToString()});
                found.Add(new[]{parent?"text-leaves-panel":"text-picture",PathOf(a.t),PathOf(p.g)});
            }
        }
        File.WriteAllText(Path.Combine(folder,test+"-"+name+"-overlaps.json"),JsonConvert.SerializeObject(issues,Formatting.Indented));
        Logger.LogInfo($"Overlaps {name} texts={texts.Length} pictures={pictures.Length} issues={issues.Count}");
        return found;
    }
}
