using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Yarn.Unity;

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
    }
}
