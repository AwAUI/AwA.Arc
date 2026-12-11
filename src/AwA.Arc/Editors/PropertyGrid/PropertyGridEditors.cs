using System;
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
/// Built-in typed inline editors for <see cref="PropertyGrid"/> (Text, Number, Boolean, Choice, Color, Slider, ReadOnly)
/// plus custom editor factory dispatch. 100% NativeAOT-safe with zero runtime reflection.
/// </summary>
internal static class PropertyGridEditors
{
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
            PropertyGridKind.Color => "Color",
            PropertyGridKind.ReadOnly => "ReadOnly",
            _ => "String",
        };
    }

    public static Node Build(
        PropertyGridItem item,
        object? value,
        bool isReadOnly,
        bool isModified,
        bool isCompact,
        ArcMotionLevel motion,
        Func<PropertyGridEditorContext, Node?>? customEditorFactory,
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
                        "w-20 rounded-control border border-border bg-surface px-2 text-right text-xs tabular-nums text-foreground outline-none focus:border-accent focus:ring-2 focus:ring-focus-ring disabled:opacity-50",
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
                        "w-24 rounded-control border border-border bg-surface px-2 font-mono text-xs text-foreground outline-none focus:border-accent focus:ring-2 focus:ring-focus-ring disabled:opacity-50",
                        inputHeight),
                    OnInput = e => setValue(key, e.Value ?? ""),
                };
                input.Attributes["aria-label"] = item.Label;
                input.Attributes["data-slot"] = "arc-property-editor-color";
                return new Div { Class = "flex items-center gap-1.5", Children = [swatch, input] };
            }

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
                        "w-full max-w-[216px] rounded-control border border-border bg-surface px-2 text-xs text-foreground outline-none focus:border-accent focus:ring-2 focus:ring-focus-ring disabled:opacity-50",
                        inputHeight),
                    OnInput = e => setValue(key, e.Value ?? ""),
                };
                input.Attributes["aria-label"] = item.Label;
                input.Attributes["data-slot"] = "arc-property-editor-text";
                return input;
            }
        }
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
