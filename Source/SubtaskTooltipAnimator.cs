using RimWorld;
using UnityEngine;
using Verse;

namespace ChooseBestPriority;

/// <summary>
/// RimWorld-styled hover tooltips for WorkGiverDef subtasks: Russian description + a live mini-animation
/// built ONLY from real game sprites (ThingDef icons, terrain, motes, UI icons, pawn portraits).
/// Solid rectangles are used strictly for UI chrome (backgrounds, grid, borders, progress bar).
/// </summary>
internal static class SubtaskTooltipAnimator
{
    public const float AnimWidth = 236f;
    public const float AnimHeight = 84f;
    private const float TooltipWidth = 262f;
    private const float Pad = 10f;
    private const float GroundY = 64f;
    private const float TargetX = 160f;
    private const float HumanSize = 38f;

    private static readonly Color BgColor = new(0.075f, 0.085f, 0.098f, 0.96f);
    private static readonly Color BorderColor = PriorityUiSkin.WindowBorder;
    private static readonly Color StageBgColor = new(0.04f, 0.05f, 0.06f, 0.92f);
    private static readonly Color StageGridColor = new(1f, 1f, 1f, 0.05f);
    private static readonly Color TitleColor = new(0.95f, 0.96f, 0.98f, 1f);
    private static readonly Color DescColor = new(0.80f, 0.84f, 0.88f, 0.95f);
    private static readonly Color AccentGreen = new(0.32f, 0.82f, 0.48f, 1f);
    private static readonly Color AccentBlue = new(0.38f, 0.68f, 0.98f, 1f);
    private static readonly Color AccentAmber = new(0.96f, 0.72f, 0.28f, 1f);
    private static readonly Color AccentRed = new(0.92f, 0.34f, 0.34f, 1f);
    private static readonly Color AccentNeutral = new(0.75f, 0.78f, 0.84f, 1f);
    private static readonly Color PaintColor = new(0.45f, 0.70f, 1f, 1f);

    private static readonly Vector2 PortraitSize = new(64f, 64f);
    private static readonly Vector3 PortraitCamOffset = new(0f, 0f, 0.08f);

    // ---- per-frame scene state (UI is single-threaded) -------------------------
    private static SubtaskAnimSpec _s = null!;
    private static Pawn? _pawn;
    private static float _c;
    private static float _t;
    private static Color _accent;

    // ---- caches ------------------------------------------------------------
    private static readonly Dictionary<string, SubtaskAnimSpec> SpecCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Texture2D?> TexCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, ThingDef?> ThingCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Texture2D?> TerrainCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<SecondaryActorKind, Pawn?> RoleCache = new();
    private static float _roleCacheTime = -999f;
    private static Pawn? _roleCachePawn;

    public static void Reset()
    {
        _pawn = null;
        _roleCachePawn = null;
        _roleCacheTime = -999f;
        RoleCache.Clear();
        SpecCache.Clear();
    }

    // =====================================================================
    // Tooltip layout
    // =====================================================================

    public static void DrawHoverTooltip(Rect windowBounds, WorkGiverDef wg, Pawn? pawn)
    {
        var title = GetSubtaskTitle(wg);
        var desc = GetSubtaskDescription(wg);
        var modSource = GetModSourceLabel(wg);
        var spec = GetSpec(wg);

        var prevFont = Text.Font;
        var prevWrap = Text.WordWrap;
        var prevAnchor = Text.Anchor;
        var prevColor = GUI.color;
        try
        {
            Text.Font = GameFont.Tiny;
            Text.WordWrap = true;
            var descHeight = Mathf.Max(28f, Text.CalcHeight(desc, TooltipWidth - Pad * 2f));
            var modSourceHeight = !string.IsNullOrEmpty(modSource)
                ? Text.CalcHeight(modSource, TooltipWidth - Pad * 2f) + 3f
                : 0f;
            Text.Font = GameFont.Small;
            var titleHeight = Mathf.Max(20f, Text.CalcHeight(title, TooltipWidth - Pad * 2f));

            var totalHeight = Pad + titleHeight + modSourceHeight + 4f + descHeight + 8f + AnimHeight + Pad;

            var mouse = Event.current.mousePosition;
            var x = mouse.x + 18f;
            var y = mouse.y + 18f;
            if (x + TooltipWidth > windowBounds.xMax - 8f)
            {
                x = mouse.x - TooltipWidth - 14f;
            }
            if (y + totalHeight > windowBounds.yMax - 8f)
            {
                y = windowBounds.yMax - totalHeight - 8f;
            }
            x = Mathf.Max(windowBounds.x + 8f, x);
            y = Mathf.Max(windowBounds.y + 8f, y);

            var tipRect = new Rect(x, y, TooltipWidth, totalHeight);
            Widgets.DrawBoxSolid(tipRect, BgColor);
            PriorityUiSkin.DrawOnePixelBorder(tipRect, BorderColor);

            var curY = tipRect.y + Pad;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = TitleColor;
            Widgets.Label(new Rect(tipRect.x + Pad, curY, TooltipWidth - Pad * 2f, titleHeight), title);
            curY += titleHeight;

            if (!string.IsNullOrEmpty(modSource))
            {
                Text.Font = GameFont.Tiny;
                GUI.color = AccentBlue;
                Widgets.Label(new Rect(tipRect.x + Pad, curY, TooltipWidth - Pad * 2f, modSourceHeight), modSource);
                curY += modSourceHeight;
            }
            curY += 4f;

            Text.Font = GameFont.Tiny;
            GUI.color = DescColor;
            Widgets.Label(new Rect(tipRect.x + Pad, curY, TooltipWidth - Pad * 2f, descHeight), desc);
            curY += descHeight + 8f;

            GUI.color = Color.white;
            var stageRect = new Rect(tipRect.x + (TooltipWidth - AnimWidth) * 0.5f, curY, AnimWidth, AnimHeight);
            DrawScenarioAnimation(stageRect, spec, GetBadgeLabel(wg, spec), pawn);
        }
        finally
        {
            GUI.color = prevColor;
            Text.WordWrap = prevWrap;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    public static string GetSubtaskTitle(WorkGiverDef wg)
    {
        if (!string.IsNullOrEmpty(wg.label))
        {
            return wg.label.CapitalizeFirst();
        }
        if (!string.IsNullOrEmpty(wg.verb))
        {
            return wg.verb.CapitalizeFirst();
        }
        return wg.defName;
    }

    public static string? GetModSourceShortName(WorkGiverDef wg)
    {
        var pack = wg.modContentPack;
        if (pack == null || pack.IsOfficialMod || string.IsNullOrEmpty(pack.Name))
        {
            return null;
        }
        return pack.Name;
    }

    public static string? GetModSourceLabel(WorkGiverDef wg)
    {
        var name = GetModSourceShortName(wg);
        return name != null ? "CBP_ModSource".Translate(name).Resolve() : null;
    }

    public static string? GetClarifyingHint(WorkGiverDef wg)
    {
        var key = "CBP_Hint_" + wg.defName;
        if (key.CanTranslate())
        {
            return key.Translate().Resolve();
        }
        return SubtaskAnimCatalog.GetClarifyingHint(wg.defName);
    }

    public static string GetSubtaskDescription(WorkGiverDef wg)
    {
        var hint = GetClarifyingHint(wg);
        if (!string.IsNullOrEmpty(hint))
        {
            return char.ToUpper(hint[0]) + hint.Substring(1) + ".";
        }

        var descKey = "CBP_Desc_" + wg.defName;
        if (descKey.CanTranslate())
        {
            return descKey.Translate().Resolve();
        }

        var known = SubtaskAnimCatalog.GetKnownDescription(wg.defName);
        if (!string.IsNullOrEmpty(known))
        {
            return known;
        }

        if (!string.IsNullOrEmpty(wg.description))
        {
            return wg.description;
        }

        var wtLabel = wg.workType?.labelShort?.CapitalizeFirst() ?? "CBP_Tooltip_FallbackWork".Translate().Resolve();
        var gerund = !string.IsNullOrEmpty(wg.gerund) ? wg.gerund : wg.verb;
        if (!string.IsNullOrEmpty(gerund))
        {
            return $"{wtLabel}: {gerund}.";
        }
        return "CBP_Tooltip_FallbackDesc".Translate(GetSubtaskTitle(wg), wtLabel).Resolve();
    }

    private static string GetBadgeLabel(WorkGiverDef wg, SubtaskAnimSpec spec)
    {
        var explicitKey = "CBP_Badge_" + wg.defName;
        if (explicitKey.CanTranslate())
        {
            return explicitKey.Translate().Resolve();
        }
        if (!string.IsNullOrEmpty(spec.Badge))
        {
            var fbKey = "CBP_BadgeFallback_" + spec.Badge.Replace(" ", "_").Replace("/", "_");
            if (fbKey.CanTranslate())
            {
                return fbKey.Translate().Resolve();
            }
        }
        return spec.Badge;
    }

    private static SubtaskAnimSpec GetSpec(WorkGiverDef wg)
    {
        if (SpecCache.TryGetValue(wg.defName, out var cached))
        {
            return cached;
        }
        string? billGiver = null;
        var fixedGivers = wg.fixedBillGiverDefs;
        if (fixedGivers != null && fixedGivers.Count > 0 && fixedGivers[0] != null)
        {
            billGiver = fixedGivers[0].defName;
        }
        var spec = SubtaskAnimCatalog.Resolve(wg.defName, wg.workType?.defName, wg.giverClass?.Name, billGiver);
        SpecCache[wg.defName] = spec;
        return spec;
    }

    // =====================================================================
    // Stage
    // =====================================================================

    private static void DrawScenarioAnimation(Rect stage, SubtaskAnimSpec spec, string badgeText, Pawn? pawn)
    {
        _s = spec;
        _pawn = pawn;
        _t = Time.realtimeSinceStartup;
        _c = Mathf.Repeat(_t * 0.26f, 1f);
        _accent = spec.Accent switch
        {
            AnimAccent.Green => AccentGreen,
            AnimAccent.Blue => AccentBlue,
            AnimAccent.Amber => AccentAmber,
            AnimAccent.Red => AccentRed,
            _ => AccentNeutral
        };

        if (_roleCachePawn != pawn || _t - _roleCacheTime > 3f)
        {
            RoleCache.Clear();
            _roleCachePawn = pawn;
            _roleCacheTime = _t;
        }

        var prevColor = GUI.color;
        GUI.BeginGroup(stage);
        try
        {
            GUI.color = Color.white;
            var local = new Rect(0f, 0f, stage.width, stage.height);
            Widgets.DrawBoxSolid(local, StageBgColor);
            for (var gx = 22f; gx < local.width; gx += 22f)
            {
                Widgets.DrawBoxSolid(new Rect(gx, 1f, 1f, local.height - 2f), StageGridColor);
            }
            Widgets.DrawBoxSolid(new Rect(1f, GroundY + 6f, local.width - 2f, local.height - GroundY - 7f), new Color(1f, 1f, 1f, 0.03f));
            Widgets.DrawBoxSolid(new Rect(1f, GroundY + 6f, local.width - 2f, 1f), new Color(1f, 1f, 1f, 0.12f));

            switch (spec.Archetype)
            {
                case MiniAnimArchetype.Firefight:
                    DrawFirefight();
                    break;
                case MiniAnimArchetype.SelfGoToBed:
                    DrawSelfGoToBed();
                    break;
                case MiniAnimArchetype.RescueOrCarryPawnToTarget:
                    DrawRescue();
                    break;
                case MiniAnimArchetype.ReleaseActor:
                    DrawRelease();
                    break;
                case MiniAnimArchetype.RopeAnimalToPen:
                    DrawRope();
                    break;
                case MiniAnimArchetype.WalkAcrossTiles:
                    DrawWalkAcrossTiles();
                    break;
                default:
                    DrawActOnTarget();
                    break;
            }

            DrawTinyLabel(new Rect(6f, 2f, 130f, 12f), badgeText, _accent, TextAnchor.MiddleLeft);
            DrawOutline(local, BorderColor);
        }
        finally
        {
            GUI.color = prevColor;
            GUI.EndGroup();
        }
    }

    // =====================================================================
    // Timeline helpers
    // =====================================================================

    private static float Phase(float c, float start, float end) =>
        Mathf.Clamp01((c - start) / Mathf.Max(0.0001f, end - start));

    private static float Smooth(float t) => t * t * (3f - 2f * t);

    private static float WalkBob(float phase, float steps) =>
        Mathf.Abs(Mathf.Sin(phase * Mathf.PI * steps)) * 2.5f;

    /// <summary>phase 0 = approach, 1 = act, 2 = leave.</summary>
    private static void Timeline(float a, float b, float standX, out float x, out float bob, out float act, out int phase)
    {
        const float startX = -22f;
        const float endX = AnimWidth + 22f;
        if (_c < a)
        {
            var p = Smooth(Phase(_c, 0f, a));
            x = Mathf.Lerp(startX, standX, p);
            bob = WalkBob(p, Mathf.Max(3f, (standX - startX) / 22f));
            act = 0f;
            phase = 0;
        }
        else if (_c < b)
        {
            x = standX;
            bob = 0f;
            act = Phase(_c, a, b);
            phase = 1;
        }
        else
        {
            var p = Smooth(Phase(_c, b, 1f));
            x = Mathf.Lerp(standX, endX, p);
            bob = WalkBob(p, Mathf.Max(3f, (endX - standX) / 22f));
            act = 1f;
            phase = 2;
        }
    }

    /// <summary>Work progress: 0 before, eased during act, 1 after, resets smoothly at loop end.</summary>
    private static float Prog(int phase, float act)
    {
        if (phase == 0) return 0f;
        if (phase == 1) return Smooth(act);
        return _c < 0.93f ? 1f : 1f - Phase(_c, 0.93f, 1f);
    }

    private static float LoopFade() =>
        Mathf.Clamp01(_c / 0.05f) * (_c > 0.94f ? 1f - Phase(_c, 0.94f, 1f) : 1f);

    // =====================================================================
    // Generic "walk up, do something to a target / actor, leave" scene
    // =====================================================================

    private static void DrawActOnTarget()
    {
        var s = _s;
        var at = s.Archetype;
        var tx = TargetX;

        var hasActor = s.Actor != SecondaryActorKind.None;
        var corpseCarried = at == MiniAnimArchetype.DeliverItemToTarget && s.Has(AnimFlags.CremateCorpse);
        var actorOnStage = hasActor && !corpseCarried;
        var isWater = s.Has(AnimFlags.ShowWaterBackground);
        var hasTarget = s.Target.HasValue && !isWater;
        var inBed = actorOnStage && at == MiniAnimArchetype.InteractWithBedOrPatient && hasTarget;
        var onGroundDowned = actorOnStage && (s.Actor == SecondaryActorKind.Corpse || at == MiniAnimArchetype.StripPawn);
        var hop = at is MiniAnimArchetype.DeliverItemToTarget or MiniAnimArchetype.WorkAtBench
            or MiniAnimArchetype.ConstructOrModifyStructure or MiniAnimArchetype.TreeWork
            or MiniAnimArchetype.MineOrDrill or MiniAnimArchetype.HaulMerge;
        var isHunt = at == MiniAnimArchetype.HuntRanged;
        var isFish = at == MiniAnimArchetype.Fishing;
        var isSelf = at == MiniAnimArchetype.TendSelf;
        var isFlick = at == MiniAnimArchetype.FlickOrToggle;
        var isStrip = at == MiniAnimArchetype.StripPawn;
        var isMerge = at == MiniAnimArchetype.HaulMerge;
        var swinging = at == MiniAnimArchetype.SocialOrWardenStanding && s.Has(AnimFlags.TargetFadesOut);

        float a;
        float b;
        switch (at)
        {
            case MiniAnimArchetype.DeliverItemToTarget:
            case MiniAnimArchetype.HaulMerge:
                a = 0.40f; b = 0.72f; break;
            case MiniAnimArchetype.HuntRanged:
                a = 0.26f; b = 0.82f; break;
            case MiniAnimArchetype.TendSelf:
                a = 0.30f; b = 0.78f; break;
            default:
                a = 0.34f; b = 0.78f; break;
        }
        if (s.Has(AnimFlags.UrgentSpeed))
        {
            a *= 0.85f;
        }

        float standX = isHunt ? 70f : isFish ? 96f : isWater ? 96f : isSelf ? 112f : tx - 36f;
        float px;
        float bob;
        float act;
        int phase;
        var facing = Rot4.East;
        if (isFish)
        {
            if (_c < a)
            {
                var p = Smooth(Phase(_c, 0f, a));
                px = Mathf.Lerp(-22f, standX, p);
                bob = WalkBob(p, 5f);
                act = 0f;
                phase = 0;
            }
            else if (_c < b)
            {
                px = standX;
                bob = 0f;
                act = Phase(_c, a, b);
                phase = 1;
            }
            else
            {
                var p = Smooth(Phase(_c, b, 1f));
                px = Mathf.Lerp(standX, -22f, p);
                bob = WalkBob(p, 5f);
                act = 1f;
                phase = 2;
                facing = Rot4.West;
            }
        }
        else
        {
            Timeline(a, b, standX, out px, out bob, out act, out phase);
        }
        var prog = Prog(phase, act);

        var targetCenter = new Vector2(tx, GroundY - 14f);
        var groundLike = hasTarget && IsGroundLike(s.Target!.Value);
        var landing = actorOnStage ? new Vector2(tx, GroundY - 24f) : groundLike ? new Vector2(tx, GroundY - 6f) : targetCenter;
        var hand = new Vector2(px + 11f, GroundY - bob - 20f);

        if (isWater)
        {
            DrawWater(118f);
        }

        // ---- target layer ----
        var swing = at switch
        {
            MiniAnimArchetype.MineOrDrill => 2.6f,
            MiniAnimArchetype.ConstructOrModifyStructure => 1.2f,
            MiniAnimArchetype.TreeWork => s.Has(AnimFlags.TargetShakes) ? 1.6f : 0.8f,
            _ => 0f
        };
        var shakeX = s.Has(AnimFlags.TargetShakes) && phase == 1 ? Mathf.Sin(_t * 42f) * 1.5f : 0f;

        if (hasTarget)
        {
            DrawTargetLayer(s.Target!.Value, tx, px, bob, phase, act, prog, shakeX);
        }

        // ---- fire on target ----
        if (s.Has(AnimFlags.ShowFireOnTarget))
        {
            float fire;
            if (phase == 0) fire = 0f;
            else if (phase == 1) fire = Mathf.Lerp(0.45f, 1f, Smooth(Phase(act, 0f, 0.3f)));
            else fire = 1f - Phase(_c, b, b + 0.14f);
            if (fire > 0.02f)
            {
                DrawFire(new Vector2(tx, GroundY - 12f), 30f * fire);
            }
        }

        // ---- actor layer ----
        var anchor = new Vector2(tx, GroundY - 46f);
        if (actorOnStage)
        {
            var size = ActorSize(s.Actor);
            var actorAlpha = 1f;
            var angle = 0f;
            var clothes = !(isStrip && prog >= 0.5f);
            Vector2 center;
            if (inBed)
            {
                center = new Vector2(tx, GroundY - 17f);
                angle = 0f;
                anchor = new Vector2(tx, GroundY - 42f);
            }
            else if (onGroundDowned)
            {
                center = new Vector2(tx, GroundY - 9f);
                angle = 90f;
                anchor = new Vector2(tx, GroundY - 26f);
            }
            else
            {
                center = new Vector2(tx, GroundY - size * 0.42f);
                anchor = new Vector2(tx, GroundY - size - 4f);
                if (s.Actor == SecondaryActorKind.AnimalMuffalo || s.Actor == SecondaryActorKind.AnimalCow ||
                    s.Actor == SecondaryActorKind.AnimalDeer || s.Actor == SecondaryActorKind.AnimalHusky)
                {
                    center.y = GroundY - size * 0.38f;
                }
            }

            if (isHunt)
            {
                center.x = tx + 24f;
                anchor.x = center.x;
                angle = 90f * Smooth(Phase(act, 0.6f, 0.8f)) * (phase == 0 ? 0f : 1f);
                if (phase == 2) angle = 90f;
                actorAlpha = LoopFade();
                if (angle > 1f) center.y = Mathf.Lerp(center.y, GroundY - 8f, angle / 90f);
            }
            else if (s.Has(AnimFlags.TargetFadesOut))
            {
                actorAlpha = 1f - prog;
            }

            if (actorAlpha > 0.01f)
            {
                DrawActorAt(s.Actor, center, angle, actorAlpha, clothes, facingLeft: !inBed, forceRot: inBed ? Rot4.South : (Rot4?)null);
                if (s.Has(AnimFlags.ShowPackOnAnimal))
                {
                    var packAlpha = at == MiniAnimArchetype.TakeItemFromTarget ? Mathf.Lerp(1f, 0.35f, prog) : Mathf.Lerp(0.35f, 1f, prog);
                    DrawTex(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), "Things/Pawn/Animal/Muffalo/MuffaloPack_east", packAlpha, null, 0f, true);
                }
            }
        }
        else if (hasTarget)
        {
            anchor = groundLike ? new Vector2(tx, GroundY - 30f) : new Vector2(tx, GroundY - 46f);
        }

        if (isSelf)
        {
            anchor = new Vector2(px, GroundY - bob - HumanSize - 4f);
        }

        // ---- cremation: carried corpse ----
        if (corpseCarried)
        {
            if (phase == 0)
            {
                DrawActorAt(SecondaryActorKind.Corpse, new Vector2(px + 4f, GroundY - bob - 32f), 78f, 1f, true, false);
            }
            else if (phase == 1)
            {
                var hp = Smooth(Phase(act, 0f, 0.3f));
                if (hp < 1f)
                {
                    var pos = Vector2.Lerp(new Vector2(px + 4f, GroundY - 32f), new Vector2(tx, GroundY - 14f), hp);
                    DrawActorAt(SecondaryActorKind.Corpse, pos, 78f, 1f - hp * 0.8f, true, false);
                }
            }
        }

        // ---- main pawn ----
        var pawnX = px;
        DrawMainPawn(pawnX, bob, facing);

        // ---- carry-in ----
        if (s.CarryIn.HasValue)
        {
            var ci = s.CarryIn.Value;
            var rot = s.Has(AnimFlags.CarryInRotated) ? 90f : 0f;
            var csize = s.Has(AnimFlags.CarryInRotated) ? 22f : 16f;
            if (phase == 0)
            {
                DrawSprite(CenteredRect(hand, csize), ci, 1f, null, rot);
            }
            else if (hop)
            {
                var dropGround = s.Has(AnimFlags.DropItemOnGround);
                var land = dropGround ? new Vector2(tx - 26f, GroundY - 6f) : landing;
                if (phase == 1)
                {
                    var hp = Smooth(Phase(act, 0f, 0.28f));
                    if (hp < 1f)
                    {
                        var pos = Vector2.Lerp(hand, land, hp);
                        pos.y -= Mathf.Sin(hp * Mathf.PI) * 8f;
                        DrawSprite(CenteredRect(pos, csize), ci, 1f, null, rot * (1f - hp));
                    }
                    else if (dropGround)
                    {
                        DrawSprite(CenteredRect(land, 16f), ci, 1f, null, 0f);
                    }
                    else if (isMerge)
                    {
                        // merged into the stack, nothing to draw
                    }
                }
                else if (dropGround)
                {
                    DrawSprite(CenteredRect(land, 16f), ci, _c > 0.93f ? 1f - Phase(_c, 0.93f, 1f) : 1f, null, 0f);
                }
            }
            else if (phase < 2)
            {
                var itemAngle = swinging ? Mathf.Sin(_t * 14f) * 35f : 0f;
                var pos = swinging && phase == 1 ? hand + new Vector2(2f, -4f) : hand;
                DrawSprite(CenteredRect(pos, csize), ci, 1f, null, itemAngle);
            }
            else
            {
                var fade = 1f - Phase(_c, b, b + 0.1f);
                if (fade > 0.02f)
                {
                    DrawSprite(CenteredRect(hand, csize), ci, fade, null, 0f);
                }
            }
        }

        // ---- merge stack on the ground ----
        if (isMerge)
        {
            var stackScale = Mathf.Lerp(1f, 1.3f, prog);
            DrawSprite(CenteredRect(new Vector2(tx + 6f, GroundY - 8f), 20f * stackScale), s.CarryIn ?? default, 1f, null, 0f);
        }

        // ---- carry-out ----
        if (s.CarryOut.HasValue)
        {
            var co = s.CarryOut.Value;
            if (phase == 1 && act > 0.82f)
            {
                var q = Smooth(Phase(act, 0.82f, 1f));
                var from = actorOnStage ? new Vector2(tx, GroundY - 24f) : targetCenter;
                var to = new Vector2(px + 11f, GroundY - 20f);
                var pos = Vector2.Lerp(from, to, q);
                pos.y -= Mathf.Sin(q * Mathf.PI) * 8f;
                DrawSprite(CenteredRect(pos, 16f), co, 1f, null, 0f);
            }
            else if (phase == 2)
            {
                var fade = _c > 0.95f ? 1f - Phase(_c, 0.95f, 1f) : 1f;
                DrawSprite(CenteredRect(hand, 16f), co, fade, null, 0f);
            }
        }

        // ---- effects ----
        var effectOrigin = isSelf ? new Vector2(px, GroundY - bob - 22f)
            : isFish ? new Vector2(tx - 14f, GroundY - 2f)
            : anchor + new Vector2(0f, 14f);
        if (isHunt)
        {
            DrawHuntFlash(px, phase, act);
            if (phase == 1 && act > 0.6f && s.Effect.HasValue)
            {
                DrawFloat(new Vector2(tx + 24f, GroundY - 18f), s.Effect.Value, 2, 12f, 12f);
            }
        }
        else if (phase == 1)
        {
            var effectOn = !isFlick || (act > 0.35f && act < 0.85f);
            if (effectOn)
            {
                if (s.Has(AnimFlags.RadarPulse) && s.Effect.HasValue)
                {
                    DrawRadarRing(new Vector2(tx, GroundY - 30f), s.Effect.Value);
                }
                else
                {
                    if (s.Effect.HasValue) DrawFloat(effectOrigin, s.Effect.Value, 2, 16f, 13f);
                    if (s.Effect2.HasValue) DrawFloat(effectOrigin + new Vector2(5f, 4f), s.Effect2.Value, 1, 14f, 12f);
                }
            }
        }

        // ---- status icons (before -> after) ----
        if (prog < 0.5f)
        {
            if (s.StatusBefore.HasValue) DrawStatus(anchor, s.StatusBefore.Value, 1f);
        }
        else if (s.StatusAfter.HasValue)
        {
            DrawStatus(anchor, s.StatusAfter.Value, 1f);
        }

        if (s.Has(AnimFlags.ShowProgressBar) && phase == 1)
        {
            DrawProgressBar(new Rect(10f, AnimHeight - 11f, AnimWidth - 20f, 5f), act, _accent);
        }
    }

    private static void DrawTargetLayer(SpriteSpec target, float tx, float px, float bob, int phase, float act, float prog, float shakeX)
    {
        var s = _s;
        var alpha = 1f;
        var scale = 1f;
        Color? tint = null;
        var strip = s.Has(AnimFlags.GroundStrip);
        var center = new Vector2(tx + shakeX, GroundY - 14f);
        var size = strip ? 34f : 40f;
        var at = s.Archetype;
        if (at == MiniAnimArchetype.TreeWork || at == MiniAnimArchetype.MineOrDrill)
        {
            size = 46f;
            center.y = GroundY - 17f;
        }
        if (IsGroundLike(target))
        {
            size = 40f;
            center.y = GroundY - 4f;
            alpha = 0.6f;
        }

        // Roofs: draw two small wall pillars + overhead roof stripes
        if (target.Tex == "UI/Overlays/DiagonalStripesTile")
        {
            var wallSpec = Tx("Things/Building/Linked/WallBricks_MenuIcon");
            DrawSprite(CenteredRect(new Vector2(tx - 18f, GroundY - 12f), 26f), wallSpec, 0.85f, null, 0f);
            DrawSprite(CenteredRect(new Vector2(tx + 18f, GroundY - 12f), 26f), wallSpec, 0.85f, null, 0f);
            var roofAlpha = s.Has(AnimFlags.TargetFadesOut) ? 1f - prog : Mathf.Lerp(0.25f, 0.9f, prog);
            if (roofAlpha > 0.02f)
            {
                var roofRect = new Rect(tx - 28f, 16f, 56f, 16f);
                DrawSprite(roofRect, target, roofAlpha, _accent, 0f);
            }
            return;
        }

        if (s.Has(AnimFlags.TargetFadesOut))
        {
            alpha *= 1f - prog;
        }

        if (s.Has(AnimFlags.PaintEffect))
        {
            var k = s.Has(AnimFlags.RemoveOverlay) ? 1f - prog : prog;
            tint = Color.Lerp(Color.white, PaintColor, k);
        }

        SpriteSpec? second = s.Target2;
        var secondAlpha = 0f;
        if (second.HasValue)
        {
            if (at == MiniAnimArchetype.DeliverItemToTarget)
            {
                alpha = 0.7f;
                secondAlpha = 0.45f + 0.15f * prog;
            }
            else if (s.Has(AnimFlags.SwapToSecondaryTarget))
            {
                alpha *= 1f - prog;
                secondAlpha = prog;
            }
            else if (s.Has(AnimFlags.TargetBecomesSolid))
            {
                secondAlpha = prog;
            }
        }
        else if (s.Has(AnimFlags.TargetBecomesSolid))
        {
            if (at == MiniAnimArchetype.TreeWork)
            {
                scale = Mathf.Lerp(0.3f, 1f, prog);
            }
            else
            {
                alpha *= Mathf.Lerp(0.3f, 1f, prog);
            }
        }

        // Toggle (switch): swap to the "on" sprite at mid-act
        if (at == MiniAnimArchetype.FlickOrToggle && second.HasValue)
        {
            secondAlpha = phase == 0 ? 0f : (act > 0.45f || phase == 2 ? 1f : 0f);
            alpha = 1f - secondAlpha;
        }

        // Uninstall / extract: the target travels into the pawn's hands
        if (s.Has(AnimFlags.CarryTargetAway) && phase >= 1)
        {
            var carry = phase == 1 ? Smooth(Phase(act, 0.7f, 1f)) : 1f;
            if (carry > 0f)
            {
                scale *= Mathf.Lerp(1f, 0.42f, carry);
                var handPos = new Vector2(px + 11f, GroundY - bob - 20f);
                center = Vector2.Lerp(center, handPos, carry);
                if (phase == 2 && _c > 0.93f) alpha *= 1f - Phase(_c, 0.93f, 1f);
                else if (phase == 2) alpha = 1f;
            }
        }

        if (strip)
        {
            for (var i = -1; i <= 0; i++)
            {
                var r = CenteredRect(new Vector2(center.x + i * 34f + 17f, GroundY + 1f), size * scale);
                if (alpha > 0.01f) DrawSprite(r, target, alpha, tint, 0f);
                if (second.HasValue && secondAlpha > 0.01f) DrawSprite(r, second.Value, secondAlpha, tint, 0f);
            }
            return;
        }

        var rect = CenteredRect(new Vector2(center.x, center.y + size * (1f - scale) * 0.5f), size * scale);
        if (alpha > 0.01f) DrawSprite(rect, target, alpha, tint, 0f);
        if (second.HasValue && secondAlpha > 0.01f) DrawSprite(CenteredRect(center, size), second.Value, secondAlpha, tint, 0f);
    }

    private static void DrawHuntFlash(float px, int phase, float act)
    {
        if (phase != 1) return;
        var flash = Tx("Things/Mote/ShotFlash");
        foreach (var shot in new[] { 0.28f, 0.58f })
        {
            var d = Mathf.Abs(act - shot);
            if (d < 0.07f)
            {
                DrawSprite(CenteredRect(new Vector2(px + 28f, GroundY - 22f), 22f * (1f - d / 0.07f) + 6f), flash, 1f, null, 0f);
            }
        }
    }

    // =====================================================================
    // Dedicated scenes
    // =====================================================================

    private static void DrawFirefight()
    {
        var tx = TargetX;
        Timeline(0.26f, 0.74f, tx - 52f, out var px, out var bob, out var act, out var phase);

        float scale;
        if (phase == 0) scale = 1f;
        else if (phase == 1) scale = 1f - Smooth(act);
        else scale = _c < 0.9f ? 0f : Phase(_c, 0.9f, 1f);

        if (scale > 0.03f)
        {
            DrawFire(new Vector2(tx, GroundY - 14f), 44f * scale);
        }

        DrawMainPawn(px, bob);

        if (phase == 1)
        {
            var foam = new[]
            {
                Tx("Things/Mote/FoamSpray/Foam_A"),
                Tx("Things/Mote/FoamSpray/Foam_B"),
                Tx("Things/Mote/FoamSpray/Foam_C")
            };
            var from = new Vector2(px + 14f, GroundY - 24f);
            var to = new Vector2(tx - 6f, GroundY - 20f);
            for (var i = 0; i < 4; i++)
            {
                var q = Mathf.Repeat(_t * 2.4f + i * 0.25f, 1f);
                var pos = Vector2.Lerp(from, to, q);
                pos.y -= Mathf.Sin(q * Mathf.PI) * 6f;
                DrawSprite(CenteredRect(pos, 10f + q * 8f), foam[i % 3], Mathf.Clamp01(1.4f - q), null, 0f);
            }
            if (act > 0.15f)
            {
                var pulse = 0.65f + 0.35f * Mathf.Sin(_t * 9f);
                DrawSprite(CenteredRect(new Vector2(tx, GroundY - 22f), 20f), _s.Effect2 ?? Tx("Things/Mote/FeedbackExtinguish"), pulse, null, 0f);
            }
        }
        else if (phase == 2 && _c < 0.74f + 0.18f)
        {
            var q = Phase(_c, 0.74f, 0.92f);
            DrawSprite(CenteredRect(new Vector2(tx, GroundY - 18f - q * 20f), 22f + q * 8f), Tx("Things/Mote/Smoke"), 1f - q, null, 0f);
        }
    }

    private static void DrawSelfGoToBed()
    {
        var s = _s;
        var tx = TargetX;
        var a = s.Has(AnimFlags.UrgentSpeed) ? 0.38f : 0.46f;
        const float lieEnd = 0.88f;

        if (s.Target.HasValue)
        {
            DrawSprite(CenteredRect(new Vector2(tx, GroundY - 14f), 44f), s.Target.Value, 1f, null, 0f);
        }

        float px;
        float bob = 0f;
        var lyingT = 0f;
        if (_c < a)
        {
            var p = Smooth(Phase(_c, 0f, a));
            px = Mathf.Lerp(-22f, tx - 34f, p);
            bob = WalkBob(p, 6f);
        }
        else
        {
            px = tx - 34f;
            lyingT = Smooth(Phase(_c, a, a + 0.1f));
        }

        if (lyingT <= 0f)
        {
            DrawMainPawn(px, bob);
            if (s.StatusBefore.HasValue)
            {
                DrawStatus(new Vector2(px, GroundY - bob - HumanSize - 4f), s.StatusBefore.Value, 1f);
            }
            return;
        }

        var alpha = _c > lieEnd ? 1f - Phase(_c, lieEnd, 1f) : 1f;
        var center = Vector2.Lerp(new Vector2(tx - 34f, GroundY - HumanSize * 0.42f), new Vector2(tx, GroundY - 17f), lyingT);
        var rot = lyingT >= 0.45f ? Rot4.South : Rot4.East;
        DrawHuman(_pawn, center, Mathf.Lerp(HumanSize, 34f, lyingT), rot, 0f, alpha, true, SecondaryActorKind.ColonistAlly);

        if (lyingT >= 1f)
        {
            if (s.StatusAfter.HasValue)
            {
                DrawStatus(new Vector2(tx, GroundY - 44f), s.StatusAfter.Value, alpha);
            }
            if (s.Effect.HasValue)
            {
                DrawFloat(new Vector2(tx + 6f, GroundY - 30f), s.Effect.Value, 2, 18f, 13f);
            }
        }
    }

    private static void DrawRescue()
    {
        var s = _s;
        var tx = TargetX;
        const float groundActorX = 80f;
        const float standX = 58f;

        var kind = s.Actor;
        var human = IsHumanlike(kind);
        var size = ActorSize(kind);
        var downed = s.Has(AnimFlags.SecondaryStartsDowned) || kind == SecondaryActorKind.Corpse;

        float px;
        float bob = 0f;
        if (_c < 0.26f)
        {
            var p = Smooth(Phase(_c, 0f, 0.26f));
            px = Mathf.Lerp(-22f, standX, p);
            bob = WalkBob(p, 4f);
        }
        else if (_c < 0.38f)
        {
            px = standX;
        }
        else if (_c < 0.74f)
        {
            var p = Smooth(Phase(_c, 0.38f, 0.74f));
            px = Mathf.Lerp(standX, tx - 32f, p);
            bob = WalkBob(p, 4f);
        }
        else if (_c < 0.84f)
        {
            px = tx - 32f;
        }
        else
        {
            var p = Smooth(Phase(_c, 0.84f, 1f));
            px = Mathf.Lerp(tx - 32f, AnimWidth + 22f, p);
            bob = WalkBob(p, 4f);
        }

        if (s.Target.HasValue)
        {
            DrawSprite(CenteredRect(new Vector2(tx, GroundY - 14f), 44f), s.Target.Value, 1f, null, 0f);
        }

        var groundCenter = downed
            ? new Vector2(groundActorX, GroundY - 8f)
            : new Vector2(groundActorX, GroundY - size * 0.42f);
        var groundAngle = downed ? 90f : 0f;
        var handCenter = new Vector2(px + 5f, GroundY - bob - 30f);
        var carryAngle = human ? 76f : 0f;
        var placed = new Vector2(tx, human ? GroundY - 17f : GroundY - size * 0.42f);
        var placedAngle = 0f;

        Vector2 center;
        float angle;
        var carried = false;
        if (_c < 0.26f)
        {
            center = groundCenter;
            angle = groundAngle;
        }
        else if (_c < 0.38f)
        {
            var q = Smooth(Phase(_c, 0.26f, 0.38f));
            center = Vector2.Lerp(groundCenter, handCenter, q);
            angle = Mathf.Lerp(groundAngle, carryAngle, q);
            carried = true;
        }
        else if (_c < 0.74f)
        {
            center = handCenter;
            angle = carryAngle;
            carried = true;
        }
        else if (_c < 0.84f)
        {
            var q = Smooth(Phase(_c, 0.74f, 0.84f));
            center = Vector2.Lerp(handCenter, placed, q);
            angle = Mathf.Lerp(carryAngle, placedAngle, q);
            carried = q < 1f;
        }
        else
        {
            center = placed;
            angle = placedAngle;
        }

        var alpha = _c > 0.93f ? 1f - Phase(_c, 0.93f, 1f) : 1f;
        if (_c < 0.04f) alpha = Mathf.Clamp01(_c / 0.04f);

        var inBedAtEnd = _c >= 0.84f && human;
        var actorRot = inBedAtEnd ? Rot4.South : (Rot4?)null;
        if (!carried)
        {
            DrawActorAt(kind, center, angle, alpha, true, facingLeft: !inBedAtEnd, forceRot: actorRot);
        }

        DrawMainPawn(px, bob);

        if (carried)
        {
            DrawActorAt(kind, center, angle, alpha, true, facingLeft: false);
        }

        // status above the patient
        var statusPos = new Vector2(center.x, human ? center.y - 26f : center.y - size * 0.6f - 6f);
        if (_c < 0.84f)
        {
            if (s.StatusBefore.HasValue) DrawStatus(statusPos, s.StatusBefore.Value, alpha);
        }
        else if (s.StatusAfter.HasValue)
        {
            DrawStatus(new Vector2(tx, GroundY - 42f), s.StatusAfter.Value, alpha);
        }
    }

    private static void DrawRelease()
    {
        var s = _s;
        var tx = TargetX;
        var kind = s.Actor;
        var size = ActorSize(kind);

        if (s.Target.HasValue)
        {
            DrawSprite(CenteredRect(new Vector2(tx, GroundY - 14f), 44f), s.Target.Value, 1f, null, 0f);
        }

        Timeline(0.30f, 0.52f, tx - 40f, out var px, out var bob, out var act, out var phase);

        var released = _c >= 0.52f;
        var ax = tx;
        if (released)
        {
            ax = Mathf.Lerp(tx, AnimWidth + 30f, Smooth(Phase(_c, 0.52f, 0.95f)));
        }
        var walk = released ? WalkBob(Phase(_c, 0.52f, 0.95f), 6f) : 0f;
        var animal = kind is SecondaryActorKind.AnimalCow or SecondaryActorKind.AnimalDeer or SecondaryActorKind.AnimalHusky or SecondaryActorKind.AnimalMuffalo;
        var cy = GroundY - size * (animal ? 0.38f : 0.42f) - walk;
        var alpha = Mathf.Clamp01(_c / 0.05f);
        DrawActorAt(kind, new Vector2(ax, cy), 0f, alpha, true, !released);

        DrawMainPawn(px, bob);

        if (!released)
        {
            if (s.StatusBefore.HasValue) DrawStatus(new Vector2(ax, GroundY - size - 4f), s.StatusBefore.Value, 1f);
            if (phase == 1 && s.Effect.HasValue) DrawFloat(new Vector2(ax - 8f, GroundY - 28f), s.Effect.Value, 2, 14f, 12f);
        }
        else if (_c < 0.7f && s.Effect.HasValue)
        {
            DrawFloat(new Vector2(ax, GroundY - size - 2f), s.Effect.Value, 1, 12f, 12f);
        }
    }

    private static void DrawRope()
    {
        var s = _s;
        var tx = TargetX;
        var two = s.Has(AnimFlags.TwoPens);
        var startX = two ? 74f : 100f;
        var penStartX = 74f;
        var kind = s.Actor;
        var size = ActorSize(kind);

        if (s.Target.HasValue)
        {
            DrawSprite(CenteredRect(new Vector2(tx, GroundY + 1f), 34f), s.Target.Value, 1f, null, 0f);
            if (two)
            {
                DrawSprite(CenteredRect(new Vector2(penStartX, GroundY + 1f), 34f), s.Target.Value, 1f, null, 0f);
            }
        }

        float animalX;
        float px;
        float bob = 0f;
        var animalBob = 0f;
        if (_c < 0.28f)
        {
            animalX = startX;
            var p = Smooth(Phase(_c, 0f, 0.28f));
            px = Mathf.Lerp(-22f, startX - 34f, p);
            bob = WalkBob(p, 4f);
        }
        else if (_c < 0.38f)
        {
            animalX = startX;
            px = startX - 34f;
        }
        else if (_c < 0.82f)
        {
            var p = Smooth(Phase(_c, 0.38f, 0.82f));
            animalX = Mathf.Lerp(startX, tx, p);
            px = animalX - 34f;
            bob = WalkBob(p, 5f);
            animalBob = WalkBob(p, 5f) * 0.6f;
        }
        else if (_c < 0.88f)
        {
            animalX = tx;
            px = tx - 34f;
        }
        else
        {
            animalX = tx;
            var p = Smooth(Phase(_c, 0.88f, 1f));
            px = Mathf.Lerp(tx - 34f, AnimWidth + 22f, p);
            bob = WalkBob(p, 4f);
        }

        var alpha = _c > 0.94f ? 1f - Phase(_c, 0.94f, 1f) : Mathf.Clamp01(_c / 0.05f);
        DrawActorAt(kind, new Vector2(animalX, GroundY - size * 0.38f - animalBob), 0f, alpha, true, false);
        DrawMainPawn(px, bob);

        if (_c >= 0.3f && _c < 0.84f && s.StatusBefore.HasValue)
        {
            DrawStatus(new Vector2((px + animalX) * 0.5f + 6f, GroundY - 22f), s.StatusBefore.Value, 1f);
        }
        if (_c >= 0.82f && _c < 0.95f && s.Effect.HasValue)
        {
            DrawFloat(new Vector2(animalX, GroundY - size - 2f), s.Effect.Value, 2, 14f, 12f);
        }
    }

    private static void DrawWalkAcrossTiles()
    {
        var s = _s;
        var strip = s.Has(AnimFlags.GroundStrip);
        var p = Phase(_c, 0.04f, 0.92f);
        var pawnX = Mathf.Lerp(-18f, AnimWidth + 18f, p);
        var bob = _c > 0.04f && _c < 0.92f ? WalkBob(p, 11f) : 0f;
        var fadeIn = _c > 0.92f ? Phase(_c, 0.92f, 1f) : 0f;

        if (strip && s.Target.HasValue)
        {
            for (var i = 0; i < 4; i++)
            {
                var sx = 32f + i * 44f;
                DrawSprite(new Rect(sx, GroundY - 10f, 36f, 18f), s.Target.Value, 0.9f, null, 0f);
            }
        }

        var passedAny = false;
        for (var i = 0; i < 4; i++)
        {
            var slotX = 50f + i * 46f;
            var passed = Mathf.Clamp01((pawnX - slotX) / 22f);
            if (passed > 0f) passedAny = true;

            if (strip)
            {
                if (!s.Target2.HasValue) continue;
                float scale;
                if (s.Has(AnimFlags.TargetBecomesSolid))
                {
                    scale = _c > 0.92f ? 1f - fadeIn : passed;
                    scale = Mathf.Max(scale, 0f);
                }
                else
                {
                    scale = _c > 0.92f ? fadeIn : 1f - passed;
                }
                if (scale > 0.03f)
                {
                    var size = 30f * (0.35f + 0.65f * scale);
                    DrawSprite(new Rect(slotX - size * 0.5f, GroundY + 4f - size, size, size), s.Target2.Value, Mathf.Clamp01(scale + 0.2f), null, 0f);
                }
            }
            else if (s.Target.HasValue)
            {
                var spec = i % 2 == 1 && s.Target2.HasValue ? s.Target2.Value : s.Target.Value;
                var alpha = _c > 0.92f ? fadeIn : 1f - passed;
                if (alpha > 0.02f)
                {
                    DrawSprite(CenteredRect(new Vector2(slotX, GroundY - 2f), 26f), spec, alpha, null, 0f);
                }
                if (passed > 0f && passed < 1f && s.Effect.HasValue)
                {
                    DrawSprite(CenteredRect(new Vector2(slotX, GroundY - 10f - passed * 10f), 14f), s.Effect.Value, 1f - passed, null, 0f);
                }
            }

            if (strip && passed > 0f && passed < 1f && s.Effect.HasValue)
            {
                DrawSprite(CenteredRect(new Vector2(slotX, GroundY - 8f - passed * 12f), 14f), s.Effect.Value, 1f - passed, null, 0f);
            }
        }

        if (s.Effect2.HasValue && !strip)
        {
            for (var i = 0; i < 3; i++)
            {
                var q = Mathf.Repeat(_t * 1.6f + i * 0.33f, 1f);
                DrawSprite(CenteredRect(new Vector2(pawnX + 10f + i * 4f, GroundY - 8f - q * 16f), 10f), s.Effect2.Value, 1f - q, null, 0f);
            }
        }

        DrawMainPawn(pawnX, bob);

        if (s.CarryOut.HasValue && passedAny && _c < 0.95f)
        {
            DrawSprite(CenteredRect(new Vector2(pawnX + 11f, GroundY - bob - 20f), 16f), s.CarryOut.Value, 1f, null, 0f);
        }
    }

    // =====================================================================
    // Actors (all real game sprites)
    // =====================================================================

    private static bool IsHumanlike(SecondaryActorKind k) =>
        k is SecondaryActorKind.ColonistAlly or SecondaryActorKind.Prisoner or SecondaryActorKind.Slave
            or SecondaryActorKind.Baby or SecondaryActorKind.Child or SecondaryActorKind.Corpse;

    private static float ActorSize(SecondaryActorKind k) => k switch
    {
        SecondaryActorKind.Baby => 26f,
        SecondaryActorKind.Child => 32f,
        SecondaryActorKind.Corpse => 36f,
        SecondaryActorKind.AnimalCow => 42f,
        SecondaryActorKind.AnimalMuffalo => 44f,
        SecondaryActorKind.AnimalDeer => 38f,
        SecondaryActorKind.AnimalHusky => 30f,
        SecondaryActorKind.Mech => 40f,
        SecondaryActorKind.Entity => 40f,
        _ => HumanSize
    };

    private static void DrawMainPawn(float x, float bob, Rot4? facing = null)
    {
        DrawHuman(_pawn, new Vector2(x, GroundY - bob - HumanSize * 0.42f), HumanSize, facing ?? Rot4.East, 0f, 1f, true,
            SecondaryActorKind.ColonistAlly);
    }

    private static void DrawActorAt(SecondaryActorKind kind, Vector2 center, float angle, float alpha, bool clothes, bool facingLeft, Rot4? forceRot = null)
    {
        var size = ActorSize(kind);
        var rect = CenteredRect(center, size);
        switch (kind)
        {
            case SecondaryActorKind.ColonistAlly:
            case SecondaryActorKind.Prisoner:
            case SecondaryActorKind.Slave:
            case SecondaryActorKind.Baby:
            case SecondaryActorKind.Child:
                DrawHuman(FindRolePawn(kind), center, size, forceRot ?? (facingLeft ? Rot4.West : Rot4.East), angle, alpha, clothes, kind);
                break;
            case SecondaryActorKind.Corpse:
                DrawTex(rect, "Things/Pawn/Humanlike/Bodies/Dessicated/Dessicated_Male_south", alpha, null, angle == 0f ? 90f : angle, false);
                break;
            case SecondaryActorKind.AnimalCow:
                DrawTex(rect, "Things/Pawn/Animal/Cow/Cow_east", alpha, null, angle, facingLeft);
                break;
            case SecondaryActorKind.AnimalMuffalo:
                DrawTex(rect, "Things/Pawn/Animal/Muffalo/Muffalo_east", alpha, null, angle, facingLeft);
                break;
            case SecondaryActorKind.AnimalDeer:
                if (!DrawTex(rect, "Things/Pawn/Animal/Deer/Deer_east", alpha, null, angle, facingLeft))
                {
                    DrawThingIcon(rect, "Deer", null, alpha, null, angle);
                }
                break;
            case SecondaryActorKind.AnimalHusky:
                DrawTex(rect, "Things/Pawn/Animal/Husky/Husky_east", alpha, null, angle, facingLeft);
                break;
            case SecondaryActorKind.Mech:
                if (!DrawThingIcon(rect, "Mech_Constructoid", null, alpha, null, angle) &&
                    !DrawThingIcon(rect, "Mech_Lifter", null, alpha, null, angle))
                {
                    DrawThingIcon(rect, "Turret_MiniTurret", null, alpha, null, angle);
                }
                break;
            case SecondaryActorKind.Entity:
                if (!DrawThingIcon(rect, "Sightstealer", null, alpha, null, angle))
                {
                    DrawTex(rect, "Things/Pawn/Humanlike/Bodies/Dessicated/Dessicated_Male_south", alpha, null, angle, false);
                }
                break;
        }
    }

    private static void DrawHuman(Pawn? pawn, Vector2 center, float size, Rot4 rot, float angle, float alpha, bool clothes, SecondaryActorKind role)
    {
        if (pawn != null)
        {
            // Constant size / offset / zoom + discrete rotation & clothes => RenderTexture cache stays warm.
            var rt = PortraitsCache.Get(pawn, PortraitSize, rot, PortraitCamOffset, 1.15f, true, true, true, clothes);
            if (rt != null)
            {
                DrawTexture(CenteredRect(center, size), rt, alpha, null, angle, false);
                return;
            }
        }
        DrawComposite(center, size, rot, angle, alpha, clothes, role);
    }

    /// <summary>Fallback humanoid made of real body/apparel/head textures (never solid rectangles).</summary>
    private static void DrawComposite(Vector2 center, float size, Rot4 rot, float angle, float alpha, bool clothes, SecondaryActorKind role)
    {
        var side = rot == Rot4.West || rot == Rot4.East ? "east" : "south";
        var flip = rot == Rot4.West;
        var skin = new Color(0.93f, 0.78f, 0.65f, 1f);
        var cloth = role switch
        {
            SecondaryActorKind.Prisoner => new Color(0.95f, 0.62f, 0.30f, 1f),
            SecondaryActorKind.Slave => new Color(0.62f, 0.50f, 0.38f, 1f),
            _ => new Color(0.42f, 0.55f, 0.75f, 1f)
        };

        var baby = role == SecondaryActorKind.Baby;
        var body = baby ? "Things/Pawn/Humanlike/Bodies/Naked_Child_" + side : "Things/Pawn/Humanlike/Bodies/Naked_Male_" + side;
        DrawLayer(center, center, size, body, angle, alpha, skin, flip);
        if (baby)
        {
            DrawLayer(center, center, size, "Things/Pawn/Humanlike/Apparel/SwaddledBaby/Swaddled_Child_" + side, angle, alpha, Color.white, flip);
        }
        else if (clothes)
        {
            DrawLayer(center, center, size, "Things/Pawn/Humanlike/Apparel/Parka/Parka_Male_" + side, angle, alpha, cloth, flip);
        }

        var headCenter = center + new Vector2(side == "east" ? (flip ? -size * 0.06f : size * 0.06f) : 0f, -size * 0.30f);
        DrawLayer(headCenter, center, size * 0.62f, "Things/Pawn/Humanlike/Heads/Male/Male_Average_Normal_" + side, angle, alpha, skin, flip);
    }

    private static void DrawLayer(Vector2 layerCenter, Vector2 pivot, float size, string path, float angle, float alpha, Color tint, bool flip)
    {
        var c = layerCenter;
        if (Mathf.Abs(angle) > 0.01f)
        {
            var rad = angle * Mathf.Deg2Rad;
            var cos = Mathf.Cos(rad);
            var sin = Mathf.Sin(rad);
            var d = layerCenter - pivot;
            c = new Vector2(pivot.x + d.x * cos - d.y * sin, pivot.y + d.x * sin + d.y * cos);
        }
        DrawTex(CenteredRect(c, size), path, alpha, tint, angle, flip);
    }

    private static Pawn? FindRolePawn(SecondaryActorKind kind)
    {
        if (RoleCache.TryGetValue(kind, out var cached))
        {
            if (cached == null || !cached.Destroyed) return cached;
        }

        Pawn? found = null;
        try
        {
            if (kind == SecondaryActorKind.ColonistAlly)
            {
                foreach (var p in GameComponent_AdvancedPriorities.GetAllPlayerColonists())
                {
                    if (p != null && p != _pawn && !p.Dead && p.RaceProps.Humanlike && !p.DevelopmentalStage.Baby() && !p.DevelopmentalStage.Child())
                    {
                        found = p;
                        break;
                    }
                }
            }
            else
            {
                var map = Find.CurrentMap;
                var all = map?.mapPawns?.AllPawnsSpawned;
                if (all != null)
                {
                    for (var i = 0; i < all.Count; i++)
                    {
                        var p = all[i];
                        if (p == null || p == _pawn || p.Dead || !p.RaceProps.Humanlike) continue;
                        var ok = kind switch
                        {
                            SecondaryActorKind.Prisoner => p.IsPrisonerOfColony,
                            SecondaryActorKind.Slave => p.IsSlaveOfColony,
                            SecondaryActorKind.Baby => p.DevelopmentalStage.Baby(),
                            SecondaryActorKind.Child => p.DevelopmentalStage.Child(),
                            _ => false
                        };
                        if (ok)
                        {
                            found = p;
                            break;
                        }
                    }
                }
            }
        }
        catch
        {
            found = null;
        }

        RoleCache[kind] = found;
        return found;
    }

    // =====================================================================
    // Effects / badges / fire
    // =====================================================================

    private static void DrawFire(Vector2 baseCenter, float size)
    {
        var frame = Mathf.FloorToInt(_t * 9f) % 3;
        var name = frame == 0 ? "FireA" : frame == 1 ? "FireB" : "FireC";
        var rect = new Rect(baseCenter.x - size * 0.5f, baseCenter.y + 18f - size, size, size);
        var glow = 0.30f + 0.12f * Mathf.Sin(_t * 11f);
        DrawTex(CenteredRect(new Vector2(baseCenter.x, baseCenter.y + 2f), size * 1.5f), "Things/Mote/FireGlow", glow, new Color(1f, 0.65f, 0.25f, 1f), 0f, false);
        DrawTex(rect, "Things/Special/Fire/" + name, 1f, null, 0f, false);
    }

    private static void DrawFloat(Vector2 origin, SpriteSpec effect, int count, float rise, float size)
    {
        for (var i = 0; i < count; i++)
        {
            var q = Mathf.Repeat(_t * 0.95f + (float)i / count, 1f);
            var wobble = Mathf.Sin((q + i) * 6f) * 4f;
            var pos = new Vector2(origin.x + wobble + (i - (count - 1) * 0.5f) * 8f, origin.y - q * rise);
            var alpha = Mathf.Sin(q * Mathf.PI);
            DrawSprite(CenteredRect(pos, size * (0.75f + 0.45f * q)), effect, alpha, null, 0f);
        }
    }

    private static void DrawRadarRing(Vector2 center, SpriteSpec ring)
    {
        for (var i = 0; i < 2; i++)
        {
            var q = Mathf.Repeat(_t * 0.8f + i * 0.5f, 1f);
            DrawSprite(CenteredRect(center, 12f + q * 56f), ring, 1f - q, _accent, 0f);
        }
    }

    private static void DrawStatus(Vector2 center, SpriteSpec spec, float alpha)
    {
        var bob = Mathf.Sin(_t * 5f) * 1.5f;
        DrawSprite(CenteredRect(new Vector2(center.x, center.y + bob), 16f), spec, alpha, null, 0f);
    }

    private static void DrawWater(float fromX)
    {
        if (!_s.Target.HasValue) return;
        for (var x = fromX; x < AnimWidth; x += 28f)
        {
            DrawSprite(new Rect(x, GroundY - 4f, 28f, 28f), _s.Target.Value, 0.95f, null, 0f);
        }
    }

    // =====================================================================
    // Sprite primitives
    // =====================================================================

    private static SpriteSpec Tx(string path) => new(null, null, path, null, null, null, 0);

    private static Rect CenteredRect(Vector2 c, float size) => new(c.x - size * 0.5f, c.y - size * 0.5f, size, size);

    private static bool IsGroundLike(SpriteSpec s) =>
        s.Tex != null && (s.Tex.StartsWith("UI/Designators/ZoneCreate", StringComparison.Ordinal) || s.Tex.StartsWith("UI/Commands/EnterCave", StringComparison.Ordinal));

    private static Color FromArgb(uint argb) =>
        new(((argb >> 16) & 255) / 255f, ((argb >> 8) & 255) / 255f, (argb & 255) / 255f, ((argb >> 24) & 255) / 255f);

    private static ThingDef? GetThingDef(string name)
    {
        if (ThingCache.TryGetValue(name, out var d)) return d;
        d = DefDatabase<ThingDef>.GetNamedSilentFail(name);
        ThingCache[name] = d;
        return d;
    }

    private static Texture2D? GetTex(string path)
    {
        if (TexCache.TryGetValue(path, out var t)) return t;
        t = ContentFinder<Texture2D>.Get(path, reportFailure: false);
        TexCache[path] = t;
        return t;
    }

    private static Texture2D? GetTerrainIcon(string name)
    {
        if (TerrainCache.TryGetValue(name, out var t)) return t;
        t = DefDatabase<TerrainDef>.GetNamedSilentFail(name)?.uiIcon;
        TerrainCache[name] = t;
        return t;
    }

    private static bool DrawSprite(Rect r, SpriteSpec s, float alpha, Color? tintOverride, float angle)
    {
        Color? tint = tintOverride;
        if (!tint.HasValue && s.TintArgb != 0)
        {
            tint = FromArgb(s.TintArgb);
        }
        if (s.Thing != null && DrawThingIcon(r, s.Thing, s.Stuff, alpha, tint, angle)) return true;
        if (s.Terrain != null)
        {
            var terrain = GetTerrainIcon(s.Terrain);
            if (terrain != null)
            {
                DrawTexture(r, terrain, alpha, tint, angle, false);
                return true;
            }
        }
        if (s.Tex != null && DrawTex(r, s.Tex, alpha, tint, angle, false)) return true;
        if (s.FallbackThing != null && DrawThingIcon(r, s.FallbackThing, null, alpha, tint, angle)) return true;
        if (s.FallbackTex != null && DrawTex(r, s.FallbackTex, alpha, tint, angle, false)) return true;
        return false;
    }

    private static bool DrawThingIcon(Rect r, string defName, string? stuffName, float alpha, Color? tint, float angle)
    {
        var def = GetThingDef(defName);
        if (def == null) return false;

        ThingDef? stuff = null;
        if (stuffName != null)
        {
            stuff = GetThingDef(stuffName);
        }
        else if (def.MadeFromStuff)
        {
            stuff = GenStuff.DefaultStuffFor(def);
        }

        var prev = GUI.color;
        try
        {
            GUI.color = Color.white;
            if (Mathf.Abs(angle) < 0.01f)
            {
                Widgets.ThingIcon(r, def, stuffDef: stuff, color: tint, alpha: alpha);
                return true;
            }

            var tex = def.uiIcon;
            if (tex == null) return false;
            var col = tint ?? (stuff != null && stuff.stuffProps != null ? stuff.stuffProps.color : Color.white);
            DrawTexture(r, tex, alpha, col, angle, false);
            return true;
        }
        finally
        {
            GUI.color = prev;
        }
    }

    private static bool DrawTex(Rect r, string path, float alpha, Color? tint, float angle, bool flipX)
    {
        var tex = GetTex(path);
        if (tex == null) return false;
        DrawTexture(r, tex, alpha, tint, angle, flipX);
        return true;
    }

    private static void DrawTexture(Rect r, Texture tex, float alpha, Color? tint, float angle, bool flipX)
    {
        var prev = GUI.color;
        var col = tint ?? Color.white;
        col.a *= alpha;
        GUI.color = col;
        try
        {
            if (Mathf.Abs(angle) > 0.01f)
            {
                Widgets.DrawTextureRotated(r, tex, angle);
            }
            else if (flipX)
            {
                var aspect = tex.height > 0 ? (float)tex.width / tex.height : 1f;
                var w = aspect >= 1f ? r.width : r.height * aspect;
                var h = aspect >= 1f ? r.width / aspect : r.height;
                var fit = new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.5f, w, h);
                GUI.DrawTextureWithTexCoords(fit, tex, new Rect(1f, 0f, -1f, 1f));
            }
            else
            {
                GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
            }
        }
        finally
        {
            GUI.color = prev;
        }
    }

    // =====================================================================
    // UI chrome (the only place solid rectangles are allowed)
    // =====================================================================

    private static void DrawProgressBar(Rect rect, float fill, Color color)
    {
        Widgets.DrawBoxSolid(rect, new Color(0f, 0f, 0f, 0.7f));
        var clamped = Mathf.Clamp01(fill);
        if (clamped > 0.01f)
        {
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 1f, (rect.width - 2f) * clamped, rect.height - 2f), color);
        }
        DrawOutline(rect, new Color(1f, 1f, 1f, 0.16f));
    }

    private static void DrawTinyLabel(Rect rect, string text, Color color, TextAnchor anchor)
    {
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        var prevColor = GUI.color;
        Text.Font = GameFont.Tiny;
        Text.Anchor = anchor;
        GUI.color = color;
        Widgets.Label(rect, text);
        GUI.color = prevColor;
        Text.Font = prevFont;
        Text.Anchor = prevAnchor;
    }

    private static void DrawOutline(Rect rect, Color color)
    {
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 1f), color);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 1f, rect.height), color);
        Widgets.DrawBoxSolid(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
    }
}
