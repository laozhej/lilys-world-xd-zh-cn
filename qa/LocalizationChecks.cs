using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using I2.Loc;
using LilyCN;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class Probe
{
    static TextMeshProUGUI Label(string tail) => All<TextMeshProUGUI>()
        .Where(x=>PathOf(x).Replace("(Clone)","").EndsWith(tail,StringComparison.Ordinal))
        .OrderByDescending(t=>t.isActiveAndEnabled).First();
    static TMP_CharacterInfo[] Ink(TMP_Text t)
    {
        t.ForceMeshUpdate();
        return t.textInfo.characterInfo.Take(t.textInfo.characterCount).Where(c=>c.isVisible).ToArray();
    }
    static Vector3 Relative(TMP_Text t,Vector3 point,Transform root)=>
        root.InverseTransformPoint(t.rectTransform.TransformPoint(point));
    static void Language(bool cn) => LocalizationManager.SetLanguageAndCode(
        cn?Plugin.Chinese:Plugin.English,cn?"zh-CN":"en-US",false,true);
    IEnumerator ProofRoute()
    {
        if(LocalizationManager.CurrentLanguage!=Plugin.Chinese){Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.6f);}
        var menu=All<Button>().First(b=>b.name=="streamermode" && b.isActiveAndEnabled);
        Assert("settings-open",RealClick(menu));
        yield return new WaitForSecondsRealtime(.5f);
        var privacy=Label("/StreamerSettings/disclaimer text");
        var visible=Ink(privacy);
        var area=privacy.rectTransform.rect;
        var last=visible.Min(c=>c.bottomLeft.y);
        Assert("settings-inside",last>=area.yMin && visible.Max(c=>c.topRight.y)<=area.yMax &&
            !privacy.isTextTruncated && privacy.textInfo.lineCount<=3,
            $"lines={privacy.textInfo.lineCount} bottom={last:F1} lower={area.yMin:F1}");
        yield return Shot("settings");
        Assert("settings-expand",RealClick(All<Button>().First(b=>b.name=="View streamer modebutton" && b.isActiveAndEnabled)));
        yield return new WaitForSecondsRealtime(.35f);
        Assert("settings-readable",privacy.isActiveAndEnabled && Drawn(privacy).Contains("匿名信息"));
        yield return Shot("expanded");
        yield return Explore(2);
        var ok=All<Button>().First(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(!RealClick(ok))ok.onClick.Invoke();
        yield return new WaitForSecondsRealtime(.5f);
        yield return Guard("warning",WarningProof());
        yield return Guard("desktop-labels",DesktopProof());
        yield return Guard("contacts",ContactProof());
        yield return Guard("inbox",InboxProof());
        yield return Guard("recordings",RecordingProof());
        yield return Guard("chat-day",DateProof());
        yield return Guard("website",WebsiteProof());
        Language(true);
    }
    IEnumerator WarningProof()
    {
        var warning=Label("/SeizureWarning Parent/BeigeBG/Inside/Description");
        Show(warning);
        yield return new WaitForSecondsRealtime(.3f);
        string s=Drawn(warning);
        var chars=Ink(warning);
        var starts=chars.GroupBy(c=>c.lineNumber).Select(l=>l.First().origin).ToArray();
        Assert("warning-paragraphs",s.Contains("家长") && s.Contains("立即停止游戏") &&
            !Regex.IsMatch(s,@"(^|[\r\n])[ \t　]|[ 　]{2}") && !warning.isTextTruncated &&
            starts.Max()-starts.Min()<1.1f && s.IndexOf("头晕",StringComparison.Ordinal)<s.IndexOf("立即停止",StringComparison.Ordinal),
            $"lines={starts.Length} left-spread={starts.Max()-starts.Min():F2} size={warning.fontSize:F1}");
        yield return Shot("warning");
        Hide("SeizureWarning Parent");
    }
    IEnumerator DesktopProof()
    {
        foreach(var v in new[]{new[]{"StudyGuideButton","InputPasswordParent","复习指南","复习指南"},
            new[]{"NotesButton","NotesParent","便笺","便笺.txt"}})
        {
            var icon=Label("/"+v[0]+"/Text");
            var window=Label("/"+v[1]+"/TopBar/WebBrowserText");
            Show(window);yield return new WaitForSecondsRealtime(.3f);
            Assert("title-"+v[0],Drawn(icon)==v[2] && Drawn(window)==v[3] && !window.isTextTruncated,
                Drawn(icon)+" / "+Drawn(window));
            var bar=All<TaskBar>().First(x=>x.isActiveAndEnabled);
            var entry=bar.entries.First(e=>e.windowName==v[1]);
            var task=(entry.group?.runtimeButton??entry.runtimeButton).label;
            Assert("task-"+v[0],task.isActiveAndEnabled && Drawn(task)==v[2] && !task.isTextTruncated,Clip(Drawn(task)));
            yield return Shot(v[0]);
            if(v[0]=="NotesButton")
            {
                bar.AddToTaskbarAsMinimized("JournalOneParent","QA");
                yield return null;
                Assert("task-other-documents",Drawn(task)=="记事本",Clip(Drawn(task)));
                bar.RemoveFromTaskbar("JournalOneParent");
                yield return null;
                Assert("task-notes-again",Drawn(task)=="便笺",Clip(Drawn(task)));
                Language(false);yield return new WaitForSecondsRealtime(.35f);
                Assert("task-notes-en",Drawn(task)=="Notepad" && Drawn(icon)=="Notes" && Drawn(window)=="Notes.txt");
                Language(true);yield return new WaitForSecondsRealtime(.35f);
                Assert("task-notes-switch",Drawn(task)=="便笺" && Drawn(window)=="便笺.txt");
            }
            Hide(v[1]);
        }
        Assert("email-app",Drawn(Label("/IconsCanvas/EmailButton/Text (TMP)"))=="邮件");
    }
    IEnumerator ContactProof()
    {
        var names=new[]{"irislovesdogs","scorpiobby45","alexfob4eva"};
        var labels=All<TextMeshProUGUI>().Where(x=>PathOf(x).Contains("/MessengerBuddyListParent/WhiteBg/") && names.Contains(x.text)).ToArray();
        Assert("handles-count",labels.Length==3);
        foreach(var t in labels)Show(t);
        yield return new WaitForSecondsRealtime(.45f);
        var left=new List<float>();var sizes=new List<float>();
        foreach(var t in labels)
        {
            var glyphs=Ink(t);
            left.Add(Relative(t,new Vector3(glyphs.First().origin,0),t.transform.parent.parent).x);
            sizes.Add(t.fontSize);
            Assert("handle-"+t.text,Drawn(t)==t.text && glyphs.All(c=>c.fontAsset.name=="SourceCodePro-Regular SDF") &&
                !t.isTextTruncated && t.textInfo.lineCount==1,$"font={t.font.name} size={t.fontSize:F1} start={left.Last():F2}");
        }
        Assert("handles-aligned",left.Max()-left.Min()<1 && sizes.Max()-sizes.Min()<.1f && sizes.Min()>=22);
        yield return Shot("contacts");
        Language(false);yield return new WaitForSecondsRealtime(.45f);
        Assert("handles-en",labels.All(t=>t.font.name=="SourceCodePro-Regular SDF" && Drawn(t)==t.text)
            && labels.Any(t=>t.alignment==TextAlignmentOptions.Center));
        yield return Shot("contacts-en");
        Language(true);yield return new WaitForSecondsRealtime(.45f);
        Assert("handles-switch",labels.All(t=>t.font.name=="SourceCodePro-Regular SDF" && !t.enableWordWrapping));
        Hide("MessengerBuddyListParent");
    }
    IEnumerator InboxProof()
    {
        var rows=All<TextMeshProUGUI>().Where(t=>PathOf(t).Contains("/Inboxes&Drafts/EmailList/") && t.text.Contains("<size=80%>")).ToArray();
        Assert("inbox-rows",rows.Length>=6,rows.Length.ToString());
        Show(rows.First());
        yield return new WaitForSecondsRealtime(.4f);
        var lily=All<Button>().First(b=>b.name=="LilyInboxButton" && PathOf(b).Contains("/EmailParent/"));
        lily.onClick.Invoke();
        yield return new WaitForSecondsRealtime(.45f);
        var dates=new List<float>();
        foreach(var t in rows.Where(t=>t.isActiveAndEnabled))
        {
            var s=Drawn(t);
            var glyphs=Ink(t);
            var date=Regex.Match(s,@"\d{2}/\d{2}/\d{4}");
            var digits=glyphs.Where(c=>c.lineNumber==1 && (char.IsDigit(c.character) || c.character=='/')).ToArray();
            if(digits.Length!=0)dates.Add(digits.First().origin);
            Assert("inbox-"+t.transform.parent.name,date.Success && digits.Length==10 && Zh(s) && !t.isTextTruncated &&
                t.textInfo.lineCount==3 && glyphs.Where(c=>c.lineNumber==0).Concat(digits)
                    .All(c=>c.fontAsset.name.StartsWith("SourceCodePro",StringComparison.Ordinal)),
                $"font={t.font.name} size={t.fontSize:F1} lines={t.textInfo.lineCount} start={dates.LastOrDefault():F1} date={date.Value}");
        }
        Assert("inbox-date-column",dates.Count>=6 && dates.Max()-dates.Min()<=2,"visible="+dates.Count);
        yield return Shot("inbox");
        Language(false);yield return new WaitForSecondsRealtime(.45f);
        Assert("inbox-en",rows.All(t=>!Zh(Drawn(t)) && !t.text.Contains("<pos=") && t.font.name.StartsWith("SourceCodePro",StringComparison.Ordinal)));
        yield return Shot("inbox-en");
        Language(true);yield return new WaitForSecondsRealtime(.4f);
        Hide("EmailParent");
    }
    IEnumerator RecordingProof()
    {
        var tracks=All<ButtonTextChanger>().Where(x=>PathOf(x).Contains("/VoicePlayerParent/Content/SongsList/") && x.titleText && x.selectedSongTitle)
            .OrderBy(x=>PathOf(x)).ToArray();
        Assert("voice-controls",tracks.Length==2,tracks.Length.ToString());
        var original=new[]{"IRIS I'M DELETING THIS","new year's resolutions!!"};
        for(int i=0;i<tracks.Length;i++)
        {
            var x=tracks[i];
            Show(x);
            yield return new WaitForSecondsRealtime(.4f);
            if(x.songButton)x.songButton.onClick.Invoke(); else x.OnButtonClicked();
            yield return new WaitForSecondsRealtime(.4f);
            var title=x.selectedSongTitle;
            Assert("voice-title-"+i,Drawn(title)==Drawn(x.titleText) && Zh(Drawn(title)) && title.text==original[i] &&
                title.isActiveAndEnabled && !title.isTextTruncated && title.textInfo.lineCount==1,Clip(Drawn(title))+" / "+Clip(Drawn(x.titleText))+" "+PathOf(title));
            yield return Shot("voice-"+i);
            Language(false);yield return new WaitForSecondsRealtime(.3f);
            Assert("voice-en-"+i,Drawn(title)==original[i] && Drawn(x.titleText)==original[i] && title.font.name.StartsWith("SourceCodePro",StringComparison.Ordinal));
            Language(true);yield return new WaitForSecondsRealtime(.3f);
            Assert("voice-switch-"+i,Drawn(title)==Drawn(x.titleText) && Zh(Drawn(title)));
        }
        Hide("VoicePlayerParent");
        var music=Label("/MusicPlayerParent/Content/SongsList/Song7Button/TitleArtistText");
        var chosen=Label("/MusicPlayerParent/Content/SelectedSongText");
        var player=All<ButtonTextChanger>().First(x=>x.titleText==music);
        Show(player);yield return new WaitForSecondsRealtime(.35f);
        player.UpdateSelectedSongTitle();
        yield return null;
        Assert("music-clue",Drawn(music)=="Secret" && chosen.text=="Secret" && Drawn(chosen)=="Secret"
            && Drawn(Label("/IconsCanvas/SecretFileExplorer/Text"))=="秘密",Drawn(music));
        var family=music.font.name;
        Language(false);yield return new WaitForSecondsRealtime(.35f);
        Assert("music-original",music.font.name==family && Drawn(music)=="Secret" && Drawn(chosen)=="Secret",family+" / "+music.font.name);
        Language(true);yield return new WaitForSecondsRealtime(.35f);
        Assert("music-back",music.font.name==family && Drawn(music)=="Secret" && Drawn(chosen)=="Secret");
        yield return Shot("music");
        Hide("MusicPlayerParent");
        var diary=All<ButtonTextChanger>().Where(x=>PathOf(x).Contains("/ActualSecretDiaryParent/Content/SongsList/") && x.titleText && x.selectedSongTitle)
            .OrderBy(x=>PathOf(x)).ToArray();
        Assert("diary-controls",diary.Length==2,diary.Length.ToString());
        foreach(var entry in diary)
        {
            Show(entry);
            yield return new WaitForSecondsRealtime(.3f);
            entry.UpdateSelectedSongTitle();
            yield return null;
            var title=entry.selectedSongTitle;
            string expected="录音 "+(Array.IndexOf(diary,entry)+1);
            Assert("diary-title",Drawn(title)==expected && Drawn(entry.titleText)==expected && title.isActiveAndEnabled &&
                !title.isTextTruncated,Drawn(title)+" / "+Drawn(entry.titleText)+" "+PathOf(title));
        }
        yield return Shot("diary");
        Hide("ActualSecretDiaryParent");
    }
    IEnumerator DateProof()
    {
        var obj=All<DisplayDateMessenger>().First(o=>o.dateText && PathOf(o).Contains("/IrisMessengerParent/"));
        Show(obj.dateText);yield return new WaitForSecondsRealtime(.45f);
        var date=new DateTime(2026,12,18);
        var label=obj.dateText;
        foreach(var locale in new[]{"zh-CN","en-US","fr-FR"})
        {
            var saved=CultureInfo.CurrentCulture;
            try{
                CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(locale);
                obj.SetDate(date);
                Assert("date-"+locale,Drawn(label)=="2026年12月18日" && label.text==date.ToString("MMMM d, yyyy").ToUpper(),Clip(Drawn(label)));
            }finally{CultureInfo.CurrentCulture=saved;}
        }
        obj.SetDate(new DateTime(2004,6,4));
        Assert("date-single-digits",Drawn(label)=="2004年6月4日");
        obj.RefreshToToday();
        Assert("date-now",Drawn(label)==DateTime.Now.ToString("yyyy年M月d日",CultureInfo.InvariantCulture),Clip(Drawn(label)));
        string raw=label.text;
        var scroll=label.GetComponentInParent<ScrollRect>();
        if(scroll){scroll.StopMovement();scroll.verticalNormalizedPosition=0;}
        yield return Shot("date");
        Language(false);yield return new WaitForSecondsRealtime(.35f);
        Assert("date-en",Drawn(label)==raw);
        Language(true);yield return new WaitForSecondsRealtime(.35f);
        Hide("IrisMessengerParent");
    }
    IEnumerator WebsiteProof()
    {
        yield return Browse("theradiantpath.com/about");
        var heading=Label("/CultAboutPage/FAQ/FAQtext");
        var body=Label("/CultAboutPage/FAQ/FAQanswerstext");
        var scroll=body.GetComponentInParent<ScrollRect>();
        if(scroll){scroll.StopMovement();scroll.verticalNormalizedPosition=0;}
        yield return new WaitForSecondsRealtime(.4f);
        var bottom=Ink(heading).Min(c=>Relative(heading,c.bottomLeft,heading.transform.parent).y);
        var top=Ink(body).Max(c=>Relative(body,c.topRight,heading.transform.parent).y);
        Assert("faq-gap",heading.isActiveAndEnabled && body.isActiveAndEnabled && bottom-top>=5 &&
            !body.isTextTruncated && Drawn(body).Contains("$9,999"),$"gap={bottom-top:F1} size={body.fontSize:F1}");
        yield return Shot("faq");
        yield return Browse("theradiantpath.com/membersarea");
        var login=Label("/CultMembersPage/Login/Username");
        Assert("member-email",login.isActiveAndEnabled && Drawn(login)=="邮箱",Clip(Drawn(login)));
        yield return Shot("login");
        Language(false);yield return new WaitForSecondsRealtime(.4f);
        Assert("member-email-en",Drawn(login)=="Email");
        Language(true);yield return new WaitForSecondsRealtime(.4f);
        Assert("member-email-again",Drawn(login)=="邮箱");
    }
}
