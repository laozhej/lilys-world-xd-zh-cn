using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using BepInEx;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Yarn.Unity;
using Yarn.Unity.Example;
using HarmonyLib;
using LilyCN;

public sealed partial class Probe
{
    void Assert(string check,bool ok,string detail="")
    {
        Logger.LogInfo((ok?"PASS ":"FAIL ")+check+" "+detail);
        File.AppendAllText(Path.Combine(folder,test+"-assert.log"),(ok?"PASS ":"FAIL ")+check+" "+detail+"\n");
    }
    void Privacy()
    {
        var m=StreamerModeManager.Instance;
        if(m){m.ToggleWebcamDefault(false);m.ToggleAdminNameDefault(false);m.ToggleSteamInfoDefault(false);}
        Assert("private-settings",m && !m.WebcamEnabled && !m.AdminNameEnabled && !m.SteamInfoEnabled);
    }
    bool RealClick(Button b)
    {
        var eventSystem=EventSystem.current;
        if(!eventSystem||!b||!b.isActiveAndEnabled)return false;
        var canvas=b.GetComponentInParent<Canvas>();
        var rect=(RectTransform)b.transform;
        var pt=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,rect.TransformPoint(rect.rect.center));
        var input=new PointerEventData(eventSystem){position=pt,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();
        eventSystem.RaycastAll(input,hits);
        var top=hits.FirstOrDefault().gameObject;
        if(!top || top.GetComponentInParent<Button>()!=b){
            Logger.LogWarning("Raycast failed "+b.name+" at "+pt+" hit="+(top?top.name:"null"));
            return false;
        }
        return ExecuteEvents.ExecuteHierarchy(top,input,ExecuteEvents.pointerClickHandler)==b.gameObject;
    }
    void Dump(int scene)
    {
        var data=new List<string>();
        void Put(string s){data.Add(s);}
        foreach(var c in All<Canvas>().Where(c=>c.isRootCanvas && c.isActiveAndEnabled)) Put($"Canvas {PathOf(c)} {c.renderMode} {c.worldCamera?.name}");
        foreach(var p in Resources.FindObjectsOfTypeAll<YarnProject>())Put($"Project {p.name} langs={string.Join(",",p.localizations.Select(l=>l.LocaleCode))}");
        foreach(var p in All<TextLineProvider>())Put($"Provider {PathOf(p)} active={p.isActiveAndEnabled} project={p.YarnProject?.name} code={p.textLanguageCode}");
        foreach(var r in All<DialogueRunner>())Put($"Runner {PathOf(r)} active={r.isActiveAndEnabled} project={r.yarnProject?.name} start={r.startNode} auto={r.startAutomatically} running={r.IsDialogueRunning} views={string.Join(",",r.dialogueViews.Select(x=>x?.GetType().Name))}");
        foreach(var h in All<PhoneChatDialogueHelper>())Put($"Phone {PathOf(h)} active={h.isActiveAndEnabled}");
        foreach(var v in All<VideoSubtitles>())Put($"Video {PathOf(v)} active={v.isActiveAndEnabled} entries={v.subtitles.Length} output={v.subtitleText?.name} clip={v.videoPlayer?.clip?.name} zh={v.subtitles.FirstOrDefault()?.chineseText}");
        var types=new[]{typeof(AudioPlayer),typeof(VoicePlay),typeof(VoiceNotePlayer),typeof(MeditationPlayer),typeof(VoicePlayerThree),typeof(VoicePlayIris),typeof(PhoneDialer),typeof(ConsoleHackAnimationLocalized),typeof(ConsoleTransferInterrupted),typeof(Calculator)};
        foreach(var type in types)
        foreach(var p in Resources.FindObjectsOfTypeAll(type).OfType<MonoBehaviour>().Where(p=>p.gameObject.scene.IsValid())){
            var label=type.GetField("subtitleText")?.GetValue(p) as TMP_Text;
            var src=type.GetField("audioSource")?.GetValue(p) as AudioSource;
            var clips=type.GetField("songs")?.GetValue(p) as AudioClip[];
            Put($"{type.Name} {PathOf(p)} active={p.isActiveAndEnabled} enabled={p.enabled} output={label?.name} src={src?.name} songs={clips?.Length} valid={clips?.Count(c=>c!=null)}");
        }
        var labels=All<TextMeshProUGUI>().Where(t=>t.gameObject.scene.buildIndex==scene).ToArray();
        foreach(var t in labels.Where(t=>t.isActiveAndEnabled && !string.IsNullOrWhiteSpace(t.text)).Take(100)){
            var s=t.textPreprocessor?.PreprocessText(t.text)??t.text;
            Put($"Visible {PathOf(t)} {s.Substring(0,Math.Min(66,s.Length)).Replace("\n"," ")}");
        }
        foreach(var t in labels.Where(t=>!string.IsNullOrWhiteSpace(t.text) && t.text.Length>100 && PathOf(t).ToLowerInvariant().Contains("palster")).Take(15)){
            var s=t.textPreprocessor?.PreprocessText(t.text)??t.text;
            Put($"Post {PathOf(t)} {s.Substring(0,Math.Min(32,s.Length)).Replace("\n"," ")}");
        }
        File.WriteAllLines(Path.Combine(folder,test+"-"+scene+"-state.txt"),data.ToArray());
    }
    IEnumerator Focus(int scene)
    {
        if(LocalizationManager.CurrentLanguage!=Plugin.Chinese){Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.5f);}
        yield return Guard("load",Explore(scene));
        var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(ok){if(!RealClick(ok))ok.onClick.Invoke();yield return new WaitForSecondsRealtime(.6f);}
        yield return Guard("phone",Voicemail());
        if(scene==2)yield return Guard("audio",AudioTest(typeof(VoiceNotePlayer)));
    }
    IEnumerator Explore(int scene)
    {
        Privacy();
        yield return new WaitForSecondsRealtime(.5f);
        SceneManager.LoadScene(scene);
        yield return new WaitForSecondsRealtime(4);
        Assert("scene-"+scene,SceneManager.GetActiveScene().buildIndex==scene,SceneManager.GetActiveScene().name);
        try {Dump(scene);Audit(scene);}catch(Exception e){Logger.LogError(e);}
        yield return Shot("scene"+scene);
    }
}
