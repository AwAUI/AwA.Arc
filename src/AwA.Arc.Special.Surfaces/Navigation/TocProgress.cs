using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>How a <see cref="TocProgress"/> presents itself.</summary>
public enum TocProgressDisplayMode
{
    /// <summary>The full list in wide viewports, the compact pill button in narrow ones (below 640px).</summary>
    Auto = 0,

    /// <summary>Always the full list with its stepped S-bend rail.</summary>
    List = 1,

    /// <summary>Always one compact pill button with a 20px progress ring and the current section; opens the list in a popup.</summary>
    Compact = 2,

    /// <summary>Backwards-compatible alias for <see cref="List"/>.</summary>
    Sidebar = List,
}

/// <summary>Where a row's section stands for the reader.</summary>
public enum TocProgressRowState
{
    Upcoming,
    Read,
    Active,
}

/// <summary>One heading entry inside <see cref="TocProgress"/>.</summary>
public sealed record TocProgressEntry(
    string Id,
    string Title,
    int Level = 1,
    double Position = 0.0)
{
    /// <summary>Optional <see cref="Ref{T}"/> to the heading element inside a scrolled article.</summary>
    public Ref<Element>? Target { get; init; }

    /// <summary>Optional DOM <c>id</c> of the heading element inside a scrolled article.</summary>
    public string? TargetId { get; init; }

    /// <summary>Direct element reference used internally when auto-collecting marked headings.</summary>
    internal Element? ResolvedElement { get; init; }

    /// <summary>Clamped heading depth (1..3).</summary>
    public int ClampedLevel => Math.Clamp(Level, 1, 3);
}

/// <summary>Arguments raised when the active section changes.</summary>
public sealed record TocProgressActiveChangedArgs(int OldIndex, int NewIndex, TocProgressEntry? Entry);

/// <summary>
/// Words shown and announced by <see cref="TocProgress"/> (English by default).
/// Directly mirrors <c>TKCode.Arc.TocProgressLabels</c>.
/// </summary>
public sealed class TocProgressLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static TocProgressLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static TocProgressLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static TocProgressLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new TocProgressLabels();
        return new TocProgressLabels
        {
            Title = ArcLocalization.Text(localization, "arc.TocProgress.Title", d.Title),
            Percent = percent => ArcLocalization.Text(localization, "arc.TocProgress.Percent", "{0}%", percent),
            Current = ArcLocalization.Text(localization, "arc.TocProgress.Current", d.Current),
            Read = ArcLocalization.Text(localization, "arc.TocProgress.Read", d.Read),
            CompactName = (section, percent) => section is null
                ? ArcLocalization.Text(localization, "arc.TocProgress.CompactNameIdle", "Contents, {0}% read", percent)
                : ArcLocalization.Text(localization, "arc.TocProgress.CompactName", "Contents, {0}, {1}% read", section, percent),
            CompactIdle = ArcLocalization.Text(localization, "arc.TocProgress.CompactIdle", d.CompactIdle),
            TimeLeft = minutes => ArcLocalization.Text(localization, "arc.TocProgress.TimeLeft", "{0} min left", minutes),
            Finished = ArcLocalization.Text(localization, "arc.TocProgress.Finished", d.Finished),
        };
    }

    /// <summary>The heading over the list, and the navigation landmark's accessible name.</summary>
    public string Title { get; set; } = "On this page";

    /// <summary>The percentage beside the heading when <see cref="TocProgress.ShowsTimeLeft"/> is false.</summary>
    public Func<int, string> Percent { get; set; } = static percent => FormattableString.Invariant($"{percent}%");

    /// <summary>Announced for the active section row.</summary>
    public string Current { get; set; } = "current section";

    /// <summary>Announced for already-read section rows.</summary>
    public string Read { get; set; } = "read";

    /// <summary>Compact button accessible name: "Contents, Setup, 42% read".</summary>
    public Func<string?, int, string> CompactName { get; set; } =
        static (section, percent) => section is null
            ? FormattableString.Invariant($"Contents, {percent}% read")
            : FormattableString.Invariant($"Contents, {section}, {percent}% read");

    /// <summary>Compact button label before the first section is reached.</summary>
    public string CompactIdle { get; set; } = "Contents";

    /// <summary>Time left beside the heading from whole minutes left: "4 min left".</summary>
    public Func<int, string> TimeLeft { get; set; } = static minutes => FormattableString.Invariant($"{minutes} min left");

    /// <summary>Shown with a green checkmark beside the heading once the whole article is read.</summary>
    public string Finished { get; set; } = "Finished";
}

/// <summary>
/// A table of contents for a long article that keeps pace with the reader. A thin line runs down the headings
/// and steps sideways into each level's indent with a 14px cubic S-bend; the read part fills in section by section
/// in the accent color, and a 7px marker with a 2px clear gap rides its tip. Minutes left roll beside the title and
/// end on Finished with a check. Choosing a heading glides the article there while the line traces every section.
/// Faithfully ports <c>TKCode.Arc.Special/Navigation/TocProgress</c> 1:1 natively to AwAUI with zero per-frame DOM rebuilds.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Clock subscription is disposed in OnUnmount.")]
public sealed partial class TocProgress : Component
{
    /// <summary>Attribute marking an element inside a scrolled article as a TOC heading (value = heading title).</summary>
    public const string HeadingAttribute = "data-arc-toc-heading";

    /// <summary>Attribute specifying the heading depth (1, 2, or 3) for an element marked with <see cref="HeadingAttribute"/>.</summary>
    public const string LevelAttribute = "data-arc-toc-level";

    private const double FrameDtSec = 1.0 / 60.0;
    private const int PopupZOrder = 1040;
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly FocusOptions s_keyboardFocus = new() { Origin = FocusOrigin.Keyboard, PreventScroll = true };
    private static readonly FocusOptions s_pointerFocus = new() { Origin = FocusOrigin.Pointer, PreventScroll = true };

    private static readonly IReadOnlyList<TocProgressEntry> s_defaultEntries =
    [
        new("overview", "Overview", 1, 0.0),
        new("architecture", "Core architecture", 1, 0.22),
        new("motion-model", "Spring motion model", 2, 0.44),
        new("bends", "Stepped S-bend rail", 3, 0.62),
        new("theming", "Semantic design tokens", 2, 0.78),
        new("accessibility", "Keyboard & reduced motion", 1, 0.94),
    ];

    /// <summary>
    /// Marks <paramref name="node"/> as a section heading inside a scrollable article so <see cref="TocProgress"/>
    /// discovers it automatically in document order when <see cref="Target"/> is connected.
    /// </summary>
    public static T Heading<T>(T node, string title, int level = 1) where T : ElementNode
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Attributes[HeadingAttribute] = title;
        node.Attributes[LevelAttribute] = Math.Clamp(level, 1, 3).ToString(CultureInfo.InvariantCulture);
        return node;
    }

    private readonly string _popupId = ArcSpecialParts.NextId("arc-toc-progress-popup");

    // Discrete structural states only — NEVER mutated inside animation frames.
    private readonly State<bool> _compactOpenState = new(false);
    private readonly State<bool> _viewportCompactState = new(false);
    private readonly State<int> _discoveredVersion = new(0);

    // Element refs for imperative zero-DOM-rebuild updates & layout measurements
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _listWrapRef = new();
    private readonly Ref<Element> _railRef = new();
    private readonly Ref<Element> _headerMetaRef = new();
    private readonly Ref<Element> _compactBtnRef = new();
    private readonly Ref<Element> _compactRingRef = new();
    private readonly Ref<Element> _compactLabelRef = new();
    private readonly Ref<Element> _popupPosRef = new();
    private readonly Ref<Element> _popupPanelRef = new();
    private readonly List<Ref<Element>> _rowRefs = [];

    // Pure geometry & DrawingSurface painters
    private readonly TocProgressRailEngine _rail = new();
    private readonly TocProgressHeaderEngine _headerEngine = new();

    // Effective entries & heading layout coordinates
    private readonly List<TocProgressEntry> _effective = [];
    private double[] _tops = [];
    private TocProgressRowState[] _rowStates = [];
    private int _hoveredRow = -1;
    private int _focusedRow = -1;
    private bool _focusVisibleRow;

    // Live scroll controller & root layout lifecycle
    private ScrollController? _watched;
    private UIRoot? _layoutRoot;
    private double _lastTargetViewportH = double.NaN;
    private double _lastTargetContentH = double.NaN;
    private bool _targetEverTracked;

    // Spring-driven reading position & smooth scroll glide state
    private double _reading;
    private double _readingVel;
    private double _readingTarget;
    private bool _readingAnimating;

    private bool _scrollGlideActive;
    private double _scrollGlidePos;
    private double _scrollGlideVel;
    private double _scrollGlideTarget;
    private double _lastSetOffset = double.NaN;

    // Pinned section when article ends before heading reaches the reading line
    private int _pin = -1;
    private bool _pinDown;
    private double _pinOffset;
    private bool _before = true;

    // Current computed status
    private int _activeIndex = -1;
    private double _progress;
    private double _estimatedMinutes;
    private int _shownPercent = -1;
    private int _shownMinutes = int.MinValue;
    private bool _isDone;

    // Popup anchored position & animation
    private float _popupX;
    private float _popupY;
    private bool _popupHasPlaced;
    private bool _openedByKeyboard;

    // Frame timer
    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private Action? _frameCallback;

    // Prop change tracking
    private bool _initialized;
    private bool _readyNotified;
    private IReadOnlyList<TocProgressEntry>? _lastEntriesProp;
    private int? _lastControlledActiveProp;
    private double? _lastControlledProgressProp;
    private double _lastReadingOffsetProp = double.NaN;
    private double _lastActivationRatioProp = double.NaN;
    private double _lastReadingTimeProp = double.NaN;
    private bool _lastShowsTimeLeftProp = true;
    private bool _lastShowsPercentProp = true;
    private TocProgressLabels? _lastLabelsProp;
    private string? _lastTitleProp;

    #region Public Properties & API

    /// <summary>Heading over the list (defaults to <c>"On this page"</c>; overrides <see cref="TocProgressLabels.Title"/> if changed).</summary>
    public string Title { get; set; } = "On this page";

    /// <summary>Explicit sections in article order. Leave null/empty to auto-collect headings marked with <see cref="Heading{T}"/> inside <see cref="Target"/>.</summary>
    public IReadOnlyList<TocProgressEntry>? Entries { get; set; }

    /// <summary>Optional controlled active section index (standalone mode when <see cref="Target"/> is not set).</summary>
    public int? ActiveIndex { get; set; }

    /// <summary>Optional controlled overall progress 0..1 (standalone mode when <see cref="Target"/> is not set).</summary>
    public double? Progress { get; set; }

    /// <summary>Article's <see cref="ScrollController"/> whose scroll position this TOC tracks and glides on heading clicks.</summary>
    public ScrollController? Target { get; set; }

    /// <summary>Where the reading line sits as a fraction of viewport height from the top (0..1); used when <see cref="ReadingOffset"/> is NaN.</summary>
    public double ActivationRatio { get; set; } = 0.25;

    /// <summary>Where the reading line sits in pixels below the viewport top (NaN uses <see cref="ActivationRatio"/>).</summary>
    public double ReadingOffset { get; set; } = double.NaN;

    /// <summary>Room left above a heading when jumping to it while <see cref="ReadingOffset"/> is NaN (default 16px).</summary>
    public double ScrollMargin { get; set; } = 16.0;

    /// <summary>Reading time of the whole article in minutes. NaN estimates from article words at 230 wpm (or 5 min standalone).</summary>
    public double ReadingTime { get; set; } = double.NaN;

    /// <summary>Whether the rolling minutes-left readout shows beside the title (ending on Finished with a check).</summary>
    public bool ShowsTimeLeft { get; set; } = true;

    /// <summary>Whether the percentage read shows beside the title when <see cref="ShowsTimeLeft"/> is false.</summary>
    public bool ShowsPercent { get; set; } = true;

    /// <summary>Presentation mode: <see cref="TocProgressDisplayMode.Auto"/>, <see cref="TocProgressDisplayMode.List"/>/<see cref="TocProgressDisplayMode.Sidebar"/>, or <see cref="TocProgressDisplayMode.Compact"/>.</summary>
    public TocProgressDisplayMode DisplayMode { get; set; } = TocProgressDisplayMode.Auto;

    /// <summary>Localized labels and accessible names.</summary>
    private TocProgressLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public TocProgressLabels Labels
    {
        get => _labelsOverride ?? TocProgressLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Backwards-compatible active section change callback.</summary>
    public Action<int, TocProgressEntry>? OnActiveChanged { get; set; }

    /// <summary>Full active section change callback including old index and nullable entry (mirrors <c>TKCode.Arc.TocProgress.ActiveChanged</c>).</summary>
    public Action<TocProgressActiveChangedArgs>? OnActiveIndexChanged { get; set; }

    /// <summary>Called once mounted so callers/tests can invoke <see cref="ScrollTo"/>, <see cref="Refresh"/>, or inspect state.</summary>
    public Action<TocProgress>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional HTML/ARIA attributes forwarded onto the root container.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Currently active section index, or -1 before the first heading.</summary>
    public int CurrentActiveIndex => _activeIndex;

    /// <summary>Overall scroll/reading progress (0..1).</summary>
    public double CurrentProgress => _progress;

    /// <summary>Continuous reading position currently rendered along the stepped rail (section index + fraction).</summary>
    public double CurrentReading => _reading;

    /// <summary>True when currently showing the compact pill button instead of the inline list.</summary>
    public bool IsCompact => ResolveIsCompact();

    /// <summary>True when the compact mode popup is open.</summary>
    public bool IsPopupOpen => _compactOpenState.Peek();

    /// <summary>Effective total reading time in minutes (<see cref="ReadingTime"/> or article word-count estimate).</summary>
    public double TotalMinutes
    {
        get
        {
            if (!double.IsNaN(ReadingTime) && ReadingTime > 0.0)
            {
                return ReadingTime;
            }
            if (Target is not null)
            {
                return _estimatedMinutes;
            }
            return 5.0;
        }
    }

    /// <summary>Effective sections currently tracked.</summary>
    public IReadOnlyList<TocProgressEntry> Sections => _effective;

    /// <summary>Flattened rail length in logical pixels.</summary>
    public double LineLength => _rail.LineLength;

    /// <summary>Arc-length distance along the rail to the current marker.</summary>
    public double MarkerDistance => _rail.DistanceAt(_reading);

    /// <summary>2D marker position in list coordinates.</summary>
    public Point MarkerPoint => _rail.MarkerPoint(_reading);

    /// <summary>2D heading anchor point for row <paramref name="index"/> in list coordinates.</summary>
    public Point HeadingPoint(int index) => _rail.HeadingPoint(index);

    /// <summary>Current displayed header meta text ("5 min left", "Finished", "42%", etc.).</summary>
    public string DisplayedHeaderText => _headerEngine.HeaderText;

    /// <summary>Whether the article is currently in the Finished state.</summary>
    public bool IsFinished => _headerEngine.IsFinished;

    /// <summary>Current visual state of row <paramref name="index"/>.</summary>
    public TocProgressRowState GetRowState(int index)
        => index >= 0 && index < _rowStates.Length ? _rowStates[index] : TocProgressRowState.Upcoming;

    /// <summary>Re-collects marked headings from <see cref="Target"/> (or <see cref="Entries"/>), re-estimates words, and recomputes reading position.</summary>
    public void Refresh()
    {
        bool changed = RebuildEffectiveSections();
        if (changed && IsMounted)
        {
            _discoveredVersion.Value = _discoveredVersion.Peek() + 1;
        }
        _shownMinutes = int.MinValue;
        _shownPercent = -1;
        TrackFromSource(animate: false);
        RebuildRailGeometryFromLayout();
        InvalidateCanvases();
    }

    /// <summary>
    /// Scrolls <see cref="Target"/> so section <paramref name="index"/> aligns at <see cref="ReadingOffset"/> (or
    /// <see cref="ScrollMargin"/> below the top), gliding on <see cref="ArcMotionPresets.Smooth"/> at Full motion
    /// and jumping immediately otherwise. In standalone mode, moves the active marker directly to <paramref name="index"/>.
    /// </summary>
    public void ScrollTo(int index) => ScrollToCore(index, keyboard: false);

    /// <summary>Toggles the compact mode popup open/closed.</summary>
    public void ToggleCompactPopup() => SetCompactPopupOpen(!_compactOpenState.Peek(), keyboard: false);

    /// <summary>Closes the compact mode popup if open.</summary>
    public void CloseCompactPopup() => SetCompactPopupOpen(false, keyboard: false);

    #endregion

    #region Lifecycle

    protected override void OnMount()
    {
        AttachRootLayout();
        WatchTarget(Target);
        UpdateViewportCompactFlag();
        Refresh();
        if (!_readyNotified)
        {
            _readyNotified = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopTimer();
        WatchTarget(null);
        DetachRootLayout();
    }

    private void AttachRootLayout()
    {
        if (Root is not { } root || ReferenceEquals(_layoutRoot, root))
        {
            return;
        }
        DetachRootLayout();
        _layoutRoot = root;
        _layoutRoot.LayoutCompleted += OnLayoutCompleted;
    }

    private void DetachRootLayout()
    {
        if (_layoutRoot is not null)
        {
            _layoutRoot.LayoutCompleted -= OnLayoutCompleted;
            _layoutRoot = null;
        }
    }

    private void WatchTarget(ScrollController? target)
    {
        if (ReferenceEquals(_watched, target))
        {
            return;
        }
        if (_watched is not null)
        {
            _watched.Scrolled -= OnTargetScrolled;
        }
        _watched = target;
        _scrollGlideActive = false;
        _pin = -1;
        _lastTargetViewportH = double.NaN;
        _lastTargetContentH = double.NaN;
        _targetEverTracked = false;
        if (_watched is not null)
        {
            _watched.Scrolled += OnTargetScrolled;
        }
    }

    private void OnLayoutCompleted(UIRoot root)
    {
        if (!IsMounted)
        {
            return;
        }

        UpdateViewportCompactFlag();

        // Discover headings inside Target.Element once attached & laid out
        if (Target is { Element: { IsAttached: true } } target)
        {
            bool discovered = false;
            if (Entries is null || Entries.Count == 0)
            {
                discovered = RebuildEffectiveSections();
                if (discovered)
                {
                    _discoveredVersion.Value = _discoveredVersion.Peek() + 1;
                }
            }

            double vpH = target.ViewportSize.Height;
            double ctH = target.ContentSize.Height;
            bool metricsChanged = !_targetEverTracked
                || double.IsNaN(_lastTargetViewportH)
                || Math.Abs(vpH - _lastTargetViewportH) > 0.5
                || Math.Abs(ctH - _lastTargetContentH) > 0.5;

            if (discovered || metricsChanged)
            {
                _lastTargetViewportH = vpH;
                _lastTargetContentH = ctH;
                _targetEverTracked = vpH > 0.5;
                TrackFromSource(animate: false);
            }
        }

        if (RebuildRailGeometryFromLayout())
        {
            (_railRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_compactOpenState.Peek())
        {
            PositionPopup(root);
        }
    }

    private void UpdateViewportCompactFlag()
    {
        if (DisplayMode != TocProgressDisplayMode.Auto || Root is not { } root)
        {
            return;
        }
        float vw = root.ViewportSize.Width;
        if (vw <= 1f)
        {
            return;
        }
        bool narrow = vw < TocProgressTokens.CompactViewportBreakpoint;
        if (narrow != _viewportCompactState.Peek())
        {
            if (!narrow && _compactOpenState.Peek())
            {
                _compactOpenState.Value = false;
            }
            _viewportCompactState.Value = narrow;
        }
    }

    private bool ResolveIsCompact() => DisplayMode switch
    {
        TocProgressDisplayMode.Compact => true,
        TocProgressDisplayMode.List => false,
        _ => _viewportCompactState.Value,
    };

    private TocProgressLabels EffectiveLabels =>
        _labelsOverride ?? TocProgressLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private string EffectiveTitle
    {
        get
        {
            if (string.Equals(Title, "On this page", StringComparison.Ordinal))
            {
                return EffectiveLabels.Title;
            }
            return Title;
        }
    }

    private ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;

    #endregion

    #region Section Discovery & Scroll Tracking

    private bool RebuildEffectiveSections()
    {
        var next = new List<TocProgressEntry>();
        if (Entries is { Count: > 0 })
        {
            for (int i = 0; i < Entries.Count; i++)
            {
                next.Add(Entries[i]);
            }
        }
        else if (Target?.Element is { IsAttached: true } container)
        {
            CollectHeadings(container, next);
        }
        else if (Target is null)
        {
            for (int i = 0; i < s_defaultEntries.Count; i++)
            {
                next.Add(s_defaultEntries[i]);
            }
        }

        if (Target?.Element is { IsAttached: true } article)
        {
            _estimatedMinutes = CountWords(article) / TocProgressMath.WordsPerMinute;
        }
        else
        {
            _estimatedMinutes = 0.0;
        }

        bool changed = next.Count != _effective.Count;
        if (!changed)
        {
            for (int i = 0; i < next.Count; i++)
            {
                if (!string.Equals(next[i].Id, _effective[i].Id, StringComparison.Ordinal)
                    || !string.Equals(next[i].Title, _effective[i].Title, StringComparison.Ordinal)
                    || next[i].ClampedLevel != _effective[i].ClampedLevel
                    || !ReferenceEquals(next[i].ResolvedElement, _effective[i].ResolvedElement))
                {
                    changed = true;
                    break;
                }
            }
        }

        if (!changed && _tops.Length == next.Count && _rowStates.Length == next.Count)
        {
            return false;
        }

        _effective.Clear();
        _effective.AddRange(next);
        _tops = new double[_effective.Count];
        _rowStates = new TocProgressRowState[_effective.Count];

        while (_rowRefs.Count < _effective.Count)
        {
            _rowRefs.Add(new Ref<Element>());
        }
        if (_rowRefs.Count > _effective.Count)
        {
            _rowRefs.RemoveRange(_effective.Count, _rowRefs.Count - _effective.Count);
        }

        return true;
    }

    private static void CollectHeadings(Element root, List<TocProgressEntry> dest)
    {
        var stack = new Stack<Element>();
        for (int i = root.Children.Count - 1; i >= 0; i--)
        {
            stack.Push(root.Children[i]);
        }

        int ordinal = 0;
        while (stack.Count > 0)
        {
            var el = stack.Pop();
            if (el.GetAttribute(HeadingAttribute) is { Length: > 0 } heading)
            {
                int level = 1;
                if (el.GetAttribute(LevelAttribute) is { Length: > 0 } levelStr
                    && int.TryParse(levelStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    level = Math.Clamp(parsed, 1, 3);
                }
                string id = !string.IsNullOrEmpty(el.Id)
                    ? el.Id
                    : FormattableString.Invariant($"toc-heading-{ordinal}");
                dest.Add(new TocProgressEntry(id, heading, level) { ResolvedElement = el });
                ordinal++;
            }
            for (int i = el.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(el.Children[i]);
            }
        }
    }

    private static int CountWords(Element root)
    {
        int words = 0;
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var el = stack.Pop();
            if (el is TextElement te)
            {
                words += TocProgressMath.CountWords(te.TextContent);
            }
            for (int i = el.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(el.Children[i]);
            }
        }
        return words;
    }

    private Element? ResolveHeadingElement(int index)
    {
        if (index < 0 || index >= _effective.Count)
        {
            return null;
        }
        var entry = _effective[index];
        if (entry.ResolvedElement is { IsAttached: true } resolved)
        {
            return resolved;
        }
        if (entry.Target?.Current is { IsAttached: true } targetRef)
        {
            return targetRef;
        }
        if (!string.IsNullOrEmpty(entry.TargetId) && Target?.Element is { IsAttached: true } root)
        {
            return FindElementById(root, entry.TargetId);
        }
        return null;
    }

    private static Element? FindElementById(Element root, string id)
    {
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var el = stack.Pop();
            if (string.Equals(el.Id, id, StringComparison.Ordinal))
            {
                return el;
            }
            for (int i = el.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(el.Children[i]);
            }
        }
        return null;
    }

    private double? TopOf(int index)
    {
        if (Target?.Element is not { IsAttached: true } scroller)
        {
            return null;
        }
        if (ResolveHeadingElement(index) is not { IsAttached: true } heading)
        {
            return null;
        }
        Rect scrollerRect = scroller.GetBoundingClientRect();
        Rect headingRect = heading.GetBoundingClientRect();
        if (!scrollerRect.IsFinite || !headingRect.IsFinite)
        {
            return null;
        }
        return (headingRect.Top - scrollerRect.Top) + Target.OffsetY;
    }

    private void OnTargetScrolled(ScrollEvent e)
    {
        if (Target is { } target)
        {
            if (_scrollGlideActive && Math.Abs(target.OffsetY - _lastSetOffset) > 1.0)
            {
                // The reader took over (wheel, scrollbar, drag, keys): stop gliding and follow immediately.
                _scrollGlideActive = false;
                _pin = -1;
            }
            else if (!_scrollGlideActive && _pin >= 0 && Math.Abs(target.OffsetY - _pinOffset) > 0.5)
            {
                // Reader scrolled away from a pinned last section.
                _pin = -1;
            }
        }

        TrackFromSource(animate: true);
    }

    private void TrackFromSource(bool animate)
    {
        if (Target is { } target)
        {
            TrackTarget(target, animate);
        }
        else
        {
            TrackStandalone(animate);
        }
    }

    private void TrackTarget(ScrollController target, bool animate)
    {
        TocProgressPosition position;
        double viewport = target.ViewportSize.Height;
        double extent = target.ContentSize.Height;

        if (_effective.Count > 0 && viewport > 0.5)
        {
            for (int i = 0; i < _effective.Count; i++)
            {
                // Unmeasured headings inherit the previous heading's top so monotonic order holds.
                _tops[i] = TopOf(i) ?? (i > 0 ? _tops[i - 1] : 0.0);
            }
            double line = double.IsNaN(ReadingOffset)
                ? viewport * Math.Clamp(ActivationRatio, 0.0, 1.0)
                : Math.Max(0.0, ReadingOffset);
            position = TocProgressMath.LocateAt(_tops, target.OffsetY, viewport, extent, line);
        }
        else
        {
            position = new TocProgressPosition(-1, 0.0, 0.0);
        }

        double reading = TocProgressMath.ReadingPosition(position);
        _before = position.ActiveIndex < 0;

        if (_pin >= 0 && _pin < _effective.Count)
        {
            // While gliding, trace through intermediate sections without passing the pinned one; once arrived, rest on it.
            reading = !_scrollGlideActive
                ? _pin
                : _pinDown ? Math.Min(reading, _pin) : Math.Max(reading, _pin);
            _before = false;
        }

        _progress = position.Progress;
        _isDone = position.Progress >= 0.999;
        UpdateRootDoneAttribute();

        ApplyReadingTarget(reading, animate);
    }

    private void TrackStandalone(bool animate)
    {
        int count = _effective.Count;
        if (count == 0)
        {
            _before = true;
            _progress = 0.0;
            _isDone = false;
            ApplyReadingTarget(0.0, animate: false);
            return;
        }

        int idx = ActiveIndex.HasValue
            ? Math.Clamp(ActiveIndex.Value, 0, count - 1)
            : (_activeIndex >= 0 ? Math.Clamp(_activeIndex, 0, count - 1) : 0);

        double prog;
        if (Progress.HasValue)
        {
            prog = Math.Clamp(Progress.Value, 0.0, 1.0);
        }
        else if (!_initialized)
        {
            var e = _effective[idx];
            prog = e.Position > 0.0 || idx == 0
                ? Math.Clamp(e.Position, 0.0, 1.0)
                : (count > 1 ? idx / (double)(count - 1) : 1.0);
        }
        else
        {
            prog = _progress;
        }

        _before = false;
        _progress = prog;
        _isDone = prog >= 0.999;
        UpdateRootDoneAttribute();

        double readingTarget = ActiveIndex.HasValue
            ? idx
            : (Progress.HasValue ? prog * count : (_initialized ? _readingTarget : idx + 0.25));
        ApplyReadingTarget(readingTarget, animate);
    }

    private void ApplyReadingTarget(double reading, bool animate)
    {
        _readingTarget = reading;
        bool fullMotion = EffectiveMotionLevel == ArcMotionLevel.Full;

        if (animate && fullMotion && _effective.Count > 0)
        {
            if (Math.Abs(_reading - reading) > 1e-4 || Math.Abs(_readingVel) > 1e-4)
            {
                _readingAnimating = true;
                EnsureTimer();
            }
        }
        else
        {
            _reading = reading;
            _readingVel = 0.0;
            _readingAnimating = false;
        }

        OnReadingValueUpdated(_reading);
    }

    private void OnReadingValueUpdated(double reading)
    {
        int count = _effective.Count;
        int active = count == 0 || (_before && reading < 1e-3)
            ? -1
            : Math.Min((int)Math.Floor(reading + 1e-6), count - 1);

        int visualActive = count == 0 ? -1 : Math.Max(active, 0);
        UpdateRowStates(visualActive);

        int old = _activeIndex;
        _activeIndex = active;

        UpdateHeaderAndCompactTexts(force: old != active);
        InvalidateCanvases();

        if (old != active && _initialized)
        {
            var entry = active >= 0 && active < count ? _effective[active] : null;
            OnActiveIndexChanged?.Invoke(new TocProgressActiveChangedArgs(old, active, entry));
            if (entry is not null)
            {
                OnActiveChanged?.Invoke(active, entry);
            }
        }
    }

    private void ScrollToCore(int index, bool keyboard)
    {
        if (index < 0 || index >= _effective.Count)
        {
            return;
        }

        if (_compactOpenState.Peek())
        {
            SetCompactPopupOpen(false, keyboard);
        }

        if (Target is { } target && TopOf(index) is { } top)
        {
            double margin = double.IsNaN(ReadingOffset) ? ScrollMargin : ReadingOffset;
            double viewport = target.ViewportSize.Height;
            double extent = target.ContentSize.Height;
            double offset = TocProgressMath.OffsetFor(top, margin, viewport, extent);

            // Pin heading if article ends before heading can reach the reading line.
            _pin = Math.Abs(offset - (top - margin)) > 1.0 ? index : -1;
            _pinDown = offset >= target.OffsetY;
            _pinOffset = offset;

            if (EffectiveMotionLevel == ArcMotionLevel.Full && Math.Abs(target.OffsetY - offset) > 1.0)
            {
                _scrollGlideActive = true;
                _scrollGlidePos = target.OffsetY;
                _scrollGlideVel = 0.0;
                _scrollGlideTarget = offset;
                EnsureTimer();
            }
            else
            {
                _scrollGlideActive = false;
                _lastSetOffset = offset;
                target.JumpTo(target.OffsetX, offset);
            }

            TrackTarget(target, animate: true);
            return;
        }

        // Standalone selection mode (no Target ScrollController attached)
        var entry = _effective[index];
        double pos = entry.Position > 0.0 || index == 0
            ? Math.Clamp(entry.Position, 0.0, 1.0)
            : (_effective.Count > 1 ? index / (double)(_effective.Count - 1) : 1.0);

        int prevActive = _activeIndex;
        _before = false;
        _progress = pos;
        _isDone = pos >= 0.999;
        UpdateRootDoneAttribute();

        double readingDest = index == _effective.Count - 1 && pos >= 0.999 ? _effective.Count : index;
        _readingTarget = readingDest;

        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _readingAnimating = true;
            // In standalone mode, clicking a row immediately confirms the chosen section as active
            // while the rail marker glides smoothly to it on ReadingSpring.
            _activeIndex = index;
            UpdateRowStates(index);
            UpdateHeaderAndCompactTexts(force: true);
            InvalidateCanvases();
            EnsureTimer();
        }
        else
        {
            _reading = readingDest;
            _readingVel = 0.0;
            _readingAnimating = false;
            _activeIndex = index;
            UpdateRowStates(index);
            UpdateHeaderAndCompactTexts(force: true);
            InvalidateCanvases();
        }

        OnActiveChanged?.Invoke(index, entry);
        if (prevActive != index)
        {
            OnActiveIndexChanged?.Invoke(new TocProgressActiveChangedArgs(prevActive, index, entry));
        }
    }

    #endregion

    #region Zero-DOM-Rebuild Animation & Imperative Visual Sync

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private void InvalidateCanvases()
    {
        (_railRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_headerMetaRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_compactRingRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_compactLabelRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        _lastClock = clock.Now;
        _hasLastClock = true;
        _frameCallback ??= OnAnimationFrame;
        _timer = clock.Schedule(s_frameInterval, _frameCallback);
    }

    private void OnAnimationFrame()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastClock ? (clock.Now - _lastClock).TotalSeconds : FrameDtSec;
        _lastClock = clock.Now;
        _hasLastClock = true;
        if (dt <= 0.0001 || dt > 0.1)
        {
            dt = FrameDtSec;
        }

        bool keepRunning = false;

        // 1. Smooth article scroll glide (ArcSpring.Smooth)
        if (_scrollGlideActive && Target is { } target)
        {
            // Detect user takeover between frames
            if (!double.IsNaN(_lastSetOffset) && Math.Abs(target.OffsetY - _lastSetOffset) > 1.5)
            {
                _scrollGlideActive = false;
                _pin = -1;
            }
            else
            {
                bool glideMoving = StepSpringTight(
                    ref _scrollGlidePos,
                    ref _scrollGlideVel,
                    _scrollGlideTarget,
                    dt,
                    TocProgressTokens.ScrollGlideSpring,
                    restDelta: 0.35,
                    restSpeed: 1.0);

                _lastSetOffset = _scrollGlidePos;
                target.JumpTo(target.OffsetX, _scrollGlidePos);

                if (!glideMoving)
                {
                    _scrollGlideActive = false;
                    TrackTarget(target, animate: true);
                }
                else
                {
                    TrackTarget(target, animate: true);
                    keepRunning = true;
                }
            }
        }

        // 2. Critically damped reading position spring (296, 34.4)
        if (_readingAnimating)
        {
            bool readingMoving = StepSpringTight(
                ref _reading,
                ref _readingVel,
                _readingTarget,
                dt,
                TocProgressTokens.ReadingSpring,
                restDelta: 0.0008,
                restSpeed: 0.004);

            _readingAnimating = readingMoving;
            if (Target is not null)
            {
                OnReadingValueUpdated(_reading);
            }
            else
            {
                // Standalone mode keeps user-selected active index crisp while marker glides
                UpdateHeaderAndCompactTexts(force: false);
                InvalidateCanvases();
            }

            if (readingMoving)
            {
                keepRunning = true;
            }
        }

        // 3. Header time-left roll & compact label swap
        if (_headerEngine.Step(dt))
        {
            keepRunning = true;
        }

        InvalidateCanvases();

        if (keepRunning && IsMounted && Root?.Clock is { } nextClock)
        {
            _timer = nextClock.Schedule(s_frameInterval, _frameCallback!);
        }
    }

    private static bool StepSpringTight(
        ref double value,
        ref double velocity,
        double target,
        double dt,
        in SpringSpec spec,
        double restDelta,
        double restSpeed)
    {
        double dx = value - target;
        if (Math.Abs(dx) < restDelta && Math.Abs(velocity) < restSpeed)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        if (Math.Abs(nextDx) < restDelta && Math.Abs(nextV) < restSpeed)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    private void UpdateRowStates(int visualActive)
    {
        var labels = EffectiveLabels;
        var tokens = ArcThemeManager.PeekTokens();

        for (int i = 0; i < _rowStates.Length; i++)
        {
            var nextState = visualActive < 0
                ? TocProgressRowState.Upcoming
                : i < visualActive
                    ? TocProgressRowState.Read
                    : i == visualActive
                        ? TocProgressRowState.Active
                        : TocProgressRowState.Upcoming;

            _rowStates[i] = nextState;

            if (i < _rowRefs.Count && _rowRefs[i].Current is { IsAttached: true } rowEl)
            {
                ApplyRowImperativeVisuals(rowEl, i, nextState, labels, tokens);
            }
        }
    }

    private void ApplyRowImperativeVisuals(
        Element rowEl,
        int index,
        TocProgressRowState state,
        TocProgressLabels labels,
        ArcDesignTokens tokens)
    {
        bool hovered = _hoveredRow == index;
        bool focusVisible = _focusVisibleRow && _focusedRow == index;

        Color fg = ResolveRowTextColor(state, hovered, tokens);
        string bgCss = focusVisible ? ArcSpecialParts.CssColor(TocProgressTokens.FocusFill(tokens)) : "transparent";

        rowEl.SetStyleOverrides(
        [
            new KeyValuePair<string, string>("color", ArcSpecialParts.CssColor(fg)),
            new KeyValuePair<string, string>("background-color", bgCss),
        ]);

        rowEl.SetAttributeOverride("data-state", state switch
        {
            TocProgressRowState.Active => "active",
            TocProgressRowState.Read => "read",
            _ => "upcoming",
        });
        rowEl.SetAttributeOverride("aria-current", state == TocProgressRowState.Active ? "location" : "false");
        rowEl.SetAttributeOverride("data-help-text", state switch
        {
            TocProgressRowState.Active => labels.Current,
            TocProgressRowState.Read => labels.Read,
            _ => null,
        });
    }

    private static Color ResolveRowTextColor(TocProgressRowState state, bool hovered, ArcDesignTokens tokens)
        => state switch
        {
            TocProgressRowState.Active => tokens.Foreground,
            TocProgressRowState.Read => tokens.TextSecondary,
            _ => hovered ? tokens.Foreground : tokens.TextMuted,
        };

    private void UpdateRootDoneAttribute()
    {
        if (_rootRef.Current is { IsAttached: true } rootEl)
        {
            rootEl.SetAttributeOverride("data-done", _isDone ? "true" : "false");
        }
    }

    private void UpdateHeaderAndCompactTexts(bool force)
    {
        int percent = (int)Math.Round(Math.Clamp(_progress, 0.0, 1.0) * 100.0);
        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;
        bool startedAnim = false;

        // 1. Header right slot: TimeLeft (rolling) OR Percent (mono)
        if (_effective.Count == 0)
        {
            startedAnim |= _headerEngine.SetHeader("", false, false, 1, motion);
        }
        else if (ShowsTimeLeft)
        {
            int minutes = TocProgressMath.MinutesLeft(_reading, _effective.Count, TotalMinutes);
            if (force || minutes != _shownMinutes)
            {
                int dir = _shownMinutes == int.MinValue || minutes == 0 || minutes < _shownMinutes ? 1 : -1;
                _shownMinutes = minutes;
                string text = minutes == 0 ? labels.Finished : labels.TimeLeft(minutes);
                startedAnim |= _headerEngine.SetHeader(text, isFinished: minutes == 0, isMono: false, dir, motion);
            }
        }
        else if (ShowsPercent)
        {
            if (force || percent != _shownPercent)
            {
                int dir = percent >= _shownPercent ? 1 : -1;
                string text = labels.Percent(percent);
                startedAnim |= _headerEngine.SetHeader(text, isFinished: false, isMono: true, dir, motion);
            }
        }
        else
        {
            startedAnim |= _headerEngine.SetHeader("", false, false, 1, motion);
        }

        // 2. Compact button label & accessible name
        if (force || percent != _shownPercent)
        {
            _shownPercent = percent;
            string? section = _activeIndex >= 0 && _activeIndex < _effective.Count
                ? _effective[_activeIndex].Title
                : null;
            string compactLabel = section ?? labels.CompactIdle;
            startedAnim |= _headerEngine.SetCompactLabel(compactLabel, motion);

            if (_compactBtnRef.Current is { IsAttached: true } compactBtn)
            {
                compactBtn.SetAttributeOverride("aria-label", labels.CompactName(section, percent));
            }
        }

        if (startedAnim)
        {
            EnsureTimer();
        }
    }

    private bool RebuildRailGeometryFromLayout()
    {
        int count = _effective.Count;
        if (count == 0)
        {
            return _rail.UpdateGeometry([]);
        }

        var rows = new TocProgressRowGeometry[count];
        bool measured = false;

        if (_listWrapRef.Current is { IsAttached: true } listEl)
        {
            Rect listRect = listEl.GetBoundingClientRect();
            if (listRect.IsFinite && listRect.Height > 1f)
            {
                bool allValid = true;
                for (int i = 0; i < count; i++)
                {
                    if (i < _rowRefs.Count && _rowRefs[i].Current is { IsAttached: true } rowEl)
                    {
                        Rect r = rowEl.GetBoundingClientRect();
                        if (r.IsFinite && r.Height > 1f)
                        {
                            rows[i] = new TocProgressRowGeometry(r.Top - listRect.Top, r.Height, _effective[i].ClampedLevel);
                            continue;
                        }
                    }
                    allValid = false;
                    break;
                }
                measured = allValid;
            }
        }

        if (!measured)
        {
            double y = 0.0;
            for (int i = 0; i < count; i++)
            {
                rows[i] = new TocProgressRowGeometry(y, TocProgressTokens.DefaultRowHeight, _effective[i].ClampedLevel);
                y += TocProgressTokens.DefaultRowHeight;
            }
        }

        return _rail.UpdateGeometry(rows);
    }

    #endregion

    #region Compact Popup & Keyboard Navigation

    private void SetCompactPopupOpen(bool open, bool keyboard)
    {
        if (open == _compactOpenState.Peek())
        {
            return;
        }
        _openedByKeyboard = keyboard;
        _popupHasPlaced = false;
        _compactOpenState.Value = open;

        if (open)
        {
            if (Root is { } root)
            {
                root.RequestAfterLayout(() =>
                {
                    if (!IsMounted || !_compactOpenState.Peek())
                    {
                        return;
                    }
                    PositionPopup(root);
                    RebuildRailGeometryFromLayout();
                    InvalidateCanvases();
                    FocusRow(_activeIndex >= 0 ? _activeIndex : 0, keyboard: _openedByKeyboard);
                });
            }
        }
        else if (keyboard)
        {
            if (Root is { } root)
            {
                root.RequestAfterLayout(() =>
                {
                    if (IsMounted && !_compactOpenState.Peek())
                    {
                        _compactBtnRef.Current?.Focus(s_keyboardFocus);
                    }
                });
            }
            else
            {
                _compactBtnRef.Current?.Focus(s_keyboardFocus);
            }
        }
    }

    private void PositionPopup(UIRoot root)
    {
        Element? anchor = _compactBtnRef.Current;
        Element? posEl = _popupPosRef.Current;
        Element? panelEl = _popupPanelRef.Current;
        if (anchor is null || posEl is null || !anchor.IsAttached)
        {
            return;
        }

        Rect anchorRect = anchor.GetBoundingClientRect();
        if (!anchorRect.IsFinite)
        {
            return;
        }

        Size viewport = root.ViewportSize;
        float panelW = TocProgressTokens.PopupWidth;
        float panelH = panelEl is { IsAttached: true } && panelEl.GetBoundingClientRect().Height > 1f
            ? panelEl.GetBoundingClientRect().Height
            : MathF.Max(120f, _effective.Count * TocProgressTokens.DefaultRowHeight + TocProgressTokens.PopupPaddingY * 2f);

        // Placement: BottomEdgeAlignedLeft with 8px gap, clamped inside viewport.
        float x = anchorRect.Left;
        float y = anchorRect.Bottom + TocProgressTokens.PopupAnchorGap;

        if (viewport.Width > 1f)
        {
            x = Math.Clamp(x, 8f, MathF.Max(8f, viewport.Width - panelW - 8f));
        }
        if (viewport.Height > 1f && y + panelH + 8f > viewport.Height)
        {
            float aboveY = anchorRect.Top - TocProgressTokens.PopupAnchorGap - panelH;
            y = aboveY >= 8f ? aboveY : MathF.Max(8f, viewport.Height - panelH - 8f);
        }

        if (!_popupHasPlaced || MathF.Abs(x - _popupX) > 0.25f || MathF.Abs(y - _popupY) > 0.25f)
        {
            _popupX = x;
            _popupY = y;
            _popupHasPlaced = true;
            posEl.SetStyleOverrides(
            [
                new KeyValuePair<string, string>("left", FormattableString.Invariant($"{x:0.##}px")),
                new KeyValuePair<string, string>("top", FormattableString.Invariant($"{y:0.##}px")),
            ]);
        }
    }

    private bool FocusRow(int index, bool keyboard)
    {
        if (_effective.Count == 0 || _rowRefs.Count == 0)
        {
            return false;
        }
        int clamped = Math.Clamp(index, 0, Math.Min(_effective.Count, _rowRefs.Count) - 1);
        if (_rowRefs[clamped].Current is { IsAttached: true } rowEl)
        {
            _focusedRow = clamped;
            _focusVisibleRow = keyboard;
            rowEl.Focus(keyboard ? s_keyboardFocus : s_pointerFocus);
            UpdateRowStates(_effective.Count == 0 ? -1 : Math.Max(_activeIndex, 0));
            return true;
        }
        return false;
    }

    private void OnRowKeyDown(int index, KeyEvent e)
    {
        switch (e.Key)
        {
            case "Enter":
            case " ":
                e.PreventDefault();
                ScrollToCore(index, keyboard: true);
                break;
            case "ArrowDown":
                e.PreventDefault();
                FocusRow(index + 1, keyboard: true);
                break;
            case "ArrowUp":
                e.PreventDefault();
                FocusRow(index - 1, keyboard: true);
                break;
            case "Home":
                e.PreventDefault();
                FocusRow(0, keyboard: true);
                break;
            case "End":
                e.PreventDefault();
                FocusRow(_effective.Count - 1, keyboard: true);
                break;
            case "Escape":
                if (_compactOpenState.Peek())
                {
                    e.PreventDefault();
                    SetCompactPopupOpen(false, keyboard: true);
                }
                break;
        }
    }

    #endregion

    #region Build & Paint

    private void SyncProps()
    {
        AttachRootLayout();
        WatchTarget(Target);

        bool entriesChanged = !ReferenceEquals(Entries, _lastEntriesProp);
        bool activeChanged = ActiveIndex != _lastControlledActiveProp;
        bool progChanged = Progress != _lastControlledProgressProp;
        bool trackParamsChanged =
            !(double.IsNaN(ReadingOffset) && double.IsNaN(_lastReadingOffsetProp)) && Math.Abs(ReadingOffset - _lastReadingOffsetProp) > 1e-6
            || Math.Abs(ActivationRatio - _lastActivationRatioProp) > 1e-6;
        bool headerPropsChanged =
            !(double.IsNaN(ReadingTime) && double.IsNaN(_lastReadingTimeProp)) && Math.Abs(ReadingTime - _lastReadingTimeProp) > 1e-6
            || ShowsTimeLeft != _lastShowsTimeLeftProp
            || ShowsPercent != _lastShowsPercentProp
            || !ReferenceEquals(Labels, _lastLabelsProp)
            || !string.Equals(Title, _lastTitleProp, StringComparison.Ordinal);

        _lastEntriesProp = Entries;
        _lastControlledActiveProp = ActiveIndex;
        _lastControlledProgressProp = Progress;
        _lastReadingOffsetProp = ReadingOffset;
        _lastActivationRatioProp = ActivationRatio;
        _lastReadingTimeProp = ReadingTime;
        _lastShowsTimeLeftProp = ShowsTimeLeft;
        _lastShowsPercentProp = ShowsPercent;
        _lastLabelsProp = Labels;
        _lastTitleProp = Title;

        if (!_initialized || entriesChanged)
        {
            RebuildEffectiveSections();
            TrackFromSource(animate: false);
            RebuildRailGeometryFromLayout();
            _initialized = true;
            return;
        }

        if (activeChanged || progChanged || trackParamsChanged)
        {
            TrackFromSource(animate: true);
        }
        if (headerPropsChanged)
        {
            _shownMinutes = int.MinValue;
            _shownPercent = -1;
            UpdateHeaderAndCompactTexts(force: true);
            InvalidateCanvases();
        }
    }

    protected override Node Build()
    {
        _ = _labelsOverride is null ? TocProgressLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        SyncProps();
        _ = _discoveredVersion.Value;

        var tokens = ArcThemeManager.Tokens;
        bool isCompact = ResolveIsCompact();
        bool popupOpen = _compactOpenState.Value;
        string title = EffectiveTitle;

        if (isCompact)
        {
            var compactChildren = new NodeList(popupOpen ? 2 : 1)
            {
                BuildCompactTrigger(tokens),
            };
            if (popupOpen)
            {
                compactChildren.Add(BuildCompactPopup(tokens));
            }

            var compactRoot = new Div
            {
                Ref = _rootRef,
                Role = Role.Navigation,
                Children = compactChildren,
            };
            compactRoot.Attributes["aria-label"] = title;
            compactRoot.Attributes["data-compact"] = "true";
            compactRoot.Attributes["data-done"] = _isDone ? "true" : "false";
            return ArcSpecialParts.Style(compactRoot, "arc-toc-progress", "inline-flex flex-col items-start", Class, Rest);
        }

        var listChildren = new NodeList(2);
        if (!string.IsNullOrEmpty(title) || ShowsTimeLeft || ShowsPercent)
        {
            listChildren.Add(BuildHeader(title, tokens));
        }
        listChildren.Add(BuildList(tokens));

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Navigation,
            Style = FormattableString.Invariant($"gap: {TocProgressTokens.HeaderGap:0}px;"),
            Children = listChildren,
        };
        root.Attributes["aria-label"] = title;
        root.Attributes["data-compact"] = "false";
        root.Attributes["data-done"] = _isDone ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-toc-progress",
            "flex w-full min-w-[200px] flex-col text-foreground select-none",
            Class,
            Rest);
    }

    private Node BuildHeader(string title, ArcDesignTokens tokens)
    {
        var headerChildren = new NodeList(2);

        if (!string.IsNullOrEmpty(title))
        {
            var titleNode = new UIText(title)
            {
                Class = "min-w-0 flex-1 truncate font-medium text-foreground",
                Style = FormattableString.Invariant(
                    $"margin-left: 2px; font-size: {TocProgressTokens.RowFontSize:0}px; line-height: {TocProgressTokens.RowLineHeight:0}px; letter-spacing: {TocProgressTokens.RowLetterSpacing:0.##}px;"),
            };
            titleNode.Attributes["data-slot"] = "arc-toc-progress-title";
            headerChildren.Add(titleNode);
        }

        if ((ShowsTimeLeft || ShowsPercent) && _effective.Count > 0)
        {
            var metaSurface = new DrawingSurface(PaintHeaderMeta)
            {
                Ref = _headerMetaRef,
                Width = 88f,
                Height = TocProgressTokens.RowLineHeight,
                ClipToBounds = false,
                Class = "shrink-0 pointer-events-none",
                Style = FormattableString.Invariant($"width: 88px; height: {TocProgressTokens.RowLineHeight:0}px;"),
            };
            metaSurface.Attributes["data-slot"] = ShowsTimeLeft ? "arc-toc-progress-time-left" : "arc-toc-progress-percent";
            metaSurface.Attributes["aria-hidden"] = "true";
            headerChildren.Add(metaSurface);
        }

        var header = new Div
        {
            Class = "flex items-center justify-between",
            Style = "gap: 12px;",
            Children = headerChildren,
        };
        header.Attributes["data-slot"] = "arc-toc-progress-header";
        return header;
    }

    private Node BuildList(ArcDesignTokens tokens)
    {
        var labels = EffectiveLabels;
        bool fullMotion = tokens.MotionLevel == ArcMotionLevel.Full;
        int visualActive = _effective.Count == 0 ? -1 : Math.Max(_activeIndex, 0);

        var railSurface = new DrawingSurface(PaintRail)
        {
            Ref = _railRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position: absolute; inset: 0; width: 100%; height: 100%;",
        };
        railSurface.Attributes["data-slot"] = "arc-toc-progress-rail";
        railSurface.Attributes["aria-hidden"] = "true";

        var rowNodes = new NodeList(_effective.Count);
        for (int i = 0; i < _effective.Count; i++)
        {
            int idx = i;
            var entry = _effective[i];
            int level = entry.ClampedLevel;
            double textLeft = TocProgressRailEngine.TextLeftOf(level);
            var state = visualActive < 0
                ? TocProgressRowState.Upcoming
                : idx < visualActive
                    ? TocProgressRowState.Read
                    : idx == visualActive
                        ? TocProgressRowState.Active
                        : TocProgressRowState.Upcoming;

            if (idx < _rowStates.Length)
            {
                _rowStates[idx] = state;
            }

            Color fg = ResolveRowTextColor(state, _hoveredRow == idx, tokens);
            bool focusVisible = _focusVisibleRow && _focusedRow == idx;
            string bgCss = focusVisible ? ArcSpecialParts.CssColor(TocProgressTokens.FocusFill(tokens)) : "transparent";

            var rowBtn = new UIButton
            {
                Key = entry.Id,
                Ref = _rowRefs[idx],
                Role = Role.Link,
                TabIndex = 0,
                Class = ArcSpecialParts.Cn(
                    "relative block w-full text-left cursor-pointer outline-none rounded-[10px] " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background",
                    fullMotion ? "transition-colors duration-[240ms]" : null),
                Style = string.Create(
                    CultureInfo.InvariantCulture,
                    $"padding: {TocProgressTokens.RowPaddingTop:0}px {TocProgressTokens.RowPaddingRight:0}px {TocProgressTokens.RowPaddingBottom:0}px {textLeft:0}px; font-size: {TocProgressTokens.RowFontSize:0}px; line-height: {TocProgressTokens.RowLineHeight:0}px; letter-spacing: {TocProgressTokens.RowLetterSpacing:0.##}px; font-weight: 400; color: {ArcSpecialParts.CssColor(fg)}; background-color: {bgCss}; border: none;"),
                OnPointerEnter = _ => OnRowPointerHover(idx, entered: true),
                OnPointerLeave = _ => OnRowPointerHover(idx, entered: false),
                OnPointerDown = _ =>
                {
                    _focusVisibleRow = false;
                },
                OnFocus = e => OnRowFocusChanged(idx, focused: true, e.Origin == FocusOrigin.Keyboard),
                OnBlur = _ => OnRowFocusChanged(idx, focused: false, isKeyboard: false),
                OnClick = _ => ScrollToCore(idx, keyboard: false),
                OnKeyDown = e => OnRowKeyDown(idx, e),
                Children = [new UIText(entry.Title)],
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["data-slot"] = "arc-toc-progress-item";
            rowBtn.Attributes["data-level"] = level.ToString(CultureInfo.InvariantCulture);
            rowBtn.Attributes["data-state"] = state switch
            {
                TocProgressRowState.Active => "active",
                TocProgressRowState.Read => "read",
                _ => "upcoming",
            };
            rowBtn.Attributes["aria-current"] = state == TocProgressRowState.Active ? "location" : "false";
            if (state == TocProgressRowState.Active)
            {
                rowBtn.Attributes["data-help-text"] = labels.Current;
            }
            else if (state == TocProgressRowState.Read)
            {
                rowBtn.Attributes["data-help-text"] = labels.Read;
            }
            rowNodes.Add(rowBtn);
        }

        var rowsStack = new Div
        {
            Class = "relative z-10 flex w-full flex-col",
            Children = rowNodes,
        };

        var listWrap = new Div
        {
            Ref = _listWrapRef,
            Role = Role.List,
            Class = "relative w-full",
            Children = [railSurface, rowsStack],
        };
        listWrap.Attributes["data-slot"] = "arc-toc-progress-list";
        listWrap.Attributes["aria-label"] = EffectiveTitle;
        return listWrap;
    }

    private Node BuildCompactTrigger(ArcDesignTokens tokens)
    {
        var labels = EffectiveLabels;
        int pct = (int)Math.Round(Math.Clamp(_progress, 0.0, 1.0) * 100.0);
        string? section = _activeIndex >= 0 && _activeIndex < _effective.Count
            ? _effective[_activeIndex].Title
            : null;
        string displayLabel = section ?? labels.CompactIdle;
        _headerEngine.SetCompactLabel(displayLabel, ArcMotionLevel.Off);

        var ringSurface = new DrawingSurface(PaintCompactRing)
        {
            Ref = _compactRingRef,
            Width = TocProgressTokens.CompactRingSize,
            Height = TocProgressTokens.CompactRingSize,
            Class = "shrink-0 pointer-events-none",
            Style = FormattableString.Invariant($"width: {TocProgressTokens.CompactRingSize:0}px; height: {TocProgressTokens.CompactRingSize:0}px;"),
        };
        ringSurface.Attributes["data-slot"] = "arc-toc-progress-ring";
        ringSurface.Attributes["aria-hidden"] = "true";

        // Size the compact label surface cleanly to fit up to 220px
        float labelWidth = Math.Clamp(displayLabel.Length * 7.6f + 12f, 76f, TocProgressTokens.CompactTextMaxWidth);
        var labelSurface = new DrawingSurface(PaintCompactLabel)
        {
            Ref = _compactLabelRef,
            Width = labelWidth,
            Height = TocProgressTokens.RowLineHeight,
            ClipToBounds = false,
            Class = "shrink-0 pointer-events-none",
            Style = FormattableString.Invariant($"width: {labelWidth:0}px; max-width: {TocProgressTokens.CompactTextMaxWidth:0}px; height: {TocProgressTokens.RowLineHeight:0}px;"),
        };
        labelSurface.Attributes["data-slot"] = "arc-toc-progress-compact-label";
        labelSurface.Attributes["aria-hidden"] = "true";

        bool open = _compactOpenState.Peek();
        var btn = new UIButton
        {
            Ref = _compactBtnRef,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center rounded-pill border border-border bg-surface text-foreground font-medium " +
                "hover:border-border-strong cursor-pointer select-none outline-none " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background",
                tokens.MotionLevel == ArcMotionLevel.Full ? "transition-colors duration-[160ms]" : null),
            Style = string.Create(
                CultureInfo.InvariantCulture,
                $"height: {TocProgressTokens.CompactHeight:0}px; padding: 0 {TocProgressTokens.CompactPaddingRight:0}px 0 {TocProgressTokens.CompactPaddingLeft:0}px; gap: 10px;"),
            OnPointerDown = _ => _openedByKeyboard = false,
            OnKeyDown = e =>
            {
                if (e.Key is "Enter" or " ")
                {
                    _openedByKeyboard = true;
                }
                else if (e.Key == "Escape" && _compactOpenState.Peek())
                {
                    e.PreventDefault();
                    SetCompactPopupOpen(false, keyboard: true);
                }
            },
            OnClick = _ => SetCompactPopupOpen(!_compactOpenState.Peek(), _openedByKeyboard),
            Children =
            [
                ringSurface,
                labelSurface,
                ArcSpecialParts.Glyph(ArcIcons.ChevronDown, "size-[14px] shrink-0 text-secondary pointer-events-none"),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-toc-progress-toggle";
        btn.Attributes["aria-label"] = labels.CompactName(section, pct);
        btn.Attributes["aria-haspopup"] = "true";
        btn.Attributes["aria-expanded"] = open ? "true" : "false";
        btn.Attributes["aria-controls"] = _popupId;
        return btn;
    }

    private Node BuildCompactPopup(ArcDesignTokens tokens)
    {
        var panel = new Div
        {
            Id = _popupId,
            Ref = _popupPanelRef,
            Class = "rounded-panel border border-border bg-surface-raised text-foreground shadow-floating outline-none",
            Style = string.Create(
                CultureInfo.InvariantCulture,
                $"width: {TocProgressTokens.PopupWidth:0}px; padding: {TocProgressTokens.PopupPaddingY:0}px {TocProgressTokens.PopupPaddingX:0}px;"),
            OnKeyDown = e =>
            {
                if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    SetCompactPopupOpen(false, keyboard: true);
                }
            },
            Children = [BuildList(tokens)],
        };
        panel.Attributes["data-slot"] = "arc-toc-progress-popup";

        var posWrapper = new Div
        {
            Ref = _popupPosRef,
            Style = FormattableString.Invariant(
                $"position: fixed; left: {_popupX:0.##}px; top: {_popupY:0.##}px; z-index: {PopupZOrder};"),
            Children = [panel],
        };

        var layer = new DismissableLayer
        {
            Active = true,
            DisableOutsidePointerEvents = false,
            OnInteractOutside = e =>
            {
                if (e.Target is { } t && _compactBtnRef.Current is { } trigger && trigger.IsInclusiveAncestorOf(t))
                {
                    e.PreventDefault();
                }
            },
            OnFocusOutside = e => e.PreventDefault(),
            OnDismiss = reason => SetCompactPopupOpen(false, keyboard: reason == DismissReason.EscapeKey),
            Children = [posWrapper],
        };

        return new UIPortal { Children = [layer] };
    }

    private void OnRowPointerHover(int index, bool entered)
    {
        int next = entered ? index : (_hoveredRow == index ? -1 : _hoveredRow);
        if (next == _hoveredRow)
        {
            return;
        }
        int prev = _hoveredRow;
        _hoveredRow = next;

        var tokens = ArcThemeManager.PeekTokens();
        var labels = EffectiveLabels;
        if (prev >= 0 && prev < _rowRefs.Count && _rowRefs[prev].Current is { IsAttached: true } prevEl)
        {
            ApplyRowImperativeVisuals(prevEl, prev, GetRowState(prev), labels, tokens);
        }
        if (next >= 0 && next < _rowRefs.Count && _rowRefs[next].Current is { IsAttached: true } nextEl)
        {
            ApplyRowImperativeVisuals(nextEl, next, GetRowState(next), labels, tokens);
        }
    }

    private void OnRowFocusChanged(int index, bool focused, bool isKeyboard)
    {
        if (focused)
        {
            _focusedRow = index;
            if (isKeyboard)
            {
                _focusVisibleRow = true;
            }
        }
        else if (_focusedRow == index)
        {
            _focusedRow = -1;
            _focusVisibleRow = false;
        }

        if (index >= 0 && index < _rowRefs.Count && _rowRefs[index].Current is { IsAttached: true } el)
        {
            ApplyRowImperativeVisuals(el, index, GetRowState(index), EffectiveLabels, ArcThemeManager.PeekTokens());
        }
    }

    private void PaintRail(DrawingSurfacePaintContext ctx)
    {
        RebuildRailGeometryFromLayout();
        _rail.Paint(ctx.DrawingContext, _reading, ArcThemeManager.PeekTokens());
    }

    private void PaintHeaderMeta(DrawingSurfacePaintContext ctx)
    {
        _headerEngine.PaintHeaderMeta(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
    }

    private void PaintCompactRing(DrawingSurfacePaintContext ctx)
    {
        TocProgressHeaderEngine.PaintCompactRing(ctx.DrawingContext, ctx.ContentBox, _progress, ArcThemeManager.PeekTokens());
    }

    private void PaintCompactLabel(DrawingSurfacePaintContext ctx)
    {
        _headerEngine.PaintCompactLabel(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
    }

    #endregion
}
