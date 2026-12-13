using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ChooseBestPriority;

/// <summary>
/// Self-contained flat dark graphite UI skin for Choose Best Priority.
/// Softly integrates with "UI and UIUI" (krote.uianduiui) via reflection to inherit the active accent color
/// when that mod is installed, falling back to #6B78FF otherwise.
/// </summary>
internal static class PriorityUiSkin
{
    public static readonly Color WindowFill = new(0.075f, 0.085f, 0.098f, 0.92f);
    public static readonly Color FullscreenWindowFill = new(0.075f, 0.085f, 0.098f, 0.97f);
    public static readonly Color WindowBorder = new(1f, 1f, 1f, 0.14f);
    public static readonly Color HeaderFill = new(0.055f, 0.063f, 0.074f, 0.96f);
    public static readonly Color SectionFill = new(1f, 1f, 1f, 0.04f);

    public static readonly Color TableHeaderFill = new(1f, 1f, 1f, 0.035f);
    public static readonly Color RowAltFill = new(1f, 1f, 1f, 0.015f);
    public static readonly Color RowHoverFill = new(1f, 1f, 1f, 0.06f);
    public static readonly Color RowSelectedFill = new(1f, 1f, 1f, 0.13f);
    public static readonly Color RowSelectedStripe = new(1f, 1f, 1f, 0.65f);
    public static readonly Color Divider = new(1f, 1f, 1f, 0.11f);

    // Neutral monochrome controls
    public static readonly Color BtnFill = new(1f, 1f, 1f, 0.06f);
    public static readonly Color BtnHoverFill = new(1f, 1f, 1f, 0.12f);
    public static readonly Color BtnActiveFill = new(1f, 1f, 1f, 0.16f);
    public static readonly Color BtnBorder = new(1f, 1f, 1f, 0.12f);
    public static readonly Color BtnActiveBorder = new(1f, 1f, 1f, 0.34f);

    public static readonly Color FieldFill = new(0.045f, 0.052f, 0.062f, 0.92f);
    public static readonly Color FieldBorder = new(1f, 1f, 1f, 0.14f);
    public static readonly Color FieldFocusBorder = new(1f, 1f, 1f, 0.42f);

    public static readonly Color TextPrimary = new(1f, 1f, 1f, 0.90f);
    public static readonly Color TextSecondary = new(1f, 1f, 1f, 0.68f);
    public static readonly Color TextMuted = new(1f, 1f, 1f, 0.48f);

    public static readonly Color Positive = new(110f / 255f, 231f / 255f, 168f / 255f, 1f);
    public static readonly Color Warning = new(245f / 255f, 194f / 255f, 91f / 255f, 1f);
    public static readonly Color Danger = new(242f / 255f, 118f / 255f, 128f / 255f, 1f);

    private static readonly Color DestructiveFill = new(185f / 255f, 52f / 255f, 66f / 255f, 0.22f);
    private static readonly Color DestructiveHoverFill = new(185f / 255f, 52f / 255f, 66f / 255f, 0.36f);
    private static readonly Color DestructiveBorder = new(220f / 255f, 88f / 255f, 100f / 255f, 0.60f);

    private static readonly Color CheckOffFill = new(168f / 255f, 52f / 255f, 66f / 255f, 0.20f);
    private static readonly Color CheckOffBorder = new(196f / 255f, 74f / 255f, 88f / 255f, 0.65f);
    private static readonly Color CheckOffMark = new(226f / 255f, 125f / 255f, 138f / 255f, 1f);
    private static readonly Color CheckOnFill = new(46f / 255f, 160f / 255f, 95f / 255f, 0.24f);
    private static readonly Color CheckOnBorder = new(76f / 255f, 201f / 255f, 123f / 255f, 0.72f);
    private static readonly Color CheckOnMark = new(121f / 255f, 230f / 255f, 160f / 255f, 1f);

    private static readonly Color DefaultAccent = new(107f / 255f, 120f / 255f, 1f, 1f);

    // Optional soft reflection hooks into "UI and UIUI" (krote.uianduiui)
    private static bool _externalThemeChecked;
    private static PropertyInfo? _externalAccentProp;
    private static FieldInfo? _externalAccentField;
    private static MethodInfo? _externalOpenDropdownMethod;

    private readonly record struct TextStyleKey(GameFont Font, int FontSize, FontStyle FontStyle, TextAnchor Anchor, bool WordWrap);
    private static readonly Dictionary<TextStyleKey, GUIStyle> TextStyleCache = new();
    private static readonly Dictionary<int, GUIStyle> FieldStyleCache = new();
    private static readonly GUIContent MeasureContent = new();

    public static Color Accent => GetActiveAccent();

    public static Color PrimaryFill
    {
        get
        {
            var a = GetActiveAccent();
            return new Color(a.r * 0.86f, a.g * 0.86f, a.b * 0.95f, 0.24f);
        }
    }

    public static Color PrimaryHoverFill
    {
        get
        {
            var a = GetActiveAccent();
            return new Color(a.r * 0.86f, a.g * 0.86f, a.b * 0.95f, 0.36f);
        }
    }

    public static Color PrimaryPressedFill
    {
        get
        {
            var a = GetActiveAccent();
            return new Color(a.r * 0.86f, a.g * 0.86f, a.b * 0.95f, 0.46f);
        }
    }

    public static Color PrimaryBorder
    {
        get
        {
            var a = GetActiveAccent();
            return new Color(a.r, a.g, a.b, 0.78f);
        }
    }

    public static Color PrimaryHoverBorder => GetActiveAccent();

    private static Color GetActiveAccent()
    {
        EnsureExternalThemeResolved();
        try
        {
            if (_externalAccentProp != null)
            {
                var val = _externalAccentProp.GetValue(null);
                if (val is Color c) return c;
            }
            if (_externalAccentField != null)
            {
                var val = _externalAccentField.GetValue(null);
                if (val is Color c) return c;
            }
        }
        catch
        {
            // Ignore reflection errors and fall back to default accent
        }

        return DefaultAccent;
    }

    private static void EnsureExternalThemeResolved()
    {
        if (_externalThemeChecked) return;
        _externalThemeChecked = true;

        try
        {
            var themeType = AccessTools.TypeByName("UiAndUiui.UiTheme")
                            ?? AccessTools.TypeByName("UiAndUiui.UiGameSkin");
            if (themeType != null)
            {
                _externalAccentProp = AccessTools.Property(themeType, "Accent");
                if (_externalAccentProp == null)
                {
                    _externalAccentField = AccessTools.Field(themeType, "Accent");
                }
            }

            var gameSkinType = AccessTools.TypeByName("UiAndUiui.UiGameSkin");
            if (gameSkinType != null)
            {
                _externalOpenDropdownMethod = AccessTools.Method(
                    gameSkinType,
                    "OpenDropdownMenu",
                    new[] { typeof(List<FloatMenuOption>), typeof(string) });
            }
        }
        catch
        {
            // Optional integration; safe to ignore
        }
    }

    public static void DrawOnePixelBorder(Rect rect, Color color)
    {
        if (rect.width <= 0f || rect.height <= 0f) return;
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 1f), color);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 1f, rect.height), color);
        Widgets.DrawBoxSolid(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
    }

    public static void DrawWindowFrame(Rect rect, bool fullscreen = false)
    {
        if (rect.width <= 0f || rect.height <= 0f) return;
        Widgets.DrawBoxSolid(rect, fullscreen ? FullscreenWindowFill : WindowFill);
        DrawOnePixelBorder(rect, WindowBorder);
    }

    public static void DrawHeaderBar(Rect headerRect)
    {
        if (headerRect.width <= 2f || headerRect.height <= 2f) return;
        Widgets.DrawBoxSolid(
            new Rect(headerRect.x + 1f, headerRect.y + 1f, headerRect.width - 2f, headerRect.height - 1f),
            HeaderFill);
        Widgets.DrawBoxSolid(new Rect(headerRect.x + 1f, headerRect.yMax - 1f, headerRect.width - 2f, 1f), Divider);
    }

    public static void DrawSection(Rect rect, bool topBorder = false, bool bottomBorder = false)
    {
        if (rect.width <= 0f || rect.height <= 0f) return;
        Widgets.DrawBoxSolid(rect, SectionFill);
        if (topBorder)
        {
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 1f), Divider);
        }
        if (bottomBorder)
        {
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), Divider);
        }
    }

    public static void DrawDivider(float x, float y, float width)
    {
        if (width <= 0f) return;
        Widgets.DrawBoxSolid(new Rect(x, y, width, 1f), Divider);
    }

    public static void DrawVerticalDivider(float x, float y, float height)
    {
        if (height <= 0f) return;
        Widgets.DrawBoxSolid(new Rect(x, y, 1f, height), Divider);
    }

    public static float MeasureTextWidth(string text, int fontSize, FontStyle fontStyle)
    {
        if (string.IsNullOrEmpty(text)) return 0f;
        var style = GetTextStyle(GameFont.Small, fontSize, fontStyle, TextAnchor.MiddleLeft, wordWrap: false);
        MeasureContent.text = text;
        return style.CalcSize(MeasureContent).x;
    }

    public static void DrawText(
        Rect rect,
        string text,
        int fontSize,
        FontStyle fontStyle,
        TextAnchor anchor,
        Color color,
        bool ellipsize = false,
        bool wordWrap = false)
    {
        if (string.IsNullOrEmpty(text) || rect.width <= 0f || rect.height <= 0f) return;

        var style = GetTextStyle(GameFont.Small, fontSize, fontStyle, anchor, wordWrap);
        var display = ellipsize && !wordWrap ? Ellipsize(text, rect.width, style) : text;

        var prevColor = GUI.color;
        GUI.color = color;
        GUI.Label(rect, display, style);
        GUI.color = prevColor;
    }

    private static string Ellipsize(string text, float maxWidth, GUIStyle style)
    {
        if (maxWidth <= 8f) return string.Empty;
        MeasureContent.text = text;
        if (style.CalcSize(MeasureContent).x <= maxWidth) return text;

        const string ellipsis = "…";
        MeasureContent.text = ellipsis;
        var ellW = style.CalcSize(MeasureContent).x;
        var target = maxWidth - ellW;
        if (target <= 0f) return ellipsis;

        var lo = 0;
        var hi = text.Length;
        while (lo < hi)
        {
            var mid = (lo + hi + 1) / 2;
            MeasureContent.text = text.Substring(0, mid);
            if (style.CalcSize(MeasureContent).x <= target) lo = mid;
            else hi = mid - 1;
        }
        return lo > 0 ? text.Substring(0, lo) + ellipsis : ellipsis;
    }

    private static GUIStyle GetTextStyle(GameFont font, int fontSize, FontStyle fontStyle, TextAnchor anchor, bool wordWrap)
    {
        var key = new TextStyleKey(font, fontSize, fontStyle, anchor, wordWrap);
        if (TextStyleCache.TryGetValue(key, out var cached)) return cached;

        var prevFont = Text.Font;
        Text.Font = font;
        var style = new GUIStyle(Text.CurFontStyle)
        {
            fontSize = fontSize,
            fontStyle = fontStyle,
            alignment = anchor,
            wordWrap = wordWrap,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0)
        };
        style.normal.textColor = Color.white;
        Text.Font = prevFont;

        TextStyleCache[key] = style;
        return style;
    }

    public static bool PrimaryButton(Rect rect, string label, bool enabled = true, string? tooltip = null)
    {
        var hover = enabled && Mouse.IsOver(rect);
        var pressed = hover && Input.GetMouseButton(0);

        Color fill;
        Color border;
        Color textColor;
        if (!enabled)
        {
            fill = new Color(1f, 1f, 1f, 0.04f);
            border = new Color(1f, 1f, 1f, 0.08f);
            textColor = new Color(1f, 1f, 1f, 0.34f);
        }
        else
        {
            fill = pressed ? PrimaryPressedFill : (hover ? PrimaryHoverFill : PrimaryFill);
            border = hover ? PrimaryHoverBorder : PrimaryBorder;
            textColor = Color.white;
        }

        Widgets.DrawBoxSolid(rect, fill);
        DrawOnePixelBorder(rect, border);
        DrawText(
            new Rect(rect.x + 6f, rect.y, Mathf.Max(0f, rect.width - 12f), rect.height),
            label,
            13,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            textColor,
            ellipsize: true);

        if (!string.IsNullOrEmpty(tooltip))
        {
            TooltipHandler.TipRegion(rect, tooltip);
        }

        return enabled && Widgets.ButtonInvisible(rect, doMouseoverSound: true);
    }

    public static bool TacticalButton(
        Rect rect,
        string label,
        bool active = false,
        bool enabled = true,
        string? tooltip = null,
        int fontSize = 12)
    {
        var hover = enabled && Mouse.IsOver(rect);
        Color fill;
        Color border;
        Color textColor;

        if (!enabled)
        {
            fill = new Color(1f, 1f, 1f, 0.025f);
            border = new Color(1f, 1f, 1f, 0.07f);
            textColor = new Color(1f, 1f, 1f, 0.30f);
        }
        else if (active)
        {
            fill = hover ? new Color(1f, 1f, 1f, 0.20f) : BtnActiveFill;
            border = BtnActiveBorder;
            textColor = Color.white;
        }
        else
        {
            fill = hover ? BtnHoverFill : BtnFill;
            border = hover ? new Color(1f, 1f, 1f, 0.22f) : BtnBorder;
            textColor = hover ? Color.white : TextPrimary;
        }

        Widgets.DrawBoxSolid(rect, fill);
        DrawOnePixelBorder(rect, border);
        DrawText(
            new Rect(rect.x + 6f, rect.y, Mathf.Max(0f, rect.width - 12f), rect.height),
            label,
            fontSize,
            active ? FontStyle.Bold : FontStyle.Normal,
            TextAnchor.MiddleCenter,
            textColor,
            ellipsize: true);

        if (!string.IsNullOrEmpty(tooltip))
        {
            TooltipHandler.TipRegion(rect, tooltip);
        }

        return enabled && Widgets.ButtonInvisible(rect, doMouseoverSound: true);
    }

    public static bool DropdownButton(
        Rect rect,
        string label,
        bool active = false,
        bool enabled = true,
        string? tooltip = null)
    {
        var hover = enabled && Mouse.IsOver(rect);
        Color fill;
        Color border;
        Color textColor;

        if (!enabled)
        {
            fill = new Color(1f, 1f, 1f, 0.025f);
            border = new Color(1f, 1f, 1f, 0.07f);
            textColor = new Color(1f, 1f, 1f, 0.30f);
        }
        else if (active)
        {
            fill = hover ? new Color(1f, 1f, 1f, 0.20f) : BtnActiveFill;
            border = BtnActiveBorder;
            textColor = Color.white;
        }
        else
        {
            fill = hover ? BtnHoverFill : BtnFill;
            border = hover ? new Color(1f, 1f, 1f, 0.22f) : BtnBorder;
            textColor = hover ? Color.white : TextPrimary;
        }

        Widgets.DrawBoxSolid(rect, fill);
        DrawOnePixelBorder(rect, border);
        DrawText(
            new Rect(rect.x + 8f, rect.y, Mathf.Max(0f, rect.width - 22f), rect.height),
            label,
            12,
            active ? FontStyle.Bold : FontStyle.Normal,
            TextAnchor.MiddleLeft,
            textColor,
            ellipsize: true);

        DrawText(
            new Rect(rect.xMax - 17f, rect.y, 13f, rect.height),
            "▾",
            11,
            FontStyle.Normal,
            TextAnchor.MiddleCenter,
            !enabled ? TextMuted : (hover || active ? Color.white : TextSecondary));

        if (!string.IsNullOrEmpty(tooltip))
        {
            TooltipHandler.TipRegion(rect, tooltip);
        }

        return enabled && Widgets.ButtonInvisible(rect, doMouseoverSound: true);
    }

    public static bool FlatIconButton(
        Rect rect,
        string glyph,
        string? tooltip = null,
        bool enabled = true,
        bool danger = false,
        bool primary = false)
    {
        var hover = enabled && Mouse.IsOver(rect);
        Color fill;
        Color border;
        Color textColor;

        if (!enabled)
        {
            fill = danger ? new Color(185f / 255f, 52f / 255f, 66f / 255f, 0.08f) : new Color(1f, 1f, 1f, 0.025f);
            border = danger ? new Color(220f / 255f, 88f / 255f, 100f / 255f, 0.24f) : new Color(1f, 1f, 1f, 0.07f);
            textColor = new Color(1f, 1f, 1f, 0.30f);
        }
        else if (danger)
        {
            fill = hover ? DestructiveHoverFill : DestructiveFill;
            border = hover ? new Color(235f / 255f, 108f / 255f, 118f / 255f, 0.85f) : DestructiveBorder;
            textColor = hover ? Color.white : Danger;
        }
        else if (primary)
        {
            fill = hover ? PrimaryHoverFill : PrimaryFill;
            border = hover ? PrimaryHoverBorder : PrimaryBorder;
            textColor = Color.white;
        }
        else
        {
            fill = hover ? BtnHoverFill : BtnFill;
            border = hover ? new Color(1f, 1f, 1f, 0.24f) : BtnBorder;
            textColor = hover ? Color.white : TextPrimary;
        }

        Widgets.DrawBoxSolid(rect, fill);
        DrawOnePixelBorder(rect, border);
        DrawText(rect, glyph, 13, FontStyle.Bold, TextAnchor.MiddleCenter, textColor);

        if (enabled && !string.IsNullOrEmpty(tooltip))
        {
            TooltipHandler.TipRegion(rect, tooltip);
        }

        return enabled && Widgets.ButtonInvisible(rect, doMouseoverSound: true);
    }

    public static bool CloseButton(Rect rect, string? tooltip = null)
    {
        tooltip ??= "CBP_Window_Close".Translate().Resolve();
        var hover = Mouse.IsOver(rect);
        Widgets.DrawBoxSolid(rect, hover ? DestructiveHoverFill : BtnFill);
        DrawOnePixelBorder(rect, hover ? DestructiveBorder : BtnBorder);
        DrawText(rect, "×", 15, FontStyle.Bold, TextAnchor.MiddleCenter, hover ? Color.white : TextSecondary);

        if (!string.IsNullOrEmpty(tooltip))
        {
            TooltipHandler.TipRegion(rect, tooltip);
        }

        return Widgets.ButtonInvisible(rect, doMouseoverSound: true);
    }

    public static string TextField(
        Rect rect,
        string value,
        string controlName,
        string? placeholder = null,
        int maxLength = 0,
        bool enabled = true,
        int fontSize = 13)
    {
        var focused = enabled && string.Equals(GUI.GetNameOfFocusedControl(), controlName, StringComparison.Ordinal);
        var hover = enabled && Mouse.IsOver(rect);
        var border = !enabled
            ? new Color(1f, 1f, 1f, 0.07f)
            : (focused ? FieldFocusBorder : (hover ? new Color(1f, 1f, 1f, 0.22f) : FieldBorder));

        Widgets.DrawBoxSolid(rect, FieldFill);
        DrawOnePixelBorder(rect, border);

        var style = GetFlatFieldStyle(fontSize);
        var textColor = enabled ? TextPrimary : TextMuted;
        style.normal.textColor = textColor;
        style.hover.textColor = textColor;
        style.focused.textColor = Color.white;
        style.active.textColor = Color.white;

        var ev = Event.current;
        if (enabled && ev != null && ev.type == EventType.MouseDown && ev.button == 0 && rect.Contains(ev.mousePosition))
        {
            GUI.FocusControl(controlName);
        }

        var inner = new Rect(rect.x + 2f, rect.y + 1f, Mathf.Max(0f, rect.width - 4f), Mathf.Max(0f, rect.height - 2f));
        var prevEnabled = GUI.enabled;
        GUI.enabled = enabled;
        GUI.SetNextControlName(controlName);
        var next = maxLength > 0
            ? (GUI.TextField(inner, value ?? string.Empty, maxLength, style) ?? string.Empty)
            : (GUI.TextField(inner, value ?? string.Empty, style) ?? string.Empty);
        GUI.enabled = prevEnabled;

        if (string.IsNullOrEmpty(next) && !focused && !string.IsNullOrEmpty(placeholder))
        {
            DrawText(
                new Rect(rect.x + 9f, rect.y, Mathf.Max(0f, rect.width - 14f), rect.height),
                placeholder!,
                Mathf.Max(11, fontSize - 1),
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                TextMuted,
                ellipsize: true);
        }

        return next;
    }

    public static int SegmentedToggle(
        Rect rect,
        string leftLabel,
        string rightLabel,
        bool rightSelected,
        bool enabled = true,
        string? leftTip = null,
        string? rightTip = null)
    {
        Widgets.DrawBoxSolid(rect, FieldFill);
        DrawOnePixelBorder(rect, FieldBorder);

        var split = Mathf.Round(rect.width * 0.56f);
        var leftRect = new Rect(rect.x + 1f, rect.y + 1f, Mathf.Max(20f, split - 1f), Mathf.Max(10f, rect.height - 2f));
        var rightRect = new Rect(leftRect.xMax, rect.y + 1f, Mathf.Max(20f, rect.xMax - 1f - leftRect.xMax), Mathf.Max(10f, rect.height - 2f));

        var leftClicked = DrawSegment(leftRect, leftLabel, !rightSelected, enabled, leftTip);
        Widgets.DrawBoxSolid(new Rect(leftRect.xMax, rect.y + 1f, 1f, rect.height - 2f), FieldBorder);
        var rightClicked = DrawSegment(rightRect, rightLabel, rightSelected, enabled, rightTip);

        if (leftClicked) return 0;
        if (rightClicked) return 1;
        return -1;

        static bool DrawSegment(Rect segRect, string segLabel, bool selected, bool segEnabled, string? tip)
        {
            var hover = segEnabled && Mouse.IsOver(segRect);
            if (selected)
            {
                Widgets.DrawBoxSolid(segRect, BtnActiveFill);
            }
            else if (hover)
            {
                Widgets.DrawBoxSolid(segRect, RowHoverFill);
            }

            var color = !segEnabled
                ? TextMuted
                : (selected ? Color.white : (hover ? TextPrimary : TextSecondary));
            DrawText(
                new Rect(segRect.x + 3f, segRect.y, Mathf.Max(0f, segRect.width - 6f), segRect.height),
                segLabel,
                11,
                selected ? FontStyle.Bold : FontStyle.Normal,
                TextAnchor.MiddleCenter,
                color,
                ellipsize: true);

            if (!string.IsNullOrEmpty(tip))
            {
                TooltipHandler.TipRegion(segRect, tip);
            }

            return segEnabled && Widgets.ButtonInvisible(segRect, doMouseoverSound: true);
        }
    }

    public static void Checkbox(Rect rect, string label, ref bool value, string? tooltip = null, bool disabled = false)
    {
        var hover = !disabled && Mouse.IsOver(rect);
        var boxRect = new Rect(rect.x, rect.y + (rect.height - 20f) * 0.5f, 20f, 20f);
        var fill = value ? CheckOnFill : CheckOffFill;
        var border = value ? CheckOnBorder : CheckOffBorder;
        var mark = value ? CheckOnMark : CheckOffMark;
        if (disabled)
        {
            fill.a *= 0.45f;
            border.a *= 0.45f;
            mark.a *= 0.45f;
        }
        else if (hover)
        {
            fill.a = Mathf.Min(1f, fill.a + 0.12f);
            border.a = Mathf.Min(1f, border.a + 0.18f);
        }

        Widgets.DrawBoxSolid(boxRect, fill);
        DrawOnePixelBorder(boxRect, border);
        DrawText(boxRect, value ? "✓" : "×", 12, FontStyle.Bold, TextAnchor.MiddleCenter, mark);

        DrawText(
            new Rect(rect.x + 26f, rect.y, Mathf.Max(0f, rect.width - 26f), rect.height),
            label,
            12,
            FontStyle.Normal,
            TextAnchor.MiddleLeft,
            disabled ? TextMuted : (hover ? Color.white : TextPrimary),
            ellipsize: true);

        if (!string.IsNullOrEmpty(tooltip))
        {
            TooltipHandler.TipRegion(rect, tooltip);
        }

        if (!disabled && Widgets.ButtonInvisible(rect, doMouseoverSound: true))
        {
            value = !value;
            if (value) SoundDefOf.Checkbox_TurnedOn.PlayOneShotOnCamera();
            else SoundDefOf.Checkbox_TurnedOff.PlayOneShotOnCamera();
        }
    }

    public static void OpenDropdownMenu(List<FloatMenuOption> options, string? selectedLabel = null)
    {
        EnsureExternalThemeResolved();
        if (_externalOpenDropdownMethod != null)
        {
            try
            {
                _externalOpenDropdownMethod.Invoke(null, new object?[] { options, selectedLabel });
                return;
            }
            catch
            {
                // Fall back to vanilla FloatMenu
            }
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static GUIStyle GetFlatFieldStyle(int fontSize)
    {
        if (FieldStyleCache.TryGetValue(fontSize, out var cached)) return cached;

        var prevFont = Text.Font;
        Text.Font = GameFont.Small;
        var style = new GUIStyle(Text.CurFontStyle)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Normal,
            padding = new RectOffset(7, 7, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip,
            wordWrap = false,
            richText = false,
            border = new RectOffset(0, 0, 0, 0)
        };
        style.normal = new GUIStyleState();
        style.hover = new GUIStyleState();
        style.active = new GUIStyleState();
        style.focused = new GUIStyleState();
        style.onNormal = new GUIStyleState();
        style.onHover = new GUIStyleState();
        style.onActive = new GUIStyleState();
        style.onFocused = new GUIStyleState();
        Text.Font = prevFont;

        FieldStyleCache[fontSize] = style;
        return style;
    }
}
