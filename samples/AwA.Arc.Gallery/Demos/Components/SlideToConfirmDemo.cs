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
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class SlideToConfirmDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "SlideToConfirm",
            new SpecialDemoItem(
                "SlideToConfirm",
                "Tactile slide-to-confirm capsule with spring-chasing liquid fill, neck pinch, outward track swell, rubber-band stretch, retreating confirmation spinner, and chevron-to-check morph.",
                static () => new SlideToConfirmDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="SlideToConfirm"/> recreating all 3 official demos:
/// Preview, States, and Accent.
/// </summary>
public sealed partial class SlideToConfirmDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "A 400 px payment card: payee, two details, the slider and a note. The made-up payment takes 1.1 s, and the card returns to its idle state 2.6 s after it succeeds. Drag the thumb to the end, or focus it and hold Space."),
        ("States", "Top: an action that always fails after 0.9 s, so the error label replaces the instruction until the next slide. Bottom: a disabled slider rendered at 52% opacity."),
        ("Accent", "AccentColor recolors the liquid and the success circle; the track, the thumb and the text keep the theme. These two stay confirmed until you press Reset."),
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
            btn.Attributes["data-slot"] = $"slide-to-confirm-demo-tab-{Tabs[i].Label.ToLowerInvariant()}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new SlideToConfirmStatesDemoView { Key = "stc-tab-states" },
            2 => new SlideToConfirmAccentDemoView { Key = "stc-tab-accent" },
            _ => new SlideToConfirmPreviewDemoView { Key = "stc-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 380px;",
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
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: 400 px payment card with 1.1 s confirm &amp; 2.6 s auto-reset.</summary>
internal sealed partial class SlideToConfirmPreviewDemoView : Component
{
    private static Task SimulatePaymentAsync() => Task.Delay(1100);

    protected override Node Build()
    {
        return new Div
        {
            Class = "w-full border border-border bg-surface",
            Style = "max-width: 400px; margin: 8px; padding: 24px; border-radius: 24px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 20px;",
                    Children =
                    [
                        // Header row: gradient avatar, payee & subtitle, $86.00 amount
                        new Div
                        {
                            Class = "flex items-center",
                            Style = "gap: 12px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "shrink-0 rounded-full",
                                    Style = "width: 44px; height: 44px; background: linear-gradient(135deg, #FFB44C 0%, #F2637E 55%, #6A5BF0 100%);",
                                },
                                new Div
                                {
                                    Class = "flex min-w-0 flex-1 flex-col",
                                    Style = "gap: 2px;",
                                    Children =
                                    [
                                        new UIText("Noor Haddad")
                                        {
                                            Class = "font-medium text-foreground truncate",
                                            Style = "font-size: 15px; letter-spacing: -0.45px;",
                                        },
                                        new UIText("Pottery class, 4 sessions")
                                        {
                                            Class = "text-secondary truncate",
                                            Style = "font-size: 13px;",
                                        },
                                    ],
                                },
                                new UIText("$86.00")
                                {
                                    Class = "shrink-0 font-medium text-foreground",
                                    Style = "font-size: 20px; font-variant-numeric: tabular-nums;",
                                },
                            ],
                        },
                        // Details divider + 2 rows
                        new Div
                        {
                            Class = "flex flex-col border-t border-border-subtle",
                            Style = "padding: 12px 0 4px 0; gap: 8px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-3",
                                    Children =
                                    [
                                        new UIText("From") { Class = "text-secondary", Style = "font-size: 13px;" },
                                        new UIText("Linen savings ··2207")
                                        {
                                            Class = "text-foreground",
                                            Style = "font-size: 13px; font-variant-numeric: tabular-nums;",
                                        },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-3",
                                    Children =
                                    [
                                        new UIText("Arrives") { Class = "text-secondary", Style = "font-size: 13px;" },
                                        new UIText("Within a minute") { Class = "text-foreground", Style = "font-size: 13px;" },
                                    ],
                                },
                            ],
                        },
                        // Payment slider
                        new SlideToConfirm
                        {
                            Label = "Slide to pay $86",
                            PendingLabel = "Paying",
                            ConfirmedLabel = "Paid to Noor",
                            ErrorLabel = "Not paid, slide to retry",
                            ConfirmAction = SimulatePaymentAsync,
                            ResetAfter = TimeSpan.FromMilliseconds(2600),
                        },
                        // Footer note
                        new UIText("Sample payment. Nothing is charged.")
                        {
                            Class = "text-center text-muted truncate",
                            Style = "font-size: 12px;",
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>States.axaml</c> / <c>States.axaml.cs</c>: failing action slider + disabled slider.</summary>
internal sealed partial class SlideToConfirmStatesDemoView : Component
{
    private static async Task UnlockAsync()
    {
        await Task.Delay(900);
        throw new InvalidOperationException("The door controller did not answer.");
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center",
            Style = "width: 350px; margin: 16px; gap: 20px;",
            Children =
            [
                new SlideToConfirm
                {
                    Width = 350,
                    Label = "Slide to unlock door 3",
                    PendingLabel = "Unlocking",
                    ConfirmedLabel = "Unlocked",
                    ErrorLabel = "Door offline, slide to retry",
                    ConfirmAction = UnlockAsync,
                },
                new SlideToConfirm
                {
                    Width = 350,
                    Label = "Slide to start shift",
                    IsEnabled = false,
                },
            ],
        };
    }
}

/// <summary>Official <c>Accent.axaml</c> / <c>Accent.axaml.cs</c>: green &amp; violet AccentColor sliders + Reset button.</summary>
internal sealed partial class SlideToConfirmAccentDemoView : Component
{
    private SlideToConfirm? _green;
    private SlideToConfirm? _violet;

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col",
            Style = "width: 350px; margin: 16px; gap: 20px;",
            Children =
            [
                new SlideToConfirm
                {
                    Width = 350,
                    Label = "Slide to approve",
                    ConfirmedLabel = "Approved",
                    AccentColor = Color.Parse("#22A06B"),
                    OnReady = s => _green = s,
                },
                new SlideToConfirm
                {
                    Width = 350,
                    Label = "Slide to publish",
                    ConfirmedLabel = "Published",
                    AccentColor = Color.Parse("#7747FF"),
                    OnReady = s => _violet = s,
                },
                new Div
                {
                    Class = "flex justify-end",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _green?.Reset();
                                _violet?.Reset();
                            },
                            Children = [new UIText("Reset")],
                        },
                    ],
                },
            ],
        };
    }
}
