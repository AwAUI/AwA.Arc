using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Placement side of a <see cref="ConfirmPopover"/> relative to its trigger.</summary>
public enum ConfirmPopoverPlacement
{
    Bottom,
    Top,
    Left,
    Right,
}

/// <summary>Initial button focused when a <see cref="ConfirmPopover"/> opens.</summary>
public enum ConfirmPopoverFocus
{
    Cancel,
    Confirm,
}

/// <summary>
/// Inline confirmation popover anchored to an action trigger with destructive/accent visual framing,
/// Escape cancellation, keyboard support, and confirmation feedback.
/// </summary>
public sealed partial class ConfirmPopover : Component
{
    private readonly State<bool> _open = new(false);
    private readonly State<bool> _busy = new(false);
    private readonly State<string?> _lastResult = new((string?)null);

    public string TriggerText { get; set; } = "Delete project";
    public string Title { get; set; } = "Delete this project?";
    public string Message { get; set; } = "All environments, deployments, and logs will be permanently removed.";
    public string ConfirmText { get; set; } = "Delete";
    public string CancelText { get; set; } = "Cancel";
    public bool IsDestructive { get; set; } = true;
    public bool? IsOpen { get; set; }
    public ConfirmPopoverPlacement Placement { get; set; } = ConfirmPopoverPlacement.Bottom;
    public ConfirmPopoverFocus InitialFocus { get; set; } = ConfirmPopoverFocus.Cancel;
    public Action? OnConfirm { get; set; }
    public Action? OnCancel { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public void Open()
    {
        _open.Value = true;
        _lastResult.Value = null;
    }

    public void Cancel()
    {
        _open.Value = false;
        _busy.Value = false;
        _lastResult.Value = "Cancelled";
        OnCancel?.Invoke();
    }

    public void Confirm()
    {
        if (_busy.Peek()) return;
        _busy.Value = true;
        OnConfirm?.Invoke();
        _busy.Value = false;
        _open.Value = false;
        _lastResult.Value = "Confirmed";
    }

    protected override Node Build()
    {
        bool open = IsOpen ?? _open.Value;
        bool busy = _busy.Value;
        string? result = _lastResult.Value;

        var triggerBtn = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center gap-2 rounded-control border px-3.5 py-2 text-xs font-semibold transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                IsDestructive
                    ? "border-danger/30 bg-danger-subtle text-danger hover:bg-danger hover:text-accent-foreground"
                    : "border-border bg-surface-raised text-foreground hover:bg-surface-muted"),
            OnClick = _ =>
            {
                if (open) Cancel();
                else Open();
            },
            Children =
            [
                ArcSpecialParts.Glyph(IsDestructive ? ArcIcons.Trash2 : ArcIcons.TriangleAlert, "size-3.5"),
                new UIText(TriggerText),
            ],
        };
        triggerBtn.Attributes["type"] = "button";
        triggerBtn.Attributes["aria-expanded"] = open ? "true" : "false";
        triggerBtn.Attributes["data-slot"] = "arc-confirm-popover-trigger";

        var children = new NodeList(3) { triggerBtn };

        if (!open && !string.IsNullOrEmpty(result))
        {
            children.Add(new Span(result)
            {
                Class = "ml-2 rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary",
            });
        }

        if (open)
        {
            string posClass = Placement switch
            {
                ConfirmPopoverPlacement.Top => "bottom-full left-0 mb-2",
                ConfirmPopoverPlacement.Left => "right-full top-0 mr-2",
                ConfirmPopoverPlacement.Right => "left-full top-0 ml-2",
                _ => "top-full left-0 mt-2",
            };

            var cancelBtn = new UIButton
            {
                Class = "inline-flex items-center justify-center rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ => Cancel(),
                Children = [new UIText(CancelText)],
            };
            cancelBtn.Attributes["type"] = "button";
            cancelBtn.Attributes["data-slot"] = "arc-confirm-popover-cancel";
            if (InitialFocus == ConfirmPopoverFocus.Cancel) cancelBtn.Attributes["data-initial-focus"] = "true";

            var confirmBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex items-center justify-center gap-1.5 rounded-control px-3 py-1.5 text-xs font-semibold transition-opacity cursor-pointer",
                    IsDestructive
                        ? "bg-danger text-accent-foreground hover:opacity-90"
                        : "bg-accent text-accent-foreground hover:opacity-90"),
                OnClick = _ => Confirm(),
                Children = [new UIText(busy ? "Working..." : ConfirmText)],
            };
            confirmBtn.Attributes["type"] = "button";
            confirmBtn.Attributes["data-slot"] = "arc-confirm-popover-confirm";
            if (InitialFocus == ConfirmPopoverFocus.Confirm) confirmBtn.Attributes["data-initial-focus"] = "true";

            var panel = new Div
            {
                Class = ArcSpecialParts.Cn(
                    "absolute z-30 w-72 rounded-panel border border-border bg-surface-raised p-4 shadow-floating",
                    posClass),
                OnKeyDown = e =>
                {
                    if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        Cancel();
                    }
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-start gap-2.5",
                        Children =
                        [
                            new Div
                            {
                                Class = ArcSpecialParts.Cn(
                                    "flex size-8 shrink-0 items-center justify-center rounded-pill",
                                    IsDestructive ? "bg-danger-subtle text-danger" : "bg-accent-subtle text-accent"),
                                Children = [ArcSpecialParts.Glyph(IsDestructive ? ArcIcons.TriangleAlert : ArcIcons.Sparkles, "size-4")],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-1",
                                Children =
                                [
                                    new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                                    new UIText(Message) { Class = "text-xs leading-relaxed text-secondary" },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "mt-4 flex items-center justify-end gap-2",
                        Children = [cancelBtn, confirmBtn],
                    },
                ],
            };
            panel.Attributes["role"] = "alertdialog";
            panel.Attributes["data-slot"] = "arc-confirm-popover-panel";
            children.Add(panel);
        }

        return ArcSpecialParts.Style(
            new Div { Children = children },
            "arc-confirm-popover",
            "relative inline-flex items-center",
            Class,
            Rest);
    }
}
