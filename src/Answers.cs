using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Yarn.Unity;

namespace LilyCN
{
    internal sealed class AnswerRow
    {
        public string scope {get;set;}
        public string en {get;set;}
        public string[] zh {get;set;}
    }
    // Typed puzzle answers. Every original English answer keeps working; the
    // checks only additionally accept the Chinese words listed in answers.csv,
    // full-width letters and digits, Chinese punctuation and Chinese dates.
    internal static class Answers
    {
        static readonly Dictionary<string,List<string>> chat=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string,List<string>> strip=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string,List<string>> login=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);
        static readonly List<string> help=new List<string>();
        static readonly Regex day=new Regex(@"(?<y>\d{4})\s*[年./\-\s]\s*(?<m>\d{1,2})\s*[月./\-\s]\s*(?<d>\d{1,2})\s*[日号]?|^\s*(?<y>(?:19|20)\d\d)(?<m>0[1-9]|1[0-2])(?<d>0[1-9]|[12]\d|3[01])\s*$",RegexOptions.CultureInvariant);
        // SecLink also takes the day without its year, as 0325.
        static readonly Regex shortDay=new Regex(@"^\s*(?<m>\d{1,2})\s*月\s*(?<d>\d{1,2})\s*[日号]?\s*$",RegexOptions.CultureInvariant);
        static System.Reflection.FieldInfo keywords,lastAnswer;
        static bool warned;
        static void Fail(string where,Exception e)
        {
            if(warned)return;
            warned=true;
            Runtime.Log.LogWarning("Answer check "+where+" kept the game's result: "+e);
        }

        internal static void Hook()
        {
            if(Runtime.Data.answers==null || Runtime.Data.answers.Length==0)return;
            foreach(var r in Runtime.Data.answers)
            {
                if(r==null || string.IsNullOrEmpty(r.en) || r.zh==null)continue;
                var aliases=r.zh.Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>x.Trim()).ToList();
                if(r.scope=="help"){help.AddRange(aliases);continue;}
                var table=r.scope=="chat"?chat:r.scope=="strip"?strip:r.scope=="login"?login:null;
                if(table==null)continue;
                if(!table.TryGetValue(r.en.Trim(),out var list))table.Add(r.en.Trim(),list=new List<string>());
                list.AddRange(aliases);
            }
            var phone=typeof(Yarn.Unity.Example.PhoneChatDialogueHelper);
            keywords=AccessTools.Field(phone,"correctKeywords");
            lastAnswer=AccessTools.Field(phone,"lastPlayerAnswer");
            Patch(phone,"ContainsAsWholeWord",prefix:nameof(WholeWord));
            Patch(phone,"SetCorrectAnswers",postfix:nameof(Correct));
            Patch(phone,"StripForCorrectAnswers",postfix:nameof(Strip));
            Patch(phone,"TrySubmitAnswer",prefix:nameof(Help));
            Patch(typeof(UniversalLogin),"MatchesUsername",postfix:nameof(Username));
            Patch(typeof(UniversalLogin),"MatchesPassword",postfix:nameof(Password));
            Patch(typeof(UniversalLogin),"AnswerFieldMatches",postfix:nameof(Field));
            Patch(typeof(ForgotPasswordRadiant),"HasMatch",postfix:nameof(Recovery));
            Patch(typeof(StartScreen),"PlayGame",prefix:nameof(Start));
            Patch(typeof(WhereDidYouFind),"CheckAnswer",postfix:nameof(Laptop));
            Runtime.Log.LogInfo($"Answers chat={chat.Count} strip={strip.Count} login={login.Count} help={help.Count}");
        }
        static void Patch(Type type,string method,string prefix=null,string postfix=null)
        {
            var m=AccessTools.Method(type,method);
            if(m==null){Runtime.Log.LogWarning("Answer check not found: "+type.Name+"."+method);return;}
            Runtime.Hooks.Patch(m,prefix:prefix==null?null:new HarmonyMethod(typeof(Answers),prefix),
                postfix:postfix==null?null:new HarmonyMethod(typeof(Answers),postfix));
        }

        internal static bool Cjk(char c)=>
            c>='\u2e80' && c<='\u9fff' || c>='\uf900' && c<='\ufaff' || c>='\uac00' && c<='\ud7af';
        // One character in, one character out, so indexes stay comparable.
        internal static string Fold(string s)
        {
            if(string.IsNullOrEmpty(s))return s??"";
            var b=new StringBuilder(s.Length);
            foreach(char c in s)
            {
                if(c>='\uff01' && c<='\uff5e')b.Append((char)(c-0xfee0));
                else if(c=='\u3000')b.Append(' ');
                else if(c=='\u3002'||c=='\uff0e')b.Append('.');
                else if(c=='\u3001')b.Append(',');
                else if(c=='\u2018'||c=='\u2019')b.Append('\'');
                else if(c=='\u201c'||c=='\u201d')b.Append('"');
                else b.Append(c);
            }
            return b.ToString();
        }
        // Letters and digits only, lower case, so "E.Tan", "e tan" and "ＥＴＡＮ" compare equal.
        internal static string Compact(string s)
        {
            var b=new StringBuilder();
            foreach(char c in Fold(s??"").ToLowerInvariant())if(char.IsLetterOrDigit(c))b.Append(c);
            return b.ToString();
        }
        static bool Word(char c)=>(char.IsLetterOrDigit(c) || c=='_') && !Cjk(c);
        // The game's rule with Chinese characters treated as word boundaries.
        // Pure ASCII input gives exactly the original result.
        internal static bool Contains(string haystack,string keyword)
        {
            if(string.IsNullOrEmpty(haystack) || string.IsNullOrEmpty(keyword) || keyword.Length>haystack.Length)return false;
            string h=Fold(haystack),k=Fold(keyword);
            bool cjk=k.Any(Cjk);
            int from=0;
            while(from<=h.Length-k.Length)
            {
                int at=h.IndexOf(k,from,StringComparison.OrdinalIgnoreCase);
                if(at<0)return false;
                if(cjk)return true;
                int end=at+k.Length;
                if((at==0 || !Word(h[at-1])) && (end==h.Length || !Word(h[end])))return true;
                from=at+1;
            }
            return false;
        }
        static bool WholeWord(string haystack,string keyword,ref bool __result)
        {
            try{__result=Contains(haystack,keyword);return false;}
            catch(Exception e){Fail("word",e);return true;}
        }
        static void Correct(Yarn.Unity.Example.PhoneChatDialogueHelper __instance,string keywordsCSV)
        {
            try
            {
                var list=keywords?.GetValue(__instance) as List<string>;
                if(list==null || keywordsCSV==null)return;
                foreach(var key in keywordsCSV.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries))
                    if(chat.TryGetValue(key.Trim(),out var aliases))
                        foreach(var a in aliases)if(!list.Contains(a))list.Add(a);
            }
            catch(Exception e){Fail("keywords",e);}
        }
        // The script compares $stripCorrectAnswer with the original English
        // spellings, so a Chinese word reports the listed English entry.
        static void Strip(Yarn.Unity.Example.PhoneChatDialogueHelper __instance,string substringsCSV)
        {
            try
            {
                var storage=__instance.variableStorage;
                if(storage==null || substringsCSV==null)return;
                if(storage.TryGetValue("$stripCorrectAnswerCount",out float count) && count>0)return;
                string answer=lastAnswer?.GetValue(__instance) as string;
                if(string.IsNullOrEmpty(answer))return;
                var found=new List<string>();
                foreach(var raw in substringsCSV.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries))
                {
                    string item=raw.Trim();
                    if(item.Length==0 || found.Contains(item) || !strip.TryGetValue(item,out var aliases))continue;
                    if(aliases.Any(a=>Contains(answer,a)))found.Add(item);
                }
                if(found.Count==0)return;
                // The script tests for exactly one of its words, so "数字密码" must not
                // report "number, code". The game lists the preferred word first.
                storage.SetValue("$stripCorrectAnswer",found[0]);
                storage.SetValue("$stripCorrectAnswerCount",1f);
            }
            catch(Exception e){Fail("strip",e);}
        }
        static void Help(Yarn.Unity.Example.PhoneChatDialogueHelper __instance)
        {
            try
            {
                var field=__instance.inputField;
                if(!field || string.IsNullOrEmpty(field.text))return;
                string typed=Compact(field.text);
                if(typed=="help" || help.Any(a=>Compact(a)==typed))field.text="help";
            }
            catch(Exception e){Fail("help",e);}
        }
        static IEnumerable<string> Variants(string entered)
        {
            yield return entered;
            var m=day.Match(Fold(entered??""));
            if(!m.Success)
            {
                m=shortDay.Match(Fold(entered??""));
                if(m.Success)yield return m.Groups["m"].Value.PadLeft(2,'0')+m.Groups["d"].Value.PadLeft(2,'0');
                yield break;
            }
            string y=m.Groups["y"].Value,mo=m.Groups["m"].Value,d=m.Groups["d"].Value;
            yield return mo+"/"+d+"/"+y;
            yield return int.Parse(mo)+"/"+int.Parse(d)+"/"+y;
        }
        internal static bool Loose(string entered,IEnumerable<string> expected)
        {
            if(string.IsNullOrWhiteSpace(entered) || expected==null)return false;
            var forms=Variants(entered).Select(Compact).Where(x=>x.Length>0).ToArray();
            foreach(var e in expected)
            {
                if(string.IsNullOrWhiteSpace(e))continue;
                string c=Compact(e);
                if(forms.Contains(c))return true;
                if(login.TryGetValue(e.Trim(),out var aliases) && aliases.Any(a=>forms.Contains(Compact(a))))return true;
            }
            return false;
        }
        static bool Inside(string compactTyped,string alias)
        {
            string a=Compact(alias);
            return a.Length>0 && compactTyped.Contains(a);
        }
        static List<string> Expected(bool many,string one,List<string> list)=>
            many && list!=null && list.Count>0?list:new List<string>{one};
        static void Username(ref bool __result,string enteredUsername,bool usesMultipleUsernames,string expectedUsername,List<string> expectedUsernames)
        {
            try
            {
                if(!__result && !string.IsNullOrEmpty(enteredUsername))
                    __result=Loose(enteredUsername,Expected(usesMultipleUsernames,expectedUsername,expectedUsernames));
            }
            catch(Exception e){Fail("username",e);}
        }
        static void Password(ref bool __result,string enteredPassword,bool usesMultiplePasswords,string expectedPassword,List<string> expectedPasswords)
        {
            try
            {
                if(!__result && !string.IsNullOrEmpty(enteredPassword))
                    __result=Loose(enteredPassword,Expected(usesMultiplePasswords,expectedPassword,expectedPasswords));
            }
            catch(Exception e){Fail("password",e);}
        }
        // Lily's quiz accepts any answer containing an accepted phrase. These animals
        // contain the word for cat but are not one.
        static readonly string[] notCats={"熊猫","猫头鹰"};
        static void Field(ref bool __result,string input,List<string> accepted)
        {
            if(__result || string.IsNullOrWhiteSpace(input) || accepted==null)return;
            try
            {
                string typed=Compact(input);
                foreach(var other in notCats)typed=typed.Replace(other,"");
                foreach(var a in accepted)
                {
                    if(string.IsNullOrWhiteSpace(a))continue;
                    string c=Compact(a);
                    if(c.Length>0 && typed.Contains(c)){__result=true;return;}
                    if(login.TryGetValue(a.Trim(),out var aliases) && aliases.Any(x=>Inside(typed,x))){__result=true;return;}
                }
            }
            catch(Exception e){Fail("quiz",e);}
        }
        static void Recovery(ref bool __result,string[] accepted,string normalizedUser)
        {
            try{if(!__result && accepted!=null)__result=Loose(normalizedUser,accepted);}
            catch(Exception e){Fail("recovery",e);}
        }
        static void Start(StartScreen __instance)
        {
            try
            {
                var field=__instance.passwordAnswer;
                string expected=__instance.rightPassword;
                if(!__instance.requiresPassword || !field || string.IsNullOrEmpty(expected) ||
                   string.Equals(field.text,expected,StringComparison.OrdinalIgnoreCase))return;
                if(Loose(field.text,new[]{expected}))field.SetTextWithoutNotify(expected);
            }
            catch(Exception e){Fail("start",e);}
        }
        static void Laptop(WhereDidYouFind __instance)
        {
            try
            {
                var field=__instance.inputField;
                if(!field || string.IsNullOrEmpty(field.text) || __instance.incorrectObject==null || !__instance.incorrectObject.activeSelf)return;
                string typed=Compact(field.text);
                bool ok=new[]{"trash","rubbish","dumpster","garbage"}.Any(k=>typed.Contains(k) ||
                    login.TryGetValue(k,out var aliases) && aliases.Any(a=>Inside(typed,a)));
                if(!ok)return;
                if(__instance.correctObject!=null)__instance.correctObject.SetActive(true);
                __instance.incorrectObject.SetActive(false);
            }
            catch(Exception e){Fail("laptop",e);}
        }
    }
}
