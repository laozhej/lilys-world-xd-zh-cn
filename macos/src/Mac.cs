using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace LilyCN
{
    internal static class Mac
    {
        const string Build = "27263652";
        static readonly Dictionary<string,string> Hashes = new Dictionary<string,string>
        {
            { "Managed/Assembly-CSharp.dll", "a0d6049c5e456435df8ae3cfe2ccc9a924868675cbefa4ba41e61690a841b957" },
            { "resources.assets", "d6e54151bf0f170ebe5d603f038367d06a1ff7f33b6ab460e593f28bb4097ec6" },
            { "sharedassets2.assets", "ff229513d72f0114ec690eb42a9eda23ce6e701c16f7a7b1fa980d4758de7978" },
            { "level1", "5adcd41790d2ce91a40cc0489a983b2b4eb17380fb4575beee7d3b4ff7d6066e" },
            { "level2", "29438ab1a46cb345091bd42466fafdfc705494b70a54e336a9bce3d15d7b339c" },
            { "level3", "8ce162f7e460ef06ee4f999ad16eed856075dbf53a4f2a93c0b0235749147198" },
            { "level4", "1c890b24c52cefd0b3a6ea1fb524332449c912df9786697ea76ab2290b76474e" },
            { "level5", "fcf691af3e14be92ca2ebd19c0be8bdeef9274f6e09b1fb47bbf957f6ebbedac" },
        };
        internal static bool Verify(ManualLogSource log)
        {
            if (Application.platform!=RuntimePlatform.OSXPlayer ||
                Application.identifier!="com.SonderingEmily.lily-s-world-XD" ||
                Application.version!="2.0")
            {
                log.LogError("Unsupported game or platform. Lily CN disabled.");
                return false;
            }
            // In this player Application.dataPath ends in .app/Contents.
            var data=Path.Combine(Application.dataPath,"Resources","Data");
            var timer=System.Diagnostics.Stopwatch.StartNew();
            foreach(var pair in Hashes)
            {
                var file=Path.Combine(data,pair.Key);
                string actual="";
                if(File.Exists(file))
                    using(var f=File.OpenRead(file))
                    using(var sha=SHA256.Create())
                        actual=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
                if(!string.Equals(pair.Value,actual,StringComparison.OrdinalIgnoreCase))
                {
                    log.LogError("Game version mismatch: "+pair.Key+". Lily CN disabled before patching.");
                    return false;
                }
            }
            log.LogInfo($"Mac build {Build} verified {Hashes.Count}/8 in {timer.ElapsedMilliseconds} ms");
            return true;
        }
        internal static void Hook()
        {
            var d=Runtime.Data;
            if(d.macBuild!=Build || d.macNotepad?.Count!=5 || d.i2.Count!=352 ||
                d.yarn.Count!=4 || d.yarn.Values.Sum(p=>p.Count)!=739 ||
                d.subs.Values.Sum(p=>p.Length)!=402)
                throw new InvalidDataException("Missing or incompatible Lily CN macOS catalog.");
            // This private helper is called by Localize before the original name substitution.
            // Leave TextEdit, permissions, timing, and all system calls entirely to the game.
            Runtime.Hooks.Patch(AccessTools.Method(typeof(NotepadTyper),"ApplyParams",new[]{typeof(string)}),
                prefix:new HarmonyMethod(typeof(Mac),nameof(TranslateMessage)));
        }
        static void TranslateMessage(ref string __0)
        {
            if(Runtime.IsCN && !string.IsNullOrEmpty(__0) &&
               Runtime.Data.macNotepad.TryGetValue(Runtime.Hash(__0),out var localized) &&
               !string.IsNullOrEmpty(localized)) __0=localized;
        }
    }
}
