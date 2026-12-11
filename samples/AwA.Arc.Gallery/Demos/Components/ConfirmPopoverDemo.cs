using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.Threading;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ConfirmPopoverDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-controls",
            "ConfirmPopover",
            new SpecialDemoItem(
                "ConfirmPopover",
                "Anchored confirmation popover with directional caret, 580 ms spring entrance/exit, destructive & accent tones, async ConfirmHandler spinner with retry shake, Escape/outside dismiss, and keyboard focus management.",
                static () => new ConfirmPopoverDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="ConfirmPopover"/> recreating all official demos:
/// Preview, Attached, Async, plus Placements &amp; Tones and Reduced motion.
/// </summary>
public sealed partial class ConfirmPopoverDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Delete asks first: focus starts on Cancel, Escape or a press outside backs out, and the popover flips and aligns cleanly to the row's delete button."),
        ("Attached", "Anchored to existing Secondary and Primary buttons: a non-destructive Publish action uses the Accent tone, Send icon, and starts focus on Confirm."),
        ("Async", "ConfirmHandler runs async work while the confirm button cross-fades to a spinner and disables Cancel; success closes as confirmed, while failure shakes and keeps it open to retry."),
        ("Tones & placements", "Directional caret follows Top, Bottom, Left, and Right placement across Destructive, Accent, Warning, and Neutral tones, plus optional typed phrase confirmation."),
        ("Reduced motion", "Under Reduced motion the popover fades in 120 ms without spatial travel or scale; under Off motion it appears and closes immediately."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"confirm-popover-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ConfirmPopoverAttachedView { Key = "cp-tab-attached" },
            2 => new ConfirmPopoverAsyncView { Key = "cp-tab-async" },
            3 => new ConfirmPopoverTonesView { Key = "cp-tab-tones" },
            4 => new ConfirmPopoverReducedMotionView { Key = "cp-tab-reduced" },
            _ => new ConfirmPopoverPreviewView { Key = "cp-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-between gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 480px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full flex-1 items-start justify-center pt-10 pb-48",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: "Quarterly planning notes" row with bin trigger.</summary>
internal sealed partial class ConfirmPopoverPreviewView : Component
{
    private readonly State<bool> _deleted = new(false);
    private readonly State<string> _log = new("Press the bin to delete the notes.");

    protected override Node Build()
    {
        bool deleted = _deleted.Value;

        var triggerGlyph = new AwAUI.UI.Svg(ArcIcons.Trash2)
        {
            Class = "size-4 shrink-0 pointer-events-none",
        };
        triggerGlyph.Attributes["aria-hidden"] = "true";

        var triggerButton = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            IsPressScaleEnabled = false,
            Class = "px-2",
            Children = [triggerGlyph],
        };
        triggerButton.Rest = new AttributeDictionary { ["aria-label"] = "Delete notes" };

        var row = new Div
        {
            Class = "flex items-center justify-between rounded-control bg-surface-muted transition-opacity",
            Style = FormattableString.Invariant($"width: 360px; padding: 10px 14px; opacity: {(deleted ? "0.4" : "1")};"),
            Children =
            [
                new Div
                {
                    Class = "flex flex-col justify-center",
                    Style = "gap: 2px;",
                    Children =
                    [
                        new UIText("Quarterly planning notes") { Class = "text-sm font-medium text-foreground" },
                        new UIText("Edited by Mira Holt, 2 hours ago") { Class = "text-xs text-muted" },
                    ],
                },
                new ConfirmPopover
                {
                    Title = "Delete these notes?",
                    Message = "They are removed for everyone in the workspace.",
                    ConfirmText = "Delete",
                    Alignment = ConfirmPopoverAlignment.End,
                    Trigger = triggerButton,
                    OnConfirm = () =>
                    {
                        _deleted.Value = true;
                        _log.Value = "Notes deleted.";
                    },
                    OnCancelled = e => _log.Value = $"Kept the notes ({e.Reason}).",
                },
            ],
        };

        var logChildren = new NodeList(deleted ? 2 : 1)
        {
            new UIText(_log.Value) { Class = "text-xs text-secondary text-center" },
        };
        if (deleted)
        {
            logChildren.Add(new ArcButton
            {
                Variant = ButtonVariant.Text,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    _deleted.Value = false;
                    _log.Value = "Press the bin to delete the notes.";
                },
                Children = [new UIText("Restore")],
            });
        }

        return new Div
        {
            Class = "flex flex-col items-center",
            Style = "gap: 12px; width: 360px;",
            Children =
            [
                row,
                new Div
                {
                    Class = "flex items-center justify-center gap-2",
                    Children = logChildren,
                },
            ],
        };
    }
}

/// <summary>Official <c>Attached.axaml</c>: Discard draft (destructive, Top) and Publish (accent, Send icon, InitialFocus=Confirm, Top).</summary>
internal sealed partial class ConfirmPopoverAttachedView : Component
{
    private readonly State<string> _status = new("Try either button — Discard starts on Cancel, Publish starts on Confirm.");

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center",
                    Style = "gap: 12px;",
                    Children =
                    [
                        new ConfirmPopover
                        {
                            Title = "Discard this draft?",
                            Message = null,
                            ConfirmText = "Discard",
                            Placement = ConfirmPopoverPlacement.Top,
                            Trigger = new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                IsPressScaleEnabled = false,
                                Children = [new UIText("Discard draft")],
                            },
                            OnConfirm = () => _status.Value = "Draft discarded.",
                            OnCancelled = e => _status.Value = $"Kept draft ({e.Reason}).",
                        },
                        new ConfirmPopover
                        {
                            Title = "Publish to the help center?",
                            Message = "Readers see it right away.",
                            ConfirmText = "Publish",
                            IsDestructive = false,
                            InitialFocus = ConfirmPopoverFocus.Confirm,
                            Icon = ArcIcons.Send,
                            Placement = ConfirmPopoverPlacement.Top,
                            Trigger = new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                IsPressScaleEnabled = false,
                                Children = [new UIText("Publish")],
                            },
                            OnConfirm = () => _status.Value = "Published to the help center.",
                            OnCancelled = e => _status.Value = $"Not published ({e.Reason}).",
                        },
                    ],
                },
                new UIText(_status.Value) { Class = "text-xs text-secondary text-center" },
            ],
        };
    }
}

/// <summary>Official <c>Async.axaml</c> / <c>Async.axaml.cs</c>: async ConfirmHandler with Fail switch.</summary>
internal sealed partial class ConfirmPopoverAsyncView : Component
{
    private readonly State<bool> _failNext = new(false);
    private readonly State<string> _log = new("Key ending in 4F2A is active.");

    private async Task<bool> RevokeAsync()
    {
        await Task.Delay(1200).ConfigureAwait(false);
        if (_failNext.Peek())
        {
            void UpdateFail() => _log.Value = "The server did not answer. Try again.";
            IDispatcher? d = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
            if (d is not null && !d.CheckAccess()) d.Post(UpdateFail);
            else UpdateFail();
            return false;
        }
        return true;
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center",
            Style = "gap: 12px;",
            Children =
            [
                new ArcSwitch
                {
                    Label = "Make the next attempt fail",
                    Checked = _failNext.Value,
                    CheckedChanged = v => _failNext.Value = v,
                },
                new ConfirmPopover
                {
                    Title = "Revoke this API key?",
                    Message = "Apps that use it stop working at once.",
                    ConfirmText = "Revoke key",
                    ConfirmHandler = RevokeAsync,
                    Trigger = new ArcButton
                    {
                        Variant = ButtonVariant.Danger,
                        IsPressScaleEnabled = false,
                        Children = [new UIText("Revoke key")],
                    },
                    OnConfirm = () => _log.Value = "Key ending in 4F2A was revoked.",
                },
                new UIText(_log.Value) { Class = "text-xs text-secondary text-center" },
            ],
        };
    }
}

/// <summary>Demonstrates all 4 placements, all 4 semantic tones, and typed confirmation phrase.</summary>
internal sealed partial class ConfirmPopoverTonesView : Component
{
    private readonly State<string> _log = new("Open any button to inspect its directional caret and tone.");

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new ConfirmPopover
                        {
                            Title = "Delete production database?",
                            Message = "This permanently erases all tables and snapshots.",
                            ConfirmText = "Delete",
                            Tone = ConfirmPopoverTone.Destructive,
                            Placement = ConfirmPopoverPlacement.Bottom,
                            RequireConfirmationText = "DELETE",
                            Trigger = new ArcButton
                            {
                                Variant = ButtonVariant.Danger,
                                Size = ControlSize.Small,
                                IsPressScaleEnabled = false,
                                Children = [new UIText("Typed confirm (Bottom)")],
                            },
                            OnConfirm = () => _log.Value = "Production database deletion confirmed.",
                        },
                        new ConfirmPopover
                        {
                            Title = "Restart worker pool?",
                            Message = "Active jobs will be drained for up to 30 seconds.",
                            ConfirmText = "Restart",
                            Tone = ConfirmPopoverTone.Warning,
                            Placement = ConfirmPopoverPlacement.Top,
                            Trigger = new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                IsPressScaleEnabled = false,
                                Children = [new UIText("Warning (Top)")],
                            },
                            OnConfirm = () => _log.Value = "Worker pool restart confirmed.",
                        },
                        new ConfirmPopover
                        {
                            Title = "Archive this channel?",
                            Message = "Members can still read past messages.",
                            ConfirmText = "Archive",
                            Tone = ConfirmPopoverTone.Neutral,
                            Icon = ArcIcons.Archive,
                            Placement = ConfirmPopoverPlacement.Left,
                            Trigger = new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                IsPressScaleEnabled = false,
                                Children = [new UIText("Neutral (Left)")],
                            },
                            OnConfirm = () => _log.Value = "Channel archived.",
                        },
                        new ConfirmPopover
                        {
                            Title = "Promote release v2.4?",
                            Message = "Traffic shifts gradually over five minutes.",
                            ConfirmText = "Promote",
                            Tone = ConfirmPopoverTone.Accent,
                            IsDestructive = false,
                            InitialFocus = ConfirmPopoverFocus.Confirm,
                            Icon = ArcIcons.Send,
                            Placement = ConfirmPopoverPlacement.Right,
                            Trigger = new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                IsPressScaleEnabled = false,
                                Children = [new UIText("Accent (Right)")],
                            },
                            OnConfirm = () => _log.Value = "Release v2.4 promoted.",
                        },
                    ],
                },
                new UIText(_log.Value) { Class = "text-xs text-secondary text-center" },
            ],
        };
    }
}

/// <summary>Demonstrates Reduced (fade-only 120 ms) and Off (immediate snap) motion compliance.</summary>
internal sealed partial class ConfirmPopoverReducedMotionView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-4",
            Children =
            [
                new ConfirmPopover
                {
                    Title = "Delete these notes?",
                    Message = "Fades cleanly in 120 ms without spatial travel or scale.",
                    ConfirmText = "Delete",
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    Trigger = new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        IsPressScaleEnabled = false,
                        Children = [new UIText("Reduced motion")],
                    },
                },
                new ConfirmPopover
                {
                    Title = "Delete these notes?",
                    Message = "Appears and closes immediately with zero animation frames.",
                    ConfirmText = "Delete",
                    MotionLevelOverride = ArcMotionLevel.Off,
                    Trigger = new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        IsPressScaleEnabled = false,
                        Children = [new UIText("Motion off")],
                    },
                },
            ],
        };
    }
}
