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
        Settings.EnsureDefaultRolePresets();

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
            "Включать продвинутый режим по умолчанию для новых колоний",
            ref Settings.DefaultAdvancedMode,
            "Если включено, в новых играх сразу активен режим CBP вместо ванильной таблицы 1–4.");

        listing.GapLine(12f);

        listing.Label($"Сохранённые пресеты ролей ({Settings.RolePresets.Count}):");
        listing.Gap(4f);

        if (Settings.RolePresets.Count == 0)
        {
            listing.Label("  Нет сохранённых пресетов.");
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
                listing.Label($"  … и ещё {Settings.RolePresets.Count - shown}");
            }
        }

        listing.Gap(10f);
        if (listing.ButtonText("Восстановить стандартные пресеты (Медик, Повар)"))
        {
            Settings.RestoreBuiltInRolePresets();
            Settings.Write();
        }

        listing.End();
    }
}
