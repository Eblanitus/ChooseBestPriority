using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ChooseBestPriority;

/// <summary>
/// Fullscreen advanced work priority editor in flat dark graphite style.
/// Displays the 13 unified work groups (+ any modded WorkTypeDef groups),
/// colony profiles, blind-spot detection, colonist selection,
/// role presets, copy/paste, 1-9 priorities, per-task Area filtering, drag-and-drop ordering,
/// and live procedural hover tooltips.
/// </summary>
public sealed class Window_AdvancedPriorities : Window
{
    private const float HeaderH = 42f;
    private const float ToolbarH = 36f;
    private const float Pad = 10f;
    private const float LeftPanelW = 286f;
    private const float ColHeaderH = 28f;
    private const float GroupRowH = 36f;
    private const float SubtaskRowH = 30f;
    private const float PrioColW = 28f;
    private const float SkillColW = 114f;
    private const float AreaColW = 134f;
    private const float ScrollbarWidth = 13f;
    private const float DragThresholdPx = 5f;

    // Flat dark graphite palette tokens
    private static readonly Color GroupRowBg = new(1f, 1f, 1f, 0.055f);
    private static readonly Color DisabledRowBg = new(0.055f, 0.062f, 0.072f, 0.90f);
    private static readonly Color LineColor = PriorityUiSkin.Divider;
    private static readonly Color SubRowDivider = new(1f, 1f, 1f, 0.045f);
    private static readonly Color TreeLineColor = new(1f, 1f, 1f, 0.14f);
    private static readonly Color TextColor = PriorityUiSkin.TextPrimary;
    private static readonly Color TextDim = PriorityUiSkin.TextSecondary;
    private static readonly Color TextMuted = PriorityUiSkin.TextMuted;
    private static readonly Color EmergencyTagColor = PriorityUiSkin.Danger;

    // Muted dark-red blind-spot banner
    private static readonly Color WarnBg = new(185f / 255f, 52f / 255f, 66f / 255f, 0.22f);
    private static readonly Color WarnBorder = new(220f / 255f, 88f / 255f, 100f / 255f, 0.55f);
    private static readonly Color WarnText = new(1f, 224f / 255f, 228f / 255f, 1f);

    private Pawn? _selectedPawn;
    private string _search = string.Empty;
    private bool _hideDisabled;

    private Vector2 _pawnScroll;
    private Vector2 _presetScroll;
    private Vector2 _workScroll;
    private float _cachedWorkContentHeight = 600f;

    // Drag-and-drop state (in scroll-view coordinates)
    private bool _dragPending;
    private bool _dragActive;
    private bool _dragIsGroup;
    private Vector2 _dragStartPos;
    private PriorityWorkGroupDef? _dragGroup;
    private WorkGiverDef? _dragSubtask;

    // Reused per-frame lists to avoid allocations during UI draw
    private readonly List<(PriorityWorkGroupDef Group, Rect Rect)> _drawnGroupRects = new();
    private readonly List<(WorkGiverDef Wg, Rect Rect)> _drawnSubtaskRects = new();
    private readonly List<PriorityWorkGroupDef> _visibleGroupOrder = new();
    private readonly List<WorkGiverDef> _visibleSubtaskOrder = new();

    public override Vector2 InitialSize => new(
        Mathf.Min(Verse.UI.screenWidth - 24f, 1600f),
        Mathf.Min(Verse.UI.screenHeight - 24f, 960f));

    protected override float Margin => 0f;

    public Window_AdvancedPriorities()
    {
        doCloseX = false;
        doCloseButton = false;
        doWindowBackground = false;
        drawShadow = false;
        draggable = false;
        resizeable = false;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = false;
        layer = WindowLayer.Dialog;
    }

    public override void DoWindowContents(Rect inRect)
    {
        var comp = GameComponent_AdvancedPriorities.Instance;
        if (comp == null)
        {
            Close();
            return;
        }

        PriorityUiSkin.DrawWindowFrame(inRect, fullscreen: true);

        var colonists = GameComponent_AdvancedPriorities.GetAllPlayerColonists()
            .Where(p => p != null && !p.Dead)
            .OrderBy(p => p.LabelShortCap, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (_selectedPawn == null || !colonists.Contains(_selectedPawn))
        {
            _selectedPawn = colonists.FirstOrDefault();
            CancelDrag();
        }

        // 1. Header Bar (Row 1) + Toolbar (Row 2)
        DrawHeaderRow(new Rect(inRect.x, inRect.y, inRect.width, HeaderH), comp, colonists);
        DrawToolbarRow(new Rect(inRect.x + 1f, inRect.y + HeaderH, inRect.width - 2f, ToolbarH), comp);

        // 2. Main Split: Left Pawn List | 1px Divider | Right Work Groups & Subtasks
        var bodyTop = inRect.y + HeaderH + ToolbarH;
        var bodyHeight = Mathf.Max(100f, inRect.yMax - 1f - bodyTop);
        var leftRect = new Rect(inRect.x + 1f, bodyTop, LeftPanelW, bodyHeight);
        var dividerX = leftRect.xMax;
        PriorityUiSkin.DrawVerticalDivider(dividerX, bodyTop, bodyHeight);
        var rightRect = new Rect(dividerX + 1f, bodyTop, inRect.xMax - 1f - (dividerX + 1f), bodyHeight);

        DrawLeftPanel(leftRect, comp, colonists);

        WorkGiverDef? hoveredSubtask = null;
        if (_selectedPawn != null)
        {
            hoveredSubtask = DrawRightPanel(rightRect, comp, _selectedPawn);
        }
        else
        {
            DrawLabel(rightRect, "Нет доступных поселенцев для настройки.", TextAnchor.MiddleCenter, TextDim, GameFont.Medium);
        }

        // Global mouse-up guard so dragging released outside scroll view always terminates cleanly
        if (_dragPending && Event.current.rawType == EventType.MouseUp && Event.current.button == 0)
        {
            CancelDrag();
        }

        // 3. Live Procedural Tooltip (suppressed while dragging)
        if (hoveredSubtask != null && !_dragActive)
        {
            SubtaskTooltipAnimator.DrawHoverTooltip(inRect, hoveredSubtask, _selectedPawn);
        }
    }

    private void DrawHeaderRow(Rect rect, GameComponent_AdvancedPriorities comp, List<Pawn> colonists)
    {
        PriorityUiSkin.DrawHeaderBar(rect);

        var prevFont = Text.Font;
        Text.Font = GameFont.Small;

        var curX = rect.x + 12f;
        const string titleText = "Продвинутые приоритеты";
        var titleW = PriorityUiSkin.MeasureTextWidth(titleText, 14, FontStyle.Bold) + 8f;
        PriorityUiSkin.DrawText(new Rect(curX, rect.y, titleW, rect.height), titleText, 14, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
        curX += titleW + 14f;

        var closeRect = new Rect(rect.xMax - 34f, rect.y + 8f, 26f, 26f);
        if (PriorityUiSkin.CloseButton(closeRect, "Закрыть"))
        {
            Close();
        }

        // Blind-spot indicator between title and close button
        var blindSpots = comp.GetBlindSpots(colonists);
        var blindMaxW = closeRect.x - 14f - curX;
        if (blindMaxW >= 140f)
        {
            var blindRect = new Rect(curX, rect.y + 8f, blindMaxW, 26f);
            if (blindSpots.Count > 0)
            {
                var summary = "⚠ Слепые зоны: " + string.Join(", ", blindSpots.Select(b => b.Label));
                Widgets.DrawBoxSolid(blindRect, WarnBg);
                PriorityUiSkin.DrawOnePixelBorder(blindRect, WarnBorder);
                Widgets.DrawBoxSolid(new Rect(blindRect.x, blindRect.y, 3f, blindRect.height), PriorityUiSkin.Danger);
                PriorityUiSkin.DrawText(
                    new Rect(blindRect.x + 10f, blindRect.y, Mathf.Max(20f, blindRect.width - 16f), blindRect.height),
                    summary,
                    12,
                    FontStyle.Normal,
                    TextAnchor.MiddleLeft,
                    WarnText,
                    ellipsize: true);
                var tip = string.Join("\n", blindSpots.Select(b => $"• {b.Label}: {b.Reason}"));
                TooltipHandler.TipRegion(blindRect, tip);
            }
            else
            {
                PriorityUiSkin.DrawText(
                    blindRect,
                    "✓ Критические задачи закрыты",
                    12,
                    FontStyle.Normal,
                    TextAnchor.MiddleLeft,
                    TextDim,
                    ellipsize: true);
            }
        }

        Text.Font = prevFont;
    }

    private void DrawToolbarRow(Rect rect, GameComponent_AdvancedPriorities comp)
    {
        PriorityUiSkin.DrawSection(rect, bottomBorder: true);

        var prevFont = Text.Font;
        Text.Font = GameFont.Small;

        var rowY = rect.y + 5f;
        const float ctrlH = 26f;

        const float hideW = 126f;
        var collapseW = Mathf.Max(104f, PriorityUiSkin.MeasureTextWidth("Свернуть всё", 12, FontStyle.Normal) + 20f);
        var expandW = Mathf.Max(110f, PriorityUiSkin.MeasureTextWidth("Раскрыть всё", 12, FontStyle.Normal) + 20f);

        var hideRect = new Rect(rect.xMax - 12f - hideW, rowY, hideW, ctrlH);
        PriorityUiSkin.Checkbox(
            hideRect,
            "Скрыть выкл.",
            ref _hideDisabled,
            "Скрыть или показать недоступные для этой пешки работы");

        var collapseRect = new Rect(hideRect.x - 8f - collapseW, rowY, collapseW, ctrlH);
        if (PriorityUiSkin.TacticalButton(collapseRect, "Свернуть всё"))
        {
            comp.CollapseAllGroups();
        }

        var expandRect = new Rect(collapseRect.x - 6f - expandW, rowY, expandW, ctrlH);
        if (PriorityUiSkin.TacticalButton(expandRect, "Раскрыть всё"))
        {
            comp.ExpandAllGroups();
        }

        var searchW = Mathf.Clamp((expandRect.x - rect.x - 24f) * 0.45f, 180f, 300f);
        var searchRect = new Rect(rect.x + 12f, rowY, searchW, ctrlH);
        DrawSearchBox(searchRect);

        Text.Font = prevFont;
    }

    private void DrawSearchBox(Rect rect)
    {
        var hasText = !string.IsNullOrEmpty(_search);
        var inputW = hasText ? Mathf.Max(40f, rect.width - 30f) : rect.width;
        _search = PriorityUiSkin.TextField(
            new Rect(rect.x, rect.y, inputW, rect.height),
            _search,
            "CbpPrioSearch",
            placeholder: "Поиск работы…",
            fontSize: 12);

        if (hasText)
        {
            var clearRect = new Rect(rect.xMax - 26f, rect.y, 26f, rect.height);
            if (PriorityUiSkin.FlatIconButton(clearRect, "×", "Очистить поиск"))
            {
                _search = string.Empty;
            }
        }
    }

    private void DrawLeftPanel(Rect rect, GameComponent_AdvancedPriorities comp, List<Pawn> colonists)
    {
        var headerRect = new Rect(rect.x, rect.y, rect.width, ColHeaderH);
        Widgets.DrawBoxSolid(headerRect, PriorityUiSkin.TableHeaderFill);
        PriorityUiSkin.DrawDivider(headerRect.x, headerRect.yMax - 1f, headerRect.width);
        PriorityUiSkin.DrawText(
            new Rect(headerRect.x + 12f, headerRect.y, headerRect.width - 24f, headerRect.height),
            $"Поселенцы ({colonists.Count})",
            12,
            FontStyle.Bold,
            TextAnchor.MiddleLeft,
            TextColor);

        const float footerH = 200f;
        var listTop = headerRect.yMax;
        var listRect = new Rect(rect.x, listTop, rect.width, Mathf.Max(60f, rect.yMax - listTop - footerH));
        const float rowH = 46f;
        var viewW = Mathf.Max(40f, listRect.width - ScrollbarWidth);
        var viewRect = new Rect(0f, 0f, viewW, colonists.Count * rowH);

        var prevScrollW = UseScrollbarWidth();
        try
        {
            Widgets.BeginScrollView(listRect, ref _pawnScroll, viewRect);
            try
            {
                for (var i = 0; i < colonists.Count; i++)
                {
                    var p = colonists[i];
                    var rowRect = new Rect(0f, i * rowH, viewRect.width, rowH);
                    var isSelected = p == _selectedPawn;
                    var hover = Mouse.IsOver(rowRect);

                    if (isSelected)
                    {
                        Widgets.DrawBoxSolid(rowRect, PriorityUiSkin.RowSelectedFill);
                        Widgets.DrawBoxSolid(new Rect(rowRect.x, rowRect.y + 1f, 2f, rowRect.height - 2f), PriorityUiSkin.RowSelectedStripe);
                    }
                    else if (hover)
                    {
                        Widgets.DrawBoxSolid(rowRect, PriorityUiSkin.RowHoverFill);
                    }
                    else if ((i & 1) == 1)
                    {
                        Widgets.DrawBoxSolid(rowRect, PriorityUiSkin.RowAltFill);
                    }
                    Widgets.DrawBoxSolid(new Rect(0f, rowRect.yMax - 1f, rowRect.width, 1f), SubRowDivider);

                    var portraitRect = new Rect(rowRect.x + 10f, rowRect.y + 6f, 34f, 34f);
                    var tex = PortraitsCache.Get(p, new Vector2(34f, 34f), Rot4.South);
                    if (tex != null)
                    {
                        GUI.DrawTexture(portraitRect, tex, ScaleMode.ScaleToFit);
                    }

                    var textX = portraitRect.xMax + 8f;
                    var textW = Mathf.Max(40f, rowRect.width - textX - 8f);
                    PriorityUiSkin.DrawText(
                        new Rect(textX, rowRect.y + 5f, textW, 19f),
                        p.LabelShortCap,
                        12,
                        isSelected ? FontStyle.Bold : FontStyle.Normal,
                        TextAnchor.MiddleLeft,
                        isSelected ? Color.white : TextColor,
                        ellipsize: true);
                    PriorityUiSkin.DrawText(
                        new Rect(textX, rowRect.y + 23f, textW, 17f),
                        GetPawnShortRole(p),
                        11,
                        FontStyle.Normal,
                        TextAnchor.MiddleLeft,
                        TextDim,
                        ellipsize: true);

                    if (Widgets.ButtonInvisible(rowRect))
                    {
                        _selectedPawn = p;
                        CancelDrag();
                        SoundDefOf.Click.PlayOneShotOnCamera();
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }
        finally
        {
            RestoreScrollbarWidth(prevScrollW);
        }

        // Bottom Controls: Role Presets + Copy/Paste
        var footRect = new Rect(rect.x, listRect.yMax, rect.width, footerH);
        PriorityUiSkin.DrawSection(footRect, topBorder: true);
        var footInner = new Rect(footRect.x + 10f, footRect.y + 8f, footRect.width - 20f, footRect.height - 16f);

        const float saveBtnW = 96f;
        PriorityUiSkin.DrawText(new Rect(footInner.x, footInner.y, footInner.width - saveBtnW - 6f, 22f), "Пресеты ролей", 11, FontStyle.Normal, TextAnchor.MiddleLeft, TextDim);

        var savePresetRect = new Rect(footInner.xMax - saveBtnW, footInner.y, saveBtnW, 22f);
        if (PriorityUiSkin.TacticalButton(savePresetRect, "+ Сохранить", enabled: _selectedPawn != null, fontSize: 11) && _selectedPawn != null)
        {
            var pawn = _selectedPawn;
            Find.WindowStack.Add(new Dialog_PriorityTextInput("Сохранить пресет роли", pawn.LabelShortCap, name =>
            {
                comp.SaveCustomRolePreset(name, pawn);
            }));
        }

        var presets = comp.RolePresets;
        const float cpRowH = 28f;
        var cpY = footInner.yMax - cpRowH;
        var gridRect = new Rect(footInner.x, footInner.y + 26f, footInner.width, Mathf.Max(40f, cpY - (footInner.y + 26f) - 6f));

        if (presets.Count == 0)
        {
            PriorityUiSkin.DrawText(gridRect, "Нет пресетов", 11, FontStyle.Normal, TextAnchor.MiddleCenter, TextMuted);
        }
        else
        {
            const float btnH = 26f;
            const float rowStep = 30f;
            var rows = (presets.Count + 1) / 2;
            var contentH = rows * rowStep - 4f;
            var needsScroll = contentH > gridRect.height;
            var presetViewW = needsScroll ? Mathf.Max(40f, gridRect.width - ScrollbarWidth) : gridRect.width;
            var colW = (presetViewW - 6f) * 0.5f;

            var prevPresetScrollW = UseScrollbarWidth();
            try
            {
                Widgets.BeginScrollView(gridRect, ref _presetScroll, new Rect(0f, 0f, presetViewW, contentH));
                try
                {
                    for (var i = 0; i < presets.Count; i++)
                    {
                        var preset = presets[i];
                        var col = i % 2;
                        var row = i / 2;
                        var bRect = new Rect(col * (colW + 6f), row * rowStep, colW, btnH);

                        const float delW = 22f;
                        var applyRect = new Rect(bRect.x, bRect.y, Mathf.Max(20f, bRect.width - delW), bRect.height);
                        var delRect = new Rect(applyRect.xMax, bRect.y, delW, bRect.height);

                        var hoverAll = Mouse.IsOver(bRect);
                        var hoverDel = Mouse.IsOver(delRect);

                        Widgets.DrawBoxSolid(bRect, hoverAll ? PriorityUiSkin.BtnHoverFill : PriorityUiSkin.BtnFill);
                        PriorityUiSkin.DrawOnePixelBorder(bRect, hoverAll ? PriorityUiSkin.BtnActiveBorder : PriorityUiSkin.BtnBorder);

                        PriorityUiSkin.DrawText(
                            new Rect(applyRect.x + 6f, applyRect.y, Mathf.Max(10f, applyRect.width - 8f), applyRect.height),
                            preset.Name,
                            12,
                            FontStyle.Normal,
                            TextAnchor.MiddleLeft,
                            hoverAll && !hoverDel ? Color.white : TextColor,
                            ellipsize: true);

                        PriorityUiSkin.DrawText(
                            delRect,
                            "×",
                            13,
                            FontStyle.Bold,
                            TextAnchor.MiddleCenter,
                            hoverDel ? PriorityUiSkin.Danger : TextMuted);

                        TooltipHandler.TipRegion(applyRect, $"Применить пресет «{preset.Name}»");
                        TooltipHandler.TipRegion(delRect, $"Удалить пресет «{preset.Name}»");

                        if (Widgets.ButtonInvisible(delRect))
                        {
                            comp.DeleteRolePreset(preset.Id);
                            SoundDefOf.Click.PlayOneShotOnCamera();
                            break;
                        }

                        if (Widgets.ButtonInvisible(applyRect) && _selectedPawn != null)
                        {
                            comp.ApplyRolePreset(_selectedPawn, preset);
                            SoundDefOf.Click.PlayOneShotOnCamera();
                        }
                    }
                }
                finally
                {
                    Widgets.EndScrollView();
                }
            }
            finally
            {
                RestoreScrollbarWidth(prevPresetScrollW);
            }
        }

        var cpColW = (footInner.width - 6f) * 0.5f;
        var copyRect = new Rect(footInner.x, cpY, cpColW, cpRowH);
        if (PriorityUiSkin.TacticalButton(copyRect, "Копировать", enabled: _selectedPawn != null, fontSize: 12) && _selectedPawn != null)
        {
            comp.CopyPawnToClipboard(_selectedPawn);
            SoundDefOf.Click.PlayOneShotOnCamera();
        }

        var pasteRect = new Rect(copyRect.xMax + 6f, cpY, cpColW, cpRowH);
        if (PriorityUiSkin.TacticalButton(pasteRect, "Вставить", enabled: comp.HasClipboard && _selectedPawn != null, fontSize: 12) && _selectedPawn != null)
        {
            comp.PasteClipboardToPawn(_selectedPawn);
            SoundDefOf.Click.PlayOneShotOnCamera();
        }
    }

    private WorkGiverDef? DrawRightPanel(Rect rect, GameComponent_AdvancedPriorities comp, Pawn pawn)
    {
        var headerRect = new Rect(rect.x, rect.y, rect.width, ColHeaderH);
        Widgets.DrawBoxSolid(headerRect, PriorityUiSkin.TableHeaderFill);
        PriorityUiSkin.DrawDivider(headerRect.x, headerRect.yMax - 1f, headerRect.width);

        var inner = new Rect(rect.x + Pad, rect.y, rect.width - Pad * 2f, rect.height);
        var viewWidth = Mathf.Max(120f, inner.width - ScrollbarWidth);
        var colPrioX = viewWidth - 8f - PrioColW;
        var colSkillX = colPrioX - 10f - SkillColW;
        var colAreaX = colSkillX - 10f - AreaColW;

        const float resetW = 86f;
        var resetRect = new Rect(inner.x + colAreaX - 10f - resetW, headerRect.y + 3f, resetW, 22f);
        if (PriorityUiSkin.DropdownButton(resetRect, "Сброс", tooltip: "Сбросить порядок групп и подзадач к стандартному порядку"))
        {
            var options = new List<FloatMenuOption>
            {
                new($"Сбросить порядок для {pawn.LabelShortCap}", () =>
                {
                    comp.ResetPawnToDefault(pawn, resetPrioritiesAndAreas: false);
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }),
                new($"Сбросить всё для {pawn.LabelShortCap} (порядок и приоритеты)", () =>
                {
                    comp.ResetPawnToDefault(pawn, resetPrioritiesAndAreas: true);
                    SoundDefOf.Click.PlayOneShotOnCamera();
                })
            };
            PriorityUiSkin.OpenDropdownMenu(options);
        }

        var titlePrefix = $"Приоритеты: {pawn.LabelShortCap}";
        var titlePrefixW = PriorityUiSkin.MeasureTextWidth(titlePrefix, 12, FontStyle.Bold) + 4f;
        var titleAvailW = Mathf.Max(80f, resetRect.x - 10f - inner.x);
        PriorityUiSkin.DrawText(
            new Rect(inner.x, headerRect.y, Mathf.Min(titlePrefixW, titleAvailW), headerRect.height),
            titlePrefix,
            12,
            FontStyle.Bold,
            TextAnchor.MiddleLeft,
            TextColor,
            ellipsize: true);

        var hintX = inner.x + titlePrefixW + 6f;
        var hintW = resetRect.x - 10f - hintX;
        if (hintW >= 90f)
        {
            PriorityUiSkin.DrawText(
                new Rect(hintX, headerRect.y, hintW, headerRect.height),
                "(1 макс. · 9 мин. · 0 выкл.)",
                11,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                TextMuted,
                ellipsize: true);
        }

        PriorityUiSkin.DrawText(new Rect(inner.x + colAreaX, headerRect.y, AreaColW, headerRect.height), "Область", 11, FontStyle.Normal, TextAnchor.MiddleCenter, TextMuted);
        PriorityUiSkin.DrawText(new Rect(inner.x + colSkillX, headerRect.y, SkillColW - 6f, headerRect.height), "Навык", 11, FontStyle.Normal, TextAnchor.MiddleRight, TextMuted);
        PriorityUiSkin.DrawText(new Rect(inner.x + colPrioX - 6f, headerRect.y, PrioColW + 12f, headerRect.height), "Приор.", 11, FontStyle.Normal, TextAnchor.MiddleCenter, TextMuted);

        var listRect = new Rect(inner.x, headerRect.yMax + 6f, inner.width, Mathf.Max(80f, inner.yMax - (headerRect.yMax + 6f) - Pad));

        var orderedGroups = comp.GetOrderedGroups(pawn);
        var filter = _search?.Trim() ?? string.Empty;
        var hasFilter = !string.IsNullOrEmpty(filter);

        var map = pawn.Map ?? Find.CurrentMap;
        var assignableAreas = GameComponent_AdvancedPriorities.GetAssignableAreas(map);

        WorkGiverDef? hoveredSubtask = null;
        _drawnGroupRects.Clear();
        _drawnSubtaskRects.Clear();
        _visibleGroupOrder.Clear();
        _visibleSubtaskOrder.Clear();

        var prevScrollW = UseScrollbarWidth();
        try
        {
            Widgets.BeginScrollView(listRect, ref _workScroll, new Rect(0f, 0f, viewWidth, _cachedWorkContentHeight));
            try
            {
                if (_dragPending && !_dragActive && Event.current.type == EventType.MouseDrag &&
                    (Event.current.mousePosition - _dragStartPos).magnitude >= DragThresholdPx)
                {
                    _dragActive = true;
                    Event.current.Use();
                }

                var curY = 0f;

                for (var gIdx = 0; gIdx < orderedGroups.Count; gIdx++)
                {
                    var group = orderedGroups[gIdx];
                    var disabled = group.IsCompletelyDisabledFor(pawn);
                    if (_hideDisabled && disabled) continue;

                    var subtasks = comp.GetOrderedWorkGivers(pawn, group);
                    var groupMatches = !hasFilter || GroupMatchesFilter(group, filter);

                    var visibleSubtasks = hasFilter && !groupMatches
                        ? subtasks.Where(wg => SubtaskTooltipAnimator.GetSubtaskTitle(wg).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList()
                        : subtasks;

                    if (hasFilter && !groupMatches && visibleSubtasks.Count == 0) continue;

                    var isCollapsed = !hasFilter && comp.IsGroupCollapsed(group.Id);

                    var rowH = disabled ? 26f : GroupRowH;
                    var gRect = disabled
                        ? new Rect(26f, curY, viewWidth - 52f, rowH)
                        : new Rect(0f, curY, viewWidth, rowH);
                    _visibleGroupOrder.Add(group);
                    _drawnGroupRects.Add((group, gRect));

                    DrawGroupRow(gRect, comp, pawn, group, subtasks, map, assignableAreas, disabled, isCollapsed);
                    curY += rowH + 3f;

                    if (!isCollapsed && !disabled)
                    {
                        var treeStartY = curY;
                        for (var sIdx = 0; sIdx < visibleSubtasks.Count; sIdx++)
                        {
                            var wg = visibleSubtasks[sIdx];
                            var subDisabled = wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType);
                            if (_hideDisabled && subDisabled) continue;

                            var sRect = new Rect(26f, curY, viewWidth - 26f, SubtaskRowH);

                            if (_dragActive && !_dragIsGroup && _dragGroup?.Id == group.Id)
                            {
                                _visibleSubtaskOrder.Add(wg);
                                _drawnSubtaskRects.Add((wg, sRect));
                            }

                            var hovered = DrawSubtaskRow(sRect, comp, pawn, group, wg, subDisabled, map, assignableAreas);
                            if (hovered)
                            {
                                hoveredSubtask = wg;
                            }
                            curY += SubtaskRowH;
                        }

                        if (visibleSubtasks.Count > 0 && Event.current.type == EventType.Repaint)
                        {
                            Widgets.DrawBoxSolid(new Rect(13f, treeStartY, 1f, Mathf.Max(0f, curY - treeStartY - 3f)), TreeLineColor);
                        }
                    }

                    curY += 4f;
                }

                if (_dragActive)
                {
                    HandleDragVisualAndDrop(comp, pawn);
                }

                _cachedWorkContentHeight = Mathf.Max(listRect.height, curY + 8f);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }
        finally
        {
            RestoreScrollbarWidth(prevScrollW);
        }

        return hoveredSubtask;
    }

    private static bool GroupMatchesFilter(PriorityWorkGroupDef group, string filter)
    {
        if (group.Label.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        for (var i = 0; i < group.WorkTypes.Count; i++)
        {
            var wt = group.WorkTypes[i];
            if (!string.IsNullOrEmpty(wt.labelShort) && wt.labelShort.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (!string.IsNullOrEmpty(wt.gerundLabel) && wt.gerundLabel.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    private void DrawGroupRow(
        Rect rect,
        GameComponent_AdvancedPriorities comp,
        Pawn pawn,
        PriorityWorkGroupDef group,
        List<WorkGiverDef> subtasks,
        Map? map,
        List<Area> assignableAreas,
        bool disabled,
        bool isCollapsed)
    {
        var isDragged = _dragActive && _dragIsGroup && _dragGroup?.Id == group.Id;
        var hover = !_dragActive && Mouse.IsOver(rect);

        if (disabled)
        {
            var disabledBg = isDragged ? PriorityUiSkin.PrimaryFill : DisabledRowBg;
            Widgets.DrawBoxSolid(rect, disabledBg);
            PriorityUiSkin.DrawOnePixelBorder(rect, isDragged ? PriorityUiSkin.Accent : SubRowDivider);

            const float badgeW = 92f;
            PriorityUiSkin.DrawText(
                new Rect(rect.x + 10f, rect.y, Mathf.Max(60f, rect.width - badgeW - 22f), rect.height),
                group.Label,
                12,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                TextMuted,
                ellipsize: true);
            PriorityUiSkin.DrawText(
                new Rect(rect.xMax - badgeW - 8f, rect.y, badgeW, rect.height),
                "Недоступно",
                11,
                FontStyle.Normal,
                TextAnchor.MiddleRight,
                TextMuted);
            TryStartDrag(rect, Rect.zero, Rect.zero, Rect.zero, isGroup: true, group, null);
            return;
        }

        var bg = isDragged ? PriorityUiSkin.PrimaryFill : (hover ? PriorityUiSkin.RowHoverFill : GroupRowBg);
        Widgets.DrawBoxSolid(rect, bg);
        PriorityUiSkin.DrawOnePixelBorder(rect, isDragged ? PriorityUiSkin.Accent : LineColor);

        var curX = rect.x + 8f;

        var expRect = new Rect(curX, rect.y + 6f, 24f, 24f);
        if (PriorityUiSkin.FlatIconButton(expRect, isCollapsed ? "▸" : "▾", enabled: !_dragActive))
        {
            comp.SetGroupCollapsed(group.Id, !isCollapsed);
        }
        curX += 32f;

        // Fixed right-aligned columns across all rows
        var prioBoxRect = new Rect(rect.xMax - 8f - PrioColW, rect.y + 4f, PrioColW, 28f);
        var skillRect = new Rect(prioBoxRect.x - 10f - SkillColW, rect.y + 4f, SkillColW, 28f);
        var areaRect = new Rect(skillRect.x - 10f - AreaColW, rect.y + 5f, AreaColW, 26f);

        // Compute active / total count among non-disabled subtasks in this group
        var activeCount = 0;
        var totalCount = 0;
        for (var i = 0; i < subtasks.Count; i++)
        {
            var wg = subtasks[i];
            if (wg.workType != null && pawn.WorkTypeIsDisabled(wg.workType)) continue;
            totalCount++;
            if (comp.GetSubtaskPriority(pawn, wg) > 0)
            {
                activeCount++;
            }
        }

        var countText = totalCount > 0 ? $"{activeCount}/{totalCount}" : string.Empty;
        var countW = string.IsNullOrEmpty(countText) ? 0f : PriorityUiSkin.MeasureTextWidth(countText, 11, FontStyle.Normal) + 8f;

        var maxLabelAreaW = Mathf.Max(60f, areaRect.x - 10f - curX);
        var measuredLabelW = PriorityUiSkin.MeasureTextWidth(group.Label, 12, FontStyle.Bold) + 4f;
        var labelW = countW > 0f ? Mathf.Min(measuredLabelW, Mathf.Max(40f, maxLabelAreaW - countW - 6f)) : maxLabelAreaW;

        PriorityUiSkin.DrawText(
            new Rect(curX, rect.y, labelW, rect.height),
            group.Label,
            12,
            FontStyle.Bold,
            TextAnchor.MiddleLeft,
            TextColor,
            ellipsize: true);

        if (countW > 0f && curX + labelW + 6f + countW <= areaRect.x - 6f)
        {
            PriorityUiSkin.DrawText(
                new Rect(curX + labelW + 6f, rect.y, countW, rect.height),
                countText,
                11,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                activeCount > 0 ? TextDim : TextMuted);
        }

        // Area Picker for whole merged group
        var groupArea = comp.GetGroupUniformArea(pawn, group, map, out var areaMixed);
        DrawAreaButton(areaRect, groupArea, areaMixed, "Применить область ко всем доступным подзадачам группы", selectedArea =>
        {
            comp.SetGroupArea(pawn, group, selectedArea);
        }, assignableAreas);

        // Primary skill & passion of the group
        DrawSkillInfo(skillRect, pawn, group.PrimarySkill, showSkillName: false);

        // Group Uniform Priority Box
        var uniform = comp.GetGroupUniformPriority(pawn, group);
        DrawPriorityBox(prioBoxRect, uniform, mixed: uniform < 0, newPrio =>
        {
            comp.SetGroupPriority(pawn, group, newPrio);
        });
        TooltipHandler.TipRegion(prioBoxRect, "Общий приоритет группы (задаёт всем доступным подзадачам группы)");

        TryStartDrag(rect, expRect, areaRect, prioBoxRect, isGroup: true, group, null);
    }

    private bool DrawSubtaskRow(
        Rect rect,
        GameComponent_AdvancedPriorities comp,
        Pawn pawn,
        PriorityWorkGroupDef group,
        WorkGiverDef wg,
        bool subDisabled,
        Map? map,
        List<Area> assignableAreas)
    {
        var isDragged = _dragActive && !_dragIsGroup && _dragSubtask == wg;
        var hover = !_dragActive && Mouse.IsOver(rect);
        var bg = subDisabled
            ? (isDragged ? PriorityUiSkin.PrimaryFill : DisabledRowBg)
            : (isDragged ? PriorityUiSkin.PrimaryFill : (hover ? PriorityUiSkin.RowHoverFill : PriorityUiSkin.SectionFill));

        Widgets.DrawBoxSolid(rect, bg);
        if (isDragged)
        {
            PriorityUiSkin.DrawOnePixelBorder(rect, PriorityUiSkin.Accent);
        }
        else
        {
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), SubRowDivider);
        }

        // Aligned right columns matching GroupRow exactly
        var prioBoxRect = new Rect(rect.xMax - 8f - PrioColW + 1f, rect.y + 2f, 26f, 26f);
        var skillRect = new Rect(rect.xMax - 8f - PrioColW - 10f - SkillColW, rect.y + 1f, SkillColW, 28f);
        var areaRect = new Rect(skillRect.x - 10f - AreaColW, rect.y + 3f, AreaColW, 24f);

        var curX = rect.x + 12f;
        var prio = subDisabled ? 0 : comp.GetSubtaskPriority(pawn, wg);
        var title = SubtaskTooltipAnimator.GetSubtaskTitle(wg);
        var hint = SubtaskTooltipAnimator.GetClarifyingHint(wg);

        var measuredTitleW = PriorityUiSkin.MeasureTextWidth(title, 12, FontStyle.Normal) + 8f;
        var tagW = !subDisabled && wg.emergency ? 42f : 0f;
        var labelMaxX = subDisabled ? (rect.xMax - 100f) : (areaRect.x - 10f);
        var maxTitleW = Mathf.Max(80f, labelMaxX - curX - tagW);
        var titleColor = subDisabled ? TextMuted : (prio > 0 ? TextColor : TextDim);

        if (string.IsNullOrEmpty(hint))
        {
            PriorityUiSkin.DrawText(
                new Rect(curX, rect.y, maxTitleW, rect.height),
                title,
                12,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                titleColor,
                ellipsize: true);

            if (!subDisabled && wg.emergency)
            {
                var tagX = curX + Mathf.Min(measuredTitleW, maxTitleW);
                PriorityUiSkin.DrawText(
                    new Rect(tagX, rect.y, 40f, rect.height),
                    "[ЧП]",
                    11,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    EmergencyTagColor);
            }
        }
        else
        {
            var titleW = Mathf.Min(measuredTitleW, maxTitleW);
            PriorityUiSkin.DrawText(
                new Rect(curX, rect.y, titleW, rect.height),
                title,
                12,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                titleColor,
                ellipsize: measuredTitleW > maxTitleW);

            var afterTitleX = curX + titleW;
            if (!subDisabled && wg.emergency)
            {
                PriorityUiSkin.DrawText(
                    new Rect(afterTitleX, rect.y, 38f, rect.height),
                    "[ЧП]",
                    11,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    EmergencyTagColor);
                afterTitleX += 42f;
            }

            var hintX = afterTitleX + 8f;
            var hintAvailW = labelMaxX - hintX;
            if (hintAvailW >= 36f)
            {
                PriorityUiSkin.DrawText(
                    new Rect(hintX, rect.y, hintAvailW, rect.height),
                    "— " + hint,
                    11,
                    FontStyle.Normal,
                    TextAnchor.MiddleLeft,
                    TextMuted,
                    ellipsize: true);
            }
        }

        if (subDisabled)
        {
            PriorityUiSkin.DrawText(
                new Rect(rect.xMax - 96f, rect.y, 88f, rect.height),
                "Неспособ.",
                11,
                FontStyle.Normal,
                TextAnchor.MiddleRight,
                TextMuted);
            TryStartDrag(rect, Rect.zero, Rect.zero, Rect.zero, isGroup: false, group, wg);
            return hover;
        }

        var subSkill = wg.workType?.relevantSkills != null && wg.workType.relevantSkills.Count > 0
            ? wg.workType.relevantSkills[0]
            : null;
        if (subSkill != null && subSkill != group.PrimarySkill)
        {
            DrawSkillInfo(skillRect, pawn, subSkill, showSkillName: true);
        }

        // Area Picker for this subtask
        var subtaskArea = comp.GetSubtaskArea(pawn, wg, map);
        DrawAreaButton(areaRect, subtaskArea, mixed: false, "Область выполнения этой подзадачи (не ограничивает передвижение пешки)", selectedArea =>
        {
            comp.SetSubtaskArea(pawn, wg, selectedArea);
        }, assignableAreas);

        // Priority Box
        DrawPriorityBox(prioBoxRect, prio, mixed: false, newPrio =>
        {
            comp.SetSubtaskPriority(pawn, wg, newPrio);
        });

        TryStartDrag(rect, Rect.zero, areaRect, prioBoxRect, isGroup: false, group, wg);

        return hover && !Mouse.IsOver(areaRect) && !Mouse.IsOver(prioBoxRect);
    }

    private void TryStartDrag(
        Rect rowRect,
        Rect excludeA,
        Rect excludeB,
        Rect excludeC,
        bool isGroup,
        PriorityWorkGroupDef group,
        WorkGiverDef? wg)
    {
        if (Event.current.type != EventType.MouseDown || Event.current.button != 0) return;
        if (!Mouse.IsOver(rowRect)) return;
        if (excludeA.width > 0f && Mouse.IsOver(excludeA)) return;
        if (excludeB.width > 0f && Mouse.IsOver(excludeB)) return;
        if (excludeC.width > 0f && Mouse.IsOver(excludeC)) return;

        _dragPending = true;
        _dragActive = false;
        _dragIsGroup = isGroup;
        _dragStartPos = Event.current.mousePosition;
        _dragGroup = group;
        _dragSubtask = wg;
    }

    private void HandleDragVisualAndDrop(GameComponent_AdvancedPriorities comp, Pawn pawn)
    {
        var mouseY = Event.current.mousePosition.y;
        var insertSlot = 0;
        var indicatorY = 0f;
        var lineX = 0f;
        var lineW = 0f;
        var hasTargets = false;

        if (_dragIsGroup && _drawnGroupRects.Count > 0)
        {
            hasTargets = true;
            lineX = _drawnGroupRects[0].Rect.x;
            lineW = _drawnGroupRects[0].Rect.width;
            insertSlot = _drawnGroupRects.Count;
            indicatorY = _drawnGroupRects[_drawnGroupRects.Count - 1].Rect.yMax + 1f;

            for (var i = 0; i < _drawnGroupRects.Count; i++)
            {
                var r = _drawnGroupRects[i].Rect;
                if (mouseY < r.center.y)
                {
                    insertSlot = i;
                    indicatorY = r.y - 2f;
                    break;
                }
            }
        }
        else if (!_dragIsGroup && _drawnSubtaskRects.Count > 0)
        {
            hasTargets = true;
            lineX = _drawnSubtaskRects[0].Rect.x;
            lineW = _drawnSubtaskRects[0].Rect.width;
            insertSlot = _drawnSubtaskRects.Count;
            indicatorY = _drawnSubtaskRects[_drawnSubtaskRects.Count - 1].Rect.yMax + 1f;

            for (var i = 0; i < _drawnSubtaskRects.Count; i++)
            {
                var r = _drawnSubtaskRects[i].Rect;
                if (mouseY < r.center.y)
                {
                    insertSlot = i;
                    indicatorY = r.y - 1f;
                    break;
                }
            }
        }

        if (hasTargets && Event.current.type == EventType.Repaint)
        {
            var accent = PriorityUiSkin.Accent;
            Widgets.DrawBoxSolid(new Rect(lineX, indicatorY, lineW, 2f), accent);
            Widgets.DrawBoxSolid(new Rect(lineX, indicatorY - 2f, 4f, 6f), accent);
            Widgets.DrawBoxSolid(new Rect(lineX + lineW - 4f, indicatorY - 2f, 4f, 6f), accent);
        }

        if ((Event.current.type == EventType.MouseUp || Event.current.rawType == EventType.MouseUp) &&
            Event.current.button == 0)
        {
            if (hasTargets)
            {
                if (_dragIsGroup && _dragGroup != null)
                {
                    comp.MoveGroupToSlot(pawn, _dragGroup, insertSlot, _visibleGroupOrder);
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
                else if (!_dragIsGroup && _dragGroup != null && _dragSubtask != null)
                {
                    comp.MoveSubtaskToSlot(pawn, _dragGroup, _dragSubtask, insertSlot, _visibleSubtaskOrder);
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
            }

            CancelDrag();
            Event.current.Use();
        }
    }

    private void CancelDrag()
    {
        _dragPending = false;
        _dragActive = false;
        _dragGroup = null;
        _dragSubtask = null;
    }

    private void DrawAreaButton(
        Rect rect,
        Area? area,
        bool mixed,
        string tooltip,
        Action<Area?> onSelected,
        List<Area> assignableAreas)
    {
        var hover = !_dragActive && Mouse.IsOver(rect);
        var bg = hover ? PriorityUiSkin.BtnHoverFill : PriorityUiSkin.FieldFill;
        var border = hover
            ? PriorityUiSkin.BtnActiveBorder
            : (area != null ? new Color(area.Color.r, area.Color.g, area.Color.b, 0.55f) : PriorityUiSkin.FieldBorder);

        Widgets.DrawBoxSolid(rect, bg);
        PriorityUiSkin.DrawOnePixelBorder(rect, border);

        if (mixed)
        {
            PriorityUiSkin.DrawText(
                new Rect(rect.x + 6f, rect.y, Mathf.Max(10f, rect.width - 22f), rect.height),
                "Разные зоны",
                11,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                TextDim,
                ellipsize: true);
        }
        else if (area != null)
        {
            var swatch = new Rect(rect.x + 6f, rect.y + (rect.height - 10f) * 0.5f, 10f, 10f);
            Widgets.DrawBoxSolid(swatch, area.Color);
            PriorityUiSkin.DrawOnePixelBorder(swatch, new Color(1f, 1f, 1f, 0.35f));

            var textRect = new Rect(swatch.xMax + 6f, rect.y, Mathf.Max(10f, rect.width - 36f), rect.height);
            PriorityUiSkin.DrawText(textRect, area.Label, 11, FontStyle.Normal, TextAnchor.MiddleLeft, TextColor, ellipsize: true);
        }
        else
        {
            PriorityUiSkin.DrawText(
                new Rect(rect.x + 6f, rect.y, Mathf.Max(10f, rect.width - 22f), rect.height),
                "Все зоны",
                11,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                TextDim,
                ellipsize: true);
        }

        PriorityUiSkin.DrawText(
            new Rect(rect.xMax - 16f, rect.y, 12f, rect.height),
            "▾",
            10,
            FontStyle.Normal,
            TextAnchor.MiddleCenter,
            hover ? Color.white : TextMuted);

        TooltipHandler.TipRegion(rect, tooltip);

        if (!_dragActive && Widgets.ButtonInvisible(rect, doMouseoverSound: true))
        {
            var options = new List<FloatMenuOption>
            {
                new("Все зоны (без ограничения)", () => onSelected(null))
            };
            foreach (var candidate in assignableAreas)
            {
                var target = candidate;
                options.Add(new FloatMenuOption(target.Label, () => onSelected(target), target.ColorTexture, Color.white));
            }
            PriorityUiSkin.OpenDropdownMenu(options, area?.Label);
        }
    }

    private static void DrawSkillInfo(Rect rect, Pawn pawn, SkillDef? skillDef, bool showSkillName)
    {
        if (skillDef == null || pawn.skills == null) return;
        var rec = pawn.skills.GetSkill(skillDef);
        if (rec == null) return;

        var passionRect = new Rect(rect.xMax - 20f, rect.y + (rect.height - 18f) * 0.5f, 18f, 18f);
        if (rec.passion == Passion.Major && WidgetsWork.PassionWorkboxMajorIcon != null)
        {
            GUI.DrawTexture(passionRect, WidgetsWork.PassionWorkboxMajorIcon, ScaleMode.ScaleToFit);
        }
        else if (rec.passion == Passion.Minor && WidgetsWork.PassionWorkboxMinorIcon != null)
        {
            GUI.DrawTexture(passionRect, WidgetsWork.PassionWorkboxMinorIcon, ScaleMode.ScaleToFit);
        }

        var text = showSkillName
            ? $"{ShortSkillName(skillDef)} {rec.Level}"
            : $"ур. {rec.Level}";

        PriorityUiSkin.DrawText(
            new Rect(rect.x, rect.y, rect.width - 28f, rect.height),
            text,
            showSkillName ? 11 : 12,
            FontStyle.Normal,
            TextAnchor.MiddleRight,
            TextDim,
            ellipsize: true);
    }

    private static string ShortSkillName(SkillDef skillDef)
    {
        var label = skillDef.skillLabel.CapitalizeFirst();
        return label.Length > 7 ? label.Substring(0, 6) + "." : label;
    }

    private void DrawPriorityBox(Rect rect, int prio, bool mixed, Action<int> onChanged)
    {
        var hover = !_dragActive && Mouse.IsOver(rect);
        Widgets.DrawBoxSolid(rect, hover ? PriorityUiSkin.BtnHoverFill : PriorityUiSkin.FieldFill);
        PriorityUiSkin.DrawOnePixelBorder(rect, hover ? PriorityUiSkin.BtnActiveBorder : PriorityUiSkin.FieldBorder);

        var text = mixed ? "~" : (prio <= 0 ? "—" : prio.ToString());
        var color = mixed ? TextDim : GetPriorityColor(prio);
        PriorityUiSkin.DrawText(rect, text, 12, FontStyle.Bold, TextAnchor.MiddleCenter, color);

        if (!hover) return;

        if (Event.current.type == EventType.MouseDown)
        {
            if (Event.current.button == 0)
            {
                var next = prio <= 0 ? 9 : (prio == 1 ? 0 : prio - 1);
                onChanged(next);
                SoundDefOf.Click.PlayOneShotOnCamera();
                Event.current.Use();
            }
            else if (Event.current.button == 1)
            {
                var next = prio <= 0 ? 1 : (prio >= 9 ? 0 : prio + 1);
                onChanged(next);
                SoundDefOf.Click.PlayOneShotOnCamera();
                Event.current.Use();
            }
        }
        else if (Event.current.type == EventType.ScrollWheel)
        {
            var dy = Event.current.delta.y;
            if (Mathf.Abs(dy) >= 0.01f)
            {
                int next;
                if (dy < 0f)
                {
                    next = prio <= 0 ? 9 : Math.Max(1, prio - 1);
                }
                else
                {
                    next = prio <= 0 ? 0 : (prio >= 9 ? 0 : prio + 1);
                }
                if (next != prio)
                {
                    onChanged(next);
                    SoundDefOf.DragSlider.PlayOneShotOnCamera();
                }
                Event.current.Use();
            }
        }
        else if (Event.current.type == EventType.KeyDown && GUIUtility.keyboardControl == 0)
        {
            var kc = Event.current.keyCode;
            int? digit = kc is >= KeyCode.Alpha0 and <= KeyCode.Alpha9
                ? kc - KeyCode.Alpha0
                : (kc is >= KeyCode.Keypad0 and <= KeyCode.Keypad9 ? kc - KeyCode.Keypad0 : null);
            if (digit.HasValue)
            {
                onChanged(digit.Value);
                SoundDefOf.Click.PlayOneShotOnCamera();
                Event.current.Use();
            }
        }
    }

    private static Color GetPriorityColor(int prio) => prio switch
    {
        1 => new Color(0.28f, 0.96f, 0.60f, 1f),
        2 => new Color(0.42f, 0.92f, 0.44f, 1f),
        3 => new Color(0.68f, 0.92f, 0.40f, 1f),
        4 => new Color(0.92f, 0.95f, 0.72f, 1f),
        5 => new Color(0.95f, 0.88f, 0.46f, 1f),
        6 => new Color(0.96f, 0.72f, 0.34f, 1f),
        7 => new Color(0.94f, 0.54f, 0.30f, 1f),
        8 => new Color(0.84f, 0.42f, 0.34f, 1f),
        9 => new Color(0.65f, 0.58f, 0.58f, 1f),
        _ => TextMuted
    };

    private static string GetPawnShortRole(Pawn pawn)
    {
        if (pawn.skills?.skills == null || pawn.skills.skills.Count == 0) return string.Empty;
        SkillRecord? best = null;
        foreach (var s in pawn.skills.skills)
        {
            if (s.TotallyDisabled) continue;
            if (best == null || s.Level > best.Level) best = s;
        }
        return best != null ? $"{best.def.skillLabel.CapitalizeFirst()} {best.Level}" : string.Empty;
    }

    internal static bool FlatButton(Rect rect, string label, bool active = false, bool enabled = true) =>
        PriorityUiSkin.TacticalButton(rect, label, active, enabled);

    private static float UseScrollbarWidth()
    {
        var prev = GUI.skin.verticalScrollbar.fixedWidth;
        GUI.skin.verticalScrollbar.fixedWidth = ScrollbarWidth;
        return prev;
    }

    private static void RestoreScrollbarWidth(float prev)
    {
        GUI.skin.verticalScrollbar.fixedWidth = prev;
    }

    private static void DrawLabel(Rect rect, string text, TextAnchor anchor, Color color, GameFont font)
    {
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        var prevWrap = Text.WordWrap;
        var prevColor = GUI.color;
        Text.Font = font;
        Text.Anchor = anchor;
        Text.WordWrap = false;
        GUI.color = color;
        Widgets.Label(rect, text ?? string.Empty);
        GUI.color = prevColor;
        Text.Font = prevFont;
        Text.Anchor = prevAnchor;
        Text.WordWrap = prevWrap;
    }
}

internal sealed class Dialog_PriorityTextInput : Window
{
    private readonly string _title;
    private readonly Action<string> _onConfirm;
    private string _value;
    private bool _focusOnce = true;

    public override Vector2 InitialSize => new(380f, 148f);

    protected override float Margin => 0f;

    public Dialog_PriorityTextInput(string title, string initialValue, Action<string> onConfirm)
    {
        _title = title;
        _value = initialValue ?? string.Empty;
        _onConfirm = onConfirm;
        doCloseX = false;
        doCloseButton = false;
        doWindowBackground = false;
        drawShadow = false;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = true;
        layer = WindowLayer.Super;
    }

    public override void DoWindowContents(Rect inRect)
    {
        PriorityUiSkin.DrawWindowFrame(inRect, fullscreen: true);

        var headerRect = new Rect(inRect.x, inRect.y, inRect.width, 32f);
        PriorityUiSkin.DrawHeaderBar(headerRect);
        PriorityUiSkin.DrawText(
            new Rect(headerRect.x + 12f, headerRect.y, headerRect.width - 48f, headerRect.height),
            _title,
            13,
            FontStyle.Bold,
            TextAnchor.MiddleLeft,
            Color.white,
            ellipsize: true);

        if (PriorityUiSkin.CloseButton(new Rect(headerRect.xMax - 30f, headerRect.y + 4f, 24f, 24f), "Закрыть"))
        {
            Close();
            return;
        }

        var bodyX = inRect.x + 14f;
        var bodyW = inRect.width - 28f;

        if (_focusOnce)
        {
            _focusOnce = false;
            GUI.FocusControl("CbpPrioDialogInput");
        }

        _value = PriorityUiSkin.TextField(
            new Rect(bodyX, headerRect.yMax + 14f, bodyW, 28f),
            _value,
            "CbpPrioDialogInput",
            fontSize: 13);

        const float btnW = 98f;
        var btnY = inRect.yMax - 40f;
        var cancelRect = new Rect(inRect.xMax - 14f - btnW * 2f - 8f, btnY, btnW, 26f);
        var okRect = new Rect(inRect.xMax - 14f - btnW, btnY, btnW, 26f);

        if (PriorityUiSkin.TacticalButton(cancelRect, "Отмена"))
        {
            Close();
            return;
        }

        var canConfirm = !string.IsNullOrWhiteSpace(_value);
        if (PriorityUiSkin.PrimaryButton(okRect, "ОК", enabled: canConfirm) ||
            (canConfirm && Event.current.type == EventType.KeyDown &&
             (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)))
        {
            _onConfirm(_value.Trim());
            Close();
        }
    }
}
