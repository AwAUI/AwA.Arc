using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One app launcher entry inside <see cref="MagnifyDock"/>.</summary>
public sealed class MagnifyDockItem
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Glyph { get; set; }
    public Color? AccentColor { get; set; }
    public bool IsRunning { get; set; }
}

/// <summary>
/// A desktop app dock whose icons swell in a smooth Gaussian lens wave under the pointer,
/// showing a floating label above the focused icon and bouncing with a running indicator dot on launch.
/// </summary>
public sealed partial class MagnifyDock : Component
{
    private static readonly IReadOnlyList<MagnifyDockItem> s_defaultItems =
    [
        new MagnifyDockItem { Id = "files", Label = "Files", Glyph = ArcIcons.Folder, IsRunning = true },
        new MagnifyDockItem { Id = "browser", Label = "Browser", Glyph = ArcIcons.Globe, IsRunning = true },
        new MagnifyDockItem { Id = "photos", Label = "Photos", Glyph = ArcIcons.Image },
        new MagnifyDockItem { Id = "music", Label = "Music", Glyph = ArcIcons.Music },
        new MagnifyDockItem { Id = "chat", Label = "Messages", Glyph = ArcIcons.MessageCircle, IsRunning = true },
        new MagnifyDockItem { Id = "notes", Label = "Notes", Glyph = ArcIcons.PenLine },
        new MagnifyDockItem { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings },
    ];

    private readonly Ref<Element> _shelfRef = new();
    private readonly State<double> _pointerSlot = new(-10.0);
    private readonly State<int> _hoveredIndex = new(-1);
    private readonly State<int> _bouncingIndex = new(-1);
    private readonly State<double> _bounceOffset = new(0.0);
    private readonly State<int> _launchTick = new(0);
    private readonly HashSet<string> _launchedIds = new(StringComparer.Ordinal);

    private double _bounceVal;
    private double _bounceVel;
    private IDisposable? _bounceTimer;

    public IReadOnlyList<MagnifyDockItem>? Items { get; set; }
    public float ItemSize { get; set; } = 46f;
    public float Gap { get; set; } = 8f;
    public double Magnification { get; set; } = 1.55;
    public double Reach { get; set; } = 2.1;
    public bool MarksLaunched { get; set; } = true;
    public string Label { get; set; } = "Application dock";
    public Action<MagnifyDockItem, int>? OnItemLaunched { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _bounceTimer?.Dispose();
        _bounceTimer = null;
    }

    protected override Node Build()
    {
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        double pointerSlot = _pointerSlot.Value;
        int hovered = _hoveredIndex.Value;
        int bouncing = _bouncingIndex.Value;
        double bounceY = _bounceOffset.Value;
        _ = _launchTick.Value;

        var tokens = ArcThemeManager.Tokens;
        float baseSize = Math.Clamp(ItemSize, 34f, 64f);
        float gap = Math.Clamp(Gap, 4f, 18f);
        double maxMag = Math.Clamp(Magnification, 1.0, 2.2);
        double reach = Math.Max(0.8, Reach);

        var scales = new double[items.Count];
        float totalW = 24f;
        for (int i = 0; i < items.Count; i++)
        {
            double dist = Math.Abs(i - pointerSlot);
            double wave = dist < reach ? Math.Cos((dist / reach) * Math.PI * 0.5) : 0.0;
            scales[i] = 1.0 + (maxMag - 1.0) * wave * wave;
            totalW += (float)(baseSize * scales[i]) + (i < items.Count - 1 ? gap : 0f);
        }

        float shelfH = baseSize + 20f;
        var shelfBg = new PaintSurface((dc, rect) => PaintShelf(dc, rect, tokens))
        {
            Width = MathF.Max(220f, totalW),
            Height = shelfH,
            Class = "absolute inset-x-0 bottom-0 block w-full pointer-events-none",
        };

        var row = new Div
        {
            Class = "relative z-10 flex items-end justify-center px-3 pb-2.5",
            Style = FormattableString.Invariant($"gap: {gap:0.##}px; min-height: {baseSize * maxMag + 34f:0.##}px;"),
        };

        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            var item = items[i];
            double sc = scales[i];
            float size = (float)(baseSize * sc);
            float lift = (float)((sc - 1.0) * 14.0) + (bouncing == i ? (float)bounceY : 0f);
            bool running = item.IsRunning || (MarksLaunched && _launchedIds.Contains(ItemKey(item, i)));
            Color tileColor = ArcSpecialParts.SeriesColor(tokens, i, item.AccentColor);

            var iconChildren = new NodeList(2);
            if (hovered == i)
            {
                var tooltip = new Div
                {
                    Class = "absolute -top-8 left-1/2 -translate-x-1/2 rounded-pill border border-border bg-surface-raised px-2.5 py-0.5 text-[11px] font-medium text-foreground shadow-raised whitespace-nowrap pointer-events-none",
                    Children = [new UIText(item.Label)],
                };
                tooltip.Attributes["data-slot"] = "arc-magnify-dock-tooltip";
                iconChildren.Add(tooltip);
            }

            var tile = new UIButton
            {
                Style = FormattableString.Invariant(
                    $"width: {size:0.##}px; height: {size:0.##}px; transform: translateY(-{lift:0.##}px); background: linear-gradient(145deg, {ArcSpecialParts.CssColor(tileColor, 0.92f)}, {ArcSpecialParts.CssColor(ArcSpecialParts.LerpColor(tileColor, tokens.Foreground, 0.22f), 0.95f)});"),
                Class = "flex items-center justify-center rounded-2xl border border-surface-raised/35 text-accent-foreground shadow-raised cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnPointerEnter = _ =>
                {
                    _hoveredIndex.Value = idx;
                    _pointerSlot.Value = idx;
                },
                OnClick = _ => LaunchItem(item, idx),
                Children = [ArcSpecialParts.Glyph(item.Glyph ?? ArcIcons.Sparkles, "size-5 pointer-events-none")],
            };
            tile.Attributes["type"] = "button";
            tile.Attributes["aria-label"] = item.Label;
            tile.Attributes["data-slot"] = "arc-magnify-dock-item";
            iconChildren.Add(tile);

            var dot = new Div
            {
                Class = ArcSpecialParts.Cn(
                    "mt-1 size-1.5 rounded-pill transition-opacity",
                    running ? "bg-foreground opacity-80" : "opacity-0"),
            };

            row.Children.Add(new Div
            {
                Class = "relative flex flex-col items-center justify-end",
                Children = [new Div { Class = "relative flex items-end justify-center", Children = iconChildren }, dot],
            });
        }

        var shelf = new Div
        {
            Ref = _shelfRef,
            Class = "relative inline-flex items-end",
            OnPointerMove = e => HandlePointerMove(e, items.Count),
            OnPointerLeave = _ =>
            {
                _pointerSlot.Value = -10.0;
                _hoveredIndex.Value = -1;
            },
            Children = [shelfBg, row],
        };
        shelf.Attributes["data-slot"] = "arc-magnify-dock-shelf";
        shelf.Attributes["aria-label"] = Label;

        return ArcSpecialParts.Style(shelf, "arc-magnify-dock", "relative inline-flex select-none pt-6", Class, Rest);
    }

    private void HandlePointerMove(PointerEvent e, int count)
    {
        if (count <= 0 || _shelfRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return;

        double norm = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        double slot = norm * count - 0.5;
        _pointerSlot.Value = slot;
        _hoveredIndex.Value = Math.Clamp((int)Math.Round(slot), 0, count - 1);
    }

    private void LaunchItem(MagnifyDockItem item, int index)
    {
        if (MarksLaunched)
        {
            _launchedIds.Add(ItemKey(item, index));
            _launchTick.Update(v => v + 1);
        }
        _bouncingIndex.Value = index;
        _bounceVal = 16.0;
        _bounceVel = 60.0;
        _bounceOffset.Value = _bounceVal;
        _bounceTimer?.Dispose();
        _bounceTimer = null;
        if (Root?.Clock is not null)
        {
            ScheduleBounceTick();
        }
        else
        {
            _bounceOffset.Value = 0;
        }
        OnItemLaunched?.Invoke(item, index);
    }

    private void ScheduleBounceTick()
    {
        _bounceTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _bounceVal, ref _bounceVel, 0.0, 1.0 / 60.0, ArcMotionPresets.Snappy);
            _bounceOffset.Value = Math.Max(0.0, _bounceVal);
            if (moving) ScheduleBounceTick();
            else
            {
                _bounceTimer = null;
                _bouncingIndex.Value = -1;
            }
        });
    }

    private static string ItemKey(MagnifyDockItem item, int index)
        => !string.IsNullOrEmpty(item.Id) ? item.Id : index.ToString(CultureInfo.InvariantCulture);

    private static void PaintShelf(DrawingContext dc, Rect rect, ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        var shelfRect = new Rect(0f, 6f, rect.Width, MathF.Max(12f, rect.Height - 6f));
        float r = 20f;
        var bg = new LinearGradientBrush(
            new Point(0f, shelfRect.Top),
            new Point(0f, shelfRect.Bottom),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.86f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.SurfaceMuted, 0.92f)),
            ]);
        dc.FillRoundRect(new RoundRect(shelfRect, r), new Paint(bg));
        dc.StrokeRoundRect(new RoundRect(shelfRect.Inflate(-0.5f), r), ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.7f), new Stroke(1f));
        dc.DrawLine(
            new Point(r, shelfRect.Top + 1f),
            new Point(shelfRect.Width - r, shelfRect.Top + 1f),
            ArcSpecialParts.WithAlpha(tokens.Background, tokens.IsDark ? 0.14f : 0.65f),
            new Stroke(1f));
    }
}
