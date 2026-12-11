using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Who a <see cref="SocialProofEvent"/> is about, which decides how its mark is drawn.</summary>
public enum SocialProofActor
{
    /// <summary>A person: a round avatar with their portrait/mark, or their initials.</summary>
    Person,

    /// <summary>A company: a rounded square with its logo mark, or the first letter of its name.</summary>
    Company,
}

/// <summary>Where a <see cref="SocialProofToast"/> sits.</summary>
public enum SocialProofToastPosition
{
    /// <summary>In the layout, filling its container's width (docs and previews). New toasts arrive at the bottom.</summary>
    Inline,

    /// <summary>Pinned to the viewport's bottom left corner, 24px from the edges.</summary>
    BottomLeft,

    /// <summary>Pinned to the viewport's bottom right corner, 24px from the edges.</summary>
    BottomRight,

    /// <summary>Pinned to the viewport's top left corner, 24px from the edges; the stack grows downward.</summary>
    TopLeft,

    /// <summary>Pinned to the viewport's top right corner, 24px from the edges; the stack grows downward.</summary>
    TopRight,
}

/// <summary>
/// One entry in a <see cref="SocialProofToast"/> feed: a person or a company, what they did, and when.
/// 100% backward compatible with existing AwA.Arc positional record constructors and 1:1 with official
/// <c>TKCode.Arc.SocialProofEvent</c>.
/// </summary>
public sealed record SocialProofEvent(
    string Id,
    string Name,
    string Action,
    string? Meta = null,
    string? TimeText = null,
    SocialProofActor Actor = SocialProofActor.Person,
    bool IsVerified = true,
    string? VerifiedLabel = null,
    DateTimeOffset? Time = null,
    SvgDocument? Logo = null,
    Color? AvatarTint = null)
{
    /// <summary>Whether the verified check badge shows.</summary>
    public bool ShowsVerified => IsVerified || !string.IsNullOrEmpty(VerifiedLabel);

    /// <summary>The sentence the toast reads: the name and the action.</summary>
    public string Sentence => string.IsNullOrEmpty(Action) ? Name : Name + " " + Action;
}
