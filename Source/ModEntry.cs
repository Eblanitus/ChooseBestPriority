using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ChooseBestPriority;

public sealed class ChooseBestPriorityMod : Mod
{
    public const string HarmonyId = "krote.choosebestpriority";

    public static ChooseBestPrioritySettings Settings { get; private set; } = null!;

    public ChooseBestPriorityMod(ModContentPack content)
        : base(content)
    {
        Settings = GetSettings<ChooseBestPrioritySettings>();

        var harmony = new Harmony(HarmonyId);
        var ok = 0;
        var failed = 0;
        foreach (var type in AccessTools.GetTypesFromAssembly(Assembly.GetExecutingAssembly()))
        {
            try
            {
                var patched = harmony.CreateClassProcessor(type).Patch();
                if (patched != null && patched.Count > 0) ok++;
            }
            catch (Exception ex)
            {
                failed++;
                Log.Error($"[ChooseBestPriority] Harmony patch failed for {type.FullName}: {ex}");
            }
        }

        Log.Message($"[ChooseBestPriority] Harmony patches applied (ok={ok}, failed={failed})");
    }

    public override string SettingsCategory() => "Choose Best Priority";

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Settings.EnsureDefaultRolePresets();

        var listing = new Listing_Standard();
        listing.Begin(inRect);

        listing.CheckboxLabeled(
            "CBP_Settings_DefaultAdvancedMode".Translate(),
            ref Settings.DefaultAdvancedMode,
            "CBP_Settings_DefaultAdvancedModeTip".Translate());

        listing.GapLine(12f);

        listing.Label("CBP_Settings_SavedRolePresets".Translate(Settings.RolePresets.Count));
        listing.Gap(4f);

        if (Settings.RolePresets.Count == 0)
        {
            listing.Label("CBP_Settings_NoSavedPresets".Translate());
        }
        else
        {
            var shown = Math.Min(Settings.RolePresets.Count, 12);
            for (var i = 0; i < shown; i++)
            {
                listing.Label("  • " + Settings.RolePresets[i].Name);
            }
            if (Settings.RolePresets.Count > shown)
            {
                listing.Label("CBP_Settings_AndMore".Translate(Settings.RolePresets.Count - shown));
            }
        }

        listing.Gap(10f);
        if (listing.ButtonText("CBP_Settings_RestoreDefaultPresets".Translate()))
        {
            Settings.RestoreBuiltInRolePresets();
            Settings.Write();
        }

        listing.End();
    }
}
