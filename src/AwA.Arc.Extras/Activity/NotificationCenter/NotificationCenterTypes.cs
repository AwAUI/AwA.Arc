using AwAUI.Svg;

namespace AwA.Arc;

/// <summary>Semantic severity tint for a <see cref="NotificationItem"/>.</summary>
public enum NotificationSeverity
{
    Info,
    Success,
    Warning,
    Danger,
}

/// <summary>Display shell mode for <see cref="NotificationCenter"/>.</summary>
public enum NotificationCenterMode
{
    /// <summary>Renders the inbox panel inline.</summary>
    Panel,

    /// <summary>Renders a bell trigger button with unread badge that opens the inbox in a floating <see cref="Popover"/>.</summary>
    Popover,
}

/// <summary>Customizable category tab definition for <see cref="NotificationCenter"/>.</summary>
public sealed record NotificationCategory(string Id, string Label);

/// <summary>Immutable notification record rendered by <see cref="NotificationCenter"/> (distinct from transient Toasts).</summary>
public sealed record NotificationItem(
    string Id,
    string Title,
    string? Body = null,
    string Category = "general",
    string? Timestamp = null,
    bool IsRead = false,
    NotificationSeverity Severity = NotificationSeverity.Info,
    string? TargetUrl = null,
    string? ActionLabel = null,
    SvgDocument? Icon = null,
    string? Actor = null);
