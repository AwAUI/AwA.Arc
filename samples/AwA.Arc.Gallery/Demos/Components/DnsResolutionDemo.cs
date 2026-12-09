using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class DnsResolutionDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-illustrations",
            "DnsResolution",
            new SpecialDemoItem(
                "DnsResolution",
                "Animated recursive DNS lookup diagram: Browser → Recursive Resolver → Root (.) → TLD → Authoritative nameserver → Cache hit with Bézier packet flight, live TTL countdown, message log, and 0.5× / 1× / 2× playback.",
                static () => new DnsResolutionDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="DnsResolution"/> recreating all 4 official demos:
/// Lookup, Own domain, Step log, and Reduced motion.
/// </summary>
public sealed partial class DnsResolutionDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Lookup", "Default recursive DNS lookup for docs.lumen-garden.dev → 203.0.113.42 (TTL 300 s), followed by a second lookup answered directly from the resolver's cache."),
        ("Own domain", "One lookup only, looping continuously for a custom name (status.paper-kite.io → 198.51.100.7) with a short 60 s time to live."),
        ("Step log", "AutoPlay disabled with StepChanged wired up: press Next step to walk one chapter at a time and record each chapter entered."),
        ("Reduced motion", "Under reduced motion the card opens on its finished state; Play again and Next step still work in place without travelling packets."),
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
            btn.Attributes["data-slot"] = $"dns-resolution-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new DnsResolutionOwnDomainView { Key = "dns-tab-own-domain" },
            2 => new DnsResolutionStepLogView { Key = "dns-tab-step-log" },
            3 => new DnsResolutionReducedMotionView { Key = "dns-tab-reduced-motion" },
            _ => new DnsResolutionLookupView { Key = "dns-tab-lookup" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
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
                    Class = "max-w-[580px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Lookup.axaml</c>.</summary>
internal sealed partial class DnsResolutionLookupView : Component
{
    protected override Node Build() => new DnsResolution();
}

/// <summary>Official <c>OwnDomain.axaml</c>.</summary>
internal sealed partial class DnsResolutionOwnDomainView : Component
{
    protected override Node Build() => new DnsResolution
    {
        Title = "Looking up the status page",
        Domain = "status.paper-kite.io",
        Address = "198.51.100.7",
        TimeToLive = 60,
        IsRepeatLookupShown = false,
        IsLooping = true,
    };
}

/// <summary>Official <c>StepLog.axaml</c> / <c>StepLog.axaml.cs</c>.</summary>
internal sealed partial class DnsResolutionStepLogView : Component
{
    private readonly List<string> _steps = new();
    private readonly State<string> _logText = new("Press Next step: each chapter the story enters is logged here.");

    private void OnStepChanged(DnsResolutionStep step)
    {
        if (step == DnsResolutionStep.Query)
        {
            _steps.Clear();
        }
        _steps.Add(step.ToString());
        _logText.Value = string.Join(" → ", _steps);
    }

    protected override Node Build()
    {
        var logNode = new UIText(_logText.Value)
        {
            Class = "text-center text-muted",
            Style = "font-size: 13px; line-height: 19px;",
        };
        logNode.Attributes["data-slot"] = "dns-resolution-step-log-output";

        return new Div
        {
            Class = "flex w-full max-w-[760px] flex-col items-center",
            Style = "gap: 16px;",
            Children =
            [
                new DnsResolution
                {
                    AutoPlay = false,
                    OnStepChanged = OnStepChanged,
                },
                logNode,
            ],
        };
    }
}

/// <summary>Official <c>ReducedMotion.axaml</c>.</summary>
internal sealed partial class DnsResolutionReducedMotionView : Component
{
    protected override Node Build() => new DnsResolution
    {
        MotionLevelOverride = ArcMotionLevel.Reduced,
    };
}
