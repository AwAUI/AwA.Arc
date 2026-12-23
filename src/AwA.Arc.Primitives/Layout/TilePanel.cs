using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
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
/// across a configurable column grid with dense packing (<c>grid-auto-flow: dense</c>),
/// per-tile column/row spans, and zero-rebuild 2D FLIP spring reflow on layout changes.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "LayoutFlipAnimator is disposed in Component.OnUnmount.")]
public sealed partial class TilePanel : Component
{
    private LayoutFlipAnimator _flip => field ??= new();
    private Ref<Element> _gridRef => field ??= new();
    private int _lastLayoutSig;
    private bool _hasLastLayoutSig;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _flip.IsAnimating;

    /// <summary>Number of equal-width grid columns (default 4).</summary>
    public int Columns { get; set; } = 4;

    /// <summary>Gap in logical pixels between tiles (default 12).</summary>
    public float Gap { get; set; } = 12f;

    /// <summary>Base row height in logical pixels (default 104).</summary>
    public float RowHeight { get; set; } = 104f;

    /// <summary>Enables dense CSS grid packing (<c>grid-auto-flow: dense</c>) to fill gaps left by multi-span tiles (default true).</summary>
    public bool Dense { get; set; } = true;

    /// <summary>Enables smooth 2D FLIP spring animation when columns, spans, or tiles change (default true).</summary>
    public bool AnimateLayout { get; set; } = true;

    /// <summary>Structured tile items with explicit column/row spans.</summary>
    public IReadOnlyList<TileItem>? Tiles { get; set; }

    /// <summary>Fallback plain child nodes (each treated as a 1×1 tile when <see cref="Tiles"/> is null).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the grid container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _flip.Dispose();
    }

    protected override Node Build()
    {
        _buildCount++;
        int cols = Math.Max(1, Columns);
        float gap = MathF.Max(0f, Gap);
        float rowH = MathF.Max(32f, RowHeight);
        bool dense = Dense;
        var motion = AnimateLayout ? ArcThemeManager.MotionLevel : ArcMotionLevel.Off;

        _flip.BeginBuild();
        var sig = new HashCode();
        sig.Add(cols);
        sig.Add(MathF.Round(gap * 10f));
        sig.Add(MathF.Round(rowH * 10f));
        sig.Add(dense);

        var gridChildren = new NodeList();
        if (Tiles is { Count: > 0 })
        {
            sig.Add(Tiles.Count);
            for (int i = 0; i < Tiles.Count; i++)
            {
                var tile = Tiles[i];
                int cSpan = Math.Clamp(tile.ColumnSpan, 1, cols);
                int rSpan = Math.Max(1, tile.RowSpan);
                string tileId = !string.IsNullOrEmpty(tile.Id) ? tile.Id : "tile-" + i.ToString(CultureInfo.InvariantCulture);
                sig.Add(tileId, StringComparer.Ordinal);
                sig.Add(cSpan);
                sig.Add(rSpan);

                _flip.RegisterItem(tileId);
                var cell = new Div
                {
                    Key = tileId,
                    Ref = _flip.GetItemRef(tileId),
                    Class = "min-w-0 min-h-0 flex flex-col",
                    Style = FormattableString.Invariant($"grid-column: span {cSpan} / span {cSpan}; grid-row: span {rSpan} / span {rSpan};"),
                    Children = [tile.Content],
                };
                cell.Attributes["data-slot"] = "arc-tile-item";
                cell.Attributes["data-tile-id"] = tileId;
                cell.Attributes["data-col-span"] = cSpan.ToString(CultureInfo.InvariantCulture);
                cell.Attributes["data-row-span"] = rSpan.ToString(CultureInfo.InvariantCulture);
                gridChildren.Add(cell);
            }
        }
        else if (Children is { Count: > 0 })
        {
            sig.Add(Children.Count);
            for (int i = 0; i < Children.Count; i++)
            {
                string tileId = "tile-child-" + i.ToString(CultureInfo.InvariantCulture);
                sig.Add(tileId, StringComparer.Ordinal);

                _flip.RegisterItem(tileId);
                var cell = new Div
                {
                    Key = tileId,
                    Ref = _flip.GetItemRef(tileId),
                    Class = "min-w-0 min-h-0 flex flex-col",
                    Children = [Children[i]],
                };
                cell.Attributes["data-slot"] = "arc-tile-item";
                gridChildren.Add(cell);
            }
        }

        int layoutSig = sig.ToHashCode();
        bool layoutChanged = _hasLastLayoutSig && layoutSig != _lastLayoutSig;
        _lastLayoutSig = layoutSig;
        _hasLastLayoutSig = true;

        _flip.EndBuild(Root, _gridRef.Current, motion, layoutChanged, fadeEnteringItems: true);

        string flowClause = dense ? " grid-auto-flow: dense;" : " grid-auto-flow: row;";
        var grid = new Div
        {
            Ref = _gridRef,
            Style = FormattableString.Invariant(
                $"display: grid; grid-template-columns: repeat({cols}, minmax(0, 1fr)); grid-auto-rows: minmax({rowH:0.##}px, auto);{flowClause} gap: {gap:0.##}px;"),
            Children = gridChildren,
        };
        grid.Attributes["data-columns"] = cols.ToString(CultureInfo.InvariantCulture);
        grid.Attributes["data-dense"] = dense ? "true" : "false";

        return ArcParts.Style(grid, "arc-tile-panel", "w-full", Class, Rest);
    }
}
