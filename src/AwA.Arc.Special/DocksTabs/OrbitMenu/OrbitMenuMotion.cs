using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>Which mark the <see cref="OrbitMenu"/> center trigger currently shows.</summary>
internal enum OrbitMenuGlyphState
{
    Dots,
    Close,
    Check,
}

/// <summary>Zero-allocation closed-form damped harmonic spring with optional start delay.</summary>
internal struct OrbitSpringState
{
    private const double RestDelta = 0.0008;
    private const double RestSpeed = 0.004;

    public double Value;
    public double Velocity;
    public double Target;
    public double Delay;
    public SpringSpec Spec;

    public OrbitSpringState(double initial)
    {
        Value = initial;
        Target = initial;
        Velocity = 0.0;
        Delay = 0.0;
        Spec = OrbitMenuGeometry.QuickSpring;
    }

    public readonly bool IsMoving =>
        Delay > 0.0
        || Math.Abs(Value - Target) > RestDelta
        || Math.Abs(Velocity) > RestSpeed;

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0.0;
        Delay = 0.0;
    }

    public void Retarget(double target, in SpringSpec spec, double delaySeconds = 0.0)
    {
        Target = target;
        Spec = spec;
        Delay = Math.Max(0.0, delaySeconds);
    }

    public bool Step(double dt)
    {
        if (Delay > 0.0)
        {
            if (dt <= Delay)
            {
                Delay -= dt;
                return true;
            }
            dt -= Delay;
            Delay = 0.0;
        }
        if (Math.Abs(Value - Target) <= RestDelta && Math.Abs(Velocity) <= RestSpeed)
        {
            Value = Target;
            Velocity = 0.0;
            return false;
        }
        var (displacement, velocity) = SpringSolver.Evaluate(Spec, Value - Target, Velocity, dt);
        Value = Target + displacement;
        Velocity = velocity;
        if (Math.Abs(displacement) <= RestDelta && Math.Abs(velocity) <= RestSpeed)
        {
            Value = Target;
            Velocity = 0.0;
            return false;
        }
        return true;
    }
}

/// <summary>Zero-allocation cubic-bezier eased scalar tween with optional start delay.</summary>
internal struct OrbitTweenState
{
    public double Value;
    public double Start;
    public double Target;
    public double Elapsed;
    public double Duration;
    public double Delay;
    public bool Active;

    public OrbitTweenState(double initial)
    {
        Value = initial;
        Start = initial;
        Target = initial;
        Elapsed = 0.0;
        Duration = 0.0;
        Delay = 0.0;
        Active = false;
    }

    public readonly bool IsMoving => Active;

    public void Jump(double value)
    {
        Value = value;
        Start = value;
        Target = value;
        Elapsed = 0.0;
        Duration = 0.0;
        Delay = 0.0;
        Active = false;
    }

    public void AnimateTo(double target, double durationSeconds, double delaySeconds = 0.0)
    {
        if (durationSeconds <= 1e-6 && delaySeconds <= 1e-6)
        {
            Jump(target);
            return;
        }
        if (!Active && Math.Abs(Value - target) <= 1e-5)
        {
            Jump(target);
            return;
        }
        Start = Value;
        Target = target;
        Elapsed = 0.0;
        Duration = Math.Max(1e-4, durationSeconds);
        Delay = Math.Max(0.0, delaySeconds);
        Active = true;
    }

    public bool Step(double dt)
    {
        if (!Active)
        {
            return false;
        }
        if (Delay > 0.0)
        {
            if (dt <= Delay)
            {
                Delay -= dt;
                return true;
            }
            dt -= Delay;
            Delay = 0.0;
        }
        Elapsed += dt;
        if (Elapsed >= Duration)
        {
            Value = Target;
            Active = false;
            return false;
        }
        double eased = OrbitMenuGeometry.EaseStandard(Elapsed / Duration);
        Value = Start + (Target - Start) * eased;
        return true;
    }
}

/// <summary>
/// Interruptible 3-line morphing trigger glyph matching <c>TKCode.Arc.OrbitMenuGlyph</c>:
/// ellipsis (3 dots), close cross (rotated 90°), and confirmation check mark on a 24 × 24 grid.
/// </summary>
internal sealed class OrbitGlyphMorph
{
    // x1, y1, x2, y2 for three lines, then stroke width (index 12) and rotation degrees (index 13).
    public const int ValueCount = 14;
    private static readonly double[] s_dots = [6, 12, 6.01, 12, 18, 12, 18.01, 12, 12, 12, 12.01, 12, 3.2, 0];
    private static readonly double[] s_close = [7, 7, 17, 17, 17, 7, 7, 17, 12, 12, 12.01, 12, 2.0, 90];
    private static readonly double[] s_check = [5.25, 12.5, 9.75, 17, 18.75, 7, 9.75, 17, 9.75, 17, 9.76, 17, 2.2, 0];

    private readonly double[] _from = (double[])s_dots.Clone();
    private readonly double[] _to = (double[])s_dots.Clone();
    private readonly double[] _now = (double[])s_dots.Clone();
    private OrbitSpringState _progress = new(1.0);

    public OrbitMenuGlyphState State { get; private set; } = OrbitMenuGlyphState.Dots;
    public double StrokeWidth => _now[12];
    public double Rotation => _now[13];
    public bool IsMoving => _progress.IsMoving;

    public ReadOnlySpan<double> CurrentValues => _now;

    public void SetState(OrbitMenuGlyphState state, bool animate)
    {
        if (state == State)
        {
            return;
        }
        State = state;
        Array.Copy(_now, _from, ValueCount);
        Array.Copy(TargetArray(state), _to, ValueCount);

        if (!animate)
        {
            _progress.Jump(1.0);
            Blend(1.0);
            return;
        }

        _progress.Jump(0.0);
        _progress.Retarget(1.0, OrbitMenuGeometry.MorphSpring);
    }

    public bool Step(double dt)
    {
        if (!_progress.IsMoving)
        {
            return false;
        }
        bool moving = _progress.Step(dt);
        Blend(_progress.Value);
        return moving;
    }

    private void Blend(double t)
    {
        for (int i = 0; i < ValueCount; i++)
        {
            _now[i] = _from[i] + (_to[i] - _from[i]) * t;
        }
    }

    private static double[] TargetArray(OrbitMenuGlyphState state) => state switch
    {
        OrbitMenuGlyphState.Close => s_close,
        OrbitMenuGlyphState.Check => s_check,
        _ => s_dots,
    };
}

/// <summary>Per-action orbital animation, magnetic pull, and visual pose owned by <see cref="OrbitMenu"/>.</summary>
internal sealed class OrbitActionSlot
{
    public OrbitActionSlot(OrbitMenuAction action, int sourceIndex)
    {
        Action = action;
        SourceIndex = sourceIndex;
        Travel = new OrbitSpringState(0.0);
        Fade = new OrbitTweenState(0.0);
        Boost = new OrbitSpringState(0.0);
        TargetBlend = new OrbitTweenState(0.0);
    }

    public OrbitMenuAction Action { get; set; }
    public int SourceIndex { get; set; }

    /// <summary>Resting position relative to the trigger center.</summary>
    public Point Rest { get; set; }

    /// <summary>Resting angle in radians, clockwise from right.</summary>
    public double RestAngle { get; set; }

    /// <summary>Orbit radius in px.</summary>
    public double OrbitRadius { get; set; }

    /// <summary>How far out of the trigger the action is: 0 inside trigger, 1 at arc rest.</summary>
    public OrbitSpringState Travel;

    /// <summary>Overall opacity (0..1) tweened with 160ms standard easing.</summary>
    public OrbitTweenState Fade;

    /// <summary>Target emphasis (0..1) sprung with Quick spring (+10% scale).</summary>
    public OrbitSpringState Boost;

    /// <summary>Smooth 160ms blend for untargeted face fade-out and glyph color inversion.</summary>
    public OrbitTweenState TargetBlend;

    /// <summary>Magnetic pull vector toward pointer.</summary>
    public Point Pull { get; set; }

    /// <summary>Magnetic scale multiplier near pointer (1 .. 1.29).</summary>
    public double PullScale { get; set; } = 1.0;

    /// <summary>Whether this action is currently targeted.</summary>
    public bool IsTargeted { get; set; }

    /// <summary>Whether this action is currently visible/drawn (stays true until close fade completes).</summary>
    public bool IsShown { get; set; }

    // Computed per-frame visual pose (exact formulas from TKCode.Arc.OrbitMenuAction.ApplyMotion)
    public Point VisualOffset { get; private set; }
    public double VisualScale { get; private set; } = 1.0;
    public double LaunchBlur { get; private set; }
    public double IconScale { get; private set; } = 1.0;
    public double IconOpacity { get; private set; } = 1.0;

    public bool IsMoving =>
        Travel.IsMoving || Fade.IsMoving || Boost.IsMoving || TargetBlend.IsMoving;

    public void UpdateVisualPose(bool fullMotion)
    {
        double boost = 1.0 + OrbitMenuGeometry.TargetGain * Boost.Value;
        if (fullMotion)
        {
            double p = Travel.Value;
            double angle = RestAngle - OrbitMenuGeometry.Swirl * (1.0 - p);
            double reach = OrbitRadius * p;
            double hold = Math.Clamp(p, 0.0, 1.0);
            double x = Math.Cos(angle) * reach + Pull.X * hold;
            double y = Math.Sin(angle) * reach + Pull.Y * hold;
            VisualOffset = new Point((float)x, (float)y);
            VisualScale = (OrbitMenuGeometry.LaunchScale + (1.0 - OrbitMenuGeometry.LaunchScale) * p) * PullScale * boost;
            LaunchBlur = OrbitMenuGeometry.LaunchBlur * Math.Max(0.0, 1.0 - p / 0.6);
            IconScale = 0.5 + 0.5 * Math.Clamp((p - 0.3) / 0.7, 0.0, 1.0);
            IconOpacity = Math.Clamp((p - 0.35) / 0.5, 0.0, 1.0);
        }
        else
        {
            VisualOffset = Rest;
            VisualScale = PullScale * boost;
            LaunchBlur = 0.0;
            IconScale = 1.0;
            IconOpacity = 1.0;
        }
    }
}

/// <summary>
/// Motion and cached text-layout state for the glass label pill (<c>OrbitMenuPill</c>):
/// rising scale-in, springing width, and BlurSwap / Crossfade text transitions.
/// </summary>
internal sealed class OrbitPillState
{
    public OrbitSpringState PresenceSpring = new(0.0);
    public OrbitTweenState PresenceExitTween = new(0.0);
    public bool UsingExitTween;

    public OrbitTweenState Fade = new(0.0);
    public OrbitSpringState Width = new(OrbitMenuGeometry.PillNominalWidth);
    public OrbitTweenState Swap = new(1.0);

    public string? Text { get; private set; }
    public bool IsDone { get; private set; }
    public bool IsShown { get; private set; }
    public bool HasWidth { get; private set; }

    public string? PreviousText { get; private set; }
    public bool PreviousDone { get; private set; }

    // Cached layouts measured against the active TextEngine
    public TextEngine? CachedEngine { get; set; }
    public string? CachedCurrentText { get; set; }
    public TextLayout? CurrentLayout { get; set; }
    public string? CachedPreviousText { get; set; }
    public TextLayout? PreviousLayout { get; set; }

    public double PresenceValue => UsingExitTween ? PresenceExitTween.Value : PresenceSpring.Value;
    public double FadeValue => Fade.Value;
    public double SwapProgress => Swap.Value;

    public bool IsMoving =>
        (UsingExitTween ? PresenceExitTween.IsMoving : PresenceSpring.IsMoving)
        || Fade.IsMoving
        || Width.IsMoving
        || Swap.IsMoving;

    public void Show(string text, bool done, ArcMotionLevel motionLevel)
    {
        bool changed = !string.Equals(text, Text, StringComparison.Ordinal) || done != IsDone;
        bool visible = Fade.Value > 0.01;
        bool full = motionLevel == ArcMotionLevel.Full;
        bool instant = motionLevel == ArcMotionLevel.Off;

        if (!visible)
        {
            PreviousText = null;
            PreviousDone = false;
            Text = text;
            IsDone = done;
            IsShown = true;
            HasWidth = false;
            Swap.Jump(1.0);
            UsingExitTween = false;
            PresenceExitTween.Jump(0.0);
            if (instant)
            {
                PresenceSpring.Jump(1.0);
                Fade.Jump(1.0);
                return;
            }
            PresenceSpring.Jump(full ? 0.0 : 1.0);
        }
        else if (changed)
        {
            IsShown = true;
            if (instant)
            {
                PreviousText = null;
                PreviousDone = false;
                Text = text;
                IsDone = done;
                Swap.Jump(1.0);
            }
            else
            {
                PreviousText = Text;
                PreviousDone = IsDone;
                Text = text;
                IsDone = done;
                Swap.Jump(0.0);
                Swap.AnimateTo(1.0, OrbitMenuGeometry.FastTweenSeconds);
            }
        }

        IsShown = true;
        if (instant)
        {
            UsingExitTween = false;
            PresenceSpring.Jump(1.0);
            Fade.Jump(1.0);
            return;
        }

        if (Fade.Target < 1.0 || (!Fade.IsMoving && Fade.Value < 1.0))
        {
            Fade.AnimateTo(1.0, OrbitMenuGeometry.FastTweenSeconds);
        }
        if (UsingExitTween || PresenceSpring.Target < 1.0 || (!PresenceSpring.IsMoving && PresenceSpring.Value < 1.0))
        {
            double curP = PresenceValue;
            UsingExitTween = false;
            if (full)
            {
                PresenceSpring.Value = curP;
                PresenceSpring.Retarget(1.0, OrbitMenuGeometry.PillSpring);
            }
            else
            {
                PresenceSpring.Jump(1.0);
            }
        }
    }

    public void Hide(ArcMotionLevel motionLevel)
    {
        if (!IsShown)
        {
            return;
        }
        IsShown = false;
        if (motionLevel == ArcMotionLevel.Off)
        {
            UsingExitTween = false;
            PresenceSpring.Jump(0.0);
            PresenceExitTween.Jump(0.0);
            Fade.Jump(0.0);
            Swap.Jump(1.0);
            PreviousText = null;
            return;
        }

        Fade.AnimateTo(0.0, OrbitMenuGeometry.FastTweenSeconds);
        if (motionLevel == ArcMotionLevel.Full)
        {
            double curP = PresenceValue;
            PresenceSpring.Jump(curP);
            UsingExitTween = true;
            PresenceExitTween.Jump(curP);
            PresenceExitTween.AnimateTo(0.0, OrbitMenuGeometry.FastTweenSeconds);
        }
        else
        {
            UsingExitTween = false;
            PresenceSpring.Jump(0.0);
            PresenceExitTween.Jump(0.0);
        }
    }

    public void UpdateMeasuredWidth(double targetWidth, bool fullMotion)
    {
        if (targetWidth <= 1.0)
        {
            return;
        }
        if (!HasWidth || !IsShown || !fullMotion)
        {
            HasWidth = true;
            Width.Jump(targetWidth);
        }
        else if (Math.Abs(targetWidth - Width.Target) > 0.25)
        {
            Width.Retarget(targetWidth, OrbitMenuGeometry.PillWidthSpring);
        }
    }

    public bool Step(double dt)
    {
        bool moving = false;
        if (UsingExitTween)
        {
            moving |= PresenceExitTween.Step(dt);
        }
        else
        {
            moving |= PresenceSpring.Step(dt);
        }
        moving |= Fade.Step(dt);
        moving |= Width.Step(dt);
        if (Swap.IsMoving)
        {
            moving |= Swap.Step(dt);
            if (!Swap.IsMoving)
            {
                PreviousText = null;
            }
        }
        return moving;
    }

    public void ClearLayouts()
    {
        CachedEngine = null;
        CachedCurrentText = null;
        CurrentLayout = null;
        CachedPreviousText = null;
        PreviousLayout = null;
    }
}
