using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LilyCN
{
    // Puzzle clues are Chinese only by default. F6 turns on assist mode, which shows
    // the original English word beside each clue. Only the drawn text changes: label
    // text, saves and answer checks are the same in both modes, and typed answers are
    // accepted in Chinese and English either way.
    public static class Assist
    {
        public const KeyCode Key=KeyCode.F6;
        const string Pref="LilyCN Assist";
        public static bool On {get; private set;}
        internal static void Load() => On=PlayerPrefs.GetInt(Pref,0)==1;

        // The catalog maps each whole Chinese-only text to its bilingual wording.
        internal static string Text(string zh)
        {
            if(!On || string.IsNullOrEmpty(zh) || Runtime.Data.clues==null)return zh;
            return Runtime.Data.clues.TryGetValue(zh,out var both)?both:zh;
        }
        // Public so the QA probe can drive the same step that a real F6 press reaches.
        // The mode has nothing to change in English, or while F8 shows the original.
        public static bool Press()
        {
            if(!Runtime.Ready)return false;
            if(!Runtime.IsCN || LanguageKeys.Peeking)
            {
                Runtime.Log.LogInfo("Assist key: F6 ignored while English is shown");
                return false;
            }
            On=!On;
            PlayerPrefs.SetInt(Pref,On?1:0);
            PlayerPrefs.Save();
            Display.Refresh();
            AssistNotice.Show(On?"辅助模式已开启：线索旁显示英文原词":"辅助模式已关闭：线索只显示中文");
            Runtime.Log.LogInfo("Assist mode "+(On?"on":"off"));
            return true;
        }
    }

    // A short message at the top of the screen. Often no clue is visible when the key
    // is pressed, so the switch would otherwise give no sign that it worked.
    internal sealed class AssistNotice : MonoBehaviour
    {
        const float Hold=2.4f, Fade=.35f;
        static AssistNotice current;
        CanvasGroup group;
        TextMeshProUGUI label;
        float shownAt;

        internal static void Show(string message)
        {
            Runtime.Safe("assist notice",()=>
            {
                if(!current)current=Create();
                if(!current)return;
                current.label.text=message;
                current.shownAt=Time.unscaledTime;
                current.group.alpha=1;
                current.gameObject.SetActive(true);
            });
        }
        static AssistNotice Create()
        {
            var host=LanguageKeys.Host;
            if(!host || !Runtime.Font)return null;
            var root=new GameObject("Lily CN assist notice",typeof(RectTransform));
            root.SetActive(false);
            root.hideFlags=HideFlags.HideAndDontSave;
            root.transform.SetParent(host,false);
            var canvas=root.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=short.MaxValue;
            var scaler=root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.matchWidthOrHeight=1;
            var notice=root.AddComponent<AssistNotice>();
            notice.group=root.AddComponent<CanvasGroup>();
            // Never takes a click or keyboard focus from the game.
            notice.group.interactable=notice.group.blocksRaycasts=false;

            var panel=new GameObject("Panel",typeof(RectTransform));
            panel.hideFlags=HideFlags.HideAndDontSave;
            panel.transform.SetParent(root.transform,false);
            var box=(RectTransform)panel.transform;
            box.anchorMin=box.anchorMax=box.pivot=new Vector2(.5f,1);
            box.anchoredPosition=new Vector2(0,-36);
            var back=panel.AddComponent<Image>();
            back.color=new Color32(58,28,74,235);
            back.raycastTarget=false;
            var layout=panel.AddComponent<HorizontalLayoutGroup>();
            layout.padding=new RectOffset(34,34,14,16);
            var fit=panel.AddComponent<ContentSizeFitter>();
            fit.horizontalFit=fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;

            var text=new GameObject("Message",typeof(RectTransform));
            text.hideFlags=HideFlags.HideAndDontSave;
            text.transform.SetParent(panel.transform,false);
            notice.label=text.AddComponent<TextMeshProUGUI>();
            notice.label.font=Runtime.Font;
            notice.label.fontSize=30;
            notice.label.color=new Color32(255,236,250,255);
            notice.label.enableWordWrapping=false;
            notice.label.alignment=TextAlignmentOptions.Center;
            notice.label.raycastTarget=false;
            return notice;
        }
        void Update()
        {
            float age=Time.unscaledTime-shownAt;
            if(age>=Hold+Fade)gameObject.SetActive(false);
            else group.alpha=age<=Hold?1:1-(age-Hold)/Fade;
        }
    }
}
