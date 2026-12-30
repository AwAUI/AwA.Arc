using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Option descriptor for <see cref="SegmentedControl"/>.</summary>
public sealed record SegmentedOption(
    string Value,
    string Label,
    SvgDocument? Icon = null,
    bool IsEnabled = true);

/// <summary>
/// Pill track segmented control with an elevated active segment surface.
/// </summary>
public sealed partial class SegmentedControl : Component
{
    // Always reserve a 1px border so removing SegmentFallbackActiveClass when the sliding thumb
    // mounts on frame 1 does not shift active segment geometry and trigger a spurious mount transition.
    private const string SegmentBaseClass =
        "relative z-10 inline-flex items-center justify-center gap-1.5 rounded-[calc(var(--arc-radius-control)-3px)] border border-transparent font-medium whitespace-nowrap transition-colors outline-none select-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring " +
        "disabled:pointer-events-none disabled:opacity-45 " +
        "data-[state=active]:text-foreground " +
        "data-[state=inactive]:bg-transparent data-[state=inactive]:text-muted data-[state=inactive]:hover:text-foreground";

    private const string SegmentFallbackActiveClass =
        "data-[state=active]:bg-surface data-[state=active]:border-border data-[state=active]:shadow-resting";

    // Use a 2-function affine translation so smooth spring interpolation stays active while avoiding
    // single-function leaf translation slots whose generation can go stale in cached parent display lists.
    private static string FormatThumbTransform(float left) =>
        string.Concat("translateX(", left.ToString("0.##", CultureInfo.InvariantCulture), "px) translateY(0px)");

    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private Ref<Element> _trackRef => field ??= new();
    private Ref<Element> _thumbRef => field ??= new();
    private Dictionary<string, Ref<Element>>? _itemRefs;
    private State<(float Left, float Width, bool Ready)> _thumb => field ??= new((0f, 0f, false));
    private float _lastTrackWidth = float.NaN;
    private float _lastItemRelLeft = float.NaN;
    private float _lastItemWidth = float.NaN;
    private string? _lastMeasuredKey;
    private float _appliedLeft;
    private float _appliedWidth;

    public IReadOnlyList<SegmentedOption>? Options { get; set; }
    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public Action<string>? OnValueChange { get; set; }
    public ControlSize Size { get; set; } = ControlSize.Medium;
    /// <summary>Use a single tab stop and select the next enabled segment with the arrow keys, Home or End.</summary>
    public bool UseRovingFocus { get; set; }
    public bool FullWidth { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _itemRefs?.Clear();
        _itemRefs = null;
        _lastMeasuredKey = null;
        _lastTrackWidth = float.NaN;
        _lastItemRelLeft = float.NaN;
        _lastItemWidth = float.NaN;
        _appliedLeft = 0f;
        _appliedWidth = 0f;
    }

    private Ref<Element> GetItemRef(string key)
    {
        _itemRefs ??= new Dictionary<string, Ref<Element>>(StringComparer.Ordinal);
        if (!_itemRefs.TryGetValue(key, out var itemRef))
        {
            itemRef = new Ref<Element>();
            _itemRefs[key] = itemRef;
        }
        return itemRef;
    }

    private static readonly RovingFocusOptions s_navigation = new() { Loop = true };

    private void Navigate(KeyEvent e, int selected)
    {
        if (e.DefaultPrevented || Disabled || Options is not { Count: > 0 } options) return;
        int index = RovingFocus.HandleKeyDown(e.Key, e.Modifiers, selected, options.Count,
            i => options[i].IsEnabled, s_navigation);
        if (index < 0 || !options[index].IsEnabled) return;
        e.PreventDefault();
        e.StopPropagation();
        string value = options[index].Value;
        string key = value.Length > 0 ? value : index.ToString(CultureInfo.InvariantCulture);
        GetItemRef(key).Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
        _value.Set(value);
    }

    protected override Node Build()
    {
        string fallbackDefault = DefaultValue.Length > 0
            ? DefaultValue
            : (Options is { Count: > 0 } ? Options[0].Value : "");

        string selectedValue = _value.Sync(Value, fallbackDefault, ValueChanged + OnValueChange);
        var thumb = _thumb.Value;

        string segmentSizeClass = Size switch
        {
            ControlSize.Small => "min-h-[30px] px-2.5 text-xs",
            ControlSize.Large => "min-h-[42px] px-4 text-sm",
            _ => "min-h-[var(--arc-control-sm)] px-3 text-sm",
        };

        string glyphSizeClass = Size switch
        {
            ControlSize.Small => "size-3.5 shrink-0 pointer-events-none",
            ControlSize.Large => "size-[18px] shrink-0 pointer-events-none",
            _ => "size-4 shrink-0 pointer-events-none",
        };

        int selectedIndex = -1;
        string? activeKey = null;
        var optionsHash = new HashCode();
        var items = new NodeList();
        if (Options is not null)
        {
            if (UseRovingFocus)
            {
                for (int i = 0; i < Options.Count; i++)
                {
                    if (!Options[i].IsEnabled) continue;
                    if (selectedIndex < 0) selectedIndex = i;
                    if (Options[i].Value != selectedValue) continue;
                    selectedIndex = i;
                    break;
                }
            }
            optionsHash.Add(Options.Count);
            for (int i = 0; i < Options.Count; i++)
            {
                SegmentedOption option = Options[i];
                optionsHash.Add(option.Value, StringComparer.Ordinal);
                optionsHash.Add(option.Label, StringComparer.Ordinal);
                optionsHash.Add(option.Icon is not null);
                string itemKey = option.Value.Length > 0 ? option.Value : i.ToString(CultureInfo.InvariantCulture);
                bool active = option.Value.Length > 0 && string.Equals(option.Value, selectedValue, StringComparison.Ordinal);
                if (active)
                {
                    activeKey = itemKey;
                }
                bool disabled = Disabled || !option.IsEnabled;

                var children = new NodeList();
                if (option.Icon is not null)
                {
                    children.Add(ArcParts.Glyph(option.Icon, glyphSizeClass));
                }
                if (!string.IsNullOrEmpty(option.Label))
                {
                    children.Add(new UIText(option.Label));
                }

                var segment = new UIButton
                {
                    Key = itemKey,
                    Ref = GetItemRef(itemKey),
                    Role = Role.Radio,
                    TabIndex = UseRovingFocus ? i == selectedIndex ? 0 : -1 : null,
                    Disabled = disabled,
                    Class = ArcParts.Cn(
                        SegmentBaseClass,
                        thumb.Ready ? null : SegmentFallbackActiveClass,
                        segmentSizeClass,
                        FullWidth ? "flex-1" : null),
                    OnClick = e =>
                    {
                        if (!e.DefaultPrevented && !disabled)
                        {
                            _value.Set(option.Value);
                        }
                    },
                    Children = children,
                };
                segment.Attributes["type"] = "button";
                segment.Attributes["data-slot"] = "arc-segmented-item";
                segment.Attributes["data-state"] = active ? "active" : "inactive";
                segment.Attributes["aria-checked"] = active ? "true" : "false";
                segment.Attributes["data-disabled"] = disabled ? "" : null;
                items.Add(segment);
            }
        }

        if (thumb.Ready && activeKey is not null)
        {
            float left = _appliedWidth > 0f ? _appliedLeft : thumb.Left;
            float width = _appliedWidth > 0f ? _appliedWidth : thumb.Width;
            var slidingThumb = new Span
            {
                Key = "__arc-segmented-thumb",
                Ref = _thumbRef,
                Class = "pointer-events-none absolute top-[3px] bottom-[3px] left-0 z-0 rounded-[calc(var(--arc-radius-control)-3px)] border border-border bg-surface shadow-resting",
                Style = string.Concat(
                    "transform: ",
                    FormatThumbTransform(left),
                    "; width: ",
                    width.ToString("0.##", CultureInfo.InvariantCulture),
                    "px;"),
            };
            slidingThumb.Attributes["aria-hidden"] = "true";
            slidingThumb.Attributes["data-slot"] = "arc-segmented-thumb";
            items.Add(slidingThumb);
        }

        int optionsSignature = optionsHash.ToHashCode();

        UseEffect(() =>
        {
            void Measure()
            {
                if (!IsMounted) return;
                if (_trackRef.Current is not { IsAttached: true } trackEl) return;
                if (activeKey is null || _itemRefs is null || !_itemRefs.TryGetValue(activeKey, out var activeRef) || activeRef.Current is not { IsAttached: true } itemEl)
                {
                    if (_thumb.Peek().Ready) _thumb.Value = (0f, 0f, false);
                    return;
                }

                var trackRect = trackEl.BoundingRect;
                var itemRect = itemEl.BoundingRect;
                if (!trackRect.IsFinite || !itemRect.IsFinite || trackRect.Width <= 0f || itemRect.Width <= 0f) return;

                // Pure scroll translates both track and item identically; skip ComputedStyle reads when relative geometry is unchanged.
                float relLeft = itemRect.Left - trackRect.Left;
                if (relLeft < -1f) return;
                if (string.Equals(_lastMeasuredKey, activeKey, StringComparison.Ordinal)
                    && _thumb.Peek().Ready
                    && Math.Abs(_lastTrackWidth - trackRect.Width) <= 0.25f
                    && Math.Abs(_lastItemRelLeft - relLeft) <= 0.25f
                    && Math.Abs(_lastItemWidth - itemRect.Width) <= 0.25f)
                {
                    return;
                }
                _lastMeasuredKey = activeKey;
                _lastTrackWidth = trackRect.Width;
                _lastItemRelLeft = relLeft;
                _lastItemWidth = itemRect.Width;

                float borderLeft = trackEl.ComputedStyle is { } cs
                    && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
                    ? cs.BorderLeftWidth
                    : 0f;
                float left = Math.Max(0f, relLeft - borderLeft);
                float width = itemRect.Width;
                _appliedLeft = left;
                _appliedWidth = width;
                var prev = _thumb.Peek();
                if (prev.Ready && _thumbRef.Current is { IsAttached: true } thumbEl)
                {
                    thumbEl.SetStyleOverrides([
                        new("transform", FormatThumbTransform(left)),
                        new("width", string.Concat(width.ToString("0.##", CultureInfo.InvariantCulture), "px")),
                    ]);
                    return;
                }
                if (!prev.Ready || Math.Abs(prev.Left - left) > 0.5f || Math.Abs(prev.Width - width) > 0.5f)
                {
                    _thumb.Value = (left, width, true);
                }
            }

            if (Root is { } root)
            {
                Action measure = Measure;
                var watch = ArcLayoutWatch.Subscribe(root, measure);
                root.RequestAfterLayout(measure);
                if (_thumb.Peek().Ready) Measure();
                return watch.Dispose;
            }

            Measure();
            return null;
        }, activeKey, selectedValue, optionsSignature, Size, FullWidth);

        var track = ArcParts.Style(
            new Div
            {
                Ref = _trackRef,
                OnKeyDown = UseRovingFocus ? e => Navigate(e, selectedIndex) : null,
                Children = items,
            },
            "arc-segmented-control",
            ArcParts.Cn(
                "relative isolate inline-flex items-center gap-0.5 rounded-control border border-border bg-surface-muted p-[3px]",
                FullWidth ? "w-full" : "w-fit"),
            Class,
            Rest);
        track.Attributes["role"] = "radiogroup";
        track.Attributes["data-orientation"] = "horizontal";
        return track;
    }
}
