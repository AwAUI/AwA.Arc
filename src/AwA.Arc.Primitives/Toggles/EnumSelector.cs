using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>How an <see cref="EnumSelector{TEnum}"/> or <see cref="EnumSelector"/> presents its options.</summary>
public enum EnumSelectorDisplayMode
{
    /// <summary>Radio buttons for a plain enum; checkboxes for a <c>[Flags]</c> enum.</summary>
    Auto,

    /// <summary>Radio buttons (single choice, including composite members of a <c>[Flags]</c> enum).</summary>
    Radio,

    /// <summary>Checkboxes (bitmask combination for <c>[Flags]</c> enums; mutually exclusive check for plain enums).</summary>
    Check,
}

/// <summary>Descriptor for an option displayed inside <see cref="EnumSelector"/>.</summary>
public sealed record EnumSelectorOption(
    ulong BitValue,
    string Label,
    string? Description = null,
    bool IsEnabled = true);

/// <summary>
/// AOT-safe generic enum selector: renders radio options for plain enums and bitmask three-state checkboxes for
/// <c>[Flags]</c> enums (composite members show an indeterminate dash when partially set, and zero members clear all bits).
/// </summary>
public sealed partial class EnumSelector<TEnum> : Component where TEnum : struct, Enum
{
    private static readonly bool s_isFlags = Attribute.IsDefined(typeof(TEnum), typeof(FlagsAttribute));
    private static readonly TEnum[] s_values = Enum.GetValues<TEnum>();

    private ControllableState<TEnum> _selected => field ??= new(EqualityComparer<TEnum>.Default);

    /// <summary>Controlled selected enum value.</summary>
    public TEnum? Value { get; set; }

    /// <summary>Initial selected enum value when uncontrolled.</summary>
    public TEnum DefaultValue { get; set; }

    /// <summary>Callback invoked when the selected enum value changes.</summary>
    public Action<TEnum>? ValueChanged { get; set; }

    /// <summary>Optional heading rendered above the options.</summary>
    public string? Header { get; set; }

    /// <summary>Presentation mode (Auto, Radio, or Check).</summary>
    public EnumSelectorDisplayMode DisplayMode { get; set; } = EnumSelectorDisplayMode.Auto;

    /// <summary>Number of grid columns (1 by default).</summary>
    public int Columns { get; set; } = 1;

    /// <summary>Optional custom label formatter for enum members; defaults to humanized PascalCase.</summary>
    public Func<TEnum, string>? LabelFormatter { get; set; }

    /// <summary>Disables all options.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        TEnum current = _selected.Sync(Value.HasValue, Value ?? default, DefaultValue, ValueChanged);
        ulong currentBits = ToUInt64(current);

        var options = new EnumSelectorOption[s_values.Length];
        for (int i = 0; i < s_values.Length; i++)
        {
            var member = s_values[i];
            string label = LabelFormatter is not null
                ? LabelFormatter(member)
                : EnumSelector.FormatMemberName(Enum.GetName(member) ?? member.ToString());
            options[i] = new EnumSelectorOption(ToUInt64(member), label);
        }

        return new EnumSelector
        {
            Options = options,
            IsFlags = s_isFlags,
            SelectedBits = currentBits,
            SelectedBitsChanged = nextBits => _selected.Set(FromUInt64(nextBits)),
            Header = Header,
            DisplayMode = DisplayMode,
            Columns = Columns,
            Disabled = Disabled,
            Class = Class,
            Rest = Rest,
        };
    }

    private static ulong ToUInt64(TEnum value)
    {
        var typeCode = Type.GetTypeCode(typeof(TEnum));
        return typeCode switch
        {
            TypeCode.SByte => unchecked((ulong)(sbyte)(object)value),
            TypeCode.Int16 => unchecked((ulong)(short)(object)value),
            TypeCode.Int32 => unchecked((ulong)(int)(object)value),
            TypeCode.Int64 => unchecked((ulong)(long)(object)value),
            TypeCode.Byte => (byte)(object)value,
            TypeCode.UInt16 => (ushort)(object)value,
            TypeCode.UInt32 => (uint)(object)value,
            TypeCode.UInt64 => (ulong)(object)value,
            _ => Convert.ToUInt64(value, CultureInfo.InvariantCulture),
        };
    }

    private static TEnum FromUInt64(ulong bits)
    {
        var typeCode = Type.GetTypeCode(typeof(TEnum));
        object boxed = typeCode switch
        {
            TypeCode.SByte => unchecked((sbyte)bits),
            TypeCode.Int16 => unchecked((short)bits),
            TypeCode.Int32 => unchecked((int)bits),
            TypeCode.Int64 => unchecked((long)bits),
            TypeCode.Byte => unchecked((byte)bits),
            TypeCode.UInt16 => unchecked((ushort)bits),
            TypeCode.UInt32 => unchecked((uint)bits),
            TypeCode.UInt64 => bits,
            _ => bits,
        };
        return (TEnum)Enum.ToObject(typeof(TEnum), boxed);
    }
}

/// <summary>
/// Non-generic bitmask/enum selector backing <see cref="EnumSelector{TEnum}"/> and supporting explicit <see cref="Options"/>.
/// </summary>
public sealed partial class EnumSelector : Component
{
    private ControllableState<ulong> _bits => field ??= new();

    /// <summary>Options representing enum members.</summary>
    public IReadOnlyList<EnumSelectorOption> Options { get; set; } = Array.Empty<EnumSelectorOption>();

    /// <summary>Whether the represented enum has <c>[Flags]</c> bitmask semantics.</summary>
    public bool IsFlags { get; set; }

    /// <summary>Controlled selected bitmask / ordinal value.</summary>
    public ulong? SelectedBits { get; set; }

    /// <summary>Initial bitmask / ordinal value when uncontrolled.</summary>
    public ulong DefaultBits { get; set; }

    /// <summary>Callback invoked when the selected bitmask / ordinal value changes.</summary>
    public Action<ulong>? SelectedBitsChanged { get; set; }

    /// <summary>Optional heading rendered above the options.</summary>
    public string? Header { get; set; }

    /// <summary>Presentation mode: Auto (Radio for plain, Check for Flags), Radio, or Check.</summary>
    public EnumSelectorDisplayMode DisplayMode { get; set; } = EnumSelectorDisplayMode.Auto;

    /// <summary>Number of grid columns (default 1).</summary>
    public int Columns { get; set; } = 1;

    /// <summary>Disables all options.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var options = Options ?? Array.Empty<EnumSelectorOption>();
        ulong current = _bits.Sync(SelectedBits.HasValue, SelectedBits ?? 0UL, DefaultBits, SelectedBitsChanged);
        var effectiveMode = DisplayMode == EnumSelectorDisplayMode.Auto
            ? (IsFlags ? EnumSelectorDisplayMode.Check : EnumSelectorDisplayMode.Radio)
            : DisplayMode;

        int cols = Math.Max(1, Columns);
        var grid = new Div
        {
            Class = "grid gap-x-4 gap-y-2",
            Style = "grid-template-columns: repeat(" + cols.ToString(CultureInfo.InvariantCulture) + ", minmax(0, 1fr));",
        };
        grid.Attributes["data-slot"] = "arc-enum-selector-grid";

        for (int i = 0; i < options.Count; i++)
        {
            var opt = options[i];
            bool disabled = Disabled || !opt.IsEnabled;

            if (effectiveMode == EnumSelectorDisplayMode.Check)
            {
                bool isChecked;
                bool isIndeterminate = false;
                if (IsFlags)
                {
                    if (opt.BitValue == 0)
                    {
                        isChecked = current == 0;
                    }
                    else
                    {
                        ulong overlap = current & opt.BitValue;
                        isChecked = overlap == opt.BitValue;
                        isIndeterminate = overlap != 0 && overlap != opt.BitValue;
                    }
                }
                else
                {
                    isChecked = current == opt.BitValue;
                }

                var cb = new Checkbox
                {
                    Key = opt.BitValue.ToString(CultureInfo.InvariantCulture) + "-" + opt.Label,
                    Checked = isChecked,
                    Indeterminate = isIndeterminate,
                    Label = opt.Label,
                    Disabled = disabled,
                    CheckedChanged = _ => ToggleBit(current, opt.BitValue),
                };
                grid.Children.Add(cb);
            }
            else
            {
                bool isSelected = current == opt.BitValue;
                var radioBtn = BuildRadioOption(opt, isSelected, disabled);
                grid.Children.Add(radioBtn);
            }
        }

        var rootChildren = new NodeList();
        if (!string.IsNullOrEmpty(Header))
        {
            var header = new UIText(Header)
            {
                Class = "text-[13px] font-medium text-foreground select-none",
            };
            header.Attributes["data-slot"] = "arc-enum-selector-header";
            rootChildren.Add(header);
        }
        rootChildren.Add(grid);

        var root = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-enum-selector",
            "flex flex-col gap-2",
            Class,
            Rest);
        root.Attributes["role"] = effectiveMode == EnumSelectorDisplayMode.Radio ? "radiogroup" : "group";
        if (!string.IsNullOrEmpty(Header))
        {
            root.Attributes["aria-label"] = Header;
        }
        root.Attributes["data-mode"] = effectiveMode == EnumSelectorDisplayMode.Check ? "check" : "radio";
        if (IsFlags) root.Attributes["data-flags"] = "true";
        return root;
    }

    private UIButton BuildRadioOption(EnumSelectorOption opt, bool selected, bool disabled)
    {
        var indicator = new Div
        {
            Class = ArcParts.Cn(
                "mt-0.5 inline-flex size-[17px] shrink-0 items-center justify-center rounded-full border bg-surface transition-colors",
                selected ? "border-control-on bg-control-on" : "border-border-strong group-hover:border-foreground"),
        };
        indicator.Attributes["data-slot"] = "arc-radio-indicator";
        indicator.Attributes["aria-hidden"] = "true";
        if (selected)
        {
            indicator.Children.Add(new Div { Class = "size-[7px] rounded-full bg-control-glyph pointer-events-none" });
        }

        var body = new Div
        {
            Class = "flex min-w-0 flex-col gap-0.5 text-left",
            Children = [new UIText(opt.Label) { Class = "text-sm font-medium text-foreground leading-snug" }],
        };
        if (!string.IsNullOrEmpty(opt.Description))
        {
            body.Children.Add(new UIText(opt.Description) { Class = "text-xs text-secondary leading-snug" });
        }

        var btn = new UIButton
        {
            Key = opt.BitValue.ToString(CultureInfo.InvariantCulture) + "-" + opt.Label,
            Role = Role.Radio,
            Disabled = disabled,
            Class = "group inline-flex items-start gap-2.5 border-0 bg-transparent p-0 text-left outline-none select-none cursor-pointer " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring rounded disabled:cursor-not-allowed disabled:opacity-50",
            OnClick = e =>
            {
                if (!e.DefaultPrevented && !disabled)
                {
                    _bits.Set(opt.BitValue);
                }
            },
            Children = [indicator, body],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-enum-selector-option";
        btn.Attributes["data-state"] = selected ? "checked" : "unchecked";
        btn.Attributes["aria-checked"] = selected ? "true" : "false";
        return btn;
    }

    private void ToggleBit(ulong current, ulong bitValue)
    {
        if (!IsFlags)
        {
            _bits.Set(bitValue);
            return;
        }

        if (bitValue == 0)
        {
            _bits.Set(0UL);
            return;
        }

        bool fullySet = (current & bitValue) == bitValue;
        ulong next = fullySet ? (current & ~bitValue) : (current | bitValue);
        _bits.Set(next);
    }

    internal static string FormatMemberName(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        var sb = new StringBuilder(name.Length + 4);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (i > 0 && char.IsUpper(c) && (char.IsLower(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]))))
            {
                sb.Append(' ');
            }
            sb.Append(c == '_' ? ' ' : c);
        }
        return sb.ToString();
    }
}
