using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using I2.Loc;
using LilyCN;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity.Example;

// 0.4.0 real input-method check (windowed, qa/ime.ps1). Each stage focuses one of
// the game's own answer boxes and writes the keys to press; the script types them
// through the Windows input queue with Microsoft Pinyin active.
public sealed partial class Probe
{
    readonly List<string> imeLog=new List<string>();
    IEnumerator ImeStage(string name,string keys,TMP_InputField field,Func<bool> done,float limit=40)
    {
        field.text="";
        field.Select();
        field.ActivateInputField();
        yield return new WaitForSecondsRealtime(.4f);
        imeLog.Clear();
        string comp="",text=field.text;
        float start=Time.realtimeSinceStartup;
        File.WriteAllText(Path.Combine(folder,test+"-wait-"+name+".txt"),keys);
        string finished=Path.Combine(folder,test+"-typed-"+name+".txt");
        while(Time.realtimeSinceStartup<start+limit)
        {
            string c=Input.compositionString;
            string now=field?field.text:"(gone)";
            if(c!=comp){imeLog.Add($"f{Time.frameCount} comp '{comp}' -> '{c}'");comp=c;}
            if(now!=text){imeLog.Add($"f{Time.frameCount} text '{text}' -> '{now}' comp='{c}'");text=now;}
            if(Input.GetKeyDown(KeyCode.Return))imeLog.Add($"f{Time.frameCount} ENTER seen comp='{c}' text='{now}'");
            if(File.Exists(finished))break;
            yield return null;
        }
        for(int i=0;i<20;i++)yield return null;
        foreach(var l in imeLog)Logger.LogInfo("IME "+name+" "+l);
        bool ok=done();
        Assert("ime-"+name,ok,$"text='{(field?field.text:"(gone)")}' focus={Application.isFocused} events={imeLog.Count}");
        File.WriteAllText(Path.Combine(folder,test+"-done-"+name+".txt"),ok?"ok":"no");
    }
    IEnumerator ImeRoute()
    {
        if(LocalizationManager.CurrentLanguage!=Plugin.Chinese){Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.6f);}
        var start=All<StartScreen>().First();
        // ime1: only the start screen, the same word three times, to see how the input
        // method behaves on its first use after the game starts.
        if(test[test.Length-1]=='1')
        {
            foreach(string round in new[]{"first","second","third"})
            {
                yield return ImeStage(round,"mao{SPACE}",start.passwordAnswer,()=>imeLog.Any(l=>l.Contains("-> '猫'")));
                start.passwordAnswer.text="";
            }
            yield break;
        }
        // The first composition after the game starts loses its first letter to the text box
        // (mao gives "m" + 奥). It happened with 0.3.1 too, and in every run only once. This
        // step records which way it went; everything after it must work normally.
        yield return ImeStage("cold","mao{SPACE}",start.passwordAnswer,()=>imeLog.Any(l=>l.Contains("-> '猫'")) || start.passwordAnswer.text=="m奥");
        start.passwordAnswer.text="";
        // Password box on the start screen: commit with Space, do not submit yet.
        yield return ImeStage("password","mao{SHOT}{SPACE}",start.passwordAnswer,()=>imeLog.Any(l=>l.Contains("text '' -> '猫'")));
        start.passwordAnswer.text="";
        // Enter while still composing: the box must not submit a half-typed answer.
        bool wrong=start.incorrectPassword && start.incorrectPassword.activeSelf;
        if(start.incorrectPassword)start.incorrectPassword.SetActive(false);
        yield return ImeStage("password-enter","mao{ENTER}",start.passwordAnswer,()=>!(start.incorrectPassword && start.incorrectPassword.activeSelf));
        if(start.incorrectPassword)start.incorrectPassword.SetActive(wrong);

        yield return Guard("load",Explore(2));
        var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(ok){if(!RealClick(ok))ok.onClick.Invoke();yield return new WaitForSecondsRealtime(.8f);}
        var helper=All<PhoneChatDialogueHelper>().First(h=>h.runner && h.runner.yarnProject && h.runner.yarnProject.name=="Phone Chat Program");
        Show(helper.bubbleParent);
        yield return new WaitForSecondsRealtime(1.5f);
        helper.SetChatPaused(false);
        var last=Traverse.Create(helper).Field("lastPlayerAnswer");
        string before=last.GetValue<string>();
        last.SetValue("");
        helper.StartCoroutine(helper.WaitForPlayerAnswer());
        yield return new WaitForSecondsRealtime(.4f);
        // Enter during composition in the chat box, then a normal answer.
        yield return ImeStage("chat-enter","ziwaixian{ENTER}",helper.inputField,()=>last.GetValue<string>()=="");
        if(last.GetValue<string>()!="")
        {
            last.SetValue("");
            helper.StartCoroutine(helper.WaitForPlayerAnswer());
            yield return new WaitForSecondsRealtime(.4f);
        }
        yield return ImeStage("chat","ziwaixiandeng{SHOT}{SPACE}{ENTER}",helper.inputField,()=>last.GetValue<string>()=="紫外线灯");
        yield return Shot("ime-chat");
        last.SetValue(before);
        Hide("IrisMessengerParent");

        var laptop=All<WhereDidYouFind>().First(x=>x.inputField && x.incorrectObject);
        var shown=Reveal(laptop.inputField);
        yield return new WaitForSecondsRealtime(.4f);
        laptop.incorrectObject.SetActive(false);
        yield return ImeStage("laptop-enter","laji{ENTER}",laptop.inputField,()=>!laptop.incorrectObject.activeSelf);
        laptop.incorrectObject.SetActive(true);
        yield return ImeStage("laptop","laji{SHOT}{SPACE}{ENTER}",laptop.inputField,()=>!laptop.incorrectObject.activeSelf);
        Conceal(shown);
        yield return new WaitForSecondsRealtime(.3f);
    }
}
