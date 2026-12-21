using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwAUI;

namespace AwA.Arc.Tests.Issue24Extras;

[Collection("ArcTheme")]
public sealed class NotificationCenterTests
{
    private static NotificationItem[] SampleNotifications() =>
    [
        new("n1", "Build #412 passed", "All checks green.", "ci", "2m ago", IsRead: false, Severity: NotificationSeverity.Success),
        new("n2", "PR review requested", "@alex requested your review.", "review", "10m ago", IsRead: false, Severity: NotificationSeverity.Info, Actor: "Alex"),
        new("n3", "Disk usage warning", "Cache reached 85%.", "system", "1h ago", IsRead: false, Severity: NotificationSeverity.Warning),
        new("n4", "Release tagged", "v0.4.0 published.", "ci", "3h ago", IsRead: true, Severity: NotificationSeverity.Success),
        new("n5", "Security audit", "No issues found.", "system", "1d ago", IsRead: true, Severity: NotificationSeverity.Info),
    ];

    [Fact]
    public void NotificationCenter_CategoriesUnreadBadgePaginationAndActions()
    {
        using var host = new ArcTestHost(width: 560f, height: 720f);
        var readIds = new HashSet<string>(["n4", "n5"], StringComparer.Ordinal);
        string? markedSingle = null;
        IReadOnlyList<string>? markedBatch = null;
        bool markedAll = false;
        bool cleared = false;
        NotificationItem? navigated = null;

        host.Mount(new NotificationCenter
        {
            Items = SampleNotifications(),
            Categories =
            [
                new("ci", "CI"),
                new("review", "Reviews"),
                new("system", "System"),
            ],
            PageSize = 3,
            ReadIds = readIds,
            ReadIdsChanged = next =>
            {
                readIds = new HashSet<string>(next, StringComparer.Ordinal);
            },
            OnMarkRead = id => markedSingle = id,
            OnMarkBatchRead = ids => markedBatch = ids,
            OnMarkAllRead = () => markedAll = true,
            OnClearRead = () => cleared = true,
            OnItemClick = item => navigated = item,
        });

        // Initial badge shows 3 unread; pagination slices to 3 visible items
        Assert.Equal("3", host.FindBySlot("arc-notification-badge")!.TextContent);
        Assert.Equal(3, host.FindAllBySlot("arc-notification-item").Count);
        Assert.NotNull(host.FindBySlot("arc-notification-load-more"));

        // Load more reveals all 5 items
        host.Click(host.FindBySlot("arc-notification-load-more")!);
        Assert.Equal(5, host.FindAllBySlot("arc-notification-item").Count);

        // Category tab filters to "ci" (n1 + n4)
        var ciTab = host.FindAllBySlot("arc-notification-category-tab")
            .Single(t => string.Equals(t.GetAttribute("data-category"), "ci", StringComparison.Ordinal));
        host.Click(ciTab);
        Assert.Equal(2, host.FindAllBySlot("arc-notification-item").Count);

        // Back to All tab
        var allTab = host.FindAllBySlot("arc-notification-category-tab")
            .Single(t => string.Equals(t.GetAttribute("data-category"), "all", StringComparison.Ordinal));
        host.Click(allTab);

        // Select two unread rows and batch mark read (re-query after batch bar mounts above the list)
        host.Click(host.FindAllBySlot("arc-notification-select")[0]);
        host.Click(host.FindAllBySlot("arc-notification-select")[1]);
        Assert.NotNull(host.FindBySlot("arc-notification-batch-bar"));
        host.Click(host.FindBySlot("arc-notification-batch-mark-read")!);
        Assert.NotNull(markedBatch);
        Assert.Equal(2, markedBatch!.Count);

        // Clicking an item fires navigation + mark read
        host.Click(host.FindAllBySlot("arc-notification-item")[2]);
        Assert.Equal("n3", navigated?.Id);
        Assert.Equal("n3", markedSingle);

        // Mark all read & clear read callbacks
        host.Click(host.FindBySlot("arc-notification-mark-all")!);
        Assert.True(markedAll);
        host.Click(host.FindBySlot("arc-notification-clear-read")!);
        Assert.True(cleared);
    }

    [Fact]
    public void NotificationCenter_BellPopoverShell_LoadingErrorAndEmptyStates()
    {
        using var host = new ArcTestHost(width: 640f, height: 640f);
        bool retried = false;

        host.Mount(new NotificationCenter
        {
            Mode = NotificationCenterMode.Popover,
            DefaultOpen = false,
            Items = SampleNotifications(),
            MaxBadgeCount = 2,
        });

        var trigger = host.FindBySlot("arc-notification-trigger")!;
        Assert.Equal("2+", host.FindBySlot("arc-notification-badge")!.TextContent);
        host.Click(trigger);
        Assert.NotNull(host.FindBySlot("arc-notification-list"));

        // Loading state
        using var loadingHost = new ArcTestHost(width: 480f, height: 400f);
        loadingHost.Mount(new NotificationCenter { IsLoading = true });
        Assert.NotNull(loadingHost.FindBySlot("arc-notification-loading"));

        // Error state + retry
        using var errorHost = new ArcTestHost(width: 480f, height: 400f);
        errorHost.Mount(new NotificationCenter { ErrorMessage = "Feed unavailable", OnRetry = () => retried = true });
        Assert.Contains("Feed unavailable", errorHost.FindBySlot("arc-notification-error")!.TextContent, StringComparison.Ordinal);
        errorHost.Click(errorHost.FindBySlot("arc-notification-retry")!);
        Assert.True(retried);

        // Empty state
        using var emptyHost = new ArcTestHost(width: 480f, height: 400f);
        emptyHost.Mount(new NotificationCenter { EmptyText = "All clear" });
        Assert.Contains("All clear", emptyHost.FindBySlot("arc-notification-empty")!.TextContent, StringComparison.Ordinal);
    }
}
