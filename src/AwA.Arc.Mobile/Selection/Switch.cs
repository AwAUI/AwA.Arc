using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Touch-first mobile toggle switch with a 44px minimum touch target, iOS-proportioned pill track
/// and gliding thumb, optional label, and <see cref="HapticKind.Selection"/> feedback on toggle.
/// </summary>
public sealed partial class Switch : Component
{
    private readonly ControllableState<bool> _checked = new();

    public bool? Checked { get; set; }
    public bool DefaultChecked { get; set; }
    public Action<bool>? CheckedChanged { get; set; }
    public string? Label { get; set; }
    public string? Description { get; set; }
    public bool Disabled { get; set; }
    public string? Id { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool isChecked = _checked.Sync(Checked, DefaultChecked, CheckedChanged);
        bool disabled = Disabled;
        string state = isChecked ? "checked" : "unchecked";

        var thumb = new Span
        {
            Class = "arc-mobile-switch-thumb pointer-events-none block size-[27px] rounded-full bg-surface-raised shadow-thumb",
            Style = isChecked ? "transform: translateX(20px)" : "transform: translateX(0px)",
        };
        thumb.Attributes["data-slot"] = "arc-mobile-switch-thumb";
        thumb.Attributes["aria-hidden"] = "true";

        var track = new Span
        {
            Class = MobileParts.Cn(
                "inline-flex h-[31px] w-[51px] shrink-0 items-center rounded-pill p-[2px] transition-colors pointer-events-none",
                isChecked ? "bg-control-on" : "bg-control-track"),
            Children = [thumb],
        };
        track.Attributes["data-slot"] = "arc-mobile-switch-track";
        track.Attributes["aria-hidden"] = "true";

        var rowChildren = new NodeList();
        if (!string.IsNullOrEmpty(Label) || !string.IsNullOrEmpty(Description))
        {
            var textStack = new NodeList();
            if (!string.IsNullOrEmpty(Label))
            {
                textStack.Add(new UIText(Label)
                {
                    Class = "text-[15px] font-medium leading-snug text-foreground",
                });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                textStack.Add(new UIText(Description)
                {
                    Class = "text-xs leading-relaxed text-secondary",
                });
            }
            rowChildren.Add(new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-0.5 text-left",
                Children = textStack,
            });
        }
        rowChildren.Add(track);

        var btn = new UIButton
        {
            Id = Id,
            Role = Role.Switch,
            Disabled = disabled,
            Children = rowChildren,
            OnClick = e =>
            {
                if (disabled)
                {
                    e.PreventDefault();
                    return;
                }
                Haptics.Trigger(HapticKind.Selection);
                _checked.Set(!_checked.Value);
            },
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-state"] = state;
        btn.Attributes["aria-checked"] = isChecked ? "true" : "false";
        if (disabled) btn.Attributes["data-disabled"] = "true";

        MobileParts.TouchTarget(btn);
        return MobileParts.Style(
            btn,
            "arc-mobile-switch",
            MobileParts.Cn(
                "inline-flex min-h-[44px] min-w-[44px] items-center justify-between gap-3 rounded-control border-0 bg-transparent px-1 py-1 select-none outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
                !string.IsNullOrEmpty(Label) ? "w-full" : null),
            Class,
            Rest);
    }
}
