using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>An office location pin displayed on <see cref="OfficesMap"/>.</summary>
public sealed record OfficePin(
    string Id,
    string City,
    string Country,
    string Address,
    string TeamFocus,
    int Headcount,
    int UtcOffsetHours,
    float MapX,
    float MapY);

/// <summary>
/// Dotted global offices map with daylight bands, clickable city pins
/// (San Francisco, New York, London, Tokyo, Singapore), local times, and a gliding city detail card.
/// </summary>
public sealed partial class OfficesMap : Component
{
    private static readonly OfficePin[] DefaultOffices =
    [
        new("sf", "San Francisco", "United States", "548 Market St, Suite 41200", "Product, Design Systems & Executive HQ", 64, -7, 0.16f, 0.42f),
        new("nyc", "New York", "United States", "228 Park Ave S, Floor 11", "Enterprise Sales & Partnerships", 38, -4, 0.28f, 0.40f),
        new("ldn", "London", "United Kingdom", "14 Finsbury Square, EC2A", "EMEA Engineering & Developer Relations", 42, 1, 0.49f, 0.31f),
        new("sgp", "Singapore", "Singapore", "18 Marina Blvd, Tower 3", "APAC Solutions & Support Hub", 24, 8, 0.77f, 0.62f),
        new("tyo", "Tokyo", "Japan", "Shibuya Scramble Square 24F", "Localization, Motion & Core Runtime", 31, 9, 0.85f, 0.41f),
    ];

    private readonly State<string> _selectedId = new("sf");
    private readonly State<string> _announcement = new("");

    public IReadOnlyList<OfficePin>? Offices { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var offices = Offices is { Count: > 0 } ? Offices : DefaultOffices;
        string selectedId = _selectedId.Value;
        OfficePin active = offices[0];
        for (int i = 0; i < offices.Count; i++)
        {
            if (offices[i].Id == selectedId)
            {
                active = offices[i];
                break;
            }
        }

        var utcNow = DateTime.UtcNow;
        var tokens = ArcThemeManager.Tokens;

        var mapSurface = new PaintSurface((dc, bounds) => DrawWorldMap(dc, bounds, offices, active.Id, utcNow, tokens))
        {
            Width = 640f,
            Height = 260f,
            Class = "w-full h-64 block",
        };

        // Clickable city pin chips
        var cityPills = new NodeList();
        for (int i = 0; i < offices.Count; i++)
        {
            var office = offices[i];
            var local = utcNow.AddHours(office.UtcOffsetHours);
            string time = local.ToString("HH:mm", CultureInfo.InvariantCulture);
            string capturedId = office.Id;
            string capturedCity = office.City;
            cityPills.Add(BlockParts.PillButton(
                office.City,
                office.Id == active.Id,
                () =>
                {
                    _selectedId.Value = capturedId;
                    _announcement.Value = "Selected " + capturedCity + " studio.";
                },
                time,
                ArcIcons.Pin));
        }

        var activeLocal = utcNow.AddHours(active.UtcOffsetHours);
        bool activeDaylight = activeLocal.Hour >= 7 && activeLocal.Hour < 19;

        var detailCard = new Div
        {
            Class = "rounded-panel border border-accent/40 bg-surface-raised p-4 flex flex-wrap items-center justify-between gap-4 shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1 min-w-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 flex-wrap",
                            Children =
                            [
                                new Span { Class = "text-base font-semibold text-foreground", Children = [new UIText(active.City + ", " + active.Country)] },
                                new Badge { Variant = activeDaylight ? BadgeVariant.Success : BadgeVariant.Secondary, ShowDot = true, Children = [new UIText(activeDaylight ? "Daylight" : "Night")] },
                            ],
                        },
                        new Div { Class = "text-xs text-secondary", Children = [new UIText(active.Address)] },
                        new Div { Class = "text-xs text-muted", Children = [new UIText(active.TeamFocus)] },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-5 shrink-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-end",
                            Children =
                            [
                                new Span { Class = "text-[11px] uppercase tracking-wider text-muted", Children = [new UIText("Local time")] },
                                new Span { Class = "font-mono text-lg font-semibold text-foreground tabular-nums", Children = [new UIText(activeLocal.ToString("HH:mm", CultureInfo.InvariantCulture))] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-end",
                            Children =
                            [
                                new Span { Class = "text-[11px] uppercase tracking-wider text-muted", Children = [new UIText("Team")] },
                                new Span { Class = "text-lg font-semibold text-foreground tabular-nums", Children = [new UIText(active.Headcount.ToString(CultureInfo.InvariantCulture))] },
                            ],
                        },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-offices-map",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Global offices", "Follow-the-sun studios across five time zones", new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(offices.Count.ToString(CultureInfo.InvariantCulture) + " hubs")] }, ArcIcons.Globe),
                new Div
                {
                    Class = "p-5 flex flex-col gap-4",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = cityPills },
                        new Div
                        {
                            Class = "rounded-panel border border-border-subtle bg-surface-muted/40 p-3 overflow-hidden",
                            Children = [mapSurface],
                        },
                        detailCard,
                        new BlockAnnouncer { Message = _announcement.Value },
                    ],
                },
            ]);
    }

    private static void DrawWorldMap(DrawingContext dc, Rect bounds, IReadOnlyList<OfficePin> offices, string activeId, DateTime utcNow, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 20f || bounds.Height <= 20f) return;

        // Subtle daylight terminator band based on UTC hour
        float sunCenterX = (float)(((12.0 - utcNow.Hour - utcNow.Minute / 60.0) / 24.0 + 1.5) % 1.0);
        float bandLeft = bounds.Left + Math.Clamp(sunCenterX - 0.25f, 0f, 1f) * bounds.Width;
        float bandWidth = bounds.Width * 0.5f;
        dc.FillRoundRect(
            new RoundRect(new Rect(bandLeft, bounds.Top, Math.Min(bandWidth, bounds.Right - bandLeft), bounds.Height), 8f),
            ArcColor.WithOpacity(tokens.Accent, 0.06));

        // Dotted continent grid
        const int cols = 42;
        const int rows = 18;
        Color dotColor = ArcColor.WithOpacity(tokens.BorderStrong, 0.55);
        for (int r = 1; r < rows; r++)
        {
            float ny = r / (float)rows;
            for (int c = 1; c < cols; c++)
            {
                float nx = c / (float)cols;
                if (!IsLandMask(nx, ny)) continue;
                var pt = new Point(bounds.Left + nx * bounds.Width, bounds.Top + ny * bounds.Height);
                dc.FillCircle(pt, 1.8f, dotColor);
            }
        }

        // Connecting arcs from HQ (first office) to every other office
        Point hq = new(bounds.Left + offices[0].MapX * bounds.Width, bounds.Top + offices[0].MapY * bounds.Height);
        for (int i = 1; i < offices.Count; i++)
        {
            var pin = offices[i];
            var target = new Point(bounds.Left + pin.MapX * bounds.Width, bounds.Top + pin.MapY * bounds.Height);
            bool highlighted = pin.Id == activeId || offices[0].Id == activeId;
            var arc = new PathBuilder();
            arc.MoveTo(hq);
            var ctrl = new Point((hq.X + target.X) * 0.5f, Math.Min(hq.Y, target.Y) - 28f);
            arc.QuadTo(ctrl, target);
            dc.StrokePath(
                arc.ToPath(),
                highlighted ? ArcColor.WithOpacity(tokens.Accent, 0.65) : ArcColor.WithOpacity(tokens.BorderStrong, 0.45),
                new Stroke(highlighted ? 1.8f : 1.1f));
        }

        // Office pins
        for (int i = 0; i < offices.Count; i++)
        {
            var pin = offices[i];
            var p = new Point(bounds.Left + pin.MapX * bounds.Width, bounds.Top + pin.MapY * bounds.Height);
            bool isSelected = pin.Id == activeId;
            if (isSelected)
            {
                dc.FillCircle(p, 13f, ArcColor.WithOpacity(tokens.Accent, 0.22));
                dc.FillCircle(p, 7f, tokens.Accent);
                dc.FillCircle(p, 2.8f, tokens.Surface);
            }
            else
            {
                dc.FillCircle(p, 5f, tokens.Foreground);
                dc.FillCircle(p, 2.2f, tokens.Surface);
            }
        }
    }

    private static bool IsLandMask(float x, float y)
    {
        // Lightweight procedural landmass approximation (NA, SA, Europe, Africa, Asia, Oceania)
        if (x is >= 0.08f and <= 0.32f && y is >= 0.20f and <= 0.52f) return true;
        if (x is >= 0.24f and <= 0.36f && y is >= 0.54f and <= 0.86f) return true;
        if (x is >= 0.44f and <= 0.59f && y is >= 0.18f and <= 0.42f) return true;
        if (x is >= 0.45f and <= 0.60f && y is >= 0.44f and <= 0.78f) return true;
        if (x is >= 0.60f and <= 0.89f && y is >= 0.20f and <= 0.62f) return true;
        if (x is >= 0.76f and <= 0.90f && y is >= 0.68f and <= 0.84f) return true;
        return false;
    }
}
