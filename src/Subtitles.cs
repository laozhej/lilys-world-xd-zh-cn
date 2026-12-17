using System;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LilyCN
{
    internal sealed class Caption
    {
        public int id {get;set;}
        public float start {get;set;}
        public float end {get;set;}
        public string source {get;set;}
        public string zh {get;set;}
    }

    internal static class Subtitles
    {
        static readonly Type[] players={typeof(AudioPlayer),typeof(MeditationPlayer),typeof(VoiceNotePlayer),
            typeof(VoicePlay),typeof(VoicePlayerThree),typeof(VoicePlayIris)};
        internal static void Hook()
        {
            foreach(var t in players)
                Runtime.Hooks.Patch(AccessTools.Method(t,t==typeof(VoiceNotePlayer)?"Awake":"Start"),
                    postfix:new HarmonyMethod(typeof(Subtitles),nameof(Built)));
            Runtime.Hooks.Patch(AccessTools.Method(typeof(VoicePlayIris),"Start"),
                    transpiler:new HarmonyMethod(typeof(Subtitles),nameof(OneIrisTrack)));
            Runtime.Hooks.Patch(AccessTools.Method(typeof(VoicePlayIris),"UpdateSubtitles"),
                    prefix:new HarmonyMethod(typeof(Subtitles),nameof(CanRender)));
            Runtime.Hooks.Patch(AccessTools.Method(typeof(VideoSubtitles),"Awake"),
                    postfix:new HarmonyMethod(typeof(Subtitles),nameof(Serialized)));
            Runtime.Hooks.Patch(AccessTools.Method(typeof(PhoneDialer),"Start"),
                    postfix:new HarmonyMethod(typeof(Subtitles),nameof(Serialized)));
        }
        // The shipped apology player has one clip. Replace ONLY the attempted
        // empty subtitle registration for songs[1] with a bounds-checked call.
        static IEnumerable<CodeInstruction> OneIrisTrack(IEnumerable<CodeInstruction> input)
        {
            var code=input.ToList();
            var songs=typeof(VoicePlayIris).GetField("songs");
            var dict=typeof(VoicePlayIris).GetField("subtitleDictionary");
            for(int i=0;i+8<code.Count;i++)
            {
                if(code[i].opcode!=OpCodes.Ldarg_0 || !code[i+1].LoadsField(dict) ||
                    code[i+2].opcode!=OpCodes.Ldarg_0 || !code[i+3].LoadsField(songs) ||
                    code[i+4].opcode!=OpCodes.Ldc_I4_1 || code[i+5].opcode!=OpCodes.Ldelem_Ref ||
                    code[i+6].opcode!=OpCodes.Ldc_I4_0 || code[i+7].opcode!=OpCodes.Newarr ||
                    !Equals(code[i+7].operand,typeof(SubtitleEntriesIris)) ||
                    (code[i+8].operand as MethodInfo)?.Name!="set_Item")continue;
                for(int j=i+1;j<i+8;j++){code[j].opcode=OpCodes.Nop;code[j].operand=null;}
                code[i+8].opcode=OpCodes.Call;
                code[i+8].operand=AccessTools.Method(typeof(Subtitles),nameof(SecondTrack));
                break;
            }
            return code;
        }
        static void SecondTrack(VoicePlayIris player)
        {
            if(player.songs.Length>1 && player.songs[1])player.subtitleDictionary[player.songs[1]]=Array.Empty<SubtitleEntriesIris>();
        }
        static bool CanRender(VoicePlayIris __instance) => __instance.subtitleText!=null;
        static void Built(Component __instance)
        {
            if(Runtime.Ready) Runtime.Safe("code subtitles",()=>FillCode(__instance));
        }
        static void Serialized(Component __instance)
        {
            if(Runtime.Ready)Runtime.Safe("scene subtitles",()=>FillSerialized(__instance));
        }
        static bool SetFont(Component obj)
        {
            var type=obj.GetType();
            var cn=AccessTools.Field(type,"chineseFont");
            bool wasMissing=!(cn.GetValue(obj) as TMP_FontAsset);
            if(Runtime.Font) cn.SetValue(obj,Runtime.Font);
            var en=AccessTools.Field(type,"englishFont");
            if(!(en.GetValue(obj) as TMP_FontAsset))
            {
                var display=AccessTools.Field(type,"subtitleText")?.GetValue(obj) as TMP_Text;
                if(display)en.SetValue(obj,display.font);
            }
            return wasMissing;
        }
        internal static void Scan(Scene scene)
        {
            int video=0,phone=0,fixedFonts=0;
            foreach(var t in players.Concat(new[]{typeof(VideoSubtitles),typeof(PhoneDialer),typeof(Calculator)}))
            foreach(var b in Resources.FindObjectsOfTypeAll(t).OfType<Component>().Where(x=>x && x.gameObject.scene==scene))
            {
                if(SetFont(b))fixedFonts++;
                if(b is VideoSubtitles)video+=FillSerialized(b);
                else if(b is PhoneDialer)phone+=FillSerialized(b);
                else if(b is VoiceNotePlayer vp && vp.subtitlesSet1?.Length>0) FillCode(vp);
            }
            if(video+phone>0)Runtime.Log.LogInfo($"Subtitles scene={scene.buildIndex} video={video} voicemail={phone} null-fonts-filled={fixedFonts}");
        }
        static int FillSerialized(Component obj)
        {
            SetFont(obj);
            Array entries;
            string prefix;
            if(obj is VideoSubtitles v){entries=v.subtitles;prefix="video";}
            else {entries=((PhoneDialer)obj).voicemailSubtitles;prefix="phone";}
            if(entries==null||entries.Length==0)return 0;
            prefix+="/level"+obj.gameObject.scene.buildIndex+"/";
            // Unity does not expose serialized path IDs here. Resolve the object
            // by scene and its complete timed sequence before writing any row.
            var target=new LineFields(entries.GetType().GetElementType());
            var candidates=Runtime.Data.subs.Where(k=>k.Key.StartsWith(prefix,StringComparison.Ordinal)
                && k.Value.Length==entries.Length).ToList();
            for(int i=0;i<entries.Length && candidates.Count>0;i++)
            {
                var x=entries.GetValue(i);
                string sig=target.Signature(x);
                candidates.RemoveAll(k=>!target.Matches(x,k.Value[i],sig) || k.Value[i].id!=i);
            }
            if(candidates.Count!=1)
            {
                Runtime.Log.LogWarning("No unique captions for "+prefix+obj.name+" length="+entries.Length);
                return 0;
            }
            var captions=candidates[0].Value;
            for(int i=0;i<entries.Length;i++)target.Set(entries.GetValue(i),captions[i]);
            return captions.Length;
        }
        static void FillCode(Component obj)
        {
            SetFont(obj);
            Type type=obj.GetType();
            if(!Runtime.Data.subs.TryGetValue(type.Name,out var rows))return;
            var arrays=new List<Array>();
            if(obj is VoiceNotePlayer p)arrays.AddRange(new Array[]{p.subtitlesSet1,p.subtitlesSet3,p.subtitlesSet2});
            else
            {
                var dict=AccessTools.Field(type,"subtitleDictionary").GetValue(obj) as IDictionary;
                if(dict!=null)foreach(Array a in dict.Values)arrays.Add(a);
            }
            int n=0, total=0;
            foreach(var a in arrays)
            {
                if(a==null || a.Length==0)continue;
                var fields=new LineFields(a.GetType().GetElementType());
                foreach(object x in a)
                {
                    total++;
                    string sig=fields.Signature(x);
                    var r=rows.FirstOrDefault(line=>fields.Matches(x,line,sig));
                    if(r!=null){fields.Set(x,r);n++;}
                }
            }
            if(total>0) Runtime.Log.LogInfo($"Subtitles {type.Name} filled={n}/{total}");
        }
        sealed class LineFields
        {
            readonly FieldInfo start,end,original,translation;
            public LineFields(Type t)
            {
                start=t.GetField("startTime");end=t.GetField("endTime");
                original=t.GetField("englishText")??t.GetField("text");
                translation=t.GetField("chineseText");
            }
            public string Signature(object o)=>Runtime.Hash((string)original.GetValue(o));
            public bool Matches(object x,Caption c,string signature)=>c.source==signature &&
                Math.Abs((float)start.GetValue(x)-c.start)<.001f && Math.Abs((float)end.GetValue(x)-c.end)<.001f;
            public void Set(object x,Caption c)
            {
                if(!String.IsNullOrEmpty(c.zh))translation.SetValue(x,c.zh);
            }
        }
    }
}
