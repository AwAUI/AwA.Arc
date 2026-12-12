using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>A card stack decision: thrown left (Arc "Pass") or right ("Keep").</summary>
public enum CardDecision
{
    Left,
    Right,
}

/// <summary>Card model displayed inside <see cref="CardStack"/>.</summary>
public sealed record CardStackItem(
    string Id,
    string Title,
    string? Subtitle = null,
    string? Badge = null,
    Node? Content = null);

/// <summary>
/// A deck of cards reviewed one at a time (1:1 port of official Arc <c>CardStack</c>):
/// drag or flick the top card left or right, or use the buttons and arrow keys.
/// The top card tilts from its grab point (top half follows drag, bottom half opposes),
/// shows Pass/Keep stamp pills scaling smoothly with drag distance, lifts cards behind as it moves away,
/// projects velocity-preserving fly-off throws vs snappy Morph spring snap-backs,
/// flies undone cards back from their exact exit vector, deals Reset cards back deepest-first,
/// and animates every frame imperatively via <see cref="Element.SetStyleOverride"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class CardStack : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    // Structural revision: incremented ONLY when realized card set, deck position, or layout breakpoint changes.
    // NEVER mutated during pointer drags or 60fps animation frames!
    private readonly State<int> _deckRevision = new(0);
    private readonly State<bool> _isCompact = new(false);
    private readonly State<bool> _isNarrow = new(false);

    // Deck model state (matches TKCode.Arc CardStack.cs)
    private readonly List<(int Index, CardDecision Decision)> _history = new();
    private readonly List<int> _flying = new();
    private readonly Dictionary<int, (double ExitX, double ExitY, double Tilt)> _exits = new();
    private readonly Dictionary<int, (double ExitX, double ExitY, double Tilt, double Delay)> _returning = new();
    private readonly Dictionary<int, (double Vx, double Vy)> _flings = new();
    private readonly Dictionary<int, CardMotionSlot> _slots = new();
    private readonly List<int> _shownBuffer = new(8);
    private readonly List<int> _staleKeys = new(8);
    private readonly CardStackVelocityTracker _velocity = new(windowMs: 80.0, staleAfterMs: 60.0);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _emptyRef = new();
    private readonly Ref<Element> _emptyFocusRingRef = new();

    private string[] _itemSignature = Array.Empty<string>();
    private int _position;
    private double _lift;
    private bool _stageFocused;
    private bool _emptyShown;
    private bool _emptyEntering;
    private CardScalarTrack _emptyProgress = new(0.0);
    private string? _lastAnnouncement;

    // Active drag gesture state (zero State<> mutations!)
    private long _dragPointerId = -1;
    private int _dragCardIndex = -1;
    private bool _dragStarted;
    private double _dragStartX;
    private double _dragStartY;
    private double _dragOriginX;
    private double _dragOriginY;
    private double _dragLastMoveSec;

    // Unified UIClock animation scheduler
    private IDisposable? _frameSchedule;
    private Action? _tickAction;

    // Diagnostic/test counter verifying zero per-frame DOM rebuilds
    internal int BuildCount { get; private set; }

    /// <summary>Ordered deck of cards to review.</summary>
    public IReadOnlyList<CardStackItem> Items { get; set; } = Array.Empty<CardStackItem>();

    /// <summary>Label for the left/pass button and drag stamp (default "Pass").</summary>
    public string LeftLabel { get; set; } = "Pass";

    /// <summary>Label for the right/keep button and drag stamp (default "Keep").</summary>
    public string RightLabel { get; set; } = "Keep";

    /// <summary>Past tense of the left action for announcements (e.g. "skipped").</summary>
    public string? LeftOutcome { get; set; }

    /// <summary>Past tense of the right action for announcements (e.g. "shortlisted").</summary>
    public string? RightOutcome { get; set; }

    /// <summary>Accessible name of the stack (default "Cards").</summary>
    public string Label { get; set; } = "Cards";

    /// <summary>Optional short-name selector used in accessible card labels and announcements.</summary>
    public Func<CardStackItem, string>? LabelSelector { get; set; }

    /// <summary>Optional custom card face renderer. When set, replaces the default Title/Subtitle/Badge card layout.</summary>
    public Func<CardStackItem, Node>? ItemTemplate { get; set; }

    /// <summary>Shows Pass, Undo, and Keep buttons beneath the stack (default true).</summary>
    public bool ShowControls { get; set; } = true;

    /// <summary>Empty state title shown after every card is decided (default "All cards reviewed").</summary>
    public string EmptyTitle { get; set; } = "All cards reviewed";

    /// <summary>Optional custom node replacing the default empty state once every card is decided.</summary>
    public Node? EmptyContent { get; set; }

    /// <summary>Optional factory receiving the stack's <see cref="Reset"/> callback to build custom empty-state content.</summary>
    public Func<Action, Node>? EmptyContentBuilder { get; set; }

    /// <summary>Optional explicit card height in logical pixels (defaults to 304px, or 280px below 416px width).</summary>
    public double? CardHeight { get; set; }

    /// <summary>Invoked when a card is decided left or right.</summary>
    public Action<CardStackItem, CardDecision>? OnDecided { get; set; }

    /// <summary>Invoked when the last decision is undone.</summary>
    public Action<CardStackItem, CardDecision>? OnDecisionUndone { get; set; }

    /// <summary>Invoked when the stack is reset back to the first card.</summary>
    public Action? OnReset { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Index of the current top card (equals item count once every card has been decided).</summary>
    public int CurrentIndex => _position;

    /// <summary>True when there is at least one decision that can be undone.</summary>
    public bool CanUndo => _history.Count > 0;

    /// <summary>Last polite screen-reader announcement produced by a decision, undo, or reset.</summary>
    public string? LastAnnouncement => _lastAnnouncement;

    /// <summary>True while any spring or tween animation is actively ticking.</summary>
    public bool IsMotionRunning => _frameSchedule is not null;

    /// <summary>Indices of decided cards currently flying out of the stage.</summary>
    internal IReadOnlyList<int> FlyingIndices => _flying;

    /// <summary>Current lift factor [0..1] applied to underneath cards while the top card is displaced.</summary>
    internal double CurrentLift => _lift;

    /// <summary>Reads the current imperative motion snapshot of a realized card (for verification tests).</summary>
    internal bool TryGetCardMotion(
        int index,
        out double x,
        out double y,
        out double depth,
        out double fade,
        out double tilt,
        out double keepStamp,
        out double passStamp)
    {
        if (_slots.TryGetValue(index, out var slot))
        {
            x = slot.X.Value;
            y = slot.Y.Value;
            depth = slot.Depth.Value;
            fade = slot.Fade.Value;
            tilt = slot.Tilt;
            keepStamp = CardStackMath.KeepStamp(x);
            passStamp = CardStackMath.PassStamp(x);
            return true;
        }
        x = y = depth = fade = tilt = keepStamp = passStamp = 0.0;
        return false;
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _dragPointerId = -1;
        _dragCardIndex = -1;
        _dragStarted = false;
        _slots.Clear();
    }

    #region Public Imperative API

    /// <summary>Decides the top card (drag release, button, keyboard, or code).</summary>
    public void Decide(CardDecision decision)
    {
        var items = Items ?? Array.Empty<CardStackItem>();
        int count = items.Count;
        if (_position >= count)
        {
            return;
        }

        int index = _position;
        var item = items[index];
        var motionLevel = EffectiveMotionLevel();
        double now = NowSeconds();

        _slots.TryGetValue(index, out var thrown);
        if (thrown is not null)
        {
            CancelDragOn(thrown);
        }

        SetLift(0.0, now, motionLevel);
        _position++;
        _history.Add((index, decision));
        _returning.Clear();

        if (thrown is not null && motionLevel != ArcMotionLevel.Off && !_flying.Contains(index))
        {
            _flying.Add(index);
        }

        int remaining = count - _position;
        string? outcome = decision == CardDecision.Right ? RightOutcome : LeftOutcome;
        string action = decision == CardDecision.Right ? RightLabel : LeftLabel;
        string name = LabelFor(item);
        _lastAnnouncement = $"{name}{(outcome is not null ? " " + outcome : ": " + action)}. {(remaining > 0 ? $"{remaining} left." : "All cards reviewed.")}";

        if (thrown is not null)
        {
            StartThrow(thrown, index, decision, now, motionLevel);
        }
        else
        {
            // Card decided before being realized still records a default exit vector for Undo.
            int dir = decision == CardDecision.Right ? 1 : -1;
            var exit = CardStackMath.ExitFor(0.0, 0.0, dir * CardStackMath.DefaultFlingX, CardStackMath.DefaultFlingY, dir, CardStackMath.StageMaxWidth);
            _exits[index] = (exit.X, exit.Y, 1.0);
        }

        SyncAllSlots(items, now, motionLevel);
        UpdateEmptyState(count, now, motionLevel, animate: true);
        BumpRevision();
        EnsureLoop();
        OnDecided?.Invoke(item, decision);
    }

    /// <summary>Undoes the last decision: the card flies back from where it left.</summary>
    public void Undo()
    {
        var items = Items ?? Array.Empty<CardStackItem>();
        if (_history.Count == 0)
        {
            return;
        }

        var (index, decision) = _history[^1];
        _history.RemoveAt(_history.Count - 1);
        _position = Math.Clamp(index, 0, items.Count);
        _flying.Remove(index);
        _returning.Clear();

        if (_exits.TryGetValue(index, out var exit))
        {
            _returning[index] = (exit.ExitX, exit.ExitY, exit.Tilt, 0.0);
        }

        var item = index >= 0 && index < items.Count ? items[index] : null;
        if (item is not null)
        {
            _lastAnnouncement = $"{LabelFor(item)} restored.";
        }

        double now = NowSeconds();
        var motionLevel = EffectiveMotionLevel();
        SyncAllSlots(items, now, motionLevel);

        if (_slots.TryGetValue(index, out var card))
        {
            _returning.Remove(index);
            StartReturn(card, 0.0, now, motionLevel);
        }

        UpdateEmptyState(items.Count, now, motionLevel, animate: true);
        BumpRevision();
        EnsureLoop();

        if (item is not null)
        {
            OnDecisionUndone?.Invoke(item, decision);
        }
    }

    /// <summary>Brings every card back. The deck deals itself back: the card that will sit deepest returns first.</summary>
    public void Reset()
    {
        var items = Items ?? Array.Empty<CardStackItem>();
        if (_history.Count == 0 && _position == 0)
        {
            return;
        }

        int count = Math.Min(CardStackMath.Visible, items.Count);
        int previous = _position;
        _returning.Clear();
        for (int i = 0; i < count; i++)
        {
            if (i < previous && _exits.TryGetValue(i, out var exit))
            {
                _returning[i] = (exit.ExitX, exit.ExitY, exit.Tilt, (count - 1 - i) * CardStackMath.ResetStaggerSeconds);
            }
        }

        _position = 0;
        _history.Clear();
        _flying.Clear();
        _flings.Clear();
        _lift = 0.0;
        _lastAnnouncement = "All cards are back in the stack.";

        double now = NowSeconds();
        var motionLevel = EffectiveMotionLevel();
        SyncAllSlots(items, now, motionLevel);

        foreach (var pair in _slots)
        {
            if (pair.Value.WasDecided)
            {
                double delay = _returning.Remove(pair.Key, out var back) ? back.Delay : 0.0;
                StartReturn(pair.Value, delay, now, motionLevel);
            }
        }

        UpdateEmptyState(items.Count, now, motionLevel, animate: true);
        BumpRevision();
        EnsureLoop();
        OnReset?.Invoke();
    }

    #endregion

    protected override Node Build()
    {
        BuildCount++;
        _ = _deckRevision.Value;
        bool compact = _isCompact.Value;
        bool narrow = _isNarrow.Value;
        var tokens = ArcThemeManager.Tokens;

        var items = Items ?? Array.Empty<CardStackItem>();
        EnsureItemSignature(items);

        double now = NowSeconds();
        var motionLevel = EffectiveMotionLevel();
        SyncAllSlots(items, now, motionLevel);

        // Measure own width after layout for responsive breakpoints (26rem = 416px, 22.5rem = 360px)
        UseEffect(() =>
        {
            Root?.RequestAfterLayout(() =>
            {
                if (!IsMounted) return;
                MeasureResponsiveBreakpoints();
                ApplyAllVisuals();
            });
            return null;
        }, _deckRevision.Peek(), items.Count);

        int count = items.Count;
        bool hasCards = _position < count;
        bool isReviewed = _position >= count && _flying.Count == 0;
        bool showEmptyInDom = _position >= count || _emptyProgress.IsActive || _emptyProgress.Value > 0.001;

        double cardHeight = CardHeight ?? (compact ? CardStackMath.CompactCardHeight : CardStackMath.CardHeight);
        double stageHeight = cardHeight + 24.0;

        // Compute OKLCH-mixed Keep stamp fill & border (exact match to CardStackToken.cs)
        string keepFillCss = Oklch.ToCssHex(Oklch.MixOklab(tokens.SurfaceRaised, tokens.Success, 0.09));
        string keepBorderCss = Oklch.ToCssHex(Oklch.MixOklab(tokens.Border, tokens.Success, 0.32));
        string shadeCss = tokens.IsDark ? "rgba(0, 0, 0, 0.22)" : "rgba(0, 0, 0, 0.035)";

        var stageChildren = new NodeList(8);

        // 1. Empty state panel (sits at top of stage at exact cardHeight)
        if (showEmptyInDom)
        {
            Node emptyInner;
            if (EmptyContent is not null)
            {
                emptyInner = EmptyContent;
            }
            else if (EmptyContentBuilder is not null)
            {
                emptyInner = EmptyContentBuilder(Reset);
            }
            else
            {
                var startOverBtn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "inline-flex min-h-[44px] items-center justify-center gap-2 rounded-control border border-border bg-surface text-sm font-medium text-foreground hover:bg-surface-muted arc-press-97 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        compact ? "px-3" : "px-4"),
                    OnClick = _ => Reset(),
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.RotateCcw, "size-4 shrink-0 pointer-events-none"),
                        new UIText("Start over"),
                    ],
                };
                startOverBtn.Attributes["type"] = "button";
                startOverBtn.Attributes["data-slot"] = "arc-card-stack-reset";

                emptyInner = new Div
                {
                    Class = "flex flex-col items-center justify-center gap-3 text-center",
                    Children =
                    [
                        new UIText(EmptyTitle) { Class = "text-base font-medium text-foreground" },
                        startOverBtn,
                    ],
                };
            }

            double emptyProg = _emptyProgress.Value;
            double emptyRest = _emptyEntering ? 1.0 - emptyProg : 0.0;
            double emptyTy = 8.0 * emptyRest;
            double emptyBlur = 4.0 * emptyRest;
            string emptyPointerEvents = _position >= count ? "auto" : "none";
            string emptyStyle = BuildEmptyStyle(cardHeight, emptyProg, emptyTy, emptyBlur, emptyPointerEvents);

            var emptyCard = new Div
            {
                Key = "empty-state",
                Ref = _emptyRef,
                Class = "absolute top-0 left-0 right-0 flex flex-col items-center justify-center rounded-surface border border-border bg-surface p-6",
                Style = emptyStyle,
                Children = [emptyInner],
            };
            emptyCard.Attributes["data-slot"] = "arc-card-stack-empty";
            stageChildren.Add(emptyCard);

            var emptyRing = new Div
            {
                Key = "empty-focus-ring",
                Ref = _emptyFocusRingRef,
                Class = "pointer-events-none absolute -top-[5px] -left-[5px] -right-[5px] rounded-[39px] border-2 border-focus-ring",
                Style = FormattableString.Invariant($"height: {cardHeight + 10.0:0.##}px; opacity: {(_stageFocused && isReviewed ? "1" : "0")};"),
            };
            emptyRing.Attributes["aria-hidden"] = "true";
            stageChildren.Add(emptyRing);
        }

        // 2. Realized cards (at most 4 stacked + any still flying; ordered back-to-front)
        CollectShownIndices(count);
        for (int s = _shownBuffer.Count - 1; s >= 0; s--)
        {
            int idx = _shownBuffer[s];
            if (!_slots.TryGetValue(idx, out var slot))
            {
                continue;
            }
            var item = items[idx];
            int capturedIndex = idx;

            Node faceContent = BuildCardFaceContent(item);

            double depth = slot.Depth.Value;
            double x = slot.X.Value;
            double y = slot.Y.Value;
            double fade = slot.Fade.Value;
            double presence = CardStackMath.Presence(depth);
            double shadeOpacity = CardStackMath.Shade(depth);
            double keepOpacity = CardStackMath.KeepStamp(x);
            double passOpacity = CardStackMath.PassStamp(x);
            double shadowOpacity = slot.Shadow.Value;
            bool showStamps = slot.IsInteractive || slot.IsFlying;
            int zIndex = ComputeZIndex(slot);

            var shadowEl = new Div
            {
                Ref = slot.ShadowRef,
                Class = "pointer-events-none absolute inset-0 rounded-surface shadow-floating",
                Style = FormattableString.Invariant($"opacity: {shadowOpacity:0.###};"),
            };
            shadowEl.Attributes["aria-hidden"] = "true";

            var shadeEl = new Div
            {
                Ref = slot.ShadeRef,
                Class = "pointer-events-none absolute inset-0",
                Style = FormattableString.Invariant($"background: {shadeCss}; opacity: {shadeOpacity:0.###};"),
            };
            shadeEl.Attributes["aria-hidden"] = "true";

            var faceEl = new Div
            {
                Class = "relative h-full w-full overflow-hidden rounded-surface border border-border bg-surface",
                Children = [faceContent, shadeEl],
            };
            faceEl.Attributes["data-slot"] = "arc-card-stack-face";

            var keepStamp = new Div
            {
                Ref = slot.KeepStampRef,
                Class = "pointer-events-none absolute top-4 left-4 inline-flex h-8 items-center gap-1.5 rounded-pill border pl-2.5 pr-3 text-sm font-medium text-foreground select-none",
                Style = FormattableString.Invariant(
                    $"background: {keepFillCss}; border-color: {keepBorderCss}; opacity: {keepOpacity:0.###}; visibility: {(showStamps ? "visible" : "hidden")};"),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Check, "size-4 shrink-0 text-success pointer-events-none"),
                    new UIText(RightLabel),
                ],
            };
            keepStamp.Attributes["data-slot"] = "arc-card-stack-keep-stamp";
            keepStamp.Attributes["aria-hidden"] = "true";

            var passStamp = new Div
            {
                Ref = slot.PassStampRef,
                Class = "pointer-events-none absolute top-4 right-4 inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface-raised pl-2.5 pr-3 text-sm font-medium text-foreground select-none",
                Style = FormattableString.Invariant(
                    $"opacity: {passOpacity:0.###}; visibility: {(showStamps ? "visible" : "hidden")};"),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.X, "size-4 shrink-0 text-secondary pointer-events-none"),
                    new UIText(LeftLabel),
                ],
            };
            passStamp.Attributes["data-slot"] = "arc-card-stack-pass-stamp";
            passStamp.Attributes["aria-hidden"] = "true";

            var focusRing = new Div
            {
                Ref = slot.FocusRingRef,
                Class = "pointer-events-none absolute -inset-[5px] rounded-[39px] border-2 border-focus-ring",
                Style = FormattableString.Invariant($"opacity: {(_stageFocused && slot.IsInteractive ? "1" : "0")};"),
            };
            focusRing.Attributes["aria-hidden"] = "true";

            string innerTransform = FormatCardTransform(x, y, CardStackMath.RotationDegrees(x, slot.Tilt));
            string cursor = slot.IsDragging ? "grabbing" : slot.IsInteractive ? "grab" : "default";

            var cardInner = new Div
            {
                Ref = slot.CardRef,
                Class = "relative h-full w-full select-none",
                Style = FormattableString.Invariant($"transform-origin: 50% 50%; transform: {innerTransform}; cursor: {cursor};"),
                OnPointerDown = e => BeginDrag(e, capturedIndex),
                OnPointerMove = e => MoveDrag(e, capturedIndex),
                OnPointerUp = e => EndDrag(e, capturedIndex),
                OnPointerCancel = e => CancelDrag(e, capturedIndex),
                Children = [shadowEl, faceEl, keepStamp, passStamp, focusRing],
            };
            cardInner.Attributes["data-slot"] = "arc-card-stack-card-body";

            string slotTransform = FormatSlotTransform(depth);
            double totalOpacity = Math.Clamp(presence * fade, 0.0, 1.0);

            var slotOuter = new Div
            {
                Key = FormattableString.Invariant($"card-{idx}-{item.Id}"),
                Ref = slot.SlotRef,
                Class = "absolute top-0 left-0 right-0 select-none",
                Style = FormattableString.Invariant(
                    $"height: {cardHeight:0.##}px; transform-origin: 50% 100%; transform: {slotTransform}; opacity: {totalOpacity:0.###}; z-index: {zIndex}; pointer-events: {(slot.IsInteractive ? "auto" : "none")};"),
                Children = [cardInner],
            };
            slotOuter.Attributes["data-slot"] = "arc-card-stack-card";
            slotOuter.Attributes["data-card-id"] = item.Id;
            slotOuter.Attributes["data-depth"] = slot.Slot.ToString(CultureInfo.InvariantCulture);
            if (slot.IsInteractive)
            {
                slotOuter.Attributes["aria-label"] = FormattableString.Invariant($"{LabelFor(item)}, {idx + 1} of {count}");
            }
            else
            {
                slotOuter.Attributes["aria-hidden"] = "true";
            }

            stageChildren.Add(slotOuter);
        }

        // 3. Stage container (focusable group with card-stack role description)
        var stage = new Div
        {
            Ref = _stageRef,
            TabIndex = 0,
            Role = Role.Group,
            AriaLabel = Label,
            Class = "relative w-full max-w-[320px] outline-none select-none",
            Style = FormattableString.Invariant($"height: {stageHeight:0.##}px; overflow: visible;"),
            OnFocus = _ => UpdateStageFocusVisible(),
            OnBlur = _ => SetStageFocus(false),
            OnKeyDown = OnStageKeyDown,
            Children = stageChildren,
        };
        stage.Attributes["data-slot"] = "arc-card-stack-stage";
        stage.Attributes["aria-roledescription"] = "card stack";

        var rootChildren = new NodeList(3) { stage };

        // 4. Button controls row (Neutral Left, Quiet Undo, Primary Right)
        if (ShowControls)
        {
            bool decisionsDisabled = !hasCards;
            bool undoDisabled = _history.Count == 0;
            string padX = compact ? "px-3" : "px-4";

            var leftBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex min-h-[44px] items-center justify-center gap-2 rounded-control border border-border bg-surface text-sm font-medium text-foreground transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    padX,
                    decisionsDisabled ? "opacity-[0.42] cursor-default" : "hover:bg-surface-muted arc-press-97 cursor-pointer"),
                OnClick = _ =>
                {
                    if (_position < (Items?.Count ?? 0)) Decide(CardDecision.Left);
                },
                Children =
                [
                    ArcParts.Glyph(ArcIcons.X, "size-4 shrink-0 pointer-events-none"),
                    new UIText(LeftLabel),
                ],
            };
            leftBtn.Attributes["type"] = "button";
            leftBtn.Attributes["data-slot"] = "arc-card-stack-left";
            leftBtn.Attributes["aria-disabled"] = decisionsDisabled ? "true" : "false";

            var undoChildren = new NodeList(narrow ? 1 : 2)
            {
                ArcParts.Glyph(ArcIcons.RotateCcw, "size-4 shrink-0 pointer-events-none"),
            };
            if (!narrow)
            {
                undoChildren.Add(new UIText("Undo"));
            }

            var undoBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex min-h-[44px] items-center justify-center gap-2 rounded-control border border-transparent bg-transparent text-sm font-medium text-secondary transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    narrow ? "w-[44px] px-0" : padX,
                    undoDisabled ? "opacity-[0.42] cursor-default" : "hover:bg-surface-muted hover:text-foreground arc-press-97 cursor-pointer"),
                OnClick = _ =>
                {
                    if (_history.Count > 0) Undo();
                },
                Children = undoChildren,
            };
            undoBtn.Attributes["type"] = "button";
            undoBtn.Attributes["data-slot"] = "arc-card-stack-undo";
            undoBtn.Attributes["aria-label"] = "Undo";
            undoBtn.Attributes["aria-disabled"] = undoDisabled ? "true" : "false";

            var rightBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex min-h-[44px] items-center justify-center gap-2 rounded-control border border-accent bg-accent text-sm font-medium text-accent-foreground transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    padX,
                    decisionsDisabled ? "opacity-[0.42] cursor-default" : "hover:bg-accent-strong hover:border-accent-strong arc-press-97 cursor-pointer"),
                OnClick = _ =>
                {
                    if (_position < (Items?.Count ?? 0)) Decide(CardDecision.Right);
                },
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Check, "size-4 shrink-0 pointer-events-none"),
                    new UIText(RightLabel),
                ],
            };
            rightBtn.Attributes["type"] = "button";
            rightBtn.Attributes["data-slot"] = "arc-card-stack-right";
            rightBtn.Attributes["aria-disabled"] = decisionsDisabled ? "true" : "false";

            var controlsRow = new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-2",
                Children = [leftBtn, undoBtn, rightBtn],
            };
            controlsRow.Attributes["data-slot"] = "arc-card-stack-controls";
            rootChildren.Add(controlsRow);
        }

        // 5. Polite screen-reader live region
        var announcer = new Div
        {
            Class = "sr-only",
            Children = string.IsNullOrEmpty(_lastAnnouncement) ? [] : [new UIText(_lastAnnouncement)],
        };
        announcer.Attributes["data-slot"] = "arc-card-stack-announcer";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        rootChildren.Add(announcer);

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = rootChildren },
            "arc-card-stack",
            compact ? "flex w-full flex-col items-center gap-4" : "flex w-full flex-col items-center gap-5",
            Class,
            Rest);
        root.Attributes["data-index"] = _position.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-remaining"] = Math.Max(0, count - _position).ToString(CultureInfo.InvariantCulture);
        if (compact) root.Attributes["data-compact"] = "true";
        if (narrow) root.Attributes["data-narrow"] = "true";
        if (isReviewed) root.Attributes["data-reviewed"] = "true";
        return root;
    }

    private Node BuildCardFaceContent(CardStackItem item)
    {
        if (ItemTemplate is not null)
        {
            return new Div
            {
                Class = "h-full w-full",
                Children = [ItemTemplate(item)],
            };
        }

        bool contentOnly = item.Content is not null
            && string.IsNullOrEmpty(item.Title)
            && string.IsNullOrEmpty(item.Subtitle)
            && string.IsNullOrEmpty(item.Badge);

        if (contentOnly)
        {
            return new Div
            {
                Class = "h-full w-full",
                Children = [item.Content!],
            };
        }

        var body = new NodeList(4);
        if (!string.IsNullOrEmpty(item.Badge))
        {
            body.Add(new Span(item.Badge)
            {
                Class = "inline-flex w-fit items-center rounded-pill bg-accent-subtle px-2.5 py-0.5 text-[11px] font-medium text-accent",
            });
        }
        if (!string.IsNullOrEmpty(item.Title))
        {
            body.Add(new UIText(item.Title) { Class = "text-[18px] font-medium leading-snug text-foreground" });
        }
        if (!string.IsNullOrEmpty(item.Subtitle))
        {
            body.Add(new UIText(item.Subtitle) { Class = "text-[14px] leading-relaxed text-secondary" });
        }
        if (item.Content is not null)
        {
            body.Add(new Div { Class = "mt-2 min-h-0 flex-1 w-full", Children = [item.Content] });
        }

        return new Div
        {
            Class = "flex h-full w-full flex-col gap-1.5 p-5",
            Children = body,
        };
    }

    #region Model & Slot Lifecycle

    private void EnsureItemSignature(IReadOnlyList<CardStackItem> items)
    {
        bool changed = items.Count != _itemSignature.Length;
        if (!changed)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (!string.Equals(items[i].Id, _itemSignature[i], StringComparison.Ordinal))
                {
                    changed = true;
                    break;
                }
            }
        }

        if (!changed)
        {
            return;
        }

        _itemSignature = new string[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            _itemSignature[i] = items[i].Id;
        }

        // Collection identity changed -> start the deck over cleanly (matches TKCode.Arc OnItemsReset).
        _position = 0;
        _history.Clear();
        _flying.Clear();
        _exits.Clear();
        _returning.Clear();
        _flings.Clear();
        _slots.Clear();
        _lift = 0.0;
        _dragPointerId = -1;
        _dragCardIndex = -1;
        _dragStarted = false;
        _emptyShown = items.Count == 0;
        _emptyEntering = false;
        _emptyProgress.Jump(items.Count == 0 ? 1.0 : 0.0);
        StopLoop();
    }

    private void CollectShownIndices(int itemCount)
    {
        _shownBuffer.Clear();
        int end = Math.Min(itemCount, _position + CardStackMath.Visible);
        for (int i = _position; i < end; i++)
        {
            _shownBuffer.Add(i);
        }
        for (int i = 0; i < _flying.Count; i++)
        {
            int idx = _flying[i];
            if (idx >= 0 && idx < itemCount && (idx < _position || idx >= end))
            {
                _shownBuffer.Add(idx);
            }
        }
    }

    private void SyncAllSlots(IReadOnlyList<CardStackItem> items, double nowSec, ArcMotionLevel motionLevel)
    {
        int count = items.Count;
        CollectShownIndices(count);

        // Recycle slots no longer shown
        _staleKeys.Clear();
        foreach (var kvp in _slots)
        {
            if (!_shownBuffer.Contains(kvp.Key))
            {
                _staleKeys.Add(kvp.Key);
            }
        }
        for (int i = 0; i < _staleKeys.Count; i++)
        {
            _slots.Remove(_staleKeys[i]);
        }

        // Realize and update shown slots
        for (int i = 0; i < _shownBuffer.Count; i++)
        {
            int index = _shownBuffer[i];
            bool fresh = false;
            if (!_slots.TryGetValue(index, out var card))
            {
                fresh = true;
                card = new CardMotionSlot();
                bool decidedInit = DecisionOf(index) is not null;
                card.Reset(index, items[index].Id, decidedInit ? 0 : index - _position);
                _slots[index] = card;
            }

            bool decided = DecisionOf(index) is not null;
            int slotIndex = decided ? 0 : index - _position;
            card.Index = index;
            card.CardId = items[index].Id;
            card.Slot = slotIndex;
            bool interactive = !decided && slotIndex == 0;
            card.IsInteractive = interactive;
            card.IsFlying = decided && _flying.Contains(index);
            if (!interactive && card.IsDragging)
            {
                CancelDragOn(card);
            }
            if (decided && fresh)
            {
                card.WasDecided = true;
            }

            double targetDepth = slotIndex - (slotIndex > 0 ? _lift * CardStackMath.Lift : 0.0);
            if (fresh)
            {
                card.Depth.Jump(targetDepth);
            }
            else if (Math.Abs(card.Depth.Target - targetDepth) > 1e-6)
            {
                AnimateDepth(card, targetDepth, nowSec, motionLevel);
            }

            // A freshly mounted card brought back by Undo or Reset starts where it left the screen
            if (fresh && _returning.Remove(index, out var back))
            {
                if (motionLevel == ArcMotionLevel.Full)
                {
                    card.Tilt = back.Tilt;
                    card.X.Jump(back.ExitX);
                    card.Y.Jump(back.ExitY);
                }
                card.Fade.Jump(0.0);
                card.IsSettled = false;
                StartReturn(card, back.Delay, nowSec, motionLevel);
            }
        }
    }

    private CardDecision? DecisionOf(int index)
    {
        for (int i = _history.Count - 1; i >= 0; i--)
        {
            if (_history[i].Index == index)
            {
                return _history[i].Decision;
            }
        }
        return null;
    }

    private string LabelFor(CardStackItem item)
    {
        if (LabelSelector is { } selector)
        {
            return selector(item) ?? string.Empty;
        }
        return !string.IsNullOrEmpty(item.Title) ? item.Title : item.Id;
    }

    private int ComputeZIndex(CardMotionSlot slot)
    {
        if (slot.WasDecided || slot.IsFlying)
        {
            int flyIdx = _flying.IndexOf(slot.Index);
            return 20 + Math.Max(0, flyIdx);
        }
        return CardStackMath.Visible - slot.Slot;
    }

    #endregion

    #region Pointer Drag Gesture (Zero DOM Rebuilds)

    private void BeginDrag(PointerEvent e, int index)
    {
        if (e.Button != PointerButtons.Left && e.PointerType == PointerType.Mouse)
        {
            return;
        }
        if (!_slots.TryGetValue(index, out var card) || !card.IsInteractive)
        {
            return;
        }
        if (IsInteractiveChildTarget(e.Target, card.CardRef.Current))
        {
            return;
        }

        double now = NowSeconds();
        card.X.SyncVelocity(now);
        card.Y.SyncVelocity(now);
        card.X.Stop();
        card.Y.Stop();
        card.IsHoming = false;

        // Grab-point torque: grabbing top half tilts with drag (+1); bottom half tilts opposite (-1).
        if (Math.Abs(card.X.Value) < 2.0 && card.CardRef.Current is { } cardEl)
        {
            var rect = cardEl.GetBoundingClientRect();
            if (rect.Height > 1f)
            {
                double localY = e.Position.Y - rect.Y;
                card.Tilt = localY < rect.Height * 0.5 ? 1.0 : -1.0;
            }
        }

        _dragPointerId = e.PointerId;
        _dragCardIndex = index;
        _dragStarted = false;
        _dragStartX = e.Position.X;
        _dragStartY = e.Position.Y;
        _dragOriginX = card.X.Value;
        _dragOriginY = CardStackMath.UnresistY(card.Y.Value);

        double eventSec = PointerTimeSeconds(e, now);
        _dragLastMoveSec = eventSec;
        _velocity.Reset();
        _velocity.AddSample(e.Position.X, e.Position.Y, eventSec);

        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        card.IsDragging = true;
        AnimateShadow(card, 1.0, now, EffectiveMotionLevel());
        ApplyCardVisual(card);
        EnsureLoop();
    }

    private void MoveDrag(PointerEvent e, int index)
    {
        if (_dragPointerId != e.PointerId || _dragCardIndex != index)
        {
            return;
        }
        if (!_slots.TryGetValue(index, out var card) || !card.IsDragging || !card.IsInteractive)
        {
            return;
        }

        double dx = e.Position.X - _dragStartX;
        double dy = e.Position.Y - _dragStartY;
        if (!_dragStarted)
        {
            if (Math.Sqrt(dx * dx + dy * dy) < CardStackMath.DragThreshold)
            {
                return;
            }
            _dragStarted = true;
        }

        double now = NowSeconds();
        double eventSec = PointerTimeSeconds(e, now);
        _dragLastMoveSec = eventSec;
        _velocity.AddSample(e.Position.X, e.Position.Y, eventSec);

        card.X.Jump(_dragOriginX + dx);
        card.Y.Jump(CardStackMath.ResistY(_dragOriginY + dy));

        var motionLevel = EffectiveMotionLevel();
        SetLift(CardStackMath.LiftFor(card.X.Value, card.Y.Value), now, motionLevel);
        ApplyCardVisual(card);
        EnsureLoop();
    }

    private void EndDrag(PointerEvent e, int index)
    {
        if (_dragPointerId != e.PointerId || _dragCardIndex != index)
        {
            return;
        }
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);

        double now = NowSeconds();
        double eventSec = PointerTimeSeconds(e, now);
        if (_dragStarted)
        {
            _velocity.AddSample(e.Position.X, e.Position.Y, eventSec);
        }

        var (vx, vy) = _dragStarted ? _velocity.GetVelocity(eventSec) : (0.0, 0.0);
        ReleaseDrag(index, vx, vy, now);
    }

    private void CancelDrag(PointerEvent e, int index)
    {
        if (_dragPointerId != e.PointerId || _dragCardIndex != index)
        {
            return;
        }
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        ReleaseDrag(index, 0.0, 0.0, NowSeconds());
    }

    private void ReleaseDrag(int index, double vx, double vy, double nowSec)
    {
        _dragPointerId = -1;
        _dragCardIndex = -1;
        _dragStarted = false;

        if (!_slots.TryGetValue(index, out var card) || !card.IsDragging)
        {
            return;
        }

        card.IsDragging = false;
        if (!card.IsInteractive || index != _position || index >= (Items?.Count ?? 0))
        {
            ApplyCardVisual(card);
            return;
        }

        double width = CardWidthOf(card);
        int direction = CardStackMath.ReleaseDirection(card.X.Value, card.Y.Value, vx, vy, width);
        if (direction != 0)
        {
            _flings[index] = (vx, vy);
            Decide(direction > 0 ? CardDecision.Right : CardDecision.Left);
            return;
        }

        // Below threshold: snap back home on Morph spring with preserved release velocity!
        var motionLevel = EffectiveMotionLevel();
        AnimateShadow(card, 0.0, nowSec, motionLevel);
        if (motionLevel != ArcMotionLevel.Full)
        {
            card.X.Jump(0.0);
            card.Y.Jump(0.0);
            SetLift(0.0, nowSec, motionLevel);
            ApplyAllVisuals();
            return;
        }

        card.X.AnimateSpring(nowSec, 0.0, ArcMotionPresets.Morph, initialVelocity: vx, restDelta: 0.25, restSpeed: 1.0);
        card.Y.AnimateSpring(nowSec, 0.0, ArcMotionPresets.Morph, initialVelocity: vy, restDelta: 0.25, restSpeed: 1.0);
        ApplyCardVisual(card);
        EnsureLoop();
    }

    private void CancelDragOn(CardMotionSlot card)
    {
        if (_dragCardIndex == card.Index)
        {
            _dragPointerId = -1;
            _dragCardIndex = -1;
            _dragStarted = false;
        }
        card.IsDragging = false;
    }

    private static bool IsInteractiveChildTarget(Element? target, Element? boundary)
    {
        for (var el = target; el is not null && !ReferenceEquals(el, boundary); el = el.Parent)
        {
            if (el.Tag is "button" or "input" or "textarea" or "select" or "a")
            {
                return true;
            }
        }
        return false;
    }

    #endregion

    #region Throw, Return, Lift, Empty State & Animation Loop

    private void StartThrow(CardMotionSlot card, int index, CardDecision decision, double nowSec, ArcMotionLevel motionLevel)
    {
        card.IsHoming = false;
        card.WasDecided = true;
        card.IsFlying = motionLevel != ArcMotionLevel.Off;
        card.IsInteractive = false;

        int direction = decision == CardDecision.Right ? 1 : -1;
        double width = CardWidthOf(card);
        var (vx, vy) = _flings.Remove(index, out var fling)
            ? fling
            : (direction * CardStackMath.DefaultFlingX, CardStackMath.DefaultFlingY);
        var exit = CardStackMath.ExitFor(card.X.Value, card.Y.Value, vx, vy, direction, width);
        _exits[index] = (exit.X, exit.Y, card.Tilt);

        if (motionLevel == ArcMotionLevel.Off)
        {
            card.Fade.Jump(0.0);
            card.Shadow.Jump(0.0);
            _flying.Remove(index);
            return;
        }

        if (motionLevel == ArcMotionLevel.Reduced)
        {
            card.Fade.AnimateTween(nowSec, 0.0, 0.15, CardTweenEasing.Linear);
            return;
        }

        AnimateShadow(card, 1.0, nowSec, motionLevel);
        card.X.AnimateSpring(nowSec, exit.X, CardStackMath.ThrowSpring, initialVelocity: vx, restDelta: 0.5, restSpeed: 2.0);
        card.Y.AnimateSpring(nowSec, exit.Y, CardStackMath.ThrowSpring, initialVelocity: vy, restDelta: 0.5, restSpeed: 2.0);
        // The fade finishes before the spring does (120ms delay + 220ms Standard ease).
        card.Fade.AnimateTween(nowSec, 0.0, 0.22, CardTweenEasing.Standard, delaySec: 0.12);
    }

    private void StartReturn(CardMotionSlot card, double delaySeconds, double nowSec, ArcMotionLevel motionLevel)
    {
        if (!card.WasDecided && card.IsSettled)
        {
            return;
        }
        card.WasDecided = false;
        card.IsSettled = true;
        card.IsFlying = false;

        if (motionLevel == ArcMotionLevel.Off)
        {
            card.X.Jump(0.0);
            card.Y.Jump(0.0);
            card.Fade.Jump(1.0);
            card.Shadow.Jump(0.0);
            card.IsHoming = false;
            return;
        }

        if (motionLevel == ArcMotionLevel.Reduced)
        {
            card.X.Jump(0.0);
            card.Y.Jump(0.0);
            card.Shadow.Jump(0.0);
            card.Fade.AnimateTween(nowSec, 1.0, 0.15, CardTweenEasing.Linear, delaySec: delaySeconds);
            return;
        }

        card.IsHoming = true;
        card.X.SyncVelocity(nowSec);
        card.Y.SyncVelocity(nowSec);
        card.X.AnimateSpring(nowSec, 0.0, ArcMotionPresets.Smooth, delaySec: delaySeconds, restDelta: 0.25, restSpeed: 1.0);
        card.Y.AnimateSpring(nowSec, 0.0, ArcMotionPresets.Smooth, delaySec: delaySeconds, restDelta: 0.25, restSpeed: 1.0);
        card.Fade.AnimateTween(nowSec, 1.0, 0.16, CardTweenEasing.Enter, delaySec: delaySeconds);
        AnimateShadow(card, 0.0, nowSec, motionLevel);
    }

    private void AnimateDepth(CardMotionSlot card, double target, double nowSec, ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Full)
        {
            card.Depth.SyncVelocity(nowSec);
            card.Depth.AnimateSpring(nowSec, target, ArcMotionPresets.Smooth, restDelta: 0.002, restSpeed: 0.01);
        }
        else
        {
            card.Depth.Jump(target);
        }
    }

    private void AnimateShadow(CardMotionSlot card, double target, double nowSec, ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Full)
        {
            card.Shadow.AnimateTween(nowSec, target, 0.16, CardTweenEasing.Standard);
        }
        else
        {
            card.Shadow.Jump(target);
        }
    }

    private void SetLift(double lift, double nowSec, ArcMotionLevel motionLevel)
    {
        if (Math.Abs(lift - _lift) < 1e-6)
        {
            return;
        }
        _lift = lift;

        foreach (var pair in _slots)
        {
            var card = pair.Value;
            if (card.Slot > 0 && DecisionOf(pair.Key) is null)
            {
                double target = card.Slot - lift * CardStackMath.Lift;
                if (lift > 0.0 && lift < 1.0 && Math.Abs(card.Depth.Target - target) < CardStackMath.LiftRetargetEpsilon)
                {
                    continue;
                }
                AnimateDepth(card, target, nowSec, motionLevel);
                if (motionLevel != ArcMotionLevel.Full)
                {
                    ApplyCardVisual(card);
                }
            }
        }
    }

    private void UpdateEmptyState(int itemCount, double nowSec, ArcMotionLevel motionLevel, bool animate)
    {
        bool empty = _position >= itemCount && _flying.Count == 0;
        if (empty == _emptyShown)
        {
            return;
        }
        _emptyShown = empty;

        bool instant = !animate || !IsMounted || motionLevel == ArcMotionLevel.Off;
        if (empty)
        {
            _emptyEntering = motionLevel == ArcMotionLevel.Full;
            if (instant)
            {
                _emptyProgress.Jump(1.0);
                return;
            }
            _emptyProgress.Jump(0.0);
            if (_emptyEntering)
            {
                _emptyProgress.AnimateTween(nowSec, 1.0, 0.24, CardTweenEasing.Enter);
            }
            else
            {
                _emptyProgress.AnimateTween(nowSec, 1.0, 0.15, CardTweenEasing.Linear);
            }
        }
        else
        {
            _emptyEntering = false;
            if (instant)
            {
                _emptyProgress.Jump(0.0);
                return;
            }
            _emptyProgress.AnimateTween(nowSec, 0.0, 0.12, CardTweenEasing.Standard);
        }
    }

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || !HasAnyActiveMotion())
        {
            return;
        }
        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private bool HasAnyActiveMotion()
    {
        if (_emptyProgress.IsActive)
        {
            return true;
        }
        foreach (var pair in _slots)
        {
            if (pair.Value.HasActiveMotion)
            {
                return true;
            }
        }
        return false;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted)
        {
            return;
        }

        double now = NowSeconds();
        var motionLevel = EffectiveMotionLevel();
        bool structuralChange = false;
        bool topOffsetMoved = false;
        CardMotionSlot? topCard = null;

        foreach (var pair in _slots)
        {
            var card = pair.Value;
            bool xActiveBefore = card.X.IsActive;
            bool yActiveBefore = card.Y.IsActive;
            bool xDone = card.X.Step(now);
            card.Y.Step(now);
            bool fadeDone = card.Fade.Step(now);
            card.Depth.Step(now);
            card.Shadow.Step(now);

            if (xDone && card.IsHoming)
            {
                card.IsHoming = false;
            }

            if ((xActiveBefore || yActiveBefore) && card.IsInteractive && !card.IsHoming && card.Index == _position)
            {
                topOffsetMoved = true;
                topCard = card;
            }

            // Flying card finished fading out -> recycle and reveal empty state if done
            if (fadeDone && card.IsFlying && card.Fade.Value <= 0.001)
            {
                if (_flying.Remove(card.Index))
                {
                    card.IsFlying = false;
                    structuralChange = true;
                }
            }

            ApplyCardVisual(card);
        }

        if (topOffsetMoved && topCard is not null)
        {
            SetLift(CardStackMath.LiftFor(topCard.X.Value, topCard.Y.Value), now, motionLevel);
        }

        bool emptyDone = _emptyProgress.Step(now);
        ApplyEmptyVisual();
        if (emptyDone && !_emptyShown)
        {
            structuralChange = true;
        }

        if (structuralChange)
        {
            var items = Items ?? Array.Empty<CardStackItem>();
            SyncAllSlots(items, now, motionLevel);
            UpdateEmptyState(items.Count, now, motionLevel, animate: true);
            BumpRevision();
        }

        if (HasAnyActiveMotion())
        {
            EnsureLoop();
        }
    }

    private void ApplyAllVisuals()
    {
        foreach (var pair in _slots)
        {
            ApplyCardVisual(pair.Value);
        }
        ApplyEmptyVisual();
    }

    private void ApplyCardVisual(CardMotionSlot slot)
    {
        double depth = slot.Depth.Value;
        double x = slot.X.Value;
        double y = slot.Y.Value;
        double fade = slot.Fade.Value;
        double presence = CardStackMath.Presence(depth);
        double totalOpacity = Math.Clamp(presence * fade, 0.0, 1.0);

        if (slot.SlotRef.Current is { } slotEl)
        {
            slotEl.SetStyleOverride("transform", FormatSlotTransform(depth));
            slotEl.SetStyleOverride("opacity", totalOpacity.ToString("0.###", CultureInfo.InvariantCulture));
            slotEl.SetStyleOverride("z-index", ComputeZIndex(slot).ToString(CultureInfo.InvariantCulture));
            slotEl.SetStyleOverride("pointer-events", slot.IsInteractive ? "auto" : "none");
        }

        if (slot.CardRef.Current is { } cardEl)
        {
            cardEl.SetStyleOverride("transform", FormatCardTransform(x, y, CardStackMath.RotationDegrees(x, slot.Tilt)));
            cardEl.SetStyleOverride("cursor", slot.IsDragging ? "grabbing" : slot.IsInteractive ? "grab" : "default");
        }

        if (slot.ShadowRef.Current is { } shadowEl)
        {
            shadowEl.SetStyleOverride("opacity", slot.Shadow.Value.ToString("0.###", CultureInfo.InvariantCulture));
        }

        if (slot.ShadeRef.Current is { } shadeEl)
        {
            shadeEl.SetStyleOverride("opacity", CardStackMath.Shade(depth).ToString("0.###", CultureInfo.InvariantCulture));
        }

        bool showStamps = slot.IsInteractive || slot.IsFlying;
        string vis = showStamps ? "visible" : "hidden";

        if (slot.KeepStampRef.Current is { } keepEl)
        {
            keepEl.SetStyleOverride("opacity", CardStackMath.KeepStamp(x).ToString("0.###", CultureInfo.InvariantCulture));
            keepEl.SetStyleOverride("visibility", vis);
        }

        if (slot.PassStampRef.Current is { } passEl)
        {
            passEl.SetStyleOverride("opacity", CardStackMath.PassStamp(x).ToString("0.###", CultureInfo.InvariantCulture));
            passEl.SetStyleOverride("visibility", vis);
        }

        if (slot.FocusRingRef.Current is { } ringEl)
        {
            ringEl.SetStyleOverride("opacity", _stageFocused && slot.IsInteractive ? "1" : "0");
        }
    }

    private void ApplyEmptyVisual()
    {
        if (_emptyRef.Current is { } emptyEl)
        {
            double progress = _emptyProgress.Value;
            double rest = _emptyEntering ? 1.0 - progress : 0.0;
            double ty = 8.0 * rest;
            double blur = 4.0 * rest;

            emptyEl.SetStyleOverride("opacity", progress.ToString("0.###", CultureInfo.InvariantCulture));
            emptyEl.SetStyleOverride("transform", ty > 0.02
                ? FormattableString.Invariant($"translateY({ty:0.##}px)")
                : "none");
            emptyEl.SetStyleOverride("filter", blur >= 0.05
                ? FormattableString.Invariant($"blur({blur:0.##}px)")
                : "none");
            emptyEl.SetStyleOverride("pointer-events", _position >= (Items?.Count ?? 0) ? "auto" : "none");
        }

        if (_emptyFocusRingRef.Current is { } emptyRingEl)
        {
            bool reviewed = _position >= (Items?.Count ?? 0) && _flying.Count == 0;
            emptyRingEl.SetStyleOverride("opacity", _stageFocused && reviewed ? "1" : "0");
        }
    }

    #endregion

    #region Keyboard, Focus & Responsive

    private void OnStageKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented)
        {
            return;
        }
        // Only handle keys when the stage itself (not an inner button) has focus
        if (e.Target is { } target && !ReferenceEquals(target, _stageRef.Current) && target.Tag == "button")
        {
            return;
        }

        bool command = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if ((e.Key == "ArrowLeft" || e.Key == "ArrowRight") && !command)
        {
            e.PreventDefault();
            Decide(e.Key == "ArrowRight" ? CardDecision.Right : CardDecision.Left);
        }
        else if (e.Key == "Backspace"
                 || (command && (e.Key is "z" or "Z"))
                 || (!command && e.Modifiers == KeyModifiers.None && (e.Key is "z" or "Z")))
        {
            if (_history.Count > 0)
            {
                e.PreventDefault();
                Undo();
            }
        }
    }

    private void UpdateStageFocusVisible()
    {
        bool focusVisible = _stageRef.Current is { } el && (el.States & PseudoStates.FocusVisible) != 0;
        SetStageFocus(focusVisible);
    }

    private void SetStageFocus(bool focused)
    {
        if (_stageFocused == focused)
        {
            return;
        }
        _stageFocused = focused;
        if (_slots.TryGetValue(_position, out var top))
        {
            ApplyCardVisual(top);
        }
        ApplyEmptyVisual();
    }

    private void MeasureResponsiveBreakpoints()
    {
        if (_rootRef.Current is not { IsAttached: true } rootEl)
        {
            return;
        }
        var rect = rootEl.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = rootEl.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            return;
        }

        bool compact = rect.Width < CardStackMath.CompactBreakpoint;
        bool narrow = rect.Width < CardStackMath.NarrowBreakpoint;
        if (_isCompact.Peek() != compact)
        {
            _isCompact.Value = compact;
        }
        if (_isNarrow.Peek() != narrow)
        {
            _isNarrow.Value = narrow;
        }
    }

    #endregion

    #region Helpers

    private void BumpRevision()
    {
        _deckRevision.Value = _deckRevision.Peek() + 1;
    }

    private double NowSeconds()
        => Root?.Clock is { } clock ? clock.Now.TotalSeconds : 0.0;

    private double PointerTimeSeconds(PointerEvent e, double fallbackNowSec)
    {
        double ts = e.Timestamp.TotalSeconds;
        if (ts > 0.0 && ts >= _dragLastMoveSec - 1e-6)
        {
            return ts;
        }
        return fallbackNowSec;
    }

    private static ArcMotionLevel EffectiveMotionLevel()
        => ArcThemeManager.Peek().MotionLevel;

    private static double CardWidthOf(CardMotionSlot card)
    {
        if (card.CardRef.Current is { } el)
        {
            var r = el.BoundingRect;
            if (!r.IsFinite || r.Width <= 0f) r = el.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 1f) return r.Width;
        }
        return CardStackMath.StageMaxWidth;
    }

    private static string FormatSlotTransform(double depth)
    {
        double peekY = depth * CardStackMath.Peek;
        double scale = 1.0 - depth * CardStackMath.Shrink;
        return FormattableString.Invariant($"translateY({peekY:0.##}px) scale({scale:0.####})");
    }

    private static string FormatCardTransform(double x, double y, double rotateDeg)
        => FormattableString.Invariant($"translate({x:0.##}px, {y:0.##}px) rotate({rotateDeg:0.###}deg)");

    private static string BuildEmptyStyle(double cardHeight, double opacity, double ty, double blur, string pointerEvents)
    {
        string tf = ty > 0.02 ? FormattableString.Invariant($"translateY({ty:0.##}px)") : "none";
        string flt = blur >= 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : "none";
        return FormattableString.Invariant(
            $"height: {cardHeight:0.##}px; opacity: {opacity:0.###}; transform: {tf}; filter: {flt}; pointer-events: {pointerEvents};");
    }

    #endregion
}
