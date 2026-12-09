using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>How a face of <see cref="ActionMorph"/> enters and how the replaced face exits.</summary>
internal enum ActionMorphFaceEntry
{
    Instant,
    Scale,
    Forward,
    Back,
}

/// <summary>Per-face animated visual channels (opacity, blur, scale, horizontal slide).</summary>
internal sealed class ActionMorphFaceAnim
{
    public bool Active;
    public bool Exiting;
    public bool Visible;

    public double Opacity;
    public double OpacityStart;
    public double OpacityTarget;
    public double OpacityDelay;
    public double OpacityDuration;
    public double OpacityElapsed;
    public Func<double, double> OpacityEase = ActionMorphTokens.EaseStandard;

    public double Blur;
    public double BlurStart;
    public double BlurTarget;
    public double BlurDelay;
    public double BlurDuration;
    public double BlurElapsed;
    public Func<double, double> BlurEase = ActionMorphTokens.EaseStandard;

    public double Scale = 1.0;
    public double ScaleVel;
    public double ScaleTarget = 1.0;
    public bool ScaleUseSpring;
    public double ScaleStart = 1.0;
    public double ScaleDuration;
    public double ScaleElapsed;
    public Func<double, double> ScaleEase = ActionMorphTokens.EaseStandard;

    public double OffsetX;
    public double OffsetXVel;
    public double OffsetXTarget;

    public void JumpRest(bool visible)
    {
        Active = visible;
        Exiting = false;
        Visible = visible;
        Opacity = visible ? 1.0 : 0.0;
        OpacityStart = Opacity;
        OpacityTarget = Opacity;
        OpacityDelay = 0.0;
        OpacityDuration = 0.0;
        OpacityElapsed = 0.0;
        Blur = 0.0;
        BlurStart = 0.0;
        BlurTarget = 0.0;
        BlurDelay = 0.0;
        BlurDuration = 0.0;
        BlurElapsed = 0.0;
        Scale = 1.0;
        ScaleVel = 0.0;
        ScaleTarget = 1.0;
        ScaleUseSpring = false;
        ScaleStart = 1.0;
        ScaleDuration = 0.0;
        ScaleElapsed = 0.0;
        OffsetX = 0.0;
        OffsetXVel = 0.0;
        OffsetXTarget = 0.0;
    }

    public void Enter(ActionMorphFaceEntry entry, ArcMotionLevel motion)
    {
        bool fresh = !Visible || Opacity <= 0.01;
        Active = true;
        Exiting = false;
        Visible = true;

        if (entry == ActionMorphFaceEntry.Instant || motion == ArcMotionLevel.Off)
        {
            JumpRest(visible: true);
            return;
        }

        if (motion != ArcMotionLevel.Full)
        {
            // Reduced motion: plain crossfade over 160 ms EaseOut, no blur, scale, or slide.
            Scale = 1.0;
            ScaleVel = 0.0;
            ScaleTarget = 1.0;
            ScaleUseSpring = false;
            ScaleDuration = 0.0;
            OffsetX = 0.0;
            OffsetXVel = 0.0;
            OffsetXTarget = 0.0;
            Blur = 0.0;
            BlurStart = 0.0;
            BlurTarget = 0.0;
            BlurDuration = 0.0;
            StartOpacityTween(fresh ? 0.0 : Opacity, 1.0, 0.0, ActionMorphTokens.ReducedEnterSec, ActionMorphTokens.EaseOut);
            return;
        }

        if (fresh)
        {
            Opacity = 0.0;
            Blur = ActionMorphTokens.FaceBlur;
            Scale = entry == ActionMorphFaceEntry.Scale ? ActionMorphTokens.EnterScale : 1.0;
            ScaleVel = 0.0;
            OffsetX = entry switch
            {
                ActionMorphFaceEntry.Forward => ActionMorphTokens.EnterOffset,
                ActionMorphFaceEntry.Back => -ActionMorphTokens.EnterOffset,
                _ => 0.0,
            };
            OffsetXVel = 0.0;
        }

        StartOpacityTween(Opacity, 1.0, ActionMorphTokens.EnterDelaySec, ActionMorphTokens.EnterFadeSec, ActionMorphTokens.EaseEnter);
        StartBlurTween(Blur, 0.0, ActionMorphTokens.EnterDelaySec, ActionMorphTokens.EnterBlurSec, ActionMorphTokens.EaseEnter);
        ScaleUseSpring = true;
        ScaleTarget = 1.0;
        ScaleDuration = 0.0;
        OffsetXTarget = 0.0;
    }

    public void Exit(ActionMorphFaceEntry entry, ArcMotionLevel motion)
    {
        Active = false;
        if (!Visible || entry == ActionMorphFaceEntry.Instant || motion == ArcMotionLevel.Off)
        {
            JumpRest(visible: false);
            return;
        }

        Exiting = true;
        if (motion != ArcMotionLevel.Full)
        {
            StartOpacityTween(Opacity, 0.0, 0.0, ActionMorphTokens.ReducedExitSec, ActionMorphTokens.EaseOut);
            Blur = 0.0;
            BlurDuration = 0.0;
            return;
        }

        StartOpacityTween(Opacity, 0.0, 0.0, ActionMorphTokens.ExitFadeSec, ActionMorphTokens.EaseStandard);
        StartBlurTween(Blur, ActionMorphTokens.FaceBlur, 0.0, ActionMorphTokens.ExitFadeSec, ActionMorphTokens.EaseStandard);

        if (entry == ActionMorphFaceEntry.Scale)
        {
            ScaleUseSpring = false;
            ScaleStart = Scale;
            ScaleTarget = ActionMorphTokens.ExitScale;
            ScaleDuration = ActionMorphTokens.ExitFadeSec;
            ScaleElapsed = 0.0;
            ScaleEase = ActionMorphTokens.EaseStandard;
        }
        else
        {
            OffsetXTarget = entry == ActionMorphFaceEntry.Forward
                ? -ActionMorphTokens.ExitOffset
                : ActionMorphTokens.ExitOffset;
        }
    }

    public bool Step(double dt)
    {
        if (!Visible)
        {
            return false;
        }

        bool moving = false;

        // Opacity tween
        if (OpacityDuration > 0.0)
        {
            OpacityElapsed += dt;
            double t = OpacityElapsed - OpacityDelay;
            if (t <= 0.0)
            {
                Opacity = OpacityStart;
                moving = true;
            }
            else if (t >= OpacityDuration)
            {
                Opacity = OpacityTarget;
                OpacityDuration = 0.0;
            }
            else
            {
                double e = OpacityEase(t / OpacityDuration);
                Opacity = OpacityStart + (OpacityTarget - OpacityStart) * e;
                moving = true;
            }
        }

        // Blur tween
        if (BlurDuration > 0.0)
        {
            BlurElapsed += dt;
            double t = BlurElapsed - BlurDelay;
            if (t <= 0.0)
            {
                Blur = BlurStart;
                moving = true;
            }
            else if (t >= BlurDuration)
            {
                Blur = BlurTarget;
                BlurDuration = 0.0;
            }
            else
            {
                double e = BlurEase(t / BlurDuration);
                Blur = BlurStart + (BlurTarget - BlurStart) * e;
                moving = true;
            }
        }

        // Scale spring or tween
        if (ScaleUseSpring)
        {
            if (ArcSpecialParts.StepSpring(ref Scale, ref ScaleVel, ScaleTarget, dt, ActionMorphTokens.FaceScaleSpring))
            {
                moving = true;
            }
            else
            {
                ScaleUseSpring = false;
            }
        }
        else if (ScaleDuration > 0.0)
        {
            ScaleElapsed += dt;
            if (ScaleElapsed >= ScaleDuration)
            {
                Scale = ScaleTarget;
                ScaleDuration = 0.0;
            }
            else
            {
                double e = ScaleEase(ScaleElapsed / ScaleDuration);
                Scale = ScaleStart + (ScaleTarget - ScaleStart) * e;
                moving = true;
            }
        }

        // Horizontal slide spring
        if (Math.Abs(OffsetX - OffsetXTarget) > 0.01 || Math.Abs(OffsetXVel) > 0.05)
        {
            if (ArcSpecialParts.StepSpring(ref OffsetX, ref OffsetXVel, OffsetXTarget, dt, ActionMorphTokens.SlideSpring))
            {
                moving = true;
            }
        }
        else
        {
            OffsetX = OffsetXTarget;
            OffsetXVel = 0.0;
        }

        if (Exiting && OpacityDuration <= 0.0 && Opacity <= 0.002)
        {
            JumpRest(visible: false);
            return false;
        }

        return moving;
    }

    private void StartOpacityTween(double from, double to, double delay, double duration, Func<double, double> ease)
    {
        Opacity = from;
        OpacityStart = from;
        OpacityTarget = to;
        OpacityDelay = delay;
        OpacityDuration = duration;
        OpacityElapsed = 0.0;
        OpacityEase = ease;
    }

    private void StartBlurTween(double from, double to, double delay, double duration, Func<double, double> ease)
    {
        Blur = from;
        BlurStart = from;
        BlurTarget = to;
        BlurDelay = delay;
        BlurDuration = duration;
        BlurElapsed = 0.0;
        BlurEase = ease;
    }
}

/// <summary>Staggered entrance state of one menu row.</summary>
internal sealed class ActionMorphRowAnim
{
    public double Y;
    public double YVel;
    public double Delay;
    public double Elapsed;
    public double Opacity = 1.0;
    public bool Animating;

    public void JumpRest()
    {
        Y = 0.0;
        YVel = 0.0;
        Delay = 0.0;
        Elapsed = 0.0;
        Opacity = 1.0;
        Animating = false;
    }

    public void Reveal(int index, bool animate)
    {
        if (!animate)
        {
            JumpRest();
            return;
        }
        Delay = ActionMorphTokens.RowBaseDelaySec + ActionMorphTokens.RowStaggerSec * index;
        Elapsed = 0.0;
        Y = ActionMorphTokens.RowRevealRise;
        YVel = 0.0;
        Opacity = 0.0;
        Animating = true;
    }

    public bool Step(double dt)
    {
        if (!Animating)
        {
            return false;
        }

        Elapsed += dt;
        double t = Elapsed - Delay;
        if (t <= 0.0)
        {
            Y = ActionMorphTokens.RowRevealRise;
            Opacity = 0.0;
            return true;
        }

        bool yMoving = ArcSpecialParts.StepSpring(ref Y, ref YVel, 0.0, dt, ActionMorphTokens.RowSpring);
        bool opMoving = t < ActionMorphTokens.RowFadeSec;
        Opacity = opMoving
            ? ActionMorphTokens.EaseEnter(Math.Clamp(t / ActionMorphTokens.RowFadeSec, 0.0, 1.0))
            : 1.0;

        if (!yMoving && !opMoving)
        {
            Y = 0.0;
            YVel = 0.0;
            Opacity = 1.0;
            Animating = false;
            return false;
        }
        return true;
    }
}

/// <summary>
/// Full deterministic spring &amp; tween motion engine for <see cref="ActionMorph"/>.
/// Runs with zero DOM rebuilds and respects <see cref="ArcMotionLevel"/> (Full / Reduced / Off).
/// </summary>
internal sealed class ActionMorphAnimator
{
    // Surface size & corner radius springs
    public double Width = ActionMorphTokens.ButtonSize;
    public double WidthVel;
    public double TargetWidth = ActionMorphTokens.ButtonSize;

    public double Height = ActionMorphTokens.ButtonSize;
    public double HeightVel;
    public double TargetHeight = ActionMorphTokens.ButtonSize;

    public double Radius = ActionMorphTokens.ButtonRadius;
    public double RadiusVel;
    public double TargetRadius = ActionMorphTokens.ButtonRadius;

    public SpringSpec SurfaceSpring = ActionMorphTokens.GrowSpring;
    public bool SurfaceMoving;
    public double TransitionElapsed;

    // Surface fill, border, shadow elevation, and press scale
    public Color FillCurrent;
    public Color FillStart;
    public Color FillTarget;
    public double FillElapsed;
    public double FillDuration;
    public bool HasFillInitialized;

    public double BorderAlpha;
    public double BorderStart;
    public double BorderTarget;
    public double BorderElapsed;
    public double BorderDuration;

    public double ShadowElevation;
    public double ShadowStart;
    public double ShadowTarget;
    public double ShadowElapsed;
    public double ShadowDuration;

    public double PressScale = 1.0;
    public double PressScaleVel;
    public double PressScaleTarget = 1.0;

    // Three persistent face channels
    public readonly ActionMorphFaceAnim TriggerFace = new();
    public readonly ActionMorphFaceAnim MenuFace = new();
    public readonly ActionMorphFaceAnim ComposerFace = new();

    // Trigger plus & check stroke-draw channels
    public double PlusProgress = 1.0;
    public double PlusVel;
    public double PlusTarget = 1.0;
    public bool PlusUseSpring;
    public double PlusStart = 1.0;
    public double PlusElapsed;
    public double PlusDuration;

    public double CheckProgress;
    public double CheckVel;
    public double CheckTarget;
    public bool CheckUseSpring;
    public double CheckStart;
    public double CheckElapsed;
    public double CheckDuration;

    public double CheckDrawProgress = 1.0;
    public double CheckDrawElapsed;
    public bool CheckDrawPlaying;

    // Menu header fade, staggered rows, and gliding highlight
    public double MenuHeaderOpacity = 1.0;
    public double MenuHeaderElapsed;
    public bool MenuHeaderAnimating;

    public readonly List<ActionMorphRowAnim> RowAnims = new();

    public double HighlightX;
    public double HighlightXVel;
    public double HighlightTargetX;
    public double HighlightY;
    public double HighlightYVel;
    public double HighlightTargetY;
    public double HighlightW;
    public double HighlightWVel;
    public double HighlightTargetW;
    public double HighlightH;
    public double HighlightHVel;
    public double HighlightTargetH;
    public bool HighlightPlaced;

    public double HighlightOpacity;
    public double HighlightOpacityStart;
    public double HighlightOpacityTarget;
    public double HighlightOpacityElapsed;
    public double HighlightOpacityDuration;

    // Composer header fade, error shake, message lift, choices thumb, submit press & busy swap
    public double ComposerHeaderOpacity = 1.0;
    public double ComposerHeaderElapsed;
    public bool ComposerHeaderAnimating;

    public double ShakeX;
    public double ShakeXVel;
    public bool Shaking;

    public double MessageOpacity;
    public double MessageOpacityVel;
    public double MessageOpacityTarget;
    public bool MessageOpacityUseSpring;
    public double MessageOpacityStart;
    public double MessageOpacityElapsed;
    public double MessageOpacityDuration;

    public double MessageY;
    public double MessageYVel;
    public double MessageYTarget;
    public bool MessageYUseSpring;

    public double ChoiceThumbX;
    public double ChoiceThumbXVel;
    public double ChoiceThumbTargetX;
    public double ChoiceThumbW;
    public double ChoiceThumbWVel;
    public double ChoiceThumbTargetW;
    public bool ChoiceThumbPlaced;

    public double SubmitPressScale = 1.0;
    public double SubmitPressScaleVel;
    public double SubmitPressScaleTarget = 1.0;

    public bool IsSubmitBusy;
    public double SubmitBusyOpacity;
    public double SubmitBusyOpacityStart;
    public double SubmitBusyOpacityTarget;
    public double SubmitBusyOpacityElapsed;
    public double SubmitBusyOpacityDuration;

    public double SubmitBusyDrop;
    public double SubmitBusyDropStart;
    public double SubmitBusyDropTarget;
    public double SubmitBusyDropElapsed;
    public double SubmitBusyDropDuration;

    public double SpinnerAngleRad;

    public ActionMorphAnimator()
    {
        TriggerFace.JumpRest(visible: true);
        MenuFace.JumpRest(visible: false);
        ComposerFace.JumpRest(visible: false);
    }

    public bool IsMorphClipActive =>
        (SurfaceMoving || TriggerFace.Exiting || MenuFace.Exiting || ComposerFace.Exiting)
        && TransitionElapsed > 0.001;

    public void EnsureRowCount(int count)
    {
        while (RowAnims.Count < count)
        {
            RowAnims.Add(new ActionMorphRowAnim());
        }
        while (RowAnims.Count > count)
        {
            RowAnims.RemoveAt(RowAnims.Count - 1);
        }
    }

    public void SyncSurfaceTarget(
        double width,
        double height,
        double radius,
        SpringSpec spring,
        ArcMotionLevel motion,
        bool jump)
    {
        TargetWidth = Math.Max(ActionMorphTokens.ButtonSize, width);
        TargetHeight = Math.Max(ActionMorphTokens.ButtonSize, height);
        TargetRadius = radius;
        SurfaceSpring = spring;

        if (jump || motion == ArcMotionLevel.Off)
        {
            Width = TargetWidth;
            WidthVel = 0.0;
            Height = TargetHeight;
            HeightVel = 0.0;
            Radius = TargetRadius;
            RadiusVel = 0.0;
            SurfaceMoving = false;
            return;
        }

        if (Math.Abs(Width - TargetWidth) > 0.25
            || Math.Abs(Height - TargetHeight) > 0.25
            || Math.Abs(Radius - TargetRadius) > 0.1)
        {
            SurfaceMoving = true;
        }
    }

    public void SyncSurfaceAppearance(
        Color targetFill,
        bool isOpen,
        ArcMotionLevel motion,
        bool jump)
    {
        double targetBorder = isOpen ? 1.0 : 0.0;
        double targetShadow = isOpen ? 1.0 : 0.0;

        if (!HasFillInitialized || jump || motion == ArcMotionLevel.Off)
        {
            HasFillInitialized = true;
            FillCurrent = targetFill;
            FillStart = targetFill;
            FillTarget = targetFill;
            FillDuration = 0.0;
            BorderAlpha = targetBorder;
            BorderStart = targetBorder;
            BorderTarget = targetBorder;
            BorderDuration = 0.0;
            ShadowElevation = targetShadow;
            ShadowStart = targetShadow;
            ShadowTarget = targetShadow;
            ShadowDuration = 0.0;
            return;
        }

        if (FillTarget != targetFill)
        {
            FillStart = FillCurrent;
            FillTarget = targetFill;
            FillElapsed = 0.0;
            FillDuration = motion == ArcMotionLevel.Full
                ? ActionMorphTokens.SurfaceFillSec
                : ActionMorphTokens.SurfaceFillReducedSec;
        }

        if (Math.Abs(BorderTarget - targetBorder) > 0.001)
        {
            BorderStart = BorderAlpha;
            BorderTarget = targetBorder;
            BorderElapsed = 0.0;
            BorderDuration = motion == ArcMotionLevel.Full
                ? ActionMorphTokens.SurfaceFillSec
                : ActionMorphTokens.SurfaceFillReducedSec;
        }

        if (Math.Abs(ShadowTarget - targetShadow) > 0.001)
        {
            if (motion == ArcMotionLevel.Full)
            {
                ShadowStart = ShadowElevation;
                ShadowTarget = targetShadow;
                ShadowElapsed = 0.0;
                ShadowDuration = ActionMorphTokens.SurfaceShadowSec;
            }
            else
            {
                ShadowElevation = targetShadow;
                ShadowStart = targetShadow;
                ShadowTarget = targetShadow;
                ShadowDuration = 0.0;
            }
        }
    }

    public void TransitionView(
        ActionMorphView from,
        ActionMorphView to,
        ActionMorphFaceEntry entry,
        ArcMotionLevel motion,
        int actionCount)
    {
        TransitionElapsed = 0.0;

        if (from != to)
        {
            FaceFor(from).Exit(entry, motion);
            FaceFor(to).Enter(entry, motion);
        }

        bool fullAnimate = entry != ActionMorphFaceEntry.Instant && motion == ArcMotionLevel.Full;

        if (to == ActionMorphView.Menu)
        {
            EnsureRowCount(actionCount);
            if (fullAnimate)
            {
                MenuHeaderOpacity = 0.0;
                MenuHeaderElapsed = 0.0;
                MenuHeaderAnimating = true;
            }
            else
            {
                MenuHeaderOpacity = 1.0;
                MenuHeaderAnimating = false;
            }

            for (int i = 0; i < RowAnims.Count; i++)
            {
                RowAnims[i].Reveal(i, fullAnimate);
            }
        }
        else if (to == ActionMorphView.Composer)
        {
            if (fullAnimate)
            {
                ComposerHeaderOpacity = 0.0;
                ComposerHeaderElapsed = 0.0;
                ComposerHeaderAnimating = true;
            }
            else
            {
                ComposerHeaderOpacity = 1.0;
                ComposerHeaderAnimating = false;
            }
        }
    }

    public void SetTriggerPressed(bool pressed, ArcMotionLevel motion)
    {
        double target = pressed && motion == ArcMotionLevel.Full ? ActionMorphTokens.TriggerPressScale : 1.0;
        PressScaleTarget = target;
        if (motion != ArcMotionLevel.Full)
        {
            PressScale = 1.0;
            PressScaleVel = 0.0;
        }
    }

    public void SetSuccess(bool success, bool animate, ArcMotionLevel motion)
    {
        if (!animate || motion == ArcMotionLevel.Off)
        {
            PlusProgress = success ? 0.0 : 1.0;
            PlusTarget = PlusProgress;
            PlusVel = 0.0;
            PlusUseSpring = false;
            PlusDuration = 0.0;

            CheckProgress = success ? 1.0 : 0.0;
            CheckTarget = CheckProgress;
            CheckVel = 0.0;
            CheckUseSpring = false;
            CheckDuration = 0.0;

            CheckDrawProgress = 1.0;
            CheckDrawPlaying = false;
            return;
        }

        bool full = motion == ArcMotionLevel.Full;
        if (success)
        {
            PlusProgress = 0.0;
            PlusTarget = 0.0;
            PlusVel = 0.0;
            PlusUseSpring = false;
            PlusDuration = 0.0;

            CheckProgress = 0.0;
            CheckVel = 0.0;
            CheckTarget = 1.0;

            if (full)
            {
                CheckUseSpring = true;
                CheckDuration = 0.0;
                CheckDrawProgress = 0.0;
                CheckDrawElapsed = 0.0;
                CheckDrawPlaying = true;
            }
            else
            {
                CheckUseSpring = false;
                CheckStart = 0.0;
                CheckElapsed = 0.0;
                CheckDuration = ActionMorphTokens.CheckExitSec;
                CheckDrawProgress = 1.0;
                CheckDrawPlaying = false;
            }
            return;
        }

        // Reset: check exits in 120 ms ease-out, plus springs back in rotating from -90° (or fades in Reduced)
        CheckUseSpring = false;
        CheckStart = CheckProgress;
        CheckTarget = 0.0;
        CheckElapsed = 0.0;
        CheckDuration = ActionMorphTokens.CheckExitSec;
        CheckDrawPlaying = false;

        PlusTarget = 1.0;
        if (full)
        {
            PlusUseSpring = true;
            PlusDuration = 0.0;
        }
        else
        {
            PlusUseSpring = false;
            PlusStart = PlusProgress;
            PlusElapsed = 0.0;
            PlusDuration = ActionMorphTokens.CheckExitSec;
        }
    }

    public void MoveMenuHighlight(double x, double y, double w, double h, bool animate, ArcMotionLevel motion)
    {
        HighlightTargetX = x;
        HighlightTargetY = y;
        HighlightTargetW = w;
        HighlightTargetH = h;

        bool doAnim = animate && HighlightPlaced && motion == ArcMotionLevel.Full;
        if (!doAnim)
        {
            HighlightX = x;
            HighlightXVel = 0.0;
            HighlightY = y;
            HighlightYVel = 0.0;
            HighlightW = w;
            HighlightWVel = 0.0;
            HighlightH = h;
            HighlightHVel = 0.0;
        }
        HighlightPlaced = true;

        if (motion == ArcMotionLevel.Off || !animate)
        {
            HighlightOpacity = 1.0;
            HighlightOpacityTarget = 1.0;
            HighlightOpacityDuration = 0.0;
        }
        else if (Math.Abs(HighlightOpacityTarget - 1.0) > 0.01)
        {
            HighlightOpacityStart = HighlightOpacity;
            HighlightOpacityTarget = 1.0;
            HighlightOpacityElapsed = 0.0;
            HighlightOpacityDuration = 0.120;
        }
    }

    public void HideMenuHighlight(bool animate, ArcMotionLevel motion)
    {
        if (!animate || motion == ArcMotionLevel.Off)
        {
            HighlightOpacity = 0.0;
            HighlightOpacityTarget = 0.0;
            HighlightOpacityDuration = 0.0;
            return;
        }

        HighlightOpacityStart = HighlightOpacity;
        HighlightOpacityTarget = 0.0;
        HighlightOpacityElapsed = 0.0;
        HighlightOpacityDuration = 0.120;
    }

    public void MoveChoiceThumb(double x, double w, bool animate, ArcMotionLevel motion)
    {
        ChoiceThumbTargetX = x;
        ChoiceThumbTargetW = w;
        if (!animate || !ChoiceThumbPlaced || motion != ArcMotionLevel.Full)
        {
            ChoiceThumbX = x;
            ChoiceThumbXVel = 0.0;
            ChoiceThumbW = w;
            ChoiceThumbWVel = 0.0;
        }
        ChoiceThumbPlaced = true;
    }

    public void ResetChoiceThumb()
    {
        ChoiceThumbPlaced = false;
    }

    public void TriggerErrorShakeAndMessage(ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Full)
        {
            MessageY = ActionMorphTokens.MessageRise;
            MessageYVel = 0.0;
            MessageYTarget = 0.0;
            MessageYUseSpring = true;

            MessageOpacity = 0.0;
            MessageOpacityVel = 0.0;
            MessageOpacityTarget = 1.0;
            MessageOpacityUseSpring = true;
            MessageOpacityDuration = 0.0;

            ShakeXVel = ActionMorphTokens.ShakeVelocity;
            Shaking = true;
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            MessageY = 0.0;
            MessageYVel = 0.0;
            MessageYUseSpring = false;

            MessageOpacity = 0.0;
            MessageOpacityStart = 0.0;
            MessageOpacityTarget = 1.0;
            MessageOpacityElapsed = 0.0;
            MessageOpacityDuration = ActionMorphTokens.MessageExitSec;
            MessageOpacityUseSpring = false;
            Shaking = false;
            ShakeX = 0.0;
            ShakeXVel = 0.0;
        }
        else
        {
            MessageY = 0.0;
            MessageYVel = 0.0;
            MessageYUseSpring = false;
            MessageOpacity = 1.0;
            MessageOpacityTarget = 1.0;
            MessageOpacityUseSpring = false;
            MessageOpacityDuration = 0.0;
            Shaking = false;
            ShakeX = 0.0;
            ShakeXVel = 0.0;
        }
    }

    public void ClearMessage(bool animate, ArcMotionLevel motion)
    {
        MessageYUseSpring = false;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            MessageOpacity = 0.0;
            MessageOpacityTarget = 0.0;
            MessageOpacityUseSpring = false;
            MessageOpacityDuration = 0.0;
            MessageY = 0.0;
            MessageYVel = 0.0;
            return;
        }

        MessageOpacityUseSpring = false;
        MessageOpacityStart = MessageOpacity;
        MessageOpacityTarget = 0.0;
        MessageOpacityElapsed = 0.0;
        MessageOpacityDuration = ActionMorphTokens.MessageExitSec;
    }

    public void SetSubmitPressed(bool pressed, ArcMotionLevel motion)
    {
        SubmitPressScaleTarget = pressed && motion == ArcMotionLevel.Full ? ActionMorphTokens.SubmitPressScale : 1.0;
        if (motion != ArcMotionLevel.Full)
        {
            SubmitPressScale = 1.0;
            SubmitPressScaleVel = 0.0;
        }
    }

    public void SetSubmitBusy(bool busy, ArcMotionLevel motion)
    {
        IsSubmitBusy = busy;
        double target = busy ? 1.0 : 0.0;
        if (motion == ArcMotionLevel.Off)
        {
            SubmitBusyOpacity = target;
            SubmitBusyOpacityTarget = target;
            SubmitBusyOpacityDuration = 0.0;
            SubmitBusyDrop = target;
            SubmitBusyDropTarget = target;
            SubmitBusyDropDuration = 0.0;
            return;
        }

        SubmitBusyOpacityStart = SubmitBusyOpacity;
        SubmitBusyOpacityTarget = target;
        SubmitBusyOpacityElapsed = 0.0;
        SubmitBusyOpacityDuration = motion == ArcMotionLevel.Full
            ? ActionMorphTokens.SubmitSwapOpacitySec
            : ActionMorphTokens.SurfaceFillReducedSec;

        if (motion == ArcMotionLevel.Full)
        {
            SubmitBusyDropStart = SubmitBusyDrop;
            SubmitBusyDropTarget = target;
            SubmitBusyDropElapsed = 0.0;
            SubmitBusyDropDuration = ActionMorphTokens.SubmitSwapDropSec;
        }
        else
        {
            SubmitBusyDrop = target;
            SubmitBusyDropTarget = target;
            SubmitBusyDropDuration = 0.0;
        }
    }

    public ActionMorphFaceAnim FaceFor(ActionMorphView view) => view switch
    {
        ActionMorphView.Menu => MenuFace,
        ActionMorphView.Composer => ComposerFace,
        _ => TriggerFace,
    };

    /// <summary>Advances all active springs and tweens by <paramref name="dt"/> seconds. Returns true while motion continues.</summary>
    public bool Step(double dt)
    {
        if (dt <= 0.0)
        {
            return false;
        }

        TransitionElapsed += dt;
        bool moving = false;

        // 1. Surface size & corner radius
        if (SurfaceMoving)
        {
            bool wM = StepPxSpring(ref Width, ref WidthVel, TargetWidth, dt, SurfaceSpring);
            bool hM = StepPxSpring(ref Height, ref HeightVel, TargetHeight, dt, SurfaceSpring);
            bool rM = StepPxSpring(ref Radius, ref RadiusVel, TargetRadius, dt, SurfaceSpring);
            SurfaceMoving = wM || hM || rM;
            if (SurfaceMoving) moving = true;
        }

        // 2. Surface fill, border, shadow elevation
        if (FillDuration > 0.0)
        {
            FillElapsed += dt;
            if (FillElapsed >= FillDuration)
            {
                FillCurrent = FillTarget;
                FillDuration = 0.0;
            }
            else
            {
                double e = ActionMorphTokens.EaseStandard(FillElapsed / FillDuration);
                FillCurrent = ArcSpecialParts.LerpColor(FillStart, FillTarget, (float)e);
                moving = true;
            }
        }

        if (BorderDuration > 0.0)
        {
            BorderElapsed += dt;
            if (BorderElapsed >= BorderDuration)
            {
                BorderAlpha = BorderTarget;
                BorderDuration = 0.0;
            }
            else
            {
                double e = ActionMorphTokens.EaseStandard(BorderElapsed / BorderDuration);
                BorderAlpha = BorderStart + (BorderTarget - BorderStart) * e;
                moving = true;
            }
        }

        if (ShadowDuration > 0.0)
        {
            ShadowElapsed += dt;
            if (ShadowElapsed >= ShadowDuration)
            {
                ShadowElevation = ShadowTarget;
                ShadowDuration = 0.0;
            }
            else
            {
                double e = ActionMorphTokens.EaseStandard(ShadowElapsed / ShadowDuration);
                ShadowElevation = ShadowStart + (ShadowTarget - ShadowStart) * e;
                moving = true;
            }
        }

        // 3. Trigger press scale
        if (Math.Abs(PressScale - PressScaleTarget) > 0.0008 || Math.Abs(PressScaleVel) > 0.005)
        {
            if (ArcSpecialParts.StepSpring(ref PressScale, ref PressScaleVel, PressScaleTarget, dt, ActionMorphTokens.TriggerPressSpring))
            {
                moving = true;
            }
        }
        else
        {
            PressScale = PressScaleTarget;
            PressScaleVel = 0.0;
        }

        // 4. Face channels
        if (TriggerFace.Step(dt)) moving = true;
        if (MenuFace.Step(dt)) moving = true;
        if (ComposerFace.Step(dt)) moving = true;

        // 5. Trigger plus & check stroke-draw
        if (PlusUseSpring)
        {
            if (ArcSpecialParts.StepSpring(ref PlusProgress, ref PlusVel, PlusTarget, dt, ActionMorphTokens.PlusSpring))
            {
                moving = true;
            }
            else
            {
                PlusUseSpring = false;
            }
        }
        else if (PlusDuration > 0.0)
        {
            PlusElapsed += dt;
            if (PlusElapsed >= PlusDuration)
            {
                PlusProgress = PlusTarget;
                PlusDuration = 0.0;
            }
            else
            {
                double e = ActionMorphTokens.EaseOut(PlusElapsed / PlusDuration);
                PlusProgress = PlusStart + (PlusTarget - PlusStart) * e;
                moving = true;
            }
        }

        if (CheckUseSpring)
        {
            if (ArcSpecialParts.StepSpring(ref CheckProgress, ref CheckVel, CheckTarget, dt, ActionMorphTokens.CheckSpring))
            {
                moving = true;
            }
            else
            {
                CheckUseSpring = false;
            }
        }
        else if (CheckDuration > 0.0)
        {
            CheckElapsed += dt;
            if (CheckElapsed >= CheckDuration)
            {
                CheckProgress = CheckTarget;
                CheckDuration = 0.0;
            }
            else
            {
                double e = ActionMorphTokens.EaseOut(CheckElapsed / CheckDuration);
                CheckProgress = CheckStart + (CheckTarget - CheckStart) * e;
                moving = true;
            }
        }

        if (CheckDrawPlaying)
        {
            CheckDrawElapsed += dt;
            double t = CheckDrawElapsed - ActionMorphTokens.CheckDrawDelaySec;
            if (t <= 0.0)
            {
                CheckDrawProgress = 0.0;
                moving = true;
            }
            else if (t >= ActionMorphTokens.CheckDrawDurationSec)
            {
                CheckDrawProgress = 1.0;
                CheckDrawPlaying = false;
            }
            else
            {
                CheckDrawProgress = ActionMorphTokens.EaseEnter(t / ActionMorphTokens.CheckDrawDurationSec);
                moving = true;
            }
        }

        // 6. Menu header & staggered rows
        if (MenuHeaderAnimating)
        {
            MenuHeaderElapsed += dt;
            double t = MenuHeaderElapsed - ActionMorphTokens.HeaderDelaySec;
            if (t <= 0.0)
            {
                MenuHeaderOpacity = 0.0;
                moving = true;
            }
            else if (t >= ActionMorphTokens.HeaderFadeSec)
            {
                MenuHeaderOpacity = 1.0;
                MenuHeaderAnimating = false;
            }
            else
            {
                MenuHeaderOpacity = ActionMorphTokens.EaseEnter(t / ActionMorphTokens.HeaderFadeSec);
                moving = true;
            }
        }

        for (int i = 0; i < RowAnims.Count; i++)
        {
            if (RowAnims[i].Step(dt))
            {
                moving = true;
            }
        }

        // 7. Menu gliding highlight
        if (HighlightPlaced)
        {
            bool hx = StepPxSpring(ref HighlightX, ref HighlightXVel, HighlightTargetX, dt, ActionMorphTokens.HighlightSpring);
            bool hy = StepPxSpring(ref HighlightY, ref HighlightYVel, HighlightTargetY, dt, ActionMorphTokens.HighlightSpring);
            bool hw = StepPxSpring(ref HighlightW, ref HighlightWVel, HighlightTargetW, dt, ActionMorphTokens.HighlightSpring);
            bool hh = StepPxSpring(ref HighlightH, ref HighlightHVel, HighlightTargetH, dt, ActionMorphTokens.HighlightSpring);
            if (hx || hy || hw || hh) moving = true;
        }

        if (HighlightOpacityDuration > 0.0)
        {
            HighlightOpacityElapsed += dt;
            if (HighlightOpacityElapsed >= HighlightOpacityDuration)
            {
                HighlightOpacity = HighlightOpacityTarget;
                HighlightOpacityDuration = 0.0;
            }
            else
            {
                double e = ActionMorphTokens.EaseOut(HighlightOpacityElapsed / HighlightOpacityDuration);
                HighlightOpacity = HighlightOpacityStart + (HighlightOpacityTarget - HighlightOpacityStart) * e;
                moving = true;
            }
        }

        // 8. Composer header, shake, message, choices thumb
        if (ComposerHeaderAnimating)
        {
            ComposerHeaderElapsed += dt;
            double t = ComposerHeaderElapsed - ActionMorphTokens.HeaderDelaySec;
            if (t <= 0.0)
            {
                ComposerHeaderOpacity = 0.0;
                moving = true;
            }
            else if (t >= ActionMorphTokens.HeaderFadeSec)
            {
                ComposerHeaderOpacity = 1.0;
                ComposerHeaderAnimating = false;
            }
            else
            {
                ComposerHeaderOpacity = ActionMorphTokens.EaseEnter(t / ActionMorphTokens.HeaderFadeSec);
                moving = true;
            }
        }

        if (Shaking)
        {
            bool sm = StepPxSpring(ref ShakeX, ref ShakeXVel, 0.0, dt, ActionMorphTokens.ShakeSpring);
            Shaking = sm;
            if (sm) moving = true;
        }

        if (MessageOpacityUseSpring)
        {
            if (ArcSpecialParts.StepSpring(ref MessageOpacity, ref MessageOpacityVel, MessageOpacityTarget, dt, ActionMorphTokens.MessageSpring))
            {
                moving = true;
            }
            else
            {
                MessageOpacityUseSpring = false;
            }
        }
        else if (MessageOpacityDuration > 0.0)
        {
            MessageOpacityElapsed += dt;
            if (MessageOpacityElapsed >= MessageOpacityDuration)
            {
                MessageOpacity = MessageOpacityTarget;
                MessageOpacityDuration = 0.0;
            }
            else
            {
                double e = ActionMorphTokens.EaseOut(MessageOpacityElapsed / MessageOpacityDuration);
                MessageOpacity = MessageOpacityStart + (MessageOpacityTarget - MessageOpacityStart) * e;
                moving = true;
            }
        }

        if (MessageYUseSpring)
        {
            if (StepPxSpring(ref MessageY, ref MessageYVel, MessageYTarget, dt, ActionMorphTokens.MessageSpring))
            {
                moving = true;
            }
            else
            {
                MessageYUseSpring = false;
            }
        }

        if (ChoiceThumbPlaced)
        {
            bool cx = StepPxSpring(ref ChoiceThumbX, ref ChoiceThumbXVel, ChoiceThumbTargetX, dt, ActionMorphTokens.GlideSpring);
            bool cw = StepPxSpring(ref ChoiceThumbW, ref ChoiceThumbWVel, ChoiceThumbTargetW, dt, ActionMorphTokens.GlideSpring);
            if (cx || cw) moving = true;
        }

        // 9. Submit press scale & busy swap + spinner
        if (Math.Abs(SubmitPressScale - SubmitPressScaleTarget) > 0.0008 || Math.Abs(SubmitPressScaleVel) > 0.005)
        {
            if (ArcSpecialParts.StepSpring(ref SubmitPressScale, ref SubmitPressScaleVel, SubmitPressScaleTarget, dt, ActionMorphTokens.SubmitPressSpring))
            {
                moving = true;
            }
        }
        else
        {
            SubmitPressScale = SubmitPressScaleTarget;
            SubmitPressScaleVel = 0.0;
        }

        if (SubmitBusyOpacityDuration > 0.0)
        {
            SubmitBusyOpacityElapsed += dt;
            if (SubmitBusyOpacityElapsed >= SubmitBusyOpacityDuration)
            {
                SubmitBusyOpacity = SubmitBusyOpacityTarget;
                SubmitBusyOpacityDuration = 0.0;
            }
            else
            {
                double e = ActionMorphTokens.EaseStandard(SubmitBusyOpacityElapsed / SubmitBusyOpacityDuration);
                SubmitBusyOpacity = SubmitBusyOpacityStart + (SubmitBusyOpacityTarget - SubmitBusyOpacityStart) * e;
                moving = true;
            }
        }

        if (SubmitBusyDropDuration > 0.0)
        {
            SubmitBusyDropElapsed += dt;
            if (SubmitBusyDropElapsed >= SubmitBusyDropDuration)
            {
                SubmitBusyDrop = SubmitBusyDropTarget;
                SubmitBusyDropDuration = 0.0;
            }
            else
            {
                double e = ActionMorphTokens.EaseEnter(SubmitBusyDropElapsed / SubmitBusyDropDuration);
                SubmitBusyDrop = SubmitBusyDropStart + (SubmitBusyDropTarget - SubmitBusyDropStart) * e;
                moving = true;
            }
        }

        if (IsSubmitBusy)
        {
            SpinnerAngleRad = (SpinnerAngleRad + dt * Math.PI * 2.4) % (Math.PI * 2.0);
            moving = true;
        }

        return moving;
    }

    private static bool StepPxSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec)
    {
        double dx = value - target;
        if (Math.Abs(dx) < 0.08 && Math.Abs(velocity) < 0.25)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        return Math.Abs(nextDx) >= 0.08 || Math.Abs(nextV) >= 0.25;
    }
}
