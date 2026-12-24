using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One page inside a <see cref="PageCurl"/> booklet.</summary>
public sealed record PageCurlPage(
    string Title,
    string Subtitle,
    string Body,
    string Folio);

/// <summary>
/// A small book or magazine that opens on its cover (official Arc <c>PageCurl</c> 1:1).
/// Tap the right page to turn forward and the left page to turn back, or drag any corner/edge:
/// the sheet folds along the perpendicular bisector between corner and pointer, showing its unmirrored
/// back face via live <see cref="Element.CaptureSubtreeSnapshot"/> bitmaps, a cylindrical lit curl,
/// an uncovered-page fold shadow, and a 7-pass downward cast shadow. A page count with previous and
/// next buttons sits underneath, and keyboard arrows / PageUp / PageDown navigate spreads.
/// </summary>
public sealed partial class PageCurl : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private const float SnapshotScale = 2f;
    private const double DefaultBookWidth = 520.0;
    private const double DefaultPageAspect = 0.72;
    private const double HintAreaHeightPx = 34.0;

    // Pointer travel before a press becomes a drag, and release velocity (px/s) that commits a turn on its own.
    private const double DragThreshold = 5.0;
    private const double TouchDragThreshold = 10.0;
    private const double FlickSpeed = 450.0;

    // Peeks, as a fraction of page width the corner lifts by.
    private const double HoverLift = 0.1;
    private const double HoverZone = 0.26;
    private const double FadeDurationSec = 0.16;

    // Official Arc critically-damped springs matching TKCode.Arc PageCurlSurface.
    private static readonly SpringSpec s_peekSpring = SpringSpec.FromVisual(0.4, 0.0);
    private static readonly SpringSpec s_arcSpring = SpringSpec.FromVisual(0.36, 0.0);
    private static readonly SpringSpec s_settleSpring = SpringSpec.FromVisual(0.42, 0.0);

    private static readonly SvgDocument s_arrowUpRight = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M7 7h10v10M7 17 17 7\"/></svg>");

    private static readonly IReadOnlyList<PageCurlPage> s_defaultPages =
    [
        new("No. 01", "Field Notes on Paper", "Every fold catches ambient light differently along its crease. Drag the corner or click to turn the spread.", "01"),
        new("Chapter I", "Spring Geometry", "A critically-damped oscillator keeps momentum across interruptions so half-turned sheets settle cleanly back into place.", "02"),
        new("Chapter II", "Perpendicular Bisector", "The crease always bisects the grabbed corner and pointer, reflecting the sheet onto its back face without mirroring text.", "03"),
        new("Chapter III", "Typography & Margin", "Generous leading and crisp folios anchor the eye even while the corner curls away to reveal what follows.", "04"),
        new("Chapter IV", "Ink & Grain", "Subtle binding gutter shading and a soft seven-pass cast shadow separate lifted paper from the spread below.", "05"),
        new("Colophon", "Endpaper", "Typeset in semantic Arc tokens for light and dark surfaces, ready for touch, mouse, and keyboard.", "06"),
    ];

    private enum TurnMode
    {
        Rest,
        Drag,
        Settle,
        Arc,
    }

    // Reactive state ONLY updated when a resting spread settles (never per animation frame!).
    private readonly State<int> _spreadState = new(0);

    private readonly Ref<Element> _bookRef = new();
    private readonly Ref<Element> _visiblePagesRef = new();
    private readonly Ref<Element> _underCanvasRef = new();
    private readonly Ref<Element> _overCanvasRef = new();
    private readonly Ref<Element> _hintRef = new();
    private readonly Dictionary<int, Ref<Element>> _pageRefs = new();
    private readonly Dictionary<int, Bitmap> _pageBitmaps = new();
    private readonly PageCurlVelocityTracker _velocity = new();

    private readonly Action<DrawingSurfacePaintContext> _paintUnder;
    private readonly Action<DrawingSurfacePaintContext> _paintOver;

    // Cached layout / page state
    private double _w = DefaultBookWidth / 2.0;
    private double _h = (DefaultBookWidth / 2.0) / DefaultPageAspect;
    private int _pageCount;
    private int _shown;
    private int _reportedSpread;
    private int? _lastControlledSpread;
    private bool _cacheDark;
    private double _cacheW;
    private double _cacheH;
    private int _cachePageCount;

    // Active turn state
    private TurnMode _mode;
    private int _dir;
    private bool _bottom;
    private CurlPoint _corner;
    private CurlPoint _pointer;
    private CurlPoint _dragBase;
    private CurlPoint _dragStart;
    private CurlVector _residue;
    private bool _raise;
    private bool _settleComplete;
    private int _turnId;

    // Spring-driven scalars & points (zero DOM rebuilds!)
    private double _arcVal;
    private double _arcVel;
    private double _settleX;
    private double _settleY;
    private double _settleVx;
    private double _settleVy;
    private CurlPoint _settleTarget;

    // Peek / hover / tease state
    private int _peekDir;
    private bool _peekBottom;
    private int _wantDir;
    private bool _wantBottom;
    private double _wantAmount;
    private double _liftVal;
    private double _liftVel;
    private int _hoverDir;
    private int _teaseId;
    private bool _teasing;
    private bool _interacted;
    private bool _hasTurned;
    private bool _teasedOnMount;
    private TimeSpan? _lastTeaseTime;

    // Chevron & hint fade state
    private int _chevronDir;
    private double _chevronOpacity;
    private double _chevronTarget;
    private double _hintOpacity = 1.0;
    private double _hintTarget = 1.0;

    // Pointer press state
    private bool _pressed;
    private bool _dragging;
    private bool _swapOnly;
    private int _pressDir;
    private bool _pressBottom;
    private CurlPoint _pressStart;
    private long? _capturedPointerId;

    // Cached computed frame state for DrawingSurface
    private PageCurlFrameState _frameState;
    private (double X, double Left, double Right, double W, double H, bool Dark) _underDrawn;
    private bool _visibleHidden;

    // Timers (all driven by Root.Clock for deterministic headless + live desktop playback)
    private IDisposable? _animTimer;
    private IDisposable? _teaseTimer;
    private IDisposable? _mountTeaseTimer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private bool _mountedOnce;

    public PageCurl()
    {
        _paintUnder = PaintUnder;
        _paintOver = PaintOver;
    }

    // ------------------------------------------------------------------ Public API

    /// <summary>Arbitrary AwAUI child nodes in reading order. Page 1 is the cover (sits alone on the right).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Alternative list of arbitrary AwAUI page nodes in reading order.</summary>
    public IReadOnlyList<Node>? PageNodes { get; set; }

    /// <summary>Optional two-page front face (convenience for single-sheet Front/Back usage).</summary>
    public Node? Front { get; set; }

    /// <summary>Optional two-page back face (convenience for single-sheet Front/Back usage).</summary>
    public Node? Back { get; set; }

    /// <summary>Plain data items rendered into pages via <see cref="PageTemplate"/>.</summary>
    public IReadOnlyList<object>? Items { get; set; }

    /// <summary>Template that builds a page node from each item in <see cref="Items"/>.</summary>
    public Func<object, Node>? PageTemplate { get; set; }

    /// <summary>Structured booklet pages (backwards-compatible with existing <c>AwA.Arc.Special.PageCurl</c> callers).</summary>
    public IReadOnlyList<PageCurlPage>? Pages { get; set; }

    /// <summary>Controlled spread index (0 is the closed cover, spread <c>n</c> shows pages <c>2n</c> and <c>2n + 1</c>).</summary>
    public int? Spread { get; set; }

    /// <summary>A single page's width divided by its height (official default <c>0.72</c>).</summary>
    public double PageAspect { get; set; } = DefaultPageAspect;

    /// <summary>Optional explicit book width in px (holds two pages side by side).</summary>
    public float? Width { get; set; }

    /// <summary>Optional maximum book width in px when <see cref="Width"/> is not set (default <c>520</c>).</summary>
    public float? MaxWidth { get; set; }

    /// <summary>Whether the cover corner curls once on mount and subtly on hover until the first interaction.</summary>
    public bool Tease { get; set; } = true;

    /// <summary>Hint text shown under the lower outer corner until first interaction. Set to <c>null</c> to hide and collapse its area.</summary>
    public string? Hint { get; set; } = "Drag the corner";

    /// <summary>Optional custom hint node replacing the default text + arrow hint.</summary>
    public Node? HintNode { get; set; }

    /// <summary>Whether the page count readout with previous and next buttons shows beneath the book.</summary>
    public bool ShowControls { get; set; } = true;

    /// <summary>Accessible name of the book.</summary>
    public string Label { get; set; } = "Book";

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when a page turns to a new spread (by button, key, tap, or completed drag).</summary>
    public Action<int>? OnSpreadChanged { get; set; }

    /// <summary>Invoked after mount so callers can hold a reference for imperative navigation (<see cref="NextSpread"/>, <see cref="PreviousSpread"/>, <see cref="PlayTease"/>).</summary>
    public Action<PageCurl>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Inspection & Imperative API

    /// <summary>Total number of pages in the book.</summary>
    public int PageCount => _pageCount;

    /// <summary>Number of spreads: the closed cover plus one per two pages.</summary>
    public int SpreadCount => PageCurlGeometry.SpreadCount(_pageCount);

    /// <summary>The spread currently shown on the book surface.</summary>
    public int ShownSpread => _shown;

    /// <summary>The logical spread (updates immediately when a deterministic turn is initiated).</summary>
    public int CurrentSpread => _reportedSpread;

    /// <summary>True while a page is being dragged, settling after release, or turning along an arc.</summary>
    public bool IsTurning => _mode != TurnMode.Rest;

    /// <summary>True while a pointer drag is actively folding a page.</summary>
    public bool IsDragging => _mode == TurnMode.Drag;

    /// <summary>How far the current curl has progressed from 0 (flat) to 1 (across the spine).</summary>
    public double TurnProgress => _frameState.HaveCurl ? _frameState.Progress : 0.0;

    /// <summary>Fraction of page width the corner is currently peeking by (hover lift or tease).</summary>
    public double PeekAmount => _peekDir == 0 ? 0.0 : _liftVal;

    /// <summary>Direction of the corner currently peeking (+1 forward, -1 back, 0 none).</summary>
    public int PeekDirection => _peekDir;

    /// <summary>True once the hint has been permanently dismissed by user interaction.</summary>
    public bool IsHintDismissed => _interacted;

    /// <summary>Current hover navigation chevron opacity and direction (+1 right, -1 left, 0 none).</summary>
    public (double Opacity, int Direction) Chevron => (_chevronOpacity, _chevronDir);

    /// <summary>Current single-page size in logical px.</summary>
    public Size PageSize => new((float)_w, (float)_h);

    /// <summary>Number of tease animations started so far.</summary>
    public int TeaseCount { get; private set; }

    /// <summary>Turns one spread forward along a lifted sine arc. Returns false on the back cover.</summary>
    public bool NextSpread() => CanTurn(1) && TurnBy(1, raise: true);

    /// <summary>Turns one spread backward along a lifted sine arc. Returns false on the front cover.</summary>
    public bool PreviousSpread() => CanTurn(-1) && TurnBy(-1, raise: true);

    /// <summary>
    /// Lifts the cover's lower-right corner by <paramref name="amount"/> of a page width, holds for 950 ms,
    /// and springs it smoothly back down. Skipped under reduced/off motion or when not on the cover.
    /// </summary>
    public void PlayTease(double amount = 0.25)
    {
        if (!IsFullMotion || _shown != 0 || _mode != TurnMode.Rest || !CanTurn(1))
        {
            return;
        }
        TeaseCount++;
        _lastTeaseTime = CurrentNow();
        int id = ++_teaseId;
        _teasing = true;
        RequestPeek(1, bottom: true, amount);

        _teaseTimer?.Dispose();
        _teaseTimer = null;
        if (Root?.Clock is { } clock)
        {
            _teaseTimer = clock.Schedule(TimeSpan.FromMilliseconds(950), () =>
            {
                _teaseTimer = null;
                if (!IsMounted || id != _teaseId) return;
                _teasing = false;
                if (_hoverDir == 0)
                {
                    RequestPeek(0, bottom: false, 0.0);
                }
            });
        }
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnUnmount()
    {
        StopTimers();
        DisposeBitmaps();
        _pageRefs.Clear();
        _capturedPointerId = null;
        _pressed = false;
        _dragging = false;
    }

    private void StopTimers()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _teaseTimer?.Dispose();
        _teaseTimer = null;
        _mountTeaseTimer?.Dispose();
        _mountTeaseTimer = null;
        _hasLastClock = false;
    }

    private void DisposeBitmaps()
    {
        foreach (var kv in _pageBitmaps)
        {
            kv.Value.Dispose();
        }
        _pageBitmaps.Clear();
    }

    // ------------------------------------------------------------------ Build

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var resolvedPages = ResolvePageNodes();
        _pageCount = resolvedPages.Count;
        int spreadCount = SpreadCount;
        int lastSpread = Math.Max(0, spreadCount - 1);

        double aspect = PageAspect > 0.05 && double.IsFinite(PageAspect) ? PageAspect : DefaultPageAspect;
        double bookW = Width is { } ew && float.IsFinite(ew) && ew > 20f
            ? ew
            : (MaxWidth is { } mw && float.IsFinite(mw) && mw > 20f ? mw : DefaultBookWidth);
        double pageW = bookW / 2.0;
        double pageH = pageW / aspect;
        _w = pageW;
        _h = pageH;

        if (_cacheDark != tokens.IsDark
            || Math.Abs(_cacheW - _w) > 0.5
            || Math.Abs(_cacheH - _h) > 0.5
            || _cachePageCount != _pageCount)
        {
            DisposeBitmaps();
            _cacheDark = tokens.IsDark;
            _cacheW = _w;
            _cacheH = _h;
            _cachePageCount = _pageCount;
        }

        // Synchronize controlled Spread prop or clamped internal state
        int stateSpread = _spreadState.Value;
        int desiredSpread = Math.Clamp(Spread ?? stateSpread, 0, lastSpread);
        if (Spread.HasValue)
        {
            if (_lastControlledSpread != desiredSpread)
            {
                _lastControlledSpread = desiredSpread;
                if (_mountedOnce && _mode == TurnMode.Rest && desiredSpread != _shown)
                {
                    GoToExternal(desiredSpread);
                }
                else
                {
                    _shown = desiredSpread;
                    _reportedSpread = desiredSpread;
                }
            }
        }
        else
        {
            _lastControlledSpread = null;
            if (_shown > lastSpread)
            {
                _shown = lastSpread;
                _reportedSpread = lastSpread;
            }
            else if (!_mountedOnce)
            {
                _shown = desiredSpread;
                _reportedSpread = desiredSpread;
            }
        }

        bool hasHint = HintNode is not null || !string.IsNullOrEmpty(Hint);
        double hintAreaH = hasHint ? HintAreaHeightPx : 0.0;

        RecomputeFrameState();

        UseEffect(() =>
        {
            bool firstMount = !_mountedOnce;
            _mountedOnce = true;

            if (firstMount)
            {
                OnReady?.Invoke(this);
                if (Tease && IsFullMotion && _shown == 0 && CanTurn(1) && !_teasedOnMount && !_interacted && !_hasTurned && Root?.Clock is { } clock)
                {
                    _teasedOnMount = true;
                    _mountTeaseTimer?.Dispose();
                    // Schedule slightly after Frame 1 so page elements have layout boxes for crisp subtree snapshot capture.
                    _mountTeaseTimer = clock.Schedule(TimeSpan.FromMilliseconds(32), () =>
                    {
                        _mountTeaseTimer = null;
                        if (!IsMounted || _interacted || _hasTurned || _shown != 0 || _mode != TurnMode.Rest) return;
                        PlayTease(0.25);
                    });
                }
            }

            if (!IsFullMotion && _mode != TurnMode.Rest)
            {
                FinishNow();
            }

            SyncVisualLayers();
            return null;
        }, _shown, _pageCount, tokens.IsDark, IsFullMotion, bookW, aspect, Tease, hasHint);

        // Compute resting spread layout
        int shown = Math.Clamp(_shown, 0, lastSpread);
        int leftPage = PageCurlGeometry.LeftPage(shown, _pageCount);
        int rightPage = PageCurlGeometry.RightPage(shown, _pageCount);
        double restBookX = PageCurlGeometry.BookOffset(shown, _pageCount, pageW);

        // Build visible resting pages (crisp native AwAUI DOM!)
        var visibleSheets = new NodeList(2);
        if (leftPage > 0)
        {
            visibleSheets.Add(BuildSheetSlot(leftPage, resolvedPages[leftPage - 1], restBookX, 0.0, pageW, pageH));
        }
        if (rightPage > 0)
        {
            visibleSheets.Add(BuildSheetSlot(rightPage, resolvedPages[rightPage - 1], restBookX + pageW, 0.0, pageW, pageH));
        }

        // Stage adjacent turn pages offscreen (opacity: 0 on parent wrapper; children remain opacity: 1 for CaptureSubtreeSnapshot!)
        var stagedSheets = new NodeList(4);
        AddStagedIfDistinct(stagedSheets, resolvedPages, 2 * shown + 2, leftPage, rightPage, pageW, pageH);
        AddStagedIfDistinct(stagedSheets, resolvedPages, 2 * shown + 3, leftPage, rightPage, pageW, pageH);
        AddStagedIfDistinct(stagedSheets, resolvedPages, 2 * shown - 1, leftPage, rightPage, pageW, pageH);
        AddStagedIfDistinct(stagedSheets, resolvedPages, 2 * shown - 2, leftPage, rightPage, pageW, pageH);

        string bleedStyle = FormattableString.Invariant(
            $"left: -{PageCurlRenderer.SideBleed:0}px; top: -{PageCurlRenderer.TopBleed:0}px; width: {bookW + PageCurlRenderer.SideBleed * 2.0:0.##}px; height: {pageH + PageCurlRenderer.TopBleed + PageCurlRenderer.BottomBleed:0.##}px;");

        var underCanvas = new DrawingSurface(_paintUnder)
        {
            Ref = _underCanvasRef,
            ClipToBounds = false,
            Width = (float)(bookW + PageCurlRenderer.SideBleed * 2.0),
            Height = (float)(pageH + PageCurlRenderer.TopBleed + PageCurlRenderer.BottomBleed),
            Class = "pointer-events-none absolute block",
            Style = bleedStyle + " z-index: 0;",
        };
        underCanvas.Attributes["data-slot"] = "arc-page-curl-under";

        var stagingHost = new Div
        {
            Class = "pointer-events-none absolute left-0 top-0",
            Style = FormattableString.Invariant($"width: {pageW:0.##}px; height: {pageH:0.##}px; opacity: 0; z-index: 1;"),
            Children = stagedSheets,
        };
        stagingHost.Attributes["aria-hidden"] = "true";

        var visibleHost = new Div
        {
            Ref = _visiblePagesRef,
            Class = "pointer-events-none absolute inset-0",
            Style = _visibleHidden ? "z-index: 10; opacity: 0;" : "z-index: 10;",
            Children = visibleSheets,
        };

        var overCanvas = new DrawingSurface(_paintOver)
        {
            Ref = _overCanvasRef,
            ClipToBounds = false,
            Width = (float)(bookW + PageCurlRenderer.SideBleed * 2.0),
            Height = (float)(pageH + PageCurlRenderer.TopBleed + PageCurlRenderer.BottomBleed),
            Class = "pointer-events-none absolute block",
            Style = bleedStyle + " z-index: 20;",
        };
        overCanvas.Attributes["data-slot"] = "arc-page-curl-surface";

        var stageChildren = new NodeList(5)
        {
            underCanvas,
            stagingHost,
            visibleHost,
            overCanvas,
        };

        if (hasHint)
        {
            bool alignRight = rightPage != 0;
            double hintAnchorRight = Math.Max(0.0, bookW - (restBookX + 2.0 * pageW));
            double hintAnchorLeft = Math.Max(0.0, restBookX);
            string hintPosStyle = alignRight
                ? FormattableString.Invariant($"top: {pageH + 10.0:0.##}px; right: {hintAnchorRight:0.##}px; opacity: {_hintOpacity:0.###};")
                : FormattableString.Invariant($"top: {pageH + 10.0:0.##}px; left: {hintAnchorLeft:0.##}px; opacity: {_hintOpacity:0.###};");

            Node hintInner = HintNode ?? new Div
            {
                Class = "inline-flex items-center gap-1.5 text-xs text-muted",
                Children =
                [
                    new UIText(Hint!),
                    ArcSpecialParts.Glyph(s_arrowUpRight, "size-3.5 shrink-0 pointer-events-none"),
                ],
            };

            var hintWrap = new Div
            {
                Ref = _hintRef,
                Class = "pointer-events-none absolute",
                Style = hintPosStyle + " z-index: 25;",
                Children = [hintInner],
            };
            hintWrap.Attributes["data-slot"] = "arc-page-curl-hint";
            stageChildren.Add(hintWrap);
        }

        var bookSurface = new Div
        {
            Ref = _bookRef,
            TabIndex = 0,
            Role = Role.Group,
            Class = "relative select-none outline-none rounded-[8px] focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-4 focus-visible:ring-offset-background",
            Style = FormattableString.Invariant($"width: {bookW:0.##}px; height: {pageH + hintAreaH:0.##}px; overflow: visible; cursor: {(IsDragging ? "grabbing" : "pointer")};"),
            OnPointerEnter = HandlePointerEnter,
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = HandlePointerLeave,
            OnPointerDown = HandlePointerDown,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnKeyDown = HandleKeyDown,
            Children = stageChildren,
        };
        bookSurface.Attributes["aria-label"] = Label;
        bookSurface.Attributes["data-slot"] = "arc-page-curl-book";
        bookSurface.Attributes["data-dragging"] = IsDragging ? "true" : "false";
        bookSurface.Attributes["data-turning"] = IsTurning ? "true" : "false";

        var rootChildren = new NodeList(3) { bookSurface };

        if (ShowControls)
        {
            bool canPrev = shown > 0;
            bool canNext = shown < lastSpread;
            var (countLead, countTotal) = FormatCount(shown, _pageCount);

            var prevBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex h-8 w-8 items-center justify-center rounded-control text-foreground transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    canPrev ? "hover:bg-surface-muted cursor-pointer" : "opacity-35 cursor-not-allowed"),
                Disabled = !canPrev,
                OnClick = _ => PreviousSpread(),
                Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-4 pointer-events-none")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["aria-label"] = "Previous page";
            prevBtn.Attributes["data-slot"] = "arc-page-curl-prev";

            var nextBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex h-8 w-8 items-center justify-center rounded-control text-foreground transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    canNext ? "hover:bg-surface-muted cursor-pointer" : "opacity-35 cursor-not-allowed"),
                Disabled = !canNext,
                OnClick = _ => NextSpread(),
                Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-4 pointer-events-none")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["aria-label"] = "Next page";
            nextBtn.Attributes["data-slot"] = "arc-page-curl-next";

            var countReadout = new Div
            {
                Class = "inline-flex items-center justify-center gap-1.5 text-sm tabular-nums",
                Style = "min-width: 120px;",
                Children =
                [
                    new UIText(countLead) { Class = "font-medium text-foreground" },
                    new UIText(countTotal) { Class = "text-muted" },
                ],
            };
            countReadout.Attributes["data-slot"] = "arc-page-curl-count";

            var controlsRow = new Div
            {
                Class = "flex items-center justify-center gap-3",
                Style = "margin-top: 6px;",
                Children = [prevBtn, countReadout, nextBtn],
            };
            controlsRow.Attributes["data-slot"] = "arc-page-curl-controls";
            rootChildren.Add(controlsRow);
        }

        // Visually-hidden live status readout matching official Arc PART_Status
        var statusLine = new UIText(FormatStatus(shown, _pageCount))
        {
            Class = "sr-only",
        };
        statusLine.Attributes["aria-live"] = "polite";
        statusLine.Attributes["data-slot"] = "arc-page-curl-status";
        rootChildren.Add(statusLine);

        return ArcSpecialParts.Style(
            new Div
            {
                Style = FormattableString.Invariant($"width: {bookW:0.##}px; overflow: visible;"),
                Children = rootChildren,
            },
            "arc-page-curl",
            "inline-flex flex-col items-center text-foreground",
            Class,
            Rest);
    }

    private Node BuildSheetSlot(int pageNumber, Node content, double left, double top, double w, double h)
    {
        if (!_pageRefs.TryGetValue(pageNumber, out var slotRef))
        {
            slotRef = new Ref<Element>();
            _pageRefs[pageNumber] = slotRef;
        }
        var sheet = new Div
        {
            Key = $"sheet-{pageNumber}",
            Ref = slotRef,
            Class = "absolute overflow-hidden rounded-[3px] border border-border-subtle bg-surface-raised text-foreground",
            Style = FormattableString.Invariant($"left: {left:0.##}px; top: {top:0.##}px; width: {w:0.##}px; height: {h:0.##}px; z-index: 0;"),
            Children = [content],
        };
        sheet.Attributes["data-slot"] = "arc-page-curl-sheet";
        sheet.Attributes["data-page"] = pageNumber.ToString(CultureInfo.InvariantCulture);
        return sheet;
    }

    private void AddStagedIfDistinct(
        NodeList target,
        IReadOnlyList<Node> pages,
        int pageNumber,
        int leftPage,
        int rightPage,
        double w,
        double h)
    {
        if (pageNumber < 1 || pageNumber > pages.Count || pageNumber == leftPage || pageNumber == rightPage)
        {
            return;
        }
        target.Add(BuildSheetSlot(pageNumber, pages[pageNumber - 1], 0.0, 0.0, w, h));
    }

    // ------------------------------------------------------------------ Page Resolution

    private IReadOnlyList<Node> ResolvePageNodes()
    {
        if (Children is { Count: > 0 })
        {
            var list = new List<Node>(Children.Count);
            for (int i = 0; i < Children.Count; i++)
            {
                list.Add(Children[i]);
            }
            return list;
        }
        if (PageNodes is { Count: > 0 })
        {
            return PageNodes;
        }
        if (Front is not null || Back is not null)
        {
            return [Front ?? new Div { Class = "h-full w-full bg-surface-raised" }, Back ?? new Div { Class = "h-full w-full bg-surface-raised" }];
        }
        if (Items is { Count: > 0 })
        {
            var list = new List<Node>(Items.Count);
            var tpl = PageTemplate;
            for (int i = 0; i < Items.Count; i++)
            {
                object item = Items[i];
                list.Add(tpl is not null ? tpl(item) : BuildDefaultItemLeaf(item));
            }
            return list;
        }
        var legacy = Pages is { Count: > 0 } ? Pages : s_defaultPages;
        var built = new List<Node>(legacy.Count);
        for (int i = 0; i < legacy.Count; i++)
        {
            built.Add(BuildLegacyPageLeaf(legacy[i], i, legacy.Count));
        }
        return built;
    }

    private static Node BuildDefaultItemLeaf(object item)
        => new Div
        {
            Class = "flex h-full w-full items-center p-6",
            Children = [new UIText(item?.ToString() ?? "") { Class = "text-lg font-semibold leading-snug text-foreground" }],
        };

    private static Node BuildLegacyPageLeaf(PageCurlPage page, int index, int total)
    {
        // Cover (page 1) and back cover (even last page) get refined dark linen editorial styling
        bool isFrontCover = index == 0;
        bool isBackCover = total >= 2 && total % 2 == 0 && index == total - 1;
        if (isFrontCover)
        {
            return new Div
            {
                Class = "relative flex h-full w-full flex-col justify-between p-6",
                Style = "background-color: #24201D; background-image: linear-gradient(155deg, #322C27 0%, #24201D 60%, #191614 100%); color: #F5F2EC;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            new UIText(page.Title) { Class = "text-[11px] font-medium uppercase tracking-widest", Style = "color: rgba(245,242,236,0.72);" },
                            new UIText(page.Folio) { Class = "font-mono text-[11px] tabular-nums", Style = "color: rgba(245,242,236,0.55);" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-2.5",
                        Children =
                        [
                            new Div { Style = "width: 28px; height: 2px; background: rgba(245,242,236,0.45); border-radius: 99px;" },
                            new UIText(page.Subtitle) { Class = "font-semibold leading-tight", Style = "font-size: 22px; color: #FFFFFF;" },
                            new UIText(page.Body) { Class = "text-xs leading-relaxed", Style = "color: rgba(245,242,236,0.74);" },
                        ],
                    },
                ],
            };
        }

        if (isBackCover)
        {
            return new Div
            {
                Class = "relative flex h-full w-full flex-col justify-between p-6",
                Style = "background-color: #24201D; background-image: linear-gradient(160deg, #2B2622 0%, #1E1B18 100%); color: #F5F2EC;",
                Children =
                [
                    new UIText(page.Title) { Class = "text-[11px] font-medium uppercase tracking-widest", Style = "color: rgba(245,242,236,0.55);" },
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new UIText(page.Subtitle) { Class = "text-sm font-semibold", Style = "color: #FFFFFF;" },
                            new UIText(page.Body) { Class = "text-xs leading-relaxed", Style = "color: rgba(245,242,236,0.68);" },
                        ],
                    },
                ],
            };
        }

        bool isLeft = index % 2 == 1;
        return new Div
        {
            Class = "flex h-full w-full flex-col justify-between p-6",
            Children =
            [
                new UIText(page.Title) { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted" },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new UIText(page.Subtitle) { Class = "font-semibold leading-snug text-foreground", Style = "font-size: 18px;" },
                        new UIText(page.Body) { Class = "text-xs leading-relaxed text-secondary" },
                    ],
                },
                new Div
                {
                    Class = isLeft ? "flex justify-start" : "flex justify-end",
                    Children = [new UIText(page.Folio) { Class = "font-mono text-[11px] tabular-nums text-muted" }],
                },
            ],
        };
    }

    // ------------------------------------------------------------------ Helpers & Motion

    private bool IsFullMotion => (MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel) == ArcMotionLevel.Full;
    private int LastSpread => Math.Max(0, SpreadCount - 1);
    private bool CanTurn(int dir) => dir > 0 ? _shown < LastSpread : dir < 0 && _shown > 0;
    private double OffsetOf(int spread) => PageCurlGeometry.BookOffset(spread, _pageCount, _w);
    private CurlPoint CornerFor(int dir, bool bottom) => PageCurlGeometry.CornerOf(dir, bottom, _w, _h);
    private TimeSpan CurrentNow() => Root?.Clock?.Now ?? TimeSpan.Zero;

    private static (string Spread, string Total) FormatCount(int shown, int pageCount)
    {
        if (pageCount == 0) return ("", "");
        if (shown == 0) return ("Cover", FormattableString.Invariant($"{pageCount} pages"));
        int left = PageCurlGeometry.LeftPage(shown, pageCount);
        int right = PageCurlGeometry.RightPage(shown, pageCount);
        return (
            right == 0 ? FormattableString.Invariant($"Page {left}") : FormattableString.Invariant($"Pages {left}–{right}"),
            FormattableString.Invariant($"of {pageCount}"));
    }

    private static string FormatStatus(int shown, int pageCount)
    {
        if (pageCount == 0) return "No pages";
        int left = PageCurlGeometry.LeftPage(shown, pageCount);
        int right = PageCurlGeometry.RightPage(shown, pageCount);
        return (left, right) switch
        {
            (0, var r) => FormattableString.Invariant($"Page {r} of {pageCount}"),
            (var l, 0) => FormattableString.Invariant($"Page {l} of {pageCount}"),
            _ => FormattableString.Invariant($"Page {left} and {right} of {pageCount}"),
        };
    }

    private void GoToExternal(int spread)
    {
        spread = Math.Clamp(spread, 0, LastSpread);
        if (spread == _shown && _mode == TurnMode.Rest) return;
        if (_mode != TurnMode.Rest)
        {
            FinishNow();
        }
        if (spread == _shown) return;
        int step = spread - _shown;
        if (Math.Abs(step) == 1 && IsFullMotion && IsMounted && _w > 0.0)
        {
            TurnBy(step, raise: false);
            return;
        }
        AbortTurn();
        _shown = spread;
        _reportedSpread = spread;
        _spreadState.Value = spread;
        SyncVisualLayers();
    }

    private bool TurnBy(int dir, bool raise)
    {
        if (!CanTurn(dir) || _mode == TurnMode.Drag)
        {
            return false;
        }
        if (_mode != TurnMode.Rest)
        {
            FinishNow();
            if (!CanTurn(dir))
            {
                return false;
            }
        }

        MarkInteracted();
        int targetSpread = Math.Clamp(_shown + dir, 0, LastSpread);

        if (!IsFullMotion || !IsMounted || _w <= 0.0 || Root?.Clock is null)
        {
            AbortTurn();
            Commit(dir, raise);
            return true;
        }

        // Notify listeners deterministically for guaranteed click/key/tap turns so immediate assertions
        // (and linked readouts) stay in sync while the 360 ms physical arc animates smoothly.
        if (raise && _reportedSpread != targetSpread)
        {
            _reportedSpread = targetSpread;
            OnSpreadChanged?.Invoke(targetSpread);
        }

        var residue = PeekResidue(dir);
        BeginTurn(dir, bottom: true);
        _residue = residue;
        _raise = false; // already raised above if needed
        _mode = TurnMode.Arc;
        _arcVal = 0.0;
        _arcVel = 0.0;

        SyncVisualLayers();
        EnsureAnimTimer();
        return true;
    }

    private CurlVector PeekResidue(int dir)
    {
        if (_mode == TurnMode.Rest && _peekDir == dir && _liftVal > 0.002)
        {
            var peek = PageCurlGeometry.PeekPoint(default, dir, _peekBottom, _liftVal, _w);
            return new CurlVector(peek.X, peek.Y);
        }
        return default;
    }

    private void BeginTurn(int dir, bool bottom)
    {
        CancelPeek();
        _turnId++;
        _dir = dir;
        _bottom = bottom;
        _corner = CornerFor(dir, bottom);
        _residue = default;
    }

    private void CancelPeek()
    {
        _teaseId++;
        _teasing = false;
        _teaseTimer?.Dispose();
        _teaseTimer = null;
        _wantDir = 0;
        _wantAmount = 0.0;
        _peekDir = 0;
        _hoverDir = 0;
        _liftVal = 0.0;
        _liftVel = 0.0;
    }

    private void AbortTurn()
    {
        _turnId++;
        _mode = TurnMode.Rest;
        _dir = 0;
        _arcVal = 0.0;
        _arcVel = 0.0;
        _settleVx = 0.0;
        _settleVy = 0.0;
        _pressed = false;
        _dragging = false;
        ReleaseCapture();
        UpdateBookDataAttributes();
    }

    private void FinishNow()
    {
        int dir = _dir;
        bool complete = _mode == TurnMode.Arc || (_mode == TurnMode.Settle && _settleComplete);
        bool raise = _mode != TurnMode.Arc && _raise;
        AbortTurn();
        if (complete)
        {
            Commit(dir, raise);
        }
        else
        {
            SyncVisualLayers();
        }
    }

    private void Commit(int dir, bool raise)
    {
        _turnId++;
        _mode = TurnMode.Rest;
        _dir = 0;
        _arcVal = 0.0;
        _arcVel = 0.0;
        _hasTurned = true;
        _shown = Math.Clamp(_shown + dir, 0, LastSpread);
        bool shouldRaise = raise && _reportedSpread != _shown;
        _reportedSpread = _shown;

        if (_spreadState.Peek() != _shown)
        {
            _spreadState.Value = _shown;
        }
        SyncVisualLayers();
        if (shouldRaise)
        {
            OnSpreadChanged?.Invoke(_shown);
        }
    }

    private void MarkInteracted()
    {
        if (_interacted) return;
        _interacted = true;
        _teaseId++;
        _teasing = false;
        _teaseTimer?.Dispose();
        _teaseTimer = null;
        _mountTeaseTimer?.Dispose();
        _mountTeaseTimer = null;

        _hintTarget = 0.0;
        if (!IsFullMotion || Root?.Clock is null)
        {
            _hintOpacity = 0.0;
            ApplyHintOpacity();
        }
        else
        {
            EnsureAnimTimer();
        }
    }

    private void RequestPeek(int dir, bool bottom, double amount)
    {
        _wantDir = dir;
        _wantBottom = bottom;
        _wantAmount = amount;

        if (_mode != TurnMode.Rest) return;
        if (_peekDir == 0 && dir != 0 && amount > 0.0 && CanTurn(dir))
        {
            _peekDir = dir;
            _peekBottom = bottom;
        }
        EnsureAnimTimer();
    }

    private void SetChevron(int dir)
    {
        if (dir != 0)
        {
            _chevronDir = dir;
            _chevronTarget = 1.0;
        }
        else
        {
            _chevronTarget = 0.0;
        }

        if (!IsFullMotion || Root?.Clock is null)
        {
            _chevronOpacity = _chevronTarget;
            if (_chevronOpacity <= 0.001) _chevronDir = 0;
            SyncVisualLayers();
        }
        else
        {
            EnsureAnimTimer();
        }
    }

    // ------------------------------------------------------------------ Animation Loop (Zero DOM Rebuilds)

    private void EnsureAnimTimer()
    {
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            SyncVisualLayers();
            return;
        }
        if (_animTimer is not null)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasLastClock = true;
        ScheduleNextFrame(clock);
    }

    private void ScheduleNextFrame(UIClock clock)
    {
        _animTimer = clock.Schedule(FrameInterval, OnAnimationFrame);
    }

    private void OnAnimationFrame()
    {
        _animTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastClock ? (clock.Now - _lastClock).TotalSeconds : FrameDtSec;
        _lastClock = clock.Now;
        _hasLastClock = true;
        if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

        bool keepGoing = false;

        // 1. Arc turn spring
        if (_mode == TurnMode.Arc)
        {
            bool moving = StepSpringLoose(ref _arcVal, ref _arcVel, 1.0, dt, in s_arcSpring, posEps: 0.0015, velEps: 0.008);
            if (!moving)
            {
                _arcVal = 1.0;
                _arcVel = 0.0;
                Commit(_dir, _raise);
            }
            else
            {
                keepGoing = true;
            }
        }
        // 2. Drag release settle spring
        else if (_mode == TurnMode.Settle)
        {
            bool mx = StepSpringLoose(ref _settleX, ref _settleVx, _settleTarget.X, dt, in s_settleSpring, posEps: 0.45, velEps: 1.5);
            bool my = StepSpringLoose(ref _settleY, ref _settleVy, _settleTarget.Y, dt, in s_settleSpring, posEps: 0.45, velEps: 1.5);
            if (!mx && !my)
            {
                _settleX = _settleTarget.X;
                _settleY = _settleTarget.Y;
                _settleVx = 0.0;
                _settleVy = 0.0;
                if (_settleComplete)
                {
                    Commit(_dir, _raise);
                }
                else
                {
                    AbortTurn();
                }
            }
            else
            {
                keepGoing = true;
            }
        }
        // 3. Corner peek / tease spring (one corner lies flat before another lifts)
        else if (_mode == TurnMode.Rest && (_peekDir != 0 || _wantDir != 0 || _liftVal > 0.001))
        {
            bool switching = _peekDir != 0 && (_wantDir != _peekDir || _wantBottom != _peekBottom || _wantAmount <= 0.0);
            if (switching)
            {
                bool moving = StepSpringLoose(ref _liftVal, ref _liftVel, 0.0, dt, in s_peekSpring, posEps: 0.0015, velEps: 0.006);
                if (!moving)
                {
                    _liftVal = 0.0;
                    _liftVel = 0.0;
                    _peekDir = 0;
                    if (_wantDir != 0 && _wantAmount > 0.0 && CanTurn(_wantDir))
                    {
                        _peekDir = _wantDir;
                        _peekBottom = _wantBottom;
                        keepGoing = true;
                    }
                }
                else
                {
                    keepGoing = true;
                }
            }
            else
            {
                if (_peekDir == 0 && _wantDir != 0 && _wantAmount > 0.0 && CanTurn(_wantDir))
                {
                    _peekDir = _wantDir;
                    _peekBottom = _wantBottom;
                }
                if (_peekDir != 0 && _wantAmount > 0.0)
                {
                    bool moving = StepSpringLoose(ref _liftVal, ref _liftVel, _wantAmount, dt, in s_peekSpring, posEps: 0.0015, velEps: 0.006);
                    if (moving) keepGoing = true;
                }
            }
        }

        // 4. Chevron opacity fade
        if (Math.Abs(_chevronOpacity - _chevronTarget) > 0.002)
        {
            double step = dt / FadeDurationSec;
            _chevronOpacity = _chevronTarget > _chevronOpacity
                ? Math.Min(_chevronTarget, _chevronOpacity + step)
                : Math.Max(_chevronTarget, _chevronOpacity - step);
            if (Math.Abs(_chevronOpacity - _chevronTarget) > 0.002)
            {
                keepGoing = true;
            }
            else
            {
                _chevronOpacity = _chevronTarget;
                if (_chevronOpacity <= 0.001) _chevronDir = 0;
            }
        }

        // 5. Hint opacity fade
        if (Math.Abs(_hintOpacity - _hintTarget) > 0.002)
        {
            double step = dt / FadeDurationSec;
            _hintOpacity = _hintTarget > _hintOpacity
                ? Math.Min(_hintTarget, _hintOpacity + step)
                : Math.Max(_hintTarget, _hintOpacity - step);
            if (Math.Abs(_hintOpacity - _hintTarget) <= 0.002)
            {
                _hintOpacity = _hintTarget;
            }
            else
            {
                keepGoing = true;
            }
            ApplyHintOpacity();
        }

        SyncVisualLayers();

        if (keepGoing && IsMounted)
        {
            ScheduleNextFrame(clock);
        }
    }

    private static bool StepSpringLoose(
        ref double value,
        ref double velocity,
        double target,
        double dt,
        in SpringSpec spec,
        double posEps,
        double velEps)
    {
        double dx = value - target;
        if (Math.Abs(dx) < posEps && Math.Abs(velocity) < velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        return Math.Abs(nextDx) >= posEps || Math.Abs(nextV) >= velEps;
    }

    // ------------------------------------------------------------------ Frame Calculation & Painting

    private bool TryCurl(out int dir, out bool bottom, out CurlPoint corner, out CurlPoint pointer)
    {
        dir = 0;
        bottom = false;
        corner = default;
        pointer = default;
        switch (_mode)
        {
            case TurnMode.Rest:
                if (_peekDir == 0 || _liftVal < 0.002 || !CanTurn(_peekDir))
                {
                    return false;
                }
                dir = _peekDir;
                bottom = _peekBottom;
                corner = CornerFor(dir, bottom);
                pointer = PageCurlGeometry.PeekPoint(corner, dir, bottom, _liftVal, _w);
                return true;

            case TurnMode.Drag:
                dir = _dir;
                bottom = _bottom;
                corner = _corner;
                pointer = _pointer;
                return true;

            case TurnMode.Settle:
                dir = _dir;
                bottom = _bottom;
                corner = _corner;
                pointer = new CurlPoint(_settleX, _settleY);
                return true;

            default:
            {
                dir = _dir;
                bottom = _bottom;
                corner = _corner;
                double t = _arcVal;
                var arc = PageCurlGeometry.ArcPoint(corner, bottom, t, _w, _h);
                pointer = new CurlPoint(arc.X + _residue.X * (1.0 - t), arc.Y + _residue.Y * (1.0 - t));
                return true;
            }
        }
    }

    private void RecomputeFrameState()
    {
        int n = _pageCount;
        bool haveCurl = TryCurl(out int dir, out _, out var corner, out var pointer);
        PageCurlFold fold = default;
        double progress = 0.0;

        if (haveCurl)
        {
            fold = PageCurlGeometry.Fold(corner, pointer, _w);
            progress = PageCurlGeometry.Progress(dir, corner, fold.IsValid ? fold.Pointer : corner, _w);
        }

        double fromOffset = OffsetOf(_shown);
        double toOffset = haveCurl ? OffsetOf(_shown + dir) : fromOffset;
        double bookX = fromOffset + (toOffset - fromOffset) * progress;

        int toSpread = haveCurl ? _shown + dir : _shown;
        double leftOcc = Lerp(PageCurlGeometry.LeftPage(_shown, n) != 0 ? 1.0 : 0.0, PageCurlGeometry.LeftPage(toSpread, n) != 0 ? 1.0 : 0.0, progress);
        double rightOcc = Lerp(PageCurlGeometry.RightPage(_shown, n) != 0 ? 1.0 : 0.0, PageCurlGeometry.RightPage(toSpread, n) != 0 ? 1.0 : 0.0, progress);

        int stay = 0, front = 0, back = 0, under = 0;
        if (haveCurl)
        {
            if (dir > 0)
            {
                stay = PageCurlGeometry.LeftPage(_shown, n);
                front = PageCurlGeometry.RightPage(_shown, n);
                back = 2 * _shown + 2 <= n ? 2 * _shown + 2 : 0;
                under = PageCurlGeometry.RightPage(_shown + 1, n);
            }
            else
            {
                stay = PageCurlGeometry.RightPage(_shown, n);
                front = PageCurlGeometry.LeftPage(_shown, n);
                back = _shown >= 1 ? 2 * _shown - 1 : 0;
                under = PageCurlGeometry.LeftPage(_shown - 1, n);
            }
        }

        _frameState = new PageCurlFrameState
        {
            PageWidth = _w,
            PageHeight = _h,
            BookX = bookX,
            LeftOccupancy = leftOcc,
            RightOccupancy = rightOcc,
            HaveCurl = haveCurl,
            CurlDir = dir,
            Fold = fold,
            Progress = progress,
            IsRestMode = _mode == TurnMode.Rest,
            ChevronDir = _chevronDir,
            ChevronOpacity = _chevronOpacity,
            StayPage = stay,
            UnderPage = under,
            FrontPage = front,
            BackPage = back,
        };
    }

    private void SyncVisualLayers()
    {
        RecomputeFrameState();

        // Hide live resting DOM pages only while actively curling so crisp vectors show at rest
        // and cached 2x snapshots composite smoothly with polygon clipping and affine flap transforms while curling!
        bool hideResting = _frameState.HaveCurl;
        if (hideResting)
        {
            // Eagerly capture all 4 involved sheets outside RenderPipeline.Paint (O(1) dictionary hit once cached)
            EnsurePageBitmap(_frameState.StayPage);
            EnsurePageBitmap(_frameState.UnderPage);
            EnsurePageBitmap(_frameState.FrontPage);
            EnsurePageBitmap(_frameState.BackPage);
            if (!_visibleHidden)
            {
                _visibleHidden = true;
                _visiblePagesRef.Current?.SetStyleOverride("opacity", "0");
            }
        }
        else if (_visibleHidden)
        {
            _visibleHidden = false;
            // "1", not null: a rebuild during the turn bakes opacity 0 into the node.
            _visiblePagesRef.Current?.SetStyleOverride("opacity", "1");
        }

        bool isDark = ArcThemeManager.PeekTokens().IsDark;
        var underKey = (_frameState.BookX, _frameState.LeftOccupancy, _frameState.RightOccupancy, _w, _h, isDark);
        if (underKey != _underDrawn)
        {
            _underDrawn = underKey;
            (_underCanvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        (_overCanvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private Bitmap? EnsurePageBitmap(int pageNumber)
    {
        if (pageNumber <= 0) return null;
        if (_pageBitmaps.TryGetValue(pageNumber, out var cached) && !cached.IsDisposed)
        {
            return cached;
        }
        if (!_pageRefs.TryGetValue(pageNumber, out var slotRef) || slotRef.Current is not { } el)
        {
            return null;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f || rect.Height <= 1f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 1f || rect.Height <= 1f)
        {
            return null;
        }
        var bmp = el.CaptureSubtreeSnapshot(SnapshotScale, Color.Transparent);
        if (bmp is not null)
        {
            _pageBitmaps[pageNumber] = bmp;
        }
        return bmp;
    }

    private void PaintUnder(DrawingSurfacePaintContext ctx)
    {
        PageCurlRenderer.PaintBookShadows(ctx.DrawingContext, in _frameState, ArcThemeManager.PeekTokens());
    }

    private void PaintOver(DrawingSurfacePaintContext ctx)
    {
        PageCurlRenderer.PaintOverlayAndCurl(ctx.DrawingContext, in _frameState, EnsurePageBitmap, ArcThemeManager.PeekTokens());
    }

    private void ApplyHintOpacity()
    {
        if (_hintRef.Current is { } hintEl)
        {
            hintEl.SetStyleOverride("opacity", _hintOpacity.ToString("0.###", CultureInfo.InvariantCulture));
        }
    }

    private void UpdateBookDataAttributes()
    {
        if (_bookRef.Current is not { } bookEl) return;
        bookEl.SetAttributeOverride("data-dragging", IsDragging ? "true" : "false");
        bookEl.SetAttributeOverride("data-turning", IsTurning ? "true" : "false");
        bookEl.SetStyleOverride("cursor", IsDragging ? "grabbing" : "pointer");
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    // ------------------------------------------------------------------ Pointer & Keyboard Handling

    private CurlPoint LocalPoint(PointerEvent e)
    {
        if (_bookRef.Current is not { } el)
        {
            return CurlPoint.From(e.Position);
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        return new CurlPoint(e.Position.X - rect.Left, e.Position.Y - rect.Top);
    }

    private void HandlePointerEnter(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse
            && Tease
            && !_hasTurned
            && !_interacted
            && _shown == 0
            && IsFullMotion
            && _mode == TurnMode.Rest)
        {
            var now = CurrentNow();
            if (!_lastTeaseTime.HasValue || (now - _lastTeaseTime.Value).TotalMilliseconds >= 2500.0)
            {
                PlayTease(0.125);
            }
        }
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (_pressed) return;
        _hoverDir = 0;
        SetChevron(0);
        if (_mode == TurnMode.Rest && !_teasing)
        {
            RequestPeek(0, bottom: false, 0.0);
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (_pressed) return;
        if (e.PointerType == PointerType.Mouse && !e.Buttons.HasFlag(PointerButtons.Left) && e.Button != PointerButtons.Left)
        {
            return;
        }

        var pos = LocalPoint(e);
        var now = e.Timestamp > TimeSpan.Zero ? e.Timestamp : CurrentNow();

        // Catching a settling sheet mid-flight grabs it seamlessly right where it is!
        if (_mode == TurnMode.Settle)
        {
            MarkInteracted();
            _turnId++;
            var at = new CurlPoint(_settleX, _settleY);
            _mode = TurnMode.Drag;
            _pressed = true;
            _dragging = true;
            _swapOnly = false;
            _dragBase = at;
            _dragStart = pos;
            _pointer = at;
            _velocity.Reset();
            _velocity.AddSample(pos, now);
            CapturePointer(e.PointerId);
            UpdateBookDataAttributes();
            SyncVisualLayers();
            return;
        }

        if (_mode != TurnMode.Rest) return;

        double bx = pos.X - _frameState.BookX;
        int dir = 0;
        if (pos.Y >= 0.0 && pos.Y <= _h)
        {
            if (bx >= _w && bx <= 2.0 * _w && CanTurn(1))
            {
                dir = 1;
            }
            else if (bx >= 0.0 && bx < _w && CanTurn(-1))
            {
                dir = -1;
            }
        }
        if (dir == 0) return;

        _pressed = true;
        _dragging = false;
        _swapOnly = false;
        _pressDir = dir;
        _pressBottom = pos.Y > _h / 2.0;
        _pressStart = pos;
        _velocity.Reset();
        _velocity.AddSample(pos, now);
        if (e.PointerType == PointerType.Mouse)
        {
            CapturePointer(e.PointerId);
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        var pos = LocalPoint(e);
        if (_pressed)
        {
            DragMove(e, pos);
            return;
        }
        if (e.PointerType == PointerType.Mouse)
        {
            HandleHover(pos);
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (!_pressed) return;
        var pos = LocalPoint(e);
        var now = e.Timestamp > TimeSpan.Zero ? e.Timestamp : CurrentNow();
        _pressed = false;
        ReleaseCapture();

        if (!_dragging)
        {
            TurnBy(_pressDir, raise: true);
            return;
        }

        _dragging = false;
        UpdateBookDataAttributes();

        if (_swapOnly)
        {
            double moved = _pressDir > 0 ? _pressStart.X - pos.X : pos.X - _pressStart.X;
            if (moved >= 48.0)
            {
                MarkInteracted();
                Commit(_pressDir, raise: true);
            }
            return;
        }

        EndDrag(now);
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (!_pressed) return;
        _pressed = false;
        ReleaseCapture();
        if (_dragging)
        {
            _dragging = false;
            UpdateBookDataAttributes();
            if (!_swapOnly)
            {
                EndDrag(_velocity.LastSampleTime ?? CurrentNow());
            }
        }
    }

    private void DragMove(PointerEvent e, CurlPoint pos)
    {
        var now = e.Timestamp > TimeSpan.Zero ? e.Timestamp : CurrentNow();
        _velocity.AddSample(pos, now);

        if (!_dragging)
        {
            double dx = pos.X - _pressStart.X;
            double dy = pos.Y - _pressStart.Y;
            bool touch = e.PointerType != PointerType.Mouse;
            if (Math.Sqrt(dx * dx + dy * dy) < (touch ? TouchDragThreshold : DragThreshold))
            {
                return;
            }
            if (touch && Math.Abs(dy) > Math.Abs(dx))
            {
                _pressed = false;
                return;
            }

            MarkInteracted();
            _dragging = true;
            if (touch)
            {
                CapturePointer(e.PointerId);
            }
            if (!IsFullMotion)
            {
                _swapOnly = true;
                UpdateBookDataAttributes();
                return;
            }

            var residue = PeekResidue(_pressDir);
            BeginTurn(_pressDir, _pressBottom);
            _mode = TurnMode.Drag;
            _dragBase = new CurlPoint(_corner.X + residue.X, _corner.Y + residue.Y);
            _dragStart = pos;
            _pointer = _dragBase;
            UpdateBookDataAttributes();
            SyncVisualLayers();
            return;
        }

        if (_swapOnly) return;

        double targetX = _dragBase.X + (pos.X - _dragStart.X);
        double targetY = _dragBase.Y + (pos.Y - _dragStart.Y);
        double x = _dir > 0 ? Math.Min(targetX, _corner.X) : Math.Max(targetX, _corner.X);
        _pointer = new CurlPoint(x, Math.Clamp(targetY, -0.25 * _h, 1.25 * _h));
        SyncVisualLayers();
    }

    private void EndDrag(TimeSpan now)
    {
        var fold = PageCurlGeometry.Fold(_corner, _pointer, _w);
        var from = fold.IsValid ? fold.Pointer : _corner;
        double progress = PageCurlGeometry.Progress(_dir, _corner, from, _w);
        var v = _velocity.GetVelocity(now);
        double along = _dir > 0 ? -v.X : v.X;
        bool complete = along > FlickSpeed || (progress > 0.5 && along > -FlickSpeed);

        _settleComplete = complete;
        _raise = complete;
        _mode = TurnMode.Settle;
        _settleX = from.X;
        _settleY = from.Y;
        _settleVx = v.X;
        _settleVy = v.Y;
        _settleTarget = complete ? PageCurlGeometry.FarCorner(_corner, _w) : _corner;

        UpdateBookDataAttributes();
        SyncVisualLayers();
        EnsureAnimTimer();
    }

    private void HandleHover(CurlPoint pos)
    {
        if (_mode != TurnMode.Rest) return;
        double bx = pos.X - _frameState.BookX;
        int dir = 0;
        if (pos.Y >= 0.0 && pos.Y <= _h)
        {
            if (bx >= _w && bx <= 2.0 * _w && CanTurn(1))
            {
                dir = 1;
            }
            else if (bx >= 0.0 && bx < _w && CanTurn(-1))
            {
                dir = -1;
            }
        }
        SetChevron(dir);

        if (!IsFullMotion) return;

        int hot = 0;
        bool bottom = false;
        if (dir != 0)
        {
            var corner = CornerFor(dir, pos.Y > _h / 2.0);
            if (Math.Abs(corner.X - bx) < HoverZone * _w && Math.Abs(corner.Y - pos.Y) < HoverZone * _w)
            {
                hot = dir;
                bottom = pos.Y > _h / 2.0;
            }
        }
        _hoverDir = hot;
        if (hot != 0)
        {
            RequestPeek(hot, bottom, HoverLift);
        }
        else if (_peekDir != 0 && !_teasing)
        {
            RequestPeek(0, bottom: false, 0.0);
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.Key is "ArrowRight" or "PageDown")
        {
            if (NextSpread())
            {
                e.PreventDefault();
            }
        }
        else if (e.Key is "ArrowLeft" or "PageUp")
        {
            if (PreviousSpread())
            {
                e.PreventDefault();
            }
        }
    }

    private void CapturePointer(long pointerId)
    {
        if (_bookRef.Current is { } el)
        {
            _capturedPointerId = pointerId;
            el.SetPointerCapture(pointerId);
        }
    }

    private void ReleaseCapture()
    {
        if (_capturedPointerId is { } pid && _bookRef.Current is { } el)
        {
            _capturedPointerId = null;
            el.ReleasePointerCapture(pid);
        }
        else
        {
            _capturedPointerId = null;
        }
    }
}
