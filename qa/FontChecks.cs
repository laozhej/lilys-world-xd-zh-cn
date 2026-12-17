using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using I2.Loc;
using LilyCN;
using Newtonsoft.Json.Linq;
using BepInEx;

public sealed partial class Probe
{
    void TypeAudit(string page)
    {
        var sb=new StringBuilder();
        var tally=new Dictionary<string,int>();
        int latin=0,bad=0,replacement=0,nested=0;
        int tagged=0;
        bool retro=LocalizationManager.CurrentLanguage==Plugin.Chinese && !test.Contains("plain");
        foreach(var t in All<TextMeshProUGUI>().Where(x=>x.isActiveAndEnabled && !String.IsNullOrEmpty(x.text)))
        {
            if(t.GetComponentInParent<TMP_InputField>())continue;
            var f=t.font;
            if(!f)continue;
            if(f.name.Contains("[LilyCN") || f.name=="LilyCN Pixel SDF" || f.name=="LilyCN Ink SDF" || f.name=="LilyCN Pop SDF" ||
               (LocalizationManager.CurrentLanguage==Plugin.English && f.name=="LilyCN NotoSansSC SDF"))tagged++;
            if(f.name.Contains("] [LilyCN"))nested++;
            string path=PathOf(t);
            string chars=Drawn(t);
            var faces=new HashSet<string>();
            for(int i=0;i<t.textInfo.characterCount;i++)
            {
                var info=t.textInfo.characterInfo[i];
                if(!info.isVisible || !info.fontAsset || info.elementType!=TMP_TextElementType.Character)continue;
                string face=info.fontAsset.name;
                char c=info.character;
                if(c=='\ufffd' || c=='\u25a1')replacement++;
                if(c>=0x4e00 && c<=0x9fff)
                {
                    faces.Add(face);
                    tally[face]=tally.TryGetValue(face,out var count)?count+1:1;
                }
                if(f.name.Contains("[LilyCN") && (c>='A' && c<='Z' || c>='a' && c<='z' || c>='0' && c<='9'))
                {
                    latin++;
                    if(face.StartsWith("LilyCN "))bad++;
                }
            }
            sb.AppendLine($"{path}\t{f.name}\t{string.Join("/",faces)}\t{t.textInfo.characterCount}\t{t.fontSize:F1}\t{t.rectTransform.rect.width:F0}\t{t.rectTransform.rect.height:F0}\t{Clip(chars,45)}");
        }
        File.WriteAllText(Path.Combine(folder,test+"-"+page+"-type.tsv"),sb.ToString());
        var stats=string.Join(" ",tally.Select(e=>e.Key+":"+e.Value));
        Logger.LogInfo($"TypeAudit {page} latin={latin} latinWrong={bad} replacements={replacement} {stats}");
        Assert("glyph-integrity-"+page,bad==0 && replacement==0 && nested==0,$"latin={latin} substituted={bad} replacements={replacement} nested={nested}");
        if(!retro){
            Assert("original-style-"+page,tagged==0,"accent-labels="+tagged);
            if(page=="blog" && LocalizationManager.CurrentLanguage==Plugin.English){
                var link=All<TextMeshProUGUI>().FirstOrDefault(x=>x.isActiveAndEnabled && PathOf(x).EndsWith("/AboutMeButton/AboutMe",StringComparison.Ordinal));
                Assert("english-original-link",link && link.font.name=="TheGirlNextDoor-Regular SDF",link?.font?.name);
            }
            return;
        }
        string required=page=="blog" || page=="posts"?"Ink":page=="stars" || page=="dress"?"Pop":"Pixel";
        string key="LilyCN "+required+" SDF";
        Assert("visible-"+page,tally.ContainsKey(key),required+" Han="+(tally.ContainsKey(key)?tally[key]:0));
        if(page=="posts")Assert("post-title",tally.ContainsKey("LilyCN Pop SDF") && latin>0,stats);
        if(page=="stars"){
            var mark=All<TextMeshProUGUI>().FirstOrDefault(t=>t.isActiveAndEnabled && t.text=="GirlsOnly.Com");
            Assert("logo",mark && mark.font.name.StartsWith("EmilysCandy") && !mark.font.name.Contains("LilyCN"),mark?.font?.name);
        }
    }
    void FaceCoverage()
    {
        var all=JObject.Parse(File.ReadAllText(Path.Combine(Paths.PluginPath,"LilyCN","zh-CN.json")))["glyphs"].Value<string>();
        foreach(string kind in new[]{"Pixel","Ink","Pop"})
        {
            var f=Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(t=>t.name=="LilyCN "+kind+" SDF");
            if(!f){Assert("face-"+kind,false,"not loaded");continue;}
            f.TryAddCharacters(all,out string missing);
            int missingAfter=all.Count(c=>!f.HasCharacter(c,true,true));
            Assert("face-"+kind,missingAfter==0 && f.faceInfo.familyName=="LilyCN "+kind,$"direct={all.Count(c=>f.HasCharacter(c))}/{all.Length} native-missing={missing??""} fallback-missing={missingAfter}");
        }
    }
    IEnumerator FontRoute()
    {
        bool chinese=!test.Contains("english");
        if(LocalizationManager.CurrentLanguage!=(chinese?Plugin.Chinese:Plugin.English)){
            Switch(chinese?Plugin.Chinese:Plugin.English);
            yield return new WaitForSecondsRealtime(.65f);
        }
        TypeAudit("menu");
        yield return Explore(2);
        var ok=All<Button>().FirstOrDefault(x=>x.name=="OKButton"&&x.isActiveAndEnabled && PathOf(x).Contains("OpeningCanvas"));
        if(ok){if(!RealClick(ok))ok.onClick.Invoke();yield return new WaitForSecondsRealtime(.65f);}
        TypeAudit("desktop");
        yield return Shot("desktop");
        var maze=All<TextMeshProUGUI>().First(t=>PathOf(t).Contains("/ScaryMazeRudimentaryParent/Start/") && t.text=="The Mouse Maze");
        Show(maze);
        yield return new WaitForSecondsRealtime(.55f);
        TypeAudit("maze");
        yield return Shot("maze");
        Hide("ScaryMazeRudimentaryParent");
        foreach(var pair in new[]{"lilysworldxd.com|blog","lilysworldxd.com/posts|posts","girlsonly.com/horoscopes|stars","girlygames.com/dressup|dress"})
        {
            var row=pair.Split('|');
            yield return Browse(row[0]);
            yield return new WaitForSecondsRealtime(.6f);
            TypeAudit(row[1]);
            yield return Shot(row[1]);
        }
        if(chinese&&!test.Contains("plain"))FaceCoverage();
    }
}
