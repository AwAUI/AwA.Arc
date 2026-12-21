namespace AwA.Arc;

/// <summary>Control sizing and spacing density.</summary>
public enum ArcDensity
{
    /// <summary>Arc's default spacious proportions (control heights 36 / 44 / 50 px).</summary>
    Comfortable,

    /// <summary>Tighter desktop density (control heights 28 / 34 / 40 px).</summary>
    Compact
}

/// <summary>Light or dark appearance preference.</summary>
public enum ArcAppearance
{
    Light,
    Dark
}

/// <summary>Global animation level for Arc components.</summary>
public enum ArcMotionLevel
{
    /// <summary>Full spring physics and transitions.</summary>
    Full,

    /// <summary>Reduced motion: quick fades, no scale/stretch springs.</summary>
    Reduced,

    /// <summary>All motion disabled; state changes snap immediately.</summary>
    Off
}

/// <summary>Contrast mode for Arc semantic color and border tokens.</summary>
public enum ArcContrastMode
{
    /// <summary>Standard Arc contrast palette.</summary>
    Standard,

    /// <summary>High-contrast palette targeting WCAG AAA foreground/border separation.</summary>
    High
}

/// <summary>Explicit or inherited inline text direction for Arc surfaces.</summary>
public enum ArcTextDirection
{
    /// <summary>Inherit direction from the host environment or culture (omits explicit <c>dir</c> override).</summary>
    Auto,

    /// <summary>Force left-to-right layout (<c>dir="ltr"</c>).</summary>
    Ltr,

    /// <summary>Force right-to-left layout (<c>dir="rtl"</c>).</summary>
    Rtl
}
