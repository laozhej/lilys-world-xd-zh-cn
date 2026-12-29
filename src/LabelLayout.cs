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
        // Horizontally center the printable span inside container without shifting Y.
        static TextAlignmentOptions HCenter(TextAlignmentOptions a)
        {
            int v=(int)a & 0xFF00;
            return v==0?TextAlignmentOptions.Center:(TextAlignmentOptions)(v | 2);
        }
        void CenterX(TMP_Text t,RectTransform container,float padX=16,float minWidth=0)
        {
            var r=t.rectTransform;
            float cy=container.InverseTransformPoint(r.TransformPoint(r.rect.center)).y;
            float half=Math.Max(minWidth*.5f,container.rect.width*.5f-padX);
            float cx=container.rect.center.x;
            float left=r.InverseTransformPoint(container.TransformPoint(new Vector2(cx-half,cy))).x;
            float right=r.InverseTransformPoint(container.TransformPoint(new Vector2(cx+half,cy))).x;
            target.x=left-r.rect.xMin;
            target.z=r.rect.xMax-right;
            align=HCenter(alignment);
        }
        // Bottom margin that keeps the text above an element drawn inside the
        // lower part of its box, such as a tweet's counters or the next heading.
        static float Above(TMP_Text t,Transform obstacle,float pad)
        {
            if(!obstacle)return 0;
            var r=t.rectTransform;
            float top=float.MinValue;
            var c=new Vector3[4];
            foreach(var g in obstacle.GetComponentsInChildren<Graphic>(true))
            {
                if(!g.gameObject.activeSelf || g==t)continue;
                g.rectTransform.GetWorldCorners(c);
                foreach(var p in c)top=Math.Max(top,r.InverseTransformPoint(p).y);
            }
            var box=r.rect;
            if(top==float.MinValue || top<=box.yMin || top>=box.yMax-8)return 0;
            return top+pad-box.yMin;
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
            if(Ends("/SeizureWarning Parent/BeigeBG/Inside/Title"))
            {
                var d=Fit(40,30);
                if(parent)d.CenterX(t,parent,24,740);
                return d;
            }
            if(Ends("/SeizureWarning Parent/BeigeBG/Inside/Description"))
            {
                var d=Fit(25,22,false);
                d.target.x+=18;
                d.target.z+=18;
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
            if(Ends("/OffWhite/GameObject/Intro") && path.Contains("/IrisPortfolio/"))
            {
                var d=Fit(40,32,false,true);
                d.target.x+=24;
                d.target.z+=24;
                return d;
            }
            if(Ends("/IrisPortfolio/About/Intro"))
            {
                // CJK glyphs rise above the Latin cap height into the heading.
                var d=Fit(32,26,false);
                d.target.y+=8;
                return d;
            }
            if(Ends("/TherapyHome/WhiteBg/GreenBG/Text (TMP)"))
            {
                var d=Fit(30,24);
                d.Box(t,parent,477,58,13);
                return d;
            }
            if(path.Contains("/5StarReddit/") && Ends("/GameObject/Description") &&
                (path.Contains("/5StarVent/Post")||path.Contains("/5StarRadiantPath/Post")))return Fit(16,13,false);
            if(path.Contains("/MoreAboutAlexPanel/") && t.name=="AboutAlexDesc")
            {
                var d=Fit(23,17,false);
                d.target.y+=6;
                return d;
            }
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
            // 0.2.2 player reports. Chinese paragraphs are taller than the English
            // ones these fixed boxes were sized for. Where a box reaches under the
            // next picture or divider, the bottom margin stops the text above it.
            if(path.Contains("/IrisNewsletter") && path.Contains("/PostText/PostTExt"))
            {
                var d=Fit(20,16,false);
                if(path.Contains("/PostTwo/") && t.name=="PostTExt (1)")d.target.w+=176;
                if(path.Contains("/PostTwo/") && t.name=="PostTExt (2)")d.target.w+=182;
                return d;
            }
            if(Ends("/IrisPortfolio/VisDev/ScrollParentNew Variant/NewScroll View/Viewport/Content/OffWhite/text"))
            {
                var d=Fit(35,26,false);
                d.target.w+=31;
                return d;
            }
            if(path.Contains("/5StarReddit/5StarRadiantPath") && Ends("/GameObject/Post/PostText"))return Fit(17,14,false);
            if(Ends("/BusinessEntitySearch/HolisticLiving/Cream/Information"))return Fit(23,18,false);
            if(Ends("/QuizWarning Parent/BeigeBG/Inside/Title"))return Fit(36,30);
            if(Ends("/QuizWarning Parent/BeigeBG/Inside/Description"))
            {
                var d=Fit(25,21,false);
                d.target.y+=10;
                return d;
            }
            if(Ends("/Dutiestitle/desc (1)") && t.transform.parent && t.transform.parent.parent)
            {
                // Auto-sizing measures line boxes, which reach below the drawn
                // glyphs. Letting the box overlap the heading's box by a few units
                // still leaves the glyphs clear of the heading text.
                float clear=Above(t,t.transform.parent.parent.Find("historytitle"),-9);
                if(clear>0)
                {
                    var d=Fit(t.fontSize,14,false);
                    d.target.w+=clear;
                    return d;
                }
            }
            // Tweets and video captions: keep the text clear of the counters row.
            if(path.Contains("/Websitecontainer/Flutter/") && t.transform.parent &&
               (t.name=="TweetText" || t.name=="Text" && t.transform.parent.name.Contains("Tweet")))
            {
                // A few units of overlap with the counters row box stay clear of the
                // drawn icons. Shrinking every two-line tweet to avoid them looks worse.
                float clear=Above(t,t.transform.parent.Find("Icons"),-3);
                if(clear>0)
                {
                    float cap=t.enableAutoSizing?t.fontSizeMax:t.fontSize;
                    var d=Fit(cap,Math.Max(13,cap-2),false);
                    d.target.w+=clear;
                    return d;
                }
            }
            if(path.Contains("/TikTok/Loopster/") && (Ends("/Header/bio") || t.name=="Caption"))return Fit(20,15,false);
            if(path.Contains("/IrisPortfolio/Pudong/") && Ends("/GameObject/Headers/Text (TMP)"))return Fit(36,28,false);
            // Both schedule columns share one size so the two days line up.
            if(path.Contains("/RetreatSchedule/RadiantPathtitle/desc"))return Fit(15.5f,15.5f,false);
            if(Ends("/White/pink/cult desc"))return Fit(25,20,false);
            // CJK glyphs reach lower than Latin ones on these single headings.
            if((path.Contains("/CultLilyLogin/Panel/") || path.Contains("/WhitmoreLogin/Panel/")) && t.name.StartsWith("Text (TMP)",StringComparison.Ordinal))
            {
                var d=t.name=="Text (TMP) (1)"?Fit(40,34):Fit(25,21);
                if(t.name=="Text (TMP) (1)")d.target.w+=8;else d.target.y+=6;
                return d;
            }
            if(path.Contains("Palster") && Ends("/Profile button/Text (TMP)"))
            {
                var d=Fit(21,16,true,true);
                d.target.x+=10;d.target.z+=4;
                return d;
            }
            if(Ends("/About/Plaid/Text (TMP) (1)") && path.Contains("/IrisY2kBlog/"))return Fit(34,30,true,true);
            if(Ends("/GameObject/Content/The Radiant Retreat"))
            {
                var d=Fit(36,32);
                d.target.w+=8;
                return d;
            }
            if(path.Contains("/TikTok/Loopster/") && Ends("/Black/Comments/Text (TMP)"))
            {
                var d=Fit(26,22);
                d.target.w+=6;
                return d;
            }
            // Audit layout polish: SecLink banner & bubbles, centered headings,
            // newsletter card spacing, quote box margins, category pills, audio list,
            // and final developer letter clearance from top-right flower art.
            if(Ends("/HomeSecretChat/Banner/Text (TMP)") && t.fontSize>=30)return Fit(32,24);
            if(Ends("/HomeSecretChat/People/LongTxtBubble/Text (TMP)"))
            {
                var d=Fit(18,14);
                if(parent)d.CenterX(t,parent,8);
                return d;
            }
            if(Ends("/HomeSecretChat/People/ShortTxtBubble/Hi"))
            {
                var d=Fit(20,14);
                if(parent)d.CenterX(t,parent,6);
                return d;
            }
            if(Ends("/Play Button/Proceed To Duplicate Scene") || Ends("/Play Button (1)/Proceed To Duplicate Scene"))
            {
                var d=Fit(29.5f,22);
                if(parent)d.CenterX(t,parent,0,160);
                return d;
            }
            if(Ends("/PlasticSurgeon/FirstTimePatients/GreenBanner/bigtext"))
            {
                var d=Fit(44,32);
                if(parent)d.CenterX(t,parent,24);
                return d;
            }
            if(Ends("/MedicalID/LicenseSearch/White/LicenseTitle"))
            {
                var d=Fit(38,28);
                if(parent)d.CenterX(t,parent,24);
                return d;
            }
            if(path.Contains("/IrisNewsletter") && Ends("/Postcontent/Text/PostTitle"))return Fit(30,24);
            if(path.Contains("/IrisNewsletter") && Ends("/Postcontent/Text/Description"))
            {
                var d=Fit(20,16,false);
                d.target.y+=5;
                return d;
            }
            if(path.Contains("/SeraphineBlog/") && Ends("/LeftPanel/Pink/Text (TMP)"))
            {
                var d=Fit(19.5f,15,false);
                d.target.x+=10;
                d.target.z+=10;
                return d;
            }
            if(path.Contains("/5StarReddit/") && (Ends("/Category/Text (TMP)") || Ends("/Category (1)/Text (TMP)")))
            {
                var d=Fit(20,15);
                if(parent)d.CenterX(t,parent,6);
                return d;
            }
            // A recovered password must not break at the end of a line. The page beside
            // the box is empty, so let the line run wider at the original size.
            if(Ends("/UnlockedPW/InputEmailText") || Ends("/UnlockedPWLily/InputEmailText"))
            {
                float full=t.enableAutoSizing?t.fontSizeMax:t.fontSize;
                var d=Fit(full,full*.7f);
                bool left=((int)t.alignment & 0xFF)==1;
                d.target.z-=left?260:130;
                if(!left)d.target.x-=130;
                return d;
            }
            // The second playlist row has a much narrower title box than the others.
            if(Ends("/MusicPlayerParent/Content/SongsList/Song2Button/TitleArtistText"))
            {
                var d=Fit(t.fontSizeMax,t.fontSizeMin);
                d.target.z-=170;
                return d;
            }
            if((path.Contains("/VoicePlayerParent/Content/SongsList/") ||
                path.Contains("/VoicePlayerIrisApology/IrisParent/Content/SongsList/") ||
                path.Contains("/ActualSecretDiaryParent/Content/SongsList/")) &&
               (t.name=="Text (TMP)" || t.name=="Text (TMP) (1)" || t.name=="TitleArtistText"))
                return Fit(15.5f,13);
            if(t.gameObject.scene.buildIndex==3)
            {
                if(path=="Canvas/BG/Container/Text (TMP)")
                {
                    var d=Fit(t.fontSize*.82f,t.fontSize*.72f,false);
                    d.target.z+=76;
                    return d;
                }
                if(path=="Canvas/Buttons/Instagram/Text (TMP)")
                {
                    var d=Fit(t.fontSize*.66f,20,true,true);
                    d.target.x+=10;
                    d.target.z+=10;
                    return d;
                }
            }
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
