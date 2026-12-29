using System;
using System.IO;
using System.Linq;
using System.Collections;
using BepInEx;
#if LILY_MAC
using BepInEx.Unity.Mono;
#endif
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LilyCN;

public sealed class ProbeRunner : MonoBehaviour {}
[BepInPlugin("local.lilysworld.cn.privateprobe","Private QA","0.1.0")]
[BepInDependency(Plugin.Id,BepInDependency.DependencyFlags.SoftDependency)]
public sealed partial class Probe : BaseUnityPlugin
{
    string test;
    string folder;
    void Awake()
    {
#if LILY_MAC
        if(!MacIsolated())return;
#else
        if (Application.companyName != "LilyCN_Test_02") return;
#endif
        Application.runInBackground = true;
        Application.targetFrameRate=60;
        folder=Path.Combine(Paths.GameRootPath,"checks");
        Directory.CreateDirectory(folder);
        test=File.ReadAllText(Path.Combine(folder,"mode.txt")).Trim();
        File.WriteAllText(Path.Combine(folder,test+"-assert.log"),"");
        Logger.LogInfo($"mode={test} isolated={Application.companyName} version={Application.version} unity={Application.unityVersion}");
        Track("qa awake");
        SceneManager.sceneLoaded += Loaded;
        var h=new HarmonyLib.Harmony("local.lilysworld.cn.privateprobe");
#if LILY_MAC
        MacTestHooks(h);
#endif
        h.Patch(HarmonyLib.AccessTools.Method(typeof(StartScreen),"Awake"),postfix:new HarmonyLib.HarmonyMethod(typeof(Probe),nameof(Init)));
        current=this;
    }
    static Probe current;
    static bool started;
    static void Init(){
        if(started)return;
        started=true;
        var go=new GameObject("QA runner");
        DontDestroyOnLoad(go);
        go.AddComponent<ProbeRunner>().StartCoroutine(current.Run());
    }
    static void Loaded(Scene s,LoadSceneMode m){current.Track("qa loaded "+s.name);if(s.buildIndex==1)Init();}
    void Track(string x) => File.AppendAllText(Path.Combine(Paths.GameRootPath, "checks","trace.txt"), x+"\n");
    void Start() { Track("qa start"); }
    void OnDisable() { if(folder!=null) Track("qa disabled"); }
    static T[] All<T>() where T: Component => Resources.FindObjectsOfTypeAll<T>().Where(o=>o && o.gameObject.scene.IsValid()).ToArray();
    static string PathOf(Component c) {
        string s=c.name;
        Transform parent=c.transform.parent;
        while(parent!=null) { s=parent.name+"/"+s; parent=parent.parent; }
        return s;
    }
    void LogButtons() {
        foreach(var b in All<Button>().Where(v=>v.GetComponent<SetLanguage>())) {
            var rt=(RectTransform)b.transform;
            Logger.LogInfo($"B={PathOf(b)} active={b.isActiveAndEnabled} self={b.gameObject.activeSelf} pos={rt.position} size={rt.rect.size} scale={rt.lossyScale}");
        }
        foreach(var b in All<Canvas>().Where(o=>o.isRootCanvas))
            Logger.LogInfo($"Canvas={PathOf(b)} active={b.isActiveAndEnabled} mode={b.renderMode} size={b.pixelRect.size}");
    }
    void Heading(string title) {
        Logger.LogInfo($"{title} lang={LocalizationManager.CurrentLanguage} pref={PlayerPrefs.GetString("I2 Language","(empty)")} buttons={All<SetLanguage>().Length}");
        foreach(var l in All<Localize>().Where(x=>x.mTerm=="Settings" || x.mTerm=="Chinese" || x.mTerm=="english")) {
            var t=l.GetComponent<TMP_Text>();
            if (t==null) continue;
            Logger.LogInfo($"L={l.enabled} active={t.isActiveAndEnabled} {PathOf(t)} key={l.mTerm.Substring(0,Math.Min(30,l.mTerm.Length))} text={t.text?.Replace("\n","|")} font={t.font?.name}");
        }
        foreach(var l in All<SetLanguage>()) {
            var btn=l.GetComponent<Button>();
            Logger.LogInfo($"button={PathOf(l)} lang={l._Language} active={l.isActiveAndEnabled} listeners={btn?.onClick.GetPersistentEventCount()}");
        }
    }
    void Switch(string language) {
        var l=All<SetLanguage>().First(x=>x._Language==language);
        var b=l.GetComponent<Button>();
        bool hit=RealClick(b);
        Assert("language-hit",hit,language);
        if(hit)return;
        if(b!=null && b.onClick.GetPersistentEventCount()>0) { Logger.LogInfo("Invoking Button.onClick"); b.onClick.Invoke(); }
        else { Logger.LogInfo("Calling SetLanguage.ApplyLanguage"); l.ApplyLanguage(); }
    }
    IEnumerator Shot(string name) {
        yield return new WaitForEndOfFrame();
        foreach(var t in All<TextMeshProUGUI>().Where(x=>x.isActiveAndEnabled && !String.IsNullOrEmpty(x.text) && x.isTextTruncated).Take(18))
            Logger.LogInfo($"Truncated {name} {PathOf(t)} len={t.text.Length} characters={t.textInfo.characterCount} mode={t.overflowMode} size={t.fontSize}");
        if(SceneManager.GetActiveScene().buildIndex==3)
        {
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,test+"-"+name+"-screen.png"),frame.EncodeToPNG());
            Destroy(frame);
            var overlay=All<Canvas>().FirstOrDefault(c=>c.isRootCanvas && c.gameObject.scene.buildIndex==3);
            if(overlay && Camera.main){
                overlay.renderMode=RenderMode.ScreenSpaceCamera;
                overlay.worldCamera=Camera.main;
                overlay.planeDistance=50;
                yield return null;
            }
        }
        var cam=All<Canvas>().Where(c=>c.isActiveAndEnabled && c.isRootCanvas && c.worldCamera).Select(c=>c.worldCamera).FirstOrDefault()??Camera.main;
        if(cam==null){Logger.LogWarning("No camera");yield break;}
        int width=test.StartsWith("proof")||test.StartsWith("feedback")||test.StartsWith("assist")?2560:1280,height=width*9/16;
        var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
        var old=cam.targetTexture;
        cam.targetTexture=target;
        yield return null;
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();
        Logger.LogInfo($"shot camera={cam.name} enabled={cam.enabled} focus={Application.isFocused} w={Screen.width} h={Screen.height} rendered={Time.renderedFrameCount} frames={Time.frameCount}");
        cam.Render();
        RenderTexture prev=RenderTexture.active;
        RenderTexture.active=target;
        var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
        texture.ReadPixels(new Rect(0,0,width,height),0,0);
        texture.Apply();
        RenderTexture.active=prev;
        cam.targetTexture=old;
        RenderTexture.ReleaseTemporary(target);
        File.WriteAllBytes(Path.Combine(folder,test+"-"+name+".png"),texture.EncodeToPNG());
        Destroy(texture);
    }
    IEnumerator Run()
    {
        Track("qa run"); float until=Time.realtimeSinceStartup+35;
        while(SceneManager.GetActiveScene().buildIndex!=1 && Time.realtimeSinceStartup<until) yield return null;
        yield return new WaitForSecondsRealtime(6);
        Track("qa after load"); Logger.LogInfo("scene="+SceneManager.GetActiveScene().name);
        if(SceneManager.GetActiveScene().buildIndex==1) {
            LogButtons();
            Audit(1);
            Heading("boot"); Track("qa boot shot");
            yield return Shot("boot");
            if(test.StartsWith("poc")) {
                var b=All<Button>().FirstOrDefault(x=>x.name=="streamermode");
                if(b){
                    Assert("settings-hit",RealClick(b));
                    yield return new WaitForSecondsRealtime(.55f);
                    yield return Shot("settings");
                    var more=All<Button>().FirstOrDefault(x=>x.name=="View streamer modebutton" && x.isActiveAndEnabled);
                    if(more){
                        Assert("disclaimer-hit",RealClick(more));yield return new WaitForSecondsRealtime(.4f);
                        yield return Shot("disclaimer");
                    }
                    var close=All<Button>().FirstOrDefault(x=>x.name=="CloseButton" && x.isActiveAndEnabled);
                    if(close)close.onClick.Invoke();
                }
            }
            if(test=="visualMac0212"){
                if(LocalizationManager.CurrentLanguage!=Plugin.Chinese){Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.6f);}
                yield return Guard("load",Explore(2));
                var notice=All<Button>().FirstOrDefault(x=>x.name=="OKButton" && x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
                if(notice){if(!RealClick(notice))notice.onClick.Invoke();yield return new WaitForSecondsRealtime(.7f);}
                foreach(var obj in All<Transform>().Where(x=>x.name.StartsWith("Recyclebinparent",StringComparison.OrdinalIgnoreCase)))obj.gameObject.SetActive(false);
                yield return new WaitForSecondsRealtime(.5f);
                Assert("clear-overlay",All<Transform>().All(x=>!x.name.StartsWith("Recyclebinparent",StringComparison.OrdinalIgnoreCase)||!x.gameObject.activeInHierarchy));
                yield return Shot("desktop");
                yield return Guard("contacts",ContactProof());
                yield return Guard("chat",DialogueTest(2,true));
            }
            if(test.StartsWith("faces"))yield return Guard("fonts",FontRoute());
            if(test.StartsWith("proof"))yield return Guard("proof",ProofRoute());
            if(test.StartsWith("layout"))yield return Guard("layout",LayoutRoute(test[test.Length-1]-'0'));
            if(test.StartsWith("feedback"))yield return Guard("feedback",FeedbackRoute(test[test.Length-1]-'0'));
            if(test.StartsWith("focus"))yield return Guard("focus",Focus(test[test.Length-1]-'0'));
            if(test.StartsWith("assist"))yield return Guard("assist",AssistRoute(test[test.Length-1]-'0'));
            if(test.StartsWith("ime"))yield return Guard("ime",ImeRoute());
            if(test.StartsWith("keysreal"))yield return Guard("realkeys",RealKeys(test[test.Length-1]-'0'));
            else if(test.StartsWith("keys"))yield return Guard("keys",KeysRoute(test[test.Length-1]-'0'));
            if(test=="stockFaces"){
                yield return Guard("stock",Explore(2));
                var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
                if(ok)ok.onClick.Invoke();
                yield return Guard("stock-stars",Browse("girlsonly.com/horoscopes"));
                foreach(var q in All<QuizManager>())
                    Logger.LogInfo($"Quiz refcheck {PathOf(q)} enabled={q.enabled} start={q.startPanel?.name} quiz={q.quizPanel?.name} question={q.questionText?.name} buttons={q.yesButton?.name}");
                yield return Shot("stars");
            }else if (test.StartsWith("stock")) {
                yield return Guard("stock",Explore(2));
                yield return Guard("stock-voice",AudioTest(typeof(AudioPlayer)));
                yield return Guard("stock-iris",AudioTest(typeof(VoicePlayIris)));
            }
            if (test.StartsWith("qa"))yield return Guard("exercise",Exercise(test[test.Length-1]-'0',!test.Contains("en")));
            if (test.StartsWith("explore")) yield return Explore(test[test.Length-1]-'0');
            if (test.StartsWith("poc")) {

                yield return new WaitForSecondsRealtime(1);
                LogButtons();
                Switch(Plugin.English);
                yield return new WaitForSecondsRealtime(.6f);
                Heading("en");
                yield return Shot("en");
                Switch(Plugin.Chinese);
                yield return new WaitForSecondsRealtime(.6f);
                Heading("cn");
                yield return Shot("cn");
            }
        }
        if(test=="storeEnglish"){
            Switch(Plugin.English);
            yield return new WaitForSecondsRealtime(.8f);
            Assert("saved-en",PlayerPrefs.GetString("I2 Language","")==Plugin.English);
        }
#if LILY_MAC
        if(test.StartsWith("qa") || test.StartsWith("poc"))yield return Guard("mac",MacCheck());
#endif
        File.WriteAllText(Path.Combine(folder,test+"-completed.txt"),"PROBE END");
        Logger.LogInfo("PROBE END"); yield return new WaitForSecondsRealtime(3.5f);
        Application.Quit();
    }
}

