using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>Visual style for <see cref="Tabs"/> triggers.</summary>
public enum TabsVariant
{
    /// <summary>Segmented pill container with elevated active trigger.</summary>
    Pill,

    /// <summary>Minimal bottom-bordered tab strip with accent underline.</summary>
    Line,
}

/// <summary>Tab container coordinating active selection across <see cref="TabsTrigger"/> and <see cref="TabsContent"/>.</summary>
public sealed partial class Tabs : Component
{
    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private string _id => field ??= ArcParts.NextId("arc-tabs");
    private List<string> _triggerOrder => field ??= new();
    private string? _previousValue;
    private int _direction = 1;
    private Scope? _scope;
    private Action<string>? _registerTrigger;

    public string? Value { get; set; }
    public string? DefaultValue { get; set; }
    public Action<string>? ValueChanged { get; set; }
    public TabsVariant Variant { get; set; } = TabsVariant.Pill;
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string activeValue = _value.Sync(
            Value is not null,
            Value ?? "",
            DefaultValue ?? "",
            ValueChanged);

        if (_previousValue is not null && !string.Equals(_previousValue, activeValue, StringComparison.Ordinal))
        {
            int prevIdx = _triggerOrder.IndexOf(_previousValue);
            int nextIdx = _triggerOrder.IndexOf(activeValue);
            if (prevIdx >= 0 && nextIdx >= 0)
            {
                _direction = nextIdx >= prevIdx ? 1 : -1;
            }
        }
        _previousValue = activeValue;

        var root = ArcParts.Style(
            new Div { Children = Children ?? new NodeList() },
            "arc-tabs",
            "flex flex-col gap-3",
            Class,
            Rest);
        root.Attributes["data-variant"] = Variant == TabsVariant.Line ? "line" : "pill";

        // Hand out the same scope while nothing in it changed: a new instance would rebuild every trigger and panel
        if (_scope is not { } scope
            || scope.Variant != Variant
            || scope.Direction != _direction
            || !string.Equals(scope.ActiveValue, activeValue, StringComparison.Ordinal))
        {
            _scope = scope = new Scope(_id, activeValue, Variant, _value, _direction, _registerTrigger ??= RegisterTriggerOrder);
        }
        return Provide(scope, root);
    }

    private void RegisterTriggerOrder(string value)
    {
        if (!_triggerOrder.Contains(value))
        {
            _triggerOrder.Add(value);
        }
    }

    internal sealed class Scope(string id, string activeValue, TabsVariant variant, ControllableState<string> state, int direction, Action<string> registerTrigger)
    {
        internal string ActiveValue { get; } = activeValue;
        internal TabsVariant Variant { get; } = variant;
        internal int Direction { get; } = direction;
        internal void Select(string value) => state.Set(value);
        internal void RegisterTrigger(string value) => registerTrigger(value);
        internal string TriggerId(string value) => id + "-trigger-" + value;
        internal string ContentId(string value) => id + "-content-" + value;
    }
}

/// <summary>Horizontal strip containing <see cref="TabsTrigger"/> buttons.</summary>
public sealed partial class TabsList : Component
{
    private Ref<Element> _listRef => field ??= new();
    private Ref<Element> _indicatorRef => field ??= new();
    private Dictionary<string, Ref<Element>>? _triggerRefs;
    private State<(float Left, float Width, bool Ready)> _indicator => field ??= new((0f, 0f, false));
    private float _lastListWidth = float.NaN;
    private float _lastTriggerRelLeft = float.NaN;
    private float _lastTriggerWidth = float.NaN;
    private string? _lastMeasuredValue;
    private float _appliedLeft;
    private float _appliedWidth;

    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _triggerRefs?.Clear();
        _triggerRefs = null;
    }

    internal Ref<Element> GetTriggerRef(string value)
    {
        _triggerRefs ??= new Dictionary<string, Ref<Element>>(StringComparer.Ordinal);
        if (!_triggerRefs.TryGetValue(value, out var triggerRef))
        {
            triggerRef = new Ref<Element>();
            _triggerRefs[value] = triggerRef;
        }
        return triggerRef;
    }

    protected override Node Build()
    {
        var scope = Use<Tabs.Scope>();
        var indicator = _indicator.Value;
        string activeValue = scope.ActiveValue;
        bool isLine = scope.Variant == TabsVariant.Line;

        string defaultClass = isLine
            ? "relative isolate inline-flex w-full items-center gap-1 border-b border-border"
            : "relative isolate inline-flex w-fit items-center gap-0.5 rounded-control border border-border bg-surface-muted p-1";

        var listChildren = new NodeList();
        if (Children is not null)
        {
            listChildren.AddRange(Children);
        }

        if (indicator.Ready)
        {
            float left = _appliedWidth > 0f ? _appliedLeft : indicator.Left;
            float width = _appliedWidth > 0f ? _appliedWidth : indicator.Width;
            var slidingIndicator = new Span
            {
                Key = "__arc-tabs-indicator",
                Ref = _indicatorRef,
                Class = isLine
                    ? "pointer-events-none absolute -bottom-px left-0 z-0 h-[2px] rounded-pill bg-foreground"
                    : "pointer-events-none absolute top-1 bottom-1 left-0 z-0 rounded-[calc(var(--arc-radius-control)-4px)] border border-border bg-surface shadow-resting",
                Style = string.Concat(
                    "transform: translateX(",
                    left.ToString("0.##", CultureInfo.InvariantCulture),
                    "px) translateY(0px); width: ",
                    width.ToString("0.##", CultureInfo.InvariantCulture),
                    "px;"),
            };
            slidingIndicator.Attributes["aria-hidden"] = "true";
            slidingIndicator.Attributes["data-slot"] = "arc-tabs-indicator";
            listChildren.Add(slidingIndicator);
        }

        UseEffect(() =>
        {
            void Measure()
            {
                if (!IsMounted) return;
                if (_listRef.Current is not { IsAttached: true } listEl) return;
                if (_triggerRefs is null || !_triggerRefs.TryGetValue(activeValue, out var activeRef) || activeRef.Current is not { IsAttached: true } triggerEl)
                {
                    if (_indicator.Peek().Ready) _indicator.Value = (0f, 0f, false);
                    return;
                }

                var listRect = listEl.BoundingRect;
                var triggerRect = triggerEl.BoundingRect;
                if (!listRect.IsFinite || !triggerRect.IsFinite || triggerRect.Width <= 0f) return;

                float relLeft = triggerRect.Left - listRect.Left;
                if (string.Equals(_lastMeasuredValue, activeValue, StringComparison.Ordinal)
                    && _indicator.Peek().Ready
                    && Math.Abs(_lastListWidth - listRect.Width) <= 0.25f
                    && Math.Abs(_lastTriggerRelLeft - relLeft) <= 0.25f
                    && Math.Abs(_lastTriggerWidth - triggerRect.Width) <= 0.25f)
                {
                    return;
                }
                _lastMeasuredValue = activeValue;
                _lastListWidth = listRect.Width;
                _lastTriggerRelLeft = relLeft;
                _lastTriggerWidth = triggerRect.Width;

                float borderLeft = listEl.ComputedStyle is { } cs
                    && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
                    ? cs.BorderLeftWidth
                    : 0f;
                float left = relLeft - borderLeft;
                float width = triggerRect.Width;
                _appliedLeft = left;
                _appliedWidth = width;
                var prev = _indicator.Peek();
                if (prev.Ready && _indicatorRef.Current is { IsAttached: true } indEl)
                {
                    indEl.SetStyleOverrides([
                        new("transform", FormattableString.Invariant($"translateX({left:0.##}px) translateY(0px)")),
                        new("width", FormattableString.Invariant($"{width:0.##}px")),
                    ]);
                    return;
                }
                if (!prev.Ready || Math.Abs(prev.Left - left) > 0.5f || Math.Abs(prev.Width - width) > 0.5f)
                {
                    _indicator.Value = (left, width, true);
                }
            }

            if (Root is { } root)
            {
                Action measure = Measure;
                var watch = ArcLayoutWatch.Subscribe(root, measure);
                root.RequestAfterLayout(measure);
                Measure();
                return watch.Dispose;
            }

            Measure();
            return null;
        }, activeValue, scope.Variant, Children?.Count ?? 0);

        var list = ArcParts.Style(
            new Div { Ref = _listRef, Role = Role.TabList, Children = listChildren },
            "arc-tabs-list",
            defaultClass,
            Class,
            Rest);
        list.Attributes["data-variant"] = isLine ? "line" : "pill";
        list.Attributes["aria-orientation"] = "horizontal";
        return Provide(new ListScope(this, indicator.Ready), list);
    }

    internal sealed record ListScope(TabsList Owner, bool IndicatorReady)
    {
        internal Ref<Element> GetTriggerRef(string value) => Owner.GetTriggerRef(value);
    }
}

/// <summary>Selectable tab button inside a <see cref="TabsList"/>.</summary>
public sealed partial class TabsTrigger : Component
{
    public string Value { get; set; } = "";
    public bool Disabled { get; set; }
    public SvgDocument? Icon { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var scope = Use<Tabs.Scope>();
        bool hasListScope = TryUse<TabsList.ListScope>(out var listScope);
        bool indicatorReady = hasListScope && listScope.IndicatorReady;
        string value = Value;
        scope.RegisterTrigger(value);
        bool active = string.Equals(scope.ActiveValue, value, StringComparison.Ordinal);

        string defaultClass = scope.Variant == TabsVariant.Line
            ? active
                ? indicatorReady
                    ? "relative z-10 inline-flex items-center justify-center gap-2 border-b-2 border-transparent -mb-px px-3.5 py-2 text-sm font-medium text-foreground transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40"
                    : "relative z-10 inline-flex items-center justify-center gap-2 border-b-2 border-foreground -mb-px px-3.5 py-2 text-sm font-medium text-foreground transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40"
                : "relative z-10 inline-flex items-center justify-center gap-2 border-b-2 border-transparent -mb-px px-3.5 py-2 text-sm font-medium text-secondary hover:text-foreground transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40"
            : active
                ? indicatorReady
                    ? "relative z-10 inline-flex min-h-[var(--arc-control-sm)] items-center justify-center gap-2 rounded-[calc(var(--arc-radius-control)-4px)] px-3.5 text-sm font-medium text-foreground transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40"
                    : "relative z-10 inline-flex min-h-[var(--arc-control-sm)] items-center justify-center gap-2 rounded-[calc(var(--arc-radius-control)-4px)] border border-border bg-surface px-3.5 text-sm font-medium text-foreground shadow-resting transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40"
                : "relative z-10 inline-flex min-h-[var(--arc-control-sm)] items-center justify-center gap-2 rounded-[calc(var(--arc-radius-control)-4px)] px-3.5 text-sm font-medium text-muted hover:text-foreground transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40";

        var content = new NodeList();
        if (Icon is not null)
        {
            content.Add(ArcParts.Glyph(Icon, "size-4 shrink-0 pointer-events-none"));
        }
        if (Children is not null)
        {
            content.AddRange(Children);
        }

        var button = ArcParts.Style(
            new UIButton
            {
                Id = scope.TriggerId(value),
                Ref = hasListScope ? listScope.GetTriggerRef(value) : null,
                Role = Role.Tab,
                Disabled = Disabled,
                Children = content,
                OnClick = e =>
                {
                    if (!Disabled && !e.DefaultPrevented && !active)
                        scope.Select(value);
                },
            },
            "arc-tabs-trigger",
            defaultClass,
            Class,
            Rest);

        button.Attributes["type"] = "button";
        button.Attributes["aria-selected"] = active ? "true" : "false";
        button.Attributes["aria-controls"] = scope.ContentId(value);
        button.Attributes["data-state"] = active ? "active" : "inactive";
        return button;
    }
}

/// <summary>Content panel displayed when its <see cref="Value"/> matches the active <see cref="Tabs"/> selection.</summary>
public sealed partial class TabsContent : Component
{
    public string Value { get; set; } = "";
    public bool ForceMount { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var scope = Use<Tabs.Scope>();
        bool active = string.Equals(scope.ActiveValue, Value, StringComparison.Ordinal);

        if (!active && !ForceMount)
            return new Fragment();

        string directionAnim = scope.Direction < 0
            ? "outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-control data-[state=active]:animate-arc-tab-prev"
            : "outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-control data-[state=active]:animate-arc-tab-next";

        var panel = ArcParts.Style(
            new Div
            {
                Id = scope.ContentId(Value),
                Role = Role.TabPanel,
                TabIndex = active ? 0 : null,
                Children = Children ?? new NodeList(),
            },
            "arc-tabs-content",
            directionAnim,
            Class,
            Rest);

        panel.Attributes["aria-labelledby"] = scope.TriggerId(Value);
        panel.Attributes["data-state"] = active ? "active" : "inactive";
        panel.Attributes["data-direction"] = scope.Direction < 0 ? "prev" : "next";
        if (!active)
        {
            panel.Style = "display: none";
            panel.Attributes["aria-hidden"] = "true";
        }
        return panel;
    }
}
