using System;
using I2.Loc;
using UnityEngine;

namespace LilyCN
{
    // In-game language keys, available on every screen once the patch is ready.
    // F7 switches between Chinese and English and saves the choice, exactly like
    // the start-screen buttons. Holding F8 shows the other language until the key
    // is released; that view is never saved. The game itself reads F1 (console),
    // F9 and F10 (a developer profiler overlay in the main scene), so those stay free.
    // F-keys type no characters, so text fields and puzzle answers never see them.
    // F6 (Assist.Key) is read here too, unless an input method is composing: Japanese
    // input methods use F6 to convert the text being typed.
    public sealed class LanguageKeys : MonoBehaviour
    {
        public const KeyCode SwitchKey=KeyCode.F7, PeekKey=KeyCode.F8;
        static LanguageKeys host;
        static string peekBase;   // the saved language while a peek is showing
        static bool waitRelease;  // a saved change happened during the peek
        static bool quitting;
        public static bool Peeking => peekBase!=null;
        internal static Transform Host => host?host.transform:null;

        internal static void Ensure()
        {
            if(host)return;
            var go=new GameObject("Lily CN language keys");
            go.hideFlags=HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            host=go.AddComponent<LanguageKeys>();
        }
        void Update()
        {
            if(host!=this)return;
            // Runs every frame: no closure, so nothing is allocated.
            try
            {
                Step(Input.GetKeyDown(SwitchKey),Input.GetKey(PeekKey));
                if(Input.GetKeyDown(Assist.Key) && string.IsNullOrEmpty(Input.compositionString))Assist.Press();
            }
            catch(Exception e) { Runtime.Log.LogError("language keys: "+e); }
        }
        // Alt+Tab while F8 is down would otherwise leave the peek showing.
        void OnApplicationFocus(bool focused)
        {
            if(!focused)Runtime.Safe("language peek",End);
        }
        void OnApplicationQuit() => quitting=true;
        void OnDestroy()
        {
            if(host!=this)return;
            host=null;
            if(!quitting)Runtime.Safe("language peek",End);
        }

        // One frame of key state. Public so the QA probe can drive the same logic
        // that real key presses reach through Update.
        public static void Step(bool switchPressed,bool peekHeld)
        {
            if(!Runtime.Ready)return;
            if(peekHeld)
            {
                if(peekBase==null && !waitRelease)Begin();
            }
            else
            {
                waitRelease=false;
                End();
            }
            if(switchPressed)
            {
                if(Peeking)Runtime.Log.LogInfo("Language key: F7 ignored while F8 is held");
                else Runtime.Apply(Other(LocalizationManager.CurrentLanguage),true);
            }
        }
        static string Other(string language) => language==Plugin.English?Plugin.Chinese:Plugin.English;
        static void Begin()
        {
            peekBase=LocalizationManager.CurrentLanguage;
            Runtime.Apply(Other(peekBase),false);
        }
        static void End()
        {
            string back=peekBase;
            if(back==null)return;
            peekBase=null;
            if(LocalizationManager.CurrentLanguage!=back)Runtime.Apply(back,false);
            Runtime.Log.LogInfo("Language key: peek ended, back to "+back);
        }
        // A saved change (F7 is blocked during a peek, so this is a start-screen
        // button) becomes the new base. Keep it after release instead of undoing it.
        internal static void Saved()
        {
            if(peekBase==null)return;
            peekBase=null;
            waitRelease=true;
        }
    }
}
