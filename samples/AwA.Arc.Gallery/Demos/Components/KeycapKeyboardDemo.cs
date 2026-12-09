using System;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class KeycapKeyboardDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-type",
            "KeycapKeyboard",
            new SpecialDemoItem(
                "KeycapKeyboard",
                "Sculpted 3D mechanical keycaps with realistic wall skirt, dished face, specular highlight, under-key glow, spring-morphed board transitions, blur-fade typing display, shortcut highlighting, and modifier bindings.",
                static () => new KeycapKeyboardDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="KeycapKeyboard"/> recreating all 4 official demos:
/// Preview, Letters, Macro pad, and Shortcut.
/// </summary>
public sealed partial class KeycapKeyboardDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Tracking=\"Window\" hears typing anywhere on the page (never stealing from text fields). Switch between Compact 60% and Letters to watch the plate morph on a critically damped spring."),
        ("Letters", "Three rows of letters, Shift, Delete, and a space bar at 640 px max width. Click any key, or focus the board and type."),
        ("Macro pad", "One custom row (\"g o ! backspace\") builds a compact four-key macro pad with ShowsText=\"False\" while binding Value externally."),
        ("Shortcut", "Shortcut=\"Ctrl+Shift+P\" lights its combination in the accent; bindings print what keys do while their modifiers are held (click ctrl to latch it)."),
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
            btn.Attributes["data-slot"] = $"keycap-keyboard-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new KeycapKeyboardLettersView { Key = "kk-tab-letters" },
            2 => new KeycapKeyboardMacroPadView { Key = "kk-tab-macropad" },
            3 => new KeycapKeyboardShortcutView { Key = "kk-tab-shortcut" },
            _ => new KeycapKeyboardPreviewView { Key = "kk-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 440px;",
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
                    Class = "max-w-[560px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: window-tracking keyboard with Compact/Letters switcher.</summary>
internal sealed partial class KeycapKeyboardPreviewView : Component
{
    private static readonly SegmentedOption[] s_layoutOptions =
    [
        new("Compact", "Compact"),
        new("Letters", "Letters"),
    ];

    private readonly State<string> _layoutKey = new("Compact");

    protected override Node Build()
    {
        var layout = string.Equals(_layoutKey.Value, "Letters", StringComparison.Ordinal)
            ? KeycapLayout.Letters
            : KeycapLayout.Compact;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width:760px;",
            Children =
            [
                new KeycapKeyboard
                {
                    Layout = layout,
                    Tracking = KeycapTracking.Window,
                    Placeholder = "Press any key to try it",
                    MaxBoardWidth = 760,
                },
                new ArcSegmentedControl
                {
                    Options = s_layoutOptions,
                    Value = _layoutKey.Value,
                    ValueChanged = v => _layoutKey.Value = v,
                    Size = ControlSize.Small,
                },
            ],
        };
    }
}

/// <summary>Official <c>Letters.axaml</c>: letters-only board with Shift, Delete, and Space.</summary>
internal sealed partial class KeycapKeyboardLettersView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex w-full justify-center",
        Style = "max-width:640px;",
        Children =
        [
            new KeycapKeyboard
            {
                Layout = KeycapLayout.Letters,
                Placeholder = "Click a key or focus and type",
                MaxBoardWidth = 640,
            },
        ],
    };
}

/// <summary>Official <c>MacroPad.axaml</c>: single custom row with external Value display.</summary>
internal sealed partial class KeycapKeyboardMacroPadView : Component
{
    private static readonly KeycapRow[] s_macroRows = [new("g o ! backspace")];
    private readonly State<string> _value = new(string.Empty);

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col items-center gap-3.5",
        Style = "max-width:420px;",
        Children =
        [
            new KeycapKeyboard
            {
                ShowsText = false,
                Label = "Macro pad",
                MaxBoardWidth = 420,
                Rows = s_macroRows,
                OnValueChanged = v => _value.Value = v,
            },
            new UIText($"Value: {_value.Value}")
            {
                Class = "text-center font-mono text-sm text-secondary",
            },
        ],
    };
}

/// <summary>Official <c>Shortcut.axaml</c>: Windows layout + function row + Ctrl+Shift+P shortcut + 6 modifier bindings.</summary>
internal sealed partial class KeycapKeyboardShortcutView : Component
{
    private static readonly KeycapBinding[] s_bindings =
    [
        new("Ctrl+C", "Copy"),
        new("Ctrl+V", "Paste"),
        new("Ctrl+Z", "Undo"),
        new("Ctrl+S", "Save"),
        new("Ctrl+F", "Find"),
        new("F1", "Help"),
    ];

    protected override Node Build() => new Div
    {
        Class = "flex w-full justify-center",
        Style = "max-width:760px;",
        Children =
        [
            new KeycapKeyboard
            {
                Shortcut = "Ctrl+Shift+P",
                Platform = KeycapPlatform.Windows,
                ShowsFunctionRow = true,
                ShowsText = false,
                Label = "Editor shortcuts",
                MaxBoardWidth = 760,
                Bindings = s_bindings,
            },
        ],
    };
}
