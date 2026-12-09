using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A loading region whose <see cref="MorphBlock"/> skeletons breathe together in phase and morph into real content,
/// block by block in reading order, instead of abruptly swapping (1:1 port of official <c>TKCode.Arc.SkeletonMorph</c>).
/// While loading, blocks occupy exact size-matched skeletons and the region reports itself busy; when loading ends,
/// blocks resolve <see cref="Stagger"/> apart (40 ms default), each stretching on <see cref="ArcSpring.Smooth"/> from
/// its skeleton box to the content's measured box while the content sharpens out of a 4 px blur. The enclosing shell
/// eases its height smoothly on <see cref="ArcSpring.Smooth"/> and clips only while moving, so card borders never jump
/// and focus rings stay whole at rest.
/// </summary>
public sealed partial class SkeletonMorph : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly SkeletonMorphContext _context;
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _shellRef = new();
    private readonly Ref<Element> _innerRef = new();
    private readonly Ref<Element> _statusRef = new();
    private readonly State<bool> _internalLoading = new(true);

    private readonly List<MorphBlock> _blocks = new();
    private readonly List<MorphBlock> _order = new();

    private IDisposable? _pulseTimer;
    private TimeSpan _lastPulseTime;
    private double _pulseTime;
    private double _pulse = 1.0;

    private IDisposable? _shellTimer;
    private TimeSpan _lastShellTime;
    private bool _hasShellHeight;
    private bool _shellSpringRunning;
    private bool _shellClipped;
    private bool _shellCheckQueued;
    private double _shellCurrentHeight;
    private double _shellTargetHeight;
    private double _shellVelocity;

    private int _generation;
    private int _pending;
    private bool _isResolving;
    private bool _lastLoading = true;
    private bool _initialized;
    private string _statusAnnouncement = string.Empty;

    public SkeletonMorph()
    {
        _context = new SkeletonMorphContext(this);
    }

    /// <summary>
    /// Controlled loading flag. When <c>null</c>, the region manages its own state starting from
    /// <see cref="DefaultLoading"/> (and displays the built-in toggle bar when <see cref="ShowToggle"/> is true).
    /// </summary>
    public bool? IsLoading { get; set; }

    /// <summary>Initial loading state when <see cref="IsLoading"/> is <c>null</c> (true by default).</summary>
    public bool DefaultLoading { get; set; } = true;

    /// <summary>Status text announced to assistive technologies while loading ("Loading" by default).</summary>
    public string LoadingLabel { get; set; } = "Loading";

    /// <summary>
    /// Time between blocks as they resolve in reading order. When <c>null</c>, falls back to
    /// <see cref="StaggerMs"/> (40 ms by default; zero resolves all blocks together).
    /// </summary>
    public TimeSpan? Stagger { get; set; }

    /// <summary>Stagger interval in milliseconds when <see cref="Stagger"/> is <c>null</c> (40 ms default).</summary>
    public int StaggerMs { get; set; } = 40;

    /// <summary>Shows the built-in toggle header when uncontrolled (<see cref="IsLoading"/> is <c>null</c>).</summary>
    public bool ShowToggle { get; set; } = true;

    /// <summary>Applies official Arc <c>card</c> chrome (Surface background, 1 px Border, RadiusPanel 26 px, 20 px padding).</summary>
    public bool Card { get; set; }

    /// <summary>Low point of the synchronized breathing pulse (0.55 by default; top is 1.0).</summary>
    public double PulseMinOpacity { get; set; } = SkeletonMorphMath.DefaultPulseMinOpacity;

    /// <summary>Optional motion level override for this region (falls back to <see cref="ArcThemeManager"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Single child content node (typically containing <see cref="MorphBlock"/> descendants).</summary>
    public Node? Content { get; set; }

    /// <summary>Optional child node list (alternative to <see cref="Content"/>).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Raised when every block has finished resolving after loading ended (or immediately if none animated).</summary>
    public Action? OnResolved { get; set; }

    /// <summary>Raised when uncontrolled loading toggles via the built-in button or <see cref="SetLoading"/>.</summary>
    public Action<bool>? OnLoadingChanged { get; set; }

    /// <summary>Optional callback fired on mount with this region instance.</summary>
    public Action<SkeletonMorph>? OnReady { get; set; }

    /// <summary>Additional CSS/Tailwind classes on the root region (passing <c>card</c> also enables card chrome).</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS styles on the root region.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True from the moment loading ends until every block has resolved and its skeleton has faded.</summary>
    public bool IsResolving => _isResolving;

    /// <summary>Effective loading state (controlled <see cref="IsLoading"/> or uncontrolled internal state).</summary>
    internal bool EffectiveIsLoading => IsLoading ?? (_initialized ? _internalLoading.Peek() : DefaultLoading);

    /// <summary>Effective stagger interval.</summary>
    internal TimeSpan EffectiveStagger => Stagger ?? TimeSpan.FromMilliseconds(Math.Max(0, StaggerMs));

    /// <summary>Effective motion level for this region and its blocks (most restrictive of theme and override wins: Full=0 &lt; Reduced=1 &lt; Off=2).</summary>
    internal ArcMotionLevel EffectiveMotionLevel
    {
        get
        {
            ArcMotionLevel themeLevel = ArcThemeManager.Peek().MotionLevel;
            return MotionLevel.HasValue
                ? (ArcMotionLevel)Math.Max((int)MotionLevel.Value, (int)themeLevel)
                : themeLevel;
        }
    }

    /// <summary>Current synchronized breath value of the skeletons (1 at rest and with motion Off).</summary>
    internal double CurrentPulse => _pulse;

    /// <summary>True while the synchronized pulse clock is running.</summary>
    internal bool IsPulsing => _pulseTimer is not null;

    /// <summary>True while the enclosing shell is easing its height on <see cref="ArcSpring.Smooth"/>.</summary>
    internal bool IsShellMoving => _shellSpringRunning;

    /// <summary>True while the enclosing shell clips overflow during a height spring.</summary>
    internal bool IsShellClipped => _shellClipped;

    /// <summary>Registered <see cref="MorphBlock"/> instances belonging directly to this region.</summary>
    internal IReadOnlyList<MorphBlock> Blocks => _blocks;

    /// <summary>Current screen-reader live-region announcement (empty when loaded).</summary>
    internal string StatusAnnouncement => _statusAnnouncement;

    internal Element? ShellElement => _shellRef.Current;
    internal Element? InnerElement => _innerRef.Current;

    protected override void OnMount()
    {
        ArcThemeManager.Changed += OnThemeChanged;
        bool loading = IsLoading ?? DefaultLoading;
        _internalLoading.Value = loading;
        _lastLoading = loading;
        _initialized = true;

        UpdateStatus(loading, announce: true);
        SyncRootAttributes(loading);

        if (loading && _blocks.Count > 0)
        {
            StartPulse(restart: false);
        }

        Root?.RequestAfterLayout(CaptureInitialShellHeight);
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        ArcThemeManager.Changed -= OnThemeChanged;
        StopPulse();
        StopShellSpring(releaseOverrides: false);
    }

    private void OnThemeChanged(ArcThemeState _)
    {
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            StopPulse();
            _pulse = 1.0;
            for (int i = 0; i < _blocks.Count; i++)
            {
                _blocks[i].SetPulse(1.0);
            }
            if (_shellSpringRunning)
            {
                StopShellSpring(releaseOverrides: true);
            }
        }
        else if (EffectiveIsLoading && _blocks.Count > 0 && _pulseTimer is null)
        {
            StartPulse(restart: false);
        }
    }

    /// <summary>Programmatically updates the loading state (in uncontrolled mode) and runs the transition.</summary>
    public void SetLoading(bool loading)
    {
        if (IsLoading.HasValue)
        {
            return;
        }
        if (_internalLoading.Peek() == loading)
        {
            return;
        }
        _internalLoading.Value = loading;
        OnLoadingChanged?.Invoke(loading);
    }

    // ---- Registration from descendant MorphBlocks ----

    internal void Register(MorphBlock block)
    {
        if (!_blocks.Contains(block))
        {
            _blocks.Add(block);
        }
        if (IsMounted && EffectiveIsLoading)
        {
            StartPulse(restart: false);
        }
    }

    internal void Unregister(MorphBlock block)
    {
        _blocks.Remove(block);
    }

    // ---- Loading -> Resolving -> Resolved state machine ----

    private void HandleLoadingTransition(bool loading)
    {
        _generation++;
        SyncRootAttributes(loading);
        UpdateStatus(loading, announce: loading);

        if (loading)
        {
            SetResolving(false);
            _pending = 0;
            _pulseTime = 0.0;
            _pulse = 1.0;

            NotifyContentMightResize();

            // Every block snaps back to its skeleton in the same frame; the shell's Smooth height spring eases the change.
            for (int i = 0; i < _blocks.Count; i++)
            {
                _blocks[i].ShowSkeleton(_pulse, notifyResize: false);
            }

            if (_blocks.Count > 0)
            {
                StartPulse(restart: true);
            }
            return;
        }

        ResolveBlocks();
    }

    private void ResolveBlocks()
    {
        _order.Clear();
        CollectInReadingOrder();

        ArcMotionLevel level = IsMounted ? EffectiveMotionLevel : ArcMotionLevel.Off;
        int pendingBlocks = 0;
        for (int i = 0; i < _order.Count; i++)
        {
            if (!_order[i].IsResolved)
            {
                pendingBlocks++;
            }
        }

        if (pendingBlocks == 0)
        {
            _order.Clear();
            StopPulse();
            _pulse = 1.0;
            OnResolved?.Invoke();
            return;
        }

        _pending = pendingBlocks;
        SetResolving(true);
        int generation = _generation;
        int index = 0;
        TimeSpan stagger = EffectiveStagger;

        // Snapshot order so synchronous settlement (MotionLevel.Off) or re-entrant OnResolved stays safe.
        var order = _order.ToArray();
        _order.Clear();

        for (int i = 0; i < order.Length; i++)
        {
            MorphBlock block = order[i];
            if (block.IsResolved)
            {
                continue;
            }
            block.Resolve(SkeletonMorphMath.StaggerDelay(index++, stagger, level), level, generation);
            if (generation != _generation)
            {
                return;
            }
        }
    }

    /// <summary>
    /// Collects this region's blocks in exact visual/DOM pre-order (reading order),
    /// excluding blocks owned by nested <see cref="SkeletonMorph"/> regions.
    /// </summary>
    private void CollectInReadingOrder()
    {
        if (_innerRef.Current is not { } inner || _blocks.Count <= 1)
        {
            for (int i = 0; i < _blocks.Count; i++)
            {
                if (ReferenceEquals(_blocks[i].Owner, this))
                {
                    _order.Add(_blocks[i]);
                }
            }
            return;
        }

        var byElement = new Dictionary<Element, MorphBlock>(_blocks.Count);
        for (int i = 0; i < _blocks.Count; i++)
        {
            MorphBlock b = _blocks[i];
            if (ReferenceEquals(b.Owner, this) && b.BlockElement is { } el)
            {
                byElement[el] = b;
            }
        }

        WalkPreOrder(inner, byElement, _order);

        // Append any newly registered block whose element wasn't walked yet so none is ever dropped.
        if (_order.Count < _blocks.Count)
        {
            for (int i = 0; i < _blocks.Count; i++)
            {
                MorphBlock b = _blocks[i];
                if (ReferenceEquals(b.Owner, this) && !_order.Contains(b))
                {
                    _order.Add(b);
                }
            }
        }
    }

    private static void WalkPreOrder(Element parent, Dictionary<Element, MorphBlock> byElement, List<MorphBlock> into)
    {
        for (int i = 0; i < parent.Children.Count; i++)
        {
            Element child = parent.Children[i];
            string? slot = child.GetAttribute("data-slot");
            if (string.Equals(slot, "arc-skeleton-morph", StringComparison.Ordinal))
            {
                // Skip nested SkeletonMorph regions entirely.
                continue;
            }

            if (byElement.TryGetValue(child, out MorphBlock? block))
            {
                into.Add(block);
                continue;
            }

            if (child.Children.Count > 0)
            {
                WalkPreOrder(child, byElement, into);
            }
        }
    }

    internal void OnBlockSettled(int generation)
    {
        if (generation != _generation || _pending <= 0)
        {
            return;
        }
        _pending--;
        if (_pending == 0)
        {
            SetResolving(false);
            OnResolved?.Invoke();
        }
    }

    private void SetResolving(bool value)
    {
        if (_isResolving == value)
        {
            return;
        }
        _isResolving = value;
        _rootRef.Current?.SetAttributeOverride("data-resolving", value ? "true" : "false");
    }

    private void SyncRootAttributes(bool loading)
    {
        if (_rootRef.Current is not { } rootEl)
        {
            return;
        }
        rootEl.SetAttributeOverride("aria-busy", loading ? "true" : "false");
        rootEl.SetAttributeOverride("data-loading", loading ? "true" : "false");
        rootEl.SetAttributeOverride("data-resolving", _isResolving ? "true" : "false");
    }

    private void UpdateStatus(bool loading, bool announce)
    {
        if (loading)
        {
            if (announce)
            {
                _statusAnnouncement = LoadingLabel;
            }
        }
        else
        {
            _statusAnnouncement = string.Empty;
        }

        if (_statusRef.Current is { } statusEl)
        {
            statusEl.SetAttributeOverride("data-announcement", _statusAnnouncement);
        }
    }

    // ---- Synchronized breathing pulse (one clock for every unmounted block in the region) ----

    private void StartPulse(bool restart)
    {
        if (restart)
        {
            _pulseTime = 0.0;
        }

        ArcMotionLevel level = EffectiveMotionLevel;
        if (level == ArcMotionLevel.Off || !IsMounted || Root?.Clock is null)
        {
            StopPulse();
            _pulse = 1.0;
            for (int i = 0; i < _blocks.Count; i++)
            {
                _blocks[i].SetPulse(1.0);
            }
            return;
        }

        if (_pulseTimer is not null)
        {
            return;
        }

        _lastPulseTime = Root.Clock.Now;
        _pulseTimer = Root.Clock.Schedule(s_frameStep, OnPulseTick);
    }

    private void StopPulse()
    {
        _pulseTimer?.Dispose();
        _pulseTimer = null;
    }

    private void OnPulseTick()
    {
        _pulseTimer = null;
        if (!IsMounted || Root?.Clock is null)
        {
            return;
        }

        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            _pulse = 1.0;
            for (int i = 0; i < _blocks.Count; i++)
            {
                _blocks[i].SetPulse(1.0);
            }
            return;
        }

        TimeSpan now = Root.Clock.Now;
        double dt = Math.Clamp((now - _lastPulseTime).TotalSeconds, 0.001, 0.1);
        _lastPulseTime = now;
        _pulseTime += dt;
        _pulse = SkeletonMorphMath.Pulse(_pulseTime, PulseMinOpacity);

        bool any = false;
        for (int i = 0; i < _blocks.Count; i++)
        {
            MorphBlock block = _blocks[i];
            if (block.WantsPulse)
            {
                block.SetPulse(_pulse);
                any = true;
            }
        }

        if (!any)
        {
            if (!EffectiveIsLoading)
            {
                _pulse = 1.0;
            }
            return;
        }

        _pulseTimer = Root.Clock.Schedule(s_frameStep, OnPulseTick);
    }

    // ---- Shell height spring (SpringSizeDecorator Axis="Height" Spring="Smooth" CrossClipOverflow="0") ----

    private void CaptureInitialShellHeight()
    {
        if (!IsMounted || _innerRef.Current is not { } innerEl)
        {
            return;
        }
        double h = innerEl.GetBoundingClientRect().Height;
        if (h > 0.0)
        {
            _hasShellHeight = true;
            _shellCurrentHeight = h;
            _shellTargetHeight = h;
            _shellVelocity = 0.0;
        }
    }

    /// <summary>
    /// Called immediately before a block changes size (mount or return to skeleton) so the shell locks its current
    /// height before the layout pass and eases smoothly to the new measured height without a single-frame pop.
    /// </summary>
    internal void NotifyContentMightResize()
    {
        if (!IsMounted)
        {
            return;
        }

        ArcMotionLevel level = EffectiveMotionLevel;
        if (level != ArcMotionLevel.Full || !_hasShellHeight || _shellRef.Current is not { } shellEl)
        {
            StopShellSpring(releaseOverrides: true);
            QueueShellCheck();
            return;
        }

        if (!_shellSpringRunning && _innerRef.Current is { } innerEl)
        {
            double live = innerEl.GetBoundingClientRect().Height;
            if (live > 0.0)
            {
                _shellCurrentHeight = live;
                _shellTargetHeight = live;
            }
        }

        // Lock current height and clip before reflow so the card border never jumps for even 1 frame.
        shellEl.SetStyleOverride("height", Px(_shellCurrentHeight));
        shellEl.SetStyleOverride("overflow", "hidden");
        _shellClipped = true;
        QueueShellCheck();
    }

    private void QueueShellCheck()
    {
        if (_shellCheckQueued || Root is null)
        {
            return;
        }
        _shellCheckQueued = true;
        Root.RequestAfterLayout(EvaluateShellHeightAfterLayout);
    }

    private void EvaluateShellHeightAfterLayout()
    {
        _shellCheckQueued = false;
        if (!IsMounted || _innerRef.Current is not { } innerEl)
        {
            return;
        }

        double measured = innerEl.GetBoundingClientRect().Height;
        if (measured <= 0.0)
        {
            return;
        }

        if (!_hasShellHeight || EffectiveMotionLevel != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _hasShellHeight = true;
            _shellCurrentHeight = measured;
            _shellTargetHeight = measured;
            _shellVelocity = 0.0;
            StopShellSpring(releaseOverrides: true);
            return;
        }

        if (!_shellSpringRunning && Math.Abs(measured - _shellCurrentHeight) < 0.5)
        {
            // No height change: release the pre-layout lock immediately.
            _shellTargetHeight = measured;
            ReleaseShellOverrides();
            return;
        }

        _shellTargetHeight = measured;
        if (!_shellSpringRunning)
        {
            _shellSpringRunning = true;
            _lastShellTime = Root.Clock.Now;
            ScheduleShellTick();
        }
    }

    private void ScheduleShellTick()
    {
        if (!IsMounted || Root?.Clock is null)
        {
            return;
        }
        _shellTimer?.Dispose();
        _shellTimer = Root.Clock.Schedule(s_frameStep, OnShellTick);
    }

    private void OnShellTick()
    {
        _shellTimer = null;
        if (!IsMounted || Root?.Clock is null || !_shellSpringRunning)
        {
            return;
        }

        TimeSpan now = Root.Clock.Now;
        double dt = Math.Clamp((now - _lastShellTime).TotalSeconds, 0.001, 0.1);
        _lastShellTime = now;

        // Re-sample inner height in case another staggered block changed natural height mid-flight.
        if (_innerRef.Current is { } innerEl)
        {
            double liveTarget = innerEl.GetBoundingClientRect().Height;
            if (liveTarget > 0.0 && Math.Abs(liveTarget - _shellTargetHeight) >= 0.5)
            {
                _shellTargetHeight = liveTarget;
            }
        }

        bool moving = ArcSpecialParts.StepSpring(
            ref _shellCurrentHeight,
            ref _shellVelocity,
            _shellTargetHeight,
            dt,
            ArcMotionPresets.Smooth);

        if (!moving || (Math.Abs(_shellCurrentHeight - _shellTargetHeight) < 0.5 && Math.Abs(_shellVelocity) < 0.5))
        {
            _shellCurrentHeight = _shellTargetHeight;
            _shellVelocity = 0.0;
            _shellSpringRunning = false;
            ReleaseShellOverrides();
            return;
        }

        if (_shellRef.Current is { } shellEl)
        {
            shellEl.SetStyleOverride("height", Px(_shellCurrentHeight));
            shellEl.SetStyleOverride("overflow", "hidden");
            _shellClipped = true;
        }

        ScheduleShellTick();
    }

    private void StopShellSpring(bool releaseOverrides)
    {
        _shellTimer?.Dispose();
        _shellTimer = null;
        _shellSpringRunning = false;
        _shellVelocity = 0.0;
        if (releaseOverrides)
        {
            ReleaseShellOverrides();
        }
    }

    private void ReleaseShellOverrides()
    {
        _shellClipped = false;
        if (_shellRef.Current is { } shellEl)
        {
            shellEl.SetStyleOverride("height", null);
            shellEl.SetStyleOverride("overflow", null);
        }
    }

    private void ToggleLoading()
    {
        bool next = !_internalLoading.Peek();
        _internalLoading.Value = next;
        OnLoadingChanged?.Invoke(next);
    }

    // ---- Build ----

    protected override Node Build()
    {
        // Always subscribe to _internalLoading on first build so SetLoading() / ToggleLoading() always trigger transitions.
        bool internalLoading = _internalLoading.Value;
        bool loading = IsLoading ?? (_initialized ? internalLoading : DefaultLoading);

        UseEffect(() =>
        {
            if (loading != _lastLoading)
            {
                _lastLoading = loading;
                HandleLoadingTransition(loading);
            }
            return null;
        }, loading);

        UseEffect(() =>
        {
            UpdateStatus(loading, announce: loading);
            return null;
        }, LoadingLabel);

        bool isDefaultShowcase = Content is null && (Children is null || Children.Count == 0);
        bool isCard = Card || isDefaultShowcase || HasCardClass(Class);

        var innerChildren = new NodeList(2);
        if (isDefaultShowcase)
        {
            innerChildren.Add(BuildDefaultShowcaseContent());
        }
        else
        {
            if (Content is not null)
            {
                innerChildren.Add(Content);
            }
            if (Children is { Count: > 0 })
            {
                for (int i = 0; i < Children.Count; i++)
                {
                    innerChildren.Add(Children[i]);
                }
            }
        }

        var inner = new Div
        {
            Ref = _innerRef,
            Class = "block w-full",
            Children = innerChildren,
        };
        inner.Attributes["data-slot"] = "arc-skeleton-morph-inner";

        var shell = new Div
        {
            Ref = _shellRef,
            Class = "block w-full",
            Children = [Context.Provide(_context, inner)],
        };
        shell.Attributes["data-slot"] = "arc-skeleton-morph-shell";

        // Hidden screen-reader live region (Arc: aria-busy + role=status).
        var status = new Span(loading ? LoadingLabel : string.Empty)
        {
            Ref = _statusRef,
            Style = "position:absolute;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;white-space:nowrap;border:0;opacity:0;pointer-events:none;",
        };
        status.Attributes["role"] = "status";
        status.Attributes["aria-live"] = "polite";
        status.Attributes["data-slot"] = "arc-skeleton-morph-status";
        status.Attributes["data-announcement"] = loading ? LoadingLabel : string.Empty;

        var rootChildren = new NodeList(3) { status };
        if (ShowToggle && !IsLoading.HasValue)
        {
            var toggleBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => ToggleLoading(),
                Children =
                [
                    ArcSpecialParts.Glyph(loading ? ArcIcons.Sparkles : ArcIcons.RotateCw, "size-3.5 text-accent"),
                    new UIText(loading ? "Resolve content" : "Show skeleton"),
                ],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["data-slot"] = "arc-skeleton-morph-toggle";

            rootChildren.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 pb-3 mb-3 border-b border-border-subtle",
                Children =
                [
                    new Span(loading ? LoadingLabel : "Loaded")
                    {
                        Class = ArcSpecialParts.Cn("text-xs font-medium", loading ? "text-muted" : "text-success"),
                    },
                    toggleBtn,
                ],
            });
        }
        rootChildren.Add(shell);

        string defaultClasses = isCard
            ? isDefaultShowcase
                ? "relative block rounded-panel border border-border bg-surface max-w-md w-full"
                : "relative block rounded-panel border border-border bg-surface"
            : "relative block";

        string? rootStyle = isCard
            ? string.IsNullOrWhiteSpace(Style)
                ? "padding:20px;"
                : "padding:20px;" + Style
            : Style;

        var root = new Div
        {
            Ref = _rootRef,
            Style = rootStyle,
            Children = rootChildren,
        };
        root.Attributes["aria-busy"] = loading ? "true" : "false";
        root.Attributes["data-loading"] = loading ? "true" : "false";
        root.Attributes["data-resolving"] = _isResolving ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-skeleton-morph",
            defaultClasses,
            Class,
            Rest);
    }

    private static Node BuildDefaultShowcaseContent()
    {
        return new Div
        {
            Class = "flex flex-col",
            Style = "gap:16px;",
            Children =
            [
                new Div
                {
                    Class = "flex items-center",
                    Style = "gap:12px;",
                    Children =
                    [
                        new MorphBlock
                        {
                            IsCircle = true,
                            SkeletonWidth = 44,
                            Content = new Div
                            {
                                Class = "rounded-pill flex items-center justify-center shrink-0 text-accent",
                                Style = "width:44px;height:44px;background:linear-gradient(135deg,#6FD3C4 0%,#8E8CF0 55%,#F08BC8 100%);",
                            },
                        },
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Style = "gap:2px;",
                            Children =
                            [
                                new MorphBlock
                                {
                                    SkeletonWidth = 156,
                                    Lines = 1,
                                    LineHeight = 20,
                                    Content = new UIText("Nimbus Telemetry Cluster")
                                    {
                                        Class = "text-sm font-medium text-foreground truncate",
                                        Style = "line-height:20px;",
                                    },
                                },
                                new MorphBlock
                                {
                                    SkeletonWidth = 132,
                                    Lines = 1,
                                    LineHeight = 18,
                                    Content = new UIText("us-west-2 · 14 active replicas")
                                    {
                                        Class = "text-xs text-secondary truncate",
                                        Style = "line-height:18px;",
                                    },
                                },
                            ],
                        },
                    ],
                },
                new MorphBlock
                {
                    Lines = 2,
                    LineHeight = 20,
                    Content = new UIText("P99 latency dropped 28% after switching prefix cache warming to rolling epochs.")
                    {
                        Class = "text-sm text-secondary",
                        Style = "line-height:20px;",
                    },
                },
                new Div
                {
                    Class = "grid grid-cols-3",
                    Style = "gap:8px;",
                    Children =
                    [
                        new MorphBlock { SkeletonHeight = 46, SkeletonRadius = 12, Content = MakeChip("Uptime", "99.98%") },
                        new MorphBlock { SkeletonHeight = 46, SkeletonRadius = 12, Content = MakeChip("Cache hit", "91.4%") },
                        new MorphBlock { SkeletonHeight = 46, SkeletonRadius = 12, Content = MakeChip("Throughput", "4.2k/s") },
                    ],
                },
            ],
        };
    }

    private static Div MakeChip(string label, string val)
        => new()
        {
            Class = "flex flex-col rounded-control border border-border-subtle bg-surface-muted/50 px-2.5 py-1.5",
            Children =
            [
                new UIText(label) { Class = "text-[10px] text-muted" },
                new UIText(val) { Class = "text-xs font-semibold tabular-nums text-foreground" },
            ],
        };

    private static bool HasCardClass(string? className)
    {
        if (string.IsNullOrWhiteSpace(className))
        {
            return false;
        }
        ReadOnlySpan<char> span = className.AsSpan();
        int i = 0;
        while (i < span.Length)
        {
            while (i < span.Length && char.IsWhiteSpace(span[i])) i++;
            int start = i;
            while (i < span.Length && !char.IsWhiteSpace(span[i])) i++;
            if (i - start == 4 && span.Slice(start, 4).Equals("card".AsSpan(), StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private static string Px(double value)
        => FormattableString.Invariant($"{value:0.##}px");
}
