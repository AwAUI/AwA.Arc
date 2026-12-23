using System;
using AwAUI.Controls.Primitives;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc 18×18 checkbox with checked, unchecked, and indeterminate states plus optional label.
/// </summary>
public sealed partial class Checkbox : Component
{
    private const string CheckboxBaseClass =
        "inline-flex size-[18px] shrink-0 items-center justify-center rounded-[5px] border border-border-strong bg-surface p-0 cursor-pointer " +
        "arc-press-95 outline-none data-[state=unchecked]:hover:border-muted " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "disabled:cursor-not-allowed disabled:opacity-50 " +
        "data-[state=checked]:border-control-on data-[state=checked]:bg-control-on data-[state=checked]:text-control-glyph " +
        "data-[state=indeterminate]:border-control-on data-[state=indeterminate]:bg-control-on data-[state=indeterminate]:text-control-glyph";

    private ControllableState<bool> _checked => field ??= new();
    private bool _animateStroke;

    public bool? Checked { get; set; }
    public bool DefaultChecked { get; set; }
    public Action<bool>? CheckedChanged { get; set; }
    public Action<bool>? OnCheckedChange { get; set; }
    public bool Indeterminate { get; set; }
    public Action<bool>? IndeterminateChanged { get; set; }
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
        string state = Indeterminate ? "indeterminate" : isChecked ? "checked" : "unchecked";

        var button = new UIButton
        {
            Role = Role.CheckBox,
            Id = Id,
            Disabled = Disabled,
            Ref = Ref,
            OnClick = OnClick,
        };
        button.MergeAttributes(Rest);
        button.Class = TailwindMerge.Cn(CheckboxBaseClass, button.Class.Text, Label is null ? Class : null);
        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "arc-checkbox";
        button.Attributes["data-state"] = state;
        button.Attributes["data-disabled"] = button.Disabled ? "" : null;
        button.Attributes["aria-checked"] = Indeterminate ? "mixed" : isChecked ? "true" : "false";
        button.OnClick = EventComposition.Compose(button.OnClick, _ =>
        {
            if (!button.Disabled)
            {
                Toggle();
            }
        });

        if (Indeterminate || isChecked)
        {
            // Only mount heavy ArcStrokeDraw (MotionValue + PaintSurface + VectorPath) after a live user check toggle;
            // statically/initially checked boxes (e.g., 100 rows in a Table/DataGrid) render a lightweight shared SVG glyph!
            Node glyphNode = _animateStroke && ArcThemeManager.MotionLevel == ArcMotionLevel.Full
                ? new ArcStrokeDraw
                {
                    PathData = Indeterminate ? "M5 12h14" : "M20 6 9 17l-5-5",
                    Size = 12f,
                    StrokeWidth = 1.9f,
                    StrokeColor = ArcThemeManager.Tokens.ControlGlyph,
                }
                : ArcParts.Glyph(Indeterminate ? ArcIcons.Minus : ArcIcons.Check, "size-3 pointer-events-none");

            var indicator = new Span
            {
                Class = "inline-flex items-center justify-center pointer-events-none",
                Children = [glyphNode],
            };
            indicator.Attributes["data-slot"] = "arc-checkbox-indicator";
            indicator.Attributes["data-state"] = state;
            indicator.Attributes["aria-hidden"] = "true";
            button.Children.Add(indicator);
        }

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
                "inline-flex items-center gap-2.5",
                Disabled ? "cursor-not-allowed" : null,
                Class),
            Children = [button, labelText],
        };
        wrapper.Attributes["data-slot"] = "arc-checkbox-field";
        wrapper.Attributes["data-state"] = state;
        wrapper.Attributes["data-disabled"] = Disabled ? "" : null;
        return wrapper;
    }

    private void Toggle()
    {
        if (Indeterminate)
        {
            _animateStroke = true;
            _checked.Set(true);
            IndeterminateChanged?.Invoke(false);
        }
        else
        {
            bool next = !_checked.Value;
            _animateStroke = next;
            _checked.Set(next);
        }
    }
}
