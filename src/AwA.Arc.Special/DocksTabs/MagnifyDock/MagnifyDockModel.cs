using System;

namespace AwA.Arc.Special;

/// <summary>
/// Pure, allocation-free physics and layout solver for <see cref="MagnifyDock"/> matching
/// <c>TKCode.Arc.MagnifyDockModel</c>: each icon's scale follows a raised-cosine bell lens centred on
/// the pointer (or keyboard-focused icon) via a substepped physical spring (stiffness 420, damping 34),
/// the row re-flows around the grown icons while staying centred on the rest row's centre, optional
/// divider separators hold fixed width and shift seamlessly with neighbours, and launched icons perform
/// a 3-hop damped sine bounce.
/// </summary>
internal sealed class MagnifyDockModel
{
    /// <summary>Seconds one hop of the launch bounce takes.</summary>
    public const double HopSeconds = 0.4;

    /// <summary>Default rest width of a divider separator slot, in px.</summary>
    public const double DefaultSeparatorWidth = 10.0;

    private static readonly double[] s_hopHeights = [0.62, 0.30, 0.12];

    private const double Stiffness = 420.0;
    private const double Damping = 34.0;

    private double[] _scale = [];
    private double[] _velocity = [];
    private double[] _bounce = [];
    private double[] _center = [];
    private bool[] _isSeparator = [];

    /// <summary>The number of slots (icons plus separators).</summary>
    public int Count => _scale.Length;

    /// <summary>The side of an icon at rest, in px.</summary>
    public double ItemSize { get; set; } = 48.0;

    /// <summary>The space between adjacent slots at rest and while magnified, in px.</summary>
    public double Gap { get; set; } = 8.0;

    /// <summary>The width reserved for a divider separator slot, in px.</summary>
    public double SeparatorWidth { get; set; } = DefaultSeparatorWidth;

    /// <summary>The scale of the icon right under the lens (1.8 by default; 1 disables magnification).</summary>
    public double Magnification { get; set; } = 1.8;

    /// <summary>How far from its centre the lens still grows icons, in px.</summary>
    public double Reach { get; set; } = 150.0;

    /// <summary>Whether sizes follow springs (false: jump directly to targets, for reduced motion).</summary>
    public bool Springs { get; set; } = true;

    /// <summary>The lens centre along the rest row (px from its left edge), or NaN when inactive.</summary>
    public double Lens { get; set; } = double.NaN;

    /// <summary>Whether slot <paramref name="i"/> is a non-magnifying divider separator.</summary>
    public bool IsSeparator(int i) => i >= 0 && i < _isSeparator.Length && _isSeparator[i];

    /// <summary>The rest width of slot <paramref name="i"/>, in px.</summary>
    public double BaseSlotWidth(int i) => IsSeparator(i) ? SeparatorWidth : ItemSize;

    /// <summary>The row's width at rest, in px.</summary>
    public double RestWidth
    {
        get
        {
            if (Count == 0) return 0.0;
            double width = (Count - 1) * Gap;
            for (int i = 0; i < Count; i++)
            {
                width += BaseSlotWidth(i);
            }
            return width;
        }
    }

    /// <summary>The row's current width with grown icons, in px.</summary>
    public double Width
    {
        get
        {
            if (Count == 0) return 0.0;
            double width = (Count - 1) * Gap;
            for (int i = 0; i < Count; i++)
            {
                width += BaseSlotWidth(i) * _scale[i];
            }
            return width;
        }
    }

    /// <summary>Sets the slot count and separator flags while keeping existing icon spring/bounce state.</summary>
    public void Configure(int count, Func<int, bool>? isSeparator = null)
    {
        if (count < 0) count = 0;
        if (count != _scale.Length)
        {
            var scale = new double[count];
            var velocity = new double[count];
            var bounce = new double[count];
            var sep = new bool[count];
            int keep = Math.Min(count, _scale.Length);
            Array.Copy(_scale, scale, keep);
            Array.Copy(_velocity, velocity, keep);
            Array.Copy(_bounce, bounce, keep);
            for (int i = keep; i < count; i++)
            {
                scale[i] = 1.0;
                bounce[i] = -1.0;
            }
            _scale = scale;
            _velocity = velocity;
            _bounce = bounce;
            _center = new double[count];
            _isSeparator = sep;
        }

        for (int i = 0; i < count; i++)
        {
            bool sep = isSeparator is not null && isSeparator(i);
            _isSeparator[i] = sep;
            if (sep)
            {
                _scale[i] = 1.0;
                _velocity[i] = 0.0;
                _bounce[i] = -1.0;
            }
        }
    }

    /// <summary>Convenience resize with all slots as icons.</summary>
    public void Resize(int count) => Configure(count, null);

    /// <summary>The current scale of slot <paramref name="i"/>.</summary>
    public double Scale(int i) => _scale[i];

    /// <summary>The current centre of slot <paramref name="i"/> along the row; valid after <see cref="Layout"/>.</summary>
    public double Center(int i) => _center[i];

    /// <summary>The centre of slot <paramref name="i"/> at rest, along the row (px from rest left edge).</summary>
    public double RestCenter(int i)
    {
        double x = 0.0;
        for (int j = 0; j < i; j++)
        {
            x += BaseSlotWidth(j) + Gap;
        }
        return x + BaseSlotWidth(i) * 0.5;
    }

    /// <summary>How high icon <paramref name="i"/> is lifted by its 3-hop launch bounce, in px.</summary>
    public double Lift(int i)
    {
        if (IsSeparator(i)) return 0.0;
        double t = _bounce[i];
        if (t < 0.0) return 0.0;
        int hop = (int)(t / HopSeconds);
        if (hop >= s_hopHeights.Length) return 0.0;
        double phase = (t - hop * HopSeconds) / HopSeconds;
        return s_hopHeights[hop] * ItemSize * Math.Sin(Math.PI * phase);
    }

    /// <summary>Whether icon <paramref name="i"/> is currently bouncing.</summary>
    public bool IsBouncing(int i) => !IsSeparator(i) && _bounce[i] >= 0.0;

    /// <summary>Starts icon <paramref name="i"/>'s 3-hop launch bounce.</summary>
    public void Launch(int i)
    {
        if (i >= 0 && i < Count && !IsSeparator(i))
        {
            _bounce[i] = 0.0;
        }
    }

    /// <summary>
    /// Target scale given by the raised-cosine bell lens for slot <paramref name="i"/>:
    /// peaks at <see cref="Magnification"/> directly under <see cref="Lens"/> and returns smoothly to 1 at <see cref="Reach"/>.
    /// </summary>
    public double TargetScale(int i)
    {
        if (double.IsNaN(Lens) || Reach <= 0.0 || IsSeparator(i))
        {
            return 1.0;
        }
        double distance = Math.Abs(RestCenter(i) - Lens) / Reach;
        if (distance >= 1.0)
        {
            return 1.0;
        }
        double bell = (1.0 + Math.Cos(Math.PI * distance)) * 0.5;
        return 1.0 + (Math.Max(1.0, Magnification) - 1.0) * bell;
    }

    /// <summary>Advances springs (substepped at &lt;= 1/240s) and launch bounces by <paramref name="dt"/> seconds.</summary>
    public bool Step(double dt)
    {
        if (dt <= 0.0 || !double.IsFinite(dt)) return false;
        bool moving = false;
        int steps = Math.Max(1, (int)Math.Ceiling(dt / (1.0 / 240.0)));
        double h = dt / steps;
        for (int i = 0; i < Count; i++)
        {
            if (IsSeparator(i))
            {
                _scale[i] = 1.0;
                _velocity[i] = 0.0;
                _bounce[i] = -1.0;
                continue;
            }

            double target = TargetScale(i);
            if (!Springs)
            {
                _scale[i] = target;
                _velocity[i] = 0.0;
            }
            else
            {
                for (int s = 0; s < steps; s++)
                {
                    double accel = Stiffness * (target - _scale[i]) - Damping * _velocity[i];
                    _velocity[i] += accel * h;
                    _scale[i] += _velocity[i] * h;
                }
                if (Math.Abs(target - _scale[i]) < 0.0005 && Math.Abs(_velocity[i]) < 0.005)
                {
                    _scale[i] = target;
                    _velocity[i] = 0.0;
                }
                else
                {
                    moving = true;
                }
            }

            if (_bounce[i] >= 0.0)
            {
                _bounce[i] += dt;
                if (_bounce[i] >= HopSeconds * s_hopHeights.Length)
                {
                    _bounce[i] = -1.0;
                }
                else
                {
                    moving = true;
                }
            }
        }
        return moving;
    }

    /// <summary>Stops every bounce and snaps every icon to its target scale.</summary>
    public void Settle()
    {
        for (int i = 0; i < Count; i++)
        {
            _scale[i] = TargetScale(i);
            _velocity[i] = 0.0;
            _bounce[i] = -1.0;
        }
    }

    /// <summary>
    /// Reflows every slot for the current scales so the grown row stays centred on the rest row's centre.
    /// Returns the row's current left edge relative to the rest row's left edge.
    /// </summary>
    public double Layout()
    {
        double width = Width;
        double left = RestWidth * 0.5 - width * 0.5;
        double x = left;
        for (int i = 0; i < Count; i++)
        {
            double slotW = BaseSlotWidth(i) * _scale[i];
            _center[i] = x + slotW * 0.5;
            x += slotW + Gap;
        }
        return left;
    }

    /// <summary>
    /// The widest the row can grow over every lens position: the horizontal room the dock reserves so
    /// magnification never shifts surrounding page layout.
    /// </summary>
    public double MaxWidth()
    {
        if (Count == 0) return 0.0;
        double saved = Lens;
        double restW = RestWidth;
        double widest = restW;
        int samples = Math.Max(8, Count * 4);
        for (int s = 0; s <= samples; s++)
        {
            Lens = restW * s / samples;
            widest = Math.Max(widest, EvaluateTargetWidth());
        }
        for (int i = 0; i < Count; i++)
        {
            if (IsSeparator(i)) continue;
            Lens = RestCenter(i);
            widest = Math.Max(widest, EvaluateTargetWidth());
        }
        Lens = saved;
        return widest;
    }

    private double EvaluateTargetWidth()
    {
        double width = (Count - 1) * Gap;
        for (int i = 0; i < Count; i++)
        {
            width += BaseSlotWidth(i) * TargetScale(i);
        }
        return width;
    }
}
