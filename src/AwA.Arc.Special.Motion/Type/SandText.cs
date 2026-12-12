using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>How a <see cref="SandText"/> was set off in earlier versions (see <see cref="SandText.Trigger"/>).</summary>
public enum SandTextTrigger
{
    /// <summary>The pointer does nothing; only code moves the sand.</summary>
    None,

    /// <summary>The pointer digs (formerly: a click toggled the text).</summary>
    Click,

    /// <summary>The pointer digs (formerly: hovering blew the text away).</summary>
    Hover,
}

/// <summary>The way the wind blew the grains of a <see cref="SandText"/> in earlier versions; retained for compatibility.</summary>
public enum SandTextDrift
{
    /// <summary>Grains blew to the right.</summary>
    Right,

    /// <summary>Grains blew to the left.</summary>
    Left,

    /// <summary>Grains rose.</summary>
    Up,

    /// <summary>Grains dispersed radially.</summary>
    Radial,
}

/// <summary>
/// Large display text drawn as real granular sand (1:1 port of <c>TKCode.Arc.SandText</c>).
/// <para>
/// Real OpenType / TrueType glyph outlines are sampled at 4×4 supersampling into a cellular grid of
/// <see cref="GrainSize"/> px sand grains. Grains pour in from above and fill each letter from the bottom up;
/// sweeping the pointer digs through the letters and flings grains that fly with pointer velocity and tumble into
/// 45° dunes; once nobody digs for ~0.68 s the letters automatically heal by pouring back in while spilled sand
/// fades away. Changing <see cref="Text"/> collapses the old letters into tumbling dunes while the new word pours in.
/// </para>
/// <para>
/// Under reduced motion the letters are always formed immediately, word and dissolve changes apply at once, and
/// pointer digging is disabled. All animation frames render into a single reused premultiplied <see cref="Bitmap"/>
/// blitted via <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero DOM rebuilds.
/// </para>
/// </summary>
public sealed partial class SandText : Component
{
    /// <summary>The box is this many em tall (room for dunes/piles under the letters).</summary>
    internal const double BoxHeightEm = 1.55;

    /// <summary>The alphabetic baseline sits this many em above the bottom of the sand.</summary>
    internal const double BaselineFromBottomEm = 0.515;

    /// <summary>Text wider than this share of the width is shrunk to it.</summary>
    internal const double FitShare = 0.94;

    /// <summary>Letter spacing of the sand letters, in em.</summary>
    internal const double TrackingEm = -0.03;

    /// <summary>A word with descenders sits higher by this share of its deepest descender.</summary>
    internal const double DescentLift = 1.0 / 3.0;

    /// <summary>A cell joins a letter when at least this many of its 16 sample points lie inside a glyph (a quarter).</summary>
    internal const int CoverageSamples = 4;

    /// <summary>Default letter size when <see cref="FontSizeRatio"/> is 0 (matches <c>SandTextToken.DefaultFontSize</c>).</summary>
    public const double DefaultFontSize = 52.0;

    private const double FrameSeconds = 1.0 / 60.0;
    private const int MaxStepsPerFrame = 4;
    private const double PointerVelocityWindowMs = 100.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    private readonly SandTextField _field = new();
    private readonly SandTextGlyphSampler _sampler = new();
    private readonly uint[] _colors = new uint[256];
    private readonly (byte R, byte G, byte B)[] _paletteRgb = new (byte, byte, byte)[SandTextField.MaxPalette];
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _canvasRef = new();
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureSurface;
    private readonly Action<DrawingSurfacePaintContext> _paintSurface;
    private readonly Action<Rect, float> _onContentBoxChanged;

    private uint[] _pixels = [];
    private bool[] _mask = [];
    private Bitmap? _bitmap;

    private double _grain = 2.0;
    private Size _gridSize;
    private Point _gridOrigin;
    private Size _lastContentSize;
    private TextEngine? _lastTextEngine;
    private bool _gridBuilt;
    private bool _textDirty;
    private bool _colorsDirty = true;
    private bool _unmounted;

    // Imperative uncontrolled dissolve state (never mutates State<T> so animation triggers 0 DOM rebuilds).
    private bool _uncontrolledDissolved;
    private bool? _lastControlledDissolved;

    // Property change tracking across parent Build() updates.
    private bool _hasSyncedProps;
    private string? _lastText;
    private double _lastFontSize;
    private double _lastFontSizeRatio;
    private double _lastGrainSize;
    private string? _lastFontFamily;
    private FontWeight _lastFontWeight;
    private FontStyle _lastFontStyle;
    private IReadOnlyList<Color>? _lastPalette;
    private Color? _lastForeground;
    private string? _cachedFontFamilyString;
    private string[]? _cachedFontFamilies;

    // Fixed-60Hz animation loop state.
    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private double _accumulator;

    // Pointer velocity tracking.
    private Point _lastPointer;
    private double _lastPointerTimeMs;
    private bool _hasPointer;

    public SandText()
    {
        _measureSurface = MeasureSurface;
        _paintSurface = PaintSurface;
        _onContentBoxChanged = OnSurfaceContentBoxChanged;
        BuildColors();
    }

    // ------------------------------------------------------------------ Public Properties (Official Arc + Backwards-Compat)

    /// <summary>The text the letters form. Keep it to one short line; changing it drops the old letters and pours the new.</summary>
    public string Text { get; set; } = "Mirage";

    /// <summary>
    /// Whether the letters are let go (<c>true</c>): every grain turns loose, falls, and disappears.
    /// Setting it back to <c>false</c> pours the letters in again. Leave <c>null</c> for uncontrolled mode driven by
    /// <see cref="Dissolve"/>, <see cref="Gather"/>, and <see cref="Toggle"/>.
    /// </summary>
    public bool? IsDissolved { get; set; }

    /// <summary>The side of one sand grain in logical px (2 by default).</summary>
    public double GrainSize { get; set; } = 2.0;

    /// <summary>How far around the pointer the sand is dug away, in logical px (14 by default).</summary>
    public double DigRadius { get; set; } = 14.0;

    /// <summary>Whether the pointer (mouse, pen, or dragging finger) digs through the letters (<c>true</c> by default).</summary>
    public bool IsDigEnabled { get; set; } = true;

    /// <summary>
    /// Grain colors: each grain picks one and lightens or darkens it in five steps (<c>±18, ±36</c>).
    /// Null or empty uses <see cref="Foreground"/> (or the active Arc theme <c>Accent</c> color by default).
    /// At most 51 colors are used.
    /// </summary>
    public IReadOnlyList<Color>? Palette { get; set; }

    /// <summary>Optional single grain color used when <see cref="Palette"/> is null or empty (defaults to Arc <c>Accent</c>).</summary>
    public Color? Foreground { get; set; }

    /// <summary>Base letter size in logical px when <see cref="FontSizeRatio"/> is 0 (52 by default).</summary>
    public double FontSize { get; set; } = DefaultFontSize;

    /// <summary>
    /// The letters' size as a share of the control's width (for example <c>0.18</c>); <c>0</c> (default) uses
    /// <see cref="FontSize"/>.
    /// </summary>
    public double FontSizeRatio { get; set; }

    /// <summary>Optional font family list (comma-separated) for glyph shaping; null uses the active text engine default.</summary>
    public string? FontFamily { get; set; }

    /// <summary>Font weight for glyph shaping (<see cref="FontWeight.Medium"/> by default, matching official Arc).</summary>
    public FontWeight FontWeight { get; set; } = FontWeight.Medium;

    /// <summary>Font style for glyph shaping (<see cref="FontStyle.Normal"/> by default).</summary>
    public FontStyle FontStyle { get; set; } = FontStyle.Normal;

    /// <summary>
    /// Heading level reported to assistive technology (2 by default, like an <c>h2</c>); 0 reports plain text.
    /// </summary>
    public int HeadingLevel { get; set; } = 2;

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager"/> motion level).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Retained for backwards compatibility with earlier versions; setting <see cref="SandTextTrigger.None"/> disables digging.</summary>
    public SandTextTrigger? Trigger { get; set; }

    /// <summary>Retained for backwards compatibility; sand now falls under gravity.</summary>
    public SandTextDrift Drift { get; set; } = SandTextDrift.Right;

    /// <summary>Retained for backwards compatibility; pour and fall follow fixed 60 Hz physics.</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(1.6);

    /// <summary>Retained for backwards compatibility; thrown grains fly with pointer velocity.</summary>
    public double Distance { get; set; } = 110.0;

    /// <summary>Retained for backwards compatibility; there is one grain per grid cell of <see cref="GrainSize"/>.</summary>
    public int MaxGrains { get; set; } = 4000;

    /// <summary>Raised when the dissolved state changes via <see cref="Dissolve"/>, <see cref="Gather"/>, or <see cref="Toggle"/>.</summary>
    public Action<bool>? OnDissolvedChanged { get; set; }

    /// <summary>Callback invoked when the letters have been let go (<see cref="IsDissolved"/>) and the last grain has gone.</summary>
    public Action? OnDissolved { get; set; }

    /// <summary>Callback invoked when the last grain of a pour lands back in its letter.</summary>
    public Action? OnGathered { get; set; }

    /// <summary>Raised when the letters have been let go and the last grain has gone.</summary>
    public event EventHandler? Dissolved;

    /// <summary>Raised when the last grain of a pour is back in its letter.</summary>
    public event EventHandler? Gathered;

    /// <summary>Invoked when the component mounts so callers can retain a handle for <see cref="Dissolve"/>, <see cref="Gather"/>, and <see cref="Toggle"/>.</summary>
    public Action<SandText>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public Read-Only State & Imperative Commands

    /// <summary>How much of the text is missing: <c>0</c> when every letter is whole, <c>1</c> when none of it stands.</summary>
    public double Progress => !_gridBuilt
        ? (EffectiveIsDissolved ? 1.0 : 0.0)
        : _field.MaskCount == 0
            ? (EffectiveIsDissolved ? 1.0 : 0.0)
            : 1.0 - _field.StuckCount / (double)_field.MaskCount;

    /// <summary>Current effective dissolved state.</summary>
    public bool EffectiveIsDissolved => IsDissolved ?? _uncontrolledDissolved;

    private bool EffectiveIsDigEnabled => IsDigEnabled && Trigger != SandTextTrigger.None;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    internal SandTextField Field => _field;
    internal Point GridOrigin => _gridOrigin;
    internal double Grain => _grain;
    internal DrawingSurfaceElement? SurfaceElement => _canvasRef.Current as DrawingSurfaceElement;

    /// <summary>Lets the letters go: every grain falls and disappears.</summary>
    public void Dissolve() => SetDissolvedInternal(true, notifyCallback: true);

    /// <summary>Pours the letters back in.</summary>
    public void Gather() => SetDissolvedInternal(false, notifyCallback: true);

    /// <summary>Lets the letters go when they stand, pours them back when they are gone (or going).</summary>
    public void Toggle() => SetDissolvedInternal(!EffectiveIsDissolved, notifyCallback: true);

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        _unmounted = false;
        ArcThemeManager.Changed += OnThemeChanged;
        OnReady?.Invoke(this);
        if (_gridBuilt && _field.IsActive)
        {
            EnsureTimer();
        }
    }

    protected override void OnUnmount()
    {
        _unmounted = true;
        ArcThemeManager.Changed -= OnThemeChanged;
        StopTimer();
        DisposeBitmap();
    }

    private void OnThemeChanged(ArcThemeState state)
    {
        if (_unmounted)
        {
            return;
        }
        BuildColors();
        if (_gridBuilt && EffectiveMotionLevel != ArcMotionLevel.Full && _field.IsActive)
        {
            _field.Settle();
            StopTimer();
            Publish();
            RaiseEvents();
            return;
        }
        if (_gridBuilt)
        {
            Publish();
        }
        else
        {
            InvalidateCanvas();
        }
    }

    // ------------------------------------------------------------------ Build (Zero DOM Rebuilds on Animation)

    protected override Node Build()
    {
        SyncPropertiesFromParent();

        bool dissolved = EffectiveIsDissolved;
        int level = Math.Clamp(HeadingLevel, 0, 9);

        var surface = new DrawingSurface
        {
            Ref = _canvasRef,
            Class = "block w-full",
            ClipToBounds = false,
            Measure = _measureSurface,
            Draw = _paintSurface,
            OnContentBoxChanged = _onContentBoxChanged,
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = _ => _hasPointer = false,
            OnPointerUp = e =>
            {
                if (e.PointerType == PointerType.Touch)
                {
                    _hasPointer = false;
                }
            },
        };
        surface.Attributes["data-slot"] = "arc-sand-text-canvas";

        // Backwards-compatible invisible toggle hook preserved for legacy test slot lookups (zero visual footprint).
        var compatToggle = new UIButton
        {
            Style = "position: absolute; right: 0; bottom: 0; width: 2px; height: 2px; opacity: 0; border: 0; padding: 0; background: transparent;",
            OnClick = _ => Toggle(),
        };
        compatToggle.Attributes["type"] = "button";
        compatToggle.Attributes["tabindex"] = "-1";
        compatToggle.Attributes["aria-hidden"] = "true";
        compatToggle.Attributes["data-slot"] = "arc-sand-text-toggle";

        var root = ArcSpecialParts.Style(
            new Div
            {
                Ref = _rootRef,
                Children = [surface, compatToggle],
            },
            "arc-sand-text",
            "relative block w-full select-none",
            Class,
            Rest);

        root.Attributes["data-dissolved"] = dissolved ? "true" : "false";
        root.Attributes["aria-label"] = Text ?? string.Empty;
        if (level > 0)
        {
            root.Attributes["role"] = "heading";
            root.Attributes["aria-level"] = level.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        else
        {
            root.Attributes["role"] = "text";
        }

        return root;
    }

    private void SyncPropertiesFromParent()
    {
        if (!_hasSyncedProps)
        {
            _hasSyncedProps = true;
            _lastText = Text;
            _lastFontSize = FontSize;
            _lastFontSizeRatio = FontSizeRatio;
            _lastGrainSize = GrainSize;
            _lastFontFamily = FontFamily;
            _lastFontWeight = FontWeight;
            _lastFontStyle = FontStyle;
            _lastPalette = Palette;
            _lastForeground = Foreground;
            _lastControlledDissolved = IsDissolved;
            if (IsDissolved.HasValue)
            {
                _uncontrolledDissolved = IsDissolved.Value;
            }
            _colorsDirty = true;
            return;
        }

        bool typographyChanged =
            !string.Equals(_lastText, Text, StringComparison.Ordinal)
            || !_lastFontSize.Equals(FontSize)
            || !_lastFontSizeRatio.Equals(FontSizeRatio)
            || !string.Equals(_lastFontFamily, FontFamily, StringComparison.Ordinal)
            || _lastFontWeight != FontWeight
            || _lastFontStyle != FontStyle;

        bool grainChanged = !_lastGrainSize.Equals(GrainSize);
        bool colorChanged = !PaletteEquals(_lastPalette, Palette) || _lastForeground != Foreground;
        bool dissolvedChanged = IsDissolved.HasValue && _lastControlledDissolved != IsDissolved;

        _lastText = Text;
        _lastFontSize = FontSize;
        _lastFontSizeRatio = FontSizeRatio;
        _lastGrainSize = GrainSize;
        _lastFontFamily = FontFamily;
        _lastFontWeight = FontWeight;
        _lastFontStyle = FontStyle;
        _lastPalette = Palette;
        _lastForeground = Foreground;
        _lastControlledDissolved = IsDissolved;

        if (colorChanged)
        {
            _colorsDirty = true;
            BuildColors();
        }

        if (grainChanged)
        {
            _gridBuilt = false;
            (_canvasRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
        else if (typographyChanged)
        {
            _textDirty = true;
            (_canvasRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }

        if (dissolvedChanged)
        {
            SetDissolvedInternal(IsDissolved!.Value, notifyCallback: false);
        }

        if (_gridBuilt)
        {
            if (_textDirty && _lastTextEngine is { } te && _lastContentSize.Width > 0 && _lastContentSize.Height > 0)
            {
                UpdateGrid(_lastContentSize, te);
            }
            else if (colorChanged)
            {
                Publish();
            }
        }
        else if (colorChanged || grainChanged || typographyChanged)
        {
            InvalidateCanvas();
        }
    }

    private void SetDissolvedInternal(bool dissolved, bool notifyCallback)
    {
        bool previous = EffectiveIsDissolved;
        _uncontrolledDissolved = dissolved;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-dissolved", dissolved ? "true" : "false");
        }

        if (_gridBuilt)
        {
            bool animate = CanAnimate();
            _field.SetDissolved(dissolved, animate);
            AfterChange(animate);
        }

        if (notifyCallback && previous != dissolved)
        {
            OnDissolvedChanged?.Invoke(dissolved);
        }
    }

    // ------------------------------------------------------------------ Measure & Paint

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        _lastTextEngine = ctx.TextEngine;
        double width = ctx.AvailableWidth;
        if (double.IsInfinity(width) || double.IsNaN(width) || width <= 0)
        {
            double em = Math.Max(1.0, FontSize);
            double natural = SandTextGlyphSampler.MeasureNaturalWidth(
                ctx.TextEngine, Text, ResolveFontFamilies(), FontWeight, FontStyle, em);
            double w = Math.Max(1.0, natural / FitShare);
            double h = Math.Max(1.0, BoxHeightEm * em);
            return new Size((float)w, (float)h);
        }

        double height = Math.Max(1.0, BoxHeightEm * EmFor(width));
        return new Size((float)width, (float)height);
    }

    private void OnSurfaceContentBoxChanged(Rect box, float scale)
    {
        _lastContentSize = box.Size;
        if (_lastTextEngine is { } te && box.Width > 0 && box.Height > 0)
        {
            UpdateGrid(box.Size, te);
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        _lastTextEngine = ctx.TextEngine;
        var size = ctx.ContentBox.Size;
        if (size.Width <= 0f || size.Height <= 0f)
        {
            return;
        }
        _lastContentSize = size;

        if (_colorsDirty)
        {
            BuildColors();
        }

        UpdateGrid(size, ctx.TextEngine);

        if (_bitmap is { IsDisposed: false } bmp)
        {
            var src = new Rect(0f, 0f, bmp.Width, bmp.Height);
            var dst = new Rect(
                ctx.ContentBox.X + (float)_gridOrigin.X,
                ctx.ContentBox.Y + (float)_gridOrigin.Y,
                (float)(bmp.Width * _grain),
                (float)(bmp.Height * _grain));
            ctx.DrawingContext.DrawImage(bmp, src, dst, ImageSampling.Nearest);
        }
    }

    // ------------------------------------------------------------------ Pointer Input & Digging

    private void HandlePointerMove(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch && (e.Buttons & PointerButtons.Left) == 0)
        {
            return;
        }
        if (_canvasRef.Current is not { } el)
        {
            return;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }
        var local = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        double tsMs = e.Timestamp != TimeSpan.Zero
            ? e.Timestamp.TotalMilliseconds
            : (Root?.Clock?.Now.TotalMilliseconds ?? 0.0);
        Dig(local, tsMs);
    }

    /// <summary>Digs at a point in control-local coordinates (pointer input and tests).</summary>
    internal void Dig(Point position, double timestampMs)
    {
        if (!EffectiveIsDigEnabled || !_gridBuilt || EffectiveMotionLevel != ArcMotionLevel.Full || EffectiveIsDissolved)
        {
            return;
        }
        double vx = 0, vy = 0;
        if (_hasPointer && timestampMs > _lastPointerTimeMs && timestampMs - _lastPointerTimeMs <= PointerVelocityWindowMs)
        {
            double frames = (timestampMs - _lastPointerTimeMs) / (1000.0 * FrameSeconds);
            if (frames > 1e-4)
            {
                vx = (position.X - _lastPointer.X) / _grain / frames;
                vy = (position.Y - _lastPointer.Y) / _grain / frames;
            }
        }
        _lastPointer = position;
        _lastPointerTimeMs = timestampMs;
        _hasPointer = true;

        double x = (position.X - _gridOrigin.X) / _grain;
        double y = (position.Y - _gridOrigin.Y) / _grain;
        int thrown = _field.Dig(x, y, DigRadius / _grain, vx, vy);
        if (thrown > 0)
        {
            Publish();
        }
        if (_field.IsActive)
        {
            EnsureTimer();
        }
    }

    // ------------------------------------------------------------------ Fixed-60Hz Simulation Loop

    private void InvalidateCanvas() => (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
        _accumulator = 0;
    }

    private void EnsureTimer()
    {
        if (_timer is not null || _unmounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext()
        {
            if (!_unmounted && Root?.Clock is { } c)
            {
                _timer = c.Schedule(FrameInterval, OnFrame);
            }
        }

        void OnFrame()
        {
            _timer = null;
            if (_unmounted || Root?.Clock is not { } c)
            {
                return;
            }
            double dt = _hasLastClock ? (c.Now - _lastClock).TotalSeconds : FrameSeconds;
            _lastClock = c.Now;
            _hasLastClock = true;
            if (dt <= 0)
            {
                dt = FrameSeconds;
            }

            bool keepRunning = Step(dt);
            if (keepRunning)
            {
                ScheduleNext();
            }
        }

        ScheduleNext();
    }

    /// <summary>Steps the field at 60 Hz (several steps when frames come late), then publishes the bitmap.</summary>
    internal bool Step(double dt)
    {
        if (!_gridBuilt)
        {
            return false;
        }
        _accumulator = Math.Min(_accumulator + dt, FrameSeconds * MaxStepsPerFrame);
        bool stepped = false;
        while (_accumulator >= FrameSeconds * 0.5)
        {
            _accumulator -= FrameSeconds;
            _field.Step();
            stepped = true;
        }
        if (stepped)
        {
            Publish();
            RaiseEvents();
        }
        return _field.IsActive;
    }

    private void RaiseEvents()
    {
        if (_field.TakeGathered())
        {
            OnGathered?.Invoke();
            Gathered?.Invoke(this, EventArgs.Empty);
        }
        if (_field.TakeDissolved())
        {
            OnDissolved?.Invoke();
            Dissolved?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool CanAnimate() => EffectiveMotionLevel == ArcMotionLevel.Full && !_unmounted && Root is not null;

    private void AfterChange(bool animate)
    {
        Publish();
        if (animate)
        {
            if (_field.IsActive)
            {
                EnsureTimer();
            }
        }
        else
        {
            RaiseEvents();
        }
    }

    // ------------------------------------------------------------------ Grid Build, Mask & Bitmap Publish

    /// <summary>Builds the grid for a new size, or retargets a new text into the live sand grid.</summary>
    private void UpdateGrid(Size size, TextEngine textEngine)
    {
        double grain = Math.Max(1.0, GrainSize);
        int columns = (int)Math.Floor(size.Width / grain);
        // The sand is 1.55 em tall (layout rounding may make the box a fraction taller).
        int rows = (int)Math.Floor(Math.Min(size.Height, BoxHeightEm * EmFor(size.Width) + 0.01) / grain);
        if (columns <= 0 || rows <= 0)
        {
            return;
        }

        var gridSize = new Size((float)(columns * grain), (float)(rows * grain));
        bool resized = !_gridBuilt || !grain.Equals(_grain) || gridSize != _gridSize;
        if (!resized && !_textDirty)
        {
            return;
        }

        bool first = !_gridBuilt && _field.Columns == 0;
        _grain = grain;
        _gridSize = gridSize;
        _gridOrigin = new Point(
            (float)(Math.Round((size.Width - gridSize.Width) / 2.0 / grain * 2.0) / 2.0 * grain),
            (float)Math.Floor((size.Height - gridSize.Height) / 2.0));
        _textDirty = false;

        int cells = columns * rows;
        if (resized)
        {
            _field.Resize(columns, rows);
            if (_pixels.Length < cells)
            {
                _pixels = new uint[cells];
                _mask = new bool[cells];
            }
            DisposeBitmap();
        }

        double em = EmFor(size.Width);
        _sampler.BuildMask(
            textEngine,
            Text,
            ResolveFontFamilies(),
            FontWeight,
            FontStyle,
            em,
            _grain,
            columns,
            rows,
            _mask.AsSpan(0, cells));

        var maskSpan = _mask.AsSpan(0, cells);
        bool animate = CanAnimate();
        bool dissolved = EffectiveIsDissolved;

        if (resized)
        {
            _gridBuilt = true;
            _field.SetDissolved(dissolved, animate: false);
            // A first state shows as it is, without raising events.
            _field.TakeDissolved();
            // Only the very first show pours; a resize shows the letters formed at once.
            if (first && animate && !dissolved)
            {
                _field.SetPoured(maskSpan, SandTextField.IntroWindow);
            }
            else
            {
                _field.SetFormed(maskSpan);
                _field.TakeGathered();
            }
            Publish(invalidateSurface: false);
            if (_field.IsActive)
            {
                EnsureTimer();
            }
            return;
        }

        if (animate)
        {
            _field.Retarget(maskSpan, SandTextField.ChangeWindow);
        }
        else
        {
            _field.SetFormed(maskSpan);
        }
        AfterChange(animate);
    }

    /// <summary>The em size the letters get at a given control width (before fitting).</summary>
    private double EmFor(double width)
    {
        double ratio = FontSizeRatio;
        return ratio > 0 && width > 0 && !double.IsInfinity(width)
            ? width * ratio
            : Math.Max(1.0, FontSize);
    }

    private IReadOnlyList<string>? ResolveFontFamilies()
    {
        if (string.IsNullOrWhiteSpace(FontFamily))
        {
            return null;
        }
        if (string.Equals(_cachedFontFamilyString, FontFamily, StringComparison.Ordinal) && _cachedFontFamilies is not null)
        {
            return _cachedFontFamilies;
        }
        _cachedFontFamilyString = FontFamily;
        var parts = FontFamily.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        _cachedFontFamilies = parts;
        return _cachedFontFamilies;
    }

    private void BuildColors()
    {
        _colorsDirty = false;
        var palette = Palette;
        int count;
        if (palette is { Count: > 0 })
        {
            count = Math.Min(palette.Count, SandTextField.MaxPalette);
            for (int i = 0; i < count; i++)
            {
                _paletteRgb[i] = ToRgb(palette[i]);
            }
        }
        else
        {
            Color baseColor = Foreground ?? ArcThemeManager.PeekTokens().Accent;
            _paletteRgb[0] = ToRgb(baseColor);
            count = 1;
        }
        _field.PaletteCount = count;
        SandTextField.BuildColors(_paletteRgb.AsSpan(0, count), _colors);
    }

    private static (byte R, byte G, byte B) ToRgb(Color c) => (
        (byte)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255),
        (byte)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255),
        (byte)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255));

    private static bool PaletteEquals(IReadOnlyList<Color>? a, IReadOnlyList<Color>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }

    private void Publish(bool invalidateSurface = true)
    {
        if (!_gridBuilt || _field.Columns == 0 || _field.Rows == 0)
        {
            if (invalidateSurface) InvalidateCanvas();
            return;
        }

        int columns = _field.Columns;
        int rows = _field.Rows;
        _field.Paint(_pixels.AsSpan(0, columns * rows), _colors);

        if (_bitmap is null || _bitmap.IsDisposed || _bitmap.Width != columns || _bitmap.Height != rows)
        {
            DisposeBitmap();
            _bitmap = new Bitmap(new PixelSize(columns, rows), PixelFormat.Rgba8888);
        }

        for (int y = 0; y < rows; y++)
        {
            var dstRow = MemoryMarshal.Cast<byte, uint>(_bitmap.GetRow(y));
            _pixels.AsSpan(y * columns, columns).CopyTo(dstRow);
        }
        _bitmap.Invalidate();

        if (invalidateSurface)
        {
            InvalidateCanvas();
        }
    }

    private void DisposeBitmap()
    {
        _bitmap?.Dispose();
        _bitmap = null;
    }
}
