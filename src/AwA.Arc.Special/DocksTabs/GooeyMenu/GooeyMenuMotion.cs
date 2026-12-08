using System;
using AwA.Arc.Motion;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Motion constants and closed-form spring state for <see cref="GooeyMenu"/>, matching official Arc's
/// gooey-menu physics: staggered bouncy bud-out, reverse-order critically damped merge, hover swell (+12%),
/// press dip (91% / 93%), trigger 45-degree rotation, and label pill opacity transitions.
/// </summary>
internal static class GooeyMenuMotion
{
    public const double OpenStaggerSeconds = 0.040;
    public const double CloseStaggerSeconds = 0.025;
    public const double ReducedFadeSeconds = 0.16;
    public const double LabelFadeInSeconds = 0.15;
    public const double LabelFadeOutSeconds = 0.11;
    public const double BubbleHoverScale = 1.12;
    public const double BubblePressScale = 0.91;
    public const double TriggerHoverScale = 1.05;
    public const double TriggerPressScale = 0.93;
    public const double OpenRotationDegrees = 45.0;

    public static readonly SpringSpec OpenTravelSpring = SpringSpec.FromVisual(0.42, 0.32);
    public static readonly SpringSpec CloseTravelSpring = SpringSpec.FromVisual(0.32, 0.0);
    public static readonly SpringSpec BubbleScaleSpring = SpringSpec.FromVisual(0.24, 0.16);
    public static readonly SpringSpec TriggerScaleSpring = SpringSpec.FromVisual(0.22, 0.12);
    public static readonly SpringSpec RotationSpring = SpringSpec.FromVisual(0.34, 0.22);

    public static bool StepLabelOpacity(GooeyBubbleSlot slot, double dt, bool allowFadeIn)
    {
        double target = slot.TargetLabelOpacity;
        if (target > slot.LabelOpacity)
        {
            if (!allowFadeIn)
            {
                return true;
            }
            slot.LabelOpacity = Math.Min(target, slot.LabelOpacity + dt / LabelFadeInSeconds);
            return slot.LabelOpacity < target;
        }
        if (target < slot.LabelOpacity)
        {
            slot.LabelOpacity = Math.Max(target, slot.LabelOpacity - dt / LabelFadeOutSeconds);
            return slot.LabelOpacity > target;
        }
        return false;
    }
}

/// <summary>Zero-allocation closed-form damped harmonic spring with optional start delay.</summary>
internal struct GooeySpringState
{
    private const double RestDelta = 0.0008;
    private const double RestSpeed = 0.004;

    public double Value;
    public double Velocity;
    public double Target;
    public double Delay;
    public SpringSpec Spec;

    public GooeySpringState(double initial)
    {
        Value = initial;
        Target = initial;
        Velocity = 0.0;
        Delay = 0.0;
        Spec = ArcMotionPresets.Smooth;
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

/// <summary>Per-visible-item animation and cached text layout slot owned by <see cref="GooeyMenu"/>.</summary>
internal sealed class GooeyBubbleSlot
{
    public GooeyBubbleSlot(GooeyMenuItem item, int sourceIndex)
    {
        Item = item;
        SourceIndex = sourceIndex;
        Travel = new GooeySpringState(0.0);
        Scale = new GooeySpringState(1.0);
    }

    public GooeyMenuItem Item { get; set; }
    public int SourceIndex { get; set; }
    public GooeySpringState Travel;
    public GooeySpringState Scale;
    public double FadeOpacity { get; set; }
    public double LabelOpacity { get; set; }
    public double TargetLabelOpacity { get; set; }

    public TextEngine? CachedEngine { get; set; }
    public string CachedLabel { get; set; } = string.Empty;
    public string CachedShortcut { get; set; } = string.Empty;
    public TextLayout? LabelLayout { get; set; }
    public TextLayout? ShortcutLayout { get; set; }
    public double MeasuredPillWidth { get; set; }
    public double MeasuredPillHeight { get; set; }

    public void ClearLayouts()
    {
        CachedEngine = null;
        CachedLabel = string.Empty;
        CachedShortcut = string.Empty;
        LabelLayout = null;
        ShortcutLayout = null;
        MeasuredPillWidth = 0.0;
        MeasuredPillHeight = 0.0;
    }
}
