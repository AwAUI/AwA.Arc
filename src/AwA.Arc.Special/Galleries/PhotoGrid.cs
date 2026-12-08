using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Packing algorithm used by <see cref="PhotoGrid"/>.</summary>
public enum PhotoGridLayout
{
    Justified,
    Masonry,
}

/// <summary>One photo entry in <see cref="PhotoGrid"/>.</summary>
public sealed class PhotoGridPhoto
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public double AspectRatio { get; set; } = 1.5;
    public Color? AccentColor { get; set; }
}

/// <summary>
/// Edge-to-edge photo gallery supporting both Justified rows (uniform row height, exact full width)
/// and Masonry columns, with click-to-expand hero feature row and layout switching.
/// </summary>
public sealed partial class PhotoGrid : Component
{
    private static readonly IReadOnlyList<PhotoGridPhoto> s_defaultPhotos =
    [
        new PhotoGridPhoto { Id = "p1", Title = "Morning Harbor", Description = "Soft fog over timber pilings", AspectRatio = 1.55 },
        new PhotoGridPhoto { Id = "p2", Title = "Vertical Atrium", Description = "Spiral stair symmetry", AspectRatio = 0.78 },
        new PhotoGridPhoto { Id = "p3", Title = "Golden Mesa", Description = "Late afternoon canyon ridge", AspectRatio = 1.38 },
        new PhotoGridPhoto { Id = "p4", Title = "Studio Still", Description = "Ceramic & linen study", AspectRatio = 1.0 },
        new PhotoGridPhoto { Id = "p5", Title = "Pacific Overlook", Description = "Wide coastal horizon", AspectRatio = 1.72 },
        new PhotoGridPhoto { Id = "p6", Title = "Cedar Study", Description = "Filtered forest light", AspectRatio = 0.86 },
        new PhotoGridPhoto { Id = "p7", Title = "Glass Facade", Description = "Blue hour curtain wall", AspectRatio = 1.42 },
    ];

    private readonly State<PhotoGridLayout?> _layoutOverride = new((PhotoGridLayout?)null);
    private readonly State<int> _selectedIndex = new(-1);

    public IReadOnlyList<PhotoGridPhoto>? Photos { get; set; }
    public PhotoGridLayout Layout { get; set; } = PhotoGridLayout.Justified;
    public float RowHeight { get; set; } = 128f;
    public float Spacing { get; set; } = 8f;
    public bool IsSelectionEnabled { get; set; } = true;
    public string Label { get; set; } = "Photo grid";
    public Action<int, PhotoGridPhoto?>? OnSelectionChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var photos = Photos is { Count: > 0 } custom ? custom : s_defaultPhotos;
        var layout = _layoutOverride.Value ?? Layout;
        int selected = _selectedIndex.Value;
        if (selected >= photos.Count) selected = -1;
        var tokens = ArcThemeManager.Tokens;

        const float totalWidth = 560f;
        float gap = Math.Clamp(Spacing, 4f, 18f);
        float targetRowH = Math.Clamp(RowHeight, 92f, 180f);

        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-3 w-full",
            Children =
            [
                new UIText(FormattableString.Invariant($"{Label} · {photos.Count} photos"))
                {
                    Class = "text-xs font-semibold text-secondary",
                },
                new Div
                {
                    Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-muted p-0.5",
                    Children =
                    [
                        BuildLayoutToggle("Justified", layout == PhotoGridLayout.Justified, () => _layoutOverride.Value = PhotoGridLayout.Justified),
                        BuildLayoutToggle("Masonry", layout == PhotoGridLayout.Masonry, () => _layoutOverride.Value = PhotoGridLayout.Masonry),
                    ],
                },
            ],
        };
        toolbar.Attributes["data-slot"] = "arc-photo-grid-toolbar";

        var bodyChildren = new NodeList(3);
        bodyChildren.Add(toolbar);

        if (IsSelectionEnabled && selected >= 0)
        {
            var featured = photos[selected];
            var heroArt = new PaintSurface((dc, rect) => PaintPhoto(dc, rect, selected, featured, tokens))
            {
                Width = totalWidth,
                Height = 216f,
                Class = "block w-full",
            };
            var closeBtn = new UIButton
            {
                Class = "flex size-7 items-center justify-center rounded-pill bg-surface-raised/90 text-foreground hover:bg-surface-raised cursor-pointer outline-none",
                OnClick = _ => SelectPhoto(-1, photos),
                Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-4 pointer-events-none")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Collapse selected photo";

            var hero = new Div
            {
                Style = FormattableString.Invariant($"width: {totalWidth:0.##}px;"),
                Class = "relative overflow-hidden rounded-panel border border-accent/60 bg-surface-raised shadow-raised",
                Children =
                [
                    heroArt,
                    new Div
                    {
                        Class = "flex items-center justify-between gap-3 px-3.5 py-2.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(featured.Title) { Class = "text-sm font-semibold text-foreground truncate" },
                                    new UIText(featured.Description ?? "") { Class = "text-xs text-muted truncate" },
                                ],
                            },
                            closeBtn,
                        ],
                    },
                ],
            };
            hero.Attributes["data-slot"] = "arc-photo-grid-selected";
            bodyChildren.Add(hero);
        }

        bodyChildren.Add(layout == PhotoGridLayout.Justified
            ? BuildJustifiedGrid(photos, totalWidth, targetRowH, gap, selected, tokens)
            : BuildMasonryGrid(photos, totalWidth, gap, selected, tokens));

        return ArcSpecialParts.Style(
            new Div { Class = "inline-flex flex-col gap-3", Style = FormattableString.Invariant($"width: {totalWidth:0.##}px;"), Children = bodyChildren },
            "arc-photo-grid",
            "relative inline-flex flex-col",
            Class,
            Rest);
    }

    private Node BuildJustifiedGrid(IReadOnlyList<PhotoGridPhoto> photos, float width, float rowH, float gap, int selected, ArcDesignTokens tokens)
    {
        var rows = new Div
        {
            Class = "flex flex-col w-full",
            Style = FormattableString.Invariant($"gap: {gap:0.##}px;"),
        };

        int i = 0;
        while (i < photos.Count)
        {
            var rowIndices = new List<int>(4);
            double ratioSum = 0;
            while (i < photos.Count)
            {
                double ar = photos[i].AspectRatio > 0 ? photos[i].AspectRatio : 1.5;
                rowIndices.Add(i);
                ratioSum += ar;
                i++;
                double estWidth = ratioSum * rowH + (rowIndices.Count - 1) * gap;
                if (estWidth >= width * 0.92 || rowIndices.Count >= 3) break;
            }

            float availW = width - (rowIndices.Count - 1) * gap;
            float computedH = Math.Clamp((float)(availW / Math.Max(0.5, ratioSum)), rowH * 0.72f, rowH * 1.35f);
            var rowDiv = new Div
            {
                Class = "flex items-stretch w-full",
                Style = FormattableString.Invariant($"gap: {gap:0.##}px;"),
            };

            for (int j = 0; j < rowIndices.Count; j++)
            {
                int idx = rowIndices[j];
                double ar = photos[idx].AspectRatio > 0 ? photos[idx].AspectRatio : 1.5;
                float tileW = (float)(availW * (ar / ratioSum));
                rowDiv.Children.Add(BuildTile(idx, photos[idx], tileW, computedH, idx == selected, photos, tokens));
            }
            rows.Children.Add(rowDiv);
        }

        return rows;
    }

    private Node BuildMasonryGrid(IReadOnlyList<PhotoGridPhoto> photos, float width, float gap, int selected, ArcDesignTokens tokens)
    {
        const int colCount = 3;
        float colW = (width - gap * (colCount - 1)) / colCount;
        var colHeights = new float[colCount];
        var cols = new Div[colCount];
        for (int c = 0; c < colCount; c++)
        {
            cols[c] = new Div
            {
                Class = "flex flex-col",
                Style = FormattableString.Invariant($"width: {colW:0.##}px; gap: {gap:0.##}px;"),
            };
        }

        for (int i = 0; i < photos.Count; i++)
        {
            int targetCol = 0;
            for (int c = 1; c < colCount; c++)
            {
                if (colHeights[c] < colHeights[targetCol]) targetCol = c;
            }
            double ar = photos[i].AspectRatio > 0 ? photos[i].AspectRatio : 1.3;
            float tileH = Math.Clamp((float)(colW / ar), 88f, 210f);
            cols[targetCol].Children.Add(BuildTile(i, photos[i], colW, tileH, i == selected, photos, tokens));
            colHeights[targetCol] += tileH + gap;
        }

        return new Div
        {
            Class = "flex items-start w-full",
            Style = FormattableString.Invariant($"gap: {gap:0.##}px;"),
            Children = [cols[0], cols[1], cols[2]],
        };
    }

    private UIButton BuildTile(int idx, PhotoGridPhoto photo, float w, float h, bool isSelected, IReadOnlyList<PhotoGridPhoto> photos, ArcDesignTokens tokens)
    {
        var art = new PaintSurface((dc, rect) => PaintPhoto(dc, rect, idx, photo, tokens))
        {
            Width = w,
            Height = h,
            Class = "block",
        };

        var btn = new UIButton
        {
            Style = FormattableString.Invariant($"width: {w:0.##}px; height: {h:0.##}px;"),
            Class = ArcSpecialParts.Cn(
                "relative overflow-hidden rounded-control border transition-all cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                isSelected ? "border-accent ring-2 ring-accent/40" : "border-border hover:border-border-strong"),
            OnClick = _ =>
            {
                if (IsSelectionEnabled)
                {
                    SelectPhoto(_selectedIndex.Peek() == idx ? -1 : idx, photos);
                }
            },
            Children =
            [
                art,
                new Div
                {
                    Class = "absolute inset-x-0 bottom-0 bg-scrim/55 px-2 py-1 text-left pointer-events-none",
                    Children = [new UIText(photo.Title) { Class = "text-[11px] font-medium text-accent-foreground truncate" }],
                },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = photo.Title;
        btn.Attributes["data-slot"] = "arc-photo-grid-tile";
        return btn;
    }

    private static UIButton BuildLayoutToggle(string label, bool active, Action onClick)
    {
        var btn = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "rounded-pill px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer outline-none",
                active ? "bg-surface-raised text-foreground shadow-resting" : "text-secondary hover:text-foreground"),
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private void SelectPhoto(int index, IReadOnlyList<PhotoGridPhoto> photos)
    {
        _selectedIndex.Value = index;
        OnSelectionChanged?.Invoke(index, index >= 0 && index < photos.Count ? photos[index] : null);
    }

    private static void PaintPhoto(DrawingContext dc, Rect rect, int idx, PhotoGridPhoto photo, ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        Color c1 = ArcSpecialParts.SeriesColor(tokens, idx, photo.AccentColor);
        Color c2 = ArcSpecialParts.SeriesColor(tokens, idx + 2);

        var bg = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [new GradientStop(0f, c1), new GradientStop(1f, c2)]);
        dc.FillRect(rect, new Paint(bg));

        float cx = rect.Width * (0.28f + (idx % 3) * 0.22f);
        float cy = rect.Height * 0.36f;
        ArcSpecialParts.DrawCircle(dc, cx, cy, MathF.Min(rect.Width, rect.Height) * 0.28f, ArcSpecialParts.WithAlpha(tokens.Background, 0.24f));

        var ridge = new PathBuilder();
        ridge.MoveTo(0f, rect.Height);
        ridge.LineTo(0f, rect.Height * 0.72f);
        ridge.LineTo(rect.Width * 0.42f, rect.Height * (0.48f + (idx % 2) * 0.1f));
        ridge.LineTo(rect.Width, rect.Height * 0.68f);
        ridge.LineTo(rect.Width, rect.Height);
        ridge.Close();
        dc.FillPath(ridge.ToPath(), ArcSpecialParts.WithAlpha(tokens.Foreground, 0.25f));
    }
}
