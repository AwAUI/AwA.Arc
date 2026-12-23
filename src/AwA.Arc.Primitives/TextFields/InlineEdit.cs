using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Inline click-to-edit text field: displays a subtle hover pill, commits on Enter/blur, cancels on Escape.</summary>
public sealed partial class InlineEdit : Component
{
    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private State<bool> _editing => field ??= new(false);
    private State<string> _draft => field ??= new("");
    private Ref<Element> _inputRef => field ??= new();
    private bool _cancelled;

    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public string? Placeholder { get; set; } = "Click to edit...";
    public bool Disabled { get; set; }
    public string? Class { get; set; }

    protected override Node Build()
    {
        string current = _value.Sync(Value is not null, Value ?? "", DefaultValue, ValueChanged);
        bool editing = _editing.Value && !Disabled;

        UseEffect(() =>
        {
            if (editing)
            {
                _inputRef.Current?.Focus();
            }
            return null;
        }, editing);

        if (editing)
        {
            var input = new UIInput
            {
                Value = _draft.Value,
                Placeholder = Placeholder,
                Ref = _inputRef,
                Class = ArcParts.Cn(
                    "h-[var(--arc-control-sm)] w-full min-w-[120px] rounded-control border border-border-strong bg-surface px-2.5 text-sm text-foreground outline-none ring-2 ring-focus-ring placeholder:text-muted",
                    Class),
                OnInput = e => _draft.Value = e.Value,
                OnKeyDown = e =>
                {
                    if (string.Equals(e.Key, "Enter", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        Commit();
                    }
                    else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        Cancel();
                    }
                },
                OnSubmit = _ => Commit(),
                OnBlur = _ =>
                {
                    if (!_cancelled)
                    {
                        Commit();
                    }
                },
            };
            input.Attributes["data-slot"] = "arc-inline-edit-input";
            return input;
        }

        bool isEmpty = string.IsNullOrEmpty(current);
        var label = new UIText(isEmpty ? (Placeholder ?? "") : current)
        {
            Class = ArcParts.Cn("min-w-0 truncate text-sm", isEmpty ? "text-muted" : "text-foreground"),
        };

        var trigger = new UIButton
        {
            Disabled = Disabled,
            Class = ArcParts.Cn(
                "group inline-flex max-w-full items-center gap-2 rounded-control px-2.5 py-1.5 text-left transition-colors outline-none " +
                "hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring " +
                "disabled:pointer-events-none disabled:opacity-50 cursor-pointer",
                Class),
            OnClick = _ =>
            {
                if (Disabled) return;
                _cancelled = false;
                _draft.Value = current;
                _editing.Value = true;
            },
            Children =
            [
                label,
                ArcParts.Glyph(ArcIcons.Pencil, "size-3.5 shrink-0 text-muted opacity-0 transition-opacity group-hover:opacity-100 group-focus-visible:opacity-100 pointer-events-none"),
            ],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["data-slot"] = "arc-inline-edit";
        return trigger;
    }

    private void Commit()
    {
        if (!_editing.Peek()) return;
        string next = _draft.Peek();
        _editing.Value = false;
        _value.Set(next);
    }

    private void Cancel()
    {
        _cancelled = true;
        _editing.Value = false;
    }
}
