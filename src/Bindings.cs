using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Yarn.Unity;

namespace LilyCN
{
    // v2.0 contains empty references in two audio panels. The unmodified
    // Start methods dereference them while wiring the localized controls.
    internal static class Bindings
    {
        internal static void Hook()
        {
            Before(typeof(ButtonManager),"Start",nameof(SongButtons));
            Before(typeof(QuizManager),"Awake",nameof(DecorativePage));
            Before(typeof(VolumeControl),"Start",nameof(VolumeStart));
            Before(typeof(VolumeControl),"OnApplicationQuit",nameof(VolumeQuit));
            var cmd=AccessTools.Method(typeof(Actions),"AddCommandHandler",new[]{typeof(string),typeof(Delegate)});
            Runtime.Hooks.Patch(cmd,prefix:new HarmonyMethod(typeof(Bindings),nameof(Register)));
        }
        static void Before(Type t,string method,string fn)=>
            Runtime.Hooks.Patch(AccessTools.Method(t,method),prefix:new HarmonyMethod(typeof(Bindings),fn));
        static bool Register(Actions __instance,string commandName)
        {
            if(commandName!="wait" && commandName!="showTypingIndicator" && commandName!="hideTypingIndicator")return true;
            if(!__instance.Commands.Any(c=>c.Name==commandName))return true;
            // First registration wins, exactly as in the original dispatcher.
            Runtime.Log.LogInfo("Keeping existing Yarn handler: "+commandName);
            return false;
        }
        static bool DecorativePage(QuizManager __instance)
        {
            // v2.0 has two empty legacy quiz scripts on a decorative website.
            // Never touch the actual quiz or any instance with a bound field.
            var q=__instance;
            if(q.startPanel || q.quizPanel || q.endingPanelsContainer || q.questionText || q.yesButton ||
               q.noButton || q.maybeButton || q.nextButton || q.quizStateConditional ||
               (q.name!="Horoscopes" && q.name!="Home") || !q.transform.parent ||
               q.transform.parent.name.Replace("(Clone)","")!="AmIUgly") return true;
            Runtime.Log.LogInfo("Ignoring unbound QuizManager on AmIUgly/"+q.name);
            q.enabled=false;
            return false;
        }
        static void SongButtons(ButtonManager __instance)
        {
            var buttons=__instance.songButtons;
            if(buttons!=null && buttons.Any(b=>!b))
            {
                __instance.songButtons=buttons.Where(b=>b).ToArray();
                Runtime.Log.LogInfo("Skipped unassigned track buttons: "+(buttons.Length-__instance.songButtons.Length));
            }
        }
        static AudioSource[] Valid(AudioSource[] items)=>
            items==null?Array.Empty<AudioSource>():items.Any(x=>!x)?items.Where(x=>x).ToArray():items;
        static void Filter(VolumeControl v)
        {
            v.ambientAudioSources=Valid(v.ambientAudioSources);
            v.soundEffectAudioSources=Valid(v.soundEffectAudioSources);
            v.musicAudioSources=Valid(v.musicAudioSources);
        }
        static bool VolumeQuit(VolumeControl __instance)
        {
            if(!__instance.enabled && !__instance.ambientSlider && !__instance.soundSlider && !__instance.musicSlider)return false;
            Filter(__instance);
            return true;
        }
        static bool VolumeStart(VolumeControl __instance)
        {
            var v=__instance;
            Filter(v);
            if(v.ambientSlider && v.soundSlider && v.musicSlider)return true;
            Runtime.Log.LogInfo("Audio settings: binding only assigned sliders");
            AccessTools.Method(typeof(VolumeControl),"LoadVolumeSettings").Invoke(v,null);
            Bind(v,v.ambientSlider,v.ambientAudioSources,"SetAmbientVolume");
            Bind(v,v.soundSlider,v.soundEffectAudioSources,"SetSoundEffectVolume");
            Bind(v,v.musicSlider,v.musicAudioSources,"SetMusicVolume");
            return false;
        }
        static void Bind(VolumeControl v,Slider slider,AudioSource[] items,string setter)
        {
            if(!slider)return;
            if(items.Length>0)slider.value=items[0].volume;
            var handler=(UnityAction<float>)Delegate.CreateDelegate(typeof(UnityAction<float>),v,AccessTools.Method(v.GetType(),setter));
            slider.onValueChanged.AddListener(handler);
        }
    }
}
