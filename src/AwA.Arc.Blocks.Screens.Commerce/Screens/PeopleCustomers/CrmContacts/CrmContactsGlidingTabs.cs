using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

internal sealed record CrmTabItem(string Value, string Label, int? Count = null);

/// <summary>
/// Shared-underline tab bar for <see cref="CrmContacts"/> saved views and record sections.
/// Glides on <see cref="ArcMotionPresets.Morph"/> for pointer interactions and lands instantly
/// on keyboard navigation or Reduced/Off motion — with zero DOM rebuilds and zero AW1005.
/// </summary>
internal sealed partial class CrmGlidingTabs : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _listRef = new();
    private readonly Ref<Element> _indicatorRef = new();
    private readonly Dictionary<string, Ref<Element>> _itemRefs = new(StringComparer.Ordinal);

    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private bool _hasPosition;
    private double _curLeft;
    private double _velLeft;
    private double _targetLeft;
    private double _curWidth;
    private double _velWidth;
    private double _targetWidth;
    private string? _lastActiveValue;

    public IReadOnlyList<CrmTabItem> Items { get; set; } = [];
    public string ActiveValue { get; set; } = "";
    public Action<string>? OnSelect { get; set; }
    public Func<ArcMotionLevel>? GetMotionLevel { get; set; }
    public string SlotPrefix { get; set; } = "arc-crm-tab";
    public string AriaLabel { get; set; } = "Tabs";
    public string? Class { get; set; }

    internal bool IsAnimating => _frameSchedule is not null;

    protected override void OnUnmount()
    {
        StopLoop();
        _itemRefs.Clear();
    }

    private Ref<Element> GetItemRef(string value)
    {
        if (!_itemRefs.TryGetValue(value, out var itemRef))
        {
            itemRef = new Ref<Element>();
            _itemRefs[value] = itemRef;
        }
        return itemRef;
    }

    protected override Node Build()
    {
        var items = Items;
        string active = ActiveValue;
        var children = new NodeList(items.Count + 1);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int idx = i;
            bool isActive = string.Equals(item.Value, active, StringComparison.Ordinal);

            var btnChildren = new NodeList
            {
                new Span { Class = "whitespace-nowrap", Children = [new UIText(item.Label)] },
            };
            if (item.Count is { } count)
            {
                btnChildren.Add(new Span
                {
                    Class = isActive
                        ? "rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] font-semibold text-foreground tabular-nums"
                        : "rounded-pill bg-surface-muted/70 px-1.5 py-0.5 text-[10px] font-medium text-muted tabular-nums",
                    Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))],
                });
            }

            var btn = new UIButton
            {
                Key = item.Value,
                Ref = GetItemRef(item.Value),
                Role = Role.Tab,
                TabIndex = isActive ? 0 : -1,
                Class = BlockParts.Cn(
                    "relative z-10 inline-flex h-9 shrink-0 items-center gap-1.5 px-2.5 text-xs font-medium outline-none cursor-pointer transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[6px]",
                    isActive ? "text-foreground" : "text-secondary hover:text-foreground"),
                OnPointerDown = _ => BlockFocusModality.MarkPointer(),
                OnClick = _ =>
                {
                    BlockFocusModality.MarkPointer();
                    if (!string.Equals(ActiveValue, item.Value, StringComparison.Ordinal))
                    {
                        OnSelect?.Invoke(item.Value);
                    }
                },
                OnKeyDown = e => HandleTabKeyDown(e, idx),
                Children = btnChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = SlotPrefix + "-trigger";
            btn.Attributes["data-tab-value"] = item.Value;
            btn.Attributes["data-state"] = isActive ? "active" : "inactive";
            btn.Attributes["aria-selected"] = isActive ? "true" : "false";
            children.Add(btn);
        }

        var indicator = new Span
        {
            Key = "__crm-glide-indicator",
            Ref = _indicatorRef,
            Class = "pointer-events-none absolute bottom-0 left-0 z-0 h-[2px] rounded-pill bg-foreground",
            Style = _hasPosition
                ? FormatIndicatorStyle(_curLeft, _curWidth, visible: true)
                : "opacity: 0; width: 0px; transform: translateX(0px);",
        };
        indicator.Attributes["aria-hidden"] = "true";
        indicator.Attributes["data-slot"] = SlotPrefix + "-indicator";
        children.Add(indicator);

        UseEffect(() =>
        {
            void SyncIndicator()
            {
                if (!IsMounted) return;
                if (_listRef.Current is not { IsAttached: true } listEl) return;
                if (!_itemRefs.TryGetValue(active, out var activeRef) || activeRef.Current is not { IsAttached: true } itemEl)
                {
                    return;
                }

                var listRect = listEl.BoundingRect;
                var itemRect = itemEl.BoundingRect;
                if (!listRect.IsFinite || !itemRect.IsFinite || itemRect.Width <= 0f) return;

                double targetLeft = Math.Max(0.0, itemRect.Left - listRect.Left);
                double targetWidth = itemRect.Width;

                bool changedTab = _lastActiveValue is not null && !string.Equals(_lastActiveValue, active, StringComparison.Ordinal);
                _lastActiveValue = active;

                var motion = GetMotionLevel?.Invoke() ?? ArcThemeManager.Peek().MotionLevel;
                bool shouldGlide = _hasPosition
                    && changedTab
                    && motion == ArcMotionLevel.Full
                    && BlockFocusModality.Current == BlockFocusModalityKind.Pointer;

                _targetLeft = targetLeft;
                _targetWidth = targetWidth;

                if (!shouldGlide)
                {
                    StopLoop();
                    _curLeft = targetLeft;
                    _curWidth = targetWidth;
                    _velLeft = 0.0;
                    _velWidth = 0.0;
                    _hasPosition = true;
                    ApplyIndicatorOverrides();
                }
                else
                {
                    EnsureLoop();
                }
            }

            if (Root is { } root)
            {
                Action<UIRoot> onLayout = _ => SyncIndicator();
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(SyncIndicator);
                SyncIndicator();
                return () => root.LayoutCompleted -= onLayout;
            }

            SyncIndicator();
            return null;
        }, active, items.Count);

        var list = new Div
        {
            Ref = _listRef,
            Role = Role.TabList,
            AriaLabel = AriaLabel,
            Class = BlockParts.Cn("relative inline-flex items-center gap-0.5 border-b border-border-subtle", Class),
            Children = children,
        };
        list.Attributes["data-slot"] = SlotPrefix + "-list";
        list.Attributes["aria-orientation"] = "horizontal";
        return list;
    }

    private void HandleTabKeyDown(KeyEvent e, int currentIndex)
    {
        var items = Items;
        if (items.Count == 0) return;

        int nextIndex = -1;
        if (e.Key == "ArrowRight")
        {
            nextIndex = (currentIndex + 1) % items.Count;
        }
        else if (e.Key == "ArrowLeft")
        {
            nextIndex = (currentIndex - 1 + items.Count) % items.Count;
        }
        else if (e.Key == "Home")
        {
            nextIndex = 0;
        }
        else if (e.Key == "End")
        {
            nextIndex = items.Count - 1;
        }

        if (nextIndex < 0) return;

        e.PreventDefault();
        e.StopPropagation();
        BlockFocusModality.MarkKeyboard();
        string nextVal = items[nextIndex].Value;
        OnSelect?.Invoke(nextVal);
        if (_itemRefs.TryGetValue(nextVal, out var targetRef))
        {
            targetRef.Current?.Focus();
        }
    }

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || Root?.Clock is not { } clock) return;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _frameSchedule = clock.Schedule(s_frameStep, OnTick);
    }

    private void StopLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _frameSchedule = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasLastTickTime = false;
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.05) dt = 0.016;

        var morph = ArcMotionPresets.Morph;
        bool movingLeft = StepSpring(ref _curLeft, ref _velLeft, _targetLeft, dt, morph);
        bool movingWidth = StepSpring(ref _curWidth, ref _velWidth, _targetWidth, dt, morph);

        ApplyIndicatorOverrides();

        if (movingLeft || movingWidth)
        {
            _frameSchedule = clock.Schedule(s_frameStep, OnTick);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void ApplyIndicatorOverrides()
    {
        if (_indicatorRef.Current is not { IsAttached: true } el) return;
        el.SetStyleOverrides([
            new("transform", string.Concat("translateX(", _curLeft.ToString("0.##", CultureInfo.InvariantCulture), "px) translateY(0px)")),
            new("width", string.Concat(_curWidth.ToString("0.##", CultureInfo.InvariantCulture), "px")),
            new("opacity", "1"),
        ]);
    }

    private static string FormatIndicatorStyle(double left, double width, bool visible)
        => string.Concat(
            "opacity: ", visible ? "1" : "0",
            "; width: ", width.ToString("0.##", CultureInfo.InvariantCulture),
            "px; transform: translateX(", left.ToString("0.##", CultureInfo.InvariantCulture), "px) translateY(0px);");

    private static bool StepSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec)
    {
        double disp = value - target;
        if (Math.Abs(disp) <= 0.25 && Math.Abs(velocity) <= 0.5)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        double acc = (-spec.Stiffness * disp - spec.Damping * velocity) / spec.Mass;
        velocity += acc * dt;
        value += velocity * dt;
        if (Math.Abs(value - target) <= 0.25 && Math.Abs(velocity) <= 0.5)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }
}
