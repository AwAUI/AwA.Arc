using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Swipe decision direction for <see cref="CardStack"/>.</summary>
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
/// Interactive layered swipeable card stack with pointer drag-to-decide, Pass/Keep stamp overlays,
/// keyboard shortcuts (ArrowLeft / ArrowRight / Ctrl+Z), Undo history, and Reset.
/// </summary>
public sealed partial class CardStack : Component
{
    private const double CommitThresholdPx = 72.0;

    private readonly State<int> _currentIndex = new(0);
    private readonly State<List<(CardStackItem Item, CardDecision Decision)>> _history = new(() => new List<(CardStackItem, CardDecision)>());
    private readonly State<double> _dragX = new(0.0);
    private readonly State<double> _dragY = new(0.0);
    private readonly State<bool> _dragging = new(false);
    private long _dragPointerId = -1;
    private double _dragStartX;
    private double _dragStartY;

    /// <summary>Ordered deck of cards to review.</summary>
    public IReadOnlyList<CardStackItem> Items { get; set; } = Array.Empty<CardStackItem>();

    /// <summary>Label for the left/pass action (default "Pass").</summary>
    public string LeftLabel { get; set; } = "Pass";

    /// <summary>Label for the right/keep action (default "Keep").</summary>
    public string RightLabel { get; set; } = "Keep";

    /// <summary>Accessible deck label.</summary>
    public string Label { get; set; } = "Card stack";

    /// <summary>Shows Pass, Undo, and Keep buttons beneath the stack (default true).</summary>
    public bool ShowControls { get; set; } = true;

    /// <summary>Empty state title shown after every card is decided.</summary>
    public string EmptyTitle { get; set; } = "All caught up";

    /// <summary>Invoked when a card is decided left or right.</summary>
    public Action<CardStackItem, CardDecision>? OnDecided { get; set; }

    /// <summary>Invoked when the last decision is undone.</summary>
    public Action<CardStackItem, CardDecision>? OnDecisionUndone { get; set; }

    /// <summary>Invoked when the stack is reset back to the first card.</summary>
    public Action? OnReset { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount() => _dragPointerId = -1;

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<CardStackItem>();
        int idx = Math.Clamp(_currentIndex.Value, 0, items.Count);
        var history = _history.Value;
        bool hasCards = idx < items.Count;
        bool dragging = _dragging.Value;
        double dx = dragging ? _dragX.Value : 0.0;
        double dy = dragging ? _dragY.Value : 0.0;

        var stageChildren = new NodeList(4);
        if (!hasCards)
        {
            var resetBtn = new UIButton("Start over")
            {
                Class = "mt-3 inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3.5 text-xs font-medium text-foreground hover:bg-surface-muted arc-press-97 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => Reset(),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.RotateCcw, "size-3.5 pointer-events-none"),
                    new UIText("Start over"),
                ],
            };
            resetBtn.Attributes["type"] = "button";
            resetBtn.Attributes["data-slot"] = "arc-card-stack-reset";

            var emptyCard = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center rounded-surface border border-dashed border-border bg-surface-muted/40 p-6 text-center",
                Children =
                [
                    ArcParts.Glyph(ArcIcons.CircleCheck, "size-7 text-success mb-2 pointer-events-none"),
                    new UIText(EmptyTitle) { Class = "text-sm font-semibold text-foreground" },
                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0} card(s) reviewed", history.Count)) { Class = "mt-0.5 text-xs text-secondary" },
                    resetBtn,
                ],
            };
            emptyCard.Attributes["data-slot"] = "arc-card-stack-empty";
            stageChildren.Add(emptyCard);
        }
        else
        {
            int visibleLayers = Math.Min(3, items.Count - idx);
            // Render back-to-front so front card sits on top
            for (int depth = visibleLayers - 1; depth >= 0; depth--)
            {
                var card = items[idx + depth];
                bool isTop = depth == 0;
                double scale = 1.0 - depth * 0.045;
                double offsetY = depth * 10.0;
                double rotateDeg = isTop ? Math.Clamp(dx * 0.05, -14.0, 14.0) : 0.0;
                double tx = isTop ? dx : 0.0;
                double ty = isTop ? dy : offsetY;
                int zIndex = 10 - depth;

                var cardBody = new NodeList(4);
                if (!string.IsNullOrEmpty(card.Badge))
                {
                    cardBody.Add(new Span(card.Badge)
                    {
                        Class = "inline-flex w-fit items-center rounded-pill bg-accent-subtle px-2.5 py-0.5 text-[11px] font-medium text-accent",
                    });
                }
                cardBody.Add(new UIText(card.Title) { Class = "text-base font-semibold text-foreground" });
                if (!string.IsNullOrEmpty(card.Subtitle))
                {
                    cardBody.Add(new UIText(card.Subtitle) { Class = "text-xs leading-relaxed text-secondary" });
                }
                if (card.Content is not null)
                {
                    cardBody.Add(new Div { Class = "mt-2 min-h-0 flex-1", Children = [card.Content] });
                }

                // Stamp overlays during drag
                if (isTop && Math.Abs(dx) > 16.0)
                {
                    bool keep = dx > 0;
                    double opacity = Math.Clamp((Math.Abs(dx) - 16.0) / 64.0, 0.0, 1.0);
                    var stamp = new Div
                    {
                        Class = ArcParts.Cn(
                            "pointer-events-none absolute top-4 rounded-control border-2 px-2.5 py-0.5 text-xs font-bold uppercase tracking-wider",
                            keep ? "left-4 border-success text-success" : "right-4 border-danger text-danger"),
                        Style = FormattableString.Invariant($"opacity: {opacity:0.##};"),
                        Children = [new UIText(keep ? RightLabel : LeftLabel)],
                    };
                    stamp.Attributes["data-slot"] = "arc-card-stack-stamp";
                    cardBody.Add(stamp);
                }

                var cardDiv = new Div
                {
                    Key = card.Id,
                    Class = ArcParts.Cn(
                        "absolute inset-0 flex flex-col gap-1.5 rounded-surface border border-border bg-surface-raised p-5 select-none",
                        isTop ? (dragging ? "shadow-floating cursor-grabbing" : "shadow-floating cursor-grab transition-transform duration-200") : "pointer-events-none shadow-resting opacity-90 transition-transform duration-200"),
                    Style = FormattableString.Invariant(
                        $"transform: translate({tx:0.##}px, {ty:0.##}px) rotate({rotateDeg:0.##}deg) scale({scale:0.###}); z-index: {zIndex};"),
                    OnPointerDown = isTop ? BeginDrag : null,
                    OnPointerMove = isTop ? MoveDrag : null,
                    OnPointerUp = isTop ? e => EndDrag(e, items) : null,
                    OnPointerCancel = isTop ? CancelDrag : null,
                    Children = cardBody,
                };
                cardDiv.Attributes["data-slot"] = "arc-card-stack-card";
                cardDiv.Attributes["data-card-id"] = card.Id;
                cardDiv.Attributes["data-depth"] = depth.ToString(CultureInfo.InvariantCulture);
                stageChildren.Add(cardDiv);
            }
        }

        var stage = new Div
        {
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = Label,
            Class = "relative h-[220px] w-full outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-surface",
            OnKeyDown = e =>
            {
                if (e.Key == "ArrowLeft" && hasCards)
                {
                    e.PreventDefault();
                    Decide(items, CardDecision.Left);
                }
                else if (e.Key == "ArrowRight" && hasCards)
                {
                    e.PreventDefault();
                    Decide(items, CardDecision.Right);
                }
                else if ((e.Key is "z" or "Z") && history.Count > 0)
                {
                    e.PreventDefault();
                    Undo();
                }
            },
            Children = stageChildren,
        };
        stage.Attributes["data-slot"] = "arc-card-stack-stage";

        var rootChildren = new NodeList(2) { stage };

        if (ShowControls)
        {
            var leftBtn = new UIButton
            {
                Disabled = !hasCards,
                Class = "inline-flex h-9 items-center gap-1.5 rounded-pill border border-border bg-surface px-4 text-xs font-medium text-danger hover:bg-danger-subtle arc-press-96 transition-colors cursor-pointer disabled:opacity-40 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => Decide(items, CardDecision.Left),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none"),
                    new UIText(LeftLabel),
                ],
            };
            leftBtn.Attributes["type"] = "button";
            leftBtn.Attributes["data-slot"] = "arc-card-stack-left";

            var undoBtn = ArcParts.IconButton(
                ArcIcons.Undo2,
                "Undo last decision",
                _ => Undo(),
                "size-9 rounded-pill border border-border bg-surface",
                disabled: history.Count == 0);
            undoBtn.Attributes["data-slot"] = "arc-card-stack-undo";

            var rightBtn = new UIButton
            {
                Disabled = !hasCards,
                Class = "inline-flex h-9 items-center gap-1.5 rounded-pill bg-accent px-4 text-xs font-medium text-accent-foreground hover:bg-accent-strong arc-press-96 transition-colors cursor-pointer disabled:opacity-40 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => Decide(items, CardDecision.Right),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Check, "size-3.5 pointer-events-none"),
                    new UIText(RightLabel),
                ],
            };
            rightBtn.Attributes["type"] = "button";
            rightBtn.Attributes["data-slot"] = "arc-card-stack-right";

            var counter = new UIText(string.Format(CultureInfo.InvariantCulture, "{0} / {1}", Math.Min(idx + 1, items.Count), items.Count))
            {
                Class = "text-xs font-medium tabular-nums text-muted",
            };

            rootChildren.Add(new Div
            {
                Class = "mt-4 flex items-center justify-between gap-3",
                Children =
                [
                    counter,
                    new Div { Class = "flex items-center gap-2", Children = [leftBtn, undoBtn, rightBtn] },
                ],
            });
        }

        var root = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-card-stack",
            "flex w-full max-w-[380px] flex-col",
            Class,
            Rest);
        root.Attributes["data-index"] = idx.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-remaining"] = Math.Max(0, items.Count - idx).ToString(CultureInfo.InvariantCulture);
        return root;
    }

    private void Decide(IReadOnlyList<CardStackItem> items, CardDecision decision)
    {
        int idx = _currentIndex.Peek();
        if (idx >= items.Count) return;
        var card = items[idx];
        var nextHist = new List<(CardStackItem, CardDecision)>(_history.Peek()) { (card, decision) };
        _history.Value = nextHist;
        _currentIndex.Value = idx + 1;
        OnDecided?.Invoke(card, decision);
    }

    private void Undo()
    {
        var hist = _history.Peek();
        if (hist.Count == 0) return;
        var last = hist[hist.Count - 1];
        var nextHist = new List<(CardStackItem, CardDecision)>(hist.Count - 1);
        for (int i = 0; i < hist.Count - 1; i++) nextHist.Add(hist[i]);
        _history.Value = nextHist;
        _currentIndex.Value = Math.Max(0, _currentIndex.Peek() - 1);
        OnDecisionUndone?.Invoke(last.Item, last.Decision);
    }

    private void Reset()
    {
        _history.Value = new List<(CardStackItem, CardDecision)>();
        _currentIndex.Value = 0;
        OnReset?.Invoke();
    }

    private void BeginDrag(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left && e.PointerType == PointerType.Mouse) return;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _dragPointerId = e.PointerId;
        _dragStartX = e.Position.X;
        _dragStartY = e.Position.Y;
        _dragX.Value = 0;
        _dragY.Value = 0;
        _dragging.Value = true;
    }

    private void MoveDrag(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId) return;
        _dragX.Value = e.Position.X - _dragStartX;
        _dragY.Value = (e.Position.Y - _dragStartY) * 0.35;
    }

    private void EndDrag(PointerEvent e, IReadOnlyList<CardStackItem> items)
    {
        if (_dragPointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        double dx = _dragX.Peek();
        _dragPointerId = -1;
        _dragging.Value = false;
        _dragX.Value = 0;
        _dragY.Value = 0;

        if (dx >= CommitThresholdPx) Decide(items, CardDecision.Right);
        else if (dx <= -CommitThresholdPx) Decide(items, CardDecision.Left);
    }

    private void CancelDrag(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _dragPointerId = -1;
        _dragging.Value = false;
        _dragX.Value = 0;
        _dragY.Value = 0;
    }
}
