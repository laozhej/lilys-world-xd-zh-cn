using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using I2.Loc;
using LilyCN;
using Newtonsoft.Json;

public sealed partial class Probe
{
    static bool Icon(TMP_Text t)=>PathOf(t).Contains("IconsCanvas/") && t.transform.parent.name!="ScaryText";
    // A non-interactive measuring copy for inactive templates; activating their
    // GameObjects can start unrelated gameplay scripts, videos and timers.
    static void Reproduce(TMP_Text t,TextMeshProUGUI copy,string value)
    {
        var r=t.rectTransform;
        copy.rectTransform.pivot=r.pivot;
        copy.rectTransform.sizeDelta=r.rect.size;
        copy.font=t.font;copy.fontSharedMaterial=t.fontSharedMaterial;
        copy.fontStyle=t.fontStyle;copy.fontWeight=t.fontWeight;
        copy.fontSize=t.fontSize;
        copy.fontSizeMin=t.fontSizeMin;copy.fontSizeMax=t.fontSizeMax;
        copy.enableAutoSizing=t.enableAutoSizing;
        copy.margin=t.margin;copy.alignment=t.alignment;
        copy.richText=t.richText;copy.parseCtrlCharacters=t.parseCtrlCharacters;
        copy.enableWordWrapping=t.enableWordWrapping;copy.overflowMode=t.overflowMode;
        copy.lineSpacing=t.lineSpacing;copy.characterSpacing=t.characterSpacing;
        copy.paragraphSpacing=t.paragraphSpacing;copy.wordSpacing=t.wordSpacing;
        copy.enableKerning=t.enableKerning;copy.extraPadding=t.extraPadding;
        copy.text=value;
    }
    void Measure(string page,bool all)
    {
        var labels=All<TextMeshProUGUI>();
        var host=new GameObject("Measure",typeof(RectTransform),typeof(Canvas));
        var copy=new GameObject("Sample",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        copy.transform.SetParent(host.transform,false);
        copy.textPreprocessor=null;
        var rows=new List<object>();
        var icons=new List<float>();
        var failed=new List<string>();
        int singles=0;
        foreach(var t in labels)
        {
            if(!t.font || string.IsNullOrWhiteSpace(t.text) || !all&&!t.isActiveAndEnabled)continue;
            var s=t.textPreprocessor?.PreprocessText(t.text)??t.text;
            var rt=t.rectTransform;
            var parent=rt.parent as RectTransform;
            if(!parent || !Zh(s)&&!Icon(t))continue;
            var x=t;
            if(!t.isActiveAndEnabled){Reproduce(t,copy,s);x=copy;}
            x.ForceMeshUpdate();
            var info=x.textInfo;
            var visible=info.characterInfo.Take(info.characterCount).Where(c=>c.isVisible).ToArray();
            var a=visible.Length==0?0:visible.Min(c=>c.bottomLeft.x);
            var b=visible.Length==0?0:visible.Max(c=>c.topRight.x);
            var top=visible.Length==0?0:visible.Max(c=>c.topRight.y);
            var bottom=visible.Length==0?0:visible.Min(c=>c.bottomLeft.y);
            var center=parent.InverseTransformPoint(rt.TransformPoint(new Vector3((a+b)/2,(top+bottom)/2,0)))-(Vector3)parent.rect.center;
            var lines=info.lineInfo.Take(info.lineCount).Select(l=>l.visibleCharacterCount).ToArray();
            var width=rt.rect.width-t.margin.x-t.margin.z;
            var height=rt.rect.height-t.margin.y-t.margin.w;
            var pos=parent.InverseTransformPoint(rt.TransformPoint(rt.rect.center))-(Vector3)parent.rect.center;
            var tagless=Regex.Replace(s,@"</?[a-zA-Z][^<>\n]*>","").Trim();
            var px=parent.GetComponent<Image>();
            var icon=Icon(t);
            if(icon)icons.Add(Math.Abs(center.x));
            bool single=icon || !x.enableWordWrapping && x.enableAutoSizing && tagless.Length<=24 && t.rectTransform.rect.width>0;
            if(single && width>0 && height>0)
            {
                singles++;
                bool originalFile=icon && s=="Holes.png";
                bool wrongStyle=originalFile
                    ? t.font.name!="SourceCodePro-Bold SDF" || !t.enableWordWrapping || t.alignment!=TextAlignmentOptions.TopLeft
                    : icon && (!Zh(s) || t.alignment!=TextAlignmentOptions.Center);
                if(x.isTextTruncated || info.lineCount!=1 || visible.Length==0 || b-a>width+4 ||
                   icon && Math.Abs(center.x)>2f || wrongStyle)
                    failed.Add(PathOf(t)+" "+Clip(s,30));
            }
            rows.Add(new {
                path=PathOf(t),active=t.isActiveAndEnabled,icon,lines,sz=x.fontSize,
                align=t.alignment.ToString(),font=t.font.name,wrap=t.enableWordWrapping,
                auto=t.enableAutoSizing,mode=t.overflowMode.ToString(),trunc=x.isTextTruncated,
                w=width,h=height,ink=b-a,ih=top-bottom,dx=center.x,dy=center.y,
                px=pos.x,py=pos.y,pw=parent.rect.width,ph=parent.rect.height,scale=rt.localScale.x,
                area=rt.rect.ToString(),anchor=rt.anchorMin.ToString()+" "+rt.anchorMax.ToString(),
                pivot=rt.pivot.ToString(),margin=t.margin.ToString(),pos=rt.anchoredPosition.ToString(),
                image=px?px.sprite?.name:"",button=parent.GetComponent<Button>()!=null,
                raw=Clip(s,140),len=tagless.Length,hard=tagless.Count(c=>c=='\n'),shortText=Clip(tagless,80),
                drawn=Clip(x.GetParsedText(),80),unit=rt.lossyScale.x,ray=t.raycastTarget
            });
        }
        Destroy(host);
        File.WriteAllText(Path.Combine(folder,test+"-"+page+"-layout.json"),JsonConvert.SerializeObject(rows));
        Logger.LogInfo($"Layout {page} total={rows.Count}");
        if(page=="all" && test.Contains("Ship"))
        {
            int expected=UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex==2?16:8;
            Assert("icon-count",icons.Count==expected,$"count={icons.Count} max-dx={icons.DefaultIfEmpty().Max():F2}");
            Assert("labels-single",singles>expected && failed.Count==0,$"checked={singles} errors={failed.Count} "+string.Join(" | ",failed.Take(3)));
        }
    }
    IEnumerator LayoutRoute(int scene)
    {
        if(LocalizationManager.CurrentLanguage!=Plugin.Chinese){Switch(Plugin.Chinese);yield return new WaitForSecondsRealtime(.5f);}
        Measure("menu",true);
        yield return Explore(scene);
        var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(ok){if(!RealClick(ok))ok.onClick.Invoke();yield return new WaitForSecondsRealtime(.6f);}
        Measure("all",true);
        File.WriteAllLines(Path.Combine(folder,test+"-pages.txt"), All<Website>().SelectMany(w=>w.pages.Select(p=>w.name+"|"+p.pagePrefab?.name+"|"+string.Join(",",p.pageAddresses))).Distinct().OrderBy(v=>v));
        yield return Shot("desktop");
        if(test.Contains("Ship"))
        {
            var labels=All<TextMeshProUGUI>().Where(Icon).ToArray();
            var settings=labels.Select(x=>new {label=x,margin=x.margin,position=x.rectTransform.anchoredPosition,
                size=x.rectTransform.sizeDelta,alignment=x.alignment,raycast=x.raycastTarget,
                wrap=x.enableWordWrapping,face=x.font.name,drawn=Drawn(x)}).ToArray();
            LocalizationManager.SetLanguageAndCode(Plugin.English,"en-US",false,true);
            yield return new WaitForSecondsRealtime(.45f);
            Assert("desktop-english",labels.All(x=>x.enableWordWrapping && x.alignment!=TextAlignmentOptions.Center &&
                !Zh(Drawn(x))) && labels.Any(x=>Drawn(x).Contains("\n")), "restored="+labels.Length);
            yield return Shot("english");
            LocalizationManager.SetLanguageAndCode(Plugin.Chinese,"zh-CN",false,true);
            yield return new WaitForSecondsRealtime(.45f);
            Assert("desktop-roundtrip",settings.All(v=>v.label.margin==v.margin && v.label.alignment==v.alignment &&
                v.label.rectTransform.anchoredPosition==v.position && v.label.rectTransform.sizeDelta==v.size &&
                v.label.raycastTarget==v.raycast && v.label.enableWordWrapping==v.wrap && v.label.font.name==v.face &&
                Drawn(v.label)==v.drawn && !v.drawn.Contains("\n")),"checked="+settings.Length);
        }
        if(test.Contains("More"))
        {
            var cat=All<TextMeshProUGUI>().First(x=>PathOf(x).EndsWith("/Recyclebinparent/JournalOne/Text",StringComparison.Ordinal));
            Show(cat);yield return new WaitForSecondsRealtime(.55f);
            Assert("bin",Drawn(cat)=="猫咪视频" && cat.textInfo.lineCount==1 && !cat.isTextTruncated);
            yield return Shot("bin");
            Hide("Recyclebinparent");
            foreach(var addr in new[]{"throwbackarchive.com|archive","irisinks.com/about|about","irisinks.com/favs|favs","irisinks.com/music|music","upgig.com|career"})
            {
                var p=addr.Split('|');
                yield return Browse(p[0]);
                Measure(p[1],false);
                yield return Shot(p[1]);
            }
            yield return Browse("girlygames.com/dressup");
            // Only expose the result panel in this isolated render. Calling
            // EndGame would also write to the player's Steam achievements.
            var controller=All<DressupControllerBackupSystem>().First(x=>x.isActiveAndEnabled);
            controller.enabled=false;
            var label=controller.finishedPage.GetComponentsInChildren<TextMeshProUGUI>(true).First(x=>x.name=="FinishText");
            foreach(var button in All<Button>().Where(b=>b.isActiveAndEnabled && PathOf(b).Contains("DressupGame") &&
                b.GetComponentsInChildren<TextMeshProUGUI>().Any(x=>Drawn(x)=="开始")))button.gameObject.SetActive(false);
            Show(label);
            yield return new WaitForSecondsRealtime(.4f);
            Assert("result-panel",label.isActiveAndEnabled && Drawn(label)=="你真火辣！" && label.textInfo.lineCount==1);
            Measure("result",false);
            yield return Shot("result");
        }
        if(test.Contains("pages"))
        {
            foreach(string addr in File.ReadAllLines(Path.Combine(folder,"pages"+scene+".txt")))
            {
                var parts=addr.Split('|');
                yield return Browse(parts[0]);yield return new WaitForSecondsRealtime(.4f);
                Measure(parts[1],false);
                yield return Shot(parts[1]);
            }
        }
    }
}
