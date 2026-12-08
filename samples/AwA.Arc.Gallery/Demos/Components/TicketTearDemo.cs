using System;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class TicketTearDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-playful",
            "TicketTear",
            new SpecialDemoItem(
                "TicketTear",
                "Perforated event ticket whose stub rips hole by hole along a jagged fiber seam, bends as a curved flap, and drops away when freed.",
                static () => new TicketTearShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of the official ArcGallery <c>TicketTear</c> showcase:
/// Preview (Harbor Nights concert ticket), Check-in (Ferry to Saltmarsh boarding pass), and Coupon (Copper Kettle Coffee).
/// </summary>
internal sealed partial class TicketTearShowcase : Component
{
    private readonly State<string> _tab = new("preview");

    // Preview tab state
    private readonly State<bool> _previewTorn = new(false);
    private readonly State<bool?> _previewControlledTorn = new((bool?)null);

    // Check-in tab state
    private readonly State<bool> _checkInTorn = new(false);
    private readonly State<string> _checkInReadout = new("Not boarded yet.");

    // Coupon tab state
    private readonly State<bool?> _couponControlledTorn = new((bool?)null);
    private readonly State<bool> _couponTorn = new(false);

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("checkin", "Check-in", activeTab == "checkin"),
                BuildTab("coupon", "Coupon", activeTab == "coupon"),
            ],
        };
        tabs.Attributes["data-slot"] = "ticket-tear-demo-tabs";

        Node stage = activeTab switch
        {
            "checkin" => BuildCheckInDemo(),
            "coupon" => BuildCouponDemo(),
            _ => BuildPreviewDemo(),
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Children = [tabs, stage],
        };
    }

    private Node BuildTab(string id, string label, bool active)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => _tab.Value = id,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = $"ticket-tear-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Official ArcGallery <c>Demos/Playful/TicketTear/Preview.axaml</c>:
    /// "Harbor Nights" at Old Customs Hall, Porto (Nov 21, 2026) with Guest/Doors metadata and "One entry / Row C Seat 8" stub.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        bool torn = _previewTorn.Value;
        bool? controlled = _previewControlledTorn.Value;

        var sparkles = new AwAUI.UI.Svg(ArcIcons.Sparkles) { Class = "size-5 text-secondary shrink-0 pointer-events-none" };
        sparkles.Attributes["aria-hidden"] = "true";

        var checkIcon = new AwAUI.UI.Svg(ArcIcons.Check) { Class = "size-4 text-success shrink-0 pointer-events-none" };
        checkIcon.Attributes["aria-hidden"] = "true";

        var ticket = new TicketTear
        {
            Label = "Tear off stub to check in",
            IsTorn = controlled,
            OnTorn = () =>
            {
                _previewTorn.Value = true;
                _previewControlledTorn.Value = true;
            },
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Style = "margin-bottom: 18px;",
                            Children =
                            [
                                sparkles,
                                new UIText("Nov 21, 2026") { Class = "text-secondary", Style = "font-size: 13px;" },
                            ],
                        },
                        new UIText("Harbor Nights")
                        {
                            Class = "font-medium",
                            Style = "font-size: 36px; line-height: 1.08; letter-spacing: -0.8px;",
                        },
                        new UIText("Old Customs Hall, Porto")
                        {
                            Class = "text-secondary text-sm",
                            Style = "margin-top: 2px;",
                        },
                        new Div
                        {
                            Style = "height: 1px; margin: 18px 0 16px 0; border-top: 1px dashed var(--arc-border-strong);",
                        },
                        new Div
                        {
                            Class = "flex items-start",
                            Style = "gap: 26px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap: 2px;",
                                    Children =
                                    [
                                        new UIText("Guest") { Class = "text-muted", Style = "font-size: 13px;" },
                                        new UIText("Noa Lindqvist") { Class = "text-sm font-medium" },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap: 2px;",
                                    Children =
                                    [
                                        new UIText("Doors") { Class = "text-muted", Style = "font-size: 13px;" },
                                        new UIText("19:00") { Class = "text-sm font-medium" },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
            Stub = new Div
            {
                Class = "flex flex-col items-center text-center",
                Style = "gap: 10px;",
                Children =
                [
                    new UIText("One entry") { Style = "font-size: 13px; opacity: 0.72; text-align: center;" },
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Children =
                        [
                            new UIText("Row C") { Class = "font-medium", Style = "font-size: 20px; line-height: 27px;" },
                            new UIText("Seat 8") { Class = "font-medium", Style = "font-size: 20px; line-height: 27px;" },
                        ],
                    },
                ],
            },
        };

        var statusGroup = new Div
        {
            Class = "flex items-center",
            Style = torn ? "gap: 6px;" : "gap: 6px; opacity: 0;",
            Children =
            [
                checkIcon,
                new UIText("Checked in") { Class = "text-sm font-medium text-success" },
            ],
        };

        var newTicketBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Disabled = !torn,
            OnClick = _ =>
            {
                _previewControlledTorn.Value = false;
                _previewTorn.Value = false;
            },
            Children = [new UIText("New ticket")],
        };

        return BuildStage(
            new Div
            {
                Class = "flex w-full flex-col",
                Style = "max-width: 416px; gap: 26px; overflow: visible;",
                Children =
                [
                    ticket,
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children = [statusGroup, newTicketBtn],
                    },
                ],
            },
            "Pull the stub down or away, or focus it and press Enter. \"New ticket\" puts a fresh stub on.");
    }

    /// <summary>
    /// Official ArcGallery <c>Demos/Playful/TicketTear/CheckIn.axaml</c>:
    /// "Ferry to Saltmarsh" boarding pass with programmatic gate scan (<c>IsTorn = true</c>) and fresh stub reset.
    /// </summary>
    private Node BuildCheckInDemo()
    {
        bool torn = _checkInTorn.Value;
        string readout = _checkInReadout.Value;

        var ticket = new TicketTear
        {
            Label = "Tear off stub to board",
            IsTorn = torn,
            OnTorn = () =>
            {
                _checkInTorn.Value = true;
                _checkInReadout.Value = "Boarded.";
            },
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 6px;",
                    Children =
                    [
                        new UIText("Ferry to Saltmarsh") { Class = "font-semibold", Style = "font-size: 18px; line-height: 1.3;" },
                        new UIText("Boards 09:40, quay 3") { Class = "text-sm text-secondary" },
                    ],
                },
            ],
            Stub = new UIText("Deck B") { Class = "text-sm font-semibold text-center" },
        };

        return BuildStage(
            new Div
            {
                Class = "flex w-full flex-col items-center",
                Style = "max-width: 460px; gap: 16px; overflow: visible;",
                Children =
                [
                    ticket,
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _checkInTorn.Value = true,
                                Children = [new UIText("Scanned at the gate")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _checkInTorn.Value = false;
                                    _checkInReadout.Value = "Not boarded yet.";
                                },
                                Children = [new UIText("New stub")],
                            },
                        ],
                    },
                    new UIText(readout) { Class = "text-muted text-center", Style = "font-size: 12px;" },
                ],
            },
            "Torn tells the app the stub came off. \"Scanned at the gate\" sets IsTorn programmatically.");
    }

    /// <summary>
    /// Official ArcGallery <c>Demos/Playful/TicketTear/Coupon.axaml</c>:
    /// "One free refill" at Copper Kettle Coffee with custom cream (#f6e7c1) and espresso (#3b2f16) papers and StubWidth = 84.
    /// </summary>
    private Node BuildCouponDemo()
    {
        bool torn = _couponTorn.Value;
        bool? controlled = _couponControlledTorn.Value;

        var ticket = new TicketTear
        {
            Label = "Tear off coupon",
            StubWidth = 84.0,
            Background = Color.FromRgba(0xF6, 0xE7, 0xC1, 0xFF),
            Foreground = Color.FromRgba(0x3B, 0x2F, 0x16, 0xFF),
            StubBackground = Color.FromRgba(0x3B, 0x2F, 0x16, 0xFF),
            StubForeground = Color.FromRgba(0xF6, 0xE7, 0xC1, 0xFF),
            IsTorn = controlled,
            OnTorn = () =>
            {
                _couponTorn.Value = true;
                _couponControlledTorn.Value = true;
            },
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 4px;",
                    Children =
                    [
                        new UIText("One free refill") { Class = "font-semibold", Style = "font-size: 20px; line-height: 1.25;" },
                        new UIText("Copper Kettle Coffee, valid until the end of the month") { Style = "font-size: 13px; line-height: 1.45;" },
                    ],
                },
            ],
            Stub = new UIText("K-204") { Class = "text-sm font-semibold text-center" },
        };

        return BuildStage(
            new Div
            {
                Class = "flex w-full flex-col items-center",
                Style = "max-width: 400px; gap: 16px; overflow: visible;",
                Children =
                [
                    ticket,
                    new Div
                    {
                        Class = "flex items-center justify-end w-full",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = !torn,
                                OnClick = _ =>
                                {
                                    _couponControlledTorn.Value = false;
                                    _couponTorn.Value = false;
                                },
                                Children = [new UIText("Fresh coupon")],
                            },
                        ],
                    },
                ],
            },
            "Background and StubBackground are the two papers, and StubWidth sets the stub. Holes show whatever is behind the ticket.");
    }

    private static Node BuildStage(Node content, string caption)
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center rounded-surface border border-border-subtle bg-surface-muted px-6 py-10",
            Style = "min-height: 360px; gap: 20px; overflow: visible;",
            Children =
            [
                content,
                new UIText(caption) { Class = "text-xs text-muted text-center", Style = "max-width: 460px;" },
            ],
        };
    }
}
