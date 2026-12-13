using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ChooseBestPriority;

/// <summary>
/// Harmony patches for Pawn_WorkSettings, JobGiver_Work, and AreaManager:
/// - Uses zero-allocation cached sorted WorkGiver entries per pawn.
/// - Enforces 1-9 per-subtask priorities, individual group/subtask order, and optional per-subtask Area filtering
///   (filtering only the task target location, never restricting the pawn globally).
/// </summary>
[HarmonyPatch(typeof(Pawn_WorkSettings), "CacheWorkGiversInOrder")]
internal static class Patch_Pawn_WorkSettings_CacheWorkGiversInOrder
{
    private static readonly FieldInfo? PawnField =
        AccessTools.Field(typeof(Pawn_WorkSettings), "pawn");
    private static readonly FieldInfo? EmergListField =
        AccessTools.Field(typeof(Pawn_WorkSettings), "workGiversInOrderEmerg");
    private static readonly FieldInfo? NormalListField =
        AccessTools.Field(typeof(Pawn_WorkSettings), "workGiversInOrderNormal");
    private static readonly FieldInfo? DirtyField =
        AccessTools.Field(typeof(Pawn_WorkSettings), "workGiversDirty");

    [HarmonyPriority(Priority.First)]
    public static bool Prefix(Pawn_WorkSettings __instance)
    {
        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp == null || !comp.AdvancedModeEnabled) return true;

        var pawn = PawnField?.GetValue(__instance) as Pawn;
        if (pawn == null || !comp.IsAdvancedActiveFor(pawn)) return true;

        var emerg = EmergListField?.GetValue(__instance) as List<WorkGiver>;
        var normal = NormalListField?.GetValue(__instance) as List<WorkGiver>;
        if (emerg == null || normal == null) return true;

        comp.InvalidatePawnRuntimeCache(pawn);
        var cache = comp.GetOrBuildRuntimeCache(pawn);

        emerg.Clear();
        for (var i = 0; i < cache.Emergency.Length; i++)
        {
            emerg.Add(cache.Emergency[i].Worker);
        }

        normal.Clear();
        for (var i = 0; i < cache.Normal.Length; i++)
        {
            normal.Add(cache.Normal[i].Worker);
        }

        DirtyField?.SetValue(__instance, false);
        return false;
    }
}

[HarmonyPatch(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.WorkIsActive))]
internal static class Patch_Pawn_WorkSettings_WorkIsActive
{
    private static readonly FieldInfo? PawnField =
        AccessTools.Field(typeof(Pawn_WorkSettings), "pawn");

    [HarmonyPriority(Priority.Last)]
    public static void Postfix(Pawn_WorkSettings __instance, WorkTypeDef w, ref bool __result)
    {
        if (w == null) return;
        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp == null || !comp.AdvancedModeEnabled) return;

        var pawn = PawnField?.GetValue(__instance) as Pawn;
        if (pawn == null || !comp.IsAdvancedActiveFor(pawn)) return;

        if (pawn.WorkTypeIsDisabled(w))
        {
            __result = false;
            return;
        }

        var cache = comp.GetOrBuildRuntimeCache(pawn);
        for (var i = 0; i < cache.Emergency.Length; i++)
        {
            if (cache.Emergency[i].Def.workType == w)
            {
                __result = true;
                return;
            }
        }
        for (var i = 0; i < cache.Normal.Length; i++)
        {
            if (cache.Normal[i].Def.workType == w)
            {
                __result = true;
                return;
            }
        }
        __result = false;
    }
}

[HarmonyPatch(typeof(AreaManager), "NotifyEveryoneAreaRemoved")]
internal static class Patch_AreaManager_NotifyRemoved
{
    public static void Postfix(Area area)
    {
        GameComponent_AdvancedPriorities.Instance?.InvalidateCachesForMap(area?.Map);
    }
}

[HarmonyPatch(typeof(AreaManager), nameof(AreaManager.TryMakeNewAllowed))]
internal static class Patch_AreaManager_TryMakeNewAllowed
{
    public static void Postfix(bool __result, Area_Allowed area)
    {
        if (__result && area != null)
        {
            GameComponent_AdvancedPriorities.Instance?.InvalidateCachesForMap(area.Map);
        }
    }
}

[HarmonyPatch(typeof(AreaManager), nameof(AreaManager.Notify_MapRemoved))]
internal static class Patch_AreaManager_NotifyMapRemoved
{
    public static void Postfix()
    {
        GameComponent_AdvancedPriorities.Instance?.InvalidateAllRuntimeCaches();
    }
}

[HarmonyPatch(typeof(JobGiver_Work), nameof(JobGiver_Work.TryIssueJobPackage))]
internal static class Patch_JobGiver_Work_TryIssueJobPackage
{
    private static readonly Func<JobGiver_Work, Pawn, WorkGiver, bool>? PawnCanUseWorkGiverDelegate =
        CreatePawnCanUseDelegate();

    private static readonly Func<JobGiver_Work, Pawn, WorkGiver, IntVec3, Job?>? GiverTryGiveJobPrioritizedDelegate =
        CreateTryGivePrioritizedDelegate();

    private static Func<JobGiver_Work, Pawn, WorkGiver, bool>? CreatePawnCanUseDelegate()
    {
        var mi = AccessTools.Method(typeof(JobGiver_Work), "PawnCanUseWorkGiver", new[] { typeof(Pawn), typeof(WorkGiver) });
        return mi != null ? AccessTools.MethodDelegate<Func<JobGiver_Work, Pawn, WorkGiver, bool>>(mi) : null;
    }

    private static Func<JobGiver_Work, Pawn, WorkGiver, IntVec3, Job?>? CreateTryGivePrioritizedDelegate()
    {
        var mi = AccessTools.Method(typeof(JobGiver_Work), "GiverTryGiveJobPrioritized", new[] { typeof(Pawn), typeof(WorkGiver), typeof(IntVec3) });
        return mi != null ? AccessTools.MethodDelegate<Func<JobGiver_Work, Pawn, WorkGiver, IntVec3, Job?>>(mi) : null;
    }

    [HarmonyPriority(Priority.First)]
    public static bool Prefix(JobGiver_Work __instance, Pawn pawn, JobIssueParams jobParams, ref ThinkResult __result)
    {
        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp == null || !comp.IsAdvancedActiveFor(pawn))
        {
            return true; // Run vanilla
        }

        if (pawn.workSettings == null || !pawn.workSettings.Initialized || pawn.Map == null)
        {
            __result = ThinkResult.NoJob;
            return false;
        }

        if (__instance.emergency && pawn.mindState != null && pawn.mindState.priorityWork != null && pawn.mindState.priorityWork.IsPrioritized)
        {
            var pWork = pawn.mindState.priorityWork;
            var pWorker = pWork.WorkGiver?.Worker;
            if (pWorker != null && CanUseWorkGiver(__instance, pawn, pWorker))
            {
                var prioJob = TryGivePrioritized(__instance, pawn, pWorker, pWork.Cell);
                if (prioJob != null)
                {
                    __result = new ThinkResult(prioJob, __instance, pWork.WorkGiver!.tagToGive, fromQueue: false);
                    return false;
                }
            }
        }

        // O(1) zero-allocation lookup from pre-sorted per-pawn runtime cache
        var entries = comp.GetRuntimeWorkEntries(pawn, __instance.emergency);
        if (entries.Length == 0)
        {
            __result = ThinkResult.NoJob;
            return false;
        }

        var map = pawn.Map;
        for (var i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            var giver = entry.Worker;
            if (!CanUseWorkGiver(__instance, pawn, giver)) continue;

            var area = entry.Area;
            if (area != null && area.Map != map)
            {
                area = null;
            }

            try
            {
                var nonScanJob = giver.NonScanJob(pawn);
                if (nonScanJob != null)
                {
                    if (area == null || !nonScanJob.targetA.IsValid || IsTargetInArea(nonScanJob.targetA, area, map))
                    {
                        __result = new ThinkResult(nonScanJob, __instance, entry.Def.tagToGive, fromQueue: false);
                        return false;
                    }
                }

                if (giver is WorkGiver_Scanner scanner)
                {
                    var scanJob = FindJobForScanner(pawn, map, scanner, area);
                    if (scanJob != null)
                    {
                        __result = new ThinkResult(scanJob, __instance, entry.Def.tagToGive, fromQueue: false);
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.ErrorOnce(
                    $"[ChooseBestPriority] WorkGiver {entry.Def.defName} threw for {pawn.LabelShort}: {ex.Message}",
                    entry.Def.defName.GetHashCode());
            }
        }

        __result = ThinkResult.NoJob;
        return false;
    }

    private static bool CanUseWorkGiver(JobGiver_Work instance, Pawn pawn, WorkGiver giver)
    {
        if (PawnCanUseWorkGiverDelegate != null)
        {
            return PawnCanUseWorkGiverDelegate(instance, pawn, giver);
        }

        if (!giver.def.nonColonistsCanDo && !pawn.IsColonist) return false;
        if (giver.def.workType != null && pawn.WorkTypeIsDisabled(giver.def.workType)) return false;
        if (giver.MissingRequiredCapacity(pawn) != null) return false;
        return !giver.ShouldSkip(pawn, forced: false);
    }

    private static Job? TryGivePrioritized(JobGiver_Work instance, Pawn pawn, WorkGiver giver, IntVec3 cell)
    {
        if (GiverTryGiveJobPrioritizedDelegate != null)
        {
            return GiverTryGiveJobPrioritizedDelegate(instance, pawn, giver, cell);
        }
        return null;
    }

    private static Job? FindJobForScanner(Pawn pawn, Map map, WorkGiver_Scanner scanner, Area? area)
    {
        var maxDanger = scanner.MaxPathDanger(pawn);
        var traverseParms = TraverseParms.For(pawn, maxDanger);

        if (scanner.def.scanThings)
        {
            Predicate<Thing> validator = area == null
                ? t => t != null && !t.IsForbidden(pawn) && scanner.HasJobOnThing(pawn, t, forced: false)
                : t => t != null && !t.IsForbidden(pawn) && IsThingInArea(t, area, map) && scanner.HasJobOnThing(pawn, t, forced: false);

            Func<Thing, float>? priorityGetter = scanner.Prioritized
                ? (Thing t) => scanner.GetPriority(pawn, t)
                : null;

            Thing? targetThing = null;
            var globalThings = scanner.PotentialWorkThingsGlobal(pawn);
            if (globalThings != null)
            {
                if (scanner.AllowUnreachable)
                {
                    targetThing = GenClosest.ClosestThing_Global(
                        pawn.Position,
                        globalThings,
                        9999f,
                        validator,
                        priorityGetter);
                }
                else
                {
                    targetThing = GenClosest.ClosestThing_Global_Reachable(
                        pawn.Position,
                        map,
                        globalThings,
                        scanner.PathEndMode,
                        traverseParms,
                        9999f,
                        validator,
                        priorityGetter);
                }
            }
            else if (!scanner.AllowUnreachable)
            {
                var maxRegions = scanner.MaxRegionsToScanBeforeGlobalSearch;
                targetThing = GenClosest.ClosestThingReachable(
                    pawn.Position,
                    map,
                    scanner.PotentialWorkThingRequest,
                    scanner.PathEndMode,
                    traverseParms,
                    9999f,
                    validator,
                    null,
                    0,
                    maxRegions,
                    forceAllowGlobalSearch: maxRegions < 0,
                    RegionType.Set_Passable,
                    ignoreEntirelyForbiddenRegions: false);
            }
            else
            {
                var candidates = map.listerThings.ThingsMatching(scanner.PotentialWorkThingRequest);
                if (candidates != null && candidates.Count > 0)
                {
                    targetThing = GenClosest.ClosestThing_Global(
                        pawn.Position,
                        candidates,
                        9999f,
                        validator,
                        priorityGetter);
                }
            }

            if (targetThing != null)
            {
                var job = scanner.JobOnThing(pawn, targetThing, forced: false);
                if (job != null) return job;
            }
        }

        if (scanner.def.scanCells)
        {
            var cells = scanner.PotentialWorkCellsGlobal(pawn);
            if (cells != null)
            {
                var bestCell = IntVec3.Invalid;
                var bestDistSq = float.MaxValue;
                var bestCellPrio = float.MinValue;
                var prioritized = scanner.Prioritized;

                foreach (var cell in cells)
                {
                    if (!cell.InBounds(map)) continue;
                    if (area != null && !area[cell]) continue;
                    if (cell.IsForbidden(pawn)) continue;
                    if (!scanner.HasJobOnCell(pawn, cell, forced: false)) continue;
                    if (!scanner.AllowUnreachable && !pawn.CanReach(cell, scanner.PathEndMode, maxDanger)) continue;

                    var distSq = (float)(cell - pawn.Position).LengthHorizontalSquared;
                    var cellPrio = prioritized ? scanner.GetPriority(pawn, cell) : 0f;

                    if (!bestCell.IsValid ||
                        (prioritized && cellPrio > bestCellPrio) ||
                        ((!prioritized || Mathf.Approximately(cellPrio, bestCellPrio)) && distSq < bestDistSq))
                    {
                        bestCell = cell;
                        bestDistSq = distSq;
                        bestCellPrio = cellPrio;
                    }
                }

                if (bestCell.IsValid)
                {
                    var job = scanner.JobOnCell(pawn, bestCell, forced: false);
                    if (job != null) return job;
                }
            }
        }

        return null;
    }

    private static bool IsTargetInArea(LocalTargetInfo target, Area area, Map map)
    {
        if (target.HasThing && target.Thing != null)
        {
            return IsThingInArea(target.Thing, area, map);
        }
        var cell = target.Cell;
        return cell.InBounds(map) && area[cell];
    }

    private static bool IsThingInArea(Thing t, Area area, Map map)
    {
        var pos = t.Position;
        if (!pos.InBounds(map)) return false;
        if (area[pos]) return true;

        if (t.def.size.x > 1 || t.def.size.z > 1)
        {
            foreach (var c in t.OccupiedRect())
            {
                if (c.InBounds(map) && area[c]) return true;
            }
        }
        return false;
    }
}
