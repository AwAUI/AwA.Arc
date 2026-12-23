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

/// <summary>Selection mode for <see cref="ToggleGroup"/>.</summary>
public enum ToggleGroupMode
{
    /// <summary>At most one option is pressed; selecting another moves the gliding active fill.</summary>
    Single,

    /// <summary>Each option toggles independently; adjacent active options join into a unified highlight band.</summary>
    Multiple,
}

/// <summary>Option descriptor for <see cref="ToggleGroup"/>.</summary>
public sealed record ToggleGroupOption(
    string Value,
    string? Label = null,
    SvgDocument? Icon = null,
    string? AriaLabel = null,
    bool IsEnabled = true);

/// <summary>
/// Arc toggle group: a flat row of toggle buttons on the surface. In <see cref="ToggleGroupMode.Single"/> mode,
/// one active fill glides smoothly between options; in <see cref="ToggleGroupMode.Multiple"/> mode, each option
/// toggles independently and adjacent pressed neighbors fuse their corners cleanly.
/// </summary>
public sealed partial class ToggleGroup : Component
{
    private ControllableState<IReadOnlyList<string>> _selected => field ??= new(ValueListComparer.Instance);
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

    /// <summary>Options rendered in the toggle row.</summary>
    public IReadOnlyList<ToggleGroupOption> Options { get; set; } = Array.Empty<ToggleGroupOption>();

    /// <summary>Accessible name of the group (e.g. "Alignment" or "Text formatting").</summary>
    public string? Label { get; set; }

    /// <summary>Single or Multiple selection mode (default Single).</summary>
    public ToggleGroupMode Mode { get; set; } = ToggleGroupMode.Single;

    /// <summary>Controlled selected value (convenience for <see cref="ToggleGroupMode.Single"/> mode).</summary>
    public string? Value { get; set; }

    /// <summary>Default selected value when uncontrolled in Single mode.</summary>
    public string? DefaultValue { get; set; }

    /// <summary>Callback invoked when the single selected value changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Controlled list of selected values (for Multiple or Single mode).</summary>
    public IReadOnlyList<string>? SelectedValues { get; set; }

    /// <summary>Initial selected values when uncontrolled.</summary>
    public IReadOnlyList<string>? DefaultSelectedValues { get; set; }

    /// <summary>Callback invoked when the set of selected values changes.</summary>
    public Action<IReadOnlyList<string>>? SelectedValuesChanged { get; set; }

    /// <summary>Button height preset (Small 28px, Medium/Large 36px).</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables all options in the group.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _itemRefs?.Clear();
        _itemRefs = null;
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

    protected override Node Build()
    {
        var options = Options ?? Array.Empty<ToggleGroupOption>();
        bool isMultiple = Mode == ToggleGroupMode.Multiple;

        bool isControlled = SelectedValues is not null || Value is not null;
        IReadOnlyList<string> controlledValues = SelectedValues
            ?? (Value is not null ? (Value.Length > 0 ? [Value] : Array.Empty<string>()) : Array.Empty<string>());
        IReadOnlyList<string> defaultValues = DefaultSelectedValues
            ?? (!string.IsNullOrEmpty(DefaultValue) ? [DefaultValue] : Array.Empty<string>());

        var current = _selected.Sync(
            isControlled,
            controlledValues,
            defaultValues,
            next =>
            {
                SelectedValuesChanged?.Invoke(next);
                if (!isMultiple)
                {
                    ValueChanged?.Invoke(next.Count > 0 ? next[0] : "");
                }
            });

        var activeSet = new HashSet<string>(current, StringComparer.Ordinal);
        var thumb = _thumb.Value;
        bool useGlidingThumb = !isMultiple && thumb.Ready;

        string sizeClass = Size switch
        {
            ControlSize.Small => "h-7 px-2.5 text-xs gap-1.5",
            ControlSize.Large => "h-10 px-3.5 text-sm gap-2",
            _ => "h-9 px-3 text-sm gap-1.5",
        };

        string? activeSingleKey = null;
        var items = new NodeList();
        var optionsHash = new HashCode();
        optionsHash.Add(options.Count);

        for (int i = 0; i < options.Count; i++)
        {
            int index = i;
            var opt = options[i];
            optionsHash.Add(opt.Value, StringComparer.Ordinal);
            optionsHash.Add(opt.Label ?? "", StringComparer.Ordinal);
            string key = opt.Value.Length > 0 ? opt.Value : i.ToString(CultureInfo.InvariantCulture);
            bool pressed = activeSet.Contains(opt.Value);
            if (!isMultiple && pressed && activeSingleKey is null)
            {
                activeSingleKey = key;
            }

            bool prevPressed = isMultiple && i > 0 && activeSet.Contains(options[i - 1].Value);
            bool nextPressed = isMultiple && i + 1 < options.Count && activeSet.Contains(options[i + 1].Value);

            string radiusClass;
            if (isMultiple && pressed)
            {
                radiusClass = (prevPressed, nextPressed) switch
                {
                    (true, true) => "rounded-none",
                    (true, false) => "rounded-l-none rounded-r-[calc(var(--arc-radius-control)-2px)]",
                    (false, true) => "rounded-l-[calc(var(--arc-radius-control)-2px)] rounded-r-none",
                    _ => "rounded-[calc(var(--arc-radius-control)-2px)]",
                };
            }
            else
            {
                radiusClass = "rounded-[calc(var(--arc-radius-control)-2px)]";
            }

            bool disabled = Disabled || !opt.IsEnabled;
            var children = new NodeList();
            if (opt.Icon is not null)
            {
                children.Add(ArcParts.Glyph(opt.Icon, Size == ControlSize.Small ? "size-3.5 shrink-0 pointer-events-none" : "size-4 shrink-0 pointer-events-none"));
            }
            if (!string.IsNullOrEmpty(opt.Label))
            {
                children.Add(new UIText(opt.Label));
            }

            string stateClass = pressed
                ? (useGlidingThumb ? "text-accent font-medium" : "bg-accent-subtle text-accent font-medium")
                : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground";

            var btn = new UIButton
            {
                Key = key,
                Ref = GetItemRef(key),
                Disabled = disabled,
                AriaLabel = opt.AriaLabel ?? opt.Label ?? opt.Value,
                Class = ArcParts.Cn(
                    "relative z-10 inline-flex items-center justify-center whitespace-nowrap font-medium transition-colors outline-none select-none cursor-pointer " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40",
                    sizeClass,
                    radiusClass,
                    stateClass),
                OnClick = e =>
                {
                    if (e.DefaultPrevented || disabled) return;
                    ToggleOption(opt.Value, current, isMultiple);
                },
                OnKeyDown = e => HandleKeyDown(e, options, index),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-toggle-group-item";
            btn.Attributes["data-state"] = pressed ? "on" : "off";
            btn.Attributes["aria-pressed"] = pressed ? "true" : "false";
            items.Add(btn);
        }

        if (useGlidingThumb && activeSingleKey is not null)
        {
            float left = _appliedWidth > 0f ? _appliedLeft : thumb.Left;
            float width = _appliedWidth > 0f ? _appliedWidth : thumb.Width;
            var slidingFill = new Span
            {
                Key = "__arc-toggle-group-fill",
                Ref = _thumbRef,
                Class = "pointer-events-none absolute top-0 bottom-0 left-0 z-0 rounded-[calc(var(--arc-radius-control)-2px)] bg-accent-subtle transition-[transform,width] duration-[220ms] ease-arc-morph",
                Style = string.Concat(
                    "transform: translateX(",
                    left.ToString("0.##", CultureInfo.InvariantCulture),
                    "px) translateY(0px); width: ",
                    width.ToString("0.##", CultureInfo.InvariantCulture),
                    "px;"),
            };
            slidingFill.Attributes["aria-hidden"] = "true";
            slidingFill.Attributes["data-slot"] = "arc-toggle-group-indicator";
            items.Add(slidingFill);
        }

        int signature = optionsHash.ToHashCode();
        UseEffect(() =>
        {
            if (isMultiple)
            {
                if (_thumb.Peek().Ready) _thumb.Value = (0f, 0f, false);
                return null;
            }

            void Measure()
            {
                if (!IsMounted) return;
                if (_trackRef.Current is not { IsAttached: true } trackEl) return;
                if (activeSingleKey is null || _itemRefs is null || !_itemRefs.TryGetValue(activeSingleKey, out var activeRef) || activeRef.Current is not { IsAttached: true } itemEl)
                {
                    if (_thumb.Peek().Ready) _thumb.Value = (0f, 0f, false);
                    return;
                }

                var trackRect = trackEl.BoundingRect;
                var itemRect = itemEl.BoundingRect;
                if (!trackRect.IsFinite || !itemRect.IsFinite || itemRect.Width <= 0f) return;

                float relLeft = itemRect.Left - trackRect.Left;
                if (string.Equals(_lastMeasuredKey, activeSingleKey, StringComparison.Ordinal)
                    && _thumb.Peek().Ready
                    && Math.Abs(_lastTrackWidth - trackRect.Width) <= 0.25f
                    && Math.Abs(_lastItemRelLeft - relLeft) <= 0.25f
                    && Math.Abs(_lastItemWidth - itemRect.Width) <= 0.25f)
                {
                    return;
                }
                _lastMeasuredKey = activeSingleKey;
                _lastTrackWidth = trackRect.Width;
                _lastItemRelLeft = relLeft;
                _lastItemWidth = itemRect.Width;

                float borderLeft = trackEl.ComputedStyle is { } cs
                    && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
                    ? cs.BorderLeftWidth
                    : 0f;
                float left = relLeft - borderLeft;
                float width = itemRect.Width;
                _appliedLeft = left;
                _appliedWidth = width;
                var prev = _thumb.Peek();
                if (prev.Ready && _thumbRef.Current is { IsAttached: true } thumbEl)
                {
                    thumbEl.SetStyleOverrides([
                        new("transform", FormattableString.Invariant($"translateX({left:0.##}px) translateY(0px)")),
                        new("width", FormattableString.Invariant($"{width:0.##}px")),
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
                Action<UIRoot> onLayout = _ => Measure();
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(Measure);
                Measure();
                return () => root.LayoutCompleted -= onLayout;
            }

            Measure();
            return null;
        }, isMultiple, activeSingleKey, signature, Size);

        var root = ArcParts.Style(
            new Div { Ref = _trackRef, Children = items },
            "arc-toggle-group",
            ArcParts.Cn(
                "relative isolate inline-flex w-fit items-center rounded-control border border-border bg-surface p-0.5 shadow-resting",
                isMultiple ? "gap-0" : "gap-0.5"),
            Class,
            Rest);
        root.Attributes["role"] = "group";
        if (!string.IsNullOrEmpty(Label))
        {
            root.Attributes["aria-label"] = Label;
        }
        root.Attributes["data-mode"] = isMultiple ? "multiple" : "single";
        return root;
    }

    private void ToggleOption(string optionValue, IReadOnlyList<string> current, bool isMultiple)
    {
        if (!isMultiple)
        {
            if (current.Count == 1 && string.Equals(current[0], optionValue, StringComparison.Ordinal))
            {
                return;
            }
            _selected.Set([optionValue]);
            return;
        }

        var next = new List<string>(current.Count + 1);
        bool removed = false;
        for (int i = 0; i < current.Count; i++)
        {
            if (string.Equals(current[i], optionValue, StringComparison.Ordinal))
            {
                removed = true;
            }
            else
            {
                next.Add(current[i]);
            }
        }
        if (!removed)
        {
            next.Add(optionValue);
        }
        _selected.Set(next);
    }

    private void HandleKeyDown(KeyEvent e, IReadOnlyList<ToggleGroupOption> options, int currentIndex)
    {
        if (options.Count == 0) return;
        int target = -1;
        switch (e.Key)
        {
            case "ArrowRight":
                target = StepEnabled(options, currentIndex, 1);
                break;
            case "ArrowLeft":
                target = StepEnabled(options, currentIndex, -1);
                break;
            case "Home":
                target = FirstEnabled(options);
                break;
            case "End":
                target = LastEnabled(options);
                break;
        }

        if (target >= 0 && target != currentIndex && _itemRefs is not null)
        {
            e.PreventDefault();
            string key = options[target].Value.Length > 0 ? options[target].Value : target.ToString(CultureInfo.InvariantCulture);
            if (_itemRefs.TryGetValue(key, out var itemRef))
            {
                itemRef.Current?.Focus();
            }
        }
    }

    private static int StepEnabled(IReadOnlyList<ToggleGroupOption> options, int start, int delta)
    {
        for (int step = 1; step <= options.Count; step++)
        {
            int idx = (start + delta * step) % options.Count;
            if (idx < 0) idx += options.Count;
            if (options[idx].IsEnabled) return idx;
        }
        return start;
    }

    private static int FirstEnabled(IReadOnlyList<ToggleGroupOption> options)
    {
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i].IsEnabled) return i;
        }
        return -1;
    }

    private static int LastEnabled(IReadOnlyList<ToggleGroupOption> options)
    {
        for (int i = options.Count - 1; i >= 0; i--)
        {
            if (options[i].IsEnabled) return i;
        }
        return -1;
    }

    private sealed class ValueListComparer : IEqualityComparer<IReadOnlyList<string>>
    {
        internal static readonly ValueListComparer Instance = new();

        public bool Equals(IReadOnlyList<string>? x, IReadOnlyList<string>? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null || x.Count != y.Count) return false;
            for (int i = 0; i < x.Count; i++)
            {
                if (!string.Equals(x[i], y[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        public int GetHashCode(IReadOnlyList<string> obj)
        {
            var hash = new HashCode();
            for (int i = 0; i < obj.Count; i++)
            {
                hash.Add(obj[i], StringComparer.Ordinal);
            }
            return hash.ToHashCode();
        }
    }
}
