using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Synchronized interactive legend for <see cref="DonutChart"/>, porting official
/// <c>TKCode.Arc/Charts/DonutChart/DonutChartLegend.cs</c> 1:1 on a retained <see cref="DrawingSurface"/>.
/// Supports hover highlight, press scale (0.985), click-to-toggle or click-to-select, smooth spring counting
/// values &amp; shares, smooth solid-to-hollow swatch dot transitions, last-visible-slice protection, and full
/// keyboard navigation — all with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class DonutChartLegend : Component
{
    private readonly Ref<Element> _surfaceRef = new();
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;

    private string? _hoveredKey;
    private string? _pressedKey;
    private int _focusedRowIndex = -1;
    private bool _isFocused;
    private bool _focusVisible;
    private int _paintVersion;

    /// <summary>Owning <see cref="DonutChart"/> synchronized with this legend.</summary>
    public DonutChart? Owner { get; set; }

    /// <summary>Additional CSS classes merged onto the legend surface.</summary>
    public string? Class { get; set; }

    /// <summary>Number of times <see cref="Build"/> executed (stays constant across hover, toggle, and spring ticks).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the legend <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Zero-based index of the keyboard-focused interactive legend row, or -1 when none.</summary>
    public int FocusedRowIndex => _focusedRowIndex;

    internal void Invalidate(bool layoutChanged)
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            if (layoutChanged)
            {
                dse.InvalidateLayout();
            }
            else
            {
                dse.InvalidatePaint();
            }
        }
    }

    protected override void OnUnmount()
    {
        if (Owner is { } owner)
        {
            owner.DetachLegend(this);
        }
        _hoveredKey = null;
        _pressedKey = null;
        _isFocused = false;
        _focusVisible = false;
        _focusedRowIndex = -1;
    }

    protected override Node Build()
    {
        BuildCount++;
        var owner = Owner;
        owner?.AttachLegend(this);

        _paintDelegate ??= PaintSurface;
        _measureDelegate ??= MeasureSurface;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            PaintVersion = _paintVersion,
            TabIndex = owner is not null && owner.Slices.Count > 0 ? 0 : null,
            ClipToBounds = false,
            Class = ArcParts.Cn("block min-w-[220px] max-w-[360px] flex-1 select-none outline-none cursor-pointer", Class),
            OnPointerMove = OnPointerMove,
            OnPointerLeave = OnPointerLeave,
            OnPointerDown = OnPointerDown,
            OnPointerUp = OnPointerUp,
            OnFocus = OnFocus,
            OnBlur = OnBlur,
            OnKeyDown = OnKeyDown,
        };
        surface.Attributes["data-slot"] = "arc-donut-legend";
        surface.Attributes["role"] = "list";
        surface.Attributes["aria-label"] = owner is not null
            ? $"{owner.EffectiveChartLabel} legend"
            : "Donut chart legend";

        return surface;
    }

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        if (Owner is not { } owner)
        {
            return default;
        }
        var tokens = ArcThemeManager.PeekTokens();
        return owner.Renderer.MeasureLegend(ctx.TextEngine, owner.Engine, tokens, ctx.AvailableWidth);
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        if (Owner is not { } owner)
        {
            return;
        }
        var tokens = ArcThemeManager.PeekTokens();
        owner.Renderer.PaintLegend(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            owner.Engine,
            tokens,
            _focusedRowIndex,
            _isFocused && _focusVisible);
    }

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var box = el.GetBoundingClientRect();
            if (box.Width > 0f)
            {
                return new Point(e.Position.X - box.X, e.Position.Y - box.Y);
            }
        }
        return e.Position;
    }

    private string? HitTestRowKey(Point localPoint, out int interactiveIndex)
    {
        interactiveIndex = -1;
        if (Owner is not { } owner)
        {
            return null;
        }
        var rows = owner.Engine.LegendRows;
        int idx = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.IsLeaving)
            {
                continue;
            }
            if (row.Bounds.Height > 0.5f && localPoint.Y >= row.Bounds.Top && localPoint.Y <= row.Bounds.Bottom)
            {
                interactiveIndex = idx;
                return row.Slice.Key;
            }
            idx++;
        }
        return null;
    }

    private void OnPointerMove(PointerEvent e)
    {
        if (Owner is not { } owner || e.PointerType == PointerType.Touch)
        {
            return;
        }

        string? hitKey = HitTestRowKey(ToLocal(e), out _);
        if (!string.Equals(_hoveredKey, hitKey, StringComparison.Ordinal))
        {
            _hoveredKey = hitKey;
            owner.HandleLegendHover(hitKey);
        }
    }

    private void OnPointerLeave(PointerEvent e)
    {
        if (Owner is not { } owner)
        {
            return;
        }
        _hoveredKey = null;
        _pressedKey = null;
        owner.HandleLegendLeave();
    }

    private void OnPointerDown(PointerEvent e)
    {
        if (Owner is not { } owner)
        {
            return;
        }
        string? hitKey = HitTestRowKey(ToLocal(e), out int idx);
        if (hitKey is null)
        {
            return;
        }
        _pressedKey = hitKey;
        _focusedRowIndex = idx;
        _focusVisible = false;
        owner.HandleLegendPress(hitKey);
    }

    private void OnPointerUp(PointerEvent e)
    {
        if (Owner is not { } owner || _pressedKey is null)
        {
            return;
        }
        string pressed = _pressedKey;
        _pressedKey = null;
        owner.HandleLegendPress(null);

        string? releaseKey = HitTestRowKey(ToLocal(e), out _);
        if (string.Equals(releaseKey, pressed, StringComparison.Ordinal))
        {
            owner.ActivateRow(pressed);
        }
    }

    private void OnFocus(FocusEvent e)
    {
        if (Owner is not { } owner)
        {
            return;
        }
        _isFocused = true;
        _focusVisible = true;
        int count = owner.Slices.Count;
        if (count > 0)
        {
            if (_focusedRowIndex < 0 || _focusedRowIndex >= count)
            {
                _focusedRowIndex = 0;
            }
            var slice = owner.Slices[_focusedRowIndex];
            owner.HandleLegendFocusPreview(owner.IsSliceHidden(slice.Key) ? null : slice.Key);
        }
        Invalidate(layoutChanged: false);
    }

    private void OnBlur(FocusEvent e)
    {
        _isFocused = false;
        _focusVisible = false;
        _pressedKey = null;
        Owner?.HandleLegendBlur();
        Invalidate(layoutChanged: false);
    }

    private void OnKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || Owner is not { } owner)
        {
            return;
        }

        var slices = owner.Slices;
        if (slices.Count == 0)
        {
            return;
        }

        if (e.Key == "Escape")
        {
            if (owner.CurrentActiveKey is not null || owner.CurrentKey is not null)
            {
                owner.ClearSelectionAndPreview();
                e.PreventDefault();
            }
            return;
        }

        if (e.Key == "Enter" || e.Key == " ")
        {
            int idx = _focusedRowIndex >= 0 && _focusedRowIndex < slices.Count ? _focusedRowIndex : 0;
            owner.ActivateRow(slices[idx].Key);
            e.PreventDefault();
            return;
        }

        int current = _focusedRowIndex >= 0 && _focusedRowIndex < slices.Count ? _focusedRowIndex : 0;
        int? next = e.Key switch
        {
            "ArrowDown" or "ArrowRight" => (current + 1) % slices.Count,
            "ArrowUp" or "ArrowLeft" => (current - 1 + slices.Count) % slices.Count,
            "Home" => 0,
            "End" => slices.Count - 1,
            _ => null,
        };

        if (next is { } target)
        {
            _focusedRowIndex = target;
            _focusVisible = true;
            var slice = slices[target];
            owner.HandleLegendFocusPreview(owner.IsSliceHidden(slice.Key) ? null : slice.Key);
            Invalidate(layoutChanged: false);
            e.PreventDefault();
        }
    }
}
