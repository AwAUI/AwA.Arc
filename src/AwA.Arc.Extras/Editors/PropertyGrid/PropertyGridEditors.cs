using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Context passed to <see cref="PropertyGrid.CustomEditor"/> when rendering a custom inline editor.</summary>
public sealed record PropertyGridEditorContext(
    PropertyGridItem Item,
    object? Value,
    bool IsReadOnly,
    bool IsModified,
    Action<object?> SetValue,
    Action ResetValue);

/// <summary>
/// Built-in typed inline editors for <see cref="PropertyGrid"/> (Text, Number, Boolean, Choice, SearchableChoice,
/// Color, Slider, Date, DateTime, Flags, FilePath, List, ReadOnly) plus custom editor factory dispatch.
/// 100% NativeAOT-safe with zero runtime reflection.
/// </summary>
internal static class PropertyGridEditors
{
    internal sealed class EditorUiState
    {
        public string? OpenDropdownKey { get; set; }
        public string DropdownQuery { get; set; } = "";
        public string NewListItemDraft { get; set; } = "";
        public string? NewListItemKey { get; set; }
    }

    public static string TypeDisplayName(PropertyGridItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.TypeName))
        {
            return item.TypeName;
        }
        return item.Kind switch
        {
            PropertyGridKind.Boolean => "Boolean",
            PropertyGridKind.Number => string.IsNullOrEmpty(item.Unit) ? "Number" : "Number (" + item.Unit + ")",
            PropertyGridKind.Slider => string.IsNullOrEmpty(item.Unit) ? "Range" : "Range (" + item.Unit + ")",
            PropertyGridKind.Choice => "Enum",
            PropertyGridKind.SearchableChoice => "Enum",
            PropertyGridKind.Color => "Color",
            PropertyGridKind.Date => "Date",
            PropertyGridKind.DateTime => "DateTime",
            PropertyGridKind.Flags => "Flags",
            PropertyGridKind.FilePath => "FilePath",
            PropertyGridKind.List => "List",
            PropertyGridKind.ReadOnly => "ReadOnly",
            _ => "String",
        };
    }

    public static Node Build(
        PropertyGridItem item,
        object? value,
        bool isReadOnly,
        bool isModified,
        bool isInvalid,
        bool isCompact,
        ArcMotionLevel motion,
        EditorUiState uiState,
        Action refreshUi,
        Func<PropertyGridEditorContext, Node?>? customEditorFactory,
        Action<PropertyGridItem, Action<string>>? onBrowseFile,
        Action<string> selectProperty,
        Action<string, object?> setValue,
        Action<string> resetProperty)
    {
        string key = item.Key;

        if (customEditorFactory is not null)
        {
            var ctx = new PropertyGridEditorContext(
                item,
                value,
                isReadOnly,
                isModified,
                next => setValue(key, next),
                () => resetProperty(key));
            var custom = customEditorFactory(ctx);
            if (custom is not null)
            {
                var wrapper = new Div
                {
                    Class = "flex min-w-0 flex-1 items-center justify-end",
                    Children = [custom],
                };
                wrapper.Attributes["data-slot"] = "arc-property-editor-custom";
                return wrapper;
            }
        }

        string inputHeight = isCompact ? "h-6" : "h-7";
        string stepBtnSize = isCompact ? "size-5" : "size-6";
        string transitionCls = motion == ArcMotionLevel.Off ? "" : "transition-colors";
        string thumbTransitionCls = motion == ArcMotionLevel.Full ? "transition-transform duration-150" : "";
        string borderCls = isInvalid
            ? "border-danger focus:border-danger focus:ring-danger/30"
            : "border-border focus:border-accent focus:ring-focus-ring";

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
                        "relative inline-flex h-5 w-9 shrink-0 items-center rounded-pill border border-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50",
                        transitionCls,
                        on ? "bg-control-on" : "bg-control-track"),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        selectProperty(key);
                        setValue(key, !on);
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = ArcParts.Cn("size-4 rounded-pill bg-control-thumb shadow-thumb", thumbTransitionCls),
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

            case PropertyGridKind.SearchableChoice when item.Choices is { Count: > 0 }:
            case PropertyGridKind.Choice when item.Choices is { Count: > 6 }:
                return BuildSearchableChoice(item, value, isReadOnly, inputHeight, borderCls, transitionCls, uiState, refreshUi, selectProperty, setValue);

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
                        Key = key + "-choice-" + i.ToString(CultureInfo.InvariantCulture),
                        Disabled = isReadOnly,
                        Class = ArcParts.Cn(
                            "inline-flex items-center rounded-control px-2 text-[11px] font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50",
                            isCompact ? "h-5" : "h-6",
                            transitionCls,
                            active
                                ? "bg-accent text-accent-foreground shadow-resting"
                                : "bg-surface-muted text-secondary hover:text-foreground"),
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            selectProperty(key);
                            setValue(key, choice);
                        },
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["aria-pressed"] = active ? "true" : "false";
                    btn.Attributes["data-slot"] = "arc-property-editor-choice";
                    pills.Add(btn);
                }
                return new Div { Class = "flex flex-wrap items-center justify-end gap-1", Children = pills };
            }

            case PropertyGridKind.Number:
            {
                double num = PropertyGridProjectionEngine.ConvertToDouble(value, item.Min);
                double step = item.Step > 0 ? item.Step : 1.0;

                var dec = new UIButton("−")
                {
                    Disabled = isReadOnly || num <= item.Min,
                    Class = ArcParts.Cn(
                        "inline-flex items-center justify-center rounded-control border border-border bg-surface text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-40",
                        stepBtnSize,
                        transitionCls),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        selectProperty(key);
                        setValue(key, Math.Clamp(num - step, item.Min, item.Max));
                    },
                };
                dec.Attributes["type"] = "button";
                dec.Attributes["aria-label"] = "Decrease " + item.Label;
                dec.Attributes["data-slot"] = "arc-property-editor-number-dec";

                var inc = new UIButton("+")
                {
                    Disabled = isReadOnly || num >= item.Max,
                    Class = ArcParts.Cn(
                        "inline-flex items-center justify-center rounded-control border border-border bg-surface text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-40",
                        stepBtnSize,
                        transitionCls),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        selectProperty(key);
                        setValue(key, Math.Clamp(num + step, item.Min, item.Max));
                    },
                };
                inc.Attributes["type"] = "button";
                inc.Attributes["aria-label"] = "Increase " + item.Label;
                inc.Attributes["data-slot"] = "arc-property-editor-number-inc";

                var input = new UIInput
                {
                    Disabled = isReadOnly,
                    Value = num.ToString("0.###", CultureInfo.InvariantCulture),
                    Class = ArcParts.Cn(
                        "w-20 rounded-control border bg-surface px-2 text-right text-xs tabular-nums text-foreground outline-none focus:ring-2 disabled:opacity-50",
                        borderCls,
                        inputHeight),
                    OnInput = e =>
                    {
                        if (double.TryParse(e.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) && double.IsFinite(parsed))
                        {
                            setValue(key, Math.Clamp(parsed, item.Min, item.Max));
                        }
                    },
                };
                input.Attributes["aria-label"] = item.Label;
                input.Attributes["data-slot"] = "arc-property-editor-number";
                if (isInvalid) input.Attributes["aria-invalid"] = "true";

                var group = new NodeList(4) { dec, input, inc };
                if (!string.IsNullOrEmpty(item.Unit))
                {
                    group.Add(new UIText(item.Unit) { Class = "text-[11px] text-muted select-none" });
                }
                return new Div { Class = "flex items-center gap-1", Children = group };
            }

            case PropertyGridKind.Slider:
            {
                double num = Math.Clamp(PropertyGridProjectionEngine.ConvertToDouble(value, item.Min), item.Min, item.Max);
                var sliderWrap = new Div
                {
                    Class = "flex w-full max-w-[196px] items-center gap-2",
                    Children =
                    [
                        new Slider
                        {
                            Key = key + "-slider",
                            Value = num,
                            Min = item.Min,
                            Max = item.Max,
                            Step = item.Step > 0 ? item.Step : 1,
                            Disabled = isReadOnly,
                            ValueChanged = v => setValue(key, v),
                        },
                        new UIText(num.ToString("0.#", CultureInfo.InvariantCulture) + (item.Unit ?? ""))
                        {
                            Class = "min-w-[2.75rem] text-right text-[11px] font-medium tabular-nums text-secondary",
                        },
                    ],
                };
                sliderWrap.Attributes["data-slot"] = "arc-property-editor-slider";
                return sliderWrap;
            }

            case PropertyGridKind.Color:
            {
                string hex = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "#3B82F6";
                var swatch = new Div
                {
                    Class = ArcParts.Cn(
                        "shrink-0 rounded-control border border-border-strong shadow-resting",
                        isCompact ? "size-4" : "size-5"),
                    Style = "background-color: " + SanitizeCssColor(hex) + ";",
                };
                swatch.Attributes["data-slot"] = "arc-property-editor-color-swatch";

                var input = new UIInput
                {
                    Disabled = isReadOnly,
                    Value = hex,
                    Class = ArcParts.Cn(
                        "w-24 rounded-control border bg-surface px-2 font-mono text-xs text-foreground outline-none focus:ring-2 disabled:opacity-50",
                        borderCls,
                        inputHeight),
                    OnInput = e => setValue(key, e.Value ?? ""),
                };
                input.Attributes["aria-label"] = item.Label;
                input.Attributes["data-slot"] = "arc-property-editor-color";
                if (isInvalid) input.Attributes["aria-invalid"] = "true";
                return new Div { Class = "flex items-center gap-1.5", Children = [swatch, input] };
            }

            case PropertyGridKind.Date:
                return BuildDateEditor(item, value, isDateTime: false, isReadOnly, inputHeight, borderCls, isInvalid, selectProperty, setValue);

            case PropertyGridKind.DateTime:
                return BuildDateEditor(item, value, isDateTime: true, isReadOnly, inputHeight, borderCls, isInvalid, selectProperty, setValue);

            case PropertyGridKind.Flags:
                return BuildFlagsEditor(item, value, isReadOnly, isCompact, transitionCls, selectProperty, setValue);

            case PropertyGridKind.FilePath:
                return BuildFilePathEditor(item, value, isReadOnly, inputHeight, borderCls, isInvalid, onBrowseFile, selectProperty, setValue);

            case PropertyGridKind.List:
                return BuildListEditor(item, value, isReadOnly, inputHeight, isCompact, borderCls, uiState, refreshUi, selectProperty, setValue);

            case PropertyGridKind.ReadOnly:
            {
                string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "—";
                var ro = new UIText(text) { Class = "truncate text-xs tabular-nums text-secondary" };
                ro.Attributes["data-slot"] = "arc-property-editor-readonly";
                return ro;
            }

            default:
            {
                string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                var input = new UIInput
                {
                    Disabled = isReadOnly,
                    Value = text,
                    Class = ArcParts.Cn(
                        "w-full max-w-[216px] rounded-control border bg-surface px-2 text-xs text-foreground outline-none focus:ring-2 disabled:opacity-50",
                        borderCls,
                        inputHeight),
                    OnInput = e => setValue(key, e.Value ?? ""),
                };
                input.Attributes["aria-label"] = item.Label;
                input.Attributes["data-slot"] = "arc-property-editor-text";
                if (isInvalid) input.Attributes["aria-invalid"] = "true";
                return input;
            }
        }
    }

    private static Node BuildSearchableChoice(
        PropertyGridItem item,
        object? value,
        bool isReadOnly,
        string inputHeight,
        string borderCls,
        string transitionCls,
        EditorUiState uiState,
        Action refreshUi,
        Action<string> selectProperty,
        Action<string, object?> setValue)
    {
        string key = item.Key;
        var choices = item.Choices ?? Array.Empty<string>();
        string current = Convert.ToString(value, CultureInfo.InvariantCulture) ?? (choices.Count > 0 ? choices[0] : "");
        bool isOpen = string.Equals(uiState.OpenDropdownKey, key, StringComparison.Ordinal);

        var trigger = new UIButton
        {
            Disabled = isReadOnly,
            Role = Role.ComboBox,
            Class = ArcParts.Cn(
                "inline-flex w-full max-w-[216px] items-center justify-between gap-1.5 rounded-control border bg-surface px-2 text-xs text-foreground cursor-pointer outline-none focus:ring-2 disabled:opacity-50",
                borderCls,
                inputHeight,
                transitionCls),
            OnClick = e =>
            {
                e.StopPropagation();
                selectProperty(key);
                if (isOpen)
                {
                    uiState.OpenDropdownKey = null;
                    uiState.DropdownQuery = "";
                }
                else
                {
                    uiState.OpenDropdownKey = key;
                    uiState.DropdownQuery = "";
                }
                refreshUi();
            },
            Children =
            [
                new UIText(current) { Class = "truncate" },
                ArcParts.Glyph(isOpen ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3.5 shrink-0 text-muted pointer-events-none"),
            ],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-expanded"] = isOpen ? "true" : "false";
        trigger.Attributes["aria-label"] = item.Label;
        trigger.Attributes["data-slot"] = "arc-property-editor-searchable-choice";

        if (!isOpen)
        {
            return trigger;
        }

        string query = uiState.DropdownQuery.Trim();
        var options = new NodeList();
        for (int i = 0; i < choices.Count; i++)
        {
            string opt = choices[i];
            if (query.Length > 0 && !opt.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            bool selected = string.Equals(opt, current, StringComparison.OrdinalIgnoreCase);
            var optBtn = new UIButton(opt)
            {
                Key = key + "-opt-" + i.ToString(CultureInfo.InvariantCulture),
                Role = Role.Option,
                Class = ArcParts.Cn(
                    "flex w-full items-center justify-between rounded-[5px] px-2 py-1 text-left text-xs cursor-pointer outline-none focus-visible:ring-1 focus-visible:ring-focus-ring",
                    selected ? "bg-accent text-accent-foreground font-medium" : "text-foreground hover:bg-surface-muted"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    uiState.OpenDropdownKey = null;
                    uiState.DropdownQuery = "";
                    setValue(key, opt);
                },
            };
            optBtn.Attributes["type"] = "button";
            optBtn.Attributes["aria-selected"] = selected ? "true" : "false";
            optBtn.Attributes["data-slot"] = "arc-property-editor-choice-option";
            options.Add(optBtn);
        }

        if (options.Count == 0)
        {
            options.Add(new UIText("No matching options.") { Class = "px-2 py-1.5 text-[11px] text-muted" });
        }

        var filterInput = new UIInput
        {
            Value = uiState.DropdownQuery,
            Placeholder = "Filter options...",
            AriaLabel = "Filter " + item.Label + " options",
            Class = "h-6 w-full rounded-[5px] border border-border bg-surface-muted/50 px-2 text-[11px] text-foreground outline-none focus:border-accent",
            OnClick = e => e.StopPropagation(),
            OnInput = e =>
            {
                uiState.DropdownQuery = e.Value ?? "";
                refreshUi();
            },
            OnKeyDown = e =>
            {
                if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    uiState.OpenDropdownKey = null;
                    uiState.DropdownQuery = "";
                    refreshUi();
                }
            },
        };
        filterInput.Attributes["data-slot"] = "arc-property-editor-choice-search";

        var menu = new Div
        {
            Role = Role.ListBox,
            AriaLabel = item.Label + " options",
            Class = "flex max-h-40 flex-col gap-0.5 overflow-y-auto",
            Children = options,
        };

        var panel = new Div
        {
            Class = "flex w-full max-w-[216px] flex-col gap-1.5 rounded-control border border-border bg-surface-raised p-1.5 shadow-floating",
            Children = [filterInput, menu],
        };
        panel.Attributes["data-slot"] = "arc-property-editor-choice-menu";

        return new Div { Class = "flex w-full max-w-[216px] flex-col items-end gap-1", Children = [trigger, panel] };
    }

    private static Node BuildDateEditor(
        PropertyGridItem item,
        object? value,
        bool isDateTime,
        bool isReadOnly,
        string inputHeight,
        string borderCls,
        bool isInvalid,
        Action<string> selectProperty,
        Action<string, object?> setValue)
    {
        string key = item.Key;
        string text = FormatDateValue(value, isDateTime);
        string placeholder = isDateTime ? "YYYY-MM-DDTHH:mm" : "YYYY-MM-DD";

        var input = new UIInput
        {
            Disabled = isReadOnly,
            Value = text,
            Placeholder = placeholder,
            AriaLabel = item.Label,
            Class = ArcParts.Cn(
                "min-w-0 flex-1 rounded-control border bg-surface px-2 font-mono text-xs text-foreground outline-none focus:ring-2 disabled:opacity-50",
                borderCls,
                inputHeight),
            OnInput = e =>
            {
                selectProperty(key);
                string raw = e.Value ?? "";
                if (isDateTime)
                {
                    if (value is DateTime && DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt))
                        setValue(key, dt);
                    else if (value is DateTimeOffset && DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dto))
                        setValue(key, dto);
                    else
                        setValue(key, raw);
                }
                else
                {
                    if (value is DateOnly && DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dOnly))
                        setValue(key, dOnly);
                    else
                        setValue(key, raw);
                }
            },
        };
        input.Attributes["type"] = isDateTime ? "datetime-local" : "date";
        input.Attributes["data-slot"] = isDateTime ? "arc-property-editor-datetime" : "arc-property-editor-date";
        if (isInvalid) input.Attributes["aria-invalid"] = "true";

        var wrap = new Div
        {
            Class = "flex w-full max-w-[216px] items-center gap-1.5",
            Children =
            [
                ArcParts.Glyph(isDateTime ? ArcIcons.Clock : ArcIcons.Calendar, "size-3.5 shrink-0 text-muted pointer-events-none"),
                input,
            ],
        };
        return wrap;
    }

    private static Node BuildFlagsEditor(
        PropertyGridItem item,
        object? value,
        bool isReadOnly,
        bool isCompact,
        string transitionCls,
        Action<string> selectProperty,
        Action<string, object?> setValue)
    {
        string key = item.Key;
        var choices = item.Choices ?? Array.Empty<string>();
        var selectedSet = ParseFlagSet(value);
        bool returnList = value is IReadOnlyList<string>;

        var checks = new NodeList(choices.Count);
        for (int i = 0; i < choices.Count; i++)
        {
            string flag = choices[i];
            bool checkedState = selectedSet.Contains(flag);
            var btn = new UIButton
            {
                Key = key + "-flag-" + i.ToString(CultureInfo.InvariantCulture),
                Disabled = isReadOnly,
                Role = Role.CheckBox,
                Class = ArcParts.Cn(
                    "inline-flex items-center gap-1 rounded-control border px-2 text-[11px] font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50",
                    isCompact ? "h-5" : "h-6",
                    transitionCls,
                    checkedState
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    selectProperty(key);
                    var next = new List<string>(choices.Count);
                    for (int j = 0; j < choices.Count; j++)
                    {
                        string c = choices[j];
                        bool wasOn = selectedSet.Contains(c);
                        bool nowOn = string.Equals(c, flag, StringComparison.OrdinalIgnoreCase) ? !wasOn : wasOn;
                        if (nowOn) next.Add(c);
                    }
                    setValue(key, returnList ? next : string.Join(", ", next));
                },
                Children = checkedState
                    ? [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none"), new UIText(flag)]
                    : [new UIText(flag)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-checked"] = checkedState ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-property-editor-flag";
            btn.Attributes["data-flag"] = flag;
            checks.Add(btn);
        }

        var container = new Div
        {
            Role = Role.Group,
            AriaLabel = item.Label,
            Class = "flex flex-wrap items-center justify-end gap-1",
            Children = checks,
        };
        container.Attributes["data-slot"] = "arc-property-editor-flags";
        return container;
    }

    private static Node BuildFilePathEditor(
        PropertyGridItem item,
        object? value,
        bool isReadOnly,
        string inputHeight,
        string borderCls,
        bool isInvalid,
        Action<PropertyGridItem, Action<string>>? onBrowseFile,
        Action<string> selectProperty,
        Action<string, object?> setValue)
    {
        string key = item.Key;
        string path = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

        var input = new UIInput
        {
            Disabled = isReadOnly,
            Value = path,
            Placeholder = item.FileFilter ?? "Select file...",
            AriaLabel = item.Label,
            Class = ArcParts.Cn(
                "min-w-0 flex-1 rounded-control border bg-surface px-2 font-mono text-xs text-foreground outline-none focus:ring-2 disabled:opacity-50",
                borderCls,
                inputHeight),
            OnInput = e => setValue(key, e.Value ?? ""),
        };
        input.Attributes["data-slot"] = "arc-property-editor-filepath";
        if (isInvalid) input.Attributes["aria-invalid"] = "true";

        var browseBtn = ArcParts.IconButton(
            ArcIcons.FolderOpen,
            "Browse " + item.Label,
            e =>
            {
                e.StopPropagation();
                selectProperty(key);
                if (item.OnBrowse is not null)
                {
                    string? picked = item.OnBrowse(path);
                    if (picked is not null)
                    {
                        setValue(key, picked);
                    }
                }
                else
                {
                    onBrowseFile?.Invoke(item, picked => setValue(key, picked));
                }
            },
            ArcParts.Cn("shrink-0 border border-border bg-surface rounded-control", inputHeight == "h-6" ? "size-6" : "size-7"),
            disabled: isReadOnly || (item.OnBrowse is null && onBrowseFile is null));
        browseBtn.Attributes["data-slot"] = "arc-property-editor-filepath-browse";

        return new Div { Class = "flex w-full max-w-[236px] items-center gap-1", Children = [input, browseBtn] };
    }

    private static Node BuildListEditor(
        PropertyGridItem item,
        object? value,
        bool isReadOnly,
        string inputHeight,
        bool isCompact,
        string borderCls,
        EditorUiState uiState,
        Action refreshUi,
        Action<string> selectProperty,
        Action<string, object?> setValue)
    {
        string key = item.Key;
        var list = ToStringList(value);
        var rows = new NodeList(list.Count + 1);

        for (int i = 0; i < list.Count; i++)
        {
            int idx = i;
            string entry = list[i];
            var entryInput = new UIInput
            {
                Disabled = isReadOnly,
                Value = entry,
                AriaLabel = item.Label + " item " + (i + 1).ToString(CultureInfo.InvariantCulture),
                Class = ArcParts.Cn(
                    "min-w-0 flex-1 rounded-control border bg-surface px-2 text-xs text-foreground outline-none focus:ring-2 disabled:opacity-50",
                    borderCls,
                    inputHeight),
                OnInput = e =>
                {
                    var next = new List<string>(list) { [idx] = e.Value ?? "" };
                    setValue(key, next);
                },
            };
            entryInput.Attributes["data-slot"] = "arc-property-editor-list-item-input";

            var rowChildren = new NodeList(2) { entryInput };
            if (!isReadOnly)
            {
                var removeBtn = ArcParts.IconButton(
                    ArcIcons.X,
                    "Remove item " + (i + 1).ToString(CultureInfo.InvariantCulture),
                    e =>
                    {
                        e.StopPropagation();
                        selectProperty(key);
                        var next = new List<string>(list);
                        next.RemoveAt(idx);
                        setValue(key, next);
                    },
                    isCompact ? "size-5 shrink-0" : "size-6 shrink-0");
                removeBtn.Attributes["data-slot"] = "arc-property-editor-list-remove";
                rowChildren.Add(removeBtn);
            }
            var row = new Div { Key = key + "-li-" + i.ToString(CultureInfo.InvariantCulture), Class = "flex items-center gap-1", Children = rowChildren };
            row.Attributes["data-slot"] = "arc-property-editor-list-item";
            rows.Add(row);
        }

        if (!isReadOnly)
        {
            string draft = string.Equals(uiState.NewListItemKey, key, StringComparison.Ordinal)
                ? uiState.NewListItemDraft
                : "";
            var addInput = new UIInput
            {
                Value = draft,
                Placeholder = "Add item...",
                AriaLabel = "New " + item.Label + " item",
                Class = ArcParts.Cn(
                    "min-w-0 flex-1 rounded-control border border-border-subtle bg-surface-muted/40 px-2 text-xs text-foreground outline-none focus:border-accent focus:bg-surface",
                    inputHeight),
                OnInput = e =>
                {
                    uiState.NewListItemKey = key;
                    uiState.NewListItemDraft = e.Value ?? "";
                },
                OnKeyDown = e =>
                {
                    if (e.Key == "Enter")
                    {
                        e.PreventDefault();
                        string nextText = string.Equals(uiState.NewListItemKey, key, StringComparison.Ordinal)
                            ? uiState.NewListItemDraft.Trim()
                            : "";
                        if (nextText.Length > 0)
                        {
                            var next = new List<string>(list) { nextText };
                            uiState.NewListItemDraft = "";
                            uiState.NewListItemKey = null;
                            setValue(key, next);
                        }
                    }
                },
            };
            addInput.Attributes["data-slot"] = "arc-property-editor-list-add-input";

            var addBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex shrink-0 items-center justify-center rounded-control border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    isCompact ? "size-6" : "size-7"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    selectProperty(key);
                    string nextText = string.Equals(uiState.NewListItemKey, key, StringComparison.Ordinal)
                        ? uiState.NewListItemDraft.Trim()
                        : "";
                    var next = new List<string>(list) { nextText.Length > 0 ? nextText : "Item " + (list.Count + 1).ToString(CultureInfo.InvariantCulture) };
                    uiState.NewListItemDraft = "";
                    uiState.NewListItemKey = null;
                    setValue(key, next);
                    refreshUi();
                },
                Children = [ArcParts.Glyph(ArcIcons.Plus, "size-3.5 pointer-events-none")],
            };
            addBtn.Attributes["type"] = "button";
            addBtn.Attributes["aria-label"] = "Add item to " + item.Label;
            addBtn.Attributes["data-slot"] = "arc-property-editor-list-add";

            rows.Add(new Div { Class = "flex items-center gap-1", Children = [addInput, addBtn] });
        }

        var container = new Div { Class = "flex w-full max-w-[236px] flex-col gap-1", Children = rows };
        container.Attributes["data-slot"] = "arc-property-editor-list";
        return container;
    }

    private static string FormatDateValue(object? value, bool isDateTime) => value switch
    {
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString(isDateTime ? "yyyy-MM-ddTHH:mm" : "yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTimeOffset dto => dto.ToString(isDateTime ? "yyyy-MM-ddTHH:mm" : "yyyy-MM-dd", CultureInfo.InvariantCulture),
        string s => s,
        _ => "",
    };

    private static HashSet<string> ParseFlagSet(object? value)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (value is IReadOnlyList<string> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(list[i])) set.Add(list[i].Trim());
            }
        }
        else if (value is string s && !string.IsNullOrWhiteSpace(s))
        {
            var parts = s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            for (int i = 0; i < parts.Length; i++) set.Add(parts[i]);
        }
        return set;
    }

    private static List<string> ToStringList(object? value)
    {
        var result = new List<string>();
        if (value is IReadOnlyList<string> list)
        {
            for (int i = 0; i < list.Count; i++) result.Add(list[i]);
        }
        else if (value is IEnumerable<string> enumerable)
        {
            foreach (string s in enumerable) result.Add(s);
        }
        else if (value is string s && !string.IsNullOrWhiteSpace(s))
        {
            var parts = s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            for (int i = 0; i < parts.Length; i++) result.Add(parts[i]);
        }
        return result;
    }

    private static string SanitizeCssColor(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "transparent";
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c is ';' or '{' or '}' or '"' or '\'' or '\r' or '\n')
            {
                return "transparent";
            }
        }
        return raw.Trim();
    }
}
