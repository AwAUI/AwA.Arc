using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Editor control kind rendered by <see cref="PropertyGrid"/>.</summary>
public enum PropertyGridKind
{
    Text,
    Number,
    Boolean,
    Choice,
    Color,
    Slider,
    ReadOnly,
}

/// <summary>
/// AOT-safe property descriptor for <see cref="PropertyGrid"/>.
/// </summary>
public sealed record PropertyGridItem(
    string Key,
    string Label,
    PropertyGridKind Kind,
    object? Value = null,
    string Category = "General",
    string? Description = null,
    object? DefaultValue = null,
    IReadOnlyList<string>? Choices = null,
    double Min = 0,
    double Max = 100,
    double Step = 1,
    string? Unit = null,
    bool ReadOnly = false);

/// <summary>
/// Categorized property inspector with search filtering, collapsible groups, inline typed editors
/// (Text, Number, Boolean, Choice, Color, Slider, ReadOnly), reset-to-default buttons, and a live description bar.
/// </summary>
public sealed partial class PropertyGrid : Component
{
    private readonly State<Dictionary<string, object?>> _overrides = new(() => new Dictionary<string, object?>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _collapsedCategories = new(() => new HashSet<string>(StringComparer.OrdinalIgnoreCase));
    private readonly State<string> _search = new("");
    private readonly State<string?> _selectedKey = new((string?)null);

    /// <summary>Property descriptors displayed in the inspector.</summary>
    public IReadOnlyList<PropertyGridItem> Items { get; set; } = Array.Empty<PropertyGridItem>();

    /// <summary>Invoked whenever a property value changes or is reset.</summary>
    public Action<string, object?>? PropertyChanged { get; set; }

    /// <summary>Controlled selected property key.</summary>
    public string? SelectedKey { get; set; }

    /// <summary>Invoked when a property row is selected.</summary>
    public Action<string>? SelectedKeyChanged { get; set; }

    /// <summary>Shows the search bar at the top of the inspector (default true).</summary>
    public bool ShowSearch { get; set; } = true;

    /// <summary>Shows the description footer for the selected property (default true).</summary>
    public bool ShowDescription { get; set; } = true;

    /// <summary>Groups properties under collapsible category headers (default true).</summary>
    public bool Categorized { get; set; } = true;

    /// <summary>Optional inspector header title.</summary>
    public string? Title { get; set; }

    /// <summary>Disables all inline editors.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _overrides.Peek().Clear();
        _collapsedCategories.Peek().Clear();
    }

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<PropertyGridItem>();
        var overrides = _overrides.Value;
        var collapsed = _collapsedCategories.Value;
        string search = _search.Value.Trim();
        string? selectedKey = SelectedKey ?? _selectedKey.Value;

        var filtered = new List<PropertyGridItem>(items.Count);
        PropertyGridItem? selectedItem = null;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (string.Equals(item.Key, selectedKey, StringComparison.Ordinal))
            {
                selectedItem = item;
            }
            if (search.Length == 0 ||
                item.Label.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Key.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Category.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (item.Description is not null && item.Description.Contains(search, StringComparison.OrdinalIgnoreCase)))
            {
                filtered.Add(item);
            }
        }
        selectedItem ??= filtered.Count > 0 ? filtered[0] : null;

        var rootChildren = new NodeList();

        if (!string.IsNullOrEmpty(Title) || ShowSearch)
        {
            var topChildren = new NodeList(2);
            if (!string.IsNullOrEmpty(Title))
            {
                topChildren.Add(new UIText(Title) { Class = "text-xs font-semibold uppercase tracking-wide text-secondary" });
            }
            if (ShowSearch)
            {
                var searchBox = new Div
                {
                    Class = "flex h-8 w-full items-center gap-1.5 rounded-control border border-border bg-surface-muted/50 px-2.5 focus-within:border-accent focus-within:bg-surface focus-within:ring-2 focus-within:ring-focus-ring",
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"),
                        new UIInput
                        {
                            Value = _search.Value,
                            Placeholder = "Search properties...",
                            Class = "h-full min-w-0 flex-1 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
                            OnInput = e => _search.Value = e.Value ?? "",
                        },
                    ],
                };
                searchBox.Attributes["data-slot"] = "arc-property-grid-search";
                topChildren.Add(searchBox);
            }
            rootChildren.Add(new Div
            {
                Class = "flex flex-col gap-2 border-b border-border px-3 py-2.5",
                Children = topChildren,
            });
        }

        var bodyNodes = new NodeList();
        if (filtered.Count == 0)
        {
            bodyNodes.Add(new Div
            {
                Class = "px-4 py-8 text-center text-xs text-muted",
                Children = [new UIText("No matching properties.")],
            });
        }
        else if (Categorized)
        {
            var groupOrder = new List<string>();
            var groups = new Dictionary<string, List<PropertyGridItem>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < filtered.Count; i++)
            {
                string cat = string.IsNullOrWhiteSpace(filtered[i].Category) ? "General" : filtered[i].Category;
                if (!groups.TryGetValue(cat, out var bucket))
                {
                    bucket = new List<PropertyGridItem>();
                    groups[cat] = bucket;
                    groupOrder.Add(cat);
                }
                bucket.Add(filtered[i]);
            }

            for (int g = 0; g < groupOrder.Count; g++)
            {
                string cat = groupOrder[g];
                var bucket = groups[cat];
                bool isCollapsed = collapsed.Contains(cat);

                var headerBtn = new UIButton
                {
                    Class = "flex w-full items-center gap-1.5 bg-surface-muted/60 px-3 py-1.5 text-left text-[11px] font-semibold uppercase tracking-wide text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                    OnClick = _ => ToggleCategory(cat),
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.ChevronRight, ArcParts.Cn("size-3.5 arc-chevron pointer-events-none", !isCollapsed ? "rotate-90" : null)),
                        new UIText(cat) { Class = "flex-1 truncate" },
                        new UIText(bucket.Count.ToString(CultureInfo.InvariantCulture)) { Class = "text-[10px] font-medium tabular-nums text-muted" },
                    ],
                };
                headerBtn.Attributes["type"] = "button";
                headerBtn.Attributes["aria-expanded"] = !isCollapsed ? "true" : "false";
                headerBtn.Attributes["data-slot"] = "arc-property-grid-category";
                headerBtn.Attributes["data-category"] = cat;
                bodyNodes.Add(headerBtn);

                if (!isCollapsed)
                {
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        bodyNodes.Add(RenderRow(bucket[i], overrides, selectedItem));
                    }
                }
            }
        }
        else
        {
            for (int i = 0; i < filtered.Count; i++)
            {
                bodyNodes.Add(RenderRow(filtered[i], overrides, selectedItem));
            }
        }

        rootChildren.Add(new Div { Class = "flex flex-col divide-y divide-border-subtle", Children = bodyNodes });

        if (ShowDescription && selectedItem is not null)
        {
            var descBox = new Div
            {
                Class = "flex flex-col gap-0.5 border-t border-border bg-surface-muted/40 px-3 py-2.5",
                Children =
                [
                    new UIText(selectedItem.Label) { Class = "text-xs font-semibold text-foreground" },
                    new UIText(string.IsNullOrWhiteSpace(selectedItem.Description) ? "No description available." : selectedItem.Description)
                    {
                        Class = "text-xs leading-relaxed text-secondary",
                    },
                ],
            };
            descBox.Attributes["data-slot"] = "arc-property-grid-description";
            rootChildren.Add(descBox);
        }

        return ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-property-grid",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    private Node RenderRow(
        PropertyGridItem item,
        Dictionary<string, object?> overrides,
        PropertyGridItem? selectedItem)
    {
        object? currentVal = overrides.TryGetValue(item.Key, out var custom) ? custom : item.Value;
        bool isSelected = selectedItem is not null && string.Equals(selectedItem.Key, item.Key, StringComparison.Ordinal);
        bool isReadOnly = ReadOnly || item.ReadOnly || item.Kind == PropertyGridKind.ReadOnly;
        bool canReset = !isReadOnly && item.DefaultValue is not null && !Equals(currentVal, item.DefaultValue);
        string key = item.Key;

        var labelChildren = new NodeList(2)
        {
            new UIText(item.Label) { Class = "truncate text-xs font-medium text-foreground" },
        };
        if (canReset)
        {
            var resetBtn = new UIButton
            {
                Class = "inline-flex size-5 shrink-0 items-center justify-center rounded text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = e =>
                {
                    e.StopPropagation();
                    SetValue(key, item.DefaultValue);
                },
                Children = [ArcParts.Glyph(ArcIcons.RotateCcw, "size-3 pointer-events-none")],
            };
            resetBtn.Attributes["type"] = "button";
            resetBtn.Attributes["aria-label"] = "Reset " + item.Label;
            resetBtn.Attributes["data-slot"] = "arc-property-grid-reset";
            labelChildren.Add(resetBtn);
        }

        Node editor = BuildEditor(item, currentVal, isReadOnly);

        var row = new Div
        {
            Key = item.Key,
            Class = ArcParts.Cn(
                "flex w-full items-center gap-3 px-3 py-2 transition-colors",
                isSelected ? "bg-accent-subtle/50" : "hover:bg-surface-muted/40"),
            OnClick = _ => SelectProperty(key),
            Children =
            [
                new Div { Class = "flex w-[42%] min-w-[110px] shrink-0 items-center justify-between gap-1", Children = labelChildren },
                new Div { Class = "flex min-w-0 flex-1 items-center justify-end gap-2", Children = [editor] },
            ],
        };
        row.Attributes["data-slot"] = "arc-property-grid-row";
        row.Attributes["data-key"] = item.Key;
        if (isSelected) row.Attributes["data-selected"] = "true";
        return row;
    }

    private Node BuildEditor(PropertyGridItem item, object? value, bool isReadOnly)
    {
        string key = item.Key;
        switch (item.Kind)
        {
            case PropertyGridKind.Boolean:
            {
                bool on = value is bool b && b;
                var toggle = new UIButton
                {
                    Disabled = isReadOnly,
                    Role = Role.Switch,
                    Class = ArcParts.Cn(
                        "relative inline-flex h-5 w-9 shrink-0 items-center rounded-pill border border-transparent transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50",
                        on ? "bg-control-on" : "bg-control-track"),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        SelectProperty(key);
                        SetValue(key, !on);
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "size-4 rounded-pill bg-control-thumb shadow-thumb transition-transform",
                            Style = on ? "transform: translateX(16px);" : "transform: translateX(2px);",
                        },
                    ],
                };
                toggle.Attributes["type"] = "button";
                toggle.Attributes["aria-checked"] = on ? "true" : "false";
                toggle.Attributes["aria-label"] = item.Label;
                toggle.Attributes["data-slot"] = "arc-property-editor-bool";
                return toggle;
            }

            case PropertyGridKind.Choice when item.Choices is { Count: > 0 }:
            {
                string currentStr = Convert.ToString(value, CultureInfo.InvariantCulture) ?? item.Choices[0];
                var pills = new NodeList(item.Choices.Count);
                for (int i = 0; i < item.Choices.Count; i++)
                {
                    string choice = item.Choices[i];
                    bool active = string.Equals(choice, currentStr, StringComparison.OrdinalIgnoreCase);
                    var btn = new UIButton(choice)
                    {
                        Disabled = isReadOnly,
                        Class = ArcParts.Cn(
                            "inline-flex h-6 items-center rounded-control px-2 text-[11px] font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50",
                            active
                                ? "bg-accent text-accent-foreground"
                                : "bg-surface-muted text-secondary hover:text-foreground"),
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            SelectProperty(key);
                            SetValue(key, choice);
                        },
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["data-slot"] = "arc-property-editor-choice";
                    pills.Add(btn);
                }
                return new Div { Class = "flex flex-wrap items-center justify-end gap-1", Children = pills };
            }

            case PropertyGridKind.Number:
            {
                double num = ConvertToDouble(value, item.Min);
                double step = item.Step > 0 ? item.Step : 1.0;
                var dec = new UIButton("−")
                {
                    Disabled = isReadOnly,
                    Class = "inline-flex size-6 items-center justify-center rounded-control border border-border bg-surface text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-40",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        SelectProperty(key);
                        SetValue(key, Math.Clamp(num - step, item.Min, item.Max));
                    },
                };
                dec.Attributes["type"] = "button";
                dec.Attributes["aria-label"] = "Decrease " + item.Label;

                var inc = new UIButton("+")
                {
                    Disabled = isReadOnly,
                    Class = "inline-flex size-6 items-center justify-center rounded-control border border-border bg-surface text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-40",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        SelectProperty(key);
                        SetValue(key, Math.Clamp(num + step, item.Min, item.Max));
                    },
                };
                inc.Attributes["type"] = "button";
                inc.Attributes["aria-label"] = "Increase " + item.Label;

                var input = new UIInput
                {
                    Disabled = isReadOnly,
                    Value = num.ToString("0.###", CultureInfo.InvariantCulture),
                    Class = "h-7 w-20 rounded-control border border-border bg-surface px-2 text-right text-xs tabular-nums text-foreground outline-none focus:border-accent",
                    OnInput = e =>
                    {
                        if (double.TryParse(e.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) && double.IsFinite(parsed))
                        {
                            SetValue(key, Math.Clamp(parsed, item.Min, item.Max));
                        }
                    },
                };
                input.Attributes["data-slot"] = "arc-property-editor-number";

                var group = new NodeList(4) { dec, input, inc };
                if (!string.IsNullOrEmpty(item.Unit))
                {
                    group.Add(new UIText(item.Unit) { Class = "text-[11px] text-muted" });
                }
                return new Div { Class = "flex items-center gap-1", Children = group };
            }

            case PropertyGridKind.Slider:
            {
                double num = Math.Clamp(ConvertToDouble(value, item.Min), item.Min, item.Max);
                return new Div
                {
                    Class = "flex w-full max-w-[180px] items-center gap-2",
                    Children =
                    [
                        new Slider
                        {
                            Value = num,
                            Min = item.Min,
                            Max = item.Max,
                            Step = item.Step > 0 ? item.Step : 1,
                            Disabled = isReadOnly,
                            ValueChanged = v => SetValue(key, v),
                        },
                        new UIText(num.ToString("0.#", CultureInfo.InvariantCulture) + (item.Unit ?? ""))
                        {
                            Class = "min-w-[2.5rem] text-right text-[11px] font-medium tabular-nums text-secondary",
                        },
                    ],
                };
            }

            case PropertyGridKind.Color:
            {
                string hex = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "#3B82F6";
                var swatch = new Div
                {
                    Class = "size-5 shrink-0 rounded-control border border-border-strong",
                    Style = "background-color: " + hex + ";",
                };
                var input = new UIInput
                {
                    Disabled = isReadOnly,
                    Value = hex,
                    Class = "h-7 w-24 rounded-control border border-border bg-surface px-2 font-mono text-xs text-foreground outline-none focus:border-accent",
                    OnInput = e => SetValue(key, e.Value ?? ""),
                };
                input.Attributes["data-slot"] = "arc-property-editor-color";
                return new Div { Class = "flex items-center gap-1.5", Children = [swatch, input] };
            }

            case PropertyGridKind.ReadOnly:
            {
                string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "—";
                return new UIText(text) { Class = "truncate text-xs tabular-nums text-secondary" };
            }

            default:
            {
                string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                var input = new UIInput
                {
                    Disabled = isReadOnly,
                    Value = text,
                    Class = "h-7 w-full max-w-[200px] rounded-control border border-border bg-surface px-2 text-xs text-foreground outline-none focus:border-accent disabled:opacity-50",
                    OnInput = e => SetValue(key, e.Value ?? ""),
                };
                input.Attributes["data-slot"] = "arc-property-editor-text";
                return input;
            }
        }
    }

    private void SetValue(string key, object? val)
    {
        var next = new Dictionary<string, object?>(_overrides.Peek(), StringComparer.Ordinal)
        {
            [key] = val,
        };
        _overrides.Value = next;
        PropertyChanged?.Invoke(key, val);
    }

    private void SelectProperty(string key)
    {
        if (SelectedKey is null)
        {
            _selectedKey.Value = key;
        }
        SelectedKeyChanged?.Invoke(key);
    }

    private void ToggleCategory(string category)
    {
        var next = new HashSet<string>(_collapsedCategories.Peek(), StringComparer.OrdinalIgnoreCase);
        if (!next.Add(category)) next.Remove(category);
        _collapsedCategories.Value = next;
    }

    private static double ConvertToDouble(object? value, double fallback) => value switch
    {
        double d when double.IsFinite(d) => d,
        float f when float.IsFinite(f) => f,
        int i => i,
        long l => l,
        decimal m => (double)m,
        string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) => parsed,
        _ => fallback,
    };
}
