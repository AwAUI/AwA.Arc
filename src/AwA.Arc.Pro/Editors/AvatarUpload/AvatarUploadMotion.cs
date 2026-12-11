using System;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Pro;

/// <summary>
/// Pure framing, clamping, rubber-band overdrag, and source-crop math for <see cref="AvatarUpload"/>,
/// matching official <c>TKCode.Arc/Editors/AvatarUpload/AvatarUploadCropper.cs</c> 1:1.
/// </summary>
internal sealed class AvatarCropViewport
{
    public double StageSize { get; private set; } = AvatarUploadTokens.CropSize;
    public double Inset { get; private set; } = AvatarUploadTokens.CropInset;
    public double ImageWidth { get; private set; } = 512.0;
    public double ImageHeight { get; private set; } = 512.0;
    public double MaxZoom { get; set; } = AvatarUploadTokens.DefaultMaxZoom;

    /// <summary>Zoom relative to covering zoom (1.0 .. <see cref="MaxZoom"/>).</summary>
    public double RelativeZoom { get; private set; } = AvatarUploadTokens.DefaultPresetZoom;

    /// <summary>Clamped screen-space pan offset from centered image (pixels).</summary>
    public double OffsetX { get; private set; }

    /// <summary>Clamped screen-space pan offset from centered image (pixels).</summary>
    public double OffsetY { get; private set; }

    /// <summary>Active rubber-band overdrag stretch beyond bounds (pixels; 0 at rest).</summary>
    public double StretchX { get; internal set; }

    /// <summary>Active rubber-band overdrag stretch beyond bounds (pixels; 0 at rest).</summary>
    public double StretchY { get; internal set; }

    // Unclamped virtual drag coordinates while pointer is down
    private bool _hasRawDrag;
    private double _rawDragX;
    private double _rawDragY;

    /// <summary>Diameter of the circular crop aperture in stage pixels (216 px for 256 px stage with 20 px inset).</summary>
    public double CircleDiameter => Math.Max(1.0, StageSize - 2.0 * Inset);

    /// <summary>Center X/Y of the crop circle in stage coordinates.</summary>
    public double CircleCenter => StageSize * 0.5;

    /// <summary>Scale (stage pixels per image pixel) at which the picture just covers the circle.</summary>
    public double CoverZoom
    {
        get
        {
            double minSide = Math.Max(1.0, Math.Min(ImageWidth, ImageHeight));
            return CircleDiameter / minSide;
        }
    }

    /// <summary>Effective scale in stage pixels per image pixel.</summary>
    public double Scale => CoverZoom * Math.Clamp(RelativeZoom, 1.0, Math.Max(1.0, MaxZoom));

    /// <summary>Maximum allowed screen-space horizontal pan before hitting the image edge.</summary>
    public double MaxPanX => Math.Max(0.0, (ImageWidth * Scale - CircleDiameter) * 0.5);

    /// <summary>Maximum allowed screen-space vertical pan before hitting the image edge.</summary>
    public double MaxPanY => Math.Max(0.0, (ImageHeight * Scale - CircleDiameter) * 0.5);

    /// <summary>Configures stage and source dimensions and resets framing.</summary>
    public void Configure(double stageSize, double inset, double imageWidth, double imageHeight, double initialRelativeZoom)
    {
        StageSize = Math.Max(32.0, stageSize);
        Inset = Math.Clamp(inset, 0.0, StageSize * 0.45);
        ImageWidth = Math.Max(1.0, imageWidth);
        ImageHeight = Math.Max(1.0, imageHeight);
        Reset(initialRelativeZoom);
    }

    /// <summary>Updates stage dimensions without losing relative framing.</summary>
    public void ResizeStage(double stageSize, double inset)
    {
        StageSize = Math.Max(32.0, stageSize);
        Inset = Math.Clamp(inset, 0.0, StageSize * 0.45);
        Clamp();
    }

    /// <summary>Centers the picture at <paramref name="relativeZoom"/> and clears any stretch.</summary>
    public void Reset(double relativeZoom = 1.0)
    {
        RelativeZoom = Math.Clamp(relativeZoom, 1.0, Math.Max(1.0, MaxZoom));
        OffsetX = 0.0;
        OffsetY = 0.0;
        StretchX = 0.0;
        StretchY = 0.0;
        _hasRawDrag = false;
        Clamp();
    }

    /// <summary>Restores previously committed zoom and pan coordinates.</summary>
    public void Restore(double relativeZoom, double offsetX, double offsetY)
    {
        RelativeZoom = Math.Clamp(relativeZoom, 1.0, Math.Max(1.0, MaxZoom));
        OffsetX = offsetX;
        OffsetY = offsetY;
        StretchX = 0.0;
        StretchY = 0.0;
        _hasRawDrag = false;
        Clamp();
    }

    /// <summary>Clamps <see cref="OffsetX"/> and <see cref="OffsetY"/> so the picture always covers the circle.</summary>
    public void Clamp()
    {
        double maxX = MaxPanX;
        double maxY = MaxPanY;
        OffsetX = Math.Clamp(OffsetX, -maxX, maxX);
        OffsetY = Math.Clamp(OffsetY, -maxY, maxY);
    }

    /// <summary>
    /// Starts a pointer drag: if a snap-back stretch is still active, inverts <see cref="RubberBand"/>
    /// so catching the image mid-return feels completely seamless with zero jump.
    /// </summary>
    public void BeginDrag()
    {
        double d = CircleDiameter;
        double invX = Math.Abs(StretchX) > 1e-4 ? RubberBand.Invert(StretchX, d) : 0.0;
        double invY = Math.Abs(StretchY) > 1e-4 ? RubberBand.Invert(StretchY, d) : 0.0;
        _rawDragX = OffsetX + invX;
        _rawDragY = OffsetY + invY;
        _hasRawDrag = true;
    }

    /// <summary>
    /// Applies a pointer screen delta: tracks 1:1 inside bounds and applies iOS/Arc
    /// <see cref="RubberBand.Apply"/> resistance against the circle diameter past any edge.
    /// </summary>
    public void DragBy(double dx, double dy)
    {
        if (!_hasRawDrag)
        {
            BeginDrag();
        }
        _rawDragX += dx;
        _rawDragY += dy;

        double maxX = MaxPanX;
        double maxY = MaxPanY;
        OffsetX = Math.Clamp(_rawDragX, -maxX, maxX);
        OffsetY = Math.Clamp(_rawDragY, -maxY, maxY);

        double overX = _rawDragX - OffsetX;
        double overY = _rawDragY - OffsetY;
        double d = CircleDiameter;
        StretchX = Math.Abs(overX) > 1e-6 ? RubberBand.Apply(overX, d) : 0.0;
        StretchY = Math.Abs(overY) > 1e-6 ? RubberBand.Apply(overY, d) : 0.0;
    }

    /// <summary>Ends the active pointer drag; caller animates <see cref="StretchX"/>/<see cref="StretchY"/> back to 0.</summary>
    public void EndDrag()
    {
        _hasRawDrag = false;
    }

    /// <summary>Moves the picture by a discrete screen delta (keyboard arrows) and settles any stretch.</summary>
    public void PanBy(double dx, double dy)
    {
        _hasRawDrag = false;
        StretchX = 0.0;
        StretchY = 0.0;
        OffsetX += dx;
        OffsetY += dy;
        Clamp();
    }

    /// <summary>
    /// Zooms to <paramref name="relativeZoom"/> around optional stage-space <paramref name="anchor"/>
    /// (defaults to the circle center) while keeping the image covering the circle.
    /// </summary>
    public void ZoomTo(double relativeZoom, Point? anchor = null)
    {
        double clampedZoom = Math.Clamp(relativeZoom, 1.0, Math.Max(1.0, MaxZoom));
        double oldScale = Scale;
        RelativeZoom = clampedZoom;
        double newScale = Scale;

        if (oldScale > 1e-6 && Math.Abs(newScale - oldScale) > 1e-9)
        {
            double cx = CircleCenter;
            double cy = CircleCenter;
            double ax = anchor.HasValue ? anchor.Value.X : cx;
            double ay = anchor.HasValue ? anchor.Value.Y : cy;

            // Keep the world point under the anchor fixed on screen
            double worldFromCenterX = (ax - (cx + OffsetX)) / oldScale;
            double worldFromCenterY = (ay - (cy + OffsetY)) / oldScale;
            OffsetX = ax - cx - worldFromCenterX * newScale;
            OffsetY = ay - cy - worldFromCenterY * newScale;
        }

        _hasRawDrag = false;
        StretchX = 0.0;
        StretchY = 0.0;
        Clamp();
    }

    /// <summary>
    /// Computes the destination rectangle of the full source image in stage coordinates
    /// (including active rubber-band stretch).
    /// </summary>
    public Rect ComputeImageDestRect()
    {
        double scale = Scale;
        double w = ImageWidth * scale;
        double h = ImageHeight * scale;
        double cx = CircleCenter + OffsetX + StretchX;
        double cy = CircleCenter + OffsetY + StretchY;
        return new Rect((float)(cx - w * 0.5), (float)(cy - h * 0.5), (float)w, (float)h);
    }

    /// <summary>
    /// Computes the exact square of the source image (in source pixels) currently framed inside the circle,
    /// matching <c>TKCode.Arc.AvatarUploadCropper.CropRect()</c>.
    /// </summary>
    public Rect ComputeCropRect()
    {
        double scale = Scale;
        if (scale <= 1e-6)
        {
            return new Rect(0, 0, (float)ImageWidth, (float)ImageHeight);
        }

        double d = CircleDiameter;
        double worldSide = Math.Min(d / scale, Math.Min(ImageWidth, ImageHeight));
        int side = Math.Max(1, (int)Math.Round(worldSide));

        // Circle center relative to image top-left in source pixels:
        // Image center is at stage (CircleCenter + OffsetX, CircleCenter + OffsetY).
        // Therefore stage CircleCenter maps to image coordinate (ImageWidth/2 - OffsetX/scale, ImageHeight/2 - OffsetY/scale).
        double worldCenterX = ImageWidth * 0.5 - OffsetX / scale;
        double worldCenterY = ImageHeight * 0.5 - OffsetY / scale;
        int x = (int)Math.Round(worldCenterX - worldSide * 0.5);
        int y = (int)Math.Round(worldCenterY - worldSide * 0.5);

        x = Math.Clamp(x, 0, Math.Max(0, (int)Math.Round(ImageWidth) - side));
        y = Math.Clamp(y, 0, Math.Max(0, (int)Math.Round(ImageHeight) - side));
        return new Rect(x, y, side, side);
    }
}

/// <summary>
/// Zero-allocation, zero-DOM-rebuild motion driver for <see cref="AvatarUpload"/>.
/// Animates rubber-band snap-back springs, zoom step spring, hover camera scrim, drag rule-of-thirds grid,
/// upload photo 90% inset, radial progress ring sweep, and completion settle pulse ring.
/// Stops immediately once every channel settles so zero idle timers ever run.
/// </summary>
internal sealed class AvatarUploadAnimator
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

        public void AnimateTo(double target, SpringSpec spec)
        {
            Target = target;
            Spec = spec;
            Active = Math.Abs(Target - Value) > 0.0005 || Math.Abs(Velocity) > 0.0005;
            if (!Active)
            {
                Value = target;
                Velocity = 0.0;
            }
        }

        public bool Step(double dt, double restDelta = 0.001, double restVelocity = 0.005)
        {
            if (!Active)
            {
                return false;
            }

            double x0 = Value - Target;
            var (dx, v) = SpringSolver.Evaluate(in Spec, x0, Velocity, dt);
            Value = Target + dx;
            Velocity = v;

            if (Math.Abs(dx) < restDelta && Math.Abs(v) < restVelocity)
            {
                Value = Target;
                Velocity = 0.0;
                Active = false;
                return false;
            }
            return true;
        }
    }

    private sealed class LinearTween
    {
        public double Value;
        public double Target;
        public double Duration;
        public bool Active;

        public LinearTween(double initial)
        {
            Value = initial;
            Target = initial;
        }

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Active = false;
        }

        public void AnimateTo(double target, double durationSeconds)
        {
            Target = target;
            Duration = durationSeconds;
            if (durationSeconds <= 0.001 || Math.Abs(Target - Value) <= 0.0005)
            {
                Value = Target;
                Active = false;
                return;
            }
            Active = true;
        }

        public bool Step(double dt)
        {
            if (!Active)
            {
                return false;
            }
            double maxStep = dt / Math.Max(0.001, Duration);
            double diff = Target - Value;
            if (Math.Abs(diff) <= maxStep)
            {
                Value = Target;
                Active = false;
                return false;
            }
            Value += Math.CopySign(maxStep, diff);
            return true;
        }
    }

    private readonly SpringChannel _stretchX = new(0.0, AvatarUploadTokens.SnapSpring);
    private readonly SpringChannel _stretchY = new(0.0, AvatarUploadTokens.SnapSpring);
    private readonly SpringChannel _zoom = new(AvatarUploadTokens.DefaultPresetZoom, AvatarUploadTokens.SnapSpring);
    private readonly SpringChannel _progress = new(0.0, AvatarUploadTokens.ProgressSpring);
    private readonly SpringChannel _insetScale = new(1.0, AvatarUploadTokens.ProgressSpring);
    private readonly LinearTween _hoverScrim = new(0.0);
    private readonly LinearTween _dragGrid = new(0.0);
    private readonly LinearTween _settlePulse = new(0.0);

    public double StretchX => _stretchX.Value;
    public double StretchY => _stretchY.Value;
    public bool StretchActive => _stretchX.Active || _stretchY.Active;

    public double ZoomValue => _zoom.Value;
    public double ZoomTarget => _zoom.Target;
    public bool ZoomActive => _zoom.Active;

    public double VisualProgress => Math.Clamp(_progress.Value, 0.0, 1.0);
    public double TargetProgress => Math.Clamp(_progress.Target, 0.0, 1.0);
    public bool ProgressActive => _progress.Active;

    public double InsetScale => Math.Clamp(_insetScale.Value, 0.85, 1.02);
    public bool InsetActive => _insetScale.Active;

    public double HoverScrim => Math.Clamp(_hoverScrim.Value, 0.0, 1.0);
    public bool HoverScrimActive => _hoverScrim.Active;

    public double DragGridAlpha => Math.Clamp(_dragGrid.Value, 0.0, 1.0);
    public bool DragGridActive => _dragGrid.Active;

    public double SettlePulse => Math.Clamp(_settlePulse.Value, 0.0, 1.0);
    public bool SettlePulseActive => _settlePulse.Active;

    /// <summary>True only while at least one stage or cropper channel is animating.</summary>
    public bool IsActive =>
        StretchActive ||
        ZoomActive ||
        ProgressActive ||
        InsetActive ||
        HoverScrimActive ||
        DragGridActive ||
        SettlePulseActive;

    /// <summary>True when any channel affecting the circular avatar stage is animating.</summary>
    public bool StageNeedsRepaint =>
        ProgressActive || InsetActive || HoverScrimActive || SettlePulseActive;

    /// <summary>True when any channel affecting the 256px cropper canvas is animating.</summary>
    public bool CropperNeedsRepaint =>
        StretchActive || ZoomActive || DragGridActive;

    public void StopStretch(double x = 0.0, double y = 0.0)
    {
        _stretchX.Jump(x);
        _stretchY.Jump(y);
    }

    public void AnimateStretchToZero(double startX, double startY, ArcMotionLevel motion)
    {
        if (Math.Abs(startX) < 0.05 && Math.Abs(startY) < 0.05)
        {
            _stretchX.Jump(0.0);
            _stretchY.Jump(0.0);
            return;
        }
        if (motion == ArcMotionLevel.Off)
        {
            _stretchX.Jump(0.0);
            _stretchY.Jump(0.0);
            return;
        }
        // Under Reduced motion use critically damped smooth return without spring overshoot bounce
        var spec = motion == ArcMotionLevel.Reduced ? ArcMotionPresets.Quick : AvatarUploadTokens.SnapSpring;
        _stretchX.Jump(startX);
        _stretchY.Jump(startY);
        _stretchX.AnimateTo(0.0, spec);
        _stretchY.AnimateTo(0.0, spec);
    }

    public void JumpZoom(double zoom)
    {
        _zoom.Jump(zoom);
    }

    public void AnimateZoomTo(double currentZoom, double targetZoom, ArcMotionLevel motion)
    {
        if (motion != ArcMotionLevel.Full)
        {
            _zoom.Jump(targetZoom);
            return;
        }
        if (!_zoom.Active)
        {
            _zoom.Jump(currentZoom);
        }
        _zoom.AnimateTo(targetZoom, AvatarUploadTokens.SnapSpring);
    }

    public void JumpProgress(double progress)
    {
        _progress.Jump(Math.Clamp(progress, 0.0, 1.0));
    }

    public void AnimateProgressTo(double targetProgress, ArcMotionLevel motion)
    {
        double clamped = Math.Clamp(targetProgress, 0.0, 1.0);
        if (motion == ArcMotionLevel.Off)
        {
            _progress.Jump(clamped);
            return;
        }
        var spec = motion == ArcMotionLevel.Reduced ? ArcMotionPresets.Quick : AvatarUploadTokens.ProgressSpring;
        _progress.AnimateTo(clamped, spec);
    }

    public void SetInsetActive(bool insetActive, ArcMotionLevel motion)
    {
        double target = insetActive ? AvatarUploadTokens.UploadInsetScale : 1.0;
        if (motion == ArcMotionLevel.Off)
        {
            _insetScale.Jump(target);
            return;
        }
        var spec = motion == ArcMotionLevel.Reduced ? ArcMotionPresets.Quick : AvatarUploadTokens.ProgressSpring;
        _insetScale.AnimateTo(target, spec);
    }

    public void SetHoverScrim(double target, ArcMotionLevel motion)
    {
        double clamped = Math.Clamp(target, 0.0, 1.0);
        if (motion == ArcMotionLevel.Off)
        {
            _hoverScrim.Jump(clamped);
            return;
        }
        double duration = motion == ArcMotionLevel.Reduced
            ? AvatarUploadTokens.ScrimReducedSeconds
            : AvatarUploadTokens.ScrimFadeSeconds;
        _hoverScrim.AnimateTo(clamped, duration);
    }

    public void SetDragGrid(bool visible, ArcMotionLevel motion)
    {
        double target = visible ? 1.0 : 0.0;
        if (motion == ArcMotionLevel.Off)
        {
            _dragGrid.Jump(target);
            return;
        }
        _dragGrid.AnimateTo(target, AvatarUploadTokens.GridFadeSeconds);
    }

    public void TriggerSettlePulse(ArcMotionLevel motion)
    {
        if (motion != ArcMotionLevel.Full)
        {
            _settlePulse.Jump(0.0);
            return;
        }
        _settlePulse.Jump(0.001);
        _settlePulse.AnimateTo(1.0, AvatarUploadTokens.SettlePulseDurationSeconds);
    }

    public void ClearSettlePulse()
    {
        _settlePulse.Jump(0.0);
    }

    /// <summary>Steps all active channels by <paramref name="dtSeconds"/>. Returns whether any channel remains active.</summary>
    public bool Step(double dtSeconds, out bool stageDirty, out bool cropDirty, out bool zoomChanged)
    {
        double dt = Math.Clamp(dtSeconds, 0.001, 0.05);

        bool stretchWasActive = StretchActive;
        if (_stretchX.Active) _stretchX.Step(dt, restDelta: 0.08, restVelocity: 0.25);
        if (_stretchY.Active) _stretchY.Step(dt, restDelta: 0.08, restVelocity: 0.25);

        bool zoomWasActive = _zoom.Active;
        if (_zoom.Active) _zoom.Step(dt, restDelta: 0.001, restVelocity: 0.005);
        zoomChanged = zoomWasActive;

        bool progressWasActive = _progress.Active;
        if (_progress.Active) _progress.Step(dt, restDelta: 0.001, restVelocity: 0.005);

        bool insetWasActive = _insetScale.Active;
        if (_insetScale.Active) _insetScale.Step(dt, restDelta: 0.0005, restVelocity: 0.002);

        bool scrimWasActive = _hoverScrim.Active;
        if (_hoverScrim.Active) _hoverScrim.Step(dt);

        bool gridWasActive = _dragGrid.Active;
        if (_dragGrid.Active) _dragGrid.Step(dt);

        bool pulseWasActive = _settlePulse.Active;
        if (_settlePulse.Active)
        {
            if (!_settlePulse.Step(dt))
            {
                // Pulse finished expanding -> reset cleanly to 0
                _settlePulse.Jump(0.0);
            }
        }

        stageDirty = progressWasActive || insetWasActive || scrimWasActive || pulseWasActive;
        cropDirty = stretchWasActive || zoomWasActive || gridWasActive;
        return IsActive;
    }

    public void ResetAll(double zoom)
    {
        _stretchX.Jump(0.0);
        _stretchY.Jump(0.0);
        _zoom.Jump(zoom);
        _progress.Jump(0.0);
        _insetScale.Jump(1.0);
        _hoverScrim.Jump(0.0);
        _dragGrid.Jump(0.0);
        _settlePulse.Jump(0.0);
    }
}
