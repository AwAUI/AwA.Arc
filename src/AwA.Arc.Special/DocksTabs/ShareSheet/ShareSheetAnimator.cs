using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>How one face of <see cref="ShareSheet"/> replaces another.</summary>
internal enum ShareSheetFaceSwap
{
    /// <summary>No transition (instant snap).</summary>
    Instant,

    /// <summary>Button ↔ Panel / Button ↔ Sent: scale 0.94 ↔ 1 ↔ 0.96 + 4 px blur crossfade.</summary>
    Scale,

    /// <summary>Panel ↔ Sent: ±32 px horizontal slide + 4 px blur crossfade.</summary>
    Slide,
}

/// <summary>Per-face animated visual channels (opacity, blur, scale, horizontal slide).</summary>
internal sealed class ShareSheetFaceAnim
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
    public Func<double, double> OpacityEase = ShareSheetTokens.EaseFaceEnter;

    public double Blur;
    public double BlurStart;
    public double BlurTarget;
    public double BlurDelay;
    public double BlurDuration;
    public double BlurElapsed;
    public Func<double, double> BlurEase = ShareSheetTokens.EaseFaceEnter;

    public double Scale = 1.0;
    public double ScaleVel;
    public double ScaleTarget = 1.0;
    public bool ScaleUseSpring;
    public double ScaleStart = 1.0;
    public double ScaleDuration;
    public double ScaleElapsed;
    public Func<double, double> ScaleEase = ShareSheetTokens.EaseStandard;

    public double ShiftX;
    public double ShiftXVel;
    public double ShiftXTarget;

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
        ShiftX = 0.0;
        ShiftXVel = 0.0;
        ShiftXTarget = 0.0;
    }

    public void Enter(ShareSheetFaceSwap swap, int direction, ArcMotionLevel motion)
    {
        bool fromCurrent = Visible && Opacity > 0.01;
        Active = true;
        Exiting = false;
        Visible = true;

        if (swap == ShareSheetFaceSwap.Instant || motion == ArcMotionLevel.Off)
        {
            JumpRest(visible: true);
            return;
        }

        double delay = fromCurrent ? 0.0 : ShareSheetTokens.FaceEnterDelaySec;
        StartOpacityTween(fromCurrent ? Opacity : 0.0, 1.0, delay, ShareSheetTokens.FaceEnterSec, ShareSheetTokens.EaseFaceEnter);

        if (motion != ArcMotionLevel.Full)
        {
            // Reduced motion: plain fade, no blur, scale, or slide.
            Blur = 0.0;
            BlurDuration = 0.0;
            Scale = 1.0;
            ScaleVel = 0.0;
            ScaleTarget = 1.0;
            ScaleUseSpring = false;
            ScaleDuration = 0.0;
            ShiftX = 0.0;
            ShiftXVel = 0.0;
            ShiftXTarget = 0.0;
            return;
        }

        StartBlurTween(fromCurrent ? Blur : ShareSheetTokens.FaceBlur, 0.0, delay, ShareSheetTokens.FaceEnterSec, ShareSheetTokens.EaseFaceEnter);

        if (swap == ShareSheetFaceSwap.Scale)
        {
            if (!fromCurrent)
            {
                ShiftX = 0.0;
                ShiftXVel = 0.0;
                Scale = ShareSheetTokens.FaceEnterScale;
                ScaleVel = 0.0;
            }
            ScaleUseSpring = true;
            ScaleTarget = 1.0;
            ScaleDuration = 0.0;
            ShiftXTarget = 0.0;
        }
        else
        {
            if (!fromCurrent)
            {
                Scale = 1.0;
                ScaleVel = 0.0;
                ShiftX = ShareSheetTokens.FaceSlideDistance * direction;
                ShiftXVel = 0.0;
            }
            ScaleUseSpring = true;
            ScaleTarget = 1.0;
            ScaleDuration = 0.0;
            ShiftXTarget = 0.0;
        }
    }

    public void Exit(ShareSheetFaceSwap swap, int direction, ArcMotionLevel motion)
    {
        Active = false;
        if (!Visible || swap == ShareSheetFaceSwap.Instant || motion == ArcMotionLevel.Off)
        {
            JumpRest(visible: false);
            return;
        }

        Exiting = true;
        StartOpacityTween(Opacity, 0.0, 0.0, ShareSheetTokens.FaceExitSec, ShareSheetTokens.EaseEnter);

        if (motion != ArcMotionLevel.Full)
        {
            Blur = 0.0;
            BlurDuration = 0.0;
            return;
        }

        StartBlurTween(Blur, ShareSheetTokens.FaceBlur, 0.0, ShareSheetTokens.FaceExitSec, ShareSheetTokens.EaseEnter);

        if (swap == ShareSheetFaceSwap.Scale)
        {
            ScaleUseSpring = false;
            ScaleStart = Scale;
            ScaleTarget = ShareSheetTokens.FaceExitScaleTo;
            ScaleDuration = ShareSheetTokens.FaceExitScaleSec;
            ScaleElapsed = 0.0;
            ScaleEase = ShareSheetTokens.EaseStandard;
        }
        else
        {
            ShiftXTarget = -ShareSheetTokens.FaceSlideDistance * direction;
        }
    }

    public bool Step(double dt)
    {
        if (!Visible)
        {
            return false;
        }

        bool moving = false;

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
                Opacity = OpacityStart + (OpacityTarget - OpacityStart) * OpacityEase(t / OpacityDuration);
                moving = true;
            }
        }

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
                Blur = BlurStart + (BlurTarget - BlurStart) * BlurEase(t / BlurDuration);
                moving = true;
            }
        }

        if (ScaleUseSpring)
        {
            if (ArcSpecialParts.StepSpring(ref Scale, ref ScaleVel, ScaleTarget, dt, ShareSheetTokens.FaceScaleSpring))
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
                Scale = ScaleStart + (ScaleTarget - ScaleStart) * ScaleEase(ScaleElapsed / ScaleDuration);
                moving = true;
            }
        }

        if (Math.Abs(ShiftX - ShiftXTarget) > 0.01 || Math.Abs(ShiftXVel) > 0.05)
        {
            if (ArcSpecialParts.StepSpring(ref ShiftX, ref ShiftXVel, ShiftXTarget, dt, ShareSheetTokens.FaceSlideSpring))
            {
                moving = true;
            }
        }
        else
        {
            ShiftX = ShiftXTarget;
            ShiftXVel = 0.0;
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

/// <summary>Per-person picked ring and check badge animation state.</summary>
internal sealed class ShareSheetPersonAnim
{
    public bool TargetPicked;
    public double RingOpacity;
    public double RingStart;
    public double RingElapsed;
    public double RingDuration;

    public double BadgeOpacity;
    public double BadgeOpacityStart;
    public double BadgeOpacityElapsed;
    public double BadgeOpacityDuration;

    public double BadgeScale = 0.4;
    public double BadgeScaleVel;
    public double BadgeScaleTarget = 0.4;

    public void SetPicked(bool picked, ArcMotionLevel motion, bool animate)
    {
        TargetPicked = picked;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            RingOpacity = picked ? 1.0 : 0.0;
            RingDuration = 0.0;
            BadgeOpacity = picked ? 1.0 : 0.0;
            BadgeOpacityDuration = 0.0;
            BadgeScale = picked ? 1.0 : 0.4;
            BadgeScaleVel = 0.0;
            BadgeScaleTarget = BadgeScale;
            return;
        }

        double dur = motion == ArcMotionLevel.Full ? ShareSheetTokens.FastFadeSec : ShareSheetTokens.InstantFadeSec;
        RingStart = RingOpacity;
        RingElapsed = 0.0;
        RingDuration = dur;

        BadgeOpacityStart = BadgeOpacity;
        BadgeOpacityElapsed = 0.0;
        BadgeOpacityDuration = dur;

        if (motion == ArcMotionLevel.Full)
        {
            BadgeScaleTarget = picked ? 1.0 : 0.4;
        }
        else
        {
            BadgeScale = 1.0;
            BadgeScaleVel = 0.0;
            BadgeScaleTarget = 1.0;
        }
    }

    public bool Step(double dt)
    {
        bool moving = false;

        if (RingDuration > 0.0)
        {
            RingElapsed += dt;
            double target = TargetPicked ? 1.0 : 0.0;
            if (RingElapsed >= RingDuration)
            {
                RingOpacity = target;
                RingDuration = 0.0;
            }
            else
            {
                double e = ShareSheetTokens.EaseStandard(RingElapsed / RingDuration);
                RingOpacity = RingStart + (target - RingStart) * e;
                moving = true;
            }
        }

        if (BadgeOpacityDuration > 0.0)
        {
            BadgeOpacityElapsed += dt;
            double target = TargetPicked ? 1.0 : 0.0;
            if (BadgeOpacityElapsed >= BadgeOpacityDuration)
            {
                BadgeOpacity = target;
                BadgeOpacityDuration = 0.0;
            }
            else
            {
                double e = ShareSheetTokens.EaseStandard(BadgeOpacityElapsed / BadgeOpacityDuration);
                BadgeOpacity = BadgeOpacityStart + (target - BadgeOpacityStart) * e;
                moving = true;
            }
        }

        if (Math.Abs(BadgeScale - BadgeScaleTarget) > 0.002 || Math.Abs(BadgeScaleVel) > 0.01)
        {
            if (ArcSpecialParts.StepSpring(ref BadgeScale, ref BadgeScaleVel, BadgeScaleTarget, dt, ShareSheetTokens.BadgeSpring))
            {
                moving = true;
            }
        }
        else
        {
            BadgeScale = BadgeScaleTarget;
            BadgeScaleVel = 0.0;
        }

        return moving;
    }
}

/// <summary>An active avatar flight from a person tile up to its recipient chip.</summary>
internal sealed class ShareSheetFlightAnim
{
    public ShareSheetPerson Person;
    public Point FromCenter;
    public Point ToCenter;
    public double FromSize;
    public double ToSize;
    public double Progress;
    public double Velocity;

    public ShareSheetFlightAnim(ShareSheetPerson person, Point fromCenter, double fromSize, Point toCenter, double toSize)
    {
        Person = person;
        FromCenter = fromCenter;
        FromSize = fromSize;
        ToCenter = toCenter;
        ToSize = toSize;
    }

    public Point CurrentCenter => new(
        (float)(FromCenter.X + (ToCenter.X - FromCenter.X) * Progress),
        (float)(FromCenter.Y + (ToCenter.Y - FromCenter.Y) * Progress));

    public float CurrentSize => (float)(FromSize + (ToSize - FromSize) * Progress);

    public bool Step(double dt)
    {
        return ArcSpecialParts.StepSpring(ref Progress, ref Velocity, 1.0, dt, ShareSheetTokens.FlightSpring);
    }
}

/// <summary>Per-chip entrance fade and removal reflow spring state.</summary>
internal sealed class ShareSheetChipAnim
{
    public double FillOpacity = 1.0;
    public double FillDelay;
    public double FillElapsed;
    public double FillDuration;
    public bool AvatarHiddenDuringFlight;

    public double ReflowX;
    public double ReflowVel;

    public void StartIntro(bool flies, bool fades)
    {
        AvatarHiddenDuringFlight = flies;
        if (fades)
        {
            FillOpacity = 0.0;
            FillDelay = flies ? ShareSheetTokens.ChipFillDelaySec : 0.0;
            FillElapsed = 0.0;
            FillDuration = ShareSheetTokens.ChipFillDurationSec;
        }
        else
        {
            FillOpacity = 1.0;
            FillDelay = 0.0;
            FillDuration = 0.0;
        }
    }

    public void KickReflow(double shiftX)
    {
        ReflowX += shiftX;
    }

    public bool Step(double dt)
    {
        bool moving = false;

        if (FillDuration > 0.0)
        {
            FillElapsed += dt;
            double t = FillElapsed - FillDelay;
            if (t <= 0.0)
            {
                FillOpacity = 0.0;
                moving = true;
            }
            else if (t >= FillDuration)
            {
                FillOpacity = 1.0;
                FillDuration = 0.0;
            }
            else
            {
                FillOpacity = ShareSheetTokens.EaseChipFill(t / FillDuration);
                moving = true;
            }
        }

        if (Math.Abs(ReflowX) > 0.05 || Math.Abs(ReflowVel) > 0.1)
        {
            if (ArcSpecialParts.StepSpring(ref ReflowX, ref ReflowVel, 0.0, dt, ShareSheetTokens.ReflowSpring))
            {
                moving = true;
            }
        }
        else
        {
            ReflowX = 0.0;
            ReflowVel = 0.0;
        }

        return moving;
    }
}

/// <summary>
/// Full deterministic spring &amp; tween motion engine for <see cref="ShareSheet"/>.
/// Runs with zero DOM rebuilds and respects <see cref="ArcMotionLevel"/> (Full / Reduced / Off).
/// </summary>
internal sealed class ShareSheetAnimator
{
    // Floating surface size & corner radius springs
    public double Width = 96.0;
    public double WidthVel;
    public double TargetWidth = 96.0;

    public double Height = ShareSheetTokens.TriggerHeight;
    public double HeightVel;
    public double TargetHeight = ShareSheetTokens.TriggerHeight;

    public double Radius = ShareSheetTokens.TriggerRadius;
    public double RadiusVel;
    public double TargetRadius = ShareSheetTokens.TriggerRadius;

    public SpringSpec SurfaceSpring = ShareSheetTokens.GrowSpring;
    public bool SurfaceMoving;
    public double TransitionElapsed;

    // Floating surface fill (OKLab mix Foreground <-> SurfaceRaised) & shadow elevation (0 = Resting, 1 = Floating)
    public Color FillCurrent;
    public Color FillStart;
    public Color FillTarget;
    public double FillElapsed;
    public double FillDuration;
    public bool HasFillInitialized;

    public double ShadowElevation;
    public double ShadowStart;
    public double ShadowTarget;
    public double ShadowElapsed;
    public double ShadowDuration;

    // Three persistent face channels
    public readonly ShareSheetFaceAnim ButtonFace = new();
    public readonly ShareSheetFaceAnim PanelFace = new();
    public readonly ShareSheetFaceAnim SentFace = new();

    // Access list accordion & chevron rotation
    public double AccessListHeight;
    public double AccessListHeightVel;
    public double AccessListTargetHeight;
    public double AccessListOpacity;
    public double AccessListOpacityStart;
    public double AccessListOpacityElapsed;
    public double AccessListOpacityDuration;
    public bool AccessListOpen;

    public double ChevronDegrees;
    public double ChevronVel;
    public double ChevronTargetDegrees;

    // Recipients row shake & hint fade
    public double ShakeX;
    public double ShakeVel;

    public double HintOpacity = 1.0;
    public double HintStart = 1.0;
    public double HintTarget = 1.0;
    public double HintElapsed;
    public double HintDuration;

    // Send count rolling digit
    public int RollCurrentCount;
    public int RollLeavingCount;
    public int RollDirection = 1;
    public double RollProgress = 1.0;
    public double RollVel;
    public bool RollActive;

    // Spinner angle (shared across pending channels & busy send)
    public double SpinnerAngleRad;
    public bool SpinnerActive;

    // Per-person picked ring & badge anims
    public readonly List<ShareSheetPersonAnim> PersonAnims = new();

    // Active avatar flights & per-chip intro/reflow anims
    public readonly Dictionary<string, ShareSheetFlightAnim> Flights = new(StringComparer.Ordinal);
    public readonly Dictionary<string, ShareSheetChipAnim> ChipAnims = new(StringComparer.Ordinal);

    // Bottom sheet slide & scrim
    public double SheetOffsetY;
    public double SheetOffsetVel;
    public double SheetOffsetTarget;
    public SpringSpec SheetSpring = ShareSheetTokens.GrowSpring;
    public bool SheetDismissing;

    public double SheetScrimOpacity;
    public double SheetScrimStart;
    public double SheetScrimTarget;
    public double SheetScrimElapsed;
    public double SheetScrimDuration;

    /// <summary>True while an active surface morph is underway and content should be clipped to the rounded surface.</summary>
    public bool IsMorphClipActive => SurfaceMoving && TransitionElapsed > 0.0001;

    public void EnsurePersonCount(int count)
    {
        while (PersonAnims.Count < count)
        {
            PersonAnims.Add(new ShareSheetPersonAnim());
        }
        if (PersonAnims.Count > count)
        {
            PersonAnims.RemoveRange(count, PersonAnims.Count - count);
        }
    }

    public void SyncSurfaceTarget(double width, double height, double radius, SpringSpec spring, ArcMotionLevel motion, bool jump)
    {
        TargetWidth = width;
        TargetHeight = height;
        TargetRadius = radius;
        SurfaceSpring = spring;

        if (jump || motion == ArcMotionLevel.Off)
        {
            Width = width;
            WidthVel = 0.0;
            Height = height;
            HeightVel = 0.0;
            Radius = radius;
            RadiusVel = 0.0;
            SurfaceMoving = false;
            return;
        }

        bool changed = Math.Abs(Width - width) > 0.05 || Math.Abs(Height - height) > 0.05 || Math.Abs(Radius - radius) > 0.05;
        if (changed)
        {
            SurfaceMoving = true;
        }
    }

    public void SyncSurfaceLook(Color fill, bool isPanelLook, ArcMotionLevel motion, bool jump)
    {
        double targetShadow = isPanelLook ? 1.0 : 0.0;

        if (jump || !HasFillInitialized || motion == ArcMotionLevel.Off)
        {
            FillCurrent = fill;
            FillStart = fill;
            FillTarget = fill;
            FillDuration = 0.0;
            FillElapsed = 0.0;
            HasFillInitialized = true;

            ShadowElevation = targetShadow;
            ShadowStart = targetShadow;
            ShadowTarget = targetShadow;
            ShadowDuration = 0.0;
            ShadowElapsed = 0.0;
            return;
        }

        if (FillTarget != fill)
        {
            FillStart = FillCurrent;
            FillTarget = fill;
            FillElapsed = 0.0;
            FillDuration = ShareSheetTokens.SurfaceFillSec;
        }

        if (Math.Abs(ShadowTarget - targetShadow) > 0.001)
        {
            ShadowStart = ShadowElevation;
            ShadowTarget = targetShadow;
            ShadowElapsed = 0.0;
            ShadowDuration = ShareSheetTokens.SurfaceFillSec;
        }
    }

    public void TransitionFace(ShareSheetFaceKind from, ShareSheetFaceKind to, ShareSheetFaceSwap swap, int direction, ArcMotionLevel motion)
    {
        if (from == to)
        {
            return;
        }
        TransitionElapsed = 0.0;

        FaceFor(from).Exit(swap, direction, motion);
        FaceFor(to).Enter(swap, direction, motion);

        // Make sure the third face stays hidden
        foreach (ShareSheetFaceKind k in new[] { ShareSheetFaceKind.Button, ShareSheetFaceKind.Panel, ShareSheetFaceKind.Sent })
        {
            if (k != from && k != to)
            {
                FaceFor(k).JumpRest(visible: false);
            }
        }
    }

    public ShareSheetFaceAnim FaceFor(ShareSheetFaceKind kind) => kind switch
    {
        ShareSheetFaceKind.Panel => PanelFace,
        ShareSheetFaceKind.Sent => SentFace,
        _ => ButtonFace,
    };

    public void SetAccessListOpen(bool open, double expandedHeight, ArcMotionLevel motion, bool animate)
    {
        AccessListOpen = open;
        AccessListTargetHeight = open ? Math.Max(0.0, expandedHeight) : 0.0;
        ChevronTargetDegrees = open ? 180.0 : 0.0;

        if (!animate || motion == ArcMotionLevel.Off)
        {
            AccessListHeight = AccessListTargetHeight;
            AccessListHeightVel = 0.0;
            AccessListOpacity = open ? 1.0 : 0.0;
            AccessListOpacityDuration = 0.0;
            ChevronDegrees = ChevronTargetDegrees;
            ChevronVel = 0.0;
            return;
        }

        AccessListOpacityStart = AccessListOpacity;
        AccessListOpacityElapsed = 0.0;
        AccessListOpacityDuration = ShareSheetTokens.InstantFadeSec;

        if (motion != ArcMotionLevel.Full)
        {
            AccessListHeight = AccessListTargetHeight;
            AccessListHeightVel = 0.0;
            ChevronDegrees = ChevronTargetDegrees;
            ChevronVel = 0.0;
        }
    }

    public void TriggerShake(ArcMotionLevel motion)
    {
        if (motion != ArcMotionLevel.Full)
        {
            ShakeX = 0.0;
            ShakeVel = 0.0;
            return;
        }
        ShakeVel = ShareSheetTokens.ShakeVelocity;
    }

    public void SetHintVisible(bool visible, ArcMotionLevel motion, bool animate)
    {
        double target = visible ? 1.0 : 0.0;
        HintTarget = target;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            HintOpacity = target;
            HintStart = target;
            HintDuration = 0.0;
            return;
        }
        HintStart = HintOpacity;
        HintElapsed = 0.0;
        HintDuration = visible ? ShareSheetTokens.HintShowSec : ShareSheetTokens.HintHideSec;
    }

    public void RollSendCount(int newCount, ArcMotionLevel motion, bool animate)
    {
        if (newCount == RollCurrentCount)
        {
            return;
        }
        int prev = RollCurrentCount;
        RollDirection = newCount >= prev ? 1 : -1;
        RollLeavingCount = prev;
        RollCurrentCount = newCount;

        if (!animate || prev <= 0 || newCount <= 0 || motion != ArcMotionLevel.Full)
        {
            RollProgress = 1.0;
            RollVel = 0.0;
            RollActive = false;
            return;
        }

        RollProgress = 0.0;
        RollVel = 0.0;
        RollActive = true;
    }

    public void StartFlight(ShareSheetPerson person, Point fromCenter, double fromSize, Point toCenter, double toSize)
    {
        Flights[person.Id] = new ShareSheetFlightAnim(person, fromCenter, fromSize, toCenter, toSize);
        if (ChipAnims.TryGetValue(person.Id, out var chipAnim))
        {
            chipAnim.AvatarHiddenDuringFlight = true;
        }
    }

    public void LandAllFlights()
    {
        Flights.Clear();
        foreach (var kvp in ChipAnims)
        {
            kvp.Value.AvatarHiddenDuringFlight = false;
        }
    }

    public void OpenSheet(double hiddenOffsetY, ArcMotionLevel motion)
    {
        SheetDismissing = false;
        SheetOffsetTarget = 0.0;
        SheetSpring = ShareSheetTokens.GrowSpring;
        SheetScrimTarget = 1.0;

        if (motion == ArcMotionLevel.Off)
        {
            SheetOffsetY = 0.0;
            SheetOffsetVel = 0.0;
            SheetScrimOpacity = 1.0;
            SheetScrimDuration = 0.0;
            return;
        }

        SheetOffsetY = motion == ArcMotionLevel.Full ? hiddenOffsetY : 0.0;
        SheetOffsetVel = 0.0;
        SheetScrimStart = SheetScrimOpacity;
        SheetScrimElapsed = 0.0;
        SheetScrimDuration = ShareSheetTokens.SheetScrimEnterSec;
    }

    public void CloseSheet(double hiddenOffsetY, double flingVelocity, ArcMotionLevel motion)
    {
        SheetDismissing = true;
        SheetOffsetTarget = hiddenOffsetY;
        SheetSpring = ShareSheetTokens.SheetLeaveSpring;
        SheetScrimTarget = 0.0;

        if (motion == ArcMotionLevel.Off)
        {
            SheetOffsetY = hiddenOffsetY;
            SheetOffsetVel = 0.0;
            SheetScrimOpacity = 0.0;
            SheetScrimDuration = 0.0;
            return;
        }

        SheetOffsetVel = Math.Max(0.0, flingVelocity);
        SheetScrimStart = SheetScrimOpacity;
        SheetScrimElapsed = 0.0;
        SheetScrimDuration = ShareSheetTokens.SheetScrimExitSec;
    }

    public void SettleSheetBack(double velocity, ArcMotionLevel motion)
    {
        SheetDismissing = false;
        SheetOffsetTarget = 0.0;
        SheetSpring = ShareSheetTokens.SheetSettleSpring;
        if (motion != ArcMotionLevel.Full)
        {
            SheetOffsetY = 0.0;
            SheetOffsetVel = 0.0;
            return;
        }
        SheetOffsetVel = velocity;
    }

    /// <summary>Rubber-band drag response matching official <c>ShareSheet.MoveSheetDrag</c>.</summary>
    public static double ApplySheetDragResistance(double rawOffset)
        => rawOffset >= 0.0 ? rawOffset : -Math.Min(4.0, 0.4 * Math.Sqrt(-rawOffset));

    public bool Step(double dt)
    {
        bool moving = false;
        TransitionElapsed += dt;

        // 1. Floating surface size & radius springs
        bool wMoving = ArcSpecialParts.StepSpring(ref Width, ref WidthVel, TargetWidth, dt, SurfaceSpring);
        bool hMoving = ArcSpecialParts.StepSpring(ref Height, ref HeightVel, TargetHeight, dt, SurfaceSpring);
        bool rMoving = ArcSpecialParts.StepSpring(ref Radius, ref RadiusVel, TargetRadius, dt, SurfaceSpring);
        SurfaceMoving = wMoving || hMoving || rMoving;
        if (SurfaceMoving)
        {
            moving = true;
        }

        // 2. Surface fill OKLab tween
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
                double e = ShareSheetTokens.EaseStandard(FillElapsed / FillDuration);
                FillCurrent = Oklch.MixOklab(FillStart, FillTarget, Math.Clamp(e, 0.0, 1.0));
                moving = true;
            }
        }

        // 3. Shadow elevation tween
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
                double e = ShareSheetTokens.EaseStandard(ShadowElapsed / ShadowDuration);
                ShadowElevation = ShadowStart + (ShadowTarget - ShadowStart) * e;
                moving = true;
            }
        }

        // 4. Three faces
        if (ButtonFace.Step(dt)) moving = true;
        if (PanelFace.Step(dt)) moving = true;
        if (SentFace.Step(dt)) moving = true;

        // 5. Access list height & opacity + chevron
        if (Math.Abs(AccessListHeight - AccessListTargetHeight) > 0.05 || Math.Abs(AccessListHeightVel) > 0.1)
        {
            if (ArcSpecialParts.StepSpring(ref AccessListHeight, ref AccessListHeightVel, AccessListTargetHeight, dt, ShareSheetTokens.AccessExpandSpring))
            {
                moving = true;
            }
        }
        else
        {
            AccessListHeight = AccessListTargetHeight;
            AccessListHeightVel = 0.0;
        }

        if (AccessListOpacityDuration > 0.0)
        {
            AccessListOpacityElapsed += dt;
            double target = AccessListOpen ? 1.0 : 0.0;
            if (AccessListOpacityElapsed >= AccessListOpacityDuration)
            {
                AccessListOpacity = target;
                AccessListOpacityDuration = 0.0;
            }
            else
            {
                double e = ShareSheetTokens.EaseStandard(AccessListOpacityElapsed / AccessListOpacityDuration);
                AccessListOpacity = AccessListOpacityStart + (target - AccessListOpacityStart) * e;
                moving = true;
            }
        }

        if (Math.Abs(ChevronDegrees - ChevronTargetDegrees) > 0.05 || Math.Abs(ChevronVel) > 0.1)
        {
            if (ArcSpecialParts.StepSpring(ref ChevronDegrees, ref ChevronVel, ChevronTargetDegrees, dt, ShareSheetTokens.ChevronSpring))
            {
                moving = true;
            }
        }
        else
        {
            ChevronDegrees = ChevronTargetDegrees;
            ChevronVel = 0.0;
        }

        // 6. Recipients shake spring
        if (Math.Abs(ShakeX) > 0.02 || Math.Abs(ShakeVel) > 0.08)
        {
            if (ArcSpecialParts.StepSpring(ref ShakeX, ref ShakeVel, 0.0, dt, ShareSheetTokens.ShakeSpring))
            {
                moving = true;
            }
        }
        else
        {
            ShakeX = 0.0;
            ShakeVel = 0.0;
        }

        // 7. Recipients hint fade
        if (HintDuration > 0.0)
        {
            HintElapsed += dt;
            if (HintElapsed >= HintDuration)
            {
                HintOpacity = HintTarget;
                HintDuration = 0.0;
            }
            else
            {
                double e = ShareSheetTokens.EaseStandard(HintElapsed / HintDuration);
                HintOpacity = HintStart + (HintTarget - HintStart) * e;
                moving = true;
            }
        }

        // 8. Send count digit roll
        if (RollActive)
        {
            if (ArcSpecialParts.StepSpring(ref RollProgress, ref RollVel, 1.0, dt, ShareSheetTokens.RollSpring))
            {
                moving = true;
            }
            else
            {
                RollProgress = 1.0;
                RollVel = 0.0;
                RollActive = false;
            }
        }

        // 9. Per-person picked ring & check badge
        for (int i = 0; i < PersonAnims.Count; i++)
        {
            if (PersonAnims[i].Step(dt))
            {
                moving = true;
            }
        }

        // 10. Active avatar flights
        if (Flights.Count > 0)
        {
            List<string>? landed = null;
            foreach (var kvp in Flights)
            {
                if (kvp.Value.Step(dt))
                {
                    moving = true;
                }
                else
                {
                    landed ??= new List<string>(2);
                    landed.Add(kvp.Key);
                }
            }
            if (landed is not null)
            {
                for (int i = 0; i < landed.Count; i++)
                {
                    string id = landed[i];
                    Flights.Remove(id);
                    if (ChipAnims.TryGetValue(id, out var chipAnim))
                    {
                        chipAnim.AvatarHiddenDuringFlight = false;
                    }
                }
            }
        }

        // 11. Per-chip fill & reflow
        foreach (var kvp in ChipAnims)
        {
            if (kvp.Value.Step(dt))
            {
                moving = true;
            }
        }

        // 12. Bottom sheet slide & scrim
        if (Math.Abs(SheetOffsetY - SheetOffsetTarget) > 0.05 || Math.Abs(SheetOffsetVel) > 0.1)
        {
            if (ArcSpecialParts.StepSpring(ref SheetOffsetY, ref SheetOffsetVel, SheetOffsetTarget, dt, SheetSpring))
            {
                moving = true;
            }
        }
        else
        {
            SheetOffsetY = SheetOffsetTarget;
            SheetOffsetVel = 0.0;
        }

        if (SheetScrimDuration > 0.0)
        {
            SheetScrimElapsed += dt;
            if (SheetScrimElapsed >= SheetScrimDuration)
            {
                SheetScrimOpacity = SheetScrimTarget;
                SheetScrimDuration = 0.0;
            }
            else
            {
                double e = ShareSheetTokens.EaseStandard(SheetScrimElapsed / SheetScrimDuration);
                SheetScrimOpacity = SheetScrimStart + (SheetScrimTarget - SheetScrimStart) * e;
                moving = true;
            }
        }

        // 13. Continuous spinner rotation
        if (SpinnerActive)
        {
            SpinnerAngleRad = (SpinnerAngleRad + dt * Math.PI * 2.5) % (Math.PI * 2.0);
            moving = true;
        }

        return moving;
    }
}
