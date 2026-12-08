using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Grid tile descriptor with explicit column and row spans for <see cref="TilePanel"/>.</summary>
public sealed record TileItem(
    string Id,
    Node Content,
    int ColumnSpan = 1,
    int RowSpan = 1);

/// <summary>
/// Bento / dashboard tile grid panel arranging children or <see cref="TileItem"/> cards
/// across a configurable column grid with per-tile column and row spans.
/// </summary>
public sealed partial class TilePanel : Component
{
    /// <summary>Number of equal-width grid columns (default 4).</summary>
    public int Columns { get; set; } = 4;

    /// <summary>Gap in logical pixels between tiles (default 12).</summary>
    public float Gap { get; set; } = 12f;

    /// <summary>Base row height in logical pixels (default 104).</summary>
    public float RowHeight { get; set; } = 104f;

    /// <summary>Structured tile items with explicit column/row spans.</summary>
    public IReadOnlyList<TileItem>? Tiles { get; set; }

    /// <summary>Fallback plain child nodes (each treated as a 1×1 tile when <see cref="Tiles"/> is null).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the grid container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int cols = Math.Max(1, Columns);
        float gap = MathF.Max(0f, Gap);
        float rowH = MathF.Max(32f, RowHeight);

        var gridChildren = new NodeList();
        if (Tiles is { Count: > 0 })
        {
            for (int i = 0; i < Tiles.Count; i++)
            {
                var tile = Tiles[i];
                int cSpan = Math.Clamp(tile.ColumnSpan, 1, cols);
                int rSpan = Math.Max(1, tile.RowSpan);
                var cell = new Div
                {
                    Key = tile.Id,
                    Class = "min-w-0 min-h-0 flex flex-col",
                    Style = FormattableString.Invariant($"grid-column: span {cSpan} / span {cSpan}; grid-row: span {rSpan} / span {rSpan};"),
                    Children = [tile.Content],
                };
                cell.Attributes["data-slot"] = "arc-tile-item";
                cell.Attributes["data-col-span"] = cSpan.ToString(CultureInfo.InvariantCulture);
                cell.Attributes["data-row-span"] = rSpan.ToString(CultureInfo.InvariantCulture);
                gridChildren.Add(cell);
            }
        }
        else if (Children is { Count: > 0 })
        {
            for (int i = 0; i < Children.Count; i++)
            {
                var cell = new Div
                {
                    Class = "min-w-0 min-h-0 flex flex-col",
                    Children = [Children[i]],
                };
                cell.Attributes["data-slot"] = "arc-tile-item";
                gridChildren.Add(cell);
            }
        }

        var grid = new Div
        {
            Style = FormattableString.Invariant(
                $"display: grid; grid-template-columns: repeat({cols}, minmax(0, 1fr)); grid-auto-rows: minmax({rowH:0.##}px, auto); gap: {gap:0.##}px;"),
            Children = gridChildren,
        };
        grid.Attributes["data-columns"] = cols.ToString(CultureInfo.InvariantCulture);

        return ArcParts.Style(grid, "arc-tile-panel", "w-full", Class, Rest);
    }
}
