using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Yarn.Markup;
using Yarn.Unity;
using Yarn.Unity.Example;

namespace LilyCN
{
    internal static class YarnBridge
    {
        const string Locale="zh-CN";
        internal static void Hook()
        {
            Runtime.Hooks.Patch(AccessTools.Method(typeof(TextLineProvider),"GetLocalizedLine"),
                prefix:new HarmonyMethod(typeof(YarnBridge),nameof(Prepare)),
                postfix:new HarmonyMethod(typeof(YarnBridge),nameof(Fallback)));
        }
        static string Key(YarnProject p)=>p.name.Replace(" ","");
        static bool Ensure(YarnProject project)
        {
            if(!project || !Runtime.Data.yarn.TryGetValue(Key(project),out var rows))return false;
            if(project.localizations.Any(l=>l && l.LocaleCode==Locale))return true;
            var zh=ScriptableObject.CreateInstance<Localization>();
            zh.name=project.name+" [Lily CN]";
            zh.LocaleCode=Locale;
            int n=0;
            foreach(var r in rows)
            {
                if(string.IsNullOrEmpty(r.Value)||!project.baseLocalization.ContainsLocalizedString(r.Key)) continue;
                zh.AddLocalizedString(r.Key,r.Value);n++;
            }
            project.localizations.Add(zh);
            Runtime.Log.LogInfo($"Yarn project={project.name} inserted={n}/{rows.Count}");
            return true;
        }
        internal static void Sync()
        {
            foreach(var p in Resources.FindObjectsOfTypeAll<YarnProject>())Ensure(p);
            int n=0;
            foreach(var p in Runtime.Components<TextLineProvider>())
            {
                if(!p.YarnProject || Runtime.Data.yarn.ContainsKey(Key(p.YarnProject)))
                {
                    p.textLanguageCode=Runtime.IsCN?Locale:"en-US";
                    n++;
                }
            }
            if(n>0)Runtime.Log.LogInfo($"Yarn providers={n} locale={(Runtime.IsCN?Locale:"en-US")}");
        }
        static void Prepare(TextLineProvider __instance)
        {
            if(!Runtime.Ready || !__instance.YarnProject)return;
            if(Ensure(__instance.YarnProject))__instance.textLanguageCode=Runtime.IsCN?Locale:"en-US";
        }
        static void Fallback(TextLineProvider __instance,LocalizedLine __result)
        {
            if(__result!=null && String.IsNullOrEmpty(__result.RawText) && __instance.YarnProject && __instance.textLanguageCode==Locale)
                __result.RawText=__instance.YarnProject.baseLocalization.GetLocalizedString(__result.TextID);
        }

        // Chat bubbles keep the text of the language they arrived in. Each one
        // stores its Yarn line ID (the game rebuilds saved history from it), so a
        // language change redraws live bubbles and pending reply options from that
        // ID. The stored ChatMessage, and with it the save's chat history, keeps
        // the text it was delivered with. A bubble is replaced only when its text
        // is exactly the live or the history form of its line in either language;
        // anything else (player answers, hints, edited text) is left alone.
        static readonly Type bubbleType=AccessTools.Inner(typeof(PhoneChatDialogueHelper),"ChatMessageData");
        static readonly FieldInfo bubbleMessage=bubbleType==null?null:AccessTools.Field(bubbleType,"message");
        internal static void Bubbles()
        {
            if(bubbleMessage==null)return;
            int changed=0,unknown=0,options=0;
            foreach(var h in Runtime.Components<PhoneChatDialogueHelper>())
            {
                var runner=h.runner;
                var project=runner?runner.yarnProject:null;
                if(!project || !Ensure(project))continue;
                if(h.bubbleParent)
                foreach(var c in h.bubbleParent.GetComponentsInChildren(bubbleType,true))
                {
                    var m=bubbleMessage.GetValue(c) as PhoneChatDialogueHelper.ChatMessage;
                    if(m==null || m.messageType!=PhoneChatDialogueHelper.MessageType.Dialogue || String.IsNullOrEmpty(m.lineID))continue;
                    var label=c.GetComponentInChildren<TextMeshProUGUI>(true);
                    if(!label)continue;
                    string[] en=Forms(runner,project,m.lineID,false),zh=Forms(runner,project,m.lineID,true);
                    if(en==null || zh==null){unknown++;continue;}
                    int form=Array.IndexOf(en,label.text);
                    if(form<0)form=Array.IndexOf(zh,label.text);
                    if(form<0){unknown++;continue;}
                    string next=(Runtime.IsCN?zh:en)[form];
                    if(label.text!=next){label.text=next;changed++;}
                }
                if(h.optionsContainer && h.optionsContainer.activeInHierarchy)
                foreach(var o in h.optionsContainer.GetComponentsInChildren<OptionView>())
                {
                    var opt=o.Option;
                    if(opt==null || String.IsNullOrEmpty(opt.TextID))continue;
                    var line=Line(runner,project,opt.TextID,Runtime.IsCN);
                    if(line==null)continue;
                    o.Option=new DialogueOption{DialogueOptionID=opt.DialogueOptionID,TextID=opt.TextID,Line=line,IsAvailable=opt.IsAvailable};
                    options++;
                }
            }
            if(changed+unknown+options>0)
                Runtime.Log.LogInfo($"Chat locale={(Runtime.IsCN?Locale:"en-US")} bubbles={changed} unmatched={unknown} options={options}");
        }
        // The same steps DialogueRunner uses for a delivered line, without substitutions
        // (no chat line has any).
        static LocalizedLine Line(DialogueRunner runner,YarnProject project,string id,bool cn)
        {
            string raw=project.baseLocalization.GetLocalizedString(id);
            if(cn)
            {
                var zh=project.localizations.FirstOrDefault(l=>l && l.LocaleCode==Locale)?.GetLocalizedString(id);
                if(!String.IsNullOrEmpty(zh))raw=zh;
            }
            if(String.IsNullOrEmpty(raw))return null;
            var line=new LocalizedLine{TextID=id,RawText=raw,Substitutions=Array.Empty<string>()};
            var dialogue=runner.Dialogue;
            string code=dialogue.LanguageCode;
            try
            {
                dialogue.LanguageCode=cn?Locale:"en-US";
                line.Text=dialogue.ParseMarkup(raw);
            }
            catch(MarkupParseException){line.Text=new MarkupParseResult{Text=raw,Attributes=new List<MarkupAttribute>()};}
            finally{if(code!=null)dialogue.LanguageCode=code;}
            return line;
        }
        // [0] as RunLine shows it (character name removed), [1] as the game rebuilds it
        // from saved history (markup text with only a leading Me:/Them: removed).
        static string[] Forms(DialogueRunner runner,YarnProject project,string id,bool cn)
        {
            var line=Line(runner,project,id,cn);
            if(line==null)return null;
            string history=line.Text.Text;
            if(history.StartsWith("Me:",StringComparison.Ordinal))history=history.Substring(3).TrimStart();
            else if(history.StartsWith("Them:",StringComparison.Ordinal))history=history.Substring(5).TrimStart();
            return new[]{line.TextWithoutCharacterName.Text,history};
        }
    }
}
