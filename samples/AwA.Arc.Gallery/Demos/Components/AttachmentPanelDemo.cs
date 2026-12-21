using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class AttachmentPanelDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("attachment-panel", BuildSpec);

    private static readonly AttachmentItem[] s_items =
    [
        new("a1", "contract.pdf", 245_000, "application/pdf", Status: AttachmentStatus.Uploaded, Progress: 100, PreviewText: "Signed master services agreement."),
        new("a2", "diagram.png", 88_000, "image/png", Status: AttachmentStatus.Uploading, Progress: 62),
        new("a3", "scan.jpg", 512_000, "image/jpeg", Status: AttachmentStatus.Failed, Progress: 30, ErrorMessage: "Network timeout"),
        new("a4", "budget.xlsx", 42_000, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", Status: AttachmentStatus.Uploaded, Progress: 100),
    ];

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Grouped attachment manager",
                "Toggle list vs thumbnail views, filter by category, preview documents inline, rename, cancel, retry, and delete.",
                toasts => new AttachmentPanel
                {
                    Class = "w-full max-w-2xl",
                    DefaultItems = s_items,
                    GroupByCategory = true,
                    OnCancelUpload = i => toasts.Show(new ToastOptions { Title = "Canceled", Description = i.Name }),
                    OnRetryUpload = i => toasts.Show(new ToastOptions { Title = "Retrying", Description = i.Name }),
                    OnDownload = i => toasts.Show(new ToastOptions { Title = "Download", Description = i.Name }),
                },
                """
                new AttachmentPanel
                {
                    DefaultItems = items,
                    GroupByCategory = true,
                    ShowCategoryFilter = true,
                    ShowViewToggle = true,
                    OnCancelUpload = item => Cancel(item),
                    OnRetryUpload = item => Retry(item),
                    OnRename = (item, nextName) => Rename(item, nextName),
                };
                """,
                IsHero: true),
        ],
        [
            new("Items / DefaultItems", "IReadOnlyList<AttachmentItem>?", "null", "Controlled or initial list of attachment entries."),
            new("ViewMode / DefaultViewMode", "AttachmentViewMode", "List", "List or Thumbnail grid layout."),
            new("GroupByCategory", "bool", "false", "Groups visible items beneath category headings."),
            new("ShowCategoryFilter", "bool", "true", "Displays category filter chips."),
            new("ShowDropzone", "bool", "true", "Shows the upload dropzone target."),
            new("OnCancelUpload / OnRetryUpload", "Action<AttachmentItem>?", "null", "Callbacks for active and failed uploads."),
        ]);
}
