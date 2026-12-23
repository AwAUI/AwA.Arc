using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Arc search field with leading search icon, optional shortcut badge, and clear button.</summary>
public sealed partial class SearchField : Component
{
    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private Ref<Element> _inputRef => field ??= new();

    public string? Value { get; set; }
    public Action<string>? ValueChanged { get; set; }
    public Action<string>? OnSubmit { get; set; }
    public string? Placeholder { get; set; } = "Search...";
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public bool Disabled { get; set; }
    public string? ShortcutHint { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string current = _value.Sync(Value is not null, Value ?? "", "", ValueChanged);

        Node? trailing = null;
        if (current.Length > 0 && !Disabled)
        {
            var clearBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Clear search",
                _ =>
                {
                    _value.Set("");
                    _inputRef.Current?.Focus();
                },
                "size-6 -mr-1 rounded-pill",
                Disabled);
            clearBtn.Attributes["data-slot"] = "arc-search-clear";
            trailing = clearBtn;
        }
        else if (!string.IsNullOrEmpty(ShortcutHint))
        {
            trailing = new Kbd { Text = ShortcutHint };
        }

        var attrs = new AttributeDictionary(Rest);
        attrs["data-slot"] = "arc-search-field";

        return new Input
        {
            Value = current,
            ValueChanged = next => _value.Set(next),
            OnSubmit = e => OnSubmit?.Invoke(e.Value),
            Placeholder = Placeholder,
            InputType = "search",
            Size = Size,
            Disabled = Disabled,
            Ref = _inputRef,
            Leading = ArcParts.Glyph(ArcIcons.Search, "size-4 shrink-0 text-muted pointer-events-none"),
            Trailing = trailing,
            Class = Class,
            Rest = attrs,
        };
    }
}
