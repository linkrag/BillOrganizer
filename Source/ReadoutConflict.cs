using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BillOrganizer
{
    /// <summary>
    /// Finds out whether another mod already replaces the resource readout on the left (e.g. Resource Readout+), so our list can
    /// step aside instead of drawing on top of it. Generic: any foreign prefix or transpiler on ResourceReadout.ResourceReadoutOnGUI
    /// counts (postfixes only draw next to it). Checked once, lazily, after every mod has applied its patches.
    /// </summary>
    public static class ReadoutConflict
    {
        const string OwnId = "linkrag.billorganizer";
        static bool checkedOnce;
        static string owner;

        /// <summary>Name of the mod that replaces the readout, or null.</summary>
        public static string Owner
        {
            get
            {
                if (!checkedOnce) Check();
                return owner;
            }
        }

        public static bool Detected => Owner != null;

        static void Check()
        {
            checkedOnce = true;
            try
            {
                MethodInfo onGui = AccessTools.Method(typeof(ResourceReadout), nameof(ResourceReadout.ResourceReadoutOnGUI));
                Patches info = onGui == null ? null : Harmony.GetPatchInfo(onGui);
                if (info == null) return;
                var names = new List<string>();
                foreach (Patch p in Foreign(info))
                {
                    string name = ModName(p);
                    if (!names.Contains(name)) names.Add(name);
                }
                if (names.Count > 0) owner = string.Join(", ", names);
                if (Prefs.DevMode)
                    Log.Message("[BillOrganizer] Resource readout replaced by another mod: " + (owner ?? "none") + ".");
            }
            catch (Exception e)
            {
                owner = null;
                Log.Warning("[BillOrganizer] Could not check other mods on the resource readout: " + e.Message);
            }
        }

        static IEnumerable<Patch> Foreign(Patches info)
        {
            foreach (Patch p in info.Prefixes) if (p.owner != OwnId) yield return p;
            foreach (Patch p in info.Transpilers) if (p.owner != OwnId) yield return p;
        }

        static string ModName(Patch p)
        {
            Assembly asm = p.PatchMethod?.DeclaringType?.Assembly;
            if (asm != null)
                foreach (ModContentPack m in LoadedModManager.RunningModsListForReading)
                    if (m.assemblies.loadedAssemblies.Contains(asm)) return m.Name;
            return p.owner;
        }
    }
}
