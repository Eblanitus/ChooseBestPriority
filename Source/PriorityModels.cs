using RimWorld;
using Verse;

namespace ChooseBestPriority;

/// <summary>
/// Per-pawn configuration inside a colony priority profile.
/// Stores subtask priorities (0 = disabled, 1..9 = active), custom group order,
/// and custom subtask order within each group, all keyed by defName for mod safety.
/// </summary>
public sealed class PawnPriorityConfig : IExposable
{
    public string PawnId = string.Empty;

    /// <summary>WorkGiverDef.defName -> priority (0..9).</summary>
    public Dictionary<string, int> SubtaskPriorities = new(StringComparer.Ordinal);

    /// <summary>Ordered group ID list defining top-to-bottom group priority tie-breaking.</summary>
    public List<string> GroupOrder = new();

    /// <summary>Group ID -> ordered WorkGiverDef.defName list within that group.</summary>
    public Dictionary<string, List<string>> SubtaskOrderByGroup = new(StringComparer.Ordinal);

    /// <summary>WorkGiverDef.defName -> Area.GetUniqueLoadID() (omitted/empty = all areas).</summary>
    public Dictionary<string, string> SubtaskAreas = new(StringComparer.Ordinal);

    // Scribe helper lists for SubtaskOrderByGroup
    private List<string>? _scribeGroupKeys;
    private List<SubtaskOrderList>? _scribeGroupValues;

    public void ExposeData()
    {
        Scribe_Values.Look(ref PawnId, "pawnId", string.Empty);
        Scribe_Collections.Look(ref SubtaskPriorities, "subtaskPriorities", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref GroupOrder, "groupOrder", LookMode.Value);
        Scribe_Collections.Look(ref SubtaskAreas, "subtaskAreas", LookMode.Value, LookMode.Value);

        if (Scribe.mode == LoadSaveMode.Saving)
        {
            _scribeGroupKeys = new List<string>(SubtaskOrderByGroup.Count);
            _scribeGroupValues = new List<SubtaskOrderList>(SubtaskOrderByGroup.Count);
            foreach (var kv in SubtaskOrderByGroup)
            {
                _scribeGroupKeys.Add(kv.Key);
                _scribeGroupValues.Add(new SubtaskOrderList { Items = new List<string>(kv.Value) });
            }
        }

        Scribe_Collections.Look(ref _scribeGroupKeys, "subtaskOrderKeys", LookMode.Value);
        Scribe_Collections.Look(ref _scribeGroupValues, "subtaskOrderValues", LookMode.Deep);

        if (Scribe.mode == LoadSaveMode.LoadingVars || Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            SubtaskPriorities ??= new Dictionary<string, int>(StringComparer.Ordinal);
            GroupOrder ??= new List<string>();
            SubtaskAreas ??= new Dictionary<string, string>(StringComparer.Ordinal);
            SubtaskOrderByGroup = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            if (_scribeGroupKeys != null && _scribeGroupValues != null)
            {
                var count = Math.Min(_scribeGroupKeys.Count, _scribeGroupValues.Count);
                for (var i = 0; i < count; i++)
                {
                    var k = _scribeGroupKeys[i];
                    var v = _scribeGroupValues[i]?.Items;
                    if (!string.IsNullOrEmpty(k) && v != null)
                    {
                        SubtaskOrderByGroup[k] = v;
                    }
                }
            }
        }

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            _scribeGroupKeys = null;
            _scribeGroupValues = null;
        }
    }

    public PawnPriorityConfig CloneFor(string targetPawnId)
    {
        var copy = new PawnPriorityConfig
        {
            PawnId = targetPawnId,
            SubtaskPriorities = new Dictionary<string, int>(SubtaskPriorities, StringComparer.Ordinal),
            GroupOrder = new List<string>(GroupOrder),
            SubtaskOrderByGroup = new Dictionary<string, List<string>>(StringComparer.Ordinal),
            SubtaskAreas = new Dictionary<string, string>(SubtaskAreas, StringComparer.Ordinal)
        };
        foreach (var kv in SubtaskOrderByGroup)
        {
            copy.SubtaskOrderByGroup[kv.Key] = new List<string>(kv.Value);
        }
        return copy;
    }

    public string? GetSubtaskAreaId(string workGiverDefName)
    {
        if (SubtaskAreas.TryGetValue(workGiverDefName, out var areaId) && !string.IsNullOrEmpty(areaId))
        {
            return areaId;
        }
        return null;
    }

    public void SetSubtaskAreaId(string workGiverDefName, string? areaId)
    {
        if (string.IsNullOrEmpty(areaId))
        {
            SubtaskAreas.Remove(workGiverDefName);
        }
        else
        {
            SubtaskAreas[workGiverDefName] = areaId;
        }
    }

    public int GetSubtaskPriority(string workGiverDefName, int fallback = 0)
    {
        if (SubtaskPriorities.TryGetValue(workGiverDefName, out var prio))
        {
            return Math.Clamp(prio, 0, 9);
        }
        return Math.Clamp(fallback, 0, 9);
    }

    public void SetSubtaskPriority(string workGiverDefName, int priority)
    {
        SubtaskPriorities[workGiverDefName] = Math.Clamp(priority, 0, 9);
    }
}

public sealed class SubtaskOrderList : IExposable
{
    public List<string> Items = new();

    public void ExposeData()
    {
        Scribe_Collections.Look(ref Items, "items", LookMode.Value);
        Items ??= new List<string>();
    }
}

/// <summary>
/// Colony-wide priority profile containing per-pawn priority configurations.
/// </summary>
public sealed class ColonyPriorityProfile : IExposable
{
    public string Id = string.Empty;
    public string Name = string.Empty;
    public bool IsBuiltIn;
    public List<PawnPriorityConfig> Pawns = new();

    private Dictionary<string, PawnPriorityConfig>? _byPawnId;

    public void ExposeData()
    {
        Scribe_Values.Look(ref Id, "id", string.Empty);
        Scribe_Values.Look(ref Name, "name", string.Empty);
        Scribe_Values.Look(ref IsBuiltIn, "isBuiltIn", false);
        Scribe_Collections.Look(ref Pawns, "pawns", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.LoadingVars || Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            Pawns ??= new List<PawnPriorityConfig>();
            Pawns.RemoveAll(p => p == null);
            _byPawnId = null;
        }
    }

    public void ClearPawns()
    {
        Pawns.Clear();
        _byPawnId?.Clear();
    }

    public PawnPriorityConfig? FindPawnConfig(string pawnId)
    {
        RebuildIndexIfNeeded();
        return _byPawnId!.TryGetValue(pawnId, out var cfg) ? cfg : null;
    }

    public void UpsertPawnConfig(PawnPriorityConfig config)
    {
        RebuildIndexIfNeeded();
        if (_byPawnId!.TryGetValue(config.PawnId, out var existing))
        {
            var idx = Pawns.IndexOf(existing);
            if (idx >= 0) Pawns[idx] = config;
            else Pawns.Add(config);
        }
        else
        {
            Pawns.Add(config);
        }
        _byPawnId[config.PawnId] = config;
    }

    public ColonyPriorityProfile Clone(string newId, string newName, bool isBuiltIn = false)
    {
        var clone = new ColonyPriorityProfile
        {
            Id = newId,
            Name = newName,
            IsBuiltIn = isBuiltIn,
            Pawns = new List<PawnPriorityConfig>(Pawns.Count)
        };
        foreach (var p in Pawns)
        {
            clone.Pawns.Add(p.CloneFor(p.PawnId));
        }
        return clone;
    }

    private void RebuildIndexIfNeeded()
    {
        if (_byPawnId != null) return;
        _byPawnId = new Dictionary<string, PawnPriorityConfig>(StringComparer.Ordinal);
        foreach (var p in Pawns)
        {
            if (p != null && !string.IsNullOrEmpty(p.PawnId))
            {
                _byPawnId[p.PawnId] = p;
            }
        }
    }
}

/// <summary>
/// User-saved or built-in role preset for a single pawn (by WorkTypeDef.defName -> 0..9).
/// </summary>
public sealed class PawnRolePreset : IExposable
{
    public string Id = string.Empty;
    public string Name = string.Empty;
    public bool IsBuiltIn;
    public Dictionary<string, int> GroupPriorities = new(StringComparer.Ordinal);

    public void ExposeData()
    {
        Scribe_Values.Look(ref Id, "id", string.Empty);
        Scribe_Values.Look(ref Name, "name", string.Empty);
        Scribe_Values.Look(ref IsBuiltIn, "isBuiltIn", false);
        Scribe_Collections.Look(ref GroupPriorities, "groupPriorities", LookMode.Value, LookMode.Value);
        GroupPriorities ??= new Dictionary<string, int>(StringComparer.Ordinal);
    }
}

/// <summary>
/// Runtime descriptor for one of the 13 unified work groups (or an auto-detected modded group).
/// Groups multiple vanilla/DLC WorkTypeDefs under one clean UI group while keeping underlying WorkGiverDefs intact.
/// </summary>
public sealed class PriorityWorkGroupDef
{
    public string Id { get; }
    public string Label { get; }
    public List<WorkTypeDef> WorkTypes { get; }
    public List<WorkGiverDef> WorkGivers { get; }
    public SkillDef? PrimarySkill { get; }
    public bool IsModGroup { get; }

    public PriorityWorkGroupDef(
        string id,
        string label,
        List<WorkTypeDef> workTypes,
        List<WorkGiverDef> workGivers,
        SkillDef? primarySkill,
        bool isModGroup = false)
    {
        Id = id;
        Label = label;
        WorkTypes = workTypes;
        WorkGivers = workGivers;
        PrimarySkill = primarySkill;
        IsModGroup = isModGroup;
    }

    public bool IsCompletelyDisabledFor(Pawn pawn)
    {
        for (var i = 0; i < WorkTypes.Count; i++)
        {
            if (!pawn.WorkTypeIsDisabled(WorkTypes[i]))
            {
                return false;
            }
        }
        return true;
    }
}

/// <summary>
/// Snapshot of a blind-spot warning for critical colony work.
/// </summary>
public readonly struct CriticalWorkBlindSpot
{
    public readonly string WorkTypeDefName;
    public readonly string Label;
    public readonly string Reason;

    public CriticalWorkBlindSpot(string workTypeDefName, string label, string reason)
    {
        WorkTypeDefName = workTypeDefName;
        Label = label;
        Reason = reason;
    }
}
