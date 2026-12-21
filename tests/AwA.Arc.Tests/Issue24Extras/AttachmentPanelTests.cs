using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Issue24Extras;

[Collection("ArcTheme")]
public sealed class AttachmentPanelTests
{
    private static AttachmentItem[] SampleItems() =>
    [
        new("a1", "contract.pdf", 245_000, "application/pdf", Status: AttachmentStatus.Uploaded, Progress: 100, PreviewText: "Signed contract summary"),
        new("a2", "diagram.png", 88_000, "image/png", Status: AttachmentStatus.Uploading, Progress: 62),
        new("a3", "scan.jpg", 512_000, "image/jpeg", Status: AttachmentStatus.Failed, Progress: 30, ErrorMessage: "Network timeout"),
        new("a4", "budget.xlsx", 42_000, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", Status: AttachmentStatus.Uploaded, Progress: 100),
    ];

    [Fact]
    public void AttachmentPanel_ListAndThumbnailViewToggle_CategoryFilterAndGrouping()
    {
        using var host = new ArcTestHost(width: 720f, height: 680f);
        AttachmentViewMode? lastMode = null;

        host.Mount(new AttachmentPanel
        {
            DefaultItems = SampleItems(),
            GroupByCategory = true,
            ViewModeChanged = m => lastMode = m,
        });

        Assert.NotNull(host.FindBySlot("arc-attachment-list"));
        Assert.Equal(4, host.FindAllBySlot("arc-attachment-item").Count);
        Assert.True(host.FindAllBySlot("arc-attachment-group-header").Count >= 3);

        // Toggle to thumbnail grid view
        host.Click(host.FindBySlot("arc-attachment-view-thumbnail")!);
        Assert.Equal(AttachmentViewMode.Thumbnail, lastMode);
        Assert.NotNull(host.FindBySlot("arc-attachment-grid"));
        Assert.Equal("thumbnail", host.FindBySlot("arc-attachment-panel")!.GetAttribute("data-view"));

        // Filter to Images category (diagram.png + scan.jpg)
        var imagesChip = host.FindAllBySlot("arc-attachment-filter-chip")
            .Single(c => string.Equals(c.GetAttribute("data-category"), "Images", StringComparison.Ordinal));
        host.Click(imagesChip);
        Assert.Equal(2, host.FindAllBySlot("arc-attachment-item").Count);

        // Progress bar reflects uploading status & ARIA attributes
        var progress = host.FindBySlot("arc-attachment-progress")!;
        Assert.Equal("62", progress.GetAttribute("aria-valuenow"));
    }

    [Fact]
    public void AttachmentPanel_CancelRetryRenameDownloadPreviewAndDelete()
    {
        using var host = new ArcTestHost(width: 720f, height: 760f);
        AttachmentItem? canceled = null;
        AttachmentItem? retried = null;
        AttachmentItem? downloaded = null;
        AttachmentItem? deleted = null;
        AttachmentItem? previewed = null;
        (AttachmentItem Item, string NewName)? renamed = null;

        host.Mount(new AttachmentPanel
        {
            DefaultItems = SampleItems(),
            OnCancelUpload = i => canceled = i,
            OnRetryUpload = i => retried = i,
            OnDownload = i => downloaded = i,
            OnDelete = i => deleted = i,
            OnPreview = i => previewed = i,
            OnRename = (i, n) => renamed = (i, n),
        });

        // Cancel uploading item
        host.Click(host.FindBySlot("arc-attachment-cancel")!);
        Assert.Equal("a2", canceled?.Id);

        // Retry failed item
        var retryBtns = host.FindAllBySlot("arc-attachment-retry");
        host.Click(retryBtns[0]);
        Assert.NotNull(retried);

        // Inline preview opens and closes
        var previewBtns = host.FindAllBySlot("arc-attachment-preview-btn");
        host.Click(previewBtns[0]);
        Assert.Equal("a1", previewed?.Id);
        var previewPane = host.FindBySlot("arc-attachment-preview")!;
        Assert.Contains("Signed contract summary", previewPane.TextContent, StringComparison.Ordinal);
        host.Click(host.FindBySlot("arc-attachment-preview-close")!);
        Assert.Null(host.FindBySlot("arc-attachment-preview"));

        // Download callback
        host.Click(host.FindAllBySlot("arc-attachment-download")[0]);
        Assert.Equal("a1", downloaded?.Id);

        // Inline rename
        host.Click(host.FindAllBySlot("arc-attachment-rename")[0]);
        var renameInput = host.FindBySlot("arc-attachment-rename-input")!;
        host.Click(renameInput);
        host.KeyDown(renameInput, PhysicalKey.End, "End");
        for (int i = 0; i < 16; i++) host.KeyDown(renameInput, PhysicalKey.Backspace, "Backspace");
        host.TypeText("master.pdf");
        host.Click(host.FindBySlot("arc-attachment-rename-save")!);
        Assert.Equal("a1", renamed?.Item.Id);
        Assert.Equal("master.pdf", renamed?.NewName);

        // Delete item
        host.Click(host.FindAllBySlot("arc-attachment-delete")[0]);
        Assert.Equal("a1", deleted?.Id);
        Assert.Equal(3, host.FindAllBySlot("arc-attachment-item").Count);
    }

    [Fact]
    public void AttachmentPanel_EmptyErrorAndRetryStates_AndControlledItems()
    {
        using var host = new ArcTestHost(width: 640f, height: 480f);
        int retryErrorCount = 0;

        host.Mount(new AttachmentPanel
        {
            Items = Array.Empty<AttachmentItem>(),
            EmptyText = "Drop documents here",
            ErrorMessage = "Storage quota exceeded",
            OnRetryError = () => retryErrorCount++,
        });

        Assert.Contains("Drop documents here", host.FindBySlot("arc-attachment-empty")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("Storage quota exceeded", host.FindBySlot("arc-attachment-error")!.TextContent, StringComparison.Ordinal);
        host.Click(host.FindBySlot("arc-attachment-error-retry")!);
        Assert.Equal(1, retryErrorCount);
    }
}
