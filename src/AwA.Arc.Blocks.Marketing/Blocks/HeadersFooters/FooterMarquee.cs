// Ported from Arc's footer-marquee block (MIT).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Headquarters location and time zone shown with a live local clock in <see cref="FooterMarquee"/>.</summary>
public sealed record FooterMarqueeLocation(string City, string TimeZoneId);

/// <summary>One navigation link inside <see cref="FooterMarquee"/>.</summary>
public sealed record FooterMarqueeLink(string Label, string? Href = null, string? Badge = null, bool IsExternal = false);

/// <summary>One titled column of links inside <see cref="FooterMarquee"/>.</summary>
public sealed record FooterMarqueeColumn(string Title, IReadOnlyList<FooterMarqueeLink> Links);

/// <summary>Navigation event emitted when a link inside <see cref="FooterMarquee"/> is clicked.</summary>
public sealed record FooterMarqueeNavigateEventArgs(FooterMarqueeLink Link, string Section);

/// <summary>
/// Faithful editorial marketing footer with kinetic wordmark marquee matching official <c>FooterMarquee</c>:
/// brand intro with concave 4-point star, tagline, and live headquarters local clock (<c>Zurich · HH:mm</c>),
/// 4 responsive link columns with badges and external arrows, legal &amp; utility bar (Pause/Play + Back to top),
/// and a full-bleed zero-allocation <see cref="DrawingSurface"/> wordmark strip featuring cached <see cref="TextLayout"/>s,
/// rotating concave editorial star separators (<c>0.008 rad/px</c>), fine-pointer hover slowdown (<c>0.18×</c>),
/// 1:1 horizontal pointer drag &amp; momentum fling (<c>τ=0.55s</c>, up to <c>3600 px/s</c>), wheel scroll boost
/// (<c>k=180, c=26</c>), and velocity-coupled dynamic horizontal skew (<c>k=220, c=26</c>, ±12°).
/// Below <see cref="ArcMotionLevel.Full"/>, renders one centered upright wordmark with zero idle timers.
/// </summary>
public sealed partial class FooterMarquee : Component
{
    private const double HoverEnterTau = 0.16;
    private const double HoverExitTau = 0.22;
    private const double ScrollTargetDecayTau = 0.14;
    private const double FlingDecayTau = 0.55;
    private const double DragVelocityDecayTau = 0.08;
    private const double ScrollImpulseGain = 6.0;
    private const double MaxScrollVelocity = 2600.0;
    private const double MaxFlingVelocity = 3600.0;
    private const double SkewPerPixelPerSecond = 0.012;
    private const double StarRotationPerPixel = 0.008;
    private const double MinDisplayFontSize = 56.0;
    private const double MaxDisplayFontSize = 168.0;

    private static readonly SpringSpec s_scrollSpring = SpringSpec.FromPhysical(180, 26);
    private static readonly SpringSpec s_skewSpring = SpringSpec.FromPhysical(220, 26);
    private static readonly string[] s_displayFonts = ["-apple-system", "SF Pro Display", "Inter", "Segoe UI", "Helvetica Neue", "Arial", "sans-serif"];
    private static readonly VectorPath s_unitStarPath = BuildUnitStarPath();

    private static VectorPath BuildUnitStarPath()
    {
        // Unit-radius concave 4-point editorial star centered at origin
        var pb = new PathBuilder();
        pb.MoveTo(new Point(0f, -1f));
        pb.CubicTo(new Point(0.14f, -0.34f), new Point(0.34f, -0.14f), new Point(1f, 0f));
        pb.CubicTo(new Point(0.34f, 0.14f), new Point(0.14f, 0.34f), new Point(0f, 1f));
        pb.CubicTo(new Point(-0.14f, 0.34f), new Point(-0.34f, 0.14f), new Point(-1f, 0f));
        pb.CubicTo(new Point(-0.34f, -0.14f), new Point(-0.14f, -0.34f), new Point(0f, -1f));
        pb.Close();
        return pb.ToPath();
    }

    private readonly State<bool> _isPaused = new(false);
    private readonly State<string> _clockLabel = new("");

    private readonly Ref<Element> _stripRef = new();
    private Action<DrawingSurfacePaintContext>? _stripPaintDelegate;

    // Cached strip TextLayouts (0 B/frame during 60-120Hz paint!)
    private TextEngine? _lastTextEngine;
    private string? _cachedWordmark;
    private string? _cachedSeparator;
    private float _cachedFontSize = -1f;
    private TextLayout? _wordLayout;
    private TextLayout? _sepLayout;
    private double _wordW;
    private double _wordH;
    private double _sepGap;
    private double _starRadius;
    private double _unitWidth;
    private bool _useStarSep = true;

    // Kinetic strip physics state
    private double _position;
    private double _cruiseDirection = -1.0;
    private double _hoverFactor = 1.0;
    private double _scrollTargetVelocity;
    private double _scrollVelocity;
    private double _scrollAccel;
    private double _flingVelocity;
    private double _dragVelocity;
    private double _skewDegrees;
    private double _skewVelocity;
    private double _starAngle;

    private bool _isHovered;
    private bool _isDragging;
    private double _lastDragX;
    private DateTime _lastDragUtc;

    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private bool _readyFired;

    internal int BuildCount { get; private set; }
    internal int StripPaintCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public string Wordmark { get; set; } = "Northwind";
    public string? Tagline { get; set; } = "Operations software for teams that move physical things.";
    public string Company { get; set; } = "Northwind Labs";
    public int? Year { get; set; }
    public FooterMarqueeLocation? Location { get; set; } = DefaultLocation;
    public IReadOnlyList<FooterMarqueeColumn>? Columns { get; set; }
    public IReadOnlyList<FooterMarqueeLink>? LegalLinks { get; set; }
    public string? SeparatorText { get; set; } = "✦";
    public double BaseSpeed { get; set; } = 68.0;
    public double HoverSpeedFactor { get; set; } = 0.18;
    public double MaxSkewDegrees { get; set; } = 12.0;
    public double ScrollBoost { get; set; } = 1.8;
    public bool IsDraggable { get; set; } = true;
    public bool IsBackToTopVisible { get; set; } = true;
    public bool ShowTopBorder { get; set; } = true;
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<FooterMarqueeNavigateEventArgs>? OnNavigate { get; set; }
    public Action? OnBackToTop { get; set; }
    public Action<FooterMarquee>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public bool IsPaused => _isPaused.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    /// <summary>Toggles strip cruise motion on/off.</summary>
    public void TogglePause()
    {
        bool next = !_isPaused.Peek();
        _isPaused.Value = next;
        if (!next && Animates) EnsureAnimationLoop();
        else if (next && Math.Abs(_flingVelocity) < 1 && Math.Abs(_skewDegrees) < 0.05) StopAnimationLoop();
    }

    /// <summary>Applies a vertical scroll delta impulse into marquee speed and dynamic skew.</summary>
    public void ApplyScrollDelta(double deltaY)
    {
        if (!Animates || ScrollBoost <= 0 || Math.Abs(deltaY) < 0.1) return;
        double impulse = -deltaY * ScrollImpulseGain * ScrollBoost;
        _scrollTargetVelocity = Math.Clamp(_scrollTargetVelocity + impulse, -MaxScrollVelocity, MaxScrollVelocity);
        EnsureAnimationLoop();
    }

    protected override void OnMount()
    {
        base.OnMount();
        RefreshLocalClock();
        if (Animates && !_isPaused.Peek()) EnsureAnimationLoop();
        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        base.OnUnmount();
    }

    private void RefreshLocalClock()
    {
        if (Location is not { } loc)
        {
            _clockLabel.Value = "";
            return;
        }
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(loc.TimeZoneId);
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            _clockLabel.Value = $"{loc.City} · {local:HH:mm}";
        }
        catch
        {
            _clockLabel.Value = $"{loc.City} · {DateTime.UtcNow:HH:mm} UTC";
        }
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) { InvalidateStrip(); return; }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(SiteMotion.FrameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;
        if (!Animates)
        {
            _skewDegrees = 0;
            _skewVelocity = 0;
            _flingVelocity = 0;
            _scrollVelocity = 0;
            InvalidateStrip();
            return;
        }

        const double dt = 1.0 / 60.0;
        bool paused = _isPaused.Peek();

        // Smooth hover speed factor
        double targetHover = _isHovered ? Math.Clamp(HoverSpeedFactor, 0.0, 1.0) : 1.0;
        _hoverFactor = SiteMotion.Approach(_hoverFactor, targetHover, _isHovered ? HoverEnterTau : HoverExitTau, dt, 0.002);

        // Exponential decay of scroll impulse target & closed-form spring velocity tracking
        _scrollTargetVelocity = SiteMotion.Approach(_scrollTargetVelocity, 0.0, ScrollTargetDecayTau, dt, 0.5);
        var (svDisp, svVel) = SpringSolver.Evaluate(s_scrollSpring, _scrollVelocity - _scrollTargetVelocity, _scrollAccel, dt);
        _scrollVelocity = _scrollTargetVelocity + svDisp;
        _scrollAccel = svVel;
        if (Math.Abs(_scrollVelocity) < 0.25 && Math.Abs(_scrollTargetVelocity) < 0.25 && Math.Abs(_scrollAccel) < 1.0)
        {
            _scrollVelocity = 0;
            _scrollAccel = 0;
        }

        // Exponential decay of pointer fling velocity
        if (!_isDragging)
        {
            _flingVelocity = SiteMotion.Approach(_flingVelocity, 0.0, FlingDecayTau, dt, 1.0);
            _dragVelocity = SiteMotion.Approach(_dragVelocity, 0.0, DragVelocityDecayTau, dt, 1.0);
        }

        double cruise = paused || _isDragging ? 0.0 : _cruiseDirection * Math.Max(0, BaseSpeed) * _hoverFactor;
        double velocity = _isDragging ? _dragVelocity : (cruise + _scrollVelocity + _flingVelocity);

        if (!_isDragging)
        {
            double delta = velocity * dt;
            _position += delta;
            _starAngle += delta * StarRotationPerPixel;
            WrapPosition();
        }

        // Dynamic velocity-coupled horizontal skew
        double targetSkew = Math.Clamp(-velocity * SkewPerPixelPerSecond, -MaxSkewDegrees, MaxSkewDegrees);
        var (skDisp, skVel) = SpringSolver.Evaluate(s_skewSpring, _skewDegrees - targetSkew, _skewVelocity, dt);
        _skewDegrees = targetSkew + skDisp;
        _skewVelocity = skVel;
        if (Math.Abs(_skewDegrees - targetSkew) < 0.01 && Math.Abs(_skewVelocity) < 0.05)
        {
            _skewDegrees = targetSkew;
            _skewVelocity = 0;
        }

        InvalidateStrip();

        bool keepRunning = !paused || _isDragging
            || Math.Abs(_flingVelocity) > 1.0
            || Math.Abs(_scrollVelocity) > 0.5
            || Math.Abs(_skewDegrees) > 0.02
            || Math.Abs(_skewVelocity) > 0.05;
        if (keepRunning) EnsureAnimationLoop();
    }

    private void WrapPosition()
    {
        if (_unitWidth <= 1.0) return;
        _position %= _unitWidth;
        if (_position > 0) _position -= _unitWidth;
    }

    private void InvalidateStrip() => (_stripRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void EnsureStripLayouts(TextEngine? te, float width, bool isStatic)
    {
        if (te is null) return;
        string word = string.IsNullOrWhiteSpace(Wordmark) ? "Northwind" : Wordmark;
        string sep = SeparatorText ?? "✦";
        float fontSize = (float)Math.Clamp(width * 0.145, MinDisplayFontSize, MaxDisplayFontSize);
        if (isStatic) fontSize = MathF.Min(fontSize, MathF.Max(36f, (width - 48f) / MathF.Max(3f, word.Length * 0.62f)));
        fontSize = MathF.Round(fontSize);

        if (ReferenceEquals(_lastTextEngine, te)
            && string.Equals(_cachedWordmark, word, StringComparison.Ordinal)
            && string.Equals(_cachedSeparator, sep, StringComparison.Ordinal)
            && MathF.Abs(_cachedFontSize - fontSize) < 0.5f
            && _wordLayout is not null)
        {
            return;
        }

        _lastTextEngine = te;
        _cachedWordmark = word;
        _cachedSeparator = sep;
        _cachedFontSize = fontSize;

        var wordStyle = new TextStyle
        {
            FontFamilies = s_displayFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.SemiBold,
            LetterSpacing = -fontSize * 0.035f,
            Color = Color.Black,
        };
        _wordLayout = te.CreateLayout(word, new ParagraphStyle { TextStyle = wordStyle, MaxLines = 1 }, float.PositiveInfinity);
        _wordW = _wordLayout.Width;
        _wordH = _wordLayout.Height;

        _useStarSep = string.IsNullOrWhiteSpace(sep) || sep.Trim() == "✦";
        _sepGap = fontSize * 0.42;
        if (_useStarSep)
        {
            _sepLayout = null;
            _starRadius = fontSize * 0.24;
            _unitWidth = _wordW + _sepGap * 2.0 + _starRadius * 2.0;
        }
        else
        {
            var sepStyle = new TextStyle
            {
                FontFamilies = s_displayFonts,
                FontSize = fontSize * 0.72f,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
            };
            _sepLayout = te.CreateLayout(sep, new ParagraphStyle { TextStyle = sepStyle, MaxLines = 1 }, float.PositiveInfinity);
            _unitWidth = _wordW + _sepGap * 2.0 + _sepLayout.Width;
        }
        WrapPosition();
    }

    private void PaintStrip(DrawingSurfacePaintContext ctx)
    {
        StripPaintCount++;
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 2f || bounds.Height <= 2f) return;

        var tokens = ArcThemeManager.PeekTokens();
        bool isStatic = !Animates;
        EnsureStripLayouts(ctx.TextEngine, bounds.Width, isStatic);
        if (_wordLayout is null) return;

        var wordPaint = new Paint(tokens.Foreground);
        var sepColor = tokens.TextMuted;

        if (isStatic)
        {
            float sx = bounds.Left + (bounds.Width - (float)_wordW) * 0.5f;
            float sy = bounds.Top + (bounds.Height - (float)_wordH) * 0.5f;
            _wordLayout.Paint(dc, new Point(sx, sy), wordPaint);
            return;
        }

        dc.Save();
        dc.ClipRect(bounds);

        float skewMargin = 4f;
        if (Math.Abs(_skewDegrees) > 0.02)
        {
            float skewRad = (float)(_skewDegrees * Math.PI / 180.0);
            var center = new Vector2(bounds.Left + bounds.Width * 0.5f, bounds.Top + bounds.Height * 0.5f);
            dc.Transform(Matrix3x2.CreateSkew(skewRad, 0f, center));
            skewMargin = MathF.Abs(MathF.Tan(skewRad)) * bounds.Height * 0.5f + 4f;
        }

        float textY = bounds.Top + (bounds.Height - (float)_wordH) * 0.5f;
        float midY = bounds.Top + bounds.Height * 0.5f;
        double unit = Math.Max(40.0, _unitWidth);
        double visLeft = bounds.Left - skewMargin;
        double visRight = bounds.Right + skewMargin;
        double startX = bounds.Left + _position;
        while (startX > visLeft) startX -= unit;
        while (startX + unit < visLeft) startX += unit;

        if (_useStarSep)
        {
            float r = (float)_starRadius;
            float cosR = MathF.Cos((float)_starAngle) * r;
            float sinR = MathF.Sin((float)_starAngle) * r;
            var starXf = new Matrix3x2(cosR, sinR, -sinR, cosR, 0f, midY);
            double starOffset = _wordW + _sepGap + _starRadius;

            for (double x = startX; x < visRight; x += unit)
            {
                if (x + _wordW > visLeft)
                    _wordLayout.Paint(dc, new Point((float)x, textY), wordPaint);

                float starCx = (float)(x + starOffset);
                if (starCx + r > visLeft && starCx - r < visRight)
                {
                    starXf.M31 = starCx;
                    dc.Save();
                    dc.Transform(starXf);
                    dc.FillPath(s_unitStarPath, sepColor);
                    dc.Restore();
                }
            }
        }
        else if (_sepLayout is not null)
        {
            var sepPaint = new Paint(sepColor);
            float sepY = bounds.Top + (bounds.Height - _sepLayout.Height) * 0.5f;
            double sepOffset = _wordW + _sepGap;
            for (double x = startX; x < visRight; x += unit)
            {
                if (x + _wordW > visLeft)
                    _wordLayout.Paint(dc, new Point((float)x, textY), wordPaint);
                float sepX = (float)(x + sepOffset);
                if (sepX + _sepLayout.Width > visLeft && sepX < visRight)
                    _sepLayout.Paint(dc, new Point(sepX, sepY), sepPaint);
            }
        }
        else
        {
            for (double x = startX; x < visRight; x += unit)
                _wordLayout.Paint(dc, new Point((float)x, textY), wordPaint);
        }

        dc.Restore();
    }

    // ---- Pointer Drag & Fling + Hover + Wheel ----

    private void OnStripPointerEnter(PointerEvent e)
    {
        _isHovered = true;
        if (Animates && !_isPaused.Peek()) EnsureAnimationLoop();
    }

    private void OnStripPointerLeave(PointerEvent e)
    {
        _isHovered = false;
        if (_isDragging) EndDrag();
        if (Animates && !_isPaused.Peek()) EnsureAnimationLoop();
    }

    private void OnStripPointerDown(PointerEvent e)
    {
        if (!IsDraggable || !Animates) return;
        _isDragging = true;
        _lastDragX = e.Position.X;
        _lastDragUtc = DateTime.UtcNow;
        _dragVelocity = 0;
        _flingVelocity = 0;
        EnsureAnimationLoop();
    }

    private void OnStripPointerMove(PointerEvent e)
    {
        if (!_isDragging) return;
        var now = DateTime.UtcNow;
        double dt = Math.Clamp((now - _lastDragUtc).TotalSeconds, 0.004, 0.05);
        double dx = e.Position.X - _lastDragX;
        _lastDragX = e.Position.X;
        _lastDragUtc = now;

        _position += dx;
        _starAngle += dx * StarRotationPerPixel;
        WrapPosition();
        _dragVelocity = _dragVelocity * 0.45 + (dx / dt) * 0.55;
        InvalidateStrip();
    }

    private void OnStripPointerUp(PointerEvent e)
    {
        if (!_isDragging) return;
        EndDrag();
    }

    private void EndDrag()
    {
        _isDragging = false;
        double v = Math.Clamp(_dragVelocity, -MaxFlingVelocity, MaxFlingVelocity);
        if (Math.Abs(v) > 40.0)
        {
            _flingVelocity = v;
            _cruiseDirection = v >= 0 ? 1.0 : -1.0;
        }
        EnsureAnimationLoop();
    }

    private void OnStripWheel(WheelEvent e)
    {
        if (!Animates || ScrollBoost <= 0) return;
        ApplyScrollDelta(e.DeltaY);
    }

    // ---- Build ----

    private IReadOnlyList<FooterMarqueeColumn> EffectiveColumns() =>
        Columns is { Count: > 0 } custom ? custom : DefaultColumns;

    private IReadOnlyList<FooterMarqueeLink> EffectiveLegal() =>
        LegalLinks is { Count: > 0 } custom ? custom : DefaultLegalLinks;

    private Node BuildLinkButton(FooterMarqueeLink link, string section)
    {
        var kids = new NodeList { new UIText(link.Label) };
        if (!string.IsNullOrEmpty(link.Badge))
        {
            kids.Add(new Span
            {
                Class = "ml-1.5 rounded-full bg-surface-muted border border-border px-1.5 py-[1px] text-[10.5px] font-medium text-secondary",
                Children = [new UIText(link.Badge)],
            });
        }
        if (link.IsExternal)
        {
            kids.Add(BlockParts.Glyph(SiteArtwork.ArrowUpRightSvg, "size-[13px] text-muted ml-0.5 shrink-0"));
        }

        var btn = new UIButton
        {
            Class = "border-0 bg-transparent inline-flex items-center gap-0.5 py-0.5 text-[13.5px] text-secondary hover:text-foreground cursor-pointer transition-colors",
            OnClick = _ => OnNavigate?.Invoke(new FooterMarqueeNavigateEventArgs(link, section)),
            Children = kids,
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    protected override Node Build()
    {
        BuildCount++;
        bool paused = _isPaused.Value;
        string clockText = _clockLabel.Value;
        int year = Year ?? DateTime.Now.Year;
        string copyright = $"© {year} {Company}";

        // Top-left brand intro
        var introKids = new NodeList
        {
            new Div
            {
                Class = "inline-flex items-center gap-2 text-[15px] font-medium text-foreground",
                Children =
                [
                    BlockParts.Glyph(SiteArtwork.EditorialStarSvg, "size-4 text-foreground shrink-0"),
                    new UIText(Wordmark) { Class = "font-medium tracking-tight text-foreground" },
                ],
            },
        };
        if (!string.IsNullOrEmpty(Tagline))
            introKids.Add(new UIText(Tagline) { Class = "max-w-[290px] text-[13.5px] leading-relaxed text-secondary" });
        if (!string.IsNullOrEmpty(clockText))
        {
            introKids.Add(new Div
            {
                Class = "mt-1 inline-flex items-center gap-2 text-xs text-muted tabular-nums",
                Children =
                [
                    new Div { Class = "size-1.5 rounded-full bg-success" },
                    new UIText(clockText),
                ],
            });
        }

        // Top-right 4 columns
        var cols = EffectiveColumns();
        var colNodes = new NodeList(cols.Count);
        for (int c = 0; c < cols.Count; c++)
        {
            var col = cols[c];
            var linkNodes = new NodeList(col.Links.Count);
            for (int li = 0; li < col.Links.Count; li++)
                linkNodes.Add(BuildLinkButton(col.Links[li], col.Title));

            colNodes.Add(new Div
            {
                Class = "flex flex-col",
                Children =
                [
                    new UIText(col.Title) { Class = "text-[13.5px] font-medium text-foreground mb-3" },
                    new Div { Class = "flex flex-col gap-2 items-start", Children = linkNodes },
                ],
            });
        }

        // Legal links + utility buttons
        var legal = EffectiveLegal();
        var legalNodes = new NodeList(legal.Count);
        for (int i = 0; i < legal.Count; i++)
            legalNodes.Add(BuildLinkButton(legal[i], "Legal"));

        var utilityKids = new NodeList();
        if (Animates)
        {
            var pauseBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 h-8 px-3 rounded-full border border-border bg-surface text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ => TogglePause(),
                Children =
                [
                    BlockParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3"),
                    new UIText(paused ? "Resume" : "Pause"),
                ],
            };
            pauseBtn.Attributes["type"] = "button";
            utilityKids.Add(pauseBtn);
        }
        if (IsBackToTopVisible)
        {
            var topBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 h-8 px-3 rounded-full border border-border bg-surface text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ => OnBackToTop?.Invoke(),
                Children =
                [
                    new UIText("Back to top"),
                    BlockParts.Glyph(SiteArtwork.ArrowUpSvg, "size-3"),
                ],
            };
            topBtn.Attributes["type"] = "button";
            utilityKids.Add(topBtn);
        }

        // Full-bleed kinetic wordmark strip
        _stripPaintDelegate ??= PaintStrip;
        var stripSurface = new DrawingSurface(_stripPaintDelegate)
        {
            Ref = _stripRef,
            ClipToBounds = true,
            Class = IsDraggable && Animates
                ? "w-full h-full block cursor-grab active:cursor-grabbing select-none"
                : "w-full h-full block select-none",
            OnPointerEnter = OnStripPointerEnter,
            OnPointerLeave = OnStripPointerLeave,
            OnPointerDown = OnStripPointerDown,
            OnPointerMove = OnStripPointerMove,
            OnPointerUp = OnStripPointerUp,
            OnWheel = OnStripWheel,
        };

        var root = new Div
        {
            Class = BlockParts.Cn(
                "w-full bg-background flex flex-col overflow-hidden",
                ShowTopBorder ? "border-t border-border" : "",
                Class),
            Children =
            [
                // Editorial top grid
                new Div
                {
                    Class = CompactLayout
                        ? "px-4 pt-10 pb-8 flex flex-col gap-10"
                        : "px-6 pt-12 pb-10 grid grid-cols-[minmax(0,260px)_1fr] gap-12 items-start",
                    Children =
                    [
                        new Div { Class = "flex flex-col gap-3", Children = introKids },
                        new Div
                        {
                            Class = CompactLayout ? "grid grid-cols-2 gap-x-4 gap-y-8" : "grid grid-cols-4 gap-6",
                            Children = colNodes,
                        },
                    ],
                },
                // Legal + utility row
                new Div
                {
                    Class = CompactLayout
                        ? "mx-4 py-5 border-t border-border-subtle flex flex-col items-start gap-3"
                        : "mx-6 py-5 border-t border-border-subtle flex flex-wrap items-center justify-between gap-x-6 gap-y-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-x-5 gap-y-2",
                            Children =
                            [
                                new UIText(copyright) { Class = "text-[13px] text-muted" },
                                new Div { Class = "flex flex-wrap items-center gap-x-4 gap-y-1", Children = legalNodes },
                            ],
                        },
                        new Div { Class = "flex items-center gap-2", Children = utilityKids },
                    ],
                },
                // Full-bleed kinetic wordmark strip
                new Div
                {
                    Class = CompactLayout
                        ? "w-full h-[108px] border-t border-border-subtle bg-background overflow-hidden"
                        : "w-full h-[172px] border-t border-border-subtle bg-background overflow-hidden",
                    Children = [stripSurface],
                },
            ],
        };
        root.Attributes["data-slot"] = "arc-block-footer-marquee";
        if (Rest is not null) foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        return root;
    }

    public static FooterMarqueeLocation DefaultLocation { get; } = new("Zurich", "Europe/Zurich");

    public static IReadOnlyList<FooterMarqueeColumn> DefaultColumns { get; } =
    [
        new("Product",
        [
            new("Dispatch", "/dispatch"),
            new("Inventory", "/inventory"),
            new("Routes", "/routes", Badge: "New"),
            new("Integrations", "/integrations"),
            new("Changelog", "/changelog"),
        ]),
        new("Solutions",
        [
            new("Warehousing", "/solutions/warehousing"),
            new("Cold chain", "/solutions/cold-chain"),
            new("Field fleet", "/solutions/field-fleet"),
            new("Customs", "/solutions/customs"),
        ]),
        new("Resources",
        [
            new("Documentation", "/docs"),
            new("API reference", "/docs/api"),
            new("System guides", "/guides"),
            new("Status", "https://status.northwind.example", IsExternal: true),
        ]),
        new("Company",
        [
            new("About", "/about"),
            new("Customers", "/customers"),
            new("Careers", "/careers", Badge: "Hiring"),
            new("Partner portal", "https://partners.northwind.example", IsExternal: true),
            new("Contact", "/contact"),
        ]),
    ];

    public static IReadOnlyList<FooterMarqueeLink> DefaultLegalLinks { get; } =
    [
        new("Privacy", "/privacy"),
        new("Terms", "/terms"),
        new("Security", "/security"),
        new("Cookies", "/cookies"),
    ];
}
