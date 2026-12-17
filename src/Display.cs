using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LilyCN
{
    internal sealed class TextRow
    {
        public string zh {get;set;}
        public string[] refs {get;set;}
        public string template {get;set;}
    }
    internal sealed class UiRow
    {
        public string en {get;set;}
        public string zh {get;set;}
        public string scope {get;set;}
    }
    // TMP preprocesses rendered text without replacing stored identifiers,
    // player input, passwords, save values or strings the game compares.
    internal sealed class Display : ITextPreprocessor
    {
        static readonly Dictionary<string,string> ui=new Dictionary<string,string>(StringComparer.Ordinal);
        static readonly Dictionary<string,List<string>> paths=new Dictionary<string,List<string>>(StringComparer.Ordinal);
        static readonly Dictionary<string,string> signatures=new Dictionary<string,string>();
        static readonly Regex marker=new Regex(@"\[(admin ?name|date)\]");
        static readonly Regex sent=new Regex(@"^<b>On ([^<>]{1,60}), ([^<>]{1,80}) (<color=#0000FF><u><[^<>]+></u></color>) wrote:</b>$");
        static readonly Dictionary<string,Regex> patterns=new Dictionary<string,Regex>();
        static readonly List<string> templates=new List<string>();
        static readonly Regex score=new Regex(@"^(Score|High Score|Best Score|Time|Attempts|Level):\s*([0-9.: /]+)$");
        readonly PeriodFonts.Choice typography;
        readonly ITextPreprocessor previous;
        readonly string path,scene;
        readonly bool clockDate,fitBox,originalAuto,plainPost;
        readonly LabelLayout labelLayout;
        readonly float originalSize,originalMin,originalMax,originalSpace;
        readonly float sizeFactor;
        bool adjusted;
        string cached,rendered;
        bool lang;
        internal static void Hook()
        {
            foreach(var r in Runtime.Data.ui.Values)
                if(!String.IsNullOrEmpty(r.en)&&!String.IsNullOrEmpty(r.zh))ui[r.en]=r.zh;
            foreach(var kv in Runtime.Data.texts)
            {
                if(!string.IsNullOrEmpty(kv.Value.template))
                {
                    string s=kv.Value.template;
                    var parts=marker.Split(s);
                    if(parts.Length>1 && s.Length>14)
                    {
                        string pattern="\\A";
                        for(int i=0;i<parts.Length;i++)
                            pattern+=i%2==0?Regex.Escape(parts[i]):"(?<"+parts[i].Replace(" ","")+">[^\\r\\n<>]{1,100}?)";
                        patterns[kv.Key]=new Regex(pattern+"\\z",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(20));
                        templates.Add(kv.Key);
                    }
                }
                foreach(string id in kv.Value.refs)
                {
                    if(!Runtime.Data.keys.TryGetValue(id,out var p))continue;
                    signatures[id]=kv.Key;
                    string key=id.Split(':')[0]+":"+p;
                    if(!paths.TryGetValue(key,out var ids))paths.Add(key,ids=new List<string>());
                    ids.Add(id);
                }
            }
            Runtime.Hooks.Patch(AccessTools.Method(typeof(FlavorTextBox),"Open"),
                prefix:new HarmonyMethod(typeof(Display),nameof(Flavor)));
            Runtime.Hooks.Patch(AccessTools.Method(typeof(JournalController),"PlayMessageWithTypewriter"),
                prefix:new HarmonyMethod(typeof(Display),nameof(Journal)));
            Runtime.Hooks.Patch(AccessTools.Method(typeof(Yarn.Unity.Example.PhoneChatDialogueHelper),"SetHintMessage"),
                prefix:new HarmonyMethod(typeof(Display),nameof(Hint)));
            Runtime.Hooks.Patch(AccessTools.Method(typeof(TextMeshProUGUI),"OnEnable"),
                prefix:new HarmonyMethod(typeof(Display),nameof(OnEnable)));
        }
        static void Flavor(ref string text)
        {
            if(Runtime.IsCN && text!=null && ui.TryGetValue(text,out string translated))text=translated;
        }
        static void Journal(ref JournalController.LilyMessage m)
        {
            if(!Runtime.IsCN || m?.message==null || !ui.TryGetValue(m.message,out string translated))return;
            // Preserve the original objects, message id and typing speed.
            m=new JournalController.LilyMessage{message=translated,ID=m.ID,speed=m.speed,usesTypewriter=m.usesTypewriter};
        }
        static void Hint(ref string markdown)
        {
            if(Runtime.IsCN && markdown!=null && ui.TryGetValue(markdown,out string translated)) markdown=translated;
        }
        internal static string Hierarchy(Transform t)
        {
            var names=new Stack<string>();
            for(;t;t=t.parent)names.Push(t.name.Replace("(Clone)",""));
            return string.Join("/",names.ToArray());
        }
        Display(TMP_Text t)
        {
            previous=t.textPreprocessor;
            scene="level"+t.gameObject.scene.buildIndex;
            path=Hierarchy(t.transform);
            typography=new PeriodFonts.Choice(t,path);
            clockDate=t.GetComponentInParent<DisplayDateMessenger>(true)!=null;
            labelLayout=LabelLayout.For(t,path);
            sizeFactor=1f;
            if(path.Contains("/CallNow/PhoneCallHome/Gradient/Plans/") && t.name!="PlansTitle" && labelLayout==null)
                sizeFactor=16.8f/Math.Max(16.8f,t.fontSize);
            if(scene=="level3")
            {
                if(path=="Canvas/BG/Container/Text (TMP)")sizeFactor=.82f;
                else if(path.Contains("/Credits button/"))sizeFactor=.75f;
                else if(path.StartsWith("Canvas/Buttons/",StringComparison.Ordinal))sizeFactor=.84f;
            }
            plainPost=!PeriodFonts.HasInk && path.Contains("/PostsPage/") &&
                path.EndsWith("/Post3/PostText (2)",StringComparison.Ordinal);
            originalSize=t.fontSize;
            originalMin=t.fontSizeMin;
            originalMax=t.fontSizeMax;
            originalAuto=t.enableAutoSizing;
            originalSpace=t.lineSpacing;
            fitBox=path.Contains("/CalculatorParent/") || t.GetComponentInParent<TaskbarButton>(true)!=null ||
                   t.overflowMode==TextOverflowModes.Truncate || t.overflowMode==TextOverflowModes.Ellipsis;
        }
        static void OnEnable(TextMeshProUGUI __instance)
        {
            if(Runtime.Ready && __instance.gameObject.scene.IsValid())Attach(__instance);
        }
        static Display Attach(TMP_Text t)
        {
            if(t.textPreprocessor is Display old)return old;
            var input=t.GetComponentInParent<TMP_InputField>(true);
            if(input && input.textComponent==t)return null;
            var d=new Display(t);
            t.textPreprocessor=d;
            d.Layout(t);
            Dirty(t);
            return d;
        }
        void Layout(TMP_Text t)
        {
            typography.Apply(t);
            if(adjusted==Runtime.IsCN)return;
            adjusted=Runtime.IsCN;
            if(originalSpace<0)t.lineSpacing=adjusted?0:originalSpace;
            if(labelLayout!=null){labelLayout.Apply(t,adjusted);return;}
            if(sizeFactor!=1f)t.fontSize=adjusted?originalSize*sizeFactor:originalSize;
            // The Noto line height crowds the next paragraph on the January 24 entry.
            if(plainPost)
            {
                if(originalAuto)t.fontSizeMax=adjusted?Math.Min(15.5f,originalMax):originalMax;
                else t.fontSize=adjusted?Math.Min(15.5f,originalSize):originalSize;
            }
            if(fitBox && !originalAuto && originalSize>0)
            {
                t.fontSizeMin=adjusted?originalSize*.62f:originalMin;
                t.fontSizeMax=adjusted?originalSize:originalMax;
                t.enableAutoSizing=adjusted;
                if(!adjusted)t.fontSize=originalSize;
            }
        }
        static void Dirty(TMP_Text t)
        {
            t.havePropertiesChanged=true;
            t.SetVerticesDirty();
            t.SetLayoutDirty();
        }
        internal static void Scan(Scene level)
        {
            int n=0,mapped=0;
            foreach(var t in Runtime.Components<TextMeshProUGUI>().Where(t=>t.gameObject.scene==level))
            {
                var p=Attach(t);
                if(p==null)continue;
                n++;
                if(Runtime.IsCN && !string.IsNullOrEmpty(t.text) && p.PreprocessText(t.text)!=t.text)mapped++;
            }
            if(n>0)Runtime.Log.LogInfo($"TMP scene={level.buildIndex} processors={n} mapped-now={mapped}");
        }
        internal static void Refresh()
        {
            foreach(var t in Runtime.Components<TextMeshProUGUI>())
                if(t.textPreprocessor is Display p){p.Layout(t); Dirty(t);}
        }
        public string PreprocessText(string s)
        {
            if(previous!=null)s=previous.PreprocessText(s);
            if(string.IsNullOrEmpty(s) || !Runtime.IsCN) return s;
            if(cached==s && lang==Runtime.IsCN)return rendered;
            lang=Runtime.IsCN;
            try { rendered=Translate(s); }
            catch(RegexMatchTimeoutException) {rendered=s;}
            cached=s;
            return rendered;
        }
        string Translate(string s)
        {
            if(s.StartsWith("<b>OPERATING SYSTEM:</b>",StringComparison.Ordinal))
            {
                foreach(var r in Runtime.Data.ui.Values)
                    if(r.scope=="RadiantPathSystemAwareness")s=s.Replace(r.en,r.zh);
                return s;
            }
            if(s.StartsWith("<s>",StringComparison.Ordinal) && s.EndsWith("</s>",StringComparison.Ordinal) && s.Length>7 &&
                ui.TryGetValue(s.Substring(3,s.Length-7),out var inner))return "<s>"+inner+"</s>";
            if(s.EndsWith("p (Native)",StringComparison.Ordinal) && s.Length<18 && int.TryParse(s.Substring(0,s.Length-10),out int resolution))
                return resolution+"p（原生）";
            if(clockDate && DateTime.TryParseExact(s,"MMMM d, yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out var day))
                return day.ToString("yyyy年M月d日",CultureInfo.InvariantCulture);
            if(s=="俄亥俄州" && path.Contains("/CalculatorParent/"))return "俄亥俄州（Ohio）";
            if(paths.TryGetValue(scene+":"+path,out var ids))
            {
                string hash=Runtime.Hash(s);
                foreach(var id in ids)
                    if(signatures[id]==hash)return Runtime.Data.texts[hash].zh;
            }
            if(ui.TryGetValue(s,out var label))return label;
            if(s.Length>12 && s.StartsWith("<b>On ",StringComparison.Ordinal))
            {
                var m=sent.Match(s);
                if(m.Success)return m.Result("<b>$1，$2 $3 写道：</b>");
            }
            if(s.Length<45 && s.IndexOf(':')>=0)
            {
                var m=score.Match(s);
                if(m.Success && ui.TryGetValue(m.Groups[1].Value+":",out string prefix))
                    return prefix+m.Groups[2].Value;
            }
            if(s.Length<=1 || s.Length>24000 || s.All(c=>!char.IsLetter(c) || c>127))return s;
            string sig=Runtime.Hash(s);
            if(Runtime.Data.texts.TryGetValue(sig,out var row))
            {
                // Prefab instances have different roots. Only bind matching
                // hierarchy suffixes or same-scene reparented label names.
                foreach(string id in row.refs)
                {
                    string t=Runtime.Data.keys[id];
                    if(id.StartsWith("sharedassets2.assets:",StringComparison.Ordinal) &&
                       (path.EndsWith(t,StringComparison.Ordinal) || path.EndsWith(Tail(t,2),StringComparison.Ordinal)))return row.zh;
                    if(id.StartsWith(scene+":",StringComparison.Ordinal) && path.EndsWith(Tail(t,2),StringComparison.Ordinal))return row.zh;
                }
            }
            if(s.Length>10)foreach(var key in templates)
            {
                var m=patterns[key].Match(s);
                if(m.Success)
                    return marker.Replace(Runtime.Data.texts[key].zh,x=>m.Groups[x.Groups[1].Value.Replace(" ","")].Value);
            }
            return s;
        }
        static string Tail(string p,int depth)
        {
            int i=p.Length;
            while(i>0 && depth-->0)i=p.LastIndexOf('/',i-1);
            return i<0?p:p.Substring(i);
        }
    }
}
