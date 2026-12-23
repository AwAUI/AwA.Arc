using System;
using AwAUI.Controls.Primitives;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc tactile toggle switch with spring thumb glide and press-stretch motion driven by <c>arc.css</c>.
/// </summary>
public sealed partial class Switch : Component
{
    private const string SwitchBaseClass =
        "inline-flex shrink-0 items-center justify-start border-0 cursor-pointer outline-none select-none " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "disabled:cursor-not-allowed disabled:opacity-50";

    private const string ThumbClass = "pointer-events-none block shrink-0";

    private ControllableState<bool> _checked => field ??= new();

    public bool? Checked { get; set; }
    public bool DefaultChecked { get; set; }
    public Action<bool>? CheckedChanged { get; set; }
    public Action<bool>? OnCheckedChange { get; set; }
    public string? Label { get; set; }
    public bool Disabled { get; set; }
    public string? Id { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool isChecked = _checked.Sync(Checked, DefaultChecked, CheckedChanged + OnCheckedChange);
        string state = isChecked ? "checked" : "unchecked";

        var button = new UIButton
        {
            Role = Role.Switch,
            Id = Id,
            Disabled = Disabled,
            Ref = Ref,
            OnClick = OnClick,
        };
        button.MergeAttributes(Rest);
        button.Class = TailwindMerge.Cn(SwitchBaseClass, button.Class.Text, Label is null ? Class : null);
        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "arc-switch";
        button.Attributes["data-state"] = state;
        button.Attributes["data-disabled"] = button.Disabled ? "" : null;
        button.Attributes["aria-checked"] = isChecked ? "true" : "false";
        button.OnClick = EventComposition.Compose(button.OnClick, _ =>
        {
            if (!button.Disabled)
            {
                Toggle();
            }
        });

        var thumb = new Span { Class = ThumbClass };
        thumb.Attributes["data-slot"] = "arc-switch-thumb";
        thumb.Attributes["data-state"] = state;
        thumb.Attributes["aria-hidden"] = "true";
        button.Children.Add(thumb);

        if (Label is null)
        {
            return button;
        }

        var labelText = new UIText(Label)
        {
            Class = Disabled ? "text-sm text-muted select-none" : "text-sm text-foreground select-none cursor-pointer",
            OnClick = e =>
            {
                if (!e.DefaultPrevented && !Disabled)
                {
                    Toggle();
                }
            },
        };

        var wrapper = new Div
        {
            Class = ArcParts.Cn(
                "inline-flex items-center gap-3",
                Disabled ? "cursor-not-allowed" : null,
                Class),
            Children = [button, labelText],
        };
        wrapper.Attributes["data-slot"] = "arc-switch-field";
        wrapper.Attributes["data-state"] = state;
        wrapper.Attributes["data-disabled"] = Disabled ? "" : null;
        return wrapper;
    }

    private void Toggle() => _checked.Set(!_checked.Value);
}
