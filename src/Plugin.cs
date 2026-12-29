using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BepInEx;
#if LILY_MAC
using BepInEx.Unity.Mono;
#endif
using BepInEx.Logging;
using HarmonyLib;
using I2.Loc;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LilyCN
{
    internal sealed class Catalog
    {
#if LILY_MAC
        public string macBuild {get;set;}
        public Dictionary<string,string> macNotepad {get;set;}
#endif
        public bool repairMissingBindings {get;set;}
        public int schema {get;set;}
        public string glyphs {get;set;}
        public Dictionary<string,string> i2 {get;set;}
        public Dictionary<string,Dictionary<string,string>> yarn {get;set;}
        public Dictionary<string,Caption[]> subs {get;set;}
        public Dictionary<string,TextRow> texts {get;set;}
        public Dictionary<string,string> keys {get;set;}
        public Dictionary<string,UiRow> ui {get;set;}
        public ContextRow[] contexts {get;set;}
        public AnswerRow[] answers {get;set;}
        public Dictionary<string,string> clues {get;set;}
    }

    [BepInPlugin(Id, "Lily CN", "0.4.0")]
#if !LILY_MAC
    [BepInProcess("lily's world XD.exe")]
#endif
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "local.lilysworld.cn";
        public const string Chinese = "Chinese (Simplified)", English = "English (United States)";
        private void Awake()
        {
            try
            {
#if LILY_MAC
                if(!Mac.Verify(Logger))return;
#endif
                Runtime.Load(Logger,Path.Combine(Path.GetDirectoryName(Info.Location),"zh-CN.json"));
            }
            catch(Exception e) { Logger.LogError("Lily CN failed to load: "+e); }
        }
    }
    // The player may destroy the BepInEx object before the splash loads. No frame
    // callbacks, coroutines, or other state depend on that object's lifetime.
    // The language keys run on their own hidden object, recreated on scene load.
    internal static class Runtime
    {
        internal static ManualLogSource Log;
        internal static Catalog Data;
        internal static readonly Harmony Hooks = new Harmony(Plugin.Id);
        internal static bool Ready {get; private set;}
        internal static bool IsCN {get; private set;}
        internal static TMP_FontAsset Font;
        static LanguageSourceData source;
        static readonly HashSet<string> emptyEnglish=new HashSet<string>(StringComparer.Ordinal);
        static readonly HashSet<string> emptyEnglishFont=new HashSet<string>(StringComparer.Ordinal);
        static string lastLanguage;
        internal static string Hash(string text)
        {
            using (var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text??""))).Replace("-","").ToLowerInvariant();
        }
        internal static IEnumerable<T> Components<T>() where T:Component =>
            Resources.FindObjectsOfTypeAll<T>().Where(x=>x && x.gameObject.scene.IsValid());

        internal static void Load(ManualLogSource logger,string path)
        {
            Log=logger;
            PeriodFonts.Root=Path.GetDirectoryName(path);
            Data=JsonConvert.DeserializeObject<Catalog>(File.ReadAllText(path));
            if(Data?.schema!=1 || Data.i2==null || Data.i2.Count==0 || Data.yarn==null || Data.subs==null ||
                Data.texts==null || Data.keys==null || Data.ui==null || String.IsNullOrEmpty(Data.glyphs))
                throw new InvalidDataException("Missing or incompatible translation data");
            if(Application.version!="2.0")
            {
                Log.LogWarning("Untested game version "+Application.version+". Lily CN was not activated.");
                return;
            }
            try
            {
#if LILY_MAC
                Mac.Hook();
#endif
                Hooks.Patch(AccessTools.Method(typeof(SetLanguage), "ApplyLanguage"),
                    postfix:Method(nameof(AfterButton)));
                Hooks.Patch(AccessTools.Method(typeof(Localize),"OnLocalize"),prefix:Method(nameof(AllowLocalize)));
                foreach(Type type in new[]{typeof(ConsoleHackAnimationLocalized),typeof(ConsoleTransferInterrupted)})
                {
                    var seq=AccessTools.Method(type,"PlaySequence");
                    var it=Attribute.GetCustomAttribute(seq,typeof(IteratorStateMachineAttribute)) as IteratorStateMachineAttribute;
                    Type state=it?.StateMachineType ?? AccessTools.Inner(type,"<PlaySequence>d__4");
                    if(state==null) state=type.GetNestedTypes(AccessTools.all).First(t=>t.Name.StartsWith("<PlaySequence>",StringComparison.Ordinal));
                    Hooks.Patch(AccessTools.Method(state,"MoveNext"),transpiler:Method(nameof(ConsoleLanguage)));
                }
                Hooks.Patch(AccessTools.Method(typeof(LocalizeTarget_TextMeshPro_UGUI),"DoLocalize"),
                    prefix:Method(nameof(OriginalTemplate)));
                if(Data.repairMissingBindings)Bindings.Hook();
                YarnBridge.Hook();
                Subtitles.Hook();
                Display.Hook();
                Safe("answers",Answers.Hook);
                LocalizationManager.OnLocalizeEvent+=Refresh;
                SceneManager.sceneLoaded+=Scene;
                Log.LogInfo($"Catalog I2={Data.i2.Count} Yarn={Data.yarn.Values.Sum(x=>x.Count)} subtitles={Data.subs.Values.Sum(x=>x.Length)} TMP paths={Data.keys.Count} UI={Data.ui.Count}");
            }
            catch
            {
                Hooks.UnpatchSelf();
                throw;
            }
        }
        static HarmonyMethod Method(string name) => new HarmonyMethod(typeof(Runtime),name);
        static IEnumerable<CodeInstruction> ConsoleLanguage(IEnumerable<CodeInstruction> instructions)
        {
            foreach(var ins in instructions)
            {
                if(ins.opcode==OpCodes.Ldstr && ins.operand is string text)
                {
                    if(text=="Chinese") ins.operand=Plugin.Chinese;
                    // Fix the shared host before the connect and upload commands are typed.
                    else if(text=="radiantpath-server.cn") ins.operand="radiantpath-server.net";
                    else if(text.StartsWith(@"C:\用户\Lily>initiate_transfer.exe --target=mainframe.cn ",StringComparison.Ordinal))
                        ins.operand=text.Replace("--target=mainframe.cn ","--target=mainframe.net ");
                }
                yield return ins;
            }
        }
        // Forced localization also visits disabled components. Their serialized
        // keys include unrelated stale values (e.g. the streamer disclaimer).
        static bool AllowLocalize(Localize __instance) => !Ready || __instance.enabled;
        // I2 falls back from a blank English cell to the first available
        // language. For these UI objects the serialized text is authoritative.
        // It may contain richer tags, or be a different song title entirely.
        static void OriginalTemplate(Localize cmp, ref string mainTranslation,ref string secondaryTranslation)
        {
            if(!Ready || !cmp)return;
            string k=cmp.mTerm??"";
            // These labels are owned by the music player. With no explicit
            // term I2 infers the first selection as a permanent translation key.
            if((string.IsNullOrEmpty(k) && (cmp.name=="SelectedSongText" || cmp.name=="SelectedSongTitle")) ||
                emptyEnglish.Contains(k) ||
                (cmp.name=="Wrongpassword" && k.StartsWith("Start your own room",StringComparison.Ordinal)) ||
                (cmp.name=="PageNotFound (1)" && k.StartsWith("The page you are looking for",StringComparison.Ordinal)) ||
                (cmp.name=="WebBrowserText" && k=="4-1.txt" && cmp.transform.parent && cmp.transform.parent.parent &&
                 cmp.transform.parent.parent.name=="Webwatchjournal"))
                mainTranslation=null;
            // I2 can infer a secondary key from the TMP label even when
            // mTermSecondary is empty (e.g. the About Me link on Lily's blog).
            string originalFont=string.IsNullOrEmpty(cmp.mTermSecondary)?cmp.FinalSecondaryTerm:cmp.mTermSecondary;
            if(LocalizationManager.CurrentLanguage==Plugin.Chinese)
            {
                var label=cmp.GetComponent<TextMeshProUGUI>();
                // Some serialized objects already use Noto. Merely skipping the
                // secondary translation on those would keep the wrong font.
                if(label && !string.IsNullOrEmpty(originalFont) && originalFont!="-" &&
                    (!Display.HasChinese(mainTranslation??label.text) || Display.MailRow(Display.Hierarchy(label.transform))))
                    secondaryTranslation=originalFont;
                else if(PeriodFonts.KeepPrimary(cmp))secondaryTranslation=null;
            }
            if(LocalizationManager.CurrentLanguage==Plugin.English &&
               (emptyEnglishFont.Contains(originalFont) || (Font && secondaryTranslation==Font.name)))
                secondaryTranslation=originalFont;
        }
        static void AfterButton(SetLanguage __instance)
        {
            if(!Ready || LocalizationManager.CurrentLanguage!=__instance._Language) return;
            Remember(__instance._Language);
            // Refresh runs from OnLocalizeEvent after I2 has rewritten its labels.
            // Refreshing earlier picks fonts from the old text (see Apply).
            LocalizationManager.LocalizeAll(true);
            Log.LogInfo("SetLanguage applied: "+__instance._Language);
        }
        static void Remember(string language)
        {
            PlayerPrefs.SetString("I2 Language",language);
            PlayerPrefs.Save();
            LanguageKeys.Saved();
        }
        // The in-game keys use the same I2 call as the game's buttons. A peek
        // passes remember=false, so I2 and PlayerPrefs keep the saved choice.
        // I2 localizes on the next frame and then raises OnLocalizeEvent, which
        // runs Refresh. Refreshing here instead would choose period fonts from
        // the previous language's text (the browser title lost its pixel face).
        internal static void Apply(string language,bool remember)
        {
            if(!Ready || source==null)return;
            int i=source.GetLanguageIndex(language);
            if(i<0)return;
            LocalizationManager.SetLanguageAndCode(language,source.mLanguages[i].Code,remember,true);
            if(remember)Remember(language);
            Log.LogInfo($"Language key: {language} {(remember?"saved":LanguageKeys.Peeking?"peek":"restored")}");
        }
        static void Refresh()
        {
            if(!Ready) return;
            string lang=LocalizationManager.CurrentLanguage;
            IsCN=lang==Plugin.Chinese;
            if(lang==lastLanguage)return;
            lastLanguage=lang;
            Safe("Yarn language",YarnBridge.Sync);
            Safe("chat language",YarnBridge.Bubbles);
            Safe("display language",Display.Refresh);
        }
        internal static void Safe(string label,Action f)
        {
            try { f(); } catch(Exception e) { Log.LogError(label+": "+e); }
        }
        static void Scene(Scene scene,LoadSceneMode mode)
        {
            if(!Ready || !LocalizationManager.Sources.Contains(source)) Safe("I2",Initialize);
            if(!Ready)return;
            Safe("language keys",LanguageKeys.Ensure);
            if(scene.buildIndex==1 || scene.buildIndex==5)
            {
                foreach(var b in Components<SetLanguage>().Where(b=>b.gameObject.scene==scene))
                {
                    var parent=b.transform.parent;
                    if(parent is RectTransform box && parent.name=="ChangeLanguageButtons")
                    {
                        // Keep the real Button and persistent UnityEvent, clear of the privacy notice.
                        box.anchorMin=box.anchorMax=new Vector2(.03f,.067f);
                        box.pivot=new Vector2(0,.5f);
                        box.localScale=Vector3.one;
                        box.sizeDelta=new Vector2(396,54);
                        box.anchoredPosition=Vector2.zero;
                        var rt=(RectTransform)b.transform;
                        rt.localScale=Vector3.one;
                        rt.pivot=rt.anchorMin=rt.anchorMax=new Vector2(0,.5f);
                        rt.anchoredPosition=new Vector2(b._Language==Plugin.Chinese?0:200,0);
                        rt.sizeDelta=new Vector2(184,50);
                        var label=b.GetComponentInChildren<TMP_Text>(true);
                        if(label)
                        {
                            label.rectTransform.localScale=Vector3.one;
                            label.rectTransform.anchorMin=Vector2.zero;
                            label.rectTransform.anchorMax=Vector2.one;
                            label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
                            label.alignment=TextAlignmentOptions.Center;
                            label.fontSize=24;
                        }
                        parent.gameObject.SetActive(true);
                    }
                }
                LocalizationManager.LocalizeAll(true);
            }
            Safe("Yarn",YarnBridge.Sync);
            Safe("captions",()=>Subtitles.Scan(scene));
            Safe("TMP",()=>Display.Scan(scene));
            Safe("picture text",()=>PictureText.Scan(scene));
            Log.LogInfo($"scene={scene.buildIndex} language={LocalizationManager.CurrentLanguage} code={LocalizationManager.CurrentLanguageCode}");
        }
        static void Initialize()
        {
            Ready=false;
            LocalizationManager.InitializeIfNeeded();
            source=LocalizationManager.Sources.FirstOrDefault(s=>s.GetLanguageIndex(Plugin.Chinese)>=0 && s.GetTermData("Chinese")!=null);
            if(source==null) { Log.LogWarning("I2Languages unavailable");return; }
            int cn=source.GetLanguageIndex(Plugin.Chinese),en=source.GetLanguageIndex(Plugin.English);
            if(en<0)throw new InvalidDataException("Missing English language slot");
            string saved=PlayerPrefs.GetString("I2 Language","");
            string target=saved==Plugin.English?Plugin.English:Plugin.Chinese;
            source.mLanguages[cn].Code="zh-CN";
            MakeFont();
            PeriodFonts.Load();
            emptyEnglish.Clear();emptyEnglishFont.Clear();
            int n=0, fonts=0;
            foreach(var t in source.mTerms)
            {
                if(t.Languages.Length<=cn)continue;
                switch((int)t.TermType)
                {
                    case 0:
                        if(string.IsNullOrEmpty(t.Languages[en]))emptyEnglish.Add(t.Term);
                        if(Data.i2.TryGetValue(t.Term,out string s) && !string.IsNullOrEmpty(s)){
                            t.Languages[cn]=s; n++;
                        }
                        break;
                    case 9:
                        if(string.IsNullOrEmpty(t.Languages[en]))emptyEnglishFont.Add(t.Term);
                        if(Font){t.Languages[cn]=Font.name; fonts++;}
                        break;
                }
            }
            // Three objects omit the category in their reference. Keep both original keys intact.
            const string alias="A new way to chat privately";
            var full=source.GetTermData("Seclink/"+alias);
            if(full!=null && source.GetTermData(alias)==null)
            {
                var added=source.AddTerm(alias,eTermType.Text,false);
                added.Languages=(string[])full.Languages.Clone();
            }
            Assist.Load();
            Ready=true;
            IsCN=target==Plugin.Chinese;
            lastLanguage=target;
            LocalizationManager.SetLanguageAndCode(target,source.mLanguages[source.GetLanguageIndex(target)].Code,false,true);
            Log.LogInfo($"I2 text={n}/{Data.i2.Count} font-resources={fonts} startup={target} saved={saved} assist={Assist.On}");
        }
        static void MakeFont()
        {
            if(!Font)
            {
                var original=source.FindAsset("NotoSansSC-Regular SDF") as TMP_FontAsset;
                if(!original)original=Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f=>f.name=="NotoSansSC-Regular SDF");
                var file=original?original.sourceFontFile:null;
                if(!file)file=Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(x=>x.name=="NotoSansSC-Regular");
                if(!file)throw new InvalidOperationException("Game NotoSansSC-Regular is not loaded");
                Font=TMP_FontAsset.CreateFontAsset(file,56,6,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
                if(!Font)throw new InvalidOperationException("TMP font creation failed");
                Font.name="LilyCN NotoSansSC SDF";
                Font.isMultiAtlasTexturesEnabled=true;
                Font.hideFlags=HideFlags.DontUnloadUnusedAsset;
                Font.TryAddCharacters(Data.glyphs,out string missing);
                Log.LogInfo($"TMP {file.name} {Font.atlasWidth}x{Font.atlasHeight} multi={Font.isMultiAtlasTexturesEnabled} atlases={Font.atlasTextureCount} warm={Data.glyphs.Length} missing={missing?.Length??0} {missing}");
            }
            source.AddAsset(Font);
            var fallback=TMP_Settings.fallbackFontAssets;
            if(fallback!=null && !fallback.Contains(Font))fallback.Insert(0,Font);
        }
    }
}
