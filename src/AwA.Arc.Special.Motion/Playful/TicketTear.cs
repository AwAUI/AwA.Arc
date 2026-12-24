using System;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Event ticket with a perforated tear-off stub (1:1 port of official Arc <c>TicketTear</c>):
/// pulling the stub down or away rips the perforation hole by hole with deterministic jagged edges and loose paper
/// fibers; the torn part lifts and bends as a 10-band curved flap carrying the stub's captured print; releasing early
/// springs the flap most of the way back without undoing the tear; flicking past 700 px/s, dragging through the seam,
/// pressing Enter/Space, or setting <see cref="IsTorn"/> rips the rest off and drops, spins, and fades the stub away.
/// </summary>
public sealed partial class TicketTear : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    private readonly TicketTearMotion _motion = new();
    private readonly TicketTearRenderer _renderer = new();
    private readonly TicketTearVelocityTracker _velocity = new();

    private readonly Ref<Element> _ticketRef = new();
    private readonly Ref<Element> _paperRef = new();
    private readonly Ref<Element> _flapRef = new();
    private readonly Ref<Element> _stubRef = new();
    private readonly Ref<Element> _stubContentRef = new();
    private readonly Ref<Element> _statusRef = new();

    // Only toggled in legacy default mode when the backwards-compatible footer button is shown.
    private readonly State<bool> _legacyFooterTorn = new(false);

    private TicketTearGeometry? _geometry;
    private double _geomRawCorner;
    private double _geomRawNotch;
    private double _geomRawInset;
    private double _geomRawHoleRadius;
    private double _geomRawHolePitch;

    private Bitmap? _snapshot;
    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private bool _initialized;
    private bool? _lastControlledIsTorn;
    private bool _tornState;
    private bool _notifiedTorn;
    private bool _held;
    private long _activePointerId = -1;
    private Point _pressedAt;
    private bool _statusFlip;
    private bool _showLegacyFooter;

    public TicketTear()
    {
        _motion.Freed += OnFreed;
        _motion.Finished += OnFinished;
    }

    // --- Official Arc TicketTear API -----------------------------------------------------------------------------

    /// <summary>Arbitrary AwAUI content for the ticket's body (preferred over legacy string fields).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Single-node alias for the ticket's body content when <see cref="Children"/> is not used.</summary>
    public Node? Body { get; set; }

    /// <summary>What is printed on the tear-off stub (keep it short: a seat, gate, deck, or voucher code).</summary>
    public Node? Stub { get; set; }

    /// <summary>Width of the stub in px (default 104). The body fills the rest of the ticket.</summary>
    public double StubWidth { get; set; } = TicketTearGeometry.DefaultStubWidth;

    /// <summary>Minimum height of the ticket in px (default 148) so the perforation fits a row of holes.</summary>
    public double MinHeight { get; set; } = TicketTearGeometry.DefaultMinHeight;

    /// <summary>Outer corner radius of the ticket paper in px (default 0).</summary>
    public double CornerRadius { get; set; } = TicketTearGeometry.DefaultCornerRadius;

    /// <summary>Radius of the top and bottom semicircular notches at the perforation ends (default 8).</summary>
    public double NotchRadius { get; set; } = TicketTearGeometry.DefaultNotchRadius;

    /// <summary>Radius of each circular perforation hole (default 2).</summary>
    public double HoleRadius { get; set; } = TicketTearGeometry.DefaultHoleRadius;

    /// <summary>Target center-to-center spacing between perforation holes (default 10).</summary>
    public double HolePitch { get; set; } = TicketTearGeometry.DefaultHolePitch;

    /// <summary>Distance inside the stub's left edge where the perforation seam runs (default 4.5).</summary>
    public double PerforationInset { get; set; } = TicketTearGeometry.DefaultPerforationInset;

    /// <summary>Paper fill of the body (defaults to theme <c>SurfaceRaised</c>).</summary>
    public Color? Background { get; set; }

    /// <summary>Foreground color for body text (defaults to theme <c>Foreground</c>).</summary>
    public Color? Foreground { get; set; }

    /// <summary>Paper fill of the stub (defaults to Oklab 76% Foreground / 24% Background so it contrasts with the body).</summary>
    public Color? StubBackground { get; set; }

    /// <summary>Foreground color for stub text (defaults to theme <c>Background</c>).</summary>
    public Color? StubForeground { get; set; }

    /// <summary>Optional paper edge stroke color (clipped inside the paper outline).</summary>
    public Color? BorderColor { get; set; }

    /// <summary>Optional paper edge stroke thickness in px (default 0).</summary>
    public double BorderThickness { get; set; }

    /// <summary>CSS padding string for the body content (default <c>"24px 25px"</c>).</summary>
    public string? BodyPadding { get; set; }

    /// <summary>CSS padding string for the stub content (default <c>"12px 10px 12px 14px"</c>).</summary>
    public string? StubPadding { get; set; }

    /// <summary>Accessible name of the stub button (default <c>"Tear off stub"</c>).</summary>
    public string Label { get; set; } = "Tear off stub";

    /// <summary>
    /// Controlled torn state. Starting with <c>true</c> shows the body with no stub and raises no event;
    /// changing <c>false</c> to <c>true</c> rips the stub off; changing <c>true</c> to <c>false</c> restores a fresh stub.
    /// </summary>
    public bool? IsTorn { get; set; }

    /// <summary>Raised once when the stub detaches from the ticket.</summary>
    public Action? OnTorn { get; set; }

    /// <summary>Raised when the torn state changes (true on tear, false on reset).</summary>
    public Action<bool>? OnIsTornChanged { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>
    /// Whether to display the legacy convenience footer row below the ticket. Defaults to <c>null</c>
    /// (auto: hidden when custom <see cref="Children"/>/<see cref="Body"/>/<see cref="Stub"/> are provided; shown only in legacy default mode).
    /// </summary>
    public bool? ShowActionFooter { get; set; }

    /// <summary>Optional inline CSS style on the ticket root.</summary>
    public string? Style { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // --- Backwards-compatible legacy default content properties --------------------------------------------------

    public string EventTitle { get; set; } = "Arc Design Systems Summit";
    public string EventDate { get; set; } = "OCT 24 · 19:30";
    public string Venue { get; set; } = "Nordic Hall, Stage A";
    public string Seat { get; set; } = "ROW 04 · SEAT 12";
    public string StubCode { get; set; } = "ADMIT ONE · #4092";

    // --- Read-only inspection properties -------------------------------------------------------------------------

    /// <summary>Current lifecycle phase of the stub.</summary>
    public TicketTearPhase Phase => _motion.Phase;

    /// <summary>Current monotonic tear progress in [0, 1].</summary>
    public double TearProgress => _motion.Progress;

    /// <summary>Number of perforation holes ripped so far.</summary>
    public int HolesTorn => _motion.HolesTorn;

    /// <summary>Current curved flap bend angle in radians.</summary>
    public double FlapAngle => _motion.Angle;

    /// <summary>Whether the torn part of the stub is currently rendered as a curved/falling flap.</summary>
    public bool ShowsFlap => _motion.CanMove && _motion.Progress > 0.0 && _motion.Phase is not TicketTearPhase.Gone;

    /// <summary>Current effective torn state.</summary>
    public bool EffectiveIsTorn => IsTorn ?? _tornState;

    // --- Imperative API ------------------------------------------------------------------------------------------

    /// <summary>Tears the stub off from wherever the tear currently is.</summary>
    public void Tear()
    {
        if (_motion.Phase is TicketTearPhase.Ripping or TicketTearPhase.Falling or TicketTearPhase.Gone)
        {
            return;
        }
        EnsureGeometryFromElement();
        Prepare();
        _motion.Rip();
        Wake();
    }

    /// <summary>Puts a fresh stub back onto the ticket.</summary>
    public void Reset()
    {
        PerformReset();
    }

    protected override void OnUnmount()
    {
        StopTimer();
        _motion.Snap();
        ReleaseSnapshot();
    }

    // --- Motion & lifecycle internals ----------------------------------------------------------------------------

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            double dt = _hasLastClock ? (clk.Now - _lastClock).TotalSeconds : FrameDtSec;
            _lastClock = clk.Now;
            _hasLastClock = true;
            if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

            _motion.CanMove = IsFullMotion;
            bool moving = _motion.Step(dt);
            ApplyPose();
            if (moving)
            {
                ScheduleNext();
            }
        }

        ScheduleNext();
    }

    private void Prepare()
    {
        _motion.CanMove = IsFullMotion;
        if (_motion.CanMove && _snapshot is null)
        {
            TakeSnapshot();
        }
    }

    private void Wake()
    {
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            _motion.CanMove = false;
            _motion.Snap();
            StopTimer();
        }
        else
        {
            EnsureTimer();
        }
        ApplyPose();
    }

    private void BeginPull()
    {
        EnsureGeometryFromElement();
        Prepare();
        _motion.Grab();
        Wake();
    }

    private void Pull(double pullX, double pullY, double velX, double velY)
    {
        _motion.CanMove = IsFullMotion;
        _motion.Drag(pullX, pullY, velX, velY);
        Wake();
    }

    private void EndPull(double velX, double velY)
    {
        _motion.CanMove = IsFullMotion;
        _motion.Release(velX, velY);
        Wake();
    }

    private void TearFromLegacyAction()
    {
        if (_motion.Phase is TicketTearPhase.Ripping or TicketTearPhase.Falling or TicketTearPhase.Gone)
        {
            return;
        }
        EnsureGeometryFromElement();
        Prepare();
        _motion.Rip();
        Wake();

        // Backwards compatibility for callers/tests clicking the legacy action button and checking OnTorn synchronously.
        if (!_notifiedTorn)
        {
            _notifiedTorn = true;
            _tornState = true;
            if (_showLegacyFooter && !_legacyFooterTorn.Peek())
            {
                _legacyFooterTorn.Value = true;
            }
            OnIsTornChanged?.Invoke(true);
            OnTorn?.Invoke();
        }
    }

    private void PerformReset()
    {
        StopTimer();
        _held = false;
        _activePointerId = -1;
        _tornState = false;
        _notifiedTorn = false;
        bool fade = IsMounted && _geometry is not null && EffectiveMotionLevel != ArcMotionLevel.Off;
        _motion.CanMove = IsFullMotion;
        _motion.Reset(fade);
        ReleaseSnapshot();
        RestoreStubInteraction();
        if (_showLegacyFooter && _legacyFooterTorn.Peek())
        {
            _legacyFooterTorn.Value = false;
        }
        OnIsTornChanged?.Invoke(false);
        Wake();
    }

    private void OnFreed()
    {
        _tornState = true;
        if (_stubRef.Current is { } stubEl)
        {
            if (stubEl.IsFocused)
            {
                _ticketRef.Current?.Focus();
            }
            stubEl.SetStyleOverride("pointer-events", "none");
            stubEl.SetAttributeOverride("tabindex", "-1");
            stubEl.SetAttributeOverride("aria-disabled", "true");
            stubEl.SetAttributeOverride("data-dragging", "false");
        }
        Announce("Stub torn off");

        if (_showLegacyFooter && !_legacyFooterTorn.Peek())
        {
            _legacyFooterTorn.Value = true;
        }

        if (!_notifiedTorn)
        {
            _notifiedTorn = true;
            OnIsTornChanged?.Invoke(true);
            OnTorn?.Invoke();
        }
    }

    private void OnFinished()
    {
        ReleaseSnapshot();
    }

    private void RestoreStubInteraction()
    {
        if (_stubRef.Current is { } stubEl)
        {
            // Explicit values here and for the stub content: a rebuild while the stub is gone bakes its hidden state into the nodes.
            stubEl.SetStyleOverride("pointer-events", "auto");
            stubEl.SetAttributeOverride("tabindex", "0");
            stubEl.SetAttributeOverride("aria-disabled", null);
            stubEl.SetAttributeOverride("data-dragging", "false");
        }
    }

    private void Announce(string message)
    {
        if (_statusRef.Current is { } statusEl)
        {
            _statusFlip = !_statusFlip;
            string text = _statusFlip ? message : message + " ";
            statusEl.SetAttributeOverride("aria-label", text);
        }
    }

    private void TakeSnapshot()
    {
        if (_stubContentRef.Current is not { } contentEl)
        {
            return;
        }
        var rect = contentEl.GetBoundingClientRect();
        if (rect.Width < 1f || rect.Height < 1f)
        {
            return;
        }
        try
        {
            // Ensure live content is visible during isolated transparent capture.
            contentEl.SetStyleOverride("opacity", "1");
            contentEl.SetStyleOverride("clip-path", null);
            float scale = MathF.Max(2f, (Root?.Pipeline as RenderPipeline)?.Scale ?? 2f);
            _snapshot = contentEl.CaptureSubtreeSnapshot(scale: scale, clear: Color.Transparent);
        }
        catch (Exception)
        {
            ReleaseSnapshot();
        }
    }

    private void ReleaseSnapshot()
    {
        _snapshot?.Dispose();
        _snapshot = null;
    }

    private void ApplyPose()
    {
        var phase = _motion.Phase;
        bool showsFlap = ShowsFlap;

        if (_ticketRef.Current is { } ticketEl)
        {
            ticketEl.SetAttributeOverride("data-torn", EffectiveIsTorn ? "true" : "false");
            ticketEl.SetAttributeOverride("data-phase", phase.ToString().ToLowerInvariant());
        }

        if (_stubRef.Current is { } stubEl)
        {
            stubEl.SetAttributeOverride("data-dragging", _held ? "true" : "false");
        }

        if (_stubContentRef.Current is { } contentEl)
        {
            if (phase is TicketTearPhase.Gone)
            {
                contentEl.SetStyleOverride("opacity", "0");
                contentEl.SetStyleOverride("clip-path", null);
            }
            else if (showsFlap)
            {
                if (_snapshot is not null)
                {
                    // Both attached slice and bent flap are composited seamlessly in the DrawingSurfaces from _snapshot.
                    contentEl.SetStyleOverride("opacity", "0");
                    contentEl.SetStyleOverride("clip-path", null);
                }
                else if (phase is TicketTearPhase.Falling)
                {
                    contentEl.SetStyleOverride("opacity", "0");
                    contentEl.SetStyleOverride("clip-path", null);
                }
                else
                {
                    // Fallback when snapshot capture is unavailable: clip live DOM content below hinge.
                    double hinge = _geometry is { } g ? g.SnapHinge(_motion.Front) : 0.0;
                    contentEl.SetStyleOverride("opacity", "1");
                    contentEl.SetStyleOverride("clip-path", hinge > 0.0
                        ? FormattableString.Invariant($"inset({hinge:0.##}px 0px 0px 0px)")
                        : null);
                }
            }
            else if (phase is TicketTearPhase.Falling)
            {
                contentEl.SetStyleOverride("opacity", _motion.FallOpacity.ToString("0.###", CultureInfo.InvariantCulture));
                contentEl.SetStyleOverride("clip-path", null);
            }
            else
            {
                double fresh = _motion.FreshOpacity;
                contentEl.SetStyleOverride("opacity", fresh < 0.999 ? fresh.ToString("0.###", CultureInfo.InvariantCulture) : "1");
                contentEl.SetStyleOverride("clip-path", null);
            }
        }

        (_paperRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_flapRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private TicketTearGeometry EnsureGeometry(double totalWidth, double height)
    {
        double safeW = Math.Max(2.0, totalWidth);
        double safeH = Math.Max(2.0, height);
        double stubW = Math.Min(Math.Max(1.0, StubWidth), safeW);
        double bodyW = Math.Max(1.0, safeW - stubW);

        if (_geometry is null || !_geometry.Matches(
            bodyW, stubW, safeH,
            CornerRadius, NotchRadius, PerforationInset, HoleRadius, HolePitch,
            _geomRawHoleRadius, _geomRawHolePitch, _geomRawCorner, _geomRawNotch, _geomRawInset))
        {
            _geomRawCorner = CornerRadius;
            _geomRawNotch = NotchRadius;
            _geomRawInset = PerforationInset;
            _geomRawHoleRadius = HoleRadius;
            _geomRawHolePitch = HolePitch;

            _geometry = new TicketTearGeometry(bodyW, stubW, safeH, CornerRadius, NotchRadius, PerforationInset, HoleRadius, HolePitch);
            _motion.Configure(_geometry.Height, _geometry.Notch, _geometry.Holes);
            if (EffectiveIsTorn && _motion.Phase is TicketTearPhase.Attached && _motion.Progress <= 0.0)
            {
                _motion.JumpGone();
            }
            _renderer.InvalidateCache();
        }
        return _geometry;
    }

    private void EnsureGeometryFromElement()
    {
        if (_ticketRef.Current is { } el)
        {
            var rect = el.GetBoundingClientRect();
            if (rect.Width >= 2f && rect.Height >= 2f)
            {
                EnsureGeometry(rect.Width, rect.Height);
            }
        }
    }

    private TimeSpan GetEventTime(Event e)
        => e.Timestamp > TimeSpan.Zero ? e.Timestamp : (Root?.Clock?.Now ?? TimeSpan.Zero);

    // --- Painting ------------------------------------------------------------------------------------------------

    private (Color BodyBg, Color StubBg, bool IsDark) ResolvePaperColors()
    {
        var tokens = ArcThemeManager.PeekTokens();
        Color bodyBg = Background ?? tokens.SurfaceRaised;
        Color stubBg = StubBackground ?? ArcColor.LerpOklab(tokens.Foreground, tokens.Background, 0.24);
        return (bodyBg, stubBg, tokens.IsDark);
    }

    private void PaintPaper(DrawingSurfacePaintContext ctx)
    {
        var rect = ctx.ContentBox;
        if (rect.Width < 2f || rect.Height < 2f) return;

        var geometry = EnsureGeometry(rect.Width, rect.Height);
        var (bodyBg, stubBg, isDark) = ResolvePaperColors();
        _renderer.PaintPaper(
            ctx.DrawingContext,
            geometry,
            _motion,
            ShowsFlap,
            bodyBg,
            stubBg,
            BorderColor,
            BorderThickness,
            isDark,
            _snapshot);
    }

    private void PaintFlap(DrawingSurfacePaintContext ctx)
    {
        if (!ShowsFlap) return;
        var rect = ctx.ContentBox;
        if (rect.Width < 2f || rect.Height < 2f) return;

        var geometry = EnsureGeometry(rect.Width, rect.Height);
        var (_, stubBg, isDark) = ResolvePaperColors();
        _renderer.PaintFlap(
            ctx.DrawingContext,
            geometry,
            _motion,
            ShowsFlap,
            stubBg,
            BorderColor,
            BorderThickness,
            isDark,
            _snapshot);
    }

    // --- Build ---------------------------------------------------------------------------------------------------

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool hasCustomContent = (Children is { Count: > 0 }) || Body is not null || Stub is not null;
        _showLegacyFooter = ShowActionFooter ?? !hasCustomContent;

        // First-mount synchronous state initialization: starting with IsTorn = true shows no tear and raises no event.
        if (!_initialized)
        {
            _initialized = true;
            _lastControlledIsTorn = IsTorn;
            if (IsTorn == true)
            {
                _tornState = true;
                _notifiedTorn = true;
                _motion.JumpGone();
                if (_showLegacyFooter)
                {
                    _legacyFooterTorn.Value = true;
                }
            }
        }

        // React to controlled IsTorn prop changes cleanly via UseEffect (post-mount, zero per-frame rebuilds).
        UseEffect(() =>
        {
            if (IsTorn != _lastControlledIsTorn)
            {
                bool? prev = _lastControlledIsTorn;
                _lastControlledIsTorn = IsTorn;
                if (IsTorn == true)
                {
                    if (_motion.Phase is TicketTearPhase.Attached or TicketTearPhase.Held)
                    {
                        EnsureGeometryFromElement();
                        if (_geometry is null)
                        {
                            _tornState = true;
                            _motion.JumpGone();
                            ApplyPose();
                        }
                        else
                        {
                            Prepare();
                            _motion.Rip();
                            Wake();
                        }
                    }
                }
                else if (IsTorn == false && prev == true)
                {
                    PerformReset();
                }
            }
            ApplyPose();
            return null;
        }, IsTorn, StubWidth, MinHeight, CornerRadius, NotchRadius, HoleRadius, HolePitch, PerforationInset,
           Background, StubBackground, BorderColor, BorderThickness, tokens.IsDark, MotionLevel);

        Color bodyFg = Foreground ?? tokens.Foreground;
        Color stubFg = StubForeground ?? tokens.Background;
        string bodyPad = string.IsNullOrWhiteSpace(BodyPadding) ? "24px 25px" : BodyPadding;
        string stubPad = string.IsNullOrWhiteSpace(StubPadding) ? "12px 10px 12px 14px" : StubPadding;
        double minH = Math.Max(48.0, MinHeight);
        double stubW = Math.Max(32.0, StubWidth);

        bool gone = _motion.Phase is TicketTearPhase.Gone;
        bool falling = _motion.Phase is TicketTearPhase.Falling;
        bool disableStub = gone || falling;

        // Layer 1: Vector paper + real EvenOdd holes + shadows behind live content.
        var paperSurface = new DrawingSurface(PaintPaper)
        {
            Ref = _paperRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
            Style = "z-index: 0;",
        };
        paperSurface.Attributes["aria-hidden"] = "true";
        paperSurface.Attributes["data-slot"] = "arc-ticket-tear-paper";

        // Layer 2: Curved/falling flap overlay above live content (unclipped so the falling stub drops freely).
        var flapSurface = new DrawingSurface(PaintFlap)
        {
            Ref = _flapRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
            Style = "z-index: 20;",
        };
        flapSurface.Attributes["aria-hidden"] = "true";
        flapSurface.Attributes["data-slot"] = "arc-ticket-tear-flap";

        // Body content column
        NodeList bodyNodes = BuildBodyNodes(hasCustomContent);
        var bodyCol = new Div
        {
            Class = "relative z-10 flex min-w-0 flex-1 flex-col justify-center",
            Style = FormattableString.Invariant($"padding: {bodyPad}; color: {ArcSpecialParts.CssColor(bodyFg)};"),
            Children = bodyNodes,
        };
        bodyCol.Attributes["data-slot"] = "arc-ticket-tear-body";

        // Stub content wrapper (captured transparently via CaptureSubtreeSnapshot when tearing begins)
        Node stubInner = Stub ?? BuildDefaultStubNode();
        var stubContent = new Div
        {
            Ref = _stubContentRef,
            Class = "pointer-events-none flex h-full w-full flex-col items-center justify-center",
            Style = FormattableString.Invariant(
                $"padding: {stubPad}; color: {ArcSpecialParts.CssColor(stubFg)};{(gone ? " opacity: 0;" : "")}"),
            Children = [stubInner],
        };
        stubContent.Attributes["data-slot"] = "arc-ticket-tear-stub-content";

        // Interactive stub button (tab stop, pointer drag + flick, Enter/Space keyboard invoke)
        var stubBtn = new Div
        {
            Ref = _stubRef,
            TabIndex = disableStub ? -1 : 0,
            Class = "relative z-10 flex shrink-0 items-center justify-center select-none outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"width: {stubW:0.##}px;{(disableStub ? " pointer-events: none;" : "")}"),
            OnPointerDown = OnStubPointerDown,
            OnPointerMove = OnStubPointerMove,
            OnPointerUp = OnStubPointerUp,
            OnPointerCancel = OnStubPointerCancel,
            OnKeyDown = OnStubKeyDown,
            Children = [stubContent],
        };
        stubBtn.Attributes["role"] = "button";
        stubBtn.Attributes["aria-label"] = Label;
        stubBtn.Attributes["data-slot"] = "arc-ticket-tear-stub";
        stubBtn.Attributes["data-dragging"] = _held ? "true" : "false";
        if (disableStub)
        {
            stubBtn.Attributes["aria-disabled"] = "true";
        }

        // Visually-hidden polite live status region for screen readers
        var statusRegion = new Div
        {
            Ref = _statusRef,
            Class = "pointer-events-none absolute overflow-hidden",
            Style = "left: 0; top: 0; width: 1px; height: 1px; opacity: 0;",
        };
        statusRegion.Attributes["role"] = "status";
        statusRegion.Attributes["aria-live"] = "polite";
        statusRegion.Attributes["data-slot"] = "arc-ticket-tear-status";

        var ticketStyle = new StringBuilder();
        ticketStyle.Append(FormattableString.Invariant($"min-height: {minH:0.##}px; overflow: visible;"));
        if (!string.IsNullOrWhiteSpace(Style) && !_showLegacyFooter)
        {
            ticketStyle.Append(' ');
            ticketStyle.Append(Style);
        }

        var ticketRow = new Div
        {
            Ref = _ticketRef,
            TabIndex = -1,
            Class = "relative flex w-full items-stretch outline-none",
            Style = ticketStyle.ToString(),
            Children = [paperSurface, bodyCol, stubBtn, flapSurface, statusRegion],
        };
        ticketRow.Attributes["role"] = "group";
        ticketRow.Attributes["data-torn"] = EffectiveIsTorn ? "true" : "false";
        ticketRow.Attributes["data-phase"] = _motion.Phase.ToString().ToLowerInvariant();

        if (!_showLegacyFooter)
        {
            return ArcSpecialParts.Style(ticketRow, "arc-ticket-tear", "w-full", Class, Rest);
        }

        // Legacy convenience wrapper (ONLY used when instantiated with zero custom Children/Body/Stub).
        bool legacyTorn = IsTorn ?? _legacyFooterTorn.Value;
        var actionBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1.5 rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                if (legacyTorn) Reset();
                else TearFromLegacyAction();
            },
            Children =
            [
                ArcSpecialParts.Glyph(legacyTorn ? ArcIcons.RotateCcw : ArcIcons.Zap, "size-3.5 text-accent"),
                new UIText(legacyTorn ? "Restore ticket" : "Tear stub"),
            ],
        };
        actionBtn.Attributes["type"] = "button";
        actionBtn.Attributes["data-slot"] = "arc-ticket-tear-action";

        var wrapper = new Div
        {
            Style = string.IsNullOrWhiteSpace(Style) ? "overflow: visible;" : "overflow: visible; " + Style,
            Children =
            [
                ticketRow,
                new Div
                {
                    Class = "flex items-center justify-between gap-2 pt-1",
                    Children =
                    [
                        new UIText(legacyTorn ? "Ticket torn — entry validated." : "Drag the stub down or right along the perforation.")
                        {
                            Class = "text-xs text-muted",
                        },
                        actionBtn,
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            wrapper,
            "arc-ticket-tear",
            "flex w-full max-w-lg flex-col gap-3",
            Class,
            Rest);
    }

    private NodeList BuildBodyNodes(bool hasCustomContent)
    {
        if (Children is { Count: > 0 }) return Children;
        if (Body is not null) return [Body];
        if (hasCustomContent) return new NodeList();

        return
        [
            new Div
            {
                Class = "flex flex-col gap-1.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-4 text-secondary shrink-0"),
                            new UIText(EventDate) { Class = "text-xs text-secondary" },
                        ],
                    },
                    new UIText(EventTitle) { Class = "text-xl font-semibold tracking-tight leading-tight" },
                    new UIText(Venue) { Class = "text-xs text-secondary" },
                    new Div { Style = "height: 1px; border-top: 1px dashed var(--arc-border-strong); margin: 6px 0;" },
                    new UIText(Seat) { Class = "text-[11px] font-mono font-medium tracking-wider text-muted" },
                ],
            },
        ];
    }

    private Node BuildDefaultStubNode()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-1.5 text-center",
            Children =
            [
                new UIText("Admit one") { Class = "text-[11px] opacity-75" },
                new UIText(StubCode) { Class = "text-xs font-semibold tracking-wide text-center" },
            ],
        };
    }

    // --- Pointer & Keyboard Event Handlers -----------------------------------------------------------------------

    private void OnStubPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left && e.Button != PointerButtons.None)
        {
            return;
        }
        if (_motion.Phase is TicketTearPhase.Ripping or TicketTearPhase.Falling or TicketTearPhase.Gone)
        {
            return;
        }
        _stubRef.Current?.Focus();
        _held = true;
        _activePointerId = e.PointerId;
        _pressedAt = e.Position;
        _velocity.Reset();
        _velocity.AddSample(_pressedAt, GetEventTime(e));
        _stubRef.Current?.SetPointerCapture(e.PointerId);
        BeginPull();
        e.PreventDefault();
    }

    private void OnStubPointerMove(PointerEvent e)
    {
        if (!_held || e.PointerId != _activePointerId)
        {
            return;
        }
        TimeSpan time = GetEventTime(e);
        _velocity.AddSample(e.Position, time);
        var (vx, vy) = _velocity.GetVelocity(time);
        Pull(e.Position.X - _pressedAt.X, e.Position.Y - _pressedAt.Y, vx, vy);
    }

    private void OnStubPointerUp(PointerEvent e)
    {
        if (!_held || e.PointerId != _activePointerId)
        {
            return;
        }
        _held = false;
        _activePointerId = -1;
        _stubRef.Current?.ReleasePointerCapture(e.PointerId);
        var (vx, vy) = _velocity.GetVelocity(GetEventTime(e));
        EndPull(vx, vy);
    }

    private void OnStubPointerCancel(PointerEvent e)
    {
        if (!_held || e.PointerId != _activePointerId)
        {
            return;
        }
        _held = false;
        _activePointerId = -1;
        _stubRef.Current?.ReleasePointerCapture(e.PointerId);
        EndPull(0.0, 0.0);
    }

    private void OnStubKeyDown(KeyEvent e)
    {
        if (e.Modifiers == KeyModifiers.None
            && (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal)))
        {
            e.PreventDefault();
            Tear();
        }
    }
}
