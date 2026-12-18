using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LilyCN
{
    // Apply only to known UI surfaces. Work in TMP layout units, never change
    // the RectTransform, button hit area, drag target, or stored English string.
    internal sealed class LabelLayout
    {
        readonly Vector4 margin;
        readonly TextAlignmentOptions alignment;
        readonly bool wrap,auto;
        readonly float size,min,max,paragraph;
        Vector4 target;
        TextAlignmentOptions align;
        float limit,lower,spacing;
        bool oneLine;

        LabelLayout(TMP_Text t)
        {
            margin=target=t.margin;
            alignment=align=t.alignment;
            auto=t.enableAutoSizing;
            wrap=t.enableWordWrapping;
            size=t.fontSize;min=t.fontSizeMin;max=t.fontSizeMax;
            paragraph=spacing=t.paragraphSpacing;
        }

        // Recenter the printable area on the associated button, compensating for
        // left-aligned English boxes with asymmetric pivots, margins or offsets.
        void Box(TMP_Text t,RectTransform button,float width,float height,float y,float x=0)
        {
            var r=t.rectTransform;
            Vector2 offset=r.InverseTransformPoint(button.TransformPoint(button.rect.center+new Vector2(x,y)));
            offset-=r.rect.center;
            var half=(r.rect.size-new Vector2(width,height))*.5f;
            target=new Vector4(half.x+offset.x,half.y-offset.y,half.x-offset.x,half.y+offset.y);
            align=TextAlignmentOptions.Center;
        }
        internal static LabelLayout For(TMP_Text t,string path)
        {
            bool Ends(string tail)=>path.EndsWith(tail,StringComparison.Ordinal);
            var parent=t.transform.parent as RectTransform;
            bool desktop=(path.StartsWith("IconsCanvas/",StringComparison.Ordinal)||path.StartsWith("Wallpaper/IconsCanvas/",StringComparison.Ordinal))
                && parent && parent.GetComponent<Button>() && (t.name=="Text" || t.name=="Text (TMP)" || t.name=="Photos");
            bool bin=Ends("/Recyclebinparent/JournalOne/Text") || Ends("/Recyclebinparent/JournalTwo/Text");
            if(desktop || bin)
            {
                var d=new LabelLayout(t);
                if(desktop)d.Box(t,parent,164,40,-80);
                else d.Box(t,parent,68,27,-45);
                d.oneLine=true;
                d.limit=desktop?25:15;
                d.lower=desktop?18:12;
                return d;
            }
            LabelLayout Fit(float cap,float floor,bool single=true,bool centered=false)
            {
                var d=new LabelLayout(t){limit=cap,lower=floor,oneLine=single};
                if(centered)d.align=TextAlignmentOptions.Center;
                return d;
            }
            if(path.Contains("/MessengerBuddyListParent/WhiteBg/") && t.name=="Text (TMP)")
            {
                // The three original buttons have different label pivots and one
                // is centered. Keep their 24pt Source Code Pro and status dots.
                var d=Fit(t.fontSizeMax,t.fontSizeMin);
                d.Box(t,parent,216,34,0,12);
                d.align=TextAlignmentOptions.MidlineLeft;
                return d;
            }
            if(Ends("/StreamerSettings/disclaimer text") && t.fontSize<=14)
                return Fit(13,11,false);
            if(Ends("/SeizureWarning Parent/BeigeBG/Inside/Description"))
            {
                var d=Fit(25,22,false);
                d.target.w-=160;
                d.spacing=18;
                return d;
            }
            if(Ends("/CultAboutPage/FAQ/FAQanswerstext"))
            {
                var d=Fit(20,16,false);
                d.target.y+=12;
                d.target.w-=12;
                return d;
            }
            if(Ends("/CultMembersPage/Login/Username") || Ends("/CultMembersPage/Login/Password"))
            {
                var d=Fit(20,17);
                d.target.y-=5;
                return d;
            }
            if(path.Contains("/CallNow/PhoneCallHome/Gradient/Plans/") && t.name.StartsWith("Title",StringComparison.Ordinal))
            {
                var d=Fit(23,18,true,true);
                d.Box(t,parent,190,38,49);
                return d;
            }
            if(path.Contains("/Therapy/") && path.Contains("/WhiteBg/TopButtons/"))return Fit(23,15);
            if(Ends("/TherapyTeam/WhiteBg/TeamHeaderText"))return Fit(32,26);
            if(Ends("/HomeFindPeople/White/Wrongpassword"))return Fit(25,20);
            if(path.Contains("/FindRealPeople/") && Ends("/Name/BasicInfo"))
            {
                // Use the empty space to the right of the profile. A wrapped
                // city pushes the last line into the aliases section below.
                var d=Fit(20,16,false);
                d.target.z-=110;
                return d;
            }
            if(Ends("/TopButtonHolder/Homebutton/HomeButton"))
            {
                var d=Fit(18,15);
                d.Box(t,parent,176,40,0);
                return d;
            }
            if(Ends("/CultAboutPage/Text (TMP)"))return Fit(30,23);
            if(Ends("/Irispage/Accessed list"))return Fit(30,22);
            if(path.Contains("/MissingPeople/") && (path.Contains("/Orange/missingpeopelbutton/") || path.Contains("/Orange/gethelpbutton/")))return Fit(26,20);
            if(Ends("/AlexMeme/Text (TMP)"))return Fit(60,45,true,true);
            if(Ends("/DressupGame/MainPage/FinishedPage/FinishText"))return Fit(125,100,true,true);
            if(Ends("/Homebutton/THE CALABASAS CHRONICLE"))return Fit(36,29,false);
            if(path.Contains("/MedicalID/"))
            {
                if(Ends("/White/Top/Title"))return Fit(30,24);
                if(Ends("/Whitmoreprofile/LicenseTitle"))return Fit(34,26);
                if(Ends("/Whitmoreprofile/LicenseDescText"))return Fit(19,16,false);
                if(Ends("/About/Boardmemberstext") || Ends("/About/Reviewcommitteetext"))return Fit(22,18,false);
            }
            if(path.Contains("/MissingPeople/"))
            {
                if(path.Contains("/Logo/"))
                {
                    // "MISSING" and "PEOPLE" are two separate Text objects.
                    var county=t.name=="Text (TMP)";
                    var d=Fit(county?27:36,24);
                    d.Box(t,parent,county?174:78,county?40:52,county?24:-16,
                          county?0:t.name=="Text (TMP) (1)"?-36:36);
                    return d;
                }
                if(Ends("/SimonBoyd/White/Text (TMP) (1)"))return Fit(24,19,false);
                if(Ends("/Home/White/Title/Text (TMP) (3)"))return Fit(24,20);
                if(Ends("/Home/White/Title (1)/Text (TMP) (4)"))return Fit(22,18,false);
                if(Ends("/Home/White/Title") || Ends("/Home/White/Title (1)"))return Fit(32,28);
                if(path.Contains("/GetHelp/White/"))
                {
                    if(t.name=="Text (TMP) (4)")return Fit(22,18,false);
                    if(Ends("/Don'twait") || Ends("/GetHelp") || Ends("/reachout"))return Fit(32,26);
                }
            }
            if(path.Contains("/CultWebsite Variant/") && t.fontSize>=30 && t.rectTransform.rect.height<=34 &&
                t.rectTransform.rect.height>25 && t.transform.childCount>0)return Fit(24,20);
            if(Ends("/UpgigHome/white/CATCHphrase"))return Fit(45,35);
            if(Ends("/OffWhite/GameObject/Intro") && path.Contains("/IrisPortfolio/"))return Fit(44,35,false,true);
            if(Ends("/IrisPortfolio/About/Intro"))return Fit(32,26,false);
            if(Ends("/TherapyHome/WhiteBg/GreenBG/Text (TMP)"))
            {
                var d=Fit(30,24);
                d.Box(t,parent,477,58,13);
                return d;
            }
            if(path.Contains("/5StarReddit/") && Ends("/GameObject/Description") &&
                (path.Contains("/5StarVent/Post")||path.Contains("/5StarRadiantPath/Post")))return Fit(16,13,false);
            if(path.Contains("/MoreAboutAlexPanel/") && t.name=="AboutAlexDesc")return Fit(23,17,false);
            if(path.Contains("/IrisY2kBlog/") && path.Contains("/PinkPanel/") &&
                (t.name=="Text (TMP)" || t.name=="Text (TMP) (1)"))return Fit(26,18,false);
            if(Ends("/GreyBanner/InternetHistoryText"))return Fit(34,28,true,true);
            if(Ends("/LeftPanel/Logotext"))return Fit(19,17,false);
            if(path.Contains("PhotoGallery/") && t.alignment==TextAlignmentOptions.Top &&
                t.name.EndsWith("Text",StringComparison.Ordinal) && t.enableAutoSizing)return Fit(18,13,true,true);
            if(path.Contains("/WebWatchAd/"))
            {
                if(t.name=="ParentalControlstext")return Fit(27,22,true,true);
                if(t.name=="ParentalControlstext (1)")return Fit(15,12,false,true);
                if(t.name=="Title" || t.name=="TitleText")return Fit(29,23,true,true);
                if(t.name=="DescriptionText")
                {
                    var d=Fit(17,15,false,true);
                    d.Box(t,parent,194,144,-42,-52);
                    return d;
                }
            }
            if(Ends("/PostOne/GameObject/Title") && path.Contains("/5StarVent/"))return Fit(27,22);
            if(Ends("/RealMinigameParent/Mingame7.5/Description") || Ends("/Mingame7.5/Comment") ||
                Ends("/Mingame7.5/A few comments/Comment (1)"))return Fit(24,18);
            return null;
        }
        internal void Apply(TMP_Text t,bool chinese)
        {
            t.margin=chinese?target:margin;
            t.paragraphSpacing=chinese?spacing:paragraph;
            t.alignment=chinese?align:alignment;
            t.enableWordWrapping=chinese && oneLine?false:wrap;
            t.fontSizeMax=chinese?limit:max;
            t.fontSizeMin=chinese?lower:min;
            t.enableAutoSizing=chinese || auto;
            if(!chinese)t.fontSize=size;
        }
    }
}
