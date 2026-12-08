using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class GravityWellDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-cursor",
            "GravityWell",
            new SpecialDemoItem(
                "GravityWell",
                "Square tile grid that bends toward the pointer like spacetime around a mass, with underdamped spring wake and 900 px/s shockwave rings.",
                static () => new GravityWellDemoShowcase()));
    }
}

/// <summary>A teammate on the gravity well team &amp; shuffle demos: initials on a tinted tile.</summary>
public sealed record GravityWellDemoPerson(string Name, string Initials, string Tint);

/// <summary>Official ArcGallery sample data for <see cref="GravityWell"/> demos (exact 24 teammates &amp; 42 moodboard tiles).</summary>
public static class GravityWellDemoData
{
    private static readonly string[] s_names =
    [
        "Ines Moreau", "Kofi Mensah", "Lena Fischer", "Arjun Patel", "Mira Holm", "Tomás Ruiz", "Yuki Sato", "Noor Haddad",
        "Owen Price", "Sana Iqbal", "Elias Berg", "Priya Nair", "Hugo Lambert", "Zara Okafor", "Felix Wagner", "Ana Costa",
        "Rhys Morgan", "Lea Novak", "Omar Farouk", "Ivy Chen", "Jonas Keller", "Maya Levi", "Theo Laurent", "Aiko Mori",
    ];

    private static readonly string[] s_tints =
    [
        "#d9c2a5", "#b8c7a3", "#a9bcd6", "#d7a99a", "#c9b6d8", "#e2d3a4", "#a7cfc9", "#cfcfcf",
    ];

    /// <summary>24 teammates with initials and tinted tiles matching <c>TKCode.Arc.Gallery.Demos.GravityWellDemoData.People</c>.</summary>
    public static IReadOnlyList<GravityWellDemoPerson> People { get; } =
        s_names.Select((name, i) => new GravityWellDemoPerson(
            name,
            string.Concat(name.Split(' ').Select(part => part[0])),
            s_tints[i * 5 % s_tints.Length])).ToArray();

    /// <summary>
    /// Curated studio moodboard compositions (42 tiles) evoking architectural, ceramic, botanical,
    /// coastal, and editorial still-life photography without external network dependencies.
    /// </summary>
    internal readonly record struct MoodboardCard(
        string SkyTop,
        string SkyBottom,
        string Accent,
        string AccentSecondary,
        int Motif,
        int AngleDeg,
        string Caption);

    internal static readonly MoodboardCard[] Moodboard = BuildMoodboard();

    private static MoodboardCard[] BuildMoodboard()
    {
        (string Top, string Bottom, string Acc, string Acc2, string Label)[] palettes =
        [
            ("#2b3a4a", "#d9b48f", "#f3dec0", "#1e2731", "Coastal dawn"),
            ("#d8cfc2", "#9e8f7c", "#52463a", "#efeae1", "Plaster arch"),
            ("#3a5a56", "#88ab9d", "#dce7df", "#203431", "Eucalyptus"),
            ("#b86b4b", "#e6b895", "#f8e2ce", "#6e3824", "Terracotta"),
            ("#1f2638", "#4e6487", "#c6d8ec", "#f2b880", "Blue hour"),
            ("#c9b99f", "#8a7254", "#3d2f20", "#f4ede1", "Warm linen"),
            ("#5c6b73", "#c2cad0", "#eef2f4", "#2e3940", "Concrete light"),
            ("#6d4c5b", "#c99793", "#f4dcd6", "#3d2531", "Dusk ceramic"),
            ("#384c3c", "#95a882", "#e5ead9", "#1f2b21", "Moss garden"),
            ("#a8763e", "#e3c58e", "#faf0d7", "#5c3e1b", "Amber glass"),
            ("#2e4756", "#6f92a3", "#d7e6ec", "#e29578", "Harbor mist"),
            ("#8c6252", "#cfa995", "#f5e6dc", "#472c22", "Clay vessel"),
            ("#43425d", "#8d86a8", "#e4e0ef", "#d4a373", "Studio shadow"),
            ("#7e8d72", "#cbd3be", "#f2f4ec", "#3c4735", "Sage stone"),
        ];

        var list = new MoodboardCard[42];
        for (int i = 0; i < 42; i++)
        {
            var p = palettes[(i * 3 + i / 7) % palettes.Length];
            int motif = i % 6;
            int angle = 115 + (i * 29) % 130;
            list[i] = new MoodboardCard(p.Top, p.Bottom, p.Acc, p.Acc2, motif, angle, $"{p.Label} {i + 1}");
        }
        return list;
    }

    internal static Node BuildMoodboardTile(int index)
    {
        var c = Moodboard[index % Moodboard.Length];

        var layers = new NodeList(4);
        // Atmospheric lower tone band for depth without relying on clipped gradient shaders
        layers.Add(new Div
        {
            Class = "pointer-events-none absolute",
            Style = $"left:0;right:0;bottom:0;height:54%;background:{c.SkyBottom};opacity:0.72;",
        });

        switch (c.Motif)
        {
            case 0: // Sunlit coastal horizon + sun disc
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"left:0;right:0;bottom:0;height:38%;background:{c.AccentSecondary};opacity:0.86;",
                });
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"right:18%;top:16%;width:32%;height:32%;border-radius:9999px;background:{c.Accent};opacity:0.95;",
                });
                break;

            case 1: // Architectural arch doorway
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"left:20%;right:20%;bottom:0;height:68%;border-top-left-radius:999px;border-top-right-radius:999px;background:{c.AccentSecondary};opacity:0.88;",
                });
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"left:33%;right:33%;bottom:0;height:46%;border-top-left-radius:999px;border-top-right-radius:999px;background:{c.Accent};opacity:0.62;",
                });
                break;

            case 2: // Layered ceramic still-life spheres
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"left:12%;bottom:12%;width:54%;height:54%;border-radius:9999px;background:{c.AccentSecondary};opacity:0.86;",
                });
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"right:12%;top:16%;width:38%;height:38%;border-radius:9999px;background:{c.Accent};opacity:0.92;",
                });
                break;

            case 3: // Diagonal gallery light shaft + plinth
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"left:-12%;top:10%;width:74%;height:74%;border-radius:14px;background:{c.Accent};opacity:0.34;transform:rotate(-18deg);",
                });
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"right:14%;bottom:12%;width:38%;height:48%;border-radius:6px;background:{c.AccentSecondary};opacity:0.84;",
                });
                break;

            case 4: // Editorial framed print
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"left:16%;top:16%;right:16%;bottom:16%;border-radius:6px;background:{c.Accent};opacity:0.90;",
                });
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"left:28%;top:28%;right:28%;bottom:30%;border-radius:9999px;background:{c.AccentSecondary};opacity:0.80;",
                });
                break;

            default: // Stepped geometric monolith
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"left:12%;bottom:0;width:44%;height:64%;border-top-left-radius:8px;border-top-right-radius:8px;background:{c.AccentSecondary};opacity:0.86;",
                });
                layers.Add(new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = $"right:12%;bottom:0;width:42%;height:42%;border-top-left-radius:8px;border-top-right-radius:8px;background:{c.Accent};opacity:0.88;",
                });
                break;
        }

        // Subtle photographic top highlight band
        layers.Add(new Div
        {
            Class = "pointer-events-none absolute",
            Style = "left:0;right:0;top:0;height:22%;background:rgba(255,255,255,0.12);",
        });

        var tile = new Div
        {
            Class = "relative w-full h-full overflow-hidden",
            Style = $"background:{c.SkyTop};",
            AriaLabel = c.Caption,
            Children = layers,
        };
        tile.Attributes["title"] = c.Caption;
        return tile;
    }

    internal static Node BuildPersonTile(GravityWellDemoPerson person)
    {
        var tile = new Div
        {
            Class = "flex w-full h-full items-center justify-center select-none",
            Style = $"background:{person.Tint};",
            AriaLabel = person.Name,
            Children =
            [
                new UIText(person.Initials)
                {
                    Class = "text-sm font-medium",
                    Style = "color:#1f1f1f;letter-spacing:0.01em;",
                },
            ],
        };
        tile.Attributes["title"] = person.Name;
        return tile;
    }
}

/// <summary>
/// Faithful 3-tab official ArcGallery showcase for <see cref="GravityWell"/>:
/// <list type="bullet">
/// <item><b>Preview</b> — 42-tile studio moodboard in 7 columns (<c>Preview.axaml</c>).</item>
/// <item><b>Team</b> — 24 teammates in an auto-fill responsive grid with <c>MinTileSize=64</c>, <c>Gap=10</c>, <c>Radius=120</c> (<c>Team.axaml</c>).</item>
/// <item><b>Shuffle</b> — 8-column, <c>Strength=1.4</c> team grid where every shockwave shuffles the tiles (<c>Shuffle.axaml</c>).</item>
/// </list>
/// </summary>
public sealed partial class GravityWellDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Id, string Label, string Caption)[] s_tabs =
    [
        ("preview", "Preview", "A moodboard of 42 square tiles in 7 columns. Move over it, click to send a shockwave, or Tab in and use the arrow keys."),
        ("team", "Team", "Without Columns set, the grid fits as many 64 px tiles as the width allows (Gap 10, Radius 120) and reflows with its container."),
        ("shuffle", "Shuffle", "OnPulsed reports every shockwave with its origin in grid coordinates; each pulse shuffles four teammate positions."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(s_tabs.Length);
        for (int i = 0; i < s_tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(s_tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"gravity-well-demo-tab-{s_tabs[i].Id}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new GravityWellTeamDemo { Key = "gw-tab-team" },
            2 => new GravityWellShuffleDemo { Key = "gw-tab-shuffle" },
            _ => new GravityWellPreviewDemo { Key = "gw-tab-preview" },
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
                    Class = "flex w-full items-start justify-center pt-1",
                    Children = [stage],
                },
                new UIText(s_tabs[active].Caption)
                {
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official ArcGallery <c>Preview.axaml</c>: 42-tile studio moodboard in 7 columns.</summary>
public sealed partial class GravityWellPreviewDemo : Component
{
    protected override Node Build()
    {
        var tiles = new NodeList(42);
        for (int i = 0; i < 42; i++)
        {
            tiles.Add(GravityWellDemoData.BuildMoodboardTile(i));
        }

        return new Div
        {
            Class = "w-full overflow-hidden rounded-surface border border-border bg-surface",
            Style = "max-width: 600px; padding: 20px;",
            Children =
            [
                new GravityWell
                {
                    Label = "Studio moodboard",
                    Columns = 7,
                    Class = "cursor-crosshair",
                    Children = tiles,
                },
            ],
        };
    }
}

/// <summary>Official ArcGallery <c>Team.axaml</c>: 24 teammates with auto-fill 64 px tiles.</summary>
public sealed partial class GravityWellTeamDemo : Component
{
    protected override Node Build()
    {
        var people = GravityWellDemoData.People;
        var tiles = new NodeList(people.Count);
        for (int i = 0; i < people.Count; i++)
        {
            tiles.Add(GravityWellDemoData.BuildPersonTile(people[i]));
        }

        return new Div
        {
            Class = "w-full",
            Style = "max-width: 560px;",
            Children =
            [
                new GravityWell
                {
                    Label = "Team",
                    MinTileSize = 64.0,
                    Gap = 10.0,
                    Radius = 120.0,
                    Children = tiles,
                },
            ],
        };
    }
}

/// <summary>Official ArcGallery <c>Shuffle.axaml</c>: 8 columns, Strength 1.4, shuffles on every pulse.</summary>
public sealed partial class GravityWellShuffleDemo : Component
{
    private readonly List<GravityWellDemoPerson> _people = [.. GravityWellDemoData.People];
    private readonly Random _random = new(7);
    private readonly State<int> _shuffles = new(0);
    private readonly State<string> _status = new("Click the grid, or press Space while it has focus.");

    private void HandlePulsed(Point origin)
    {
        for (int i = 0; i < 4; i++)
        {
            int from = _random.Next(_people.Count);
            int to = _random.Next(_people.Count);
            var item = _people[from];
            _people.RemoveAt(from);
            _people.Insert(to, item);
        }

        int next = _shuffles.Value + 1;
        _shuffles.Value = next;
        _status.Value = FormattableString.Invariant(
            $"Shuffled {next} {(next == 1 ? "time" : "times")}, last from ({origin.X:0}, {origin.Y:0})");
    }

    protected override Node Build()
    {
        _ = _shuffles.Value;
        var tiles = new NodeList(_people.Count);
        for (int i = 0; i < _people.Count; i++)
        {
            tiles.Add(GravityWellDemoData.BuildPersonTile(_people[i]));
        }

        var status = new UIText(_status.Value)
        {
            Class = "text-center text-xs text-muted",
        };
        status.Attributes["data-slot"] = "gravity-well-shuffle-status";

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Style = "max-width: 560px;",
            Children =
            [
                new GravityWell
                {
                    Label = "Shuffled team",
                    Columns = 8,
                    Strength = 1.4,
                    OnPulsed = HandlePulsed,
                    Children = tiles,
                },
                status,
            ],
        };
    }
}
