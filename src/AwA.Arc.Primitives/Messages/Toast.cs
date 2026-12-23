using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Visual tone of a toast notification.</summary>
public enum ToastTone
{
    Default,
    Success,
    Warning,
    Danger,
    Info,
    Loading,
}

/// <summary>Viewport anchor position for <see cref="ToastStack"/>.</summary>
public enum ToastPosition
{
    TopRight,
    BottomRight,
    TopCenter,
    BottomCenter,
}

/// <summary>Configuration options passed to <see cref="ToastStore.Show(ToastOptions)"/>.</summary>
public sealed class ToastOptions
{
    /// <summary>Optional explicit identifier; generated automatically when omitted.</summary>
    public string? Id { get; set; }

    /// <summary>Primary toast heading.</summary>
    public string? Title { get; set; }

    /// <summary>Optional supporting description.</summary>
    public string? Description { get; set; }

    /// <summary>Visual tone of the toast.</summary>
    public ToastTone Tone { get; set; } = ToastTone.Default;

    /// <summary>Optional inline action button label.</summary>
    public string? ActionLabel { get; set; }

    /// <summary>Callback invoked when the inline action button is clicked.</summary>
    public Action? OnAction { get; set; }

    /// <summary>Auto-dismiss timeout in milliseconds. Values &lt;= 0 disable auto-dismiss.</summary>
    public int DurationMs { get; set; } = 5000;

    /// <summary>Whether a close button is rendered on the toast.</summary>
    public bool Dismissible { get; set; } = true;
}

/// <summary>Immutable toast item stored inside a <see cref="ToastStore"/>.</summary>
public sealed record ToastEntry(
    string Id,
    string? Title,
    string? Description,
    ToastTone Tone,
    string? ActionLabel,
    Action? OnAction,
    int DurationMs,
    bool Dismissible,
    DateTimeOffset CreatedAt);

/// <summary>Reactive store managing active toast notifications.</summary>
public sealed class ToastStore
{
    private readonly State<ToastEntry[]> _entries = new(Array.Empty<ToastEntry>());

    /// <summary>Reactive list of active toasts. Reading inside <c>Build()</c> subscribes to updates.</summary>
    public ToastEntry[] Entries => _entries.Value;

    /// <summary>Returns the current toasts without registering a reactive dependency.</summary>
    public IReadOnlyList<ToastEntry> Peek() => _entries.Peek();

    /// <summary>Enqueues a toast (or replaces an existing toast with the same <see cref="ToastOptions.Id"/>) and returns its id.</summary>
    public string Show(ToastOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var id = string.IsNullOrWhiteSpace(options.Id) ? ArcParts.NextId("toast") : options.Id;
        var entry = new ToastEntry(
            id,
            options.Title,
            options.Description,
            options.Tone,
            options.ActionLabel,
            options.OnAction,
            options.DurationMs,
            options.Dismissible,
            DateTimeOffset.UtcNow);

        _entries.Update(current =>
        {
            int existingIndex = -1;
            for (int i = 0; i < current.Length; i++)
            {
                if (string.Equals(current[i].Id, id, StringComparison.Ordinal))
                {
                    existingIndex = i;
                    break;
                }
            }

            if (existingIndex >= 0)
            {
                var updated = new ToastEntry[current.Length];
                Array.Copy(current, updated, current.Length);
                updated[existingIndex] = entry;
                return updated;
            }

            var next = new ToastEntry[current.Length + 1];
            Array.Copy(current, next, current.Length);
            next[current.Length] = entry;
            return next;
        });

        return id;
    }

    /// <summary>Convenience helper to show a toast from basic fields.</summary>
    public string Show(string title, string? description = null, ToastTone tone = ToastTone.Default, int durationMs = 5000)
        => Show(new ToastOptions
        {
            Title = title,
            Description = description,
            Tone = tone,
            DurationMs = durationMs,
        });

    /// <summary>Removes the toast with the specified <paramref name="id"/>.</summary>
    public void Dismiss(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        _entries.Update(current =>
        {
            int idx = -1;
            for (int i = 0; i < current.Length; i++)
            {
                if (string.Equals(current[i].Id, id, StringComparison.Ordinal))
                {
                    idx = i;
                    break;
                }
            }
            if (idx < 0)
            {
                return current;
            }
            if (current.Length == 1)
            {
                return Array.Empty<ToastEntry>();
            }
            var next = new ToastEntry[current.Length - 1];
            if (idx > 0)
            {
                Array.Copy(current, 0, next, 0, idx);
            }
            if (idx < current.Length - 1)
            {
                Array.Copy(current, idx + 1, next, idx, current.Length - idx - 1);
            }
            return next;
        });
    }

    /// <summary>Clears all active toasts.</summary>
    public void Clear() => _entries.Value = Array.Empty<ToastEntry>();
}

/// <summary>
/// Renders Arc P28 depth-stacked floating toast cards from a <see cref="ToastStore"/>:
/// collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out
/// on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.
/// </summary>
public sealed partial class ToastStack : Component
{
    private const double CollapsedStepPx = 14.0;
    private const double CollapsedScaleStep = 0.05;
    private const double DefaultCardHeightPx = 68.0;
    private const double ExpandedGapPx = 10.0;
    private const double SwipeDismissDistancePx = 88.0;
    private const double SwipeFlickVelocityPxPerSec = 420.0;

    private static readonly Cva<ToastPosition> s_position = new(
        "fixed z-50 w-[360px] max-w-[calc(100vw-2rem)] pointer-events-none",
        new Dictionary<ToastPosition, string>
        {
            [ToastPosition.TopRight] = "top-6 right-6",
            [ToastPosition.BottomRight] = "bottom-6 right-6",
            [ToastPosition.TopCenter] = "top-6 left-1/2 -translate-x-1/2",
            [ToastPosition.BottomCenter] = "bottom-6 left-1/2 -translate-x-1/2",
        });

    private static readonly Cva<ToastTone> s_iconTone = new(
        "size-[18px] shrink-0 mt-0.5 pointer-events-none",
        new Dictionary<ToastTone, string>
        {
            [ToastTone.Default] = "text-secondary",
            [ToastTone.Info] = "text-accent",
            [ToastTone.Success] = "text-success",
            [ToastTone.Warning] = "text-warning",
            [ToastTone.Danger] = "text-danger",
            [ToastTone.Loading] = "text-secondary",
        });

    private sealed class TimerRecord
    {
        public DateTimeOffset CreatedAt;
        public double RemainingMs;
        public TimeSpan StartedAt;
        public IDisposable? Handle;
    }

    private readonly Dictionary<string, TimerRecord> _timers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _cardRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _measuredHeights = new(StringComparer.Ordinal);
    private readonly State<bool> _expanded = new(false);
    private readonly Ref<Element> _stackRef = new();
    private bool _hovered;
    private bool _focused;
    private int _buildCount;

    // Imperative zero-rebuild swipe-to-dismiss state
    private string? _swipeToastId;
    private long _swipePointerId = -1;
    private double _swipeStartX;
    private double _swipeLastX;
    private TimeSpan _swipeLastTime;
    private double _swipeVelocityX;
    private double _swipeDx;
    private double _swipeBaseY;
    private double _swipeBaseScale = 1.0;
    private bool _swipeEngaged;

    internal int BuildCount => _buildCount;

    /// <summary>Store supplying toast entries to display.</summary>
    public ToastStore? Store { get; set; }

    /// <summary>Viewport anchor position of the toast stack.</summary>
    public ToastPosition Position { get; set; } = ToastPosition.BottomRight;

    /// <summary>Maximum number of visible stacked layers when collapsed (default 3).</summary>
    public int VisibleToasts { get; set; } = 3;

    /// <summary>Additional Tailwind classes merged onto the stack container.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        var store = Store;
        var entries = store is null ? Array.Empty<ToastEntry>() : store.Entries;
        bool expanded = _expanded.Value || entries.Length <= 1;
        int maxVisible = Math.Max(1, VisibleToasts);
        bool topAnchored = Position is ToastPosition.TopRight or ToastPosition.TopCenter;

        UseEffect(() =>
        {
            ReconcileTimers(store, entries);
            PruneCardState(entries);
            if (entries.Length > 0 && Root is { } root)
            {
                root.RequestAfterLayout(() => MeasureAndSyncExpandedLayout(entries, expanded, topAnchored));
            }
            return null;
        }, store, entries, expanded, topAnchored);

        if (entries.Length == 0)
        {
            return new Fragment();
        }

        // Compute dynamic cumulative expanded offsets from measured card heights (front = entries[^1])
        int total = entries.Length;
        double[] expandedOffsets = new double[total];
        double cumulativeExpandedH = 0.0;
        for (int depth = 0; depth < total; depth++)
        {
            int idx = total - 1 - depth;
            expandedOffsets[depth] = cumulativeExpandedH;
            double h = _measuredHeights.TryGetValue(entries[idx].Id, out double mh) && mh > 16.0
                ? mh
                : DefaultCardHeightPx;
            cumulativeExpandedH += h + (depth < total - 1 ? ExpandedGapPx : 0.0);
        }

        var cards = new NodeList(total);

        // Newest toast (entries[^1]) has depth 0 (front). Older toasts stack behind it.
        for (int i = 0; i < total; i++)
        {
            var entry = entries[i];
            int depth = total - 1 - i; // 0 = front/newest
            bool isFront = depth == 0;
            bool visible = expanded || depth < maxVisible;

            cards.Add(BuildToastCard(store!, entry, depth, isFront, expanded, visible, topAnchored, expandedOffsets[depth]));
        }

        int visibleCount = expanded ? total : Math.Min(total, maxVisible);
        double frontH = _measuredHeights.TryGetValue(entries[^1].Id, out double fh) && fh > 16.0 ? fh : DefaultCardHeightPx;
        double stackMinHeight = expanded
            ? Math.Max(DefaultCardHeightPx, cumulativeExpandedH)
            : frontH + Math.Max(0, visibleCount - 1) * CollapsedStepPx;

        var container = new Div
        {
            Ref = _stackRef,
            Role = Role.Region,
            AriaLabel = "Notifications",
            Class = ArcParts.Cn(s_position.Of(Position), "pointer-events-auto", Class),
            Style = FormattableString.Invariant($"min-height: {stackMinHeight:0.##}px;"),
            OnPointerEnter = _ => SetInteraction(hovered: true, focused: _focused),
            OnPointerLeave = _ => SetInteraction(hovered: false, focused: _focused),
            OnFocusIn = _ => SetInteraction(hovered: _hovered, focused: true),
            OnFocusOut = e =>
            {
                if (_stackRef.Current?.IsInclusiveAncestorOf(e.RelatedTarget) != true)
                {
                    SetInteraction(hovered: _hovered, focused: false);
                }
            },
            Children = cards,
        };
        container.Attributes["data-slot"] = "arc-toast-stack";
        container.Attributes["data-position"] = Position.ToString().ToLowerInvariant();
        container.Attributes["data-expanded"] = expanded ? "true" : "false";
        container.Attributes["data-paused"] = (_hovered || _focused) ? "true" : "false";

        return new UIPortal
        {
            ZOrder = OverlayZOrder.Toast,
            Children = [container],
        };
    }

    protected override void OnUnmount()
    {
        DisposeAllTimers();
        _cardRefs.Clear();
        _measuredHeights.Clear();
        _swipeToastId = null;
        _swipePointerId = -1;
    }

    private Ref<Element> GetCardRef(string id)
    {
        if (!_cardRefs.TryGetValue(id, out var r))
        {
            r = new Ref<Element>();
            _cardRefs[id] = r;
        }
        return r;
    }

    private void PruneCardState(ToastEntry[] entries)
    {
        if (_cardRefs.Count == 0 && _measuredHeights.Count == 0) return;
        var active = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < entries.Length; i++) active.Add(entries[i].Id);

        List<string>? stale = null;
        foreach (var k in _cardRefs.Keys)
        {
            if (!active.Contains(k)) (stale ??= new List<string>()).Add(k);
        }
        if (stale is not null)
        {
            for (int i = 0; i < stale.Count; i++)
            {
                _cardRefs.Remove(stale[i]);
                _measuredHeights.Remove(stale[i]);
            }
        }
    }

    private void MeasureAndSyncExpandedLayout(ToastEntry[] entries, bool expanded, bool topAnchored)
    {
        if (!IsMounted || entries.Length == 0) return;
        bool anyChanged = false;
        int total = entries.Length;
        double cumulative = 0.0;
        double dir = topAnchored ? 1.0 : -1.0;

        for (int depth = 0; depth < total; depth++)
        {
            var entry = entries[total - 1 - depth];
            if (_cardRefs.TryGetValue(entry.Id, out var cardRef) && cardRef.Current is { IsAttached: true } cardEl)
            {
                double h = cardEl.BoundingRect.Height;
                if (h > 16.0)
                {
                    if (!_measuredHeights.TryGetValue(entry.Id, out double prev) || Math.Abs(prev - h) > 0.75)
                    {
                        _measuredHeights[entry.Id] = h;
                        anyChanged = true;
                    }
                }
                else
                {
                    h = _measuredHeights.TryGetValue(entry.Id, out double prev) ? prev : DefaultCardHeightPx;
                }

                if (expanded && !string.Equals(_swipeToastId, entry.Id, StringComparison.Ordinal))
                {
                    double y = cumulative * dir;
                    cardEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({y:0.##}px) scale(1)"));
                }
                cumulative += h + (depth < total - 1 ? ExpandedGapPx : 0.0);
            }
        }

        if (anyChanged && expanded && _stackRef.Current is { IsAttached: true } stackEl)
        {
            stackEl.SetStyleOverride("min-height", FormattableString.Invariant($"{Math.Max(DefaultCardHeightPx, cumulative):0.##}px"));
        }
    }

    private void BeginToastSwipe(PointerEvent e, string toastId, double baseY, double baseScale)
    {
        if (e.DefaultPrevented || e.Button != PointerButtons.Left) return;
        _swipeToastId = toastId;
        _swipePointerId = e.PointerId;
        _swipeStartX = e.Position.X;
        _swipeLastX = e.Position.X;
        _swipeLastTime = e.Timestamp;
        _swipeVelocityX = 0.0;
        _swipeDx = 0.0;
        _swipeBaseY = baseY;
        _swipeBaseScale = baseScale;
        _swipeEngaged = false;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
    }

    private void MoveToastSwipe(PointerEvent e, string toastId)
    {
        if (!string.Equals(_swipeToastId, toastId, StringComparison.Ordinal) || _swipePointerId != e.PointerId) return;
        double dx = e.Position.X - _swipeStartX;
        if (!_swipeEngaged)
        {
            if (Math.Abs(dx) < 6.0) return;
            _swipeEngaged = true;
            if (_cardRefs.TryGetValue(toastId, out var r))
            {
                r.Current?.SetStyleOverrides([new("transition", "none"), new("animation", "none")]);
            }
        }

        double dt = (e.Timestamp - _swipeLastTime).TotalSeconds;
        if (dt > 0.001)
        {
            double instV = (e.Position.X - _swipeLastX) / dt;
            _swipeVelocityX = _swipeVelocityX * 0.4 + instV * 0.6;
        }
        _swipeLastX = e.Position.X;
        _swipeLastTime = e.Timestamp;
        _swipeDx = dx;

        if (_cardRefs.TryGetValue(toastId, out var cardRef) && cardRef.Current is { IsAttached: true } cardEl)
        {
            double opacity = Math.Clamp(1.0 - Math.Abs(dx) / 220.0, 0.15, 1.0);
            cardEl.SetStyleOverrides(
            [
                new("transform", FormattableString.Invariant($"translate3d({dx:0.##}px, {_swipeBaseY:0.##}px, 0) scale({_swipeBaseScale:0.###})")),
                new("opacity", opacity.ToString("0.###", CultureInfo.InvariantCulture)),
            ]);
        }
    }

    private void EndToastSwipe(PointerEvent e, ToastStore store, string toastId, bool cancelled)
    {
        if (!string.Equals(_swipeToastId, toastId, StringComparison.Ordinal) || _swipePointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        bool engaged = _swipeEngaged;
        double dx = _swipeDx;
        double vel = _swipeVelocityX;
        _swipeToastId = null;
        _swipePointerId = -1;
        _swipeEngaged = false;
        _swipeDx = 0.0;
        _swipeVelocityX = 0.0;

        if (_cardRefs.TryGetValue(toastId, out var cardRef) && cardRef.Current is { } cardEl)
        {
            cardEl.SetStyleOverride("transition", null);
            cardEl.SetStyleOverride("animation", null);
            cardEl.SetStyleOverride("transform", null);
            cardEl.SetStyleOverride("opacity", null);
        }

        if (!cancelled && engaged && (Math.Abs(dx) >= SwipeDismissDistancePx || (Math.Abs(vel) >= SwipeFlickVelocityPxPerSec && Math.Abs(dx) >= 24.0)))
        {
            store.Dismiss(toastId);
        }
    }

    private void SetInteraction(bool hovered, bool focused)
    {
        bool wasPaused = _hovered || _focused;
        _hovered = hovered;
        _focused = focused;
        bool isPaused = _hovered || _focused;

        if (_expanded.Peek() != isPaused)
        {
            _expanded.Value = isPaused;
        }

        if (wasPaused != isPaused)
        {
            if (isPaused)
            {
                PauseAllTimers();
            }
            else
            {
                ResumeAllTimers(Store);
            }
        }
    }

    private Node BuildToastCard(
        ToastStore store,
        ToastEntry entry,
        int depth,
        bool isFront,
        bool expanded,
        bool visible,
        bool topAnchored,
        double expandedOffsetPx)
    {
        var bodyChildren = new NodeList();
        if (!string.IsNullOrEmpty(entry.Title))
        {
            bodyChildren.Add(new UIText(entry.Title) { Class = "text-sm font-medium leading-snug text-foreground" });
        }
        if (!string.IsNullOrEmpty(entry.Description))
        {
            bodyChildren.Add(new UIText(entry.Description) { Class = "text-xs leading-relaxed text-secondary" });
        }
        if (!string.IsNullOrEmpty(entry.ActionLabel))
        {
            var actionBtn = new UIButton(entry.ActionLabel)
            {
                Class = "mt-1.5 inline-flex h-7 items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:border-border-strong hover:bg-surface-muted arc-press-96 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer self-start",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = _ =>
                {
                    entry.OnAction?.Invoke();
                    store.Dismiss(entry.Id);
                },
            };
            actionBtn.Attributes["type"] = "button";
            bodyChildren.Add(actionBtn);
        }

        var cardChildren = new NodeList();
        var glyph = ToneIcon(entry.Tone);
        if (glyph is not null)
        {
            cardChildren.Add(entry.Tone == ToastTone.Loading
                ? new ArcSpinner { Icon = glyph, Class = s_iconTone.Of(entry.Tone) }
                : ArcParts.Glyph(glyph, s_iconTone.Of(entry.Tone)));
        }

        cardChildren.Add(new Div { Class = "flex min-w-0 flex-1 flex-col gap-0.5", Children = bodyChildren });

        if (entry.Dismissible)
        {
            var closeBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Dismiss notification",
                _ => store.Dismiss(entry.Id),
                "size-7 rounded-pill arc-press-96 -mr-0.5 -mt-0.5 shrink-0");
            closeBtn.OnPointerDown = e => e.StopPropagation();
            cardChildren.Add(closeBtn);
        }

        double dir = topAnchored ? 1.0 : -1.0;
        double offsetY = expanded
            ? expandedOffsetPx * dir
            : depth * CollapsedStepPx * dir;
        double scale = expanded ? 1.0 : Math.Max(0.85, 1.0 - depth * CollapsedScaleStep);
        double opacity = !visible ? 0.0 : expanded ? 1.0 : Math.Max(0.55, 1.0 - depth * 0.14);
        int zIndex = Math.Max(1, 30 - depth);

        string surfaceClass = (!expanded && !isFront)
            ? "bg-surface-muted shadow-raised"
            : "bg-surface-raised shadow-floating";

        string anchorEdge = topAnchored ? "top-0" : "bottom-0";
        string toastId = entry.Id;

        var card = new Div
        {
            Key = toastId,
            Ref = GetCardRef(toastId),
            Role = entry.Tone is ToastTone.Danger or ToastTone.Warning ? Role.Alert : Role.Status,
            Class = ArcParts.Cn(
                "arc-toast-item pointer-events-auto absolute inset-x-0 flex w-full items-start gap-3 rounded-panel border border-border py-3 pr-3 pl-4 animate-arc-toast-in touch-pan-y select-none",
                anchorEdge,
                surfaceClass,
                !visible ? "pointer-events-none" : null),
            Style = FormattableString.Invariant(
                $"transform: translateY({offsetY:0.##}px) scale({scale:0.###}); opacity: {opacity:0.###}; z-index: {zIndex};"),
            OnPointerDown = entry.Dismissible ? e => BeginToastSwipe(e, toastId, offsetY, scale) : null,
            OnPointerMove = entry.Dismissible ? e => MoveToastSwipe(e, toastId) : null,
            OnPointerUp = entry.Dismissible ? e => EndToastSwipe(e, store, toastId, cancelled: false) : null,
            OnPointerCancel = entry.Dismissible ? e => EndToastSwipe(e, store, toastId, cancelled: true) : null,
            Children = cardChildren,
        };
        card.Attributes["data-slot"] = "arc-toast";
        card.Attributes["data-tone"] = entry.Tone.ToString().ToLowerInvariant();
        card.Attributes["data-depth"] = depth.ToString(CultureInfo.InvariantCulture);
        return card;
    }

    private void ReconcileTimers(ToastStore? store, ToastEntry[] entries)
    {
        if (store is null || entries.Length == 0)
        {
            DisposeAllTimers();
            // Removing the last card can detach the viewport before pointer-leave or focus-out fires.
            SetInteraction(hovered: false, focused: false);
            return;
        }

        var activeIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < entries.Length; i++)
        {
            activeIds.Add(entries[i].Id);
        }

        List<string>? toRemove = null;
        foreach (var kv in _timers)
        {
            if (!activeIds.Contains(kv.Key))
            {
                toRemove ??= new List<string>();
                toRemove.Add(kv.Key);
            }
        }
        if (toRemove is not null)
        {
            for (int i = 0; i < toRemove.Count; i++)
            {
                var id = toRemove[i];
                _timers[id].Handle?.Dispose();
                _timers.Remove(id);
            }
        }

        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }

        bool isPaused = _hovered || _focused;
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry.DurationMs <= 0)
            {
                if (_timers.Remove(entry.Id, out var oldTimer))
                {
                    oldTimer.Handle?.Dispose();
                }
                continue;
            }

            if (_timers.TryGetValue(entry.Id, out var existing))
            {
                if (existing.CreatedAt == entry.CreatedAt)
                {
                    continue;
                }
                existing.Handle?.Dispose();
                _timers.Remove(entry.Id);
            }

            var rec = new TimerRecord
            {
                CreatedAt = entry.CreatedAt,
                RemainingMs = entry.DurationMs,
            };
            _timers[entry.Id] = rec;

            if (!isPaused)
            {
                ScheduleTimer(store, entry.Id, rec, clock);
            }
        }
    }

    private void ScheduleTimer(ToastStore store, string toastId, TimerRecord rec, UIClock clock)
    {
        rec.Handle?.Dispose();
        rec.StartedAt = clock.Now;
        rec.Handle = clock.Schedule(TimeSpan.FromMilliseconds(Math.Max(1, rec.RemainingMs)), () =>
        {
            rec.Handle = null;
            _timers.Remove(toastId);
            if (IsMounted) store.Dismiss(toastId);
        });
    }

    private void PauseAllTimers()
    {
        var clock = Root?.Clock;
        foreach (var kv in _timers)
        {
            var rec = kv.Value;
            if (rec.Handle is not null)
            {
                if (clock is not null)
                {
                    double elapsed = (clock.Now - rec.StartedAt).TotalMilliseconds;
                    rec.RemainingMs = Math.Max(0, rec.RemainingMs - elapsed);
                }
                rec.Handle.Dispose();
                rec.Handle = null;
            }
        }
    }

    private void ResumeAllTimers(ToastStore? store)
    {
        var clock = Root?.Clock;
        if (store is null || clock is null) return;

        foreach (var kv in _timers)
        {
            var rec = kv.Value;
            if (rec.Handle is null && rec.RemainingMs > 0)
            {
                ScheduleTimer(store, kv.Key, rec, clock);
            }
        }
    }

    private void DisposeAllTimers()
    {
        foreach (var kv in _timers)
        {
            kv.Value.Handle?.Dispose();
        }
        _timers.Clear();
    }

    private static SvgDocument? ToneIcon(ToastTone tone) => tone switch
    {
        ToastTone.Success => ArcIcons.CircleCheck,
        ToastTone.Warning => ArcIcons.TriangleAlert,
        ToastTone.Danger => ArcIcons.CircleAlert,
        ToastTone.Info => ArcIcons.Info,
        ToastTone.Loading => ArcIcons.LoaderCircle,
        _ => null,
    };
}

/// <summary>
/// Standalone presentational &amp; interactive Arc toast notification card usable directly in layouts,
/// inline previews, or custom notification hosts independently of <see cref="ToastStack"/>.
/// </summary>
public sealed partial class Toast : Component
{
    private static readonly Cva<ToastTone> s_iconTone = new(
        "size-[18px] shrink-0 mt-0.5 pointer-events-none",
        new Dictionary<ToastTone, string>
        {
            [ToastTone.Default] = "text-secondary",
            [ToastTone.Info] = "text-accent",
            [ToastTone.Success] = "text-success",
            [ToastTone.Warning] = "text-warning",
            [ToastTone.Danger] = "text-danger",
            [ToastTone.Loading] = "text-secondary",
        });

    private State<bool> _dismissed => field ??= new(false);

    /// <summary>Primary toast heading.</summary>
    public string? Title { get; set; }

    /// <summary>Optional supporting message.</summary>
    public string? Description { get; set; }

    /// <summary>Visual tone of the toast (default <see cref="ToastTone.Default"/>).</summary>
    public ToastTone Tone { get; set; } = ToastTone.Default;

    /// <summary>Optional custom icon overriding the tone's default icon.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Optional inline action button label.</summary>
    public string? ActionLabel { get; set; }

    /// <summary>Callback invoked when the inline action button is clicked.</summary>
    public Action? OnAction { get; set; }

    /// <summary>Shows a close button when true (default true).</summary>
    public bool Dismissible { get; set; } = true;

    /// <summary>Invoked when the user clicks the dismiss button.</summary>
    public Action? OnDismiss { get; set; }

    /// <summary>Controlled visibility override.</summary>
    public bool? Open { get; set; }

    /// <summary>Additional Tailwind classes merged onto the toast card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool visible = Open ?? !_dismissed.Value;
        if (!visible)
        {
            return new Fragment();
        }

        var bodyChildren = new NodeList(3);
        if (!string.IsNullOrEmpty(Title))
        {
            bodyChildren.Add(new UIText(Title) { Class = "text-sm font-medium leading-snug text-foreground" });
        }
        if (!string.IsNullOrEmpty(Description))
        {
            bodyChildren.Add(new UIText(Description) { Class = "text-xs leading-relaxed text-secondary" });
        }
        if (!string.IsNullOrEmpty(ActionLabel))
        {
            var actionBtn = new UIButton(ActionLabel)
            {
                Class = "mt-1.5 inline-flex h-7 items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:border-border-strong hover:bg-surface-muted arc-press-96 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer self-start",
                OnClick = _ => OnAction?.Invoke(),
            };
            actionBtn.Attributes["type"] = "button";
            actionBtn.Attributes["data-slot"] = "arc-toast-action";
            bodyChildren.Add(actionBtn);
        }

        var cardChildren = new NodeList(3);
        var glyph = Icon ?? ResolveIcon(Tone);
        if (glyph is not null)
        {
            cardChildren.Add(Tone == ToastTone.Loading
                ? new ArcSpinner { Icon = glyph, Class = s_iconTone.Of(Tone) }
                : ArcParts.Glyph(glyph, s_iconTone.Of(Tone)));
        }
        cardChildren.Add(new Div { Class = "flex min-w-0 flex-1 flex-col gap-0.5", Children = bodyChildren });

        if (Dismissible)
        {
            var closeBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Dismiss notification",
                _ =>
                {
                    if (Open is null) _dismissed.Value = true;
                    OnDismiss?.Invoke();
                },
                "size-7 rounded-pill arc-press-96 -mr-0.5 -mt-0.5 shrink-0");
            closeBtn.Attributes["data-slot"] = "arc-toast-dismiss";
            cardChildren.Add(closeBtn);
        }

        var card = new Div
        {
            Role = Tone is ToastTone.Danger or ToastTone.Warning ? Role.Alert : Role.Status,
            Children = cardChildren,
        };
        card.Attributes["data-tone"] = Tone.ToString().ToLowerInvariant();

        return ArcParts.Style(
            card,
            "arc-toast-card",
            "flex w-full max-w-[380px] items-start gap-3 rounded-panel border border-border bg-surface-raised py-3 pr-3 pl-4 shadow-floating",
            Class,
            Rest);
    }

    private static SvgDocument? ResolveIcon(ToastTone tone) => tone switch
    {
        ToastTone.Success => ArcIcons.CircleCheck,
        ToastTone.Warning => ArcIcons.TriangleAlert,
        ToastTone.Danger => ArcIcons.CircleAlert,
        ToastTone.Info => ArcIcons.Info,
        ToastTone.Loading => ArcIcons.LoaderCircle,
        _ => null,
    };
}
