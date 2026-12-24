using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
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
/// Dotted global offices map with daylight terminator band, interactive clickable city pins on a retained
/// <see cref="DrawingSurface"/> (direct pin hit-testing, 60Hz selection pulse ring with 0 DOM rebuilds &amp; 0 idle timers),
/// local times, and a city detail card.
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

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<string> _selectedId = new("sf");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly PathBuilder _arcPath = new();
    private IReadOnlyList<OfficePin> _lastOffices = DefaultOffices;
    private string _lastActiveId = "sf";
    private string? _hoveredId;
    private Rect _lastBounds = new(0, 0, 640, 260);
    private float _pulseProgress = 1f;

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private int _paintVersion;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public IReadOnlyList<OfficePin>? Offices { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<OfficesMap>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string ActiveOfficeId => _selectedId.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    public void SelectOffice(string id)
    {
        var offices = Offices is { Count: > 0 } ? Offices : DefaultOffices;
        string city = id;
        for (int i = 0; i < offices.Count; i++)
        {
            if (string.Equals(offices[i].Id, id, StringComparison.Ordinal))
            {
                city = offices[i].City;
                break;
            }
        }
        _selectedId.Value = id;
        _announcement.Value = "Selected " + city + " studio.";
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _pulseProgress = 0f;
            EnsureAnimationLoop();
        }
        else
        {
            _pulseProgress = 1f;
            InvalidateSurface();
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
    }

    protected override Node Build()
    {
        BuildCount++;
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

        _lastOffices = offices;
        _lastActiveId = active.Id;

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            if (_pulseProgress < 1f) EnsureAnimationLoop();
            return StopAnimationLoop;
        });

        var utcNow = DateTime.UtcNow;

        _paintDelegate ??= PaintSurface;
        var mapSurface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 640f,
            Height = 260f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            Class = "w-full h-64 block select-none",
        };
        mapSurface.Attributes["data-slot"] = "arc-offices-map-surface";

        var mapStage = new Div
        {
            Class = "rounded-panel border border-border-subtle bg-surface-muted/40 p-3 overflow-hidden cursor-pointer select-none",
            OnPointerDown = OnMapPointerDown,
            OnPointerMove = OnMapPointerMove,
            OnPointerLeave = OnMapPointerLeave,
            Children = [mapSurface],
        };

        var cityPills = new NodeList(offices.Count);
        for (int i = 0; i < offices.Count; i++)
        {
            var office = offices[i];
            var local = utcNow.AddHours(office.UtcOffsetHours);
            string time = local.ToString("HH:mm", CultureInfo.InvariantCulture);
            string capturedId = office.Id;
            cityPills.Add(BlockParts.PillButton(
                office.City,
                office.Id == active.Id,
                () => SelectOffice(capturedId),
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
                        mapStage,
                        detailCard,
                        new BlockAnnouncer { Message = _announcement.Value },
                    ],
                },
            ]);
    }

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private string? HitTestPin(Point pt)
    {
        if (_lastBounds.Width <= 20f || _lastBounds.Height <= 20f) return null;
        float bestSq = 22f * 22f;
        string? best = null;
        for (int i = 0; i < _lastOffices.Count; i++)
        {
            var pin = _lastOffices[i];
            float px = _lastBounds.Left + pin.MapX * _lastBounds.Width;
            float py = _lastBounds.Top + pin.MapY * _lastBounds.Height;
            float dx = pt.X - px;
            float dy = pt.Y - py;
            float dSq = dx * dx + dy * dy;
            if (dSq <= bestSq)
            {
                bestSq = dSq;
                best = pin.Id;
            }
        }
        return best;
    }

    private void OnMapPointerDown(PointerEvent e)
    {
        if (HitTestPin(ToLocal(e)) is { } id)
        {
            SelectOffice(id);
        }
    }

    private void OnMapPointerMove(PointerEvent e)
    {
        string? hit = HitTestPin(ToLocal(e));
        if (!string.Equals(hit, _hoveredId, StringComparison.Ordinal))
        {
            _hoveredId = hit;
            InvalidateSurface();
        }
    }

    private void OnMapPointerLeave(PointerEvent _)
    {
        if (_hoveredId is not null)
        {
            _hoveredId = null;
            InvalidateSurface();
        }
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _tickAction ??= OnFrameTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnFrameTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;
        _pulseProgress = MathF.Min(1f, _pulseProgress + (1f / 60f) / 0.55f);
        InvalidateSurface();
        if (_pulseProgress < 1f)
        {
            EnsureAnimationLoop();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        _lastBounds = bounds;
        if (bounds.Width <= 20f || bounds.Height <= 20f) return;

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        var utcNow = DateTime.UtcNow;
        var offices = _lastOffices;
        string activeId = _lastActiveId;

        float sunCenterX = (float)(((12.0 - utcNow.Hour - utcNow.Minute / 60.0) / 24.0 + 1.5) % 1.0);
        float bandLeft = bounds.Left + Math.Clamp(sunCenterX - 0.25f, 0f, 1f) * bounds.Width;
        float bandWidth = bounds.Width * 0.5f;
        dc.FillRoundRect(
            new RoundRect(new Rect(bandLeft, bounds.Top, Math.Min(bandWidth, bounds.Right - bandLeft), bounds.Height), 8f),
            ArcColor.WithOpacity(tokens.Accent, 0.06));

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
                dc.FillCircle(new Point(bounds.Left + nx * bounds.Width, bounds.Top + ny * bounds.Height), 1.8f, dotColor);
            }
        }

        Point hq = new(bounds.Left + offices[0].MapX * bounds.Width, bounds.Top + offices[0].MapY * bounds.Height);
        for (int i = 1; i < offices.Count; i++)
        {
            var pin = offices[i];
            var target = new Point(bounds.Left + pin.MapX * bounds.Width, bounds.Top + pin.MapY * bounds.Height);
            bool highlighted = pin.Id == activeId || offices[0].Id == activeId;
            _arcPath.Clear();
            _arcPath.MoveTo(hq);
            _arcPath.QuadTo(new Point((hq.X + target.X) * 0.5f, Math.Min(hq.Y, target.Y) - 28f), target);
            dc.StrokePath(
                _arcPath.ToPathShared(),
                highlighted ? ArcColor.WithOpacity(tokens.Accent, 0.65) : ArcColor.WithOpacity(tokens.BorderStrong, 0.45),
                new Stroke(highlighted ? 1.8f : 1.1f));
        }

        for (int i = 0; i < offices.Count; i++)
        {
            var pin = offices[i];
            var p = new Point(bounds.Left + pin.MapX * bounds.Width, bounds.Top + pin.MapY * bounds.Height);
            bool isSelected = pin.Id == activeId;
            bool isHovered = pin.Id == _hoveredId;
            if (isSelected)
            {
                if (_pulseProgress < 1f)
                {
                    float ease = 1f - MathF.Pow(1f - _pulseProgress, 3f);
                    float pulseR = 7f + ease * 18f;
                    dc.FillCircle(p, pulseR, ArcColor.WithOpacity(tokens.Accent, (1f - _pulseProgress) * 0.35));
                }
                dc.FillCircle(p, 13f, ArcColor.WithOpacity(tokens.Accent, 0.22));
                dc.FillCircle(p, 7f, tokens.Accent);
                dc.FillCircle(p, 2.8f, tokens.Surface);
            }
            else
            {
                if (isHovered) dc.FillCircle(p, 9f, ArcColor.WithOpacity(tokens.Accent, 0.18));
                dc.FillCircle(p, 5f, tokens.Foreground);
                dc.FillCircle(p, 2.2f, tokens.Surface);
            }
        }
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static bool IsLandMask(float x, float y)
    {
        if (x is >= 0.08f and <= 0.32f && y is >= 0.20f and <= 0.52f) return true;
        if (x is >= 0.24f and <= 0.36f && y is >= 0.54f and <= 0.86f) return true;
        if (x is >= 0.44f and <= 0.59f && y is >= 0.18f and <= 0.42f) return true;
        if (x is >= 0.45f and <= 0.60f && y is >= 0.44f and <= 0.78f) return true;
        if (x is >= 0.60f and <= 0.89f && y is >= 0.20f and <= 0.62f) return true;
        if (x is >= 0.76f and <= 0.90f && y is >= 0.68f and <= 0.84f) return true;
        return false;
    }
}
