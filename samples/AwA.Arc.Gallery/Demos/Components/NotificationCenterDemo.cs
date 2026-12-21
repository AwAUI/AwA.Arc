using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class NotificationCenterDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("activity-notification-center", BuildSpec);

    private static readonly NotificationItem[] s_items =
    [
        new("n1", "Build #412 passed", "All unit and AOT checks green.", "ci", "2m ago", IsRead: false, Severity: NotificationSeverity.Success),
        new("n2", "PR review requested", "@alex requested your review on #128.", "review", "10m ago", IsRead: false, Severity: NotificationSeverity.Info, Actor: "Alex"),
        new("n3", "Disk usage warning", "Build cache reached 85% capacity.", "system", "1h ago", IsRead: false, Severity: NotificationSeverity.Warning),
        new("n4", "Release tagged", "v0.3.0-preview.5 published.", "ci", "3h ago", IsRead: true, Severity: NotificationSeverity.Success),
        new("n5", "Security audit", "No advisories found.", "system", "1d ago", IsRead: true, Severity: NotificationSeverity.Info),
    ];

    private static readonly NotificationCategory[] s_categories =
    [
        new("ci", "CI"),
        new("review", "Reviews"),
        new("system", "System"),
    ];

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Inline inbox panel",
                "Filter persistent notifications by category, batch-select rows to mark read, paginate via Load more, and clear read items.",
                toasts => new NotificationCenter
                {
                    Class = "w-full max-w-xl",
                    Items = s_items,
                    Categories = s_categories,
                    PageSize = 3,
                    OnItemClick = item => toasts.Show(new ToastOptions { Title = item.Title, Description = item.Body }),
                },
                """
                new NotificationCenter
                {
                    Items = notifications,
                    Categories = [new("ci", "CI"), new("review", "Reviews"), new("system", "System")],
                    PageSize = 3,
                    OnItemClick = item => Open(item),
                    OnMarkAllRead = () => MarkAll(),
                };
                """,
                IsHero: true),
            new(
                "Bell popover trigger",
                "Collapse the notification center behind a compact bell button with an unread counter badge.",
                _ => new NotificationCenter
                {
                    Mode = NotificationCenterMode.Popover,
                    DefaultOpen = false,
                    Items = s_items,
                    Categories = s_categories,
                    MaxBadgeCount = 9,
                },
                """
                new NotificationCenter
                {
                    Mode = NotificationCenterMode.Popover,
                    DefaultOpen = false,
                    Items = notifications,
                    MaxBadgeCount = 9,
                };
                """),
        ],
        [
            new("Items", "IReadOnlyList<NotificationItem>", "[]", "Notification records displayed newest first."),
            new("Categories", "IReadOnlyList<NotificationCategory>?", "Auto", "Optional category filter tabs."),
            new("Mode", "NotificationCenterMode", "Panel", "Inline Panel or bell Popover shell."),
            new("PageSize", "int", "0", "Items shown per page before Load more (0 shows all)."),
            new("ReadIds / ReadIdsChanged", "IReadOnlyCollection<string>?", "null", "Optional controlled read-ID set."),
            new("OnMarkAllRead / OnClearRead", "Action?", "null", "Bulk inbox management callbacks."),
        ]);
}
