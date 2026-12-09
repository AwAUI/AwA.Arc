using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// One piece of a <see cref="SkeletonMorph"/> layout (1:1 port of official <c>TKCode.Arc.MorphBlock</c>).
/// While its owning region loads, the block occupies its exact skeleton box and hides its content; when the region
/// resolves, the content mounts in place and sharpens out of a 4 px blur over 330 ms while the self-drawn
/// <see cref="DrawingSurface"/> skeleton stretches on <see cref="ArcSpring.Smooth"/> from its skeleton box to the
/// content's measured box and fades out over 380 ms (after a 50 ms hold). All motion runs via imperative style
/// overrides and <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// A block outside any <see cref="SkeletonMorph"/> simply shows its content immediately.
/// </summary>
public sealed partial class MorphBlock : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _blockRef = new();
    private readonly Ref<Element> _contentRef = new();
    private readonly Ref<Element> _placeholderRef = new();

    private SkeletonMorph? _owner;
    private IDisposable? _animTimer;
    private TimeSpan _lastAnimTime;

    private bool _mounted;
    private bool _awaitMount;
    private bool _stretchPending;
    private bool _blurs;
    private bool _revealActive;
    private bool _fadeActive;
    private bool _boxAnimating;

    private int _generation;
    private int _pendingOwnerGeneration = -1;
    private ArcMotionLevel _resolveLevel = ArcMotionLevel.Full;

    private double _pulse = 1.0;
    private double _fadeValue = 1.0;
    private double _revealValue;
    private double _blurStep;

    private double _resolveElapsed;
    private double _resolveDelaySec;
    private double _revealDurationSec;
    private double _fadeDelaySec;
    private double _fadeDurationSec;

    private Size _skeletonBox;
    private Size _boxCurrent;
    private Size _boxTarget;
    private double _boxVelW;
    private double _boxVelH;
    private float _lastKnownAvailableWidth;

    /// <summary>
    /// Skeleton width in pixels. <see cref="double.NaN"/> (default) fills the available width
    /// (drawn at <see cref="SkeletonWidthRatio"/> of that width), and a filling block also takes full width once loaded.
    /// </summary>
    public double SkeletonWidth { get; set; } = double.NaN;

    /// <summary>Fraction of available width a filling skeleton (<see cref="SkeletonWidth"/> = NaN) covers (1 by default).</summary>
    public double SkeletonWidthRatio { get; set; } = 1.0;

    /// <summary>
    /// Skeleton height in pixels. <see cref="double.NaN"/> (default) uses <see cref="Lines"/> x <see cref="LineHeight"/>
    /// for text skeletons, <see cref="SkeletonWidth"/> for a circle with an explicit width, and 12 otherwise.
    /// </summary>
    public double SkeletonHeight { get; set; } = double.NaN;

    /// <summary>Corner radius of a shape skeleton in pixels (6 by default; clamped to half the short side).</summary>
    public double SkeletonRadius { get; set; } = 6.0;

    /// <summary>Makes the skeleton round (an avatar or pill placeholder): corner radius is half the short side.</summary>
    public bool IsCircle { get; set; }

    /// <summary>
    /// Number of text skeleton lines: one pill bar centered in each line box, the last of several shorter.
    /// 0 (default) draws a filled rounded shape instead. Use 1 for single-line text.
    /// </summary>
    public int Lines { get; set; }

    /// <summary>Line height of the loaded text in pixels (20 by default), matching skeleton height to text height.</summary>
    public double LineHeight { get; set; } = 20.0;

    /// <summary>Maximum blur radius in pixels that resolving content sharpens out of (4 by default).</summary>
    public double RevealBlur { get; set; } = SkeletonMorphMath.DefaultRevealBlur;

    /// <summary>Maximum height of each text skeleton bar in pixels (12 by default).</summary>
    public double BarMaxHeight { get; set; } = SkeletonMorphMath.DefaultBarMaxHeight;

    /// <summary>Vertical inset of each text bar relative to its line box in pixels (6 by default).</summary>
    public double BarInset { get; set; } = SkeletonMorphMath.DefaultBarInset;

    /// <summary>Width fraction of the final bar in a multi-line text skeleton (0.62 by default).</summary>
    public double LastLineRatio { get; set; } = SkeletonMorphMath.DefaultLastLineRatio;

    /// <summary>Single child content node revealed when resolved.</summary>
    public Node? Content { get; set; }

    /// <summary>Optional child node list (alternative to <see cref="Content"/>).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Optional callback fired on mount with this block instance.</summary>
    public Action<MorphBlock>? OnReady { get; set; }

    /// <summary>Additional CSS/Tailwind classes on the block container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS styles on the block container.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True once this block's content is mounted/shown; false while loading or waiting for its stagger turn.</summary>
    public bool IsResolved => _mounted;

    /// <summary>The owning <see cref="SkeletonMorph"/> region, if any.</summary>
    internal SkeletonMorph? Owner => _owner;

    /// <summary>True while this block shows its skeleton and has not yet mounted its content.</summary>
    internal bool WantsPulse => !_mounted;

    internal Element? BlockElement => _blockRef.Current;
    internal Element? ContentHostElement => _contentRef.Current;
    internal DrawingSurfaceElement? PlaceholderElement => _placeholderRef.Current as DrawingSurfaceElement;
    internal Size PlaceholderBox => _boxCurrent;
    internal double PlaceholderOpacity => _mounted ? _fadeValue : _pulse * _fadeValue;
    internal bool PlaceholderVisible => PlaceholderOpacity > 0.001;
    internal double ContentOpacity => _mounted ? _revealValue : 0.0;
    internal double ContentBlurStep => _blurStep;

    internal Rect BarRect(int index)
        => SkeletonMorphMath.Bar(
            index,
            Math.Max(0, Lines),
            _boxCurrent.Width,
            LineHeight,
            SkeletonMorphMath.BarHeight(LineHeight, BarMaxHeight, BarInset),
            LastLineRatio);

    private bool Fills => double.IsNaN(SkeletonWidth);

    private int SafeLines => Math.Max(0, Lines);

    private double ComputedSkeletonHeight()
        => SkeletonMorphMath.SkeletonSize(SkeletonWidth, 1.0, SkeletonHeight, SafeLines, LineHeight, IsCircle, 0.0).Height;

    protected override void OnMount()
    {
        ArcThemeManager.Changed += OnThemeChanged;
        if (TryUse<SkeletonMorphContext>(out var ctx))
        {
            _owner = ctx.Owner;
            _owner.Register(this);
        }

        if (_owner is null)
        {
            MountInstant();
        }
        else if (_owner.EffectiveIsLoading)
        {
            ShowSkeleton(_owner.CurrentPulse, notifyResize: false);
        }
        else if (_owner.IsResolving)
        {
            Resolve(TimeSpan.Zero, _owner.EffectiveMotionLevel, -1);
        }
        else
        {
            MountInstant();
        }

        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        ArcThemeManager.Changed -= OnThemeChanged;
        StopAnim();
        _owner?.Unregister(this);
        _owner = null;
    }

    private void OnThemeChanged(ArcThemeState _)
    {
        InvalidatePlaceholder();
    }

    // ---- State transitions driven by SkeletonMorph ----

    /// <summary>Returns immediately to the skeleton box at full opacity (cancels any in-flight resolve).</summary>
    internal void ShowSkeleton(double pulse, bool notifyResize = true)
    {
        _generation++;
        StopAnim();
        _awaitMount = false;
        _stretchPending = false;
        _revealActive = false;
        _fadeActive = false;
        _boxAnimating = false;
        _pendingOwnerGeneration = -1;

        _pulse = pulse;
        _fadeValue = 1.0;
        _revealValue = 0.0;
        _blurStep = 0.0;

        bool wasMounted = _mounted;
        _mounted = false;
        if (wasMounted && notifyResize)
        {
            _owner?.NotifyContentMightResize();
        }

        ApplySkeletonLayoutOverrides();
        ApplyContentVisualOverrides(visible: false, opacity: 0.0, blurRadius: 0.0);

        float skelH = (float)ComputedSkeletonHeight();
        float skelW = !Fills
            ? (float)Math.Max(0.0, SkeletonWidth)
            : (float)(_lastKnownAvailableWidth * Math.Clamp(SkeletonWidthRatio, 0.0, 1.0));
        _skeletonBox = new Size(skelW, skelH);
        _boxCurrent = _skeletonBox;
        _boxTarget = _skeletonBox;
        _boxVelW = 0.0;
        _boxVelH = 0.0;

        SyncPlaceholderGeometry(usePercentWhenFilling: Fills);
        InvalidatePlaceholder();

        if (Fills)
        {
            Root?.RequestAfterLayout(CaptureSkeletonBoxAfterLayout);
        }
    }

    /// <summary>Updates the shared region breathing pulse while this block has not yet mounted its content.</summary>
    internal void SetPulse(double pulse)
    {
        if (_mounted || _pulse.Equals(pulse))
        {
            return;
        }
        _pulse = pulse;
        InvalidatePlaceholder();
    }

    /// <summary>
    /// Resolves after <paramref name="delay"/>:
    /// Full motion mounts at delay, sharpens content out of 4 px blur over 330 ms, stretches skeleton on Smooth spring,
    /// and fades skeleton over 380 ms after a 50 ms hold;
    /// Reduced motion mounts immediately and crossfades in 120 ms without blur or stretch;
    /// Off mounts immediately with zero animation.
    /// </summary>
    internal void Resolve(TimeSpan delay, ArcMotionLevel level, int ownerGeneration)
    {
        if (_mounted)
        {
            _owner?.OnBlockSettled(ownerGeneration);
            return;
        }

        if (level == ArcMotionLevel.Off || !IsMounted || Root?.Clock is null)
        {
            MountInstant();
            _owner?.OnBlockSettled(ownerGeneration);
            return;
        }

        _generation++;
        StopAnim();
        _pendingOwnerGeneration = ownerGeneration;
        _resolveLevel = level;
        _blurs = level == ArcMotionLevel.Full;
        _resolveDelaySec = Math.Max(0.0, delay.TotalSeconds);
        _revealDurationSec = level == ArcMotionLevel.Full
            ? SkeletonMorphMath.RevealDuration.TotalSeconds
            : SkeletonMorphMath.ReducedCrossfade.TotalSeconds;
        _fadeDelaySec = level == ArcMotionLevel.Full
            ? SkeletonMorphMath.FadeDelay.TotalSeconds
            : 0.0;
        _fadeDurationSec = level == ArcMotionLevel.Full
            ? SkeletonMorphMath.FadeDuration.TotalSeconds
            : SkeletonMorphMath.ReducedCrossfade.TotalSeconds;

        _resolveElapsed = 0.0;
        _revealValue = 0.0;
        _fadeValue = 1.0;
        _awaitMount = true;
        _stretchPending = false;
        _revealActive = true;
        _fadeActive = true;
        _boxAnimating = false;
        _lastAnimTime = Root.Clock.Now;

        ScheduleAnim();
    }

    private void MountInstant()
    {
        _generation++;
        StopAnim();
        _awaitMount = false;
        _stretchPending = false;
        _revealActive = false;
        _fadeActive = false;
        _boxAnimating = false;
        _pendingOwnerGeneration = -1;

        _pulse = 1.0;
        _fadeValue = 0.0;
        _revealValue = 1.0;
        _blurStep = 0.0;

        bool wasMounted = _mounted;
        _mounted = true;
        if (!wasMounted)
        {
            _owner?.NotifyContentMightResize();
        }

        ApplyMountedLayoutOverrides();
        ApplyContentVisualOverrides(visible: true, opacity: 1.0, blurRadius: 0.0);
        SyncPlaceholderGeometry(usePercentWhenFilling: false);
        InvalidatePlaceholder();
        Root?.RequestAfterLayout(CaptureInstantMountedBoxAfterLayout);
    }

    private void MountForResolve()
    {
        _awaitMount = false;
        CaptureSkeletonBoxNow();

        _mounted = true;
        // Stop breathing the moment content mounts so placeholder fade starts from 1.0.
        _pulse = 1.0;
        _stretchPending = true;
        _owner?.NotifyContentMightResize();

        ApplyMountedLayoutOverrides();
        ApplyContentVisualOverrides(visible: true, opacity: 0.0, blurRadius: _blurs ? RevealBlur : 0.0);

        // Keep placeholder anchored at the exact skeleton box until after-layout measures the content box.
        _boxCurrent = _skeletonBox;
        _boxTarget = _skeletonBox;
        _boxVelW = 0.0;
        _boxVelH = 0.0;
        SyncPlaceholderGeometry(usePercentWhenFilling: false);
        InvalidatePlaceholder();

        Root?.RequestAfterLayout(CaptureMountedBoxAfterLayout);
    }

    // ---- Imperative animation clock ----

    private void ScheduleAnim()
    {
        if (!IsMounted || Root?.Clock is null)
        {
            return;
        }
        _animTimer?.Dispose();
        _animTimer = Root.Clock.Schedule(s_frameStep, OnAnimTick);
    }

    private void StopAnim()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    private void OnAnimTick()
    {
        _animTimer = null;
        if (!IsMounted || Root?.Clock is null)
        {
            return;
        }

        TimeSpan now = Root.Clock.Now;
        double dt = Math.Clamp((now - _lastAnimTime).TotalSeconds, 0.001, 0.1);
        _lastAnimTime = now;
        int gen = _generation;

        _resolveElapsed += dt;

        // 1. Wait for stagger delay, then mount on the first frame at or after delay.
        if (_awaitMount)
        {
            if (_resolveElapsed + 1e-6 >= _resolveDelaySec)
            {
                MountForResolve();
            }
            else
            {
                ScheduleAnim();
                return;
            }
        }

        double mountedElapsed = Math.Max(0.0, _resolveElapsed - _resolveDelaySec);

        // 2. Reveal content: opacity 0 -> 1 (Standard) and sharpen out of 4 px blur (Full only).
        if (_revealActive)
        {
            double t = _revealDurationSec > 0.0 ? Math.Clamp(mountedElapsed / _revealDurationSec, 0.0, 1.0) : 1.0;
            _revealValue = t >= 1.0 ? 1.0 : SkeletonMorphMath.EaseStandard(t);
            double blur = _blurs ? SkeletonMorphMath.RevealBlur(_revealValue, RevealBlur) : 0.0;
            ApplyContentVisualOverrides(visible: true, opacity: _revealValue, blurRadius: blur);
            if (t >= 1.0)
            {
                _revealActive = false;
            }
        }

        // 3. Fade placeholder: hold 50 ms then 1 -> 0 over 380 ms Standard (Full), or 120 ms ease-out (Reduced).
        bool repaintPlaceholder = false;
        if (_fadeActive)
        {
            double fadeElapsed = mountedElapsed - _fadeDelaySec;
            if (fadeElapsed <= 0.0)
            {
                if (!_fadeValue.Equals(1.0))
                {
                    _fadeValue = 1.0;
                    repaintPlaceholder = true;
                }
            }
            else
            {
                double t = _fadeDurationSec > 0.0 ? Math.Clamp(fadeElapsed / _fadeDurationSec, 0.0, 1.0) : 1.0;
                double eased = _resolveLevel == ArcMotionLevel.Full
                    ? SkeletonMorphMath.EaseStandard(t)
                    : SkeletonMorphMath.EaseReducedFade(t);
                _fadeValue = t >= 1.0 ? 0.0 : Math.Clamp(1.0 - eased, 0.0, 1.0);
                repaintPlaceholder = true;
                if (t >= 1.0)
                {
                    _fadeActive = false;
                }
            }
        }

        // 4. Stretch placeholder box on Smooth spring (Full motion only).
        if (!_stretchPending && _mounted && _blockRef.Current is { } blockEl)
        {
            Rect liveRect = blockEl.GetBoundingClientRect();
            if (liveRect.Width > 0.5f || liveRect.Height > 0.5f)
            {
                Size liveTarget = new(MathF.Max(0f, liveRect.Width), MathF.Max(0f, liveRect.Height));
                if (MathF.Abs(liveTarget.Width - _boxTarget.Width) >= 0.5f
                    || MathF.Abs(liveTarget.Height - _boxTarget.Height) >= 0.5f)
                {
                    _boxTarget = liveTarget;
                    if (_resolveLevel == ArcMotionLevel.Full && _fadeValue > 0.001)
                    {
                        _boxAnimating = true;
                    }
                    else
                    {
                        _boxCurrent = liveTarget;
                        _boxVelW = 0.0;
                        _boxVelH = 0.0;
                        _boxAnimating = false;
                        repaintPlaceholder = true;
                    }
                }
            }
        }

        if (_boxAnimating)
        {
            double w = _boxCurrent.Width;
            double h = _boxCurrent.Height;
            bool moveW = ArcSpecialParts.StepSpring(ref w, ref _boxVelW, _boxTarget.Width, dt, ArcMotionPresets.Smooth);
            bool moveH = ArcSpecialParts.StepSpring(ref h, ref _boxVelH, _boxTarget.Height, dt, ArcMotionPresets.Smooth);
            _boxCurrent = new Size((float)Math.Max(0.0, w), (float)Math.Max(0.0, h));
            _boxAnimating = moveW || moveH;
            if (!_boxAnimating)
            {
                _boxCurrent = _boxTarget;
            }
            SyncPlaceholderGeometry(usePercentWhenFilling: false);
            repaintPlaceholder = true;
        }

        if (repaintPlaceholder)
        {
            InvalidatePlaceholder();
        }

        // 5. Notify owning SkeletonMorph when reveal & fade both settle.
        if (!_revealActive && !_fadeActive)
        {
            if (_boxAnimating)
            {
                _boxCurrent = _boxTarget;
                _boxVelW = 0.0;
                _boxVelH = 0.0;
                _boxAnimating = false;
                SyncPlaceholderGeometry(usePercentWhenFilling: false);
                InvalidatePlaceholder();
            }

            if (_pendingOwnerGeneration >= 0 && gen == _generation)
            {
                int ownerGen = _pendingOwnerGeneration;
                _pendingOwnerGeneration = -1;
                _owner?.OnBlockSettled(ownerGen);
            }
            return;
        }

        if (gen == _generation)
        {
            ScheduleAnim();
        }
    }

    // ---- Layout measurement helpers ----

    private void CaptureSkeletonBoxNow()
    {
        float skelH = (float)ComputedSkeletonHeight();
        if (!Fills)
        {
            _skeletonBox = new Size((float)Math.Max(0.0, SkeletonWidth), skelH);
            return;
        }

        if (_blockRef.Current is { } el)
        {
            Rect r = el.GetBoundingClientRect();
            if (r.Width > 0.5f)
            {
                _lastKnownAvailableWidth = r.Width;
                _skeletonBox = new Size((float)(r.Width * Math.Clamp(SkeletonWidthRatio, 0.0, 1.0)), skelH);
                return;
            }
        }

        if (_lastKnownAvailableWidth > 0.5f)
        {
            _skeletonBox = new Size((float)(_lastKnownAvailableWidth * Math.Clamp(SkeletonWidthRatio, 0.0, 1.0)), skelH);
        }
    }

    private void CaptureSkeletonBoxAfterLayout()
    {
        if (!IsMounted || _mounted)
        {
            return;
        }
        CaptureSkeletonBoxNow();
        _boxCurrent = _skeletonBox;
        _boxTarget = _skeletonBox;
        InvalidatePlaceholder();
    }

    private void CaptureMountedBoxAfterLayout()
    {
        if (!IsMounted || !_mounted || _blockRef.Current is not { } blockEl)
        {
            return;
        }

        Rect rect = blockEl.GetBoundingClientRect();
        Size target = new(MathF.Max(0f, rect.Width), MathF.Max(0f, rect.Height));
        _stretchPending = false;
        _boxTarget = target;

        if (_resolveLevel == ArcMotionLevel.Full)
        {
            _boxCurrent = _skeletonBox;
            _boxVelW = 0.0;
            _boxVelH = 0.0;
            _boxAnimating = MathF.Abs(_boxCurrent.Width - _boxTarget.Width) >= 0.25f
                || MathF.Abs(_boxCurrent.Height - _boxTarget.Height) >= 0.25f;
        }
        else
        {
            _boxCurrent = target;
            _boxVelW = 0.0;
            _boxVelH = 0.0;
            _boxAnimating = false;
        }

        SyncPlaceholderGeometry(usePercentWhenFilling: false);
        InvalidatePlaceholder();
    }

    private void CaptureInstantMountedBoxAfterLayout()
    {
        if (!IsMounted || !_mounted || _blockRef.Current is not { } blockEl)
        {
            return;
        }
        Rect rect = blockEl.GetBoundingClientRect();
        Size target = new(MathF.Max(0f, rect.Width), MathF.Max(0f, rect.Height));
        _boxCurrent = target;
        _boxTarget = target;
    }

    // ---- Imperative DOM style helpers (zero rebuilds) ----

    private void ApplySkeletonLayoutOverrides()
    {
        if (_blockRef.Current is not { } el)
        {
            return;
        }
        double skelH = ComputedSkeletonHeight();
        if (Fills)
        {
            el.SetStyleOverride("width", "100%");
        }
        else
        {
            el.SetStyleOverride("width", Px(Math.Max(0.0, SkeletonWidth)));
        }
        el.SetStyleOverride("height", Px(skelH));
        el.SetAttributeOverride("data-resolved", "false");
        el.SetAttributeOverride("data-skeleton", "true");
    }

    private void ApplyMountedLayoutOverrides()
    {
        if (_blockRef.Current is not { } el)
        {
            return;
        }
        el.SetStyleOverride("width", Fills ? "100%" : null);
        el.SetStyleOverride("height", null);
        el.SetAttributeOverride("data-resolved", "true");
        el.SetAttributeOverride("data-skeleton", "false");
    }

    private void ApplyContentVisualOverrides(bool visible, double opacity, double blurRadius)
    {
        if (_contentRef.Current is not { } contentEl)
        {
            return;
        }

        if (!visible)
        {
            contentEl.SetStyleOverride("display", "none");
            contentEl.SetStyleOverride("opacity", "0");
            contentEl.SetStyleOverride("filter", null);
            contentEl.SetStyleOverride("pointer-events", "none");
            contentEl.SetAttributeOverride("aria-hidden", "true");
            _blurStep = 0.0;
            return;
        }

        contentEl.SetStyleOverride("display", null);
        contentEl.SetStyleOverride("pointer-events", null);
        contentEl.SetAttributeOverride("aria-hidden", null);
        contentEl.SetStyleOverride("opacity", Math.Clamp(opacity, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture));

        double step = SkeletonMorphMath.BlurStep(blurRadius);
        if (!step.Equals(_blurStep))
        {
            _blurStep = step;
            contentEl.SetStyleOverride("filter", step > 0.0
                ? FormattableString.Invariant($"blur({step:0.#}px)")
                : null);
        }
    }

    private void SyncPlaceholderGeometry(bool usePercentWhenFilling)
    {
        if (_placeholderRef.Current is not { } phEl)
        {
            return;
        }

        if (usePercentWhenFilling && Fills)
        {
            phEl.SetStyleOverride("width", "100%");
            phEl.SetStyleOverride("height", "100%");
        }
        else
        {
            float w = MathF.Max(1f, _boxCurrent.Width);
            float h = MathF.Max(1f, _boxCurrent.Height);
            phEl.SetStyleOverride("width", Px(w));
            phEl.SetStyleOverride("height", Px(h));
        }
    }

    private void InvalidatePlaceholder()
    {
        (_placeholderRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ---- DrawingSurface placeholder paint ----

    private void DrawPlaceholder(DrawingSurfacePaintContext ctx)
    {
        double opacity = PlaceholderOpacity;
        if (opacity <= 0.001)
        {
            return;
        }

        Size box;
        if (!_mounted)
        {
            if (Fills)
            {
                _lastKnownAvailableWidth = ctx.ContentBox.Width;
                float bw = (float)(ctx.ContentBox.Width * Math.Clamp(SkeletonWidthRatio, 0.0, 1.0));
                float bh = ctx.ContentBox.Height;
                box = new Size(bw, bh);
                _skeletonBox = box;
                _boxCurrent = box;
            }
            else
            {
                box = _boxCurrent.Width > 0.1f && _boxCurrent.Height > 0.1f
                    ? _boxCurrent
                    : new Size(ctx.ContentBox.Width, ctx.ContentBox.Height);
                _skeletonBox = box;
                _boxCurrent = box;
            }
        }
        else
        {
            box = _boxCurrent;
        }

        if (box.Width <= 0.1f || box.Height <= 0.1f)
        {
            return;
        }

        DrawingContext dc = ctx.DrawingContext;
        Color fill = ArcSpecialParts.WithAlpha(ArcThemeManager.PeekTokens().SurfaceMuted, (float)Math.Clamp(opacity, 0.0, 1.0));

        int lines = SafeLines;
        if (lines > 0)
        {
            double barHeight = SkeletonMorphMath.BarHeight(LineHeight, BarMaxHeight, BarInset);
            for (int i = 0; i < lines; i++)
            {
                Rect bar = SkeletonMorphMath.Bar(i, lines, box.Width, LineHeight, barHeight, LastLineRatio);
                if (bar.Width > 0.1f && bar.Height > 0.1f)
                {
                    dc.FillRoundRect(new RoundRect(bar, bar.Height * 0.5f), fill);
                }
            }
            return;
        }

        float radius = (float)SkeletonMorphMath.ShapeRadius(box, SkeletonRadius, IsCircle);
        dc.FillRoundRect(new RoundRect(new Rect(0f, 0f, box.Width, box.Height), radius), fill);
    }

    // ---- Build (mounted once; never rebuilt per animation frame) ----

    protected override Node Build()
    {
        var contentChildren = new NodeList(2);
        if (Content is not null)
        {
            contentChildren.Add(Content);
        }
        if (Children is { Count: > 0 })
        {
            for (int i = 0; i < Children.Count; i++)
            {
                contentChildren.Add(Children[i]);
            }
        }

        var contentHost = new Div
        {
            Ref = _contentRef,
            Class = "block",
            Children = contentChildren,
        };
        contentHost.Attributes["data-slot"] = "arc-morph-block-content";

        var placeholder = new DrawingSurface(DrawPlaceholder)
        {
            Ref = _placeholderRef,
            ClipToBounds = false,
            Class = "block pointer-events-none",
            Style = "position:absolute;top:0;left:0;pointer-events:none;",
        };
        placeholder.Attributes["data-slot"] = "arc-morph-block-placeholder";
        placeholder.Attributes["aria-hidden"] = "true";

        string rootStyle = string.IsNullOrWhiteSpace(Style)
            ? "position:relative;"
            : "position:relative;" + Style;

        var root = new Div
        {
            Ref = _blockRef,
            Style = rootStyle,
            Children = [contentHost, placeholder],
        };
        root.Attributes["data-resolved"] = _mounted ? "true" : "false";
        root.Attributes["data-skeleton"] = _mounted ? "false" : "true";

        return ArcSpecialParts.Style(
            root,
            "arc-morph-block",
            Fills ? "block min-w-0" : "inline-block shrink-0",
            Class,
            Rest);
    }

    private static string Px(double value)
        => FormattableString.Invariant($"{value:0.##}px");
}
