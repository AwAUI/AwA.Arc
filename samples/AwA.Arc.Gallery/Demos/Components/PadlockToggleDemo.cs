using System;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class PadlockToggleDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "PadlockToggle",
            new SpecialDemoItem(
                "PadlockToggle",
                "Skeuomorphic brushed-steel padlock switch with 240 Hz spring shackle physics, 3D-projected swivel, accent keyhole ignition, shockwave ring, specular glint, and clipped rolling state caption.",
                static () => new PadlockToggleDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="PadlockToggle"/> recreating all official demos:
/// <c>Preview.axaml</c> (document link visibility card with status pill &amp; snap feedback) and
/// <c>ReadOnly.axaml</c> (read-only rattle policy lock &amp; compact <c>ShowLabel=False</c> vault lock),
/// plus an interactive accents &amp; reduced-motion comparison tab.
/// </summary>
public sealed partial class PadlockToggleDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Click, press Space or Enter, use ArrowDown/ArrowUp, or drag the shackle down to lock and up to unlock."),
        ("Read-only & compact", "A read-only padlock stays focusable and rattles when clicked or pressed; ShowLabel=False keeps a compact footprint."),
        ("Accents & motion", "Custom keyhole accents (sapphire fallback on neutral themes) alongside Reduced motion instant-snap behavior."),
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
            btn.Attributes["data-slot"] = $"padlock-toggle-demo-tab-{idx}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new PadlockToggleReadOnlyView { Key = "pt-tab-readonly" },
            2 => new PadlockToggleAccentsMotionView { Key = "pt-tab-accents" },
            _ => new PadlockTogglePreviewView { Key = "pt-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 460px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[500px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> document link visibility card.</summary>
internal sealed partial class PadlockTogglePreviewView : Component
{
    private readonly State<bool> _isLocked = new(false);
    private readonly State<string> _snapNote = new("Click, press Space, or drag the shackle down to lock.");

    protected override Node Build()
    {
        bool locked = _isLocked.Value;
        string note = _snapNote.Value;

        var statusIcon = new AwAUI.UI.Svg(locked ? ArcIcons.Lock : ArcIcons.LockOpen)
        {
            Class = TailwindMerge.Cn(
                "shrink-0 pointer-events-none",
                locked ? "text-accent" : "text-secondary"),
            Style = "width: 13px; height: 13px;",
        };
        statusIcon.Attributes["aria-hidden"] = "true";

        var statusPill = new Div
        {
            Class = TailwindMerge.Cn(
                "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-1 transition-colors",
                locked
                    ? "bg-accent-subtle border-accent"
                    : "bg-surface-muted border-border-subtle"),
            Children =
            [
                statusIcon,
                new UIText(locked ? "Invite only" : "Public link")
                {
                    Class = TailwindMerge.Cn(
                        "text-xs font-medium",
                        locked ? "text-accent" : "text-secondary"),
                },
            ],
        };
        statusPill.Attributes["data-slot"] = "padlock-demo-status-pill";
        statusPill.Attributes["data-state"] = locked ? "locked" : "unlocked";

        var toggleBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _isLocked.Value = !_isLocked.Peek(),
            Children = [new UIText(locked ? "Unlock" : "Lock")],
        };

        return new Div
        {
            Class = "w-full max-w-[460px] rounded-surface border border-border bg-surface p-6 shadow-resting flex flex-col gap-4.5",
            Style = "gap: 18px;",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5 min-w-0",
                            Children =
                            [
                                new UIText("Q4 design roadmap")
                                {
                                    Class = "text-base font-semibold text-foreground",
                                },
                                new UIText("Document link visibility")
                                {
                                    Class = "text-xs text-secondary",
                                },
                            ],
                        },
                        statusPill,
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-center rounded-panel border border-border-subtle bg-surface-muted px-6 pt-5 pb-4.5",
                    Children =
                    [
                        new PadlockToggle
                        {
                            Size = 132f,
                            IsLocked = locked,
                            OnLockedChanged = next => _isLocked.Value = next,
                            OnSnapped = snappedLocked =>
                            {
                                _snapNote.Value = snappedLocked
                                    ? "Shackle snapped into the body — link restricted."
                                    : "Shackle popped open — link is public again.";
                            },
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-3",
                    Children =
                    [
                        new UIText(note)
                        {
                            Class = "text-xs text-muted flex-1 min-w-0",
                        },
                        toggleBtn,
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>ReadOnly.axaml</c> read-only policy padlock + compact ShowLabel=False padlock.</summary>
internal sealed partial class PadlockToggleReadOnlyView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap: 28px;",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-center rounded-panel border border-border-subtle bg-surface-muted",
                    Style = "padding: 18px 24px;",
                    Children =
                    [
                        new PadlockToggle
                        {
                            IsLocked = true,
                            IsReadOnly = true,
                            Size = 104f,
                            LockedLabel = "Org enforced",
                            LockedDescription = "Locked by workspace security policy",
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col items-center rounded-panel border border-border-subtle bg-surface-muted",
                    Style = "padding: 18px 24px; gap: 10px;",
                    Children =
                    [
                        new PadlockToggle
                        {
                            DefaultLocked = true,
                            ShowLabel = false,
                            Size = 88f,
                            Label = "Vault privacy",
                        },
                        new UIText("Compact (ShowLabel=False)")
                        {
                            Class = "text-xs text-secondary",
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Custom keyhole accent tones and Reduced Motion instant-snap showcase.</summary>
internal sealed partial class PadlockToggleAccentsMotionView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap: 24px;",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-center rounded-panel border border-border-subtle bg-surface-muted",
                    Style = "padding: 18px 24px;",
                    Children =
                    [
                        new PadlockToggle
                        {
                            DefaultLocked = true,
                            Size = 108f,
                            AccentColor = Oklch.ToColor(0.64, 0.19, 152),
                            LockedLabel = "Encrypted",
                            UnlockedLabel = "Plaintext",
                            LockedDescription = "End-to-end vault active",
                            UnlockedDescription = "Keys unlocked locally",
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-center rounded-panel border border-border-subtle bg-surface-muted",
                    Style = "padding: 18px 24px;",
                    Children =
                    [
                        new PadlockToggle
                        {
                            DefaultLocked = false,
                            Size = 108f,
                            MotionLevel = ArcMotionLevel.Reduced,
                            LockedLabel = "Reduced motion",
                            UnlockedLabel = "Reduced motion",
                            LockedDescription = "Locked — instant snap, zero loop",
                            UnlockedDescription = "Unlocked — instant snap, zero loop",
                        },
                    ],
                },
            ],
        };
    }
}
