using System;

namespace AwA.Arc.Special;

/// <summary>Lifecycle phase of a sticker on a <see cref="StickerPeel"/> surface.</summary>
public enum StickerPeelPhase
{
    Rest,
    Peeling,
    Carried,
    Settling,
}

/// <summary>
/// The physical pose of one sticker: corner fold, offset from home centre, carry lift, and drop shadow strength.
/// All springs are critically damped so the paper trails the pointer smoothly and settles without overshoot.
/// Matches official <c>TKCode.Arc.StickerPeelMotion</c> 1:1.
/// </summary>
internal sealed class StickerPeelMotion
{
    /// <summary>How far a hovering mouse lifts a corner, as a pull in px.</summary>
    public const double HoverPull = 10.0;

    /// <summary>A carried sticker rises by this share of its size (3%).</summary>
    public const double CarryRise = 0.03;

    public const double ShadowFadeOutSeconds = 0.2;
    public const double ShadowFadeInSeconds = 0.12;

    private const double PeelOmega = 26.0;
    private const double HoverOmega = 30.0;
    private const double RelaxOmega = 20.0;
    private const double BodyOmega = 30.0;
    private const double LiftOmega = 22.0;
    private const double RubberDimension = 90.0;
    private const double RubberStiffness = 0.55;

    private readonly StickerVec2[] _outline = new StickerVec2[StickerPeelGeometry.MaxOutlinePoints];
    private readonly StickerVec2[] _scratch = new StickerVec2[StickerPeelGeometry.MaxOutlinePoints + 4];
    private readonly StickerVec2[] _bigOutline = new StickerVec2[4];
    private readonly StickerVec2[] _flap = new StickerVec2[StickerPeelGeometry.MaxOutlinePoints + 4];
    private readonly StickerVec2[] _stuck = new StickerVec2[8];
    private int _outlineCount;
    private int _flapCount;
    private int _stuckCount;

    private double _foldVx, _foldVy;
    private double _offsetVx, _offsetVy;
    private double _liftV;
    private StickerVec2 _grab;
    private StickerVec2 _pickupOffset;
    private StickerVec2 _pressLocal;
    private StickerVec2 _lastRel;
    private double _speed;
    private bool _hovering;
    private bool _hasPending;
    private StickerVec2 _pendingAnchor;
    private bool _dropped;
    private bool _hasAnchor;

    public double Width { get; private set; }
    public double Height { get; private set; }
    public StickerPeelShape Shape { get; private set; }
    public double RoundedRadius { get; private set; } = 14.0;

    /// <summary>The sticker's own angle in radians.</summary>
    public double Rotation { get; set; }

    /// <summary>False under reduced motion: no peel, no hover lift, the sticker follows the pointer 1:1.</summary>
    public bool CanMove { get; set; } = true;

    public StickerPeelPhase Phase { get; private set; }

    /// <summary>The corner (or rim point) the sticker peels from, in sticker coordinates.</summary>
    public StickerVec2 Anchor { get; private set; }

    /// <summary>Unit vector from the anchor into the sticker.</summary>
    public StickerVec2 Inward { get; private set; }

    /// <summary>How far the sticker reaches from the anchor along <see cref="Inward"/>.</summary>
    public double Extent { get; private set; }

    /// <summary>The displayed pull: the anchor lands at <c>Anchor + Fold</c> once mirrored.</summary>
    public StickerVec2 Fold { get; private set; }

    public StickerVec2 FoldTarget { get; private set; }

    /// <summary>Offset of the sticker from its stuck centre, in surface px.</summary>
    public StickerVec2 Offset { get; private set; }

    public StickerVec2 OffsetTarget { get; private set; }

    /// <summary>Allowed offsets: a carried sticker is clamped (or rubber-banded) inside these.</summary>
    public StickerVec2 MinOffset { get; set; } = new(double.NegativeInfinity, double.NegativeInfinity);

    public StickerVec2 MaxOffset { get; set; } = new(double.PositiveInfinity, double.PositiveInfinity);

    /// <summary>0 stuck down, 1 carried (the sticker is scaled by <c>1 + CarryRise * Lift</c>).</summary>
    public double Lift { get; private set; }

    public double LiftTarget { get; private set; }

    /// <summary>0 to 1 strength of the drop shadow.</summary>
    public double Shadow { get; private set; }

    public double ShadowTarget { get; private set; }

    /// <summary>Whether the paper is folded back at all.</summary>
    public bool HasFold { get; private set; }

    /// <summary>A point on the fold line (perpendicular bisector of anchor and mirrored anchor).</summary>
    public StickerVec2 FoldOrigin { get; private set; }

    /// <summary>Unit normal of the fold line, pointing from the anchor to the stuck side.</summary>
    public StickerVec2 FoldNormal { get; private set; }

    /// <summary>Unit vector along the fold line.</summary>
    public StickerVec2 FoldTangent { get; private set; }

    /// <summary>The flap (the pulled part mirrored across the fold) in canonical fold coordinates.</summary>
    public ReadOnlySpan<StickerVec2> FlapPoints => _flap.AsSpan(0, _flapCount);

    /// <summary>The padded half-plane clip on the stuck side in sticker coordinates.</summary>
    public ReadOnlySpan<StickerVec2> StuckPoints => _stuck.AsSpan(0, _stuckCount);

    /// <summary>Clockwise die-cut outline in sticker coordinates.</summary>
    public ReadOnlySpan<StickerVec2> Outline => _outline.AsSpan(0, _outlineCount);

    public bool IsCarried => Phase == StickerPeelPhase.Carried;

    public event Action<bool>? Settled;
    public event Action? PeeledOff;

    public void Configure(double width, double height, StickerPeelShape shape, double roundedRadius)
    {
        Width = Math.Max(1.0, width);
        Height = Math.Max(1.0, height);
        Shape = shape;
        RoundedRadius = roundedRadius;
        double r = StickerPeelGeometry.CornerRadius(shape, Width, Height, roundedRadius);
        _outlineCount = StickerPeelGeometry.BuildOutline(_outline, 0.0, 0.0, Width, Height, r);
        const double pad = 12.0;
        _bigOutline[0] = new StickerVec2(-pad, -pad);
        _bigOutline[1] = new StickerVec2(Width + pad, -pad);
        _bigOutline[2] = new StickerVec2(Width + pad, Height + pad);
        _bigOutline[3] = new StickerVec2(-pad, Height + pad);
        if (_hasAnchor)
        {
            SetAnchor(Anchor);
        }
        UpdateGeometry();
    }

    public StickerVec2 ToLocal(StickerVec2 rel)
    {
        var v = StickerPeelGeometry.Rotate(rel, -Rotation);
        return new StickerVec2(v.X + Width / 2.0, v.Y + Height / 2.0);
    }

    public void Hover(StickerVec2 rel)
    {
        if (!CanMove || Phase != StickerPeelPhase.Rest)
        {
            return;
        }
        _hovering = true;
        StickerPeelGeometry.Anchor(Shape, Width, Height, RoundedRadius, ToLocal(rel), true, out var anchor, out _);
        if (!_hasAnchor)
        {
            SetAnchor(anchor);
        }
        if (Distance(anchor, Anchor) > 0.5)
        {
            _hasPending = true;
            _pendingAnchor = anchor;
            FoldTarget = default;
        }
        else
        {
            _hasPending = false;
            FoldTarget = Inward * HoverPull;
        }
    }

    public void Unhover()
    {
        _hovering = false;
        _hasPending = false;
        if (Phase == StickerPeelPhase.Rest)
        {
            FoldTarget = default;
        }
    }

    public void Grab(StickerVec2 rel)
    {
        _lastRel = rel;
        _speed = 0.0;
        _hovering = false;
        _hasPending = false;
        if (!CanMove || Phase == StickerPeelPhase.Settling || Phase == StickerPeelPhase.Carried)
        {
            Carry(rel);
            return;
        }
        _pressLocal = ToLocal(rel);
        StickerPeelGeometry.Anchor(Shape, Width, Height, RoundedRadius, _pressLocal, false, out var anchor, out _);
        if (!_hasAnchor || Distance(anchor, Anchor) > 0.5)
        {
            Fold = default;
            _foldVx = _foldVy = 0.0;
        }
        SetAnchor(anchor);
        Phase = StickerPeelPhase.Peeling;
        FoldTarget = default;
        ShadowTarget = 0.0;
        UpdateGeometry();
    }

    public void Drag(StickerVec2 rel, double dt)
    {
        double moved = (rel - _lastRel).Length;
        _speed = _speed * 0.6 + 0.4 * (dt > 1e-4 ? moved / dt : 0.0);
        _lastRel = rel;
        if (Phase == StickerPeelPhase.Peeling)
        {
            var local = ToLocal(rel);
            var pull = new StickerVec2(local.X - _pressLocal.X, local.Y - _pressLocal.Y);
            FoldTarget = StickerPeelGeometry.Constrain(Inward, pull);
            double along = FoldTarget.Length;
            double away = pull.Length;
            if (along >= Extent * 0.98 || away >= Extent * 1.2 || (_speed > 800.0 && away >= Extent * 0.4))
            {
                PeelOff(rel);
            }
        }
        else if (Phase == StickerPeelPhase.Carried)
        {
            OffsetTarget = Rubber(rel + _grab);
        }
    }

    public void Release()
    {
        if (Phase == StickerPeelPhase.Peeling)
        {
            Phase = StickerPeelPhase.Settling;
            _dropped = false;
            FoldTarget = default;
        }
        else if (Phase == StickerPeelPhase.Carried)
        {
            Land(Clamp(OffsetTarget), true);
        }
    }

    public void PickUp()
    {
        _hovering = false;
        _hasPending = false;
        _pickupOffset = Offset;
        Phase = StickerPeelPhase.Carried;
        OffsetTarget = Offset;
        FoldTarget = default;
        LiftTarget = 1.0;
        ShadowTarget = 1.0;
    }

    public void MoveBy(StickerVec2 delta)
    {
        if (Phase == StickerPeelPhase.Carried)
        {
            OffsetTarget = Clamp(OffsetTarget + delta);
        }
    }

    public void Drop()
    {
        if (Phase == StickerPeelPhase.Carried)
        {
            Land(Clamp(OffsetTarget), true);
        }
    }

    public void Cancel()
    {
        if (Phase == StickerPeelPhase.Carried)
        {
            Land(_pickupOffset, false);
        }
    }

    public void Glide(StickerVec2 delta)
    {
        Offset += delta;
        if (Phase == StickerPeelPhase.Carried)
        {
            OffsetTarget += delta;
            _pickupOffset += delta;
            return;
        }
        OffsetTarget = default;
        if (CanMove && Offset.Length > 0.05)
        {
            Phase = StickerPeelPhase.Settling;
            _dropped = false;
        }
        else
        {
            Offset = default;
        }
    }

    public void Commit()
    {
        Offset = default;
        OffsetTarget = default;
        _offsetVx = _offsetVy = 0.0;
    }

    public void Snap()
    {
        CanMove = false;
        Shadow = ShadowTarget;
        Step(0.0);
    }

    public bool Step(double dt)
    {
        dt = Math.Clamp(dt, 0.0, 1.0 / 20.0);
        if (_hasPending && Fold.Length < 0.8 && Phase == StickerPeelPhase.Rest)
        {
            SetAnchor(_pendingAnchor);
            _hasPending = false;
            FoldTarget = _hovering ? Inward * HoverPull : default;
        }

        double shadowRate = dt / (ShadowTarget > Shadow ? ShadowFadeInSeconds : ShadowFadeOutSeconds);
        Shadow = Shadow < ShadowTarget
            ? Math.Min(ShadowTarget, Shadow + shadowRate)
            : Math.Max(ShadowTarget, Shadow - shadowRate);

        if (!CanMove)
        {
            Fold = default;
            FoldTarget = default;
            _foldVx = _foldVy = 0.0;
            Offset = OffsetTarget;
            _offsetVx = _offsetVy = 0.0;
            Lift = LiftTarget;
            _liftV = 0.0;
        }
        else
        {
            double foldOmega = Phase == StickerPeelPhase.Peeling
                ? PeelOmega
                : FoldTarget.Length == 0.0 ? RelaxOmega : HoverOmega;
            double fx = Fold.X;
            double fy = Fold.Y;
            Spring(ref fx, ref _foldVx, FoldTarget.X, foldOmega, dt);
            Spring(ref fy, ref _foldVy, FoldTarget.Y, foldOmega, dt);
            Fold = new StickerVec2(fx, fy);

            double ox = Offset.X;
            double oy = Offset.Y;
            Spring(ref ox, ref _offsetVx, OffsetTarget.X, BodyOmega, dt);
            Spring(ref oy, ref _offsetVy, OffsetTarget.Y, BodyOmega, dt);
            Offset = new StickerVec2(ox, oy);

            double lift = Lift;
            Spring(ref lift, ref _liftV, LiftTarget, LiftOmega, dt);
            Lift = lift;
        }

        if (Phase == StickerPeelPhase.Settling && AtRest())
        {
            Fold = default;
            Offset = OffsetTarget;
            Lift = LiftTarget;
            _foldVx = _foldVy = _offsetVx = _offsetVy = _liftV = 0.0;
            Phase = StickerPeelPhase.Rest;
            bool dropped = _dropped;
            _dropped = false;
            UpdateGeometry();
            Settled?.Invoke(dropped);
        }
        UpdateGeometry();
        return Phase == StickerPeelPhase.Peeling
            || Phase == StickerPeelPhase.Settling
            || Shadow != ShadowTarget
            || !Near(Fold, FoldTarget) || Math.Abs(_foldVx) + Math.Abs(_foldVy) > 0.05
            || !Near(Offset, OffsetTarget) || Math.Abs(_offsetVx) + Math.Abs(_offsetVy) > 0.05
            || Math.Abs(Lift - LiftTarget) > 0.002 || Math.Abs(_liftV) > 0.002
            || _hasPending;
    }

    private bool AtRest()
        => Near(Offset, OffsetTarget) && Math.Abs(_offsetVx) + Math.Abs(_offsetVy) < 1.0
           && Fold.Length < 0.05 && Math.Abs(Lift - LiftTarget) < 0.002;

    private static bool Near(StickerVec2 a, StickerVec2 b) => (a - b).Length < 0.05;

    private static double Distance(StickerVec2 a, StickerVec2 b)
        => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    private void SetAnchor(StickerVec2 anchor)
    {
        StickerPeelGeometry.Anchor(Shape, Width, Height, RoundedRadius, anchor, false, out var a, out var inward);
        Anchor = a;
        Inward = inward;
        Extent = StickerPeelGeometry.Extent(Outline, a, inward);
        _hasAnchor = true;
    }

    private void Carry(StickerVec2 rel)
    {
        Phase = StickerPeelPhase.Carried;
        _pickupOffset = Offset;
        _grab = Offset - rel;
        OffsetTarget = Offset;
        FoldTarget = default;
        LiftTarget = 1.0;
        ShadowTarget = 1.0;
        _dropped = false;
    }

    private void PeelOff(StickerVec2 rel)
    {
        Phase = StickerPeelPhase.Carried;
        _pickupOffset = Offset;
        _grab = Offset - rel;
        OffsetTarget = Offset;
        FoldTarget = default;
        LiftTarget = 1.0;
        ShadowTarget = 1.0;
        PeeledOff?.Invoke();
    }

    private void Land(StickerVec2 target, bool dropped)
    {
        Phase = StickerPeelPhase.Settling;
        _dropped = dropped;
        OffsetTarget = target;
        FoldTarget = default;
        LiftTarget = 0.0;
        ShadowTarget = 0.0;
    }

    private StickerVec2 Clamp(StickerVec2 v) => new(
        Math.Clamp(v.X, MinOffset.X, Math.Max(MinOffset.X, MaxOffset.X)),
        Math.Clamp(v.Y, MinOffset.Y, Math.Max(MinOffset.Y, MaxOffset.Y)));

    private StickerVec2 Rubber(StickerVec2 raw)
        => new(Rubber(raw.X, MinOffset.X, MaxOffset.X), Rubber(raw.Y, MinOffset.Y, MaxOffset.Y));

    internal static double Rubber(double value, double min, double max)
    {
        if (max < min)
        {
            max = min;
        }
        if (value < min)
        {
            return min - Damp(min - value);
        }
        return value > max ? max + Damp(value - max) : value;
    }

    private static double Damp(double over)
        => (1.0 - 1.0 / (over * RubberStiffness / RubberDimension + 1.0)) * RubberDimension;

    internal static void Spring(ref double x, ref double v, double target, double omega, double dt)
    {
        double x0 = x - target;
        double e = Math.Exp(-omega * dt);
        double tmp = v + omega * x0;
        x = target + (x0 + tmp * dt) * e;
        v = (v - omega * tmp * dt) * e;
    }

    private void UpdateGeometry()
    {
        double length = Fold.Length;
        HasFold = _hasAnchor && length > 0.05;
        if (!HasFold)
        {
            _flapCount = 0;
            _stuckCount = 0;
            return;
        }
        var n = Fold / length;
        var t = new StickerVec2(-n.Y, n.X);
        var m = new StickerVec2(Anchor.X + Fold.X / 2.0, Anchor.Y + Fold.Y / 2.0);
        FoldOrigin = m;
        FoldNormal = n;
        FoldTangent = t;
        int count = StickerPeelGeometry.Clip(Outline, _scratch, m, n, keepPositive: false);
        for (int i = 0; i < count; i++)
        {
            double rx = _scratch[i].X - m.X;
            double ry = _scratch[i].Y - m.Y;
            _flap[i] = new StickerVec2(rx * t.X + ry * t.Y, -(rx * n.X + ry * n.Y));
        }
        _flapCount = count;
        _stuckCount = StickerPeelGeometry.Clip(_bigOutline, _stuck, m, n, keepPositive: true);
    }
}
