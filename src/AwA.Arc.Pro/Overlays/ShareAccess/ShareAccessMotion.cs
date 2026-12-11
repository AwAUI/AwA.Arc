using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Pro;

/// <summary>
/// Zero-allocation, zero-DOM-rebuild motion engine for <see cref="ShareAccess"/>.
/// Drives five continuous micro-animations purely via retained <see cref="DrawingSurface"/> repainting
/// and direct <see cref="AwAUI.UI.Element.SetStyleOverride"/> updates:
/// <list type="bullet">
///   <item>Stiff-spring refusal shake on invalid/duplicate email entry (<see cref="ShakeX"/>).</item>
///   <item>Directional rolling collaborator count odometer (<see cref="RollProgress"/>, <see cref="RollDirection"/>).</item>
///   <item>Per-row newly-invited/restored accent highlight fade (<see cref="RowHighlights"/>).</item>
///   <item>Lock ↔ Users ↔ Globe scope icon morph and tile color interpolation.</item>
///   <item>Copy ↔ Check stroke-draw icon morph on the fixed-width Copy link button.</item>
/// </list>
/// When all channels settle, <see cref="IsActive"/> becomes <see langword="false"/> so no idle timer ever runs.
/// </summary>
internal sealed class ShareAccessAnimator
{
    private sealed class SpringChannel
    {
        public double Value;
        public double Target;
        public double Velocity;
        public SpringSpec Spec;
        public bool Active;

        public SpringChannel(double initial, SpringSpec spec)
        {
            Value = initial;
            Target = initial;
            Spec = spec;
        }

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Velocity = 0.0;
            Active = false;
        }

        public void AnimateTo(double target, SpringSpec spec, double? initialVelocity = null)
        {
            Target = target;
            Spec = spec;
            if (initialVelocity.HasValue)
            {
                Velocity = initialVelocity.Value;
            }
            Active = Math.Abs(Target - Value) > 0.0005 || Math.Abs(Velocity) > 0.0005;
        }

        public bool Step(double dt)
        {
            if (!Active)
            {
                return false;
            }

            double x0 = Value - Target;
            var (dx, v) = SpringSolver.Evaluate(in Spec, x0, Velocity, dt);
            Value = Target + dx;
            Velocity = v;

            if (Math.Abs(dx) < 0.001 && Math.Abs(v) < 0.005)
            {
                Value = Target;
                Velocity = 0.0;
                Active = false;
                return false;
            }
            return true;
        }
    }

    // 1. Field refusal shake (stiff spring, zero DOM rebuilds)
    private readonly SpringChannel _shake = new(0.0, ShareAccessTokens.ShakeSpring);

    // 2. Rolling collaborator count
    private readonly SpringChannel _roll = new(1.0, ShareAccessTokens.RollSpring);
    private double _rollFadeElapsed;
    private bool _rollReducedFade;
    public int PreviousCount { get; private set; }
    public int CurrentCount { get; private set; }
    public int RollDirection { get; private set; } // +1 = count increased (slide up), -1 = decreased (slide down)
    public bool RollActive => _roll.Active || _rollReducedFade;
    public bool RollIsReducedFade => _rollReducedFade;
    public double RollProgress => _rollReducedFade
        ? Math.Clamp(_rollFadeElapsed / ShareAccessTokens.ReducedFadeSeconds, 0.0, 1.0)
        : Math.Clamp(_roll.Value, 0.0, 1.2);

    // 3. Newly-invited / restored row accent highlight fades (memberId -> elapsedSeconds)
    private readonly Dictionary<string, (double Elapsed, double Duration)> _rowHighlights = new(StringComparer.Ordinal);
    private readonly List<string> _finishedHighlights = new(4);

    // 4. General access Lock <-> Users <-> Globe morph
    private readonly SpringChannel _scopeProgress = new(1.0, ShareAccessTokens.IconPopSpring);
    private double _scopeReducedElapsed;
    private bool _scopeReducedFade;
    public ShareLinkScope PreviousScope { get; private set; } = ShareLinkScope.Restricted;
    public ShareLinkScope CurrentScope { get; private set; } = ShareLinkScope.Restricted;
    public bool ScopeMorphActive => _scopeProgress.Active || _scopeReducedFade;
    public bool ScopeIsReducedFade => _scopeReducedFade;
    public double ScopeMorphProgress => _scopeReducedFade
        ? Math.Clamp(_scopeReducedElapsed / ShareAccessTokens.ReducedFadeSeconds, 0.0, 1.0)
        : _scopeProgress.Value;

    // 5. Copy <-> Check stroke-draw morph
    private readonly SpringChannel _copyProgress = new(0.0, ShareAccessTokens.IconPopSpring);
    private double _copyReducedElapsed;
    private bool _copyReducedFade;
    private bool _copyTargetCopied;
    public bool IsCopiedVisual => _copyTargetCopied;
    public bool CopyMorphActive => _copyProgress.Active || _copyReducedFade;
    public bool CopyIsReducedFade => _copyReducedFade;
    public double CopyProgress => _copyReducedFade
        ? (_copyTargetCopied
            ? Math.Clamp(_copyReducedElapsed / ShareAccessTokens.ReducedFadeSeconds, 0.0, 1.0)
            : 1.0 - Math.Clamp(_copyReducedElapsed / ShareAccessTokens.ReducedFadeSeconds, 0.0, 1.0))
        : Math.Clamp(_copyProgress.Value, 0.0, 1.0);

    public double ShakeX => _shake.Value;
    public bool ShakeActive => _shake.Active;

    public IReadOnlyDictionary<string, (double Elapsed, double Duration)> RowHighlights => _rowHighlights;

    /// <summary>True only while at least one micro-animation channel is currently moving.</summary>
    public bool IsActive =>
        _shake.Active ||
        RollActive ||
        _rowHighlights.Count > 0 ||
        ScopeMorphActive ||
        CopyMorphActive;

    public void InitState(int count, ShareLinkScope scope)
    {
        PreviousCount = count;
        CurrentCount = count;
        RollDirection = 0;
        _roll.Jump(1.0);
        _rollReducedFade = false;

        PreviousScope = scope;
        CurrentScope = scope;
        _scopeProgress.Jump(1.0);
        _scopeReducedFade = false;

        _copyTargetCopied = false;
        _copyProgress.Jump(0.0);
        _copyReducedFade = false;
    }

    /// <summary>Triggers the stiff-spring refusal shake (-280 px/s impulse) under Full motion only.</summary>
    public void TriggerShake(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            _shake.Jump(0.0);
            return;
        }
        _shake.Jump(0.0);
        _shake.AnimateTo(0.0, ShareAccessTokens.ShakeSpring, initialVelocity: -280.0);
    }

    /// <summary>Starts a directional rolling count transition from the previous count to <paramref name="nextCount"/>.</summary>
    public void SetCount(int nextCount, ArcMotionLevel level, bool animate)
    {
        if (nextCount == CurrentCount)
        {
            return;
        }

        if (!animate || level == ArcMotionLevel.Off)
        {
            PreviousCount = nextCount;
            CurrentCount = nextCount;
            RollDirection = 0;
            _roll.Jump(1.0);
            _rollReducedFade = false;
            return;
        }

        PreviousCount = CurrentCount;
        CurrentCount = nextCount;
        RollDirection = nextCount > PreviousCount ? 1 : -1;

        if (level == ArcMotionLevel.Reduced)
        {
            _roll.Jump(1.0);
            _rollReducedFade = true;
            _rollFadeElapsed = 0.0;
        }
        else
        {
            _rollReducedFade = false;
            _roll.Jump(0.0);
            _roll.AnimateTo(1.0, ShareAccessTokens.RollSpring);
        }
    }

    /// <summary>Starts a smooth accent-highlight fade for a newly-invited or restored member row.</summary>
    public void TriggerRowHighlight(string memberId, ArcMotionLevel level)
    {
        if (string.IsNullOrEmpty(memberId) || level == ArcMotionLevel.Off)
        {
            return;
        }
        double duration = level == ArcMotionLevel.Reduced
            ? ShareAccessTokens.HighlightReducedSeconds
            : ShareAccessTokens.HighlightFadeSeconds;
        _rowHighlights[memberId] = (0.0, duration);
    }

    /// <summary>Computes the current highlight intensity (0..1) for a member row using smooth ease-out decay.</summary>
    public float GetRowHighlightAlpha(string memberId)
    {
        if (!_rowHighlights.TryGetValue(memberId, out var entry) || entry.Duration <= 0.0)
        {
            return 0f;
        }
        double u = Math.Clamp(entry.Elapsed / entry.Duration, 0.0, 1.0);
        // Hold briefly at peak for first 18%, then ease-out smoothly to 0
        if (u < 0.18)
        {
            return 1f;
        }
        double decay = (u - 0.18) / 0.82;
        double eased = 1.0 - decay * decay * (3.0 - 2.0 * decay);
        return (float)Math.Clamp(eased, 0.0, 1.0);
    }

    /// <summary>Starts a Lock ↔ Users ↔ Globe icon + tile color morph.</summary>
    public void SetScope(ShareLinkScope nextScope, ArcMotionLevel level, bool animate)
    {
        if (nextScope == CurrentScope)
        {
            return;
        }

        if (!animate || level == ArcMotionLevel.Off)
        {
            PreviousScope = nextScope;
            CurrentScope = nextScope;
            _scopeProgress.Jump(1.0);
            _scopeReducedFade = false;
            return;
        }

        PreviousScope = CurrentScope;
        CurrentScope = nextScope;

        if (level == ArcMotionLevel.Reduced)
        {
            _scopeProgress.Jump(1.0);
            _scopeReducedFade = true;
            _scopeReducedElapsed = 0.0;
        }
        else
        {
            _scopeReducedFade = false;
            _scopeProgress.Jump(0.0);
            _scopeProgress.AnimateTo(1.0, ShareAccessTokens.IconPopSpring);
        }
    }

    /// <summary>Transitions the Copy link icon between Copy (0) and stroke-drawn Check (1).</summary>
    public void SetCopied(bool copied, ArcMotionLevel level)
    {
        if (copied == _copyTargetCopied && !CopyMorphActive)
        {
            return;
        }

        _copyTargetCopied = copied;
        double target = copied ? 1.0 : 0.0;

        if (level == ArcMotionLevel.Off)
        {
            _copyReducedFade = false;
            _copyProgress.Jump(target);
            return;
        }

        if (level == ArcMotionLevel.Reduced)
        {
            _copyProgress.Jump(target);
            _copyReducedFade = true;
            _copyReducedElapsed = 0.0;
        }
        else
        {
            _copyReducedFade = false;
            _copyProgress.AnimateTo(target, ShareAccessTokens.IconPopSpring);
        }
    }

    /// <summary>
    /// Advances all active animation channels by <paramref name="dtSeconds"/>.
    /// Returns <see langword="true"/> if any channel remains active.
    /// </summary>
    public bool Step(double dtSeconds, List<string>? clearedHighlightIds = null)
    {
        double dt = Math.Clamp(dtSeconds, 0.001, 0.05);

        _shake.Step(dt);

        if (_rollReducedFade)
        {
            _rollFadeElapsed += dt;
            if (_rollFadeElapsed >= ShareAccessTokens.ReducedFadeSeconds)
            {
                _rollReducedFade = false;
                PreviousCount = CurrentCount;
            }
        }
        else if (_roll.Active)
        {
            if (!_roll.Step(dt))
            {
                PreviousCount = CurrentCount;
            }
        }

        if (_rowHighlights.Count > 0)
        {
            _finishedHighlights.Clear();
            foreach (var kvp in _rowHighlights)
            {
                double nextElapsed = kvp.Value.Elapsed + dt;
                if (nextElapsed >= kvp.Value.Duration)
                {
                    _finishedHighlights.Add(kvp.Key);
                }
                else
                {
                    _rowHighlights[kvp.Key] = (nextElapsed, kvp.Value.Duration);
                }
            }
            for (int i = 0; i < _finishedHighlights.Count; i++)
            {
                string id = _finishedHighlights[i];
                _rowHighlights.Remove(id);
                clearedHighlightIds?.Add(id);
            }
        }

        if (_scopeReducedFade)
        {
            _scopeReducedElapsed += dt;
            if (_scopeReducedElapsed >= ShareAccessTokens.ReducedFadeSeconds)
            {
                _scopeReducedFade = false;
                PreviousScope = CurrentScope;
            }
        }
        else if (_scopeProgress.Active)
        {
            if (!_scopeProgress.Step(dt))
            {
                PreviousScope = CurrentScope;
            }
        }

        if (_copyReducedFade)
        {
            _copyReducedElapsed += dt;
            if (_copyReducedElapsed >= ShareAccessTokens.ReducedFadeSeconds)
            {
                _copyReducedFade = false;
            }
        }
        else if (_copyProgress.Active)
        {
            _copyProgress.Step(dt);
        }

        return IsActive;
    }

    public void ResetAll()
    {
        _shake.Jump(0.0);
        _roll.Jump(1.0);
        _rollReducedFade = false;
        _rowHighlights.Clear();
        _scopeProgress.Jump(1.0);
        _scopeReducedFade = false;
        _copyProgress.Jump(_copyTargetCopied ? 1.0 : 0.0);
        _copyReducedFade = false;
    }
}

/// <summary>
/// DPI-independent retained vector painters for <see cref="ShareAccess"/>:
/// circular Lock ↔ Users ↔ Globe scope tile and Copy ↔ stroke-drawn Check glyph.
/// </summary>
internal static class ShareAccessPainter
{
    public static void PaintScopeTile(
        DrawingContext dc,
        Rect rect,
        ShareAccessAnimator anim,
        ShareAccessPalette palette)
    {
        if (rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }

        float t = Math.Clamp((float)anim.ScopeMorphProgress, 0f, 1f);
        bool prevOpen = anim.PreviousScope != ShareLinkScope.Restricted;
        bool currOpen = anim.CurrentScope != ShareLinkScope.Restricted;
        float openMix = (prevOpen ? 1f : 0f) + ((currOpen ? 1f : 0f) - (prevOpen ? 1f : 0f)) * t;

        Color tileBg = ShareAccessTokens.LerpColor(palette.RestrictedTileBg, palette.OpenTileBg, openMix);
        Color tileBorder = ShareAccessTokens.LerpColor(palette.RestrictedTileBorder, palette.OpenTileBorder, openMix);

        float radius = MathF.Min(rect.Width, rect.Height) * 0.5f;
        var pill = new RoundRect(rect, radius);
        dc.FillRoundRect(pill, tileBg);

        var inner = rect.Inflate(-0.5f);
        if (inner.Width > 0f && inner.Height > 0f)
        {
            dc.StrokeRoundRect(new RoundRect(inner, MathF.Max(0f, radius - 0.5f)), tileBorder, new Stroke(1f));
        }

        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;
        float baseIconSize = (float)ShareAccessTokens.ScopeIconSize;

        if (anim.ScopeMorphActive && anim.PreviousScope != anim.CurrentScope)
        {
            float rawProgress = (float)anim.ScopeMorphProgress;
            bool reduced = anim.ScopeIsReducedFade;

            // Outgoing glyph shrinks 1.0 -> 0.58 and fades 1.0 -> 0.0 during first 55% of morph
            float outT = Math.Clamp(rawProgress / 0.55f, 0f, 1f);
            float outAlpha = 1f - outT;
            if (outAlpha > 0.01f)
            {
                float outScale = reduced ? 1f : (1f - 0.42f * outT);
                Color outFg = ShareAccessTokens.WithAlpha(
                    prevOpen ? palette.OpenIconFg : palette.RestrictedIconFg,
                    outAlpha);
                PaintScopeGlyph(dc, anim.PreviousScope, cx, cy, baseIconSize * outScale, outFg);
            }

            // Incoming glyph pops 0.58 -> 1.0 (follows Snappy spring overshoot cleanly) and fades in
            float inAlpha = Math.Clamp(rawProgress * 1.65f, 0f, 1f);
            if (inAlpha > 0.01f)
            {
                float inScale = reduced ? 1f : (0.58f + 0.42f * rawProgress);
                Color inFg = ShareAccessTokens.WithAlpha(
                    currOpen ? palette.OpenIconFg : palette.RestrictedIconFg,
                    inAlpha);
                PaintScopeGlyph(dc, anim.CurrentScope, cx, cy, baseIconSize * inScale, inFg);
            }
        }
        else
        {
            Color fg = currOpen ? palette.OpenIconFg : palette.RestrictedIconFg;
            PaintScopeGlyph(dc, anim.CurrentScope, cx, cy, baseIconSize, fg);
        }
    }

    public static void PaintCopyGlyph(
        DrawingContext dc,
        Rect rect,
        ShareAccessAnimator anim,
        ShareAccessPalette palette,
        bool disabled)
    {
        if (rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }

        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;
        float size = MathF.Min(rect.Width, rect.Height);
        float p = Math.Clamp((float)anim.CopyProgress, 0f, 1f);
        bool reduced = anim.CopyIsReducedFade;

        // Copy icon visible as p -> 0
        float copyAlpha = Math.Clamp(1f - p * 1.8f, 0f, 1f);
        if (copyAlpha > 0.01f)
        {
            float scale = reduced ? 1f : (1f - 0.35f * Math.Clamp(p * 1.5f, 0f, 1f));
            Color copyColor = ShareAccessTokens.WithAlpha(
                disabled ? palette.CopyDisabledFg : palette.CopyIconFg,
                copyAlpha);
            PaintCopyIcon(dc, cx, cy, size * scale, copyColor);
        }

        // Checkmark stroke-draw visible as p -> 1
        if (p > 0.05f)
        {
            float checkT = Math.Clamp((p - 0.05f) / 0.95f, 0f, 1f);
            float checkAlpha = Math.Clamp(checkT * 2.2f, 0f, 1f);
            float drawFraction = reduced ? 1f : checkT;
            Color checkColor = ShareAccessTokens.WithAlpha(palette.CopiedCheckFg, checkAlpha);
            PaintCheckStroke(dc, cx, cy, size, drawFraction, checkColor);
        }
    }

    private static void PaintScopeGlyph(DrawingContext dc, ShareLinkScope scope, float cx, float cy, float size, Color color)
    {
        if (size <= 1f || color.A <= 0.005f)
        {
            return;
        }
        float s = size / 24f;
        float ox = cx - size * 0.5f;
        float oy = cy - size * 0.5f;
        var stroke = new Stroke(MathF.Max(1.35f, 1.85f * s), StrokeCap.Round, StrokeJoin.Round);

        switch (scope)
        {
            case ShareLinkScope.Restricted:
                // Lucide Lock: rounded body rect (5, 11, 14, 10, rx=2) + shackle arch (7, 11 -> 17, 11)
                dc.StrokeRoundRect(
                    new RoundRect(new Rect(ox + 5f * s, oy + 11f * s, 14f * s, 10f * s), 2f * s),
                    color,
                    stroke);
                var shackle = new PathBuilder();
                shackle.MoveTo(ox + 7f * s, oy + 11f * s);
                shackle.LineTo(ox + 7f * s, oy + 7f * s);
                shackle.AddArc(new Point(ox + 12f * s, oy + 7f * s), 5f * s, 5f * s, MathF.PI, MathF.PI, connect: true);
                shackle.LineTo(ox + 17f * s, oy + 11f * s);
                dc.StrokePath(shackle.ToPath(), color, stroke);
                break;

            case ShareLinkScope.Workspace:
                // Lucide Users: primary person head + shoulders + secondary person silhouette
                var users = new PathBuilder();
                users.AddCircle(new Point(ox + 9f * s, oy + 7f * s), 3.6f * s);
                users.MoveTo(ox + 2.5f * s, oy + 20.5f * s);
                users.AddArc(new Point(ox + 9f * s, oy + 20.5f * s), 6.5f * s, 5.5f * s, MathF.PI, MathF.PI, connect: true);
                // Secondary person on right
                users.AddArc(new Point(ox + 16f * s, oy + 7.2f * s), 3.0f * s, 3.0f * s, -MathF.PI * 0.35f, MathF.PI * 0.72f, connect: false);
                users.MoveTo(ox + 18.2f * s, oy + 15.6f * s);
                users.CubicTo(
                    new Point(ox + 20.4f * s, oy + 16.4f * s),
                    new Point(ox + 21.6f * s, oy + 18.2f * s),
                    new Point(ox + 21.6f * s, oy + 20.5f * s));
                dc.StrokePath(users.ToPath(), color, stroke);
                break;

            default:
                // Lucide Globe: outer circle (12, 12, r=9.5), meridian ellipse, equator line
                var globe = new PathBuilder();
                globe.AddCircle(new Point(ox + 12f * s, oy + 12f * s), 9.5f * s);
                globe.AddEllipse(new Rect(ox + 7.6f * s, oy + 2.5f * s, 8.8f * s, 19f * s));
                dc.StrokePath(globe.ToPath(), color, stroke);
                dc.DrawLine(
                    new Point(ox + 2.7f * s, oy + 12f * s),
                    new Point(ox + 21.3f * s, oy + 12f * s),
                    color,
                    stroke);
                break;
        }
    }

    private static void PaintCopyIcon(DrawingContext dc, float cx, float cy, float size, Color color)
    {
        if (size <= 1f || color.A <= 0.005f)
        {
            return;
        }
        float s = size / 24f;
        float ox = cx - size * 0.5f;
        float oy = cy - size * 0.5f;
        var stroke = new Stroke(MathF.Max(1.3f, 1.9f * s), StrokeCap.Round, StrokeJoin.Round);

        // Front rounded square: (8, 8, 13, 13, rx=2)
        dc.StrokeRoundRect(
            new RoundRect(new Rect(ox + 8.5f * s, oy + 8.5f * s, 12.5f * s, 12.5f * s), 2.2f * s),
            color,
            stroke);

        // Back corner L-path: (4, 16) -> (4, 4) -> (16, 4)
        var back = new PathBuilder();
        back.MoveTo(ox + 4.5f * s, oy + 15.5f * s);
        back.LineTo(ox + 4.5f * s, oy + 6.0f * s);
        back.QuadTo(new Point(ox + 4.5f * s, oy + 4.0f * s), new Point(ox + 6.5f * s, oy + 4.0f * s));
        back.LineTo(ox + 15.5f * s, oy + 4.0f * s);
        dc.StrokePath(back.ToPath(), color, stroke);
    }

    private static void PaintCheckStroke(DrawingContext dc, float cx, float cy, float size, float progress, Color color)
    {
        if (size <= 1f || progress <= 0.01f || color.A <= 0.005f)
        {
            return;
        }
        float s = size / 24f;
        float ox = cx - size * 0.5f;
        float oy = cy - size * 0.5f;
        var stroke = new Stroke(MathF.Max(1.6f, 2.2f * s), StrokeCap.Round, StrokeJoin.Round);

        // Check polyline: P0(4.5, 12.5) -> P1(9.5, 17.5) -> P2(19.5, 6.5)
        var p0 = new Point(ox + 4.5f * s, oy + 12.5f * s);
        var p1 = new Point(ox + 9.5f * s, oy + 17.5f * s);
        var p2 = new Point(ox + 19.5f * s, oy + 6.5f * s);

        float dx1 = p1.X - p0.X, dy1 = p1.Y - p0.Y;
        float dx2 = p2.X - p1.X, dy2 = p2.Y - p1.Y;
        float len1 = MathF.Sqrt(dx1 * dx1 + dy1 * dy1);
        float len2 = MathF.Sqrt(dx2 * dx2 + dy2 * dy2);
        float total = len1 + len2;
        float drawn = total * Math.Clamp(progress, 0f, 1f);

        var pb = new PathBuilder();
        pb.MoveTo(p0);
        if (drawn <= len1)
        {
            float u = drawn / MathF.Max(0.001f, len1);
            pb.LineTo(p0.X + (p1.X - p0.X) * u, p0.Y + (p1.Y - p0.Y) * u);
        }
        else
        {
            pb.LineTo(p1);
            float u = Math.Clamp((drawn - len1) / MathF.Max(0.001f, len2), 0f, 1f);
            pb.LineTo(p1.X + (p2.X - p1.X) * u, p1.Y + (p2.Y - p1.Y) * u);
        }
        dc.StrokePath(pb.ToPath(), color, stroke);
    }
}
