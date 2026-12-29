using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LilyCN
{
    // After the reset, the karaoke song in Lily's quiz is named only in a Web Watch
    // screenshot of her journal, a picture with English text. Chinese text is laid over
    // the page area of that picture. The picture itself is not changed, and English
    // shows it as it is. The text comes from the catalog like any other label, so F6
    // switches its wording too.
    internal sealed class PictureText : MonoBehaviour
    {
        const string Row="shot_journal", Picture="s1";
        // The page inside the 643 x 490 screenshot, measured from its top left corner.
        const float Width=643, Height=490, Left=17, Top=42, Right=609, Bottom=469;
        Image image;
        RectTransform page;
        TextMeshProUGUI label;

        internal static void Scan(Scene scene)
        {
            if(!Runtime.Data.ui.ContainsKey(Row))return;
            int n=0;
            // One window belongs to this picture alone; the gallery shows it among others.
            foreach(var i in Runtime.Components<Image>().Where(i=>i.gameObject.scene==scene && i.name=="DisplayImage" && Is(i.sprite)))n+=Attach(i);
            foreach(var g in Runtime.Components<SeperatePhotoGallerySwitch>().Where(g=>g.gameObject.scene==scene && g.displayImage &&
                (g.images!=null && g.images.Any(Is) || g.owner && g.owner.photos!=null && g.owner.photos.Any(p=>p!=null && Is(p.photo)))))n+=Attach(g.displayImage);
            if(n>0)Runtime.Log.LogInfo($"Picture text scene={scene.buildIndex} pictures={n}");
        }
        static bool Is(Sprite s) => s && s.name==Picture && Mathf.Abs(s.rect.width-Width)<2 && Mathf.Abs(s.rect.height-Height)<2;
        static int Attach(Image image)
        {
            if(image.GetComponent<PictureText>())return 0;
            image.gameObject.AddComponent<PictureText>().Build(image);
            return 1;
        }
        void Build(Image source)
        {
            image=source;
            var back=new GameObject("Lily CN page",typeof(RectTransform));
            back.SetActive(false);
            back.layer=source.gameObject.layer;
            back.transform.SetParent(source.transform,false);
            page=(RectTransform)back.transform;
            var paper=back.AddComponent<Image>();
            paper.color=new Color32(255,252,255,255);
            paper.raycastTarget=false;
            var text=new GameObject("Text",typeof(RectTransform));
            text.layer=source.gameObject.layer;
            text.transform.SetParent(page,false);
            var box=(RectTransform)text.transform;
            box.anchorMin=Vector2.zero;
            box.anchorMax=Vector2.one;
            box.offsetMin=new Vector2(14,10);
            box.offsetMax=new Vector2(-14,-10);
            label=text.AddComponent<TextMeshProUGUI>();
            label.font=Runtime.Font;
            label.color=new Color32(38,34,40,255);
            label.alignment=TextAlignmentOptions.TopLeft;
            label.enableWordWrapping=true;
            label.raycastTarget=false;
            label.text=Runtime.Data.ui[Row].en;
        }
        void LateUpdate()
        {
            if(!page)return;
            bool show=Runtime.IsCN && Is(image.sprite);
            if(show)Place();
            if(page.gameObject.activeSelf!=show)page.gameObject.SetActive(show);
        }
        // Follow the drawn picture, which can be smaller than its box when the aspect is kept.
        void Place()
        {
            var r=image.rectTransform.rect;
            if(image.preserveAspect && r.height>0)
            {
                var pivot=image.rectTransform.pivot;
                float ratio=Width/Height;
                if(ratio>r.width/r.height){float h=r.width/ratio;r.y+=(r.height-h)*pivot.y;r.height=h;}
                else{float w=r.height*ratio;r.x+=(r.width-w)*pivot.x;r.width=w;}
            }
            float sx=r.width/Width,sy=r.height/Height;
            page.anchorMin=page.anchorMax=image.rectTransform.pivot;
            page.pivot=new Vector2(0,1);
            page.anchoredPosition=new Vector2(r.xMin+Left*sx,r.yMax-Top*sy);
            page.sizeDelta=new Vector2((Right-Left)*sx,(Bottom-Top)*sy);
            label.fontSize=17.5f*sy;
        }
    }
}
