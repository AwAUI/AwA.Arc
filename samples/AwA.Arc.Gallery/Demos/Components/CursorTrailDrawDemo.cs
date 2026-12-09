using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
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

internal static class CursorTrailDrawDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-cursor",
            "CursorTrailDraw",
            new SpecialDemoItem(
                "CursorTrailDraw",
                "Sketching whiteboard with velocity- and pressure-sensitive tapered ink, 7-shape spring snapping with Keep original, self-fading laser pointer, and keyboard drawing.",
                static () => new CursorTrailDrawDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="CursorTrailDraw"/> recreating the official
/// <c>Preview</c> and <c>Review</c> demos plus a <c>Reduced motion</c> verification tab.
/// </summary>
public sealed partial class CursorTrailDrawDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Draw a rough box, circle, triangle, or line and it springs into a clean shape; press L for the laser pointer or S to toggle snapping. The intro sketch plays once when empty."),
        ("Review", "A board that holds real work: intro disabled, two inks (Ink and Accent), and every change reported in 1000-unit board coordinates for saving."),
        ("Reduced motion", "Under reduced motion the finished intro sketch appears immediately, shapes snap without spring overshoot, and the laser shows only its dot."),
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
            btn.Attributes["data-slot"] = $"cursor-trail-draw-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new CursorTrailDrawReviewDemoView { Key = "ctd-tab-review" },
            2 => new CursorTrailDrawReducedMotionDemoView { Key = "ctd-tab-reduced" },
            _ => new CursorTrailDrawPreviewDemoView { Key = "ctd-tab-preview" },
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
                    Class = "flex w-full items-center justify-center",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[600px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c>: <c>Release plan sketch</c> with auto-playing intro.</summary>
internal sealed partial class CursorTrailDrawPreviewDemoView : Component
{
    private CursorTrailDraw? _board;

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Style = "max-width: 904px;",
            Children =
            [
                new CursorTrailDraw
                {
                    Label = "Release plan sketch",
                    MaxWidth = 904f,
                    PlaysIntro = true,
                    OnReady = b => _board = b,
                },
                new Div
                {
                    Class = "flex items-center justify-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _board?.Clear();
                                _board?.PlayIntro();
                            },
                            Children = [new UIText("Replay intro")],
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Review.axaml</c> / <c>Review.axaml.cs</c>: <c>Onboarding screen review</c> with live save log.</summary>
internal sealed partial class CursorTrailDrawReviewDemoView : Component
{
    private static readonly CursorTrailDrawInk[] s_reviewInks =
    [
        new("ink", "Ink"),
        new("accent", "Accent"),
    ];

    private readonly State<string> _log = new("Nothing saved yet.");

    private void OnItemsChanged(CursorTrailDrawChange change, CursorTrailDrawItem? item, IReadOnlyList<CursorTrailDrawItem> items)
    {
        string shapes = string.Join(", ", items.Select(static i => string.Format(
            CultureInfo.InvariantCulture,
            "{0} ({1}, {2} pts)",
            i.Shape.ToString().ToLowerInvariant(),
            i.InkId,
            i.Points.Count)));

        string action = change switch
        {
            CursorTrailDrawChange.Added => "a new stroke",
            CursorTrailDrawChange.Snapped => "a snap",
            CursorTrailDrawChange.KeptAsDrawn => "keep as drawn",
            CursorTrailDrawChange.Undone => "undo",
            _ => "clear",
        };

        _log.Value = string.Format(
            CultureInfo.InvariantCulture,
            "Saved after {0}: {1} item{2}{3}",
            action,
            items.Count,
            items.Count == 1 ? string.Empty : "s",
            items.Count == 0 ? "." : " — " + shapes);
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 904px;",
            Children =
            [
                new CursorTrailDraw
                {
                    Label = "Onboarding screen review",
                    PlaysIntro = false,
                    Hint = "Circle what needs another look.",
                    Inks = s_reviewInks,
                    MaxWidth = 904f,
                    OnItemsChanged = OnItemsChanged,
                },
                new UIText(_log.Value)
                {
                    Class = "font-mono text-xs text-secondary",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Reduced motion demonstration: instant intro sketch, instant snap, laser dot only.</summary>
internal sealed partial class CursorTrailDrawReducedMotionDemoView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center",
            Style = "max-width: 904px;",
            Children =
            [
                new CursorTrailDraw
                {
                    Label = "Release plan sketch (reduced motion)",
                    MaxWidth = 904f,
                    PlaysIntro = true,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                },
            ],
        };
    }
}
