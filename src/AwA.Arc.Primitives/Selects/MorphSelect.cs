using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>When <see cref="MorphSelect"/> displays an inline search input.</summary>
public enum MorphSelectSearchMode
{
    /// <summary>Automatically shows search when there are more than 8 options.</summary>
    Auto,
    On,
    Off,
}

/// <summary>Which edge of the <see cref="MorphSelect"/> trigger stays anchored as the surface expands.</summary>
public enum MorphSelectAlignment
{
    Start,
    End,
}

/// <summary>Option descriptor for <see cref="MorphSelect"/>.</summary>
public sealed record MorphSelectOption(
    string Value,
    string Label,
    string? Group = null,
    string? Meta = null,
    SvgDocument? Icon = null,
    bool IsEnabled = true);

/// <summary>
/// Arc morph select: a compact trigger that morphs smoothly into a floating option surface with grouped sections,
/// icons, trailing metadata, automatic search for long lists, and keyboard navigation.
/// </summary>
public sealed partial class MorphSelect : Component
{
    private const string PanelClass =
        "z-50 overflow-hidden rounded-[22px] border border-border bg-surface-raised text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private State<bool> _open => field ??= new(false);
    private State<string> _query => field ??= new("");
    private Ref<Element> _searchRef => field ??= new();
    private ArcListHighlight _highlight => field ??= new();
    private List<Ref<Element>> _itemRefs => field ??= new();
    private int _activeIndex;
    private int _renderedItemCount;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Selectable options (may include <see cref="MorphSelectOption.Group"/> and <see cref="MorphSelectOption.Meta"/>).</summary>
    public IReadOnlyList<MorphSelectOption> Options { get; set; } = Array.Empty<MorphSelectOption>();

    /// <summary>Controlled selected option value.</summary>
    public string? Value { get; set; }

    /// <summary>Initial selected value when uncontrolled.</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Callback invoked when the selected value changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Optional label shown above the trigger.</summary>
    public string? Label { get; set; }

    /// <summary>Placeholder shown when nothing is selected.</summary>
    public string Placeholder { get; set; } = "Select";

    /// <summary>Controls whether a search input appears inside the expanded surface (default Auto: &gt; 8 options).</summary>
    public MorphSelectSearchMode SearchMode { get; set; } = MorphSelectSearchMode.Auto;

    /// <summary>Placeholder for the search input.</summary>
    public string SearchPlaceholder { get; set; } = "Search...";

    /// <summary>Width of the expanded surface in pixels (default 272).</summary>
    public double PanelWidth { get; set; } = 272;

    /// <summary>Alignment edge of the expanded surface.</summary>
    public MorphSelectAlignment PanelAlignment { get; set; } = MorphSelectAlignment.Start;

    /// <summary>Trigger size preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the trigger.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        var options = Options ?? Array.Empty<MorphSelectOption>();
        string current = _value.Sync(Value is not null, Value ?? "", DefaultValue, ValueChanged);
        bool open = !Disabled && _open.Value;
        string query = _query.Value;

        MorphSelectOption? selected = null;
        for (int i = 0; i < options.Count; i++)
        {
            if (string.Equals(options[i].Value, current, StringComparison.Ordinal))
            {
                selected = options[i];
                break;
            }
        }

        bool showSearch = SearchMode == MorphSelectSearchMode.On ||
                          (SearchMode == MorphSelectSearchMode.Auto && options.Count > 8);

        var filtered = open ? FilterOptions(options, query) : new List<MorphSelectOption>(0);
        int activeIndex = filtered.Count == 0 ? -1 : Math.Clamp(_activeIndex, 0, filtered.Count - 1);
        _activeIndex = activeIndex;

        UseEffect(() =>
        {
            if (open)
            {
                if (showSearch) _searchRef.Current?.Focus();
                Root?.RequestAfterLayout(SyncHighlightToActive);
            }
            else
            {
                _highlight.Reset();
            }
            return null;
        }, open, showSearch, query, filtered.Count);

        var valueContent = new Div { Class = "flex min-w-0 items-center gap-2" };
        if (selected is not null)
        {
            if (selected.Icon is not null)
            {
                valueContent.Children.Add(ArcParts.Glyph(selected.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
            }
            valueContent.Children.Add(new ArcBlurSwap
            {
                ContentKey = selected.Value,
                Mode = ArcSwapMode.BlurSwap,
                Content = new UIText(selected.Label) { Class = "truncate text-foreground font-medium" },
            });
        }
        else
        {
            valueContent.Children.Add(new UIText(Placeholder) { Class = "truncate text-muted" });
        }

        var trigger = ArcParts.Style(
            new UIButton
            {
                Disabled = Disabled,
                Role = Role.ComboBox,
                OnClick = _ =>
                {
                    if (Disabled) return;
                    if (!open) OpenPanel(options, current);
                    else ClosePanel();
                },
                OnKeyDown = e =>
                {
                    if (Disabled) return;
                    if (!open && (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal) ||
                                  string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)))
                    {
                        e.PreventDefault();
                        OpenPanel(options, current);
                    }
                },
                Children =
                [
                    valueContent,
                    ArcParts.Glyph(
                        ArcIcons.ChevronsUpDown,
                        "size-4 shrink-0 text-muted pointer-events-none"),
                ],
            },
            "arc-morph-select-trigger",
            ArcParts.Cn(
                "inline-flex w-fit min-w-[160px] items-center justify-between gap-2.5 rounded-control border border-border bg-surface text-left shadow-resting " +
                "transition-[border-color,background-color,box-shadow] hover:border-border-strong hover:bg-surface-muted outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-50",
                ArcParts.SizeInputHeightClass(Size)),
            Class,
            Rest);
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-haspopup"] = "listbox";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["data-state"] = open ? "open" : "closed";

        var popupChildren = new NodeList();
        _renderedItemCount = open ? filtered.Count : 0;
        if (open)
        {
            if (showSearch)
            {
                var searchInput = new UIInput
                {
                    Ref = _searchRef,
                    Value = query,
                    Placeholder = SearchPlaceholder,
                    Class = "h-9 min-w-0 flex-1 border-0 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
                    OnInput = e =>
                    {
                        _activeIndex = 0;
                        _query.Value = e.Value;
                    },
                    OnKeyDown = e => HandleKeyDown(e, filtered),
                };
                searchInput.Attributes["data-slot"] = "arc-morph-select-search";
                popupChildren.Add(new Div
                {
                    Class = "flex items-center gap-2 border-b border-border px-3 py-1",
                    Children = [ArcParts.Glyph(ArcIcons.Search, "size-4 shrink-0 text-muted pointer-events-none"), searchInput],
                });
            }

            var list = new Div
            {
                Ref = _highlight.ContainerRef,
                Role = Role.ListBox,
                TabIndex = -1,
                Class = "relative isolate flex max-h-[296px] flex-col gap-0.5 overflow-y-auto overscroll-contain p-1.5 outline-none",
                OnKeyDown = e => HandleKeyDown(e, filtered),
            };
            list.Attributes["data-slot"] = "arc-morph-select-list";

            if (filtered.Count == 0)
            {
                list.Children.Add(new UIText("No matching options.") { Class = "py-6 text-center text-sm text-muted" });
            }
            else
            {
                for (int i = 0; i < _itemRefs.Count; i++)
                {
                    _itemRefs[i].Current?.SetAttributeOverride("data-highlighted", null);
                }
                while (_itemRefs.Count < filtered.Count)
                {
                    _itemRefs.Add(new Ref<Element>());
                }

                list.Children.Add(_highlight.BuildGlider("rounded-[12px]"));

                // Preserve group order of first appearance
                var groupOrder = new List<string>();
                var groups = new Dictionary<string, List<(MorphSelectOption Opt, int FlatIndex)>>(StringComparer.Ordinal);
                for (int i = 0; i < filtered.Count; i++)
                {
                    string grp = filtered[i].Group ?? "";
                    if (!groups.TryGetValue(grp, out var bucket))
                    {
                        bucket = new List<(MorphSelectOption, int)>();
                        groups[grp] = bucket;
                        groupOrder.Add(grp);
                    }
                    bucket.Add((filtered[i], i));
                }

                for (int g = 0; g < groupOrder.Count; g++)
                {
                    string groupName = groupOrder[g];
                    if (groupName.Length > 0)
                    {
                        list.Children.Add(new UIText(groupName)
                        {
                            Class = ArcParts.Cn(
                                "relative z-10 px-2.5 pb-1 text-[11px] font-medium uppercase tracking-wider text-muted select-none",
                                g > 0 ? "pt-2.5" : "pt-1"),
                        });
                    }

                    var bucket = groups[groupName];
                    for (int j = 0; j < bucket.Count; j++)
                    {
                        var (opt, flatIdx) = bucket[j];
                        bool isSelected = string.Equals(opt.Value, current, StringComparison.Ordinal);
                        bool isHighlighted = flatIdx == activeIndex && opt.IsEnabled;

                        var rowChildren = new NodeList();
                        if (opt.Icon is not null)
                        {
                            rowChildren.Add(ArcParts.Glyph(opt.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
                        }
                        rowChildren.Add(new UIText(opt.Label) { Class = "min-w-0 flex-1 truncate text-sm font-medium text-foreground" });
                        if (!string.IsNullOrEmpty(opt.Meta))
                        {
                            rowChildren.Add(new UIText(opt.Meta) { Class = "shrink-0 text-xs text-muted" });
                        }
                        if (isSelected)
                        {
                            rowChildren.Add(ArcParts.Glyph(ArcIcons.Check, "size-4 shrink-0 text-accent pointer-events-none"));
                        }

                        int capturedIdx = flatIdx;
                        var capturedOpt = opt;
                        var btn = new UIButton
                        {
                            Key = opt.Value,
                            Ref = _itemRefs[flatIdx],
                            Role = Role.Option,
                            Disabled = !opt.IsEnabled,
                            Class = ArcParts.Cn(
                                "relative z-10 flex w-full min-h-[36px] items-center gap-2.5 rounded-[12px] px-2.5 py-1.5 text-left transition-colors outline-none select-none cursor-pointer " +
                                "disabled:pointer-events-none disabled:opacity-45",
                                isSelected ? "bg-accent-subtle/60" : null),
                            OnPointerEnter = _ =>
                            {
                                if (capturedOpt.IsEnabled) SetActiveIndex(capturedIdx);
                            },
                            OnClick = _ => SelectOption(capturedOpt),
                            Children = rowChildren,
                        };
                        btn.Attributes["type"] = "button";
                        btn.Attributes["data-slot"] = "arc-morph-select-option";
                        btn.Attributes["aria-selected"] = isSelected ? "true" : "false";
                        btn.Attributes["data-highlighted"] = isHighlighted ? "true" : "false";
                        list.Children.Add(btn);
                    }
                }
            }

            popupChildren.Add(list);
        }

        double width = double.IsFinite(PanelWidth) && PanelWidth > 160 ? PanelWidth : 272;
        var contentAttrs = new AttributeDictionary { ["data-slot"] = "arc-morph-select-content" };

        var popover = new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next =>
            {
                if (Disabled) return;
                if (next) OpenPanel(options, current);
                else ClosePanel();
            },
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [trigger] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PanelAlignment == MorphSelectAlignment.End ? PopperAlign.End : PopperAlign.Start,
                            SideOffset = 4,
                            Class = PanelClass,
                            Style = "min-width: " + width.ToString("0.##", CultureInfo.InvariantCulture) + "px;",
                            Attributes = contentAttrs,
                            OnOpenAutoFocus = e =>
                            {
                                e.PreventDefault();
                                if (showSearch) _searchRef.Current?.Focus();
                                else _highlight.ContainerRef.Current?.Focus();
                            },
                            Children = popupChildren,
                        },
                    ],
                },
            ],
        };

        if (string.IsNullOrEmpty(Label))
        {
            return popover;
        }

        return new Div
        {
            Class = "inline-flex flex-col gap-1.5",
            Children =
            [
                new UIText(Label) { Class = "text-[13px] font-medium text-foreground select-none" },
                popover,
            ],
        };
    }

    private void OpenPanel(IReadOnlyList<MorphSelectOption> options, string current)
    {
        _query.Value = "";
        int idx = 0;
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i].IsEnabled && string.Equals(options[i].Value, current, StringComparison.Ordinal))
            {
                idx = i;
                break;
            }
        }
        _activeIndex = idx;
        _open.Value = true;
    }

    private void ClosePanel()
    {
        _open.Value = false;
        _query.Value = "";
    }

    private void SetActiveIndex(int nextIndex)
    {
        if (nextIndex != _activeIndex)
        {
            if ((uint)_activeIndex < (uint)_renderedItemCount)
            {
                _itemRefs[_activeIndex].Current?.SetAttributeOverride("data-highlighted", "false");
            }
            _activeIndex = nextIndex;
            if ((uint)_activeIndex < (uint)_renderedItemCount)
            {
                _itemRefs[_activeIndex].Current?.SetAttributeOverride("data-highlighted", "true");
            }
        }

        if ((uint)_activeIndex < (uint)_renderedItemCount)
        {
            _highlight.MoveTo(_itemRefs[_activeIndex].Current, isScrollable: true);
        }
        else
        {
            _highlight.Hide();
        }
    }

    private void SyncHighlightToActive()
    {
        if (!IsMounted || !_open.Peek()) return;
        if ((uint)_activeIndex < (uint)_renderedItemCount)
        {
            _highlight.MoveTo(_itemRefs[_activeIndex].Current, isScrollable: true);
        }
        else
        {
            _highlight.Hide();
        }
    }

    private void SelectOption(MorphSelectOption opt)
    {
        if (!opt.IsEnabled) return;
        _value.Set(opt.Value);
        ClosePanel();
    }

    private void HandleKeyDown(KeyEvent e, List<MorphSelectOption> filtered)
    {
        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                if (filtered.Count > 0) SetActiveIndex(StepEnabled(filtered, _activeIndex, 1));
                break;
            case "ArrowUp":
                e.PreventDefault();
                if (filtered.Count > 0) SetActiveIndex(StepEnabled(filtered, _activeIndex, -1));
                break;
            case "Home":
                e.PreventDefault();
                if (filtered.Count > 0) SetActiveIndex(0);
                break;
            case "End":
                e.PreventDefault();
                if (filtered.Count > 0) SetActiveIndex(filtered.Count - 1);
                break;
            case "Enter":
                e.PreventDefault();
                if ((uint)_activeIndex < (uint)filtered.Count && filtered[_activeIndex].IsEnabled)
                {
                    SelectOption(filtered[_activeIndex]);
                }
                break;
            case "Escape":
                e.PreventDefault();
                ClosePanel();
                break;
        }
    }

    private static List<MorphSelectOption> FilterOptions(IReadOnlyList<MorphSelectOption> options, string query)
    {
        string trimmed = query.Trim();
        var list = new List<MorphSelectOption>(options.Count);
        for (int i = 0; i < options.Count; i++)
        {
            var o = options[i];
            if (trimmed.Length == 0 ||
                o.Label.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                o.Value.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                (o.Group is not null && o.Group.Contains(trimmed, StringComparison.OrdinalIgnoreCase)) ||
                (o.Meta is not null && o.Meta.Contains(trimmed, StringComparison.OrdinalIgnoreCase)))
            {
                list.Add(o);
            }
        }
        return list;
    }

    private static int StepEnabled(List<MorphSelectOption> list, int start, int delta)
    {
        int count = list.Count;
        if (count == 0) return -1;
        int cur = Math.Clamp(start, 0, count - 1);
        for (int s = 1; s <= count; s++)
        {
            int idx = (cur + delta * s) % count;
            if (idx < 0) idx += count;
            if (list[idx].IsEnabled) return idx;
        }
        return cur;
    }
}
