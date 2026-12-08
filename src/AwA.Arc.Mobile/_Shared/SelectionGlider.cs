using System;
using System.Globalization;

namespace AwA.Arc.Mobile;

/// <summary>Measured bounds of a selected segment or tab for <see cref="SelectionGlider"/>.</summary>
public readonly record struct GliderBounds(double Left, double Top, double Width, double Height)
{
    public bool IsValid => Width > 0 && Height > 0 && double.IsFinite(Left) && double.IsFinite(Top);
}

/// <summary>
/// Tracks the active selection index and measured bounds for gliding pill indicators in
/// <see cref="Segmented"/> and <see cref="Tabbar"/>. Respects <see cref="ArcThemeManager.MotionLevel"/>:
/// glides when motion is <see cref="ArcMotionLevel.Full"/> and snaps immediately under reduced or off motion.
/// </summary>
public class SelectionGlider
{
    public int ActiveIndex { get; private set; } = -1;
    public int ItemCount { get; private set; }
    public GliderBounds? Bounds { get; private set; }
    public bool HasMoved { get; private set; }

    /// <summary>Whether the glider should animate its transition rather than snapping immediately.</summary>
    public bool ShouldAnimate => HasMoved && ArcThemeManager.MotionLevel == ArcMotionLevel.Full;

    /// <summary>Updates the active selection index and optional measured bounds.</summary>
    public bool Update(int activeIndex, int itemCount, GliderBounds? bounds = null)
    {
        int clampedCount = Math.Max(0, itemCount);
        int clampedIndex = clampedCount == 0 ? -1 : Math.Clamp(activeIndex, -1, clampedCount - 1);

        bool indexChanged = clampedIndex != ActiveIndex;
        bool countChanged = clampedCount != ItemCount;
        bool boundsChanged = Bounds != bounds;

        if (indexChanged && ActiveIndex >= 0 && clampedIndex >= 0)
        {
            HasMoved = true;
        }

        ActiveIndex = clampedIndex;
        ItemCount = clampedCount;
        Bounds = bounds;
        return indexChanged || countChanged || boundsChanged;
    }

    /// <summary>Snaps the glider to <paramref name="activeIndex"/> without animation.</summary>
    public void Snap(int activeIndex, int itemCount, GliderBounds? bounds = null)
    {
        HasMoved = false;
        ActiveIndex = itemCount <= 0 ? -1 : Math.Clamp(activeIndex, -1, itemCount - 1);
        ItemCount = Math.Max(0, itemCount);
        Bounds = bounds;
    }

    /// <summary>Clears any active selection and bounds.</summary>
    public void Clear()
    {
        ActiveIndex = -1;
        Bounds = null;
        HasMoved = false;
    }

    /// <summary>
    /// Computes an inline CSS transform/width style for equal-width segmented/tab tracks when measured bounds
    /// are not yet available, or exact pixel bounds when measured.
    /// </summary>
    public string? BuildHorizontalStyle(double insetPx = 3)
    {
        if (ActiveIndex < 0 || ItemCount <= 0)
        {
            return null;
        }

        string transition = ShouldAnimate
            ? ""
            : "; transition: none";

        if (Bounds is { IsValid: true } b)
        {
            return string.Concat(
                "transform: translateX(",
                b.Left.ToString("0.##", CultureInfo.InvariantCulture),
                "px); width: ",
                b.Width.ToString("0.##", CultureInfo.InvariantCulture),
                "px",
                transition);
        }

        double pctWidth = 100.0 / ItemCount;
        double pctTranslate = ActiveIndex * 100.0;
        string insetStr = insetPx.ToString("0.##", CultureInfo.InvariantCulture);
        return string.Concat(
            "width: calc(",
            pctWidth.ToString("0.####", CultureInfo.InvariantCulture),
            "% - ",
            (insetPx * 2.0 / ItemCount).ToString("0.##", CultureInfo.InvariantCulture),
            "px); left: ",
            insetStr,
            "px; transform: translateX(",
            pctTranslate.ToString("0.####", CultureInfo.InvariantCulture),
            "%)",
            transition);
    }
}

/// <summary>Alias for <see cref="SelectionGlider"/> used by mobile selection indicators.</summary>
public sealed class MobileSelectionGlider : SelectionGlider
{
}
