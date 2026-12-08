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
/// A macOS-inspired desktop app dock whose icons swell in a smooth spring-damped cosine bell wave
/// under the pointer (matching AtomUI.Arc <c>MagnifyDockModel</c>), displaying a floating pill
/// tooltip bubble above the focused icon and performing a 3-hop damped launch bounce with a running indicator dot.
/// </summary>
public sealed partial class MagnifyDock : Component
{
    private static readonly double[] s_hopHeights = [0.62, 0.30, 0.12];
    private const double HopSeconds = 0.34;
    private static readonly SpringSpec s_scaleSpring = SpringSpec.FromPhysical(420.0, 34.0);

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
    private readonly Ref<Element> _shelfBgRef = new();
    private readonly State<int> _hoveredIndex = new(-1);
    private readonly State<int> _motionTick = new(0);
    private readonly HashSet<string> _launchedIds = new(StringComparer.Ordinal);

    private double[] _scales = [];
    private double[] _scaleVels = [];
    private double[] _bounces = [];
    private double _lensSlot = double.NaN;
    private float _sheenX = 0.5f;
    private double _sheenAlpha;
    private double _sheenAlphaTarget;
    private IDisposable? _animTimer;

    public IReadOnlyList<MagnifyDockItem>? Items { get; set; }
    public float ItemSize { get; set; } = 48f;
    public float Gap { get; set; } = 8f;
    public double Magnification { get; set; } = 1.72;
    public double Reach { get; set; } = 2.4;
    public bool MarksLaunched { get; set; } = true;
    public string Label { get; set; } = "Application dock";
    public Action<MagnifyDockItem, int>? OnItemLaunched { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    private void EnsureArrays(int count)
    {
        if (_scales.Length == count) return;
        _scales = new double[count];
        _scaleVels = new double[count];
        _bounces = new double[count];
        for (int i = 0; i < count; i++)
        {
            _scales[i] = 1.0;
            _bounces[i] = -1.0;
        }
    }

    protected override Node Build()
    {
        _ = _motionTick.Value;
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        EnsureArrays(items.Count);

        int hovered = _hoveredIndex.Value;
        var tokens = ArcThemeManager.Tokens;
        float baseSize = Math.Clamp(ItemSize, 36f, 64f);
        float gap = Math.Clamp(Gap, 4f, 18f);
        double maxMag = Math.Clamp(Magnification, 1.0, 2.2);

        float totalW = 28f;
        for (int i = 0; i < items.Count; i++)
        {
            totalW += (float)(baseSize * _scales[i]) + (i < items.Count - 1 ? gap : 0f);
        }

        float shelfH = baseSize + 22f;
        var shelfBg = new DrawingSurface(ctx =>
            PaintShelf(ctx.DrawingContext, ctx.ContentBox, _sheenX, (float)_sheenAlpha, ArcThemeManager.Tokens))
        {
            Ref = _shelfBgRef,
            Width = MathF.Max(240f, totalW),
            Height = shelfH,
            Class = "absolute inset-x-0 bottom-0 block w-full pointer-events-none",
        };

        var row = new Div
        {
            Class = "relative z-10 flex items-end justify-center px-3.5 pb-2.5",
            Style = FormattableString.Invariant($"gap: {gap:0.##}px; min-height: {baseSize * maxMag + 44f:0.##}px;"),
        };

        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            var item = items[i];
            double sc = Math.Clamp(_scales[i], 1.0, maxMag + 0.15);
            float size = (float)(baseSize * sc);
            float hopLift = (float)ComputeBounceLift(i, baseSize);
            float lift = (float)((sc - 1.0) * 12.0) + hopLift;
            bool running = item.IsRunning || (MarksLaunched && _launchedIds.Contains(ItemKey(item, i)));
            Color tileColor = ArcSpecialParts.SeriesColor(tokens, i, item.AccentColor);
            Color tileDark = ArcSpecialParts.LerpColor(tileColor, new Color(0.05f, 0.06f, 0.12f, 1f), 0.28f);
            Color tileLight = ArcSpecialParts.LerpColor(tileColor, new Color(1f, 1f, 1f, 1f), 0.24f);

            var iconChildren = new NodeList(2);
            if (hovered == i)
            {
                var tooltip = new Div
                {
                    Class = "absolute -top-9 left-1/2 -translate-x-1/2 flex flex-col items-center pointer-events-none",
                    Children =
                    [
                        new Div
                        {
                            Class = "rounded-pill border border-border bg-surface-raised/95 px-2.5 py-0.5 text-[11px] font-semibold text-foreground shadow-floating whitespace-nowrap",
                            Children = [new UIText(item.Label)],
                        },
                        new Div
                        {
                            Class = "size-1.5 -mt-1 rotate-45 border-r border-b border-border bg-surface-raised/95",
                        },
                    ],
                };
                tooltip.Attributes["data-slot"] = "arc-magnify-dock-tooltip";
                iconChildren.Add(tooltip);
            }

            float iconGlyphPx = MathF.Round(size * 0.44f);
            var tile = new UIButton
            {
                Style = FormattableString.Invariant(
                    $"width: {size:0.##}px; height: {size:0.##}px; transform: translateY(-{lift:0.##}px); border-radius: {MathF.Round(size * 0.26f):0}px; background: linear-gradient(155deg, {ArcSpecialParts.CssColor(tileLight, 0.96f)}, {ArcSpecialParts.CssColor(tileColor, 0.96f)} 45%, {ArcSpecialParts.CssColor(tileDark, 0.98f)}); box-shadow: inset 0 1px 1px rgba(255,255,255,0.45), 0 6px 14px rgba(0,0,0,0.22);"),
                Class = "flex items-center justify-center border border-white/25 text-white cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnPointerEnter = _ =>
                {
                    _hoveredIndex.Value = idx;
                    _lensSlot = idx;
                    _sheenAlphaTarget = 1.0;
                    EnsureAnim(items.Count);
                },
                OnClick = _ => LaunchItem(item, idx, items.Count),
                Children =
                [
                    new AwAUI.UI.Svg(item.Glyph ?? ArcIcons.Sparkles)
                    {
                        Style = FormattableString.Invariant($"width: {iconGlyphPx:0}px; height: {iconGlyphPx:0}px;"),
                        Class = "shrink-0 pointer-events-none",
                    },
                ],
            };
            tile.Attributes["type"] = "button";
            tile.Attributes["aria-label"] = item.Label;
            tile.Attributes["data-slot"] = "arc-magnify-dock-item";
            iconChildren.Add(tile);

            var dot = new Div
            {
                Class = ArcSpecialParts.Cn(
                    "mt-1.5 size-1.5 rounded-pill transition-opacity",
                    running ? "bg-foreground opacity-85" : "opacity-0"),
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
                _lensSlot = double.NaN;
                _sheenAlphaTarget = 0.0;
                if (_hoveredIndex.Peek() != -1) _hoveredIndex.Value = -1;
                EnsureAnim(items.Count);
            },
            Children = [shelfBg, row],
        };
        shelf.Attributes["data-slot"] = "arc-magnify-dock-shelf";
        shelf.Attributes["aria-label"] = Label;

        return ArcSpecialParts.Style(shelf, "arc-magnify-dock", "relative inline-flex select-none pt-8", Class, Rest);
    }

    private double ComputeBounceLift(int i, float baseSize)
    {
        double t = _bounces[i];
        if (t < 0) return 0.0;
        int hop = (int)(t / HopSeconds);
        if (hop >= s_hopHeights.Length) return 0.0;
        double phase = (t - hop * HopSeconds) / HopSeconds;
        return s_hopHeights[hop] * baseSize * Math.Sin(Math.PI * phase);
    }

    private double TargetScale(int i)
    {
        if (double.IsNaN(_lensSlot)) return 1.0;
        double reach = Math.Max(0.8, Reach);
        double dist = Math.Abs(i - _lensSlot) / reach;
        if (dist >= 1.0) return 1.0;
        // Exact raised-cosine bell wave from MagnifyDockModel.cs
        double bell = (1.0 + Math.Cos(Math.PI * dist)) * 0.5;
        return 1.0 + (Math.Clamp(Magnification, 1.0, 2.2) - 1.0) * bell;
    }

    private void HandlePointerMove(PointerEvent e, int count)
    {
        if (count <= 0 || _shelfRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return;

        double norm = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        _sheenX = (float)norm;
        _sheenAlphaTarget = 1.0;
        _lensSlot = norm * count - 0.5;
        int nearest = Math.Clamp((int)Math.Round(_lensSlot), 0, count - 1);
        if (_hoveredIndex.Peek() != nearest) _hoveredIndex.Value = nearest;
        (_shelfBgRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        EnsureAnim(count);
    }

    private void LaunchItem(MagnifyDockItem item, int index, int count)
    {
        EnsureArrays(count);
        if (MarksLaunched)
        {
            _launchedIds.Add(ItemKey(item, index));
        }
        if (index >= 0 && index < _bounces.Length)
        {
            _bounces[index] = 0.0;
        }
        EnsureAnim(count);
        _motionTick.Update(v => v + 1);
        OnItemLaunched?.Invoke(item, index);
    }

    private void EnsureAnim(int count)
    {
        EnsureArrays(count);
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full || Root?.Clock is null)
        {
            for (int i = 0; i < count; i++)
            {
                _scales[i] = TargetScale(i);
                _scaleVels[i] = 0.0;
                _bounces[i] = -1.0;
            }
            _sheenAlpha = _sheenAlphaTarget;
            _motionTick.Update(v => v + 1);
            return;
        }
        if (_animTimer is not null) return;
        ScheduleTick(count);
    }

    private void ScheduleTick(int count)
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(24), () =>
        {
            _animTimer = null;
            if (!IsMounted) return;
            EnsureArrays(count);
            const double dt = 0.024;
            bool layoutMoved = false;
            for (int i = 0; i < count; i++)
            {
                double target = TargetScale(i);
                if (ArcSpecialParts.StepSpring(ref _scales[i], ref _scaleVels[i], target, dt, in s_scaleSpring))
                {
                    layoutMoved = true;
                }
                if (_bounces[i] >= 0.0)
                {
                    _bounces[i] += dt;
                    if (_bounces[i] >= HopSeconds * s_hopHeights.Length)
                    {
                        _bounces[i] = -1.0;
                    }
                    else
                    {
                        layoutMoved = true;
                    }
                }
            }

            double da = _sheenAlphaTarget - _sheenAlpha;
            bool sheenMoved = Math.Abs(da) > 0.005;
            if (sheenMoved) _sheenAlpha += da * Math.Min(1.0, dt * 10.0);
            else _sheenAlpha = _sheenAlphaTarget;

            if (layoutMoved) _motionTick.Update(v => v + 1);
            (_shelfBgRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

            if (layoutMoved || sheenMoved) ScheduleTick(count);
        });
    }

    private static string ItemKey(MagnifyDockItem item, int index)
        => !string.IsNullOrEmpty(item.Id) ? item.Id : index.ToString(CultureInfo.InvariantCulture);

    private static void PaintShelf(DrawingContext dc, Rect rect, float sheenX, float sheenAlpha, ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        var shelfRect = new Rect(0f, 6f, rect.Width, MathF.Max(14f, rect.Height - 6f));
        float r = 22f;
        GlassOpticalPainter.PaintPane(dc, shelfRect, r, new Point(sheenX, 0.25f), sheenAlpha, 0.85f, tokens);
    }
}
