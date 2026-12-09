using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class OrbitLogosDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-playful",
            "OrbitLogos",
            new SpecialDemoItem(
                "OrbitLogos",
                "Concentric counter-rotating brand emblem rings (64 s inner CW, 88 s outer CCW) with spin-damping springs on hover, gliding category filter pill, inner-ring gap step-aside, accent tether connector, and interactive detail card.",
                static () => new OrbitLogosDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="OrbitLogos"/> recreating all 3 official demos:
/// Preview, Center, and Connect.
/// </summary>
public sealed partial class OrbitLogosDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Fourteen integrations across five categories with 24×24 SVG marks: colored brands keep their tint while monochrome marks follow theme foreground. Hover to ease to a halt, filter by category, pick any logo, or step with arrow keys."),
        ("Center", "Custom center hub mark (Acme), half-speed rotation (Speed = 0.5), Quillpen pre-opened via DefaultSelected, and a page-level Switch pausing the orbit."),
        ("Connect", "Custom async ConnectHandler and controlled SelectedId: Open Parcel or Close from outside, watch selection status update, and test Connect (first attempt refuses to demonstrate Try again, second connects)."),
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
            btn.Attributes["data-slot"] = $"orbit-logos-demo-tab-{Tabs[i].Label.ToLowerInvariant()}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new OrbitLogosCenterView { Key = "ol-tab-center" },
            2 => new OrbitLogosConnectView { Key = "ol-tab-connect" },
            _ => new OrbitLogosPreviewView { Key = "ol-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 520px;",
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
                    Class = "max-w-[640px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c>: 14 integrations over 5 categories.</summary>
internal sealed partial class OrbitLogosPreviewView : Component
{
    protected override Node Build() => new Div
    {
        Class = "w-full",
        Style = "max-width: 900px;",
        Children =
        [
            new OrbitLogos
            {
                Logos = OrbitLogosMarks.PreviewLogos,
            },
        ],
    };
}

/// <summary>Official <c>Center.axaml</c>: custom Acme center mark, Speed=0.5, DefaultSelected=Quillpen, Pause switch.</summary>
internal sealed partial class OrbitLogosCenterView : Component
{
    private readonly State<bool> _paused = new(false);

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col gap-4",
        Style = "max-width: 900px;",
        Children =
        [
            new ArcSwitch
            {
                Label = "Pause the orbit",
                Checked = _paused.Value,
                CheckedChanged = v => _paused.Value = v,
            },
            new OrbitLogos
            {
                Speed = 0.5,
                DefaultSelected = "Quillpen",
                IsPaused = _paused.Value,
                Center = new UIText("Acme")
                {
                    Class = "text-lg font-semibold text-foreground select-none",
                },
                Logos = OrbitLogosMarks.CenterLogos,
            },
        ],
    };
}

/// <summary>Official <c>Connect.axaml</c> / <c>Connect.axaml.cs</c>: controlled selection + failing-then-succeeding ConnectHandler.</summary>
internal sealed partial class OrbitLogosConnectView : Component
{
    private readonly State<string?> _selectedId = new((string?)null);
    private readonly State<string> _status = new("");
    private int _attempts;

    private async Task ConnectAsync(OrbitLogo logo)
    {
        // Stand-in for an API call: the first attempt fails so "Could not connect" / "Try again" shows, the second connects.
        await Task.Delay(1200);
        if (_attempts++ == 0)
        {
            throw new InvalidOperationException("Refused for the demo.");
        }
    }

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col gap-4",
        Style = "max-width: 900px;",
        Children =
        [
            new Div
            {
                Class = "flex flex-wrap items-center gap-2",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _selectedId.Value = "parcel";
                            _status.Value = "Opened Parcel (index 0)";
                        },
                        Children = [new UIText("Open Parcel")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _selectedId.Value = null;
                            _status.Value = "Closed";
                        },
                        Children = [new UIText("Close")],
                    },
                    new UIText(_status.Value)
                    {
                        Class = "text-sm text-secondary",
                    },
                ],
            },
            new OrbitLogos
            {
                Label = "Shipping tools",
                SelectedId = _selectedId.Value,
                Logos = OrbitLogosMarks.ConnectLogos,
                ConnectHandler = ConnectAsync,
                OnSelectionChanged = (logo, index) =>
                {
                    _selectedId.Value = logo?.Key;
                    _status.Value = logo is null ? "Closed" : $"Opened {logo.Name} (index {index})";
                },
            },
        ],
    };
}
