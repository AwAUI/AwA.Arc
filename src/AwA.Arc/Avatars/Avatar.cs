using System;
using System.Collections.Generic;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIImage = AwAUI.UI.Image;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Presence status indicator rendered on an <see cref="Avatar"/>.</summary>
public enum PresenceStatus
{
    None,
    Online,
    Away,
    Busy,
    Offline,
}

/// <summary>Circular Arc avatar with deterministic OKLCH tint, image support, initials fallback, and presence dot.</summary>
public sealed partial class Avatar : Component
{
    private static readonly Cva<ControlSize> s_size = new(
        "relative inline-flex shrink-0 items-center justify-center rounded-pill font-semibold select-none",
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "size-8 text-xs",
            [ControlSize.Medium] = "size-10 text-sm",
            [ControlSize.Large] = "size-12 text-base",
        });

    private static readonly Cva<ControlSize> s_dotSize = new(
        "absolute bottom-0 right-0 rounded-pill ring-2 ring-surface",
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "size-2.5",
            [ControlSize.Medium] = "size-3",
            [ControlSize.Large] = "size-3.5",
        });

    private static readonly Cva<PresenceStatus> s_dotTone = new(
        null,
        new Dictionary<PresenceStatus, string>
        {
            [PresenceStatus.None] = "",
            [PresenceStatus.Online] = "bg-success",
            [PresenceStatus.Away] = "bg-warning",
            [PresenceStatus.Busy] = "bg-danger",
            [PresenceStatus.Offline] = "bg-muted",
        });

    /// <summary>Full display name used for accessible alt text, deterministic color hue, and initials fallback.</summary>
    public string? Name { get; set; }

    /// <summary>Explicit initials overriding automatic derivation from <see cref="Name"/>.</summary>
    public string? Initials { get; set; }

    /// <summary>Optional image URI, resource name, or file path.</summary>
    public string? Src { get; set; }

    /// <summary>Avatar diameter preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Optional presence dot rendered at the bottom-right edge.</summary>
    public PresenceStatus Status { get; set; } = PresenceStatus.None;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool hasImage = !string.IsNullOrWhiteSpace(Src);
        AwAUI.Color bg = default;
        AwAUI.Color fg = default;
        if (!hasImage)
        {
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            string seed = !string.IsNullOrWhiteSpace(Name)
                ? Name!
                : !string.IsNullOrWhiteSpace(Initials)
                    ? Initials!
                    : "Arc";

            double hue = ComputeDeterministicHue(seed);
            bg = isDark ? Oklch.ToColor(0.30, 0.075, hue) : Oklch.ToColor(0.92, 0.055, hue);
            fg = isDark ? Oklch.ToColor(0.88, 0.08, hue) : Oklch.ToColor(0.35, 0.12, hue);
        }

        var children = new NodeList(Status != PresenceStatus.None ? 2 : 1);
        if (hasImage)
        {
            children.Add(new UIImage
            {
                Source = Src,
                Alt = Name ?? Initials ?? "Avatar",
                Class = "size-full rounded-pill object-cover",
            });
        }
        else
        {
            children.Add(new UIText(ResolveInitials(Initials, Name)) { Class = "leading-none tracking-tight" });
        }

        if (Status != PresenceStatus.None)
        {
            var dot = new Div
            {
                Class = ArcParts.Cn(s_dotSize.Of(Size), s_dotTone.Of(Status)),
            };
            dot.Attributes["data-slot"] = "arc-avatar-status";
            dot.Attributes["data-status"] = Status.ToString().ToLowerInvariant();
            dot.Attributes["aria-hidden"] = "true";
            children.Add(dot);
        }

        var root = new Div
        {
            Role = Role.Image,
            AriaLabel = Name ?? Initials ?? "Avatar",
            Style = hasImage
                ? (string?)null
                : "background-color: " + Oklch.ToCssHex(bg) + "; color: " + Oklch.ToCssHex(fg) + ";",
            Children = children,
        };
        return ArcParts.Style(root, "arc-avatar", s_size.Of(Size), Class, Rest);
    }

    private static double ComputeDeterministicHue(string input)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < input.Length; i++)
        {
            hash ^= char.ToLowerInvariant(input[i]);
            hash *= 16777619u;
        }
        return hash % 360u;
    }

    private static string ResolveInitials(string? explicitInitials, string? name)
    {
        if (!string.IsNullOrWhiteSpace(explicitInitials))
        {
            var trimmed = explicitInitials.Trim();
            return (trimmed.Length <= 2 ? trimmed : trimmed.Substring(0, 2)).ToUpperInvariant();
        }
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return "?";
        }
        if (parts.Length == 1)
        {
            var word = parts[0];
            return (word.Length >= 2 ? word.Substring(0, 2) : word).ToUpperInvariant();
        }
        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }
}
