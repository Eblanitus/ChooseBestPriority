using Verse;

namespace ChooseBestPriority;

/// <summary>
/// Global mod settings persisted across saves: default mode for new colonies and user role presets.
/// </summary>
public sealed class ChooseBestPrioritySettings : ModSettings
{
    public bool DefaultAdvancedMode;
    public List<PawnRolePreset> RolePresets = new();
    private bool _defaultPresetsSeeded;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref DefaultAdvancedMode, "cbp_defaultAdvancedMode", false);
        Scribe_Collections.Look(ref RolePresets, "cbp_rolePresets", LookMode.Deep);
        Scribe_Values.Look(ref _defaultPresetsSeeded, "cbp_defaultPresetsSeeded", false);

        if (Scribe.mode == LoadSaveMode.LoadingVars || Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            RolePresets ??= new List<PawnRolePreset>();
            RolePresets.RemoveAll(p => p == null);
            if (LanguageDatabase.activeLanguage != null)
            {
                EnsureDefaultRolePresets();
            }
        }
    }

    public void EnsureDefaultRolePresets()
    {
        RolePresets ??= new List<PawnRolePreset>();
        if (_defaultPresetsSeeded || LanguageDatabase.activeLanguage == null) return;
        _defaultPresetsSeeded = true;
        RestoreBuiltInRolePresets();
    }

    public void RestoreBuiltInRolePresets()
    {
        RolePresets ??= new List<PawnRolePreset>();
        var insertAt = 0;
        if (!RolePresets.Any(p => string.Equals(p.Id, "medic", StringComparison.Ordinal)))
        {
            RolePresets.Insert(insertAt++, CreateDefaultMedicPreset());
        }
        if (!RolePresets.Any(p => string.Equals(p.Id, "cook", StringComparison.Ordinal)))
        {
            RolePresets.Insert(Math.Min(insertAt, RolePresets.Count), CreateDefaultCookPreset());
        }
    }

    private static string SafeTranslate(string key, string fallback) =>
        LanguageDatabase.activeLanguage != null && key.CanTranslate()
            ? key.Translate().Resolve()
            : fallback;

    private static PawnRolePreset CreateDefaultMedicPreset() => new()
    {
        Id = "medic",
        Name = SafeTranslate("CBP_Preset_Medic", "Medic"),
        IsBuiltIn = false,
        GroupPriorities = new(StringComparer.Ordinal)
        {
            ["Firefighter"] = 1,
            ["Patient"] = 1,
            ["Doctor"] = 1,
            ["PatientBedRest"] = 2,
            ["BasicWorker"] = 3,
            ["Research"] = 4,
            ["Hauling"] = 6,
            ["Cleaning"] = 6
        }
    };

    private static PawnRolePreset CreateDefaultCookPreset() => new()
    {
        Id = "cook",
        Name = SafeTranslate("CBP_Preset_Cook", "Cook"),
        IsBuiltIn = false,
        GroupPriorities = new(StringComparer.Ordinal)
        {
            ["Firefighter"] = 1,
            ["Patient"] = 2,
            ["Cooking"] = 1,
            ["BasicWorker"] = 3,
            ["Cleaning"] = 4,
            ["Hauling"] = 5,
            ["Growing"] = 6
        }
    };
}
