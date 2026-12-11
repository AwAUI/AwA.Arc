using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Retained <see cref="DrawingSurface"/> animation &amp; paint engine for <see cref="OnboardingChecklist"/>'s
/// header progress ring (spring-swept progress arc + stroke-drawn completion checkmark tick, 0 DOM rebuilds &amp; 0 B/frame).
/// </summary>
internal sealed class OnboardingChecklistRingEngine
{
    private readonly PathBuilder _trackBuilder = new();
    private readonly PathBuilder _arcBuilder = new();
    private readonly PathBuilder _tickBuilder = new();

    private float _currentRatio;
    private float _targetRatio;
    private float _ratioVel;

    private float _tickDelayRemaining;
    private float _tickProgress;
    private bool _allDone;

    public float CurrentRatio => _currentRatio;
    public float TickProgress => _tickProgress;

    public bool IsAnimating =>
        MathF.Abs(_targetRatio - _currentRatio) > 0.001f
        || MathF.Abs(_ratioVel) > 0.005f
        || (_allDone && (_tickDelayRemaining > 0f || _tickProgress < 0.999f))
        || (!_allDone && _tickProgress > 0.001f);

    public void SetTarget(float ratio, bool allDone, bool animate)
    {
        float clamped = Math.Clamp(ratio, 0f, 1f);
        bool becameAllDone = allDone && !_allDone;
        _targetRatio = clamped;
        _allDone = allDone;

        if (!animate)
        {
            _currentRatio = clamped;
            _ratioVel = 0f;
            _tickDelayRemaining = 0f;
            _tickProgress = allDone ? 1f : 0f;
            return;
        }

        if (becameAllDone)
        {
            _tickDelayRemaining = OnboardingChecklistTokens.RingTickDelaySeconds;
            _tickProgress = 0f;
        }
    }

    public bool Step(float dt)
    {
        dt = Math.Clamp(dt, 0.001f, 0.05f);
        bool moving = false;

        // Critically damped spring for progress arc sweep
        if (MathF.Abs(_targetRatio - _currentRatio) > 0.0008f || MathF.Abs(_ratioVel) > 0.004f)
        {
            float w = OnboardingChecklistTokens.RingSpringOmega;
            float z = OnboardingChecklistTokens.RingSpringZeta;
            float disp = _currentRatio - _targetRatio;
            float acc = -(w * w) * disp - (2f * z * w) * _ratioVel;
            _ratioVel += acc * dt;
            _currentRatio += _ratioVel * dt;
            if (MathF.Abs(_targetRatio - _currentRatio) <= 0.0008f && MathF.Abs(_ratioVel) <= 0.004f)
            {
                _currentRatio = _targetRatio;
                _ratioVel = 0f;
            }
            else
            {
                moving = true;
            }
        }

        // Stroke-drawn checkmark tick on 100% completion
        if (_allDone)
        {
            if (_tickDelayRemaining > 0f)
            {
                _tickDelayRemaining = MathF.Max(0f, _tickDelayRemaining - dt);
                moving = true;
            }
            else if (_tickProgress < 1f)
            {
                _tickProgress = MathF.Min(1f, _tickProgress + dt / OnboardingChecklistTokens.RingTickDurationSeconds);
                if (_tickProgress < 1f) moving = true;
            }
        }
        else if (_tickProgress > 0f)
        {
            _tickProgress = MathF.Max(0f, _tickProgress - dt / 0.14f);
            if (_tickProgress > 0f) moving = true;
        }

        return moving;
    }

    public void Paint(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        float w = box.Width;
        float h = box.Height;
        if (w <= 1f || h <= 1f) return;

        var dc = ctx.DrawingContext;
        float size = MathF.Min(w, h);
        var center = box.Center;
        float strokeWidth = OnboardingChecklistTokens.RingStrokeWidth;
        float radius = MathF.Max(4f, (size - strokeWidth) * 0.5f - 0.5f);

        var tokens = ArcThemeManager.PeekTokens();
        Color trackColor = tokens.ControlTrack;
        Color accentColor = _allDone ? tokens.Success : tokens.Accent;

        // 1. Subtle circular ring track
        _trackBuilder.Clear();
        _trackBuilder.AddCircle(center, radius);
        dc.StrokePath(_trackBuilder.ToPathShared(), trackColor, new Stroke(strokeWidth, StrokeCap.Butt, StrokeJoin.Round));

        // 2. Active progress arc (clockwise from 12 o'clock)
        float ratio = Math.Clamp(_currentRatio, 0f, 1f);
        if (ratio > 0.002f)
        {
            var roundStroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);
            if (ratio >= 0.998f)
            {
                dc.StrokePath(_trackBuilder.ToPathShared(), accentColor, roundStroke);
            }
            else
            {
                float startAngle = -MathF.PI * 0.5f;
                float sweep = ratio * MathF.Tau;
                _arcBuilder.Clear();
                _arcBuilder.AddArc(center, radius, radius, startAngle, sweep);
                dc.StrokePath(_arcBuilder.ToPathShared(), accentColor, roundStroke);
            }
        }

        // 3. Stroke-drawn checkmark tick when allDone (exact Arc path: M8.1 12.3 10.8 15l5.1-5.7 in 24px box scaled to size)
        if (_tickProgress > 0.005f)
        {
            float t = 1f - MathF.Pow(1f - Math.Clamp(_tickProgress, 0f, 1f), 3f);
            float scale = size / 24f;
            float ox = center.X - size * 0.5f;
            float oy = center.Y - size * 0.5f;

            var p0 = new Point(ox + 8.1f * scale, oy + 12.3f * scale);
            var p1 = new Point(ox + 10.8f * scale, oy + 15.0f * scale);
            var p2 = new Point(ox + 15.9f * scale, oy + 9.3f * scale);

            float dx1 = p1.X - p0.X, dy1 = p1.Y - p0.Y;
            float dx2 = p2.X - p1.X, dy2 = p2.Y - p1.Y;
            float len1 = MathF.Sqrt(dx1 * dx1 + dy1 * dy1);
            float len2 = MathF.Sqrt(dx2 * dx2 + dy2 * dy2);
            float totalLen = len1 + len2;
            float drawLen = totalLen * t;

            _tickBuilder.Clear();
            _tickBuilder.MoveTo(p0);
            if (drawLen <= len1)
            {
                float u = len1 > 0.001f ? drawLen / len1 : 1f;
                _tickBuilder.LineTo(new Point(p0.X + dx1 * u, p0.Y + dy1 * u));
            }
            else
            {
                _tickBuilder.LineTo(p1);
                float u = len2 > 0.001f ? (drawLen - len1) / len2 : 1f;
                _tickBuilder.LineTo(new Point(p1.X + dx2 * u, p1.Y + dy2 * u));
            }

            float tickThickness = 1.85f * (size / 40f);
            dc.StrokePath(_tickBuilder.ToPathShared(), accentColor, new Stroke(tickThickness, StrokeCap.Round, StrokeJoin.Round));
        }
    }
}
