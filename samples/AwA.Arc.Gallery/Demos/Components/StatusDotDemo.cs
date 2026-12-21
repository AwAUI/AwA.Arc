using System;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class StatusDotDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("status-dot", BuildSpec);

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Live status morphing",
                "Switch between all five presets and a custom state. Each state carries its own geometric shape, morphs in place, and springs the label width so neighboring text never jumps.",
                _ => new StatusDotInteractiveShowcase(),
                """
                <StatusDot Status="online" Announce="true" />
                <StatusDot Status="busy" />
                <StatusDot Status="away" />
                <StatusDot Status="degraded" />
                <StatusDot Status="offline" />
                """,
                IsHero: true),
            new(
                "Service health list",
                "Keep pulse on the overall summary and turn it off on individual rows so the list stays calm.",
                _ => new StatusDotServiceListShowcase(),
                """
                new StatusDot { Status = "online", Label = "Operational", Size = StatusDotSize.Sm, Pulse = false };
                new StatusDot { Status = "degraded", Size = StatusDotSize.Sm };
                new StatusDot { Status = "offline", Label = "Down", Size = StatusDotSize.Sm };
                """),
            new(
                "Presence on avatars, sizes & custom status",
                "Use ShowLabel = false on avatars so the label stays in the accessible tree while only the dot is shown.",
                _ => new StatusDotVariantsShowcase(),
                """
                new StatusDot { Status = "away", ShowLabel = false };
                new StatusDot { Status = "maintenance", Label = "Scheduled maintenance", Tone = StatusDotTone.Info, Shape = StatusDotShape.Ring };
                """),
        ],
        [
            new("Status", "string", "\"online\"", "Preset (online, busy, away, degraded, offline) or custom status key."),
            new("Label", "string?", "Preset / Capitalized", "Custom visible and spoken label (e.g. Operational or Busy until 3 pm)."),
            new("ShowLabel", "bool", "true", "Show the label beside the mark; when false, kept in an sr-only span."),
            new("Tone", "StatusDotTone?", "From preset", "Semantic color role: Success, Info, Warning, Danger, or Neutral."),
            new("Shape", "StatusDotShape?", "From preset", "Mark shape: Dot, Ring, Bar, Moon, or Diamond."),
            new("Pulse", "bool?", "true for online", "Synchronized 2.8 s live halo pulse."),
            new("Size", "StatusDotSize", "Md", "Dot 8 / 10 / 12 px; label 12 px at Sm and 14 px otherwise."),
            new("Color / CutoutColor", "string? / string?", "null", "Custom hex color override and cutout background override."),
            new("Announce", "bool", "false", "Adds role=\"status\" and aria-live=\"polite\" for live updates."),
        ]);
}

internal sealed partial class StatusDotInteractiveShowcase : Component
{
    private readonly State<string> _status = new("online");
    private readonly State<bool> _customLabel = new(false);

    private static readonly (string Key, string Label)[] s_choices =
    [
        ("online", "Online"),
        ("busy", "Busy"),
        ("away", "Away"),
        ("degraded", "Degraded"),
        ("offline", "Offline"),
        ("maintenance", "Maintenance"),
    ];

    protected override Node Build()
    {
        string current = _status.Value;
        bool custom = _customLabel.Value;
        bool isMaintenance = string.Equals(current, "maintenance", StringComparison.Ordinal);

        string? labelOverride = custom
            ? current switch
            {
                "online" => "All systems operational",
                "busy" => "Busy until 3 pm",
                "away" => "Away · back in 10 min",
                "degraded" => "Elevated latency",
                "offline" => "Service unavailable",
                _ => "Scheduled maintenance",
            }
            : null;

        var switcherButtons = new NodeList(s_choices.Length);
        foreach (var (key, text) in s_choices)
        {
            string captured = key;
            bool active = string.Equals(current, key, StringComparison.Ordinal);
            switcherButtons.Add(new Button
            {
                Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => _status.Value = captured,
                Children = [new UIText(text)],
            });
        }

        return new Div
        {
            Class = "flex flex-col gap-5 w-full max-w-[540px]",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-4 rounded-panel border border-border bg-surface px-4 py-3.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-3 min-w-0",
                            Children =
                            [
                                new StatusDot
                                {
                                    Status = current,
                                    Label = labelOverride,
                                    Tone = isMaintenance ? StatusDotTone.Info : null,
                                    Shape = isMaintenance ? StatusDotShape.Ring : null,
                                    Size = StatusDotSize.Lg,
                                    Announce = true,
                                },
                                new Span
                                {
                                    Class = "text-xs text-muted whitespace-nowrap",
                                    Children = [new UIText("· Updated just now")],
                                },
                            ],
                        },
                        new Button
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => _customLabel.Value = !custom,
                            Children = [new UIText(custom ? "Short labels" : "Long labels")],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap gap-2",
                    Children = switcherButtons,
                },
            ],
        };
    }
}

internal sealed partial class StatusDotServiceListShowcase : Component
{
    private static readonly (string Name, string Region, string Status, string? Label)[] s_services =
    [
        ("API gateway", "us-east-1", "online", "Operational"),
        ("Realtime sync", "eu-west-1", "online", "Operational"),
        ("Billing worker", "us-west-2", "degraded", "Degraded"),
        ("Webhook relay", "ap-southeast-1", "offline", "Down"),
    ];

    protected override Node Build()
    {
        var rows = new NodeList(s_services.Length + 1)
        {
            new Div
            {
                Class = "flex items-center justify-between px-4 py-3 border-b border-border bg-surface-muted/40",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("System overview")] },
                    new StatusDot { Status = "online", Label = "3 of 4 operational", Size = StatusDotSize.Sm, Pulse = true, Announce = true },
                ],
            },
        };

        for (int i = 0; i < s_services.Length; i++)
        {
            var (name, region, status, label) = s_services[i];
            string borderClass = i < s_services.Length - 1 ? "border-b border-border" : "";
            rows.Add(new Div
            {
                Class = $"flex items-center justify-between px-4 py-2.5 {borderClass}",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Span { Class = "text-sm font-medium text-foreground", Children = [new UIText(name)] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText(region)] },
                        ],
                    },
                    new StatusDot { Status = status, Label = label, Size = StatusDotSize.Sm, Pulse = false },
                ],
            });
        }

        return new Div
        {
            Class = "w-full max-w-[460px] rounded-panel border border-border bg-surface overflow-hidden",
            Children = rows,
        };
    }
}

internal sealed partial class StatusDotVariantsShowcase : Component
{
    protected override Node Build()
    {
        static Node AvatarBadge(string initials, string status) => new Div
        {
            Class = "relative inline-flex size-10 items-center justify-center rounded-full bg-surface-muted border border-border text-xs font-medium text-foreground",
            Children =
            [
                new UIText(initials),
                new Div
                {
                    Class = "absolute -right-0.5 -bottom-0.5 flex items-center justify-center rounded-full bg-surface p-[2px]",
                    Children = [new StatusDot { Status = status, ShowLabel = false, Size = StatusDotSize.Sm }],
                },
            ],
        };

        return new Div
        {
            Class = "flex flex-col gap-5 w-full max-w-[540px]",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-4",
                    Children =
                    [
                        AvatarBadge("SR", "online"),
                        AvatarBadge("MK", "busy"),
                        AvatarBadge("AL", "away"),
                        AvatarBadge("JT", "degraded"),
                        AvatarBadge("NP", "offline"),
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-6",
                    Children =
                    [
                        new StatusDot { Status = "online", Label = "Small (8 px)", Size = StatusDotSize.Sm },
                        new StatusDot { Status = "online", Label = "Medium (10 px)", Size = StatusDotSize.Md },
                        new StatusDot { Status = "online", Label = "Large (12 px)", Size = StatusDotSize.Lg },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-5",
                    Children =
                    [
                        new StatusDot { Status = "maintenance", Label = "Maintenance", Tone = StatusDotTone.Info, Shape = StatusDotShape.Ring },
                        new StatusDot { Status = "deploying", Label = "Deploying", Color = "#8b5cf6", Shape = StatusDotShape.Dot, Pulse = true },
                    ],
                },
            ],
        };
    }
}
