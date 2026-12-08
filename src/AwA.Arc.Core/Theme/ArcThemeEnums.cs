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
