using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using ArcSlider = AwA.Arc.Slider;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class SheetStackDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-surfaces",
            "SheetStack",
            new SpecialDemoItem(
                "SheetStack",
                "iOS-style nested modal sheet stack with continuous depth scaling, top-edge peek, darkening dim, pull-down-to-dismiss rubber-band physics, and responsive Sheet/Dialog modes.",
                static () => new SheetStackDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="SheetStack"/> recreating all 5 official demos:
/// Preview, Dialogs, Events, Narrow, and Reduced motion.
/// </summary>
public sealed partial class SheetStackDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Three levels deep — Account → Your profile → Pick avatar — with responsive Auto/Sheets/Dialogs switching, draft editing, code-drawn avatars, and continuous pull-down-to-dismiss."),
        ("Dialogs", "Always centered 440 px dialogs with descriptions, custom close labels (Done / Done with all), a drag-excluded volume slider, and a non-dismissible confirmation level."),
        ("Events", "Bike-rental filter flow in Sheet mode with programmatic Push, PopTo, and Close controls alongside a live StackChanged reason log."),
        ("Narrow", "A 360 × 560 phone-sized container in Auto mode: because the container is below the 640 px breakpoint, every level presents as a full-width bottom sheet with a grabber."),
        ("Reduced motion", "Under Reduced motion, levels fade in place (210 ms in, 140 ms out) and levels below only darken with no scale or peek; dragging still works and snaps back cleanly."),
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
            btn.Attributes["data-slot"] = $"sheet-stack-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new SheetStackDialogsDemoView { Key = "ss-tab-dialogs" },
            2 => new SheetStackEventsDemoView { Key = "ss-tab-events" },
            3 => new SheetStackNarrowDemoView { Key = "ss-tab-narrow" },
            4 => new SheetStackReducedMotionDemoView { Key = "ss-tab-reduced" },
            _ => new SheetStackPreviewDemoView { Key = "ss-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 560px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-1",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[560px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> account settings flow.</summary>
internal sealed partial class SheetStackPreviewDemoView : Component
{
    private static readonly SegmentedOption[] s_modeOptions =
    [
        new("Auto", "Auto"),
        new("Sheet", "Sheets"),
        new("Dialog", "Dialogs"),
    ];

    private readonly State<string> _name = new(SheetStackSamples.Name);
    private readonly State<string> _role = new(SheetStackSamples.Role);
    private readonly State<SheetStackSampleAvatar?> _avatar = new(SheetStackSamples.DefaultAvatar);

    private readonly State<string> _draftName = new(SheetStackSamples.Name);
    private readonly State<string> _draftRole = new(SheetStackSamples.Role);
    private readonly State<SheetStackSampleAvatar?> _draftAvatar = new(SheetStackSamples.DefaultAvatar);
    private readonly State<SheetStackSampleAvatar?> _pickerChoice = new(SheetStackSamples.DefaultAvatar);

    private readonly State<bool> _offline = new(true);
    private readonly State<bool> _spell = new(false);
    private readonly State<string> _modeValue = new("Auto");
    private readonly State<string> _status = new(SheetStackSamples.Intro);

    private SheetStack? _stack;

    private void OnStackChanged(SheetStackChangedEventArgs e)
    {
        if (Contains(e.NewStack, "profile") && !Contains(e.OldStack, "profile"))
        {
            _draftName.Value = _name.Peek();
            _draftRole.Value = _role.Peek();
            _draftAvatar.Value = _avatar.Peek();
        }
        if (Contains(e.NewStack, "avatar") && !Contains(e.OldStack, "avatar"))
        {
            _pickerChoice.Value = _draftAvatar.Peek();
        }
    }

    private void OnSave()
    {
        string trimmedName = (_draftName.Peek() ?? "").Trim();
        if (trimmedName.Length == 0) return;
        _name.Value = trimmedName;
        _role.Value = (_draftRole.Peek() ?? "").Trim();
        _avatar.Value = _draftAvatar.Peek();
        _stack?.Pop();
        _status.Value = SheetStackSamples.Saved;
    }

    private void OnUsePhoto()
    {
        _draftAvatar.Value = _pickerChoice.Peek();
        _stack?.Pop();
    }

    private void OnRemovePhoto()
    {
        _draftAvatar.Value = null;
        _pickerChoice.Value = null;
        _stack?.Pop();
        _status.Value = SheetStackSamples.Cleared;
    }

    private void OnReset()
    {
        _name.Value = SheetStackSamples.Name;
        _role.Value = SheetStackSamples.Role;
        _avatar.Value = SheetStackSamples.DefaultAvatar;
        _draftName.Value = SheetStackSamples.Name;
        _draftRole.Value = SheetStackSamples.Role;
        _draftAvatar.Value = SheetStackSamples.DefaultAvatar;
        _pickerChoice.Value = SheetStackSamples.DefaultAvatar;
        _offline.Value = true;
        _spell.Value = false;
        _modeValue.Value = "Auto";
        _stack?.Close();
        _status.Value = SheetStackSamples.ResetDone;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string name = _name.Value;
        string role = _role.Value;
        var avatar = _avatar.Value;
        string draftName = _draftName.Value;
        string draftRole = _draftRole.Value;
        var draftAvatar = _draftAvatar.Value;
        var pickerChoice = _pickerChoice.Value;
        bool offline = _offline.Value;
        bool spell = _spell.Value;
        string modeKey = _modeValue.Value;
        var mode = modeKey switch
        {
            "Sheet" => SheetStackMode.Sheet,
            "Dialog" => SheetStackMode.Dialog,
            _ => SheetStackMode.Auto,
        };

        string trimmedDraftName = draftName.Trim();
        bool canSave = trimmedDraftName.Length > 0 &&
                       (!string.Equals(trimmedDraftName, name, StringComparison.Ordinal)
                        || !string.Equals(draftRole.Trim(), role, StringComparison.Ordinal)
                        || !ReferenceEquals(draftAvatar, avatar));

        var sheets = new SheetStackSheet[]
        {
            new("account", "Account")
            {
                Content = BuildAccountBody(avatar, name, role, offline, spell, tokens),
            },
            new("profile", "Your profile")
            {
                BackLabel = "Details",
                Content = BuildProfileBody(draftAvatar, draftName, draftRole, tokens),
                Footer = new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Disabled = !canSave,
                    OnClick = _ => OnSave(),
                    Children = [new UIText("Save changes")],
                },
            },
            new("avatar", "Pick avatar")
            {
                Content = BuildAvatarPickerBody(pickerChoice, name, tokens),
                Footer = new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            OnClick = _ => OnRemovePhoto(),
                            Children = [new UIText("Remove photo")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            OnClick = _ => OnUsePhoto(),
                            Children = [new UIText("Use photo")],
                        },
                    ],
                },
            },
        };

        var openSettingsBtn = new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Rest = new AttributeDictionary { ["data-open-sheet"] = "account" },
            Children = [new UIText("Open settings")],
        };

        var stage = new Div
        {
            Class = "w-full overflow-hidden rounded-surface border border-border bg-surface-muted",
            Style = "height: 580px;",
            Children =
            [
                new SheetStack
                {
                    IsContained = true,
                    Mode = mode,
                    Sheets = sheets,
                    StackChanged = OnStackChanged,
                    OnReady = s => _stack = s,
                    Content = new Div
                    {
                        Class = "flex flex-col items-center justify-center p-6 text-center",
                        Style = "gap: 14px;",
                        Children =
                        [
                            SheetStackSamples.BuildAvatarNode(avatar, name, 72.0, tokens),
                            new Div
                            {
                                Class = "flex flex-col items-center gap-0.5",
                                Children =
                                [
                                    new UIText(name)
                                    {
                                        Class = "text-foreground font-medium",
                                        Style = FormattableString.Invariant($"font-size: {tokens.TypeLG:0.##}px;"),
                                    },
                                    new UIText($"{role} · {SheetStackSamples.Team}")
                                    {
                                        Class = "text-secondary",
                                        Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px;"),
                                    },
                                ],
                            },
                            openSettingsBtn,
                        ],
                    },
                },
            ],
        };

        var controlsBar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 w-full",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_modeOptions,
                            Value = modeKey,
                            ValueChanged = v => _modeValue.Value = v,
                            Size = ControlSize.Small,
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => OnReset(),
                            Children =
                            [
                                new AwAUI.UI.Svg(ArcIcons.RotateCcw) { Class = "size-4 shrink-0 pointer-events-none" },
                                new UIText("Reset"),
                            ],
                        },
                    ],
                },
                new UIText(_status.Value)
                {
                    Class = "text-xs text-muted",
                    Style = "font-size: 12px;",
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col",
            Style = "max-width: 744px; gap: 12px;",
            Children = [stage, controlsBar],
        };
    }

    private Node BuildAccountBody(
        SheetStackSampleAvatar? avatar,
        string name,
        string role,
        bool offline,
        bool spell,
        ArcDesignTokens tokens)
    {
        var profileRow = new UIButton
        {
            Class = "flex w-full items-center gap-3 rounded-panel border border-border bg-transparent text-left hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = "padding: 10px 12px;",
            Children =
            [
                SheetStackSamples.BuildAvatarNode(avatar, name, 44.0, tokens),
                new Div
                {
                    Class = "flex flex-1 min-w-0 flex-col",
                    Children =
                    [
                        new UIText(name)
                        {
                            Class = "text-foreground font-medium",
                            Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px;"),
                        },
                        new UIText(role)
                        {
                            Class = "text-secondary",
                            Style = FormattableString.Invariant($"font-size: {tokens.TypeXS:0.##}px;"),
                        },
                    ],
                },
                new AwAUI.UI.Svg(ArcIcons.ChevronRight) { Class = "size-[18px] shrink-0 text-muted pointer-events-none" },
            ],
        };
        profileRow.Attributes["type"] = "button";
        profileRow.Attributes["data-open-sheet"] = "profile";
        profileRow.Attributes["aria-label"] = $"{name}, {role}";

        return new Div
        {
            Class = "flex flex-col",
            Style = "gap: 14px;",
            Children =
            [
                profileRow,
                new Div
                {
                    Class = "flex flex-col rounded-panel border border-border overflow-hidden",
                    Children =
                    [
                        BuildSwitchRow("Offline copies", "Keep recent notes on this device", offline, v =>
                        {
                            _offline.Value = v;
                            _status.Value = SheetStackSamples.Toggled("Offline copies", v);
                        }, tokens),
                        new Div { Class = "h-px w-full bg-border-subtle" },
                        BuildSwitchRow("Spell check", "Underline unknown words while typing", spell, v =>
                        {
                            _spell.Value = v;
                            _status.Value = SheetStackSamples.Toggled("Spell check", v);
                        }, tokens),
                    ],
                },
            ],
        };
    }

    private static Node BuildSwitchRow(string title, string subtitle, bool isChecked, Action<bool> onChanged, ArcDesignTokens tokens) => new Div
    {
        Class = "flex items-center justify-between gap-3",
        Style = "padding: 12px 14px;",
        Children =
        [
            new Div
            {
                Class = "flex flex-col min-w-0 flex-1",
                Children =
                [
                    new UIText(title)
                    {
                        Class = "text-foreground font-medium",
                        Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px;"),
                    },
                    new UIText(subtitle)
                    {
                        Class = "text-secondary",
                        Style = FormattableString.Invariant($"font-size: {tokens.TypeXS:0.##}px;"),
                    },
                ],
            },
            new ArcSwitch
            {
                Checked = isChecked,
                CheckedChanged = onChanged,
            },
        ],
    };

    private Node BuildProfileBody(SheetStackSampleAvatar? draftAvatar, string draftName, string draftRole, ArcDesignTokens tokens) => new Div
    {
        Class = "flex flex-col",
        Style = "gap: 14px;",
        Children =
        [
            new Div
            {
                Class = "flex flex-col items-center gap-1.5",
                Style = "margin: 4px 0 2px 0;",
                Children =
                [
                    SheetStackSamples.BuildAvatarNode(draftAvatar, draftName, 76.0, tokens),
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Class = "text-accent-strong",
                        Rest = new AttributeDictionary { ["data-open-sheet"] = "avatar" },
                        Children = [new UIText("Pick avatar")],
                    },
                ],
            },
            BuildField("Name", draftName, v => _draftName.Value = v, tokens),
            BuildField("Title", draftRole, v => _draftRole.Value = v, tokens),
        ],
    };

    private static Node BuildField(string label, string value, Action<string> onChanged, ArcDesignTokens tokens) => new Div
    {
        Class = "flex flex-col gap-1.5",
        Children =
        [
            new UIText(label)
            {
                Class = "text-foreground font-medium",
                Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px;"),
            },
            new ArcInput
            {
                Value = value,
                ValueChanged = onChanged,
            },
        ],
    };

    private Node BuildAvatarPickerBody(SheetStackSampleAvatar? selected, string name, ArcDesignTokens tokens)
    {
        var items = new NodeList(SheetStackSamples.Avatars.Count);
        for (int i = 0; i < SheetStackSamples.Avatars.Count; i++)
        {
            var choice = SheetStackSamples.Avatars[i];
            bool isSelected = ReferenceEquals(choice, selected);
            var radioBtn = new UIButton
            {
                Key = choice.Id,
                Class = "relative flex items-center justify-center rounded-pill bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = FormattableString.Invariant(
                    $"width: 96px; height: 96px; padding: 5px; box-sizing: border-box; border: 2px solid {(isSelected ? Css(tokens.Accent) : "transparent")};"),
                OnClick = _ => _pickerChoice.Value = choice,
                Children =
                [
                    new Div
                    {
                        Style = FormattableString.Invariant($"transform: scale({(isSelected ? 0.94 : 1.0):0.##});"),
                        Children = [SheetStackSamples.BuildAvatarNode(choice, name, 86.0, tokens)],
                    },
                ],
            };
            radioBtn.Attributes["type"] = "button";
            radioBtn.Attributes["role"] = "radio";
            radioBtn.Attributes["aria-checked"] = isSelected ? "true" : "false";
            radioBtn.Attributes["aria-label"] = choice.Name;
            items.Add(radioBtn);
        }

        return new Div
        {
            Class = "grid grid-cols-3 justify-items-center",
            Style = "gap: 12px; margin: 4px 4px 8px 4px;",
            Children = items,
        };
    }

    private static bool Contains(IReadOnlyList<string> items, string id)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i], id, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    private static string Css(Color c)
    {
        int r = Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return FormattableString.Invariant($"rgb({r},{g},{b})");
    }
}

/// <summary>Official <c>Dialogs.axaml</c> / <c>Dialogs.axaml.cs</c> demo.</summary>
internal sealed partial class SheetStackDialogsDemoView : Component
{
    private readonly State<double> _volume = new(60.0);
    private SheetStack? _stack;

    protected override Node Build()
    {
        var labels = new SheetStackLabels
        {
            Close = "Done",
            CloseAll = "Done with all",
        };

        var sheets = new SheetStackSheet[]
        {
            new("studio", "Studio B")
            {
                Description = "Booked until 4 p.m. by the podcast team.",
                Content = new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 12px;",
                    Children =
                    [
                        new UIText("Monitor volume") { Class = "text-sm font-medium text-foreground" },
                        new Div
                        {
                            Attributes = { ["data-sheet-drag-excluded"] = "true" },
                            Children =
                            [
                                new ArcSlider
                                {
                                    Min = 0.0,
                                    Max = 100.0,
                                    Value = _volume.Value,
                                    ValueChanged = v => _volume.Value = v,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-start",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Danger,
                                    Rest = new AttributeDictionary { ["data-open-sheet"] = "release" },
                                    Children = [new UIText("Release the room")],
                                },
                            ],
                        },
                    ],
                },
            },
            new("release", "Release Studio B?")
            {
                IsDismissible = false,
                Description = "The remaining 90 minutes go back to the shared calendar.",
                Footer = new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            OnClick = _ => _stack?.Pop(),
                            Children = [new UIText("Keep it")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Danger,
                            OnClick = _ => _stack?.Close(),
                            Children = [new UIText("Release")],
                        },
                    ],
                },
            },
        };

        return new Div
        {
            Class = "w-full overflow-hidden rounded-surface border border-border bg-surface-muted",
            Style = "max-width: 744px; height: 460px;",
            Children =
            [
                new SheetStack
                {
                    IsContained = true,
                    Mode = SheetStackMode.Dialog,
                    Labels = labels,
                    Sheets = sheets,
                    OnReady = s => _stack = s,
                    Content = new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Rest = new AttributeDictionary { ["data-open-sheet"] = "studio" },
                        Children = [new UIText("Room settings")],
                    },
                },
            ],
        };
    }
}

/// <summary>Official <c>Events.axaml</c> / <c>Events.axaml.cs</c> bike-rental filter flow with live reason log.</summary>
internal sealed partial class SheetStackEventsDemoView : Component
{
    private readonly List<string> _lines = new();
    private readonly State<string> _log = new("Open a sheet or click a control on the right.");
    private SheetStack? _stack;

    private void OnStackChanged(SheetStackChangedEventArgs e)
    {
        string stack = e.NewStack.Count == 0 ? "(closed)" : string.Join(" › ", e.NewStack);
        _lines.Insert(0, $"{e.Reason}: {stack}");
        if (_lines.Count > 8)
        {
            _lines.RemoveAt(_lines.Count - 1);
        }
        _log.Value = string.Join("\n", _lines);
    }

    protected override Node Build()
    {
        var sheets = new SheetStackSheet[]
        {
            new("filters", "Filters")
            {
                BackLabel = "Filters",
                Content = new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Class = "w-full",
                            Rest = new AttributeDictionary { ["data-open-sheet"] = "frame" },
                            Children = [new UIText("Frame size")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Class = "w-full",
                            Rest = new AttributeDictionary { ["data-open-sheet"] = "dock" },
                            Children = [new UIText("Pick-up dock")],
                        },
                    ],
                },
            },
            new("frame", "Frame size")
            {
                Content = new Div
                {
                    Class = "flex flex-col items-start gap-2",
                    Children =
                    [
                        new UIText("Riders between 165 and 180 cm usually fit a medium frame.")
                        {
                            Class = "text-sm text-secondary",
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Rest = new AttributeDictionary { ["data-open-sheet"] = "chart" },
                            Children = [new UIText("Size chart")],
                        },
                    ],
                },
            },
            new("chart", "Size chart")
            {
                Content = new UIText("S: under 165 cm · M: 165 to 180 cm · L: over 180 cm")
                {
                    Class = "text-sm text-foreground",
                },
            },
            new("dock", "Pick-up dock")
            {
                Content = new UIText("Harbor Gate, Old Mill and Lantern Square have bikes right now.")
                {
                    Class = "text-sm text-foreground",
                },
            },
        };

        return new Div
        {
            Class = "w-full",
            Style = "display: grid; grid-template-columns: 1fr 220px; gap: 16px; max-width: 744px;",
            Children =
            [
                new Div
                {
                    Class = "w-full overflow-hidden rounded-surface border border-border bg-surface-muted",
                    Style = "height: 460px;",
                    Children =
                    [
                        new SheetStack
                        {
                            IsContained = true,
                            Mode = SheetStackMode.Sheet,
                            Sheets = sheets,
                            StackChanged = OnStackChanged,
                            OnReady = s => _stack = s,
                            Content = new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Rest = new AttributeDictionary { ["data-open-sheet"] = "filters" },
                                Children = [new UIText("Filter bikes")],
                            },
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _stack?.SetStack(["filters", "frame", "chart"]),
                            Children = [new UIText("Push size chart")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _stack?.PopTo("filters"),
                            Children = [new UIText("Pop to filters")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _stack?.Close(),
                            Children = [new UIText("Close all")],
                        },
                        new UIText("Events")
                        {
                            Class = "text-sm font-medium text-foreground",
                            Style = "margin-top: 8px;",
                        },
                        new UIText(_log.Value)
                        {
                            Class = "text-xs text-secondary",
                            Style = "white-space: pre-line; line-height: 18px;",
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Narrow.axaml</c> 360×560 phone-sized order flow in Auto mode.</summary>
internal sealed partial class SheetStackNarrowDemoView : Component
{
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    protected override Node Build()
    {
        var sheets = new SheetStackSheet[]
        {
            new("order", "Order 1042")
            {
                Content = new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new UIText("2 × oat flat white, 1 × rye bun") { Class = "text-sm text-foreground" },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Class = "w-full",
                            Rest = new AttributeDictionary { ["data-open-sheet"] = "time" },
                            Children = [new UIText("Pickup time")],
                        },
                    ],
                },
            },
            new("time", "Pickup time")
            {
                BackLabel = "Time",
                Content = new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new UIText("Ready in about 12 minutes at the side counter.") { Class = "text-sm text-foreground" },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Class = "w-full",
                            Rest = new AttributeDictionary { ["data-open-sheet"] = "map" },
                            Children = [new UIText("Counter map")],
                        },
                    ],
                },
            },
            new("map", "Counter map")
            {
                Content = new UIText("Enter by the bakery door; the counter is past the plants on your left.")
                {
                    Class = "text-sm text-foreground",
                },
            },
        };

        return new Div
        {
            Class = "overflow-hidden rounded-surface border border-border bg-surface-muted",
            Style = "width: 360px; height: 560px;",
            Children =
            [
                new SheetStack
                {
                    IsContained = true,
                    Mode = SheetStackMode.Auto,
                    MotionLevel = MotionLevelOverride,
                    Sheets = sheets,
                    Content = new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Rest = new AttributeDictionary { ["data-open-sheet"] = "order" },
                        Children = [new UIText("View order")],
                    },
                },
            ],
        };
    }
}

/// <summary>Official <c>ReducedMotion.axaml</c> 360×560 order flow under Reduced motion.</summary>
internal sealed partial class SheetStackReducedMotionDemoView : Component
{
    protected override Node Build() => new SheetStackNarrowDemoView
    {
        MotionLevelOverride = ArcMotionLevel.Reduced,
    };
}
