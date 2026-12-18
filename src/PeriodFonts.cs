using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace LilyCN
{
    // These are display accents, not global TMP fallbacks. Keep each English
    // label's original glyphs, spacing, and material; fill only missing glyphs.
    internal static class PeriodFonts
    {
        internal enum Accent { None,Pixel,Ink,Pop }
        static readonly Dictionary<Accent,TMP_FontAsset> faces=new Dictionary<Accent,TMP_FontAsset>();
        static readonly Dictionary<TMP_FontAsset,Dictionary<Accent,TMP_FontAsset>> pairs=new Dictionary<TMP_FontAsset,Dictionary<Accent,TMP_FontAsset>>();
        static readonly Dictionary<TMP_FontAsset,TMP_FontAsset> originals=new Dictionary<TMP_FontAsset,TMP_FontAsset>();
        static readonly string[] mono={"Pixelify","Orbitron","Audiowide","Electronic Highway Sign","RubikMonoOne"};
        static readonly string[] sticker={"ComicNeue-Bold","EmilysCandy","IrishGrover","Barriecito","GamjaFlower","Chewy","DCC - Ash","Saint-4ZJ4","HennyPenny"};
        static readonly string[] handwriting={"TheGirlNextDoor","ComicNeue-Regular","RockSalt","DawningofaNewDay","PatrickHandSC","SueEllenFrancisco","SquarePeg","Gaegu"};
        internal static string Root;
        internal static bool Active=>faces.Count!=0;
        internal static bool HasInk=>faces.ContainsKey(Accent.Ink);
        internal static void Load()
        {
            if(Active)return;
            if(File.Exists(Path.Combine(Root,"plain-fonts.txt")))
            {
                Runtime.Log.LogInfo("Typography: plain Noto mode");
                return;
            }
            foreach(var face in new[]{Accent.Pixel,Accent.Ink,Accent.Pop})
            {
                string path=Path.Combine(Root,"LilyCN-"+face+".ttf");
                try
                {
                    if(!File.Exists(path))throw new FileNotFoundException("Optional face file missing");
                    var file=new Font(path.Replace('\\','/'));
                    file.hideFlags=HideFlags.DontUnloadUnusedAsset;
                    var asset=TMP_FontAsset.CreateFontAsset(file,face==Accent.Pixel?60:56,5,GlyphRenderMode.SDFAA,
                        2048,2048,AtlasPopulationMode.Dynamic,true);
                    if(!asset)throw new InvalidDataException("No font face");
                    asset.name="LilyCN "+face+" SDF";
                    asset.hideFlags=HideFlags.DontUnloadUnusedAsset;
                    asset.fallbackFontAssetTable=new List<TMP_FontAsset>{Runtime.Font};
                    string chars=face==Accent.Pixel?"简体中文英语电脑设置保存邮件网页日记回收站照片迷宫游戏即时通讯音频复习指南":
                        face==Accent.Ink?"我的主页日记心情博客最喜欢的音乐关于我":"装扮游戏好友星座开始再玩一次";
                    asset.TryAddCharacters(chars,out string miss);
                    if(!string.IsNullOrEmpty(miss))throw new InvalidDataException("Missing "+miss);
                    if(face==Accent.Pixel && asset.material.HasProperty("_Sharpness"))asset.material.SetFloat("_Sharpness",.55f);
                    faces.Add(face,asset);
                    Runtime.Log.LogInfo($"Typography {face} family={asset.faceInfo.familyName} size={asset.faceInfo.pointSize} sample={chars.Length}");
                }
                catch(Exception e){ Runtime.Log.LogWarning("Typography "+face+" unavailable, using Noto: "+e.Message); }
            }
        }
        static bool Starts(string face,params string[] prefixes)
        {
            foreach(string p in prefixes)if(face.StartsWith(p,StringComparison.Ordinal))return true;
            return false;
        }
        static Accent Pick(string face,string path)
        {
            // The English logo is already real TMP with an ornamental face.
            if(path.EndsWith("/GirlsOnly.Com",StringComparison.Ordinal))return Accent.None;
            if(path.IndexOf("subtitle",StringComparison.OrdinalIgnoreCase)>=0 ||
               path.Contains("/Text Area/") || path.Contains("/CalculatorParent/Panel/") ||
               path.Contains("/Credits/") || path.Contains("/OpeningCanvas/") ||
               path.Contains("/StreamerSettings/") || path.Contains("Disclaimer"))return Accent.None;
            if(path.Contains("/ChangeLanguageButtons/") || path.Contains("/streamermode/") ||
               path.EndsWith("/TopBar/WebBrowserText",StringComparison.Ordinal) ||
               path.EndsWith("/TopBar (1)/WebBrowserText",StringComparison.Ordinal) ||
               path.Contains("/ChatName/Name") || path.Contains("/CommandPromptStartParent/") ||
               path.Contains("/CommandPromptFinishParent/"))return Accent.Pixel;
            if((path.Contains("/IconsCanvas/") || path.StartsWith("IconsCanvas/",StringComparison.Ordinal)) &&
                face.StartsWith("SourceCodePro",StringComparison.Ordinal))return Accent.Pixel;
            if(Starts(face,mono))return Accent.Pixel;
            if(face.StartsWith("Poppins-Bold",StringComparison.Ordinal) && path.Contains("/Horoscopes/Row1/"))return Accent.Pop;
            if(Starts(face,sticker))return Accent.Pop;
            if(Starts(face,handwriting))return Accent.Ink;
            return Accent.None;
        }
        internal static Accent Select(TMP_Text t,string path)
        {
            if(!Active || !t.font)return Accent.None;
            var loc=t.GetComponent<Localize>();
            var name=loc && loc.enabled && !string.IsNullOrEmpty(loc.mTermSecondary)?loc.mTermSecondary:t.font.name;
            var a=Pick(name,path);
            return faces.ContainsKey(a)?a:Accent.None;
        }
        internal static bool KeepPrimary(Localize cmp)
        {
            if(!Active || !cmp)return false;
            var t=cmp.GetComponent<TextMeshProUGUI>();
            return t && Select(t,Display.Hierarchy(t.transform))!=Accent.None;
        }
        static TMP_FontAsset Pair(TMP_FontAsset original,Accent kind)
        {
            var cn=faces[kind];
            if(original==Runtime.Font || original.name.StartsWith("NotoSansSC-",StringComparison.Ordinal))return cn;
            if(!pairs.TryGetValue(original,out var byFace))
                pairs[original]=byFace=new Dictionary<Accent,TMP_FontAsset>();
            if(byFace.TryGetValue(kind,out var current)&&current)return current;
            // Clone the Latin font asset metadata only. Its original atlas and
            // material are shared read-only, with the original left untouched.
            var combined=UnityEngine.Object.Instantiate(original);
            combined.name=original.name+" [LilyCN "+kind+"]";
            combined.hideFlags=HideFlags.DontUnloadUnusedAsset;
            combined.atlasPopulationMode=AtlasPopulationMode.Static;
            combined.fallbackFontAssetTable=new List<TMP_FontAsset>{cn,original,Runtime.Font};
            combined.ReadFontAssetDefinition();
            byFace[kind]=combined;
            originals[combined]=original;
            return combined;
        }
        internal sealed class Choice
        {
            readonly TMP_FontAsset original;
            readonly Material originalMaterial;
            readonly Accent kind;
            TMP_FontAsset paired;
            internal Choice(TMP_Text t,string path)
            {
                kind=Select(t,path);
                if(kind==Accent.None)return;
                // A cloned browser tab can already reference the style pair
                // installed on its template. Reuse it and remember the true base.
                if(originals.TryGetValue(t.font,out var baseFace)){
                    original=baseFace;
                    paired=t.font;
                }else original=t.font;
                originalMaterial=t.fontSharedMaterial;
            }
            internal void Apply(TMP_Text t,bool chinese)
            {
                if(kind==Accent.None || !original)return;
                if(chinese)
                {
                    if(!paired)paired=Pair(original,kind);
                    if(t.font!=paired)t.font=paired;
                }
                else if(t.font==paired)
                {
                    t.font=original;
                    if(originalMaterial)t.fontSharedMaterial=originalMaterial;
                }
            }
        }
    }
}
