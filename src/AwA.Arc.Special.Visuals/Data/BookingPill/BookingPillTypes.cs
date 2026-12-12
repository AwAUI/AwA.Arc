using System;

namespace AwA.Arc.Special;

/// <summary>Which segment picker is open in a <see cref="BookingPill"/>.</summary>
public enum BookingPillPart
{
    /// <summary>No segment is open.</summary>
    None,

    /// <summary>Where: the place.</summary>
    Place,

    /// <summary>When: the check-in and check-out dates.</summary>
    Dates,

    /// <summary>Who: the guests.</summary>
    Guests,
}

/// <summary>One destination entry offered inside <see cref="BookingPill"/>.</summary>
public sealed record BookingPlace(string Name, string? Detail = null);

/// <summary>Submitted search criteria emitted by <see cref="BookingPill"/>.</summary>
public sealed record BookingPillQuery(
    string? Place,
    DateOnly? CheckIn,
    DateOnly? CheckOut,
    int Adults,
    int Children,
    int Infants);

/// <summary>
/// Official geometry tokens for <see cref="BookingPill"/> matching <c>TKCode.Arc.BookingPillToken</c> 1:1.
/// </summary>
public static class BookingPillMetrics
{
    /// <summary>Total height of the pill bar in logical pixels (default 64).</summary>
    public const double PillHeight = 64.0;

    /// <summary>Padding inside the pill around the segments and search button (default 6).</summary>
    public const double PillPadding = 6.0;

    /// <summary>Left padding inside each segment button (default 22).</summary>
    public const double SegmentPaddingLeft = 22.0;

    /// <summary>Top/bottom padding inside each segment button (default 8).</summary>
    public const double SegmentPaddingVertical = 8.0;

    /// <summary>Right padding inside each segment button (default 16).</summary>
    public const double SegmentPaddingRight = 16.0;

    /// <summary>How much wider the open segment grows as a share of an even split (default 0.3 = 30%).</summary>
    public const double DefaultOpenGrow = 0.3;

    /// <summary>Height of the thin vertical dividers between segments (default 28).</summary>
    public const double DividerHeight = 28.0;

    /// <summary>Diameter of the round search button at rest (default 48).</summary>
    public const double SearchSize = 48.0;

    /// <summary>Vertical gap between the pill shell and the floating picker panel (default 10).</summary>
    public const double PopupGap = 10.0;

    /// <summary>Padding inside each picker panel (default 16).</summary>
    public const double PanelPadding = 16.0;

    /// <summary>Default width of a picker panel (default 340).</summary>
    public const double DefaultPanelWidth = 340.0;

    /// <summary>Default cell height of one day in the calendar grid (default 40).</summary>
    public const double DefaultDayCellSize = 40.0;

    /// <summary>Size of the search magnifier glyph (default 18).</summary>
    public const double GlyphSize = 18.0;

    /// <summary>Outset distance of the keyboard focus ring around segments and search button (default 3).</summary>
    public const double FocusRingOutset = 3.0;

    /// <summary>Resting inner content height of the pill row (64 - 2*6 - 2*1 border = 50).</summary>
    public const double InnerRowHeight = PillHeight - PillPadding * 2.0 - 2.0;

    /// <summary>Width of the rolling guest count box inside each guest stepper row (default 36).</summary>
    public const double GuestCountBoxWidth = 36.0;

    /// <summary>Height of the rolling guest count box (default 24).</summary>
    public const double GuestCountBoxHeight = 24.0;
}
