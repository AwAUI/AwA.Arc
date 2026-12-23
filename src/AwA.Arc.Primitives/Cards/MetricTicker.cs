using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Single live metric entry shown inside <see cref="MetricTicker"/>.</summary>
public sealed record MetricTickerItem(
    string Id,
    string Label,
    string Value,
    double Change = 0.0,
    string? ChangeText = null);

/// <summary>
/// Horizontal KPI / telemetry ticker strip displaying live values and colored trend deltas,
/// with optional UIClock-driven auto-rotation, smooth zero-rebuild FLIP transitions, and hover pause.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Timer handle and LayoutFlipAnimator are disposed in Component.OnUnmount.")]
public sealed partial class MetricTicker : Component
{
    private State<int> _offset => field ??= new(0);
    private State<bool> _paused => field ??= new(false);
    private LayoutFlipAnimator _flip => field ??= new();
    private Ref<Element> _stripRef => field ??= new();
    private IDisposable? _timer;
    private int _lastStartOffset;
    private bool _hasLastOffset;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _flip.IsAnimating;

    /// <summary>Metric items displayed across the ticker strip.</summary>
    public IReadOnlyList<MetricTickerItem> Items { get; set; } = Array.Empty<MetricTickerItem>();

    /// <summary>Rotates the ticker automatically via <see cref="UIClock"/> when true.</summary>
    public bool AutoRotate { get; set; }

    /// <summary>Rotation interval in milliseconds when <see cref="AutoRotate"/> is enabled (default 3000).</summary>
    public int IntervalMs { get; set; } = 3000;

    /// <summary>Pauses rotation while the pointer hovers the strip (default true).</summary>
    public bool PauseOnHover { get; set; } = true;

    /// <summary>Invoked when a metric cell is clicked.</summary>
    public Action<MetricTickerItem>? OnItemClick { get; set; }

    /// <summary>Additional Tailwind classes merged onto the ticker container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
        _flip.Dispose();
    }

    protected override Node Build()
    {
        _buildCount++;
        var items = Items ?? Array.Empty<MetricTickerItem>();
        int count = items.Count;
        bool paused = _paused.Value;
        var motion = ArcThemeManager.MotionLevel;
        int interval = Math.Max(300, IntervalMs);

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;
            if (!AutoRotate || paused || count <= 1 || motion == ArcMotionLevel.Off || Root?.Clock is not { } clock)
            {
                return null;
            }
            ScheduleRotate(clock, interval, count);
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, AutoRotate, paused, count, interval, motion);

        int startOffset = count > 0 ? ((_offset.Value % count) + count) % count : 0;
        var cells = new NodeList(count);

        _flip.BeginBuild();
        for (int i = 0; i < count; i++)
        {
            var item = items[(startOffset + i) % count];
            var captured = item;
            string itemKey = !string.IsNullOrEmpty(item.Id) ? item.Id : "mt-" + i.ToString(CultureInfo.InvariantCulture);
            _flip.RegisterItem(itemKey);

            bool isPos = item.Change > 0;
            bool isNeg = item.Change < 0;

            string deltaLabel = item.ChangeText ?? (item.Change == 0
                ? "0.0%"
                : (isPos ? "+" : "") + item.Change.ToString("0.##", CultureInfo.InvariantCulture) + "%");

            string deltaClass = isPos
                ? "bg-success-subtle text-success"
                : isNeg
                    ? "bg-danger-subtle text-danger"
                    : "bg-surface-muted text-secondary";

            var deltaChildren = new NodeList(2);
            if (isPos || isNeg)
            {
                deltaChildren.Add(ArcParts.Glyph(isPos ? ArcIcons.TrendingUp : ArcIcons.TrendingDown, "size-3 shrink-0 pointer-events-none"));
            }
            deltaChildren.Add(new UIText(deltaLabel) { Class = "tabular-nums" });

            var cell = new UIButton
            {
                Key = itemKey,
                Ref = _flip.GetItemRef(itemKey),
                Class = "inline-flex shrink-0 items-center gap-2.5 rounded-control px-3 py-1.5 text-left hover:bg-surface-muted/70 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => OnItemClick?.Invoke(captured),
                Children =
                [
                    new UIText(item.Label) { Class = "text-xs font-medium text-secondary" },
                    new UIText(item.Value) { Class = "text-sm font-semibold tabular-nums text-foreground" },
                    new Div
                    {
                        Class = ArcParts.Cn("inline-flex items-center gap-1 rounded-pill px-2 py-0.5 text-[11px] font-medium", deltaClass),
                        Children = deltaChildren,
                    },
                ],
            };
            cell.Attributes["type"] = "button";
            cell.Attributes["data-slot"] = "arc-metric-ticker-cell";
            cell.Attributes["data-item-id"] = item.Id;
            cells.Add(cell);
        }

        bool rotated = _hasLastOffset && startOffset != _lastStartOffset;
        _lastStartOffset = startOffset;
        _hasLastOffset = true;
        _flip.EndBuild(Root, _stripRef.Current, motion, rotated, fadeEnteringItems: false);

        var strip = new Div
        {
            Ref = _stripRef,
            Role = Role.Region,
            AriaLabel = "Metric ticker",
            OnPointerEnter = _ =>
            {
                if (PauseOnHover) _paused.Value = true;
            },
            OnPointerLeave = _ =>
            {
                if (PauseOnHover) _paused.Value = false;
            },
            Children = cells,
        };
        strip.Attributes["data-offset"] = startOffset.ToString(CultureInfo.InvariantCulture);
        strip.Attributes["data-paused"] = paused ? "true" : "false";

        return ArcParts.Style(
            strip,
            "arc-metric-ticker",
            "flex w-full items-center gap-1 overflow-x-auto rounded-panel border border-border bg-surface px-2 py-1.5 shadow-resting divide-x divide-border-subtle",
            Class,
            Rest);
    }

    private void ScheduleRotate(UIClock clock, int intervalMs, int count)
    {
        _timer?.Dispose();
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(intervalMs), () =>
        {
            _timer = null;
            if (!IsMounted || !AutoRotate || _paused.Peek() || count <= 1) return;
            _offset.Update(v => (v + 1) % count);
            if (Root?.Clock is { } nextClock)
            {
                ScheduleRotate(nextClock, intervalMs, count);
            }
        });
    }
}
