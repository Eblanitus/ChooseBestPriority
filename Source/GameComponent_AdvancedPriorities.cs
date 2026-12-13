using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ChooseBestPriority;

public readonly struct CachedWorkGiverEntry
{
    public readonly WorkGiver Worker;
    public readonly WorkGiverDef Def;
    public readonly Area? Area;
    public readonly int Priority;

    public CachedWorkGiverEntry(WorkGiver worker, WorkGiverDef def, Area? area, int priority)
    {
        Worker = worker;
        Def = def;
        Area = area;
        Priority = priority;
    }
}

public sealed class PawnRuntimeWorkCache
{
    public Map? CachedMap;
    public bool Dirty = true;
    public CachedWorkGiverEntry[] Emergency = Array.Empty<CachedWorkGiverEntry>();
    public CachedWorkGiverEntry[] Normal = Array.Empty<CachedWorkGiverEntry>();
}

/// <summary>
/// Persists colony priority profiles, per-pawn 1-9 subtask priorities, per-subtask Area bindings,
/// and individual group/subtask execution orders across the 13 unified work groups (+ modded groups)
/// via RimWorld's Scribe system. Global role presets are stored in ModSettings.
/// Maintains a zero-allocation per-pawn runtime cache for JobGiver_Work ticks.
/// </summary>
public sealed class GameComponent_AdvancedPriorities : GameComponent
{
    public const string DefaultProfileId = "normal";
    public const string EmergencyProfileId = "emergency";
    public const string CustomProfileId = "custom";

    private static readonly (string Id, string LabelKey, string[] WorkTypeDefNames, string? PrimarySkill)[] GroupSpecs =
    {
        ("CBP_Firefighter", "CBP_Group_Firefighter", new[] { "Firefighter" }, null),
        ("CBP_Rest", "CBP_Group_Rest", new[] { "Patient", "PatientBedRest" }, null),
        ("CBP_Doctor", "CBP_Group_Doctor", new[] { "Doctor" }, "Medicine"),
        ("CBP_Warden", "CBP_Group_Warden", new[] { "Childcare", "Warden" }, "Social"),
        ("CBP_Animals", "CBP_Group_Animals", new[] { "Handling", "Hunting", "Fishing" }, "Animals"),
        ("CBP_Cooking", "CBP_Group_Cooking", new[] { "Cooking" }, "Cooking"),
        ("CBP_Construction", "CBP_Group_Construction", new[] { "Construction" }, "Construction"),
        ("CBP_Farming", "CBP_Group_Farming", new[] { "Growing", "PlantCutting" }, "Plants"),
        ("CBP_Mining", "CBP_Group_Mining", new[] { "Mining" }, "Mining"),
        ("CBP_Crafting", "CBP_Group_Crafting", new[] { "Crafting", "Smithing", "Tailoring", "Art" }, "Crafting"),
        ("CBP_Hauling", "CBP_Group_Hauling", new[] { "Hauling", "BasicWorker" }, null),
        ("CBP_Cleaning", "CBP_Group_Cleaning", new[] { "Cleaning" }, null),
        ("CBP_Research", "CBP_Group_Research", new[] { "Research", "DarkStudy" }, "Intellectual")
    };

    private static readonly Dictionary<string, string[]> DefaultSubtaskOrderByGroup = new(StringComparer.Ordinal)
    {
        ["CBP_Rest"] = new[]
        {
            "PatientGoToBedEmergencyTreatment", "PatientGoToBedTreatment", "PatientGoToBedRecuperate"
        },
        ["CBP_Doctor"] = new[]
        {
            "DoctorTendEmergency", "DoctorTendToSelfEmergency", "DoctorRescue",
            "DoctorTendToHumanlikes", "DoctorTendToSelf", "DoctorFeedHumanlikes",
            "FeedHemogen", "DoctorTendToAnimals", "DoBillsMedicalHumanOperation",
            "TakeToBedToOperate", "DoctorFeedAnimals", "DoBillsMedicalAnimalOperation",
            "DoctorTendToEntities", "ExtractBioferrite", "VisitSickPawn"
        },
        ["CBP_Warden"] = new[]
        {
            "BringBabyToSafety", "BreastfeedBaby", "BottleFeedBaby", "CarryToBreastfeed",
            "ChildcarerTeach", "PlayWithBaby", "TakePrisonerToBed", "FeedPrisoner",
            "DeliverFoodToPrisoner", "DeliverHemogenToPrisoner", "SuppressSlave",
            "ActivitySuppression", "InterrogatePrisoner", "ConvertPrisoner",
            "ChatWithPrisoner", "EnslavePrisoner", "ReleasePrisoner",
            "EmancipateSlave", "ImprisonSlave", "DoExecution",
            "ExecuteGuiltyColonist", "ExecuteSlave", "ExecuteEntity", "ReleaseEntity"
        },
        ["CBP_Animals"] = new[]
        {
            "TakeRoamingAnimalsToPen", "HandlingFeedPatientAnimals", "TakeToPen",
            "Milk", "Shear", "Slaughter", "Tame", "Train",
            "RebalanceAnimalsInPens", "ReleaseToWild", "HunterHunt", "Fish"
        },
        ["CBP_Cooking"] = new[]
        {
            "DoBillsCook", "DoBillsCookCampfire", "DoBillsButcherFlesh", "DoBillsBrew"
        },
        ["CBP_Construction"] = new[]
        {
            "FixBrokenDownBuilding", "Repair", "ConstructFinishFrames",
            "BuildRoofs", "RemoveRoofs", "DeconstructForBlueprint", "Deconstruct",
            "Uninstall", "ConstructRemoveFloors", "ConstructRemoveFoundations",
            "ConstructDeliverResourcesToFrames", "FillIn",
            "ConstructSmoothFloors", "ConstructSmoothWalls",
            "ConstructDeliverResourcesToBlueprints"
        },
        ["CBP_Farming"] = new[]
        {
            "GrowerHarvest", "GrowerSow", "PlantSeed", "Replant",
            "ExtractTree", "PlantsCut", "PruneGauranlenTree"
        },
        ["CBP_Mining"] = new[]
        {
            "Mine", "Drill"
        },
        ["CBP_Crafting"] = new[]
        {
            "RepairMech", "DoBillsFabricationBench", "DoBillsMachiningTable",
            "DoBillsMakeWeapons", "DoBillsMakeApparel", "DoBillsProduceDrugs",
            "DoBillsRefinery", "DoBillsMechGestator", "DoBillsSubcoreEncoder",
            "DoBillsBioferriteShaper", "DoBillsSerumCentrifuge", "DoBillsSmelter",
            "DoBillsStonecut", "DoBillsUseCraftingSpot", "DoBillsSculpt",
            "PaintBuilding", "PaintFloor", "RemovePaintBuilding", "RemovePaintFloor"
        },
        ["CBP_Hauling"] = new[]
        {
            "Flick", "RearmTurrets", "Refuel", "TakeEntityToHoldingPlatform",
            "UnloadCarriers", "HelpGatheringItemsForCaravan", "LoadTransporters",
            "HaulToPortal", "CookFillHopper", "BasicReleasePrisoner", "HaulGeneral",
            "DeliverResourcesToFrames", "DeliverResourcesToBlueprints", "HaulMerge",
            "Open", "EjectFuel", "HaulToBiosculpterPod", "HaulToGeneBank",
            "HaulToGrowthVat", "CarryToGeneExtractor", "CarryToGrowthVat",
            "CarryToSubcoreScanner", "HaulMechsToCharger", "EmptyWasteContainer",
            "HaulToWastepackAtomizer", "HaulToCarrier", "HaulToSubcoreScanner",
            "TransferEntity", "TakeBioferriteOutOfHarvester", "EmptyEggBox",
            "TakeBeerOutOfFermentingBarrel", "FillFermentingBarrel", "Strip",
            "HaulCorpses", "DoBillsCremate", "DoBillsHaulCampfire", "ExtractSkull"
        },
        ["CBP_Cleaning"] = new[]
        {
            "CleanFilth", "CleanClearPollution", "CleanClearSnow"
        },
        ["CBP_Research"] = new[]
        {
            "Hack", "StudyInteract", "StudyArchotechStructures", "CreateXenogerm",
            "Research", "GroundPenetratingScan", "LongRangeScan"
        }
    };

    private static readonly FieldInfo? WorkGiversDirtyField =
        AccessTools.Field(typeof(Pawn_WorkSettings), "workGiversDirty");

    public static GameComponent_AdvancedPriorities? Instance
    {
        get
        {
            if (Current.Game == null) return null;
            return Current.Game.GetComponent<GameComponent_AdvancedPriorities>();
        }
    }

    private bool _advancedModeEnabled;
    private string _activeProfileId = DefaultProfileId;
    private List<ColonyPriorityProfile> _profiles = new();
    private HashSet<string> _collapsedGroups = new(StringComparer.Ordinal);
    private List<string>? _scribeCollapsedGroups;
    private PawnPriorityConfig? _clipboard;

    // Static DefDatabase & 13-group caches + zero-allocation per-pawn runtime cache (keyed by pawn.thingIDNumber)
    private readonly Dictionary<string, List<WorkGiverDef>> _workTypeToGiversCache = new(StringComparer.Ordinal);
    private readonly List<PriorityWorkGroupDef> _workGroups = new();
    private readonly Dictionary<string, PriorityWorkGroupDef> _workGroupsById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PriorityWorkGroupDef> _workTypeToWorkGroup = new(StringComparer.Ordinal);
    private readonly Dictionary<int, PawnRuntimeWorkCache> _runtimeCache = new();
    private bool _defsCached;

    public bool AdvancedModeEnabled => _advancedModeEnabled;
    public string ActiveProfileId => _activeProfileId;
    public IReadOnlyList<ColonyPriorityProfile> Profiles => _profiles;
    public IReadOnlyList<PawnRolePreset> RolePresets
    {
        get
        {
            var settings = ChooseBestPriorityMod.Settings;
            if (settings == null) return Array.Empty<PawnRolePreset>();
            settings.EnsureDefaultRolePresets();
            return settings.RolePresets;
        }
    }
    public bool HasClipboard => _clipboard != null;

    public GameComponent_AdvancedPriorities(Game game)
    {
        WorkTabHoverState.Reset();
        SubtaskTooltipAnimator.Reset();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref _advancedModeEnabled, "cbp_enabled", false);
        Scribe_Values.Look(ref _activeProfileId, "cbp_activeProfile", DefaultProfileId);
        Scribe_Collections.Look(ref _profiles, "cbp_profiles", LookMode.Deep);

        if (Scribe.mode == LoadSaveMode.Saving)
        {
            _scribeCollapsedGroups = _collapsedGroups.ToList();
        }
        Scribe_Collections.Look(ref _scribeCollapsedGroups, "cbp_collapsedGroups", LookMode.Value);

        if (Scribe.mode == LoadSaveMode.LoadingVars || Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            _profiles ??= new List<ColonyPriorityProfile>();
            _profiles.RemoveAll(p => p == null);
            _collapsedGroups = _scribeCollapsedGroups != null
                ? new HashSet<string>(_scribeCollapsedGroups, StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);
            EnsureBuiltInProfiles();
            _runtimeCache.Clear();
        }
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            _scribeCollapsedGroups = null;
        }
    }

    public bool IsGroupCollapsed(string groupId) => _collapsedGroups.Contains(groupId);

    public void SetGroupCollapsed(string groupId, bool collapsed)
    {
        if (collapsed) _collapsedGroups.Add(groupId);
        else _collapsedGroups.Remove(groupId);
    }

    public void CollapseAllGroups()
    {
        RebuildDefCache();
        for (var i = 0; i < _workGroups.Count; i++)
        {
            _collapsedGroups.Add(_workGroups[i].Id);
        }
    }

    public void ExpandAllGroups()
    {
        _collapsedGroups.Clear();
    }

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        EnsureBuiltInProfiles();
        RebuildDefCache();
        _runtimeCache.Clear();
        if (_advancedModeEnabled)
        {
            MarkAllColonistsWorkDirty();
        }
    }

    public override void StartedNewGame()
    {
        base.StartedNewGame();
        _advancedModeEnabled = ChooseBestPriorityMod.Settings?.DefaultAdvancedMode ?? false;
        EnsureBuiltInProfiles();
        RebuildDefCache();
        _runtimeCache.Clear();
        if (_advancedModeEnabled)
        {
            foreach (var pawn in GetAllPlayerColonistsAllMaps())
            {
                GetOrCreatePawnConfig(pawn);
            }
            MarkAllColonistsWorkDirty();
        }
    }

    public void SetAdvancedModeEnabled(bool enabled)
    {
        if (_advancedModeEnabled == enabled) return;
        _advancedModeEnabled = enabled;
        EnsureBuiltInProfiles();
        if (enabled)
        {
            foreach (var pawn in GetAllPlayerColonistsAllMaps())
            {
                GetOrCreatePawnConfig(pawn);
            }
        }
        InvalidateAllRuntimeCaches();
        MarkAllColonistsWorkDirty();
    }

    public ColonyPriorityProfile ActiveProfile
    {
        get
        {
            EnsureBuiltInProfiles();
            var found = _profiles.FirstOrDefault(p => string.Equals(p.Id, _activeProfileId, StringComparison.Ordinal));
            if (found != null) return found;
            _activeProfileId = _profiles[0].Id;
            return _profiles[0];
        }
    }

    public void SwitchProfile(string profileId)
    {
        EnsureBuiltInProfiles();
        if (_profiles.All(p => !string.Equals(p.Id, profileId, StringComparison.Ordinal))) return;
        if (string.Equals(_activeProfileId, profileId, StringComparison.Ordinal)) return;

        _activeProfileId = profileId;
        foreach (var pawn in GetAllPlayerColonistsAllMaps())
        {
            GetOrCreatePawnConfig(pawn);
        }
        InvalidateAllRuntimeCaches();
        MarkAllColonistsWorkDirty();
    }

    public ColonyPriorityProfile CreateProfile(string name, string? copyFromId = null)
    {
        EnsureBuiltInProfiles();
        var cleanName = string.IsNullOrWhiteSpace(name) ? "CBP_Profile_NewDefault".Translate().Resolve() : name.Trim();
        var id = "prof_" + Guid.NewGuid().ToString("N").Substring(0, 8);
        var source = copyFromId != null
            ? _profiles.FirstOrDefault(p => string.Equals(p.Id, copyFromId, StringComparison.Ordinal))
            : null;

        var profile = source != null
            ? source.Clone(id, cleanName, isBuiltIn: false)
            : new ColonyPriorityProfile { Id = id, Name = cleanName, IsBuiltIn = false };

        _profiles.Add(profile);
        return profile;
    }

    public void RenameProfile(string profileId, string newName)
    {
        var profile = _profiles.FirstOrDefault(p => string.Equals(p.Id, profileId, StringComparison.Ordinal));
        if (profile == null || string.IsNullOrWhiteSpace(newName)) return;
        profile.Name = newName.Trim();
    }

    public void CopyProfileInto(string sourceProfileId, string targetProfileId)
    {
        if (string.Equals(sourceProfileId, targetProfileId, StringComparison.Ordinal)) return;
        var src = _profiles.FirstOrDefault(p => string.Equals(p.Id, sourceProfileId, StringComparison.Ordinal));
        var dst = _profiles.FirstOrDefault(p => string.Equals(p.Id, targetProfileId, StringComparison.Ordinal));
        if (src == null || dst == null) return;

        dst.ClearPawns();
        foreach (var p in src.Pawns)
        {
            dst.UpsertPawnConfig(p.CloneFor(p.PawnId));
        }

        if (string.Equals(_activeProfileId, targetProfileId, StringComparison.Ordinal))
        {
            InvalidateAllRuntimeCaches();
            MarkAllColonistsWorkDirty();
        }
    }

    public bool DeleteProfile(string profileId)
    {
        var profile = _profiles.FirstOrDefault(p => string.Equals(p.Id, profileId, StringComparison.Ordinal));
        if (profile == null || profile.IsBuiltIn || _profiles.Count <= 1) return false;

        _profiles.Remove(profile);
        if (string.Equals(_activeProfileId, profileId, StringComparison.Ordinal))
        {
            _activeProfileId = _profiles[0].Id;
            InvalidateAllRuntimeCaches();
            MarkAllColonistsWorkDirty();
        }
        return true;
    }

    public bool IsAdvancedActiveFor(Pawn? pawn)
    {
        if (!_advancedModeEnabled || pawn == null) return false;
        if (pawn.Faction != Faction.OfPlayer) return false;
        return pawn.workSettings != null && pawn.workSettings.Initialized;
    }

    /// <summary>
    /// Fast zero-allocation runtime lookup used by JobGiver_Work during ticks.
    /// Cache is rebuilt only when invalidated by UI edits, profile switches, or map/area changes.
    /// </summary>
    public CachedWorkGiverEntry[] GetRuntimeWorkEntries(Pawn pawn, bool emergency)
    {
        var cache = GetOrBuildRuntimeCache(pawn);
        return emergency ? cache.Emergency : cache.Normal;
    }

    public PawnRuntimeWorkCache GetOrBuildRuntimeCache(Pawn pawn)
    {
        var id = pawn.thingIDNumber;
        if (!_runtimeCache.TryGetValue(id, out var cache))
        {
            cache = new PawnRuntimeWorkCache();
            _runtimeCache[id] = cache;
        }

        if (cache.Dirty || cache.CachedMap != pawn.Map)
        {
            RebuildPawnRuntimeCache(pawn, cache);
        }

        return cache;
    }

    public void InvalidatePawnRuntimeCache(Pawn pawn)
    {
        if (_runtimeCache.TryGetValue(pawn.thingIDNumber, out var cache))
        {
            cache.Dirty = true;
        }
    }

    public void InvalidateAllRuntimeCaches()
    {
        foreach (var kv in _runtimeCache)
        {
            kv.Value.Dirty = true;
        }
    }

    public void InvalidateCachesForMap(Map? map)
    {
        if (map == null)
        {
            InvalidateAllRuntimeCaches();
            return;
        }

        foreach (var kv in _runtimeCache)
        {
            if (kv.Value.CachedMap == map || kv.Value.CachedMap == null)
            {
                kv.Value.Dirty = true;
            }
        }
    }

    private void RebuildPawnRuntimeCache(Pawn pawn, PawnRuntimeWorkCache cache)
    {
        RebuildDefCache();
        var cfg = GetOrCreatePawnConfig(pawn);
        var map = pawn.Map;
        var allAreas = map?.areaManager?.AllAreas;

        var candidates = new List<(WorkGiver Giver, int Prio, int GroupIdx, int SubIdx, Area? Area)>();
        foreach (var wgDef in DefDatabase<WorkGiverDef>.AllDefsListForReading)
        {
            if (wgDef == null || wgDef.workType == null) continue;
            if (pawn.WorkTypeIsDisabled(wgDef.workType)) continue;

            var prio = cfg.GetSubtaskPriority(wgDef.defName, 0);
            if (prio <= 0) continue;

            var worker = wgDef.Worker;
            if (worker == null) continue;

            var groupIdx = int.MaxValue;
            var subIdx = int.MaxValue;
            if (_workTypeToWorkGroup.TryGetValue(wgDef.workType.defName, out var group))
            {
                var foundGroup = cfg.GroupOrder.IndexOf(group.Id);
                if (foundGroup >= 0) groupIdx = foundGroup;

                if (cfg.SubtaskOrderByGroup.TryGetValue(group.Id, out var subOrder))
                {
                    var foundSub = subOrder.IndexOf(wgDef.defName);
                    if (foundSub >= 0) subIdx = foundSub;
                }
            }

            Area? area = null;
            var areaId = cfg.GetSubtaskAreaId(wgDef.defName);
            if (!string.IsNullOrEmpty(areaId) && allAreas != null)
            {
                area = FindAreaById(allAreas, areaId);
            }

            candidates.Add((worker, prio, groupIdx, subIdx, area));
        }

        candidates.Sort((a, b) =>
        {
            var c = a.Prio.CompareTo(b.Prio);
            if (c != 0) return c;
            c = a.GroupIdx.CompareTo(b.GroupIdx);
            if (c != 0) return c;
            c = a.SubIdx.CompareTo(b.SubIdx);
            if (c != 0) return c;
            c = b.Giver.def.priorityInType.CompareTo(a.Giver.def.priorityInType);
            if (c != 0) return c;
            return string.CompareOrdinal(a.Giver.def.defName, b.Giver.def.defName);
        });

        var emergCount = 0;
        var normalCount = 0;
        for (var i = 0; i < candidates.Count; i++)
        {
            if (candidates[i].Giver.def.emergency) emergCount++;
            else normalCount++;
        }

        var emergArr = emergCount > 0 ? new CachedWorkGiverEntry[emergCount] : Array.Empty<CachedWorkGiverEntry>();
        var normalArr = normalCount > 0 ? new CachedWorkGiverEntry[normalCount] : Array.Empty<CachedWorkGiverEntry>();
        var ei = 0;
        var ni = 0;
        for (var i = 0; i < candidates.Count; i++)
        {
            var item = candidates[i];
            var entry = new CachedWorkGiverEntry(item.Giver, item.Giver.def, item.Area, item.Prio);
            if (item.Giver.def.emergency) emergArr[ei++] = entry;
            else normalArr[ni++] = entry;
        }

        cache.CachedMap = map;
        cache.Emergency = emergArr;
        cache.Normal = normalArr;
        cache.Dirty = false;
    }

    public PawnPriorityConfig GetOrCreatePawnConfig(Pawn pawn, ColonyPriorityProfile? profileOverride = null)
    {
        RebuildDefCache();
        var profile = profileOverride ?? ActiveProfile;
        var pawnId = GetPawnKey(pawn);
        var cfg = profile.FindPawnConfig(pawnId);
        if (cfg == null)
        {
            cfg = CreateDefaultPawnConfig(pawn, profile);
            profile.UpsertPawnConfig(cfg);
        }
        else
        {
            SyncPawnConfigWithDefs(pawn, cfg);
        }
        return cfg;
    }

    public int GetSubtaskPriority(Pawn pawn, WorkGiverDef wg)
    {
        if (wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType))
        {
            return 0;
        }
        var cfg = GetOrCreatePawnConfig(pawn);
        return cfg.GetSubtaskPriority(wg.defName, 0);
    }

    public void SetSubtaskPriority(Pawn pawn, WorkGiverDef wg, int priority)
    {
        if (wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType)) return;
        var cfg = GetOrCreatePawnConfig(pawn);
        cfg.SetSubtaskPriority(wg.defName, priority);
        InvalidatePawnRuntimeCache(pawn);
        MarkPawnWorkDirty(pawn);
    }

    public void SetGroupPriority(Pawn pawn, PriorityWorkGroupDef group, int priority)
    {
        if (group.IsCompletelyDisabledFor(pawn)) return;
        var cfg = GetOrCreatePawnConfig(pawn);
        var clamped = Math.Clamp(priority, 0, 9);
        for (var i = 0; i < group.WorkGivers.Count; i++)
        {
            var wg = group.WorkGivers[i];
            if (wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType)) continue;
            cfg.SetSubtaskPriority(wg.defName, clamped);
        }
        InvalidatePawnRuntimeCache(pawn);
        MarkPawnWorkDirty(pawn);
    }

    /// <summary>
    /// Returns the uniform priority if all capable subtasks in the group share the same value, or -1 if mixed.
    /// </summary>
    public int GetGroupUniformPriority(Pawn pawn, PriorityWorkGroupDef group)
    {
        var cfg = GetOrCreatePawnConfig(pawn);
        var hasCapable = false;
        var first = 0;

        for (var i = 0; i < group.WorkGivers.Count; i++)
        {
            var wg = group.WorkGivers[i];
            if (wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType)) continue;
            var p = cfg.GetSubtaskPriority(wg.defName, 0);
            if (!hasCapable)
            {
                hasCapable = true;
                first = p;
            }
            else if (p != first)
            {
                return -1;
            }
        }
        return hasCapable ? first : 0;
    }

    public Area? GetSubtaskArea(Pawn pawn, WorkGiverDef wg, Map? mapOverride = null)
    {
        if (wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType)) return null;
        var cfg = GetOrCreatePawnConfig(pawn);
        var areaId = cfg.GetSubtaskAreaId(wg.defName);
        if (string.IsNullOrEmpty(areaId)) return null;

        var map = mapOverride ?? pawn.Map ?? Find.CurrentMap;
        var areas = map?.areaManager?.AllAreas;
        if (areas == null) return null;

        return FindAreaById(areas, areaId);
    }

    public void SetSubtaskArea(Pawn pawn, WorkGiverDef wg, Area? area)
    {
        if (wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType)) return;
        var cfg = GetOrCreatePawnConfig(pawn);
        cfg.SetSubtaskAreaId(wg.defName, area?.GetUniqueLoadID());
        InvalidatePawnRuntimeCache(pawn);
    }

    public void SetGroupArea(Pawn pawn, PriorityWorkGroupDef group, Area? area)
    {
        if (group.IsCompletelyDisabledFor(pawn)) return;
        var cfg = GetOrCreatePawnConfig(pawn);
        var areaId = area?.GetUniqueLoadID();
        for (var i = 0; i < group.WorkGivers.Count; i++)
        {
            var wg = group.WorkGivers[i];
            if (wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType)) continue;
            cfg.SetSubtaskAreaId(wg.defName, areaId);
        }
        InvalidatePawnRuntimeCache(pawn);
    }

    public Area? GetGroupUniformArea(Pawn pawn, PriorityWorkGroupDef group, Map? mapOverride, out bool isMixed)
    {
        isMixed = false;
        var hasCapable = false;
        Area? first = null;

        for (var i = 0; i < group.WorkGivers.Count; i++)
        {
            var wg = group.WorkGivers[i];
            if (wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType)) continue;
            var next = GetSubtaskArea(pawn, wg, mapOverride);
            if (!hasCapable)
            {
                hasCapable = true;
                first = next;
            }
            else if (next != first)
            {
                isMixed = true;
                return null;
            }
        }
        return first;
    }

    public static List<Area> GetAssignableAreas(Map? map)
    {
        var result = new List<Area>();
        if (map?.areaManager?.AllAreas == null) return result;
        foreach (var area in map.areaManager.AllAreas)
        {
            if (area != null && area.AssignableAsAllowed())
            {
                result.Add(area);
            }
        }
        result.Sort((a, b) => b.ListPriority.CompareTo(a.ListPriority));
        return result;
    }

    private static Area? FindAreaById(List<Area> allAreas, string areaId)
    {
        for (var i = 0; i < allAreas.Count; i++)
        {
            var a = allAreas[i];
            if (a != null && string.Equals(a.GetUniqueLoadID(), areaId, StringComparison.Ordinal))
            {
                return a;
            }
        }
        return null;
    }

    public List<PriorityWorkGroupDef> GetOrderedGroups(Pawn pawn)
    {
        var cfg = GetOrCreatePawnConfig(pawn);
        var result = new List<PriorityWorkGroupDef>(cfg.GroupOrder.Count);
        for (var i = 0; i < cfg.GroupOrder.Count; i++)
        {
            if (_workGroupsById.TryGetValue(cfg.GroupOrder[i], out var group) && IsGroupVisibleCurrently(group))
            {
                result.Add(group);
            }
        }
        return result;
    }

    private static bool IsGroupVisibleCurrently(PriorityWorkGroupDef group)
    {
        for (var i = 0; i < group.WorkTypes.Count; i++)
        {
            if (group.WorkTypes[i].VisibleCurrently) return true;
        }
        return false;
    }

    public List<WorkGiverDef> GetOrderedWorkGivers(Pawn pawn, PriorityWorkGroupDef group)
    {
        var cfg = GetOrCreatePawnConfig(pawn);
        if (!cfg.SubtaskOrderByGroup.TryGetValue(group.Id, out var list))
        {
            return group.WorkGivers;
        }

        var result = new List<WorkGiverDef>(list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            var wg = DefDatabase<WorkGiverDef>.GetNamedSilentFail(list[i]);
            if (wg != null)
            {
                result.Add(wg);
            }
        }
        return result;
    }

    /// <summary>
    /// Reorders a PriorityWorkGroupDef inside the pawn's GroupOrder to match a drag-and-drop insertion slot.
    /// </summary>
    public void MoveGroupToSlot(Pawn pawn, PriorityWorkGroupDef dragged, int targetInsertSlot, IReadOnlyList<PriorityWorkGroupDef> visibleOrder)
    {
        var srcIdx = -1;
        for (var i = 0; i < visibleOrder.Count; i++)
        {
            if (visibleOrder[i].Id == dragged.Id)
            {
                srcIdx = i;
                break;
            }
        }
        if (srcIdx < 0) return;

        var destIdx = targetInsertSlot > srcIdx ? targetInsertSlot - 1 : targetInsertSlot;
        destIdx = Math.Clamp(destIdx, 0, visibleOrder.Count - 1);
        if (destIdx == srcIdx) return;

        var cfg = GetOrCreatePawnConfig(pawn);
        var reordered = new List<string>(visibleOrder.Count);
        var visibleSet = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < visibleOrder.Count; i++)
        {
            var id = visibleOrder[i].Id;
            reordered.Add(id);
            visibleSet.Add(id);
        }

        reordered.RemoveAt(srcIdx);
        reordered.Insert(destIdx, dragged.Id);

        var r = 0;
        for (var i = 0; i < cfg.GroupOrder.Count && r < reordered.Count; i++)
        {
            if (visibleSet.Contains(cfg.GroupOrder[i]))
            {
                cfg.GroupOrder[i] = reordered[r++];
            }
        }

        InvalidatePawnRuntimeCache(pawn);
        MarkPawnWorkDirty(pawn);
    }

    /// <summary>
    /// Reorders a WorkGiverDef subtask within its group to match a drag-and-drop insertion slot.
    /// </summary>
    public void MoveSubtaskToSlot(
        Pawn pawn,
        PriorityWorkGroupDef group,
        WorkGiverDef dragged,
        int targetInsertSlot,
        IReadOnlyList<WorkGiverDef> visibleOrder)
    {
        var srcIdx = -1;
        for (var i = 0; i < visibleOrder.Count; i++)
        {
            if (visibleOrder[i] == dragged)
            {
                srcIdx = i;
                break;
            }
        }
        if (srcIdx < 0) return;

        var destIdx = targetInsertSlot > srcIdx ? targetInsertSlot - 1 : targetInsertSlot;
        destIdx = Math.Clamp(destIdx, 0, visibleOrder.Count - 1);
        if (destIdx == srcIdx) return;

        var cfg = GetOrCreatePawnConfig(pawn);
        if (!cfg.SubtaskOrderByGroup.TryGetValue(group.Id, out var list)) return;

        var reordered = new List<string>(visibleOrder.Count);
        var visibleSet = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < visibleOrder.Count; i++)
        {
            var defName = visibleOrder[i].defName;
            reordered.Add(defName);
            visibleSet.Add(defName);
        }

        reordered.RemoveAt(srcIdx);
        reordered.Insert(destIdx, dragged.defName);

        var r = 0;
        for (var i = 0; i < list.Count && r < reordered.Count; i++)
        {
            if (visibleSet.Contains(list[i]))
            {
                list[i] = reordered[r++];
            }
        }

        InvalidatePawnRuntimeCache(pawn);
        MarkPawnWorkDirty(pawn);
    }

    public void CopyPawnToClipboard(Pawn pawn)
    {
        var cfg = GetOrCreatePawnConfig(pawn);
        _clipboard = cfg.CloneFor(string.Empty);
    }

    public void PasteClipboardToPawn(Pawn pawn)
    {
        if (_clipboard == null) return;
        var pasted = _clipboard.CloneFor(GetPawnKey(pawn));
        SyncPawnConfigWithDefs(pawn, pasted);
        ActiveProfile.UpsertPawnConfig(pasted);
        InvalidatePawnRuntimeCache(pawn);
        MarkPawnWorkDirty(pawn);
    }

    /// <summary>
    /// Resets a pawn's group and subtask execution order (and optionally priorities/areas)
    /// back to canonical default ordering.
    /// </summary>
    public void ResetPawnToDefault(Pawn pawn, bool resetPrioritiesAndAreas)
    {
        RebuildDefCache();
        if (resetPrioritiesAndAreas)
        {
            var fresh = CreateDefaultPawnConfig(pawn, ActiveProfile);
            ActiveProfile.UpsertPawnConfig(fresh);
        }
        else
        {
            var cfg = GetOrCreatePawnConfig(pawn);
            cfg.GroupOrder.Clear();
            cfg.SubtaskOrderByGroup.Clear();
            for (var i = 0; i < _workGroups.Count; i++)
            {
                var group = _workGroups[i];
                cfg.GroupOrder.Add(group.Id);
                var list = new List<string>(group.WorkGivers.Count);
                for (var j = 0; j < group.WorkGivers.Count; j++)
                {
                    list.Add(group.WorkGivers[j].defName);
                }
                cfg.SubtaskOrderByGroup[group.Id] = list;
            }
        }
        InvalidatePawnRuntimeCache(pawn);
        MarkPawnWorkDirty(pawn);
    }

    public void ApplyRolePreset(Pawn pawn, PawnRolePreset preset)
    {
        var cfg = GetOrCreatePawnConfig(pawn);
        foreach (var wt in DefDatabase<WorkTypeDef>.AllDefsListForReading)
        {
            if (pawn.WorkTypeIsDisabled(wt)) continue;
            var prio = preset.GroupPriorities.TryGetValue(wt.defName, out var val) ? Math.Clamp(val, 0, 9) : 0;
            foreach (var wg in GetWorkGiversFor(wt))
            {
                cfg.SetSubtaskPriority(wg.defName, prio);
            }
        }
        InvalidatePawnRuntimeCache(pawn);
        MarkPawnWorkDirty(pawn);
    }

    public PawnRolePreset SaveCustomRolePreset(string name, Pawn sourcePawn)
    {
        var settings = ChooseBestPriorityMod.Settings;
        settings.EnsureDefaultRolePresets();
        var cfg = GetOrCreatePawnConfig(sourcePawn);
        var cleanName = string.IsNullOrWhiteSpace(name) ? "CBP_Preset_DefaultName".Translate(sourcePawn.LabelShortCap).Resolve() : name.Trim();
        var preset = new PawnRolePreset
        {
            Id = "role_" + Guid.NewGuid().ToString("N").Substring(0, 8),
            Name = cleanName,
            IsBuiltIn = false
        };

        foreach (var wt in DefDatabase<WorkTypeDef>.AllDefsListForReading)
        {
            var givers = GetWorkGiversFor(wt);
            if (givers.Count == 0) continue;
            var best = 0;
            foreach (var wg in givers)
            {
                var p = cfg.GetSubtaskPriority(wg.defName, 0);
                if (p > 0 && (best == 0 || p < best))
                {
                    best = p;
                }
            }
            preset.GroupPriorities[wt.defName] = best;
        }

        settings.RolePresets.Add(preset);
        settings.Write();
        return preset;
    }

    public void DeleteRolePreset(string presetId)
    {
        var settings = ChooseBestPriorityMod.Settings;
        settings.EnsureDefaultRolePresets();
        if (settings.RolePresets.RemoveAll(p => string.Equals(p.Id, presetId, StringComparison.Ordinal)) > 0)
        {
            settings.Write();
        }
    }

    /// <summary>
    /// Checks critical colony tasks (Firefighting, Doctor, Cooking)
    /// and returns warnings for any critical task with zero capable colonists assigned (> 0).
    /// </summary>
    public List<CriticalWorkBlindSpot> GetBlindSpots(IEnumerable<Pawn> colonists)
    {
        var list = colonists as IList<Pawn> ?? colonists.ToList();
        var spots = new List<CriticalWorkBlindSpot>();
        if (list.Count == 0) return spots;

        CheckCriticalWork(list, "Firefighter", "CBP_BlindSpot_Fire_Label".Translate().Resolve(), "CBP_BlindSpot_Fire_Reason".Translate().Resolve(), spots);
        CheckCriticalWork(list, "Doctor", "CBP_BlindSpot_Doctor_Label".Translate().Resolve(), "CBP_BlindSpot_Doctor_Reason".Translate().Resolve(), spots);
        CheckCriticalWork(list, "Cooking", "CBP_BlindSpot_Cook_Label".Translate().Resolve(), "CBP_BlindSpot_Cook_Reason".Translate().Resolve(), spots);

        return spots;
    }

    private void CheckCriticalWork(
        IList<Pawn> colonists,
        string workTypeDefName,
        string fallbackLabel,
        string reason,
        List<CriticalWorkBlindSpot> spots)
    {
        var wt = DefDatabase<WorkTypeDef>.GetNamedSilentFail(workTypeDefName);
        if (wt == null) return;

        var givers = GetWorkGiversFor(wt);
        if (givers.Count == 0) return;

        var anyAssigned = false;
        foreach (var pawn in colonists)
        {
            if (pawn.Dead || pawn.Downed || pawn.WorkTypeIsDisabled(wt)) continue;
            var cfg = GetOrCreatePawnConfig(pawn);
            foreach (var wg in givers)
            {
                if (cfg.GetSubtaskPriority(wg.defName, 0) > 0)
                {
                    anyAssigned = true;
                    break;
                }
            }
            if (anyAssigned) break;
        }

        if (!anyAssigned)
        {
            var label = string.IsNullOrEmpty(wt.labelShort) ? fallbackLabel : wt.labelShort.CapitalizeFirst();
            spots.Add(new CriticalWorkBlindSpot(workTypeDefName, label, reason));
        }
    }

    public List<WorkGiverDef> GetWorkGiversFor(WorkTypeDef workType)
    {
        RebuildDefCache();
        if (_workTypeToGiversCache.TryGetValue(workType.defName, out var list))
        {
            return list;
        }
        return new List<WorkGiverDef>();
    }

    private void RebuildDefCache()
    {
        if (_defsCached) return;
        _workTypeToGiversCache.Clear();
        _workGroups.Clear();
        _workGroupsById.Clear();
        _workTypeToWorkGroup.Clear();

        foreach (var wt in DefDatabase<WorkTypeDef>.AllDefsListForReading)
        {
            var givers = new List<WorkGiverDef>();
            if (wt.workGiversByPriority != null)
            {
                givers.AddRange(wt.workGiversByPriority.Where(g => g != null));
            }
            foreach (var wg in DefDatabase<WorkGiverDef>.AllDefsListForReading)
            {
                if (wg != null && wg.workType == wt && !givers.Contains(wg))
                {
                    givers.Add(wg);
                }
            }
            _workTypeToGiversCache[wt.defName] = givers;
        }

        var assignedWorkTypes = new HashSet<string>(StringComparer.Ordinal);

        // 1. Build the 13 unified work groups in canonical order (skipping missing DLC WorkTypeDefs cleanly)
        foreach (var spec in GroupSpecs)
        {
            var wts = new List<WorkTypeDef>();
            var givers = new List<WorkGiverDef>();

            foreach (var wtName in spec.WorkTypeDefNames)
            {
                var wt = DefDatabase<WorkTypeDef>.GetNamedSilentFail(wtName);
                if (wt == null) continue;
                wts.Add(wt);
                assignedWorkTypes.Add(wt.defName);
                if (_workTypeToGiversCache.TryGetValue(wt.defName, out var list))
                {
                    givers.AddRange(list);
                }
            }

            if (wts.Count == 0) continue;

            SortGroupWorkGiversByCustomDefault(spec.Id, givers);

            var primarySkill = !string.IsNullOrEmpty(spec.PrimarySkill)
                ? DefDatabase<SkillDef>.GetNamedSilentFail(spec.PrimarySkill)
                : null;

            var group = new PriorityWorkGroupDef(spec.Id, spec.LabelKey.Translate().Resolve(), wts, givers, primarySkill, isModGroup: false);
            RegisterWorkGroup(group);
        }

        // 2. Auto-append any modded WorkTypeDefs not covered by the 13 unified groups
        foreach (var wt in DefDatabase<WorkTypeDef>.AllDefsListForReading.OrderByDescending(w => w.naturalPriority))
        {
            if (wt == null || assignedWorkTypes.Contains(wt.defName)) continue;

            var givers = _workTypeToGiversCache.TryGetValue(wt.defName, out var list)
                ? new List<WorkGiverDef>(list)
                : new List<WorkGiverDef>();
            var label = string.IsNullOrEmpty(wt.labelShort) ? wt.defName : wt.labelShort.CapitalizeFirst();
            var primarySkill = wt.relevantSkills != null && wt.relevantSkills.Count > 0 ? wt.relevantSkills[0] : null;
            var group = new PriorityWorkGroupDef("Mod_" + wt.defName, label, new List<WorkTypeDef> { wt }, givers, primarySkill, isModGroup: true);
            RegisterWorkGroup(group);
        }

        _defsCached = true;
    }

    private static void SortGroupWorkGiversByCustomDefault(string groupId, List<WorkGiverDef> givers)
    {
        if (givers.Count <= 1) return;

        Dictionary<string, int>? orderLookup = null;
        if (DefaultSubtaskOrderByGroup.TryGetValue(groupId, out var orderList))
        {
            orderLookup = new Dictionary<string, int>(orderList.Length, StringComparer.Ordinal);
            for (var i = 0; i < orderList.Length; i++)
            {
                if (!orderLookup.ContainsKey(orderList[i]))
                {
                    orderLookup[orderList[i]] = i;
                }
            }
        }

        givers.Sort((a, b) =>
        {
            var idxA = orderLookup != null && orderLookup.TryGetValue(a.defName, out var oa) ? oa : int.MaxValue;
            var idxB = orderLookup != null && orderLookup.TryGetValue(b.defName, out var ob) ? ob : int.MaxValue;
            var c = idxA.CompareTo(idxB);
            if (c != 0) return c;

            c = b.priorityInType.CompareTo(a.priorityInType);
            if (c != 0) return c;

            return string.CompareOrdinal(a.defName, b.defName);
        });
    }

    private void RegisterWorkGroup(PriorityWorkGroupDef group)
    {
        _workGroups.Add(group);
        _workGroupsById[group.Id] = group;
        for (var i = 0; i < group.WorkTypes.Count; i++)
        {
            _workTypeToWorkGroup[group.WorkTypes[i].defName] = group;
        }
    }

    private PawnPriorityConfig CreateDefaultPawnConfig(Pawn pawn, ColonyPriorityProfile profile)
    {
        var cfg = new PawnPriorityConfig { PawnId = GetPawnKey(pawn) };
        var isEmergencyProfile = string.Equals(profile.Id, EmergencyProfileId, StringComparison.Ordinal);

        for (var i = 0; i < _workGroups.Count; i++)
        {
            var group = _workGroups[i];
            cfg.GroupOrder.Add(group.Id);
            var wgOrder = new List<string>(group.WorkGivers.Count);

            for (var j = 0; j < group.WorkGivers.Count; j++)
            {
                var wg = group.WorkGivers[j];
                wgOrder.Add(wg.defName);
                var basePrio = wg.workType != null
                    ? GetInitialPriorityFromVanilla(pawn, wg.workType, isEmergencyProfile)
                    : 0;
                cfg.SubtaskPriorities[wg.defName] = basePrio;
            }
            cfg.SubtaskOrderByGroup[group.Id] = wgOrder;
        }

        return cfg;
    }

    private void SyncPawnConfigWithDefs(Pawn pawn, PawnPriorityConfig cfg)
    {
        // Migrate legacy WorkTypeDef-based GroupOrder if needed, keeping SubtaskPriorities & SubtaskAreas intact
        var hasValidOrder = false;
        for (var i = 0; i < cfg.GroupOrder.Count; i++)
        {
            if (_workGroupsById.ContainsKey(cfg.GroupOrder[i]))
            {
                hasValidOrder = true;
                break;
            }
        }

        if (!hasValidOrder)
        {
            cfg.GroupOrder.Clear();
        }
        else
        {
            // Remove obsolete/unknown group IDs while keeping valid CBP & mod group positions
            cfg.GroupOrder.RemoveAll(id => !_workGroupsById.ContainsKey(id));
        }

        var existingGroups = new HashSet<string>(cfg.GroupOrder, StringComparer.Ordinal);
        for (var i = 0; i < _workGroups.Count; i++)
        {
            var group = _workGroups[i];
            if (existingGroups.Add(group.Id))
            {
                cfg.GroupOrder.Add(group.Id);
            }

            if (!cfg.SubtaskOrderByGroup.TryGetValue(group.Id, out var wgOrder))
            {
                wgOrder = new List<string>();
                // Seed from legacy WorkTypeDef order entries if migrating from pre-13-group save
                for (var w = 0; w < group.WorkTypes.Count; w++)
                {
                    if (cfg.SubtaskOrderByGroup.TryGetValue(group.WorkTypes[w].defName, out var legacyOrder))
                    {
                        for (var k = 0; k < legacyOrder.Count; k++)
                        {
                            if (!wgOrder.Contains(legacyOrder[k])) wgOrder.Add(legacyOrder[k]);
                        }
                    }
                }
                cfg.SubtaskOrderByGroup[group.Id] = wgOrder;
            }

            var existingGivers = new HashSet<string>(wgOrder, StringComparer.Ordinal);
            for (var j = 0; j < group.WorkGivers.Count; j++)
            {
                var wg = group.WorkGivers[j];
                if (existingGivers.Add(wg.defName))
                {
                    wgOrder.Add(wg.defName);
                }
                if (!cfg.SubtaskPriorities.ContainsKey(wg.defName))
                {
                    var defaultPrio = wg.workType != null
                        ? GetInitialPriorityFromVanilla(pawn, wg.workType, isEmergency: false)
                        : 0;
                    cfg.SubtaskPriorities[wg.defName] = defaultPrio;
                }
            }
        }
    }

    private static int GetInitialPriorityFromVanilla(Pawn pawn, WorkTypeDef wt, bool isEmergency)
    {
        if (pawn.WorkTypeIsDisabled(wt)) return 0;

        if (isEmergency)
        {
            switch (wt.defName)
            {
                case "Firefighter":
                case "Patient":
                case "Doctor":
                    return 1;
                case "PatientBedRest":
                case "BasicWorker":
                    return 2;
                case "Hauling":
                    return 3;
                case "Construction":
                case "Cooking":
                    return 4;
                default:
                    return 0;
            }
        }

        var ws = pawn.workSettings;
        if (ws == null || !ws.Initialized) return wt.alwaysStartActive ? 5 : 0;

        var vanilla = ws.GetPriority(wt);
        if (vanilla <= 0) return 0;
        if (!Find.PlaySettings.useWorkPriorities) return 5;

        return vanilla switch
        {
            1 => 1,
            2 => 3,
            3 => 5,
            4 => 7,
            _ => Math.Clamp(vanilla, 1, 9)
        };
    }

    private void EnsureBuiltInProfiles()
    {
        if (!_profiles.Any(p => string.Equals(p.Id, DefaultProfileId, StringComparison.Ordinal)))
        {
            _profiles.Insert(0, new ColonyPriorityProfile
            {
                Id = DefaultProfileId,
                Name = "CBP_Profile_Normal".Translate().Resolve(),
                IsBuiltIn = true
            });
        }
        if (!_profiles.Any(p => string.Equals(p.Id, EmergencyProfileId, StringComparison.Ordinal)))
        {
            _profiles.Insert(Math.Min(1, _profiles.Count), new ColonyPriorityProfile
            {
                Id = EmergencyProfileId,
                Name = "CBP_Profile_Emergency".Translate().Resolve(),
                IsBuiltIn = true
            });
        }
        if (!_profiles.Any(p => string.Equals(p.Id, CustomProfileId, StringComparison.Ordinal)))
        {
            _profiles.Insert(Math.Min(2, _profiles.Count), new ColonyPriorityProfile
            {
                Id = CustomProfileId,
                Name = "CBP_Profile_Custom".Translate().Resolve(),
                IsBuiltIn = true
            });
        }

        if (string.IsNullOrEmpty(_activeProfileId) ||
            _profiles.All(p => !string.Equals(p.Id, _activeProfileId, StringComparison.Ordinal)))
        {
            _activeProfileId = DefaultProfileId;
        }
    }

    public static string GetPawnKey(Pawn pawn) => pawn.GetUniqueLoadID();

    public static IEnumerable<Pawn> GetAllPlayerColonists()
    {
        if (Find.CurrentMap != null)
        {
            foreach (var p in Find.CurrentMap.mapPawns.FreeColonists)
            {
                yield return p;
            }
            if (ModsConfig.IdeologyActive)
            {
                foreach (var s in Find.CurrentMap.mapPawns.SlavesOfColonySpawned)
                {
                    yield return s;
                }
            }
        }
        else if (PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists != null)
        {
            foreach (var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
            {
                yield return p;
            }
        }
    }

    public static IEnumerable<Pawn> GetAllPlayerColonistsAllMaps()
    {
        var seen = new HashSet<int>();
        if (Find.Maps != null)
        {
            foreach (var map in Find.Maps)
            {
                if (map?.mapPawns == null) continue;
                foreach (var p in map.mapPawns.FreeColonists)
                {
                    if (p != null && seen.Add(p.thingIDNumber)) yield return p;
                }
                if (ModsConfig.IdeologyActive)
                {
                    foreach (var s in map.mapPawns.SlavesOfColonySpawned)
                    {
                        if (s != null && seen.Add(s.thingIDNumber)) yield return s;
                    }
                }
            }
        }
        if (PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists != null)
        {
            foreach (var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
            {
                if (p != null && seen.Add(p.thingIDNumber)) yield return p;
            }
        }
    }

    public static void MarkPawnWorkDirty(Pawn pawn)
    {
        if (pawn.workSettings == null) return;
        WorkGiversDirtyField?.SetValue(pawn.workSettings, true);
    }

    public static void MarkAllColonistsWorkDirty()
    {
        foreach (var pawn in GetAllPlayerColonistsAllMaps())
        {
            MarkPawnWorkDirty(pawn);
        }
    }
}
