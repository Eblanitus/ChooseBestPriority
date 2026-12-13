using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ChooseBestPriority;

/// <summary>
/// Harmony patches for the vanilla Work tab (MainTabWindow_Work):
/// - Adds a clean "Режим: Ванила | CBP" toggle next to "Ручные приоритеты".
/// - In "Ванила" mode: standard 1-4 table + mouse wheel, cross-highlight, and column header shift.
/// - In "CBP" mode: darkens and blocks the vanilla table with a clear banner and button
///   "Открыть продвинутый режим", while keeping the top "Ванила | CBP" switcher accessible.
/// </summary>
internal static class WorkTabCompat
{
    internal static readonly Type? WorkTabWindowType = AccessTools.TypeByName("WorkTab.MainTabWindow_WorkTab");
    internal static bool IsWorkTabLoaded => WorkTabWindowType != null;
}

internal static class WorkTabHoverState
{
    public static bool IsInWorkTab;
    public static Pawn? ActivePawn;
    public static WorkTypeDef? ActiveWorkType;
    public static Pawn? NextPawn;
    public static WorkTypeDef? NextWorkType;

    public static void Reset()
    {
        IsInWorkTab = false;
        ActivePawn = null;
        ActiveWorkType = null;
        NextPawn = null;
        NextWorkType = null;
    }
}

[HarmonyPatch(typeof(MainTabWindow_Work), nameof(MainTabWindow_Work.DoWindowContents))]
internal static class Patch_MainTabWindow_Work_DoWindowContents
{
    private static readonly Func<MainTabWindow_Work, float>? ExtraTopSpaceGetter = CreateExtraTopSpaceGetter();

    private static readonly Color OverlayBackdrop = new(0.055f, 0.063f, 0.074f, 0.92f);
    private static readonly Color TitleColor = PriorityUiSkin.TextPrimary;
    private static readonly Color SubColor = PriorityUiSkin.TextSecondary;

    private static Func<MainTabWindow_Work, float>? CreateExtraTopSpaceGetter()
    {
        var mi = AccessTools.PropertyGetter(typeof(MainTabWindow_Work), "ExtraTopSpace");
        return mi != null ? AccessTools.MethodDelegate<Func<MainTabWindow_Work, float>>(mi) : null;
    }

    [HarmonyPriority(Priority.Last)]
    public static void Prefix(MainTabWindow_Work __instance, Rect rect, ref Vector2 __state)
    {
        WorkTabHoverState.IsInWorkTab = true;
        __state = Event.current.mousePosition;

        if (Event.current.type == EventType.Layout)
        {
            WorkTabHoverState.ActivePawn = WorkTabHoverState.NextPawn;
            WorkTabHoverState.ActiveWorkType = WorkTabHoverState.NextWorkType;
            WorkTabHoverState.NextPawn = null;
            WorkTabHoverState.NextWorkType = null;
        }

        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp != null && comp.AdvancedModeEnabled)
        {
            var overlayRect = GetOverlayRect(__instance, rect);
            if (overlayRect.Contains(__state))
            {
                // Shield the underlying vanilla PawnTable from hover, clicks, and wheel events
                Event.current.mousePosition = new Vector2(-9999f, -9999f);
            }
        }
    }

    [HarmonyPriority(Priority.Last)]
    public static void Postfix(MainTabWindow_Work __instance, Rect rect, Vector2 __state)
    {
        Event.current.mousePosition = __state;
        WorkTabHoverState.IsInWorkTab = false;

        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp == null || !comp.AdvancedModeEnabled) return;

        var overlayRect = GetOverlayRect(__instance, rect);
        DrawBlockingOverlay(overlayRect, comp, __state);
    }

    public static void Finalizer(Vector2 __state)
    {
        if (Event.current != null)
        {
            Event.current.mousePosition = __state;
        }
        WorkTabHoverState.IsInWorkTab = false;
    }

    internal static void DrawBlockingOverlay(Rect overlayRect, GameComponent_AdvancedPriorities comp, Vector2 originalMousePos)
    {
        if (overlayRect.height <= 20f) return;

        Widgets.DrawBoxSolid(overlayRect, OverlayBackdrop);

        var cardW = Mathf.Min(580f, overlayRect.width - 32f);
        const float cardH = 148f;
        var cardRect = new Rect(
            overlayRect.center.x - cardW * 0.5f,
            overlayRect.center.y - cardH * 0.5f,
            cardW,
            cardH);

        PriorityUiSkin.DrawWindowFrame(cardRect);

        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        var prevColor = GUI.color;

        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = TitleColor;
        Widgets.Label(
            new Rect(cardRect.x + 16f, cardRect.y + 18f, cardRect.width - 32f, 32f),
            "CBP_Overlay_Title".Translate());

        Text.Font = GameFont.Small;
        GUI.color = SubColor;
        Widgets.Label(
            new Rect(cardRect.x + 16f, cardRect.y + 52f, cardRect.width - 32f, 24f),
            "CBP_Overlay_Subtitle".Translate());

        GUI.color = Color.white;
        var btnW = Mathf.Min(270f, cardRect.width - 40f);
        var btnRect = new Rect(cardRect.center.x - btnW * 0.5f, cardRect.y + 92f, btnW, 34f);
        if (PriorityUiSkin.PrimaryButton(btnRect, "CBP_Overlay_OpenButton".Translate()))
        {
            Patch_MainTabWindow_Work_Checkbox.OpenAdvancedWindow();
        }

        GUI.color = prevColor;
        Text.Font = prevFont;
        Text.Anchor = prevAnchor;

        if (Event.current.isMouse && overlayRect.Contains(originalMousePos) &&
            Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout)
        {
            Event.current.Use();
        }
    }

    private static Rect GetOverlayRect(MainTabWindow_Work instance, Rect rect)
    {
        var extraTop = ExtraTopSpaceGetter != null ? ExtraTopSpaceGetter(instance) : 40f;
        var top = Mathf.Max(rect.y + 38f, rect.y + extraTop);
        return new Rect(rect.x, top, rect.width, Mathf.Max(0f, rect.yMax - top));
    }
}

[HarmonyPatch(typeof(MainTabWindow_Work), "DoManualPrioritiesCheckbox")]
internal static class Patch_MainTabWindow_Work_Checkbox
{
    private static readonly Color LabelColor = PriorityUiSkin.TextSecondary;

    [HarmonyPriority(Priority.Last)]
    public static void Postfix()
    {
        DrawModeBar(165f);
    }

    internal static void DrawModeBar(float startX = 165f)
    {
        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp == null) return;

        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        var prevColor = GUI.color;
        Text.Font = GameFont.Small;

        var curX = startX;
        var modeLabel = "CBP_Mode_Label".Translate().Resolve();
        var modeLabelW = Text.CalcSize(modeLabel).x + 6f;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = LabelColor;
        Widgets.Label(new Rect(curX, 5f, modeLabelW, 30f), modeLabel);
        GUI.color = Color.white;
        curX += modeLabelW + 4f;

        var isAdvanced = comp.AdvancedModeEnabled;

        var toggleRect = new Rect(curX, 7f, 136f, 26f);
        var toggled = PriorityUiSkin.SegmentedToggle(
            toggleRect,
            "CBP_Mode_Vanilla".Translate().Resolve(),
            "CBP_Mode_CBP".Translate().Resolve(),
            rightSelected: isAdvanced,
            leftTip: "CBP_Mode_VanillaTip".Translate().Resolve(),
            rightTip: "CBP_Mode_CBPTip".Translate().Resolve());
        if (toggled == 0 && isAdvanced)
        {
            comp.SetAdvancedModeEnabled(false);
            SoundDefOf.Click.PlayOneShotOnCamera();
        }
        else if (toggled == 1)
        {
            if (!isAdvanced)
            {
                comp.SetAdvancedModeEnabled(true);
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            OpenAdvancedWindow();
        }

        GUI.color = prevColor;
        Text.Font = prevFont;
        Text.Anchor = prevAnchor;
    }

    public static void OpenAdvancedWindow()
    {
        if (Find.WindowStack.IsOpen<Window_AdvancedPriorities>()) return;
        Find.WindowStack.Add(new Window_AdvancedPriorities());
    }
}

[HarmonyPatch]
internal static class Patch_WorkTab_MainTabWindow_WorkTab_DoWindowContents
{
    static bool Prepare() => WorkTabCompat.WorkTabWindowType != null;

    static MethodBase? TargetMethod() =>
        AccessTools.Method(WorkTabCompat.WorkTabWindowType, "DoWindowContents", new[] { typeof(Rect) });

    [HarmonyPriority(Priority.First)]
    public static void Prefix(Window __instance, Rect rect, ref Vector2 __state)
    {
        __state = Event.current.mousePosition;

        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp != null && comp.AdvancedModeEnabled)
        {
            var overlayRect = GetOverlayRect(rect);
            if (overlayRect.Contains(__state))
            {
                Event.current.mousePosition = new Vector2(-9999f, -9999f);
            }
        }
    }

    [HarmonyPriority(Priority.Last)]
    public static void Postfix(Window __instance, Rect rect, Vector2 __state)
    {
        Event.current.mousePosition = __state;

        Patch_MainTabWindow_Work_Checkbox.DrawModeBar(165f);

        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp == null || !comp.AdvancedModeEnabled) return;

        var overlayRect = GetOverlayRect(rect);
        Patch_MainTabWindow_Work_DoWindowContents.DrawBlockingOverlay(overlayRect, comp, __state);
    }

    public static void Finalizer(Vector2 __state)
    {
        if (Event.current != null)
        {
            Event.current.mousePosition = __state;
        }
    }

    private static Rect GetOverlayRect(Rect rect)
    {
        var top = rect.y + 40f;
        return new Rect(rect.x, top, rect.width, Mathf.Max(0f, rect.yMax - top));
    }
}

[HarmonyPatch]
internal static class Patch_PawnColumnWorker_CrossHighlight
{
    private static readonly Color RowHighlight = new(1f, 1f, 1f, 0.045f);

    [ThreadStatic]
    private static int _doCellDepth;

    private static IEnumerable<MethodBase> TargetMethods()
    {
        var baseType = typeof(PawnColumnWorker);
        var seen = new HashSet<MethodBase>();
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = AccessTools.GetTypesFromAssembly(asm).ToArray();
            }
            catch
            {
                continue;
            }

            foreach (var type in types)
            {
                if (type == null || type == baseType || type.IsAbstract || type.ContainsGenericParameters || !baseType.IsAssignableFrom(type))
                {
                    continue;
                }

                MethodInfo? method = null;
                try
                {
                    method = type.GetMethod(
                        nameof(PawnColumnWorker.DoCell),
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly,
                        null,
                        new[] { typeof(Rect), typeof(Pawn), typeof(PawnTable) },
                        null);
                }
                catch
                {
                    continue;
                }

                if (method != null && !method.IsAbstract && !method.ContainsGenericParameters && method.GetMethodBody() != null && seen.Add(method))
                {
                    yield return method;
                }
            }
        }
    }

    public static void Prefix(Rect rect, Pawn pawn)
    {
        var outer = _doCellDepth == 0;
        _doCellDepth++;
        if (!outer) return;

        if (!WorkTabHoverState.IsInWorkTab) return;
        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp != null && comp.AdvancedModeEnabled) return;
        if (pawn == null) return;

        if (Mouse.IsOver(rect))
        {
            WorkTabHoverState.NextPawn = pawn;
        }

        if (Event.current.type == EventType.Repaint && WorkTabHoverState.ActivePawn == pawn)
        {
            Widgets.DrawBoxSolid(rect, RowHighlight);
        }
    }

    public static void Finalizer()
    {
        if (_doCellDepth > 0) _doCellDepth--;
    }
}

[HarmonyPatch(typeof(PawnColumnWorker_WorkPriority), nameof(PawnColumnWorker_WorkPriority.DoCell))]
internal static class Patch_PawnColumnWorker_WorkPriority_DoCell
{
    private static readonly Color ColHighlight = new(1f, 1f, 1f, 0.045f);
    private static readonly Color CellHighlight = new(1f, 1f, 1f, 0.07f);

    public static void Prefix(PawnColumnWorker_WorkPriority __instance, Rect rect, Pawn pawn)
    {
        if (!WorkTabHoverState.IsInWorkTab) return;
        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp != null && comp.AdvancedModeEnabled) return;

        var wt = __instance.def?.workType;
        if (wt == null || pawn == null) return;

        if (Mouse.IsOver(rect))
        {
            WorkTabHoverState.NextPawn = pawn;
            WorkTabHoverState.NextWorkType = wt;
        }

        if (Event.current.type == EventType.Repaint)
        {
            var sameCol = WorkTabHoverState.ActiveWorkType == wt;
            var sameRow = WorkTabHoverState.ActivePawn == pawn;
            if (sameCol && sameRow)
            {
                Widgets.DrawBoxSolid(rect, CellHighlight);
            }
            else if (sameCol)
            {
                Widgets.DrawBoxSolid(rect, ColHighlight);
            }
        }
    }

    public static void Postfix(PawnColumnWorker_WorkPriority __instance, Rect rect, Pawn pawn)
    {
        if (!WorkTabHoverState.IsInWorkTab || WorkTabCompat.IsWorkTabLoaded) return;
        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp != null && comp.AdvancedModeEnabled) return;

        var wt = __instance.def?.workType;
        if (wt == null || pawn?.workSettings == null || !pawn.workSettings.Initialized) return;
        if (pawn.WorkTypeIsDisabled(wt)) return;

        if (Event.current.type == EventType.ScrollWheel && Mouse.IsOver(rect))
        {
            var delta = Event.current.delta.y;
            if (Mathf.Abs(delta) < 0.01f) return;

            if (Find.PlaySettings.useWorkPriorities)
            {
                var cur = pawn.workSettings.GetPriority(wt);
                var next = delta < 0f
                    ? (cur <= 0 ? 4 : Math.Max(1, cur - 1))
                    : (cur <= 0 ? 0 : (cur >= 4 ? 0 : cur + 1));

                if (next != cur)
                {
                    pawn.workSettings.SetPriority(wt, next);
                    SoundDefOf.DragSlider.PlayOneShotOnCamera();
                }
            }
            else
            {
                var cur = pawn.workSettings.GetPriority(wt);
                var next = delta < 0f ? 3 : 0;
                if (next != cur)
                {
                    pawn.workSettings.SetPriority(wt, next);
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
            }

            Event.current.Use();
        }
    }
}

[HarmonyPatch(typeof(PawnColumnWorker_WorkPriority), nameof(PawnColumnWorker_WorkPriority.DoHeader))]
internal static class Patch_PawnColumnWorker_WorkPriority_DoHeader
{
    private static readonly Color HeaderColHighlight = new(1f, 1f, 1f, 0.06f);

    public static void Prefix(PawnColumnWorker_WorkPriority __instance, Rect rect, PawnTable table)
    {
        if (!WorkTabHoverState.IsInWorkTab) return;
        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp != null && comp.AdvancedModeEnabled) return;

        var wt = __instance.def?.workType;
        if (wt == null || table == null) return;

        if (Event.current.type == EventType.Repaint && WorkTabHoverState.ActiveWorkType == wt)
        {
            Widgets.DrawBoxSolid(rect, HeaderColHighlight);
        }

        if (WorkTabCompat.IsWorkTabLoaded) return;

        // Handle LMB / RMB column-wide priority shift (hold Ctrl to keep vanilla sort)
        if (Event.current.type == EventType.MouseDown &&
            !Event.current.control &&
            Mouse.IsOver(rect) &&
            (Event.current.button == 0 || Event.current.button == 1))
        {
            var increasePriority = Event.current.button == 0;
            ShiftColumnPriorities(table, wt, increasePriority);
            SoundDefOf.Click.PlayOneShotOnCamera();
            Event.current.Use();
        }
    }

    private static void ShiftColumnPriorities(PawnTable table, WorkTypeDef wt, bool increasePriority)
    {
        var pawns = table.PawnsListForReading;
        if (pawns == null) return;

        foreach (var pawn in pawns)
        {
            if (pawn?.workSettings == null || !pawn.workSettings.Initialized) continue;
            if (pawn.WorkTypeIsDisabled(wt)) continue;

            if (Find.PlaySettings.useWorkPriorities)
            {
                var cur = pawn.workSettings.GetPriority(wt);
                var next = increasePriority
                    ? (cur <= 0 ? 4 : Math.Max(1, cur - 1))
                    : (cur <= 0 ? 0 : (cur >= 4 ? 0 : cur + 1));
                if (next != cur)
                {
                    pawn.workSettings.SetPriority(wt, next);
                }
            }
            else
            {
                var next = increasePriority ? 3 : 0;
                if (pawn.workSettings.GetPriority(wt) != next)
                {
                    pawn.workSettings.SetPriority(wt, next);
                }
            }
        }
    }
}
