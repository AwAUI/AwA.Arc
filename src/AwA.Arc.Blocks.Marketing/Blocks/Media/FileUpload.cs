using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Transfer status of an item in <see cref="FileUpload"/>.</summary>
public enum UploadItemStatus
{
    Queued,
    Uploading,
    Complete,
    Error,
}

/// <summary>A tracked file row in <see cref="FileUpload"/>.</summary>
public sealed record UploadFileItem(
    string Id,
    string Name,
    long SizeBytes,
    UploadItemStatus Status,
    double Progress,
    string? ErrorMessage = null);

/// <summary>
/// Complete file upload flow with <see cref="FileDropzone"/>, size/type constraints,
/// simulated queued/uploading/complete/error states, and retry &amp; remove actions.
/// </summary>
public sealed partial class FileUpload : Component
{
    private readonly State<List<UploadFileItem>> _items = new(() =>
    [
        new("f1", "arc-brand-guidelines.pdf", 4_280_000, UploadItemStatus.Complete, 100),
        new("f2", "hero-product-demo.mp4", 11_640_000, UploadItemStatus.Uploading, 64),
        new("f3", "quarterly-metrics.csv", 842_000, UploadItemStatus.Queued, 0),
        new("f4", "raw-archive-4k.zip", 29_400_000, UploadItemStatus.Error, 35, "Exceeds 25 MB limit"),
    ]);
    private readonly State<int> _seq = new(5);
    private readonly State<string> _announcement = new("");

    public string AcceptedTypes { get; set; } = ".pdf, .png, .jpg, .mp4, .csv";
    public long MaxFileSizeBytes { get; set; } = 25 * 1024 * 1024;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var items = _items.Value;
        int completed = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Status == UploadItemStatus.Complete) completed++;
        }

        var dropzone = new FileDropzone
        {
            Accept = AcceptedTypes,
            Multiple = true,
            Title = "Drop assets here or browse files",
            Subtitle = "Accepted: " + AcceptedTypes + " · Max " + (MaxFileSizeBytes / (1024 * 1024)).ToString(CultureInfo.InvariantCulture) + " MB per file",
            OnBrowseClick = AddSimulatedFile,
            FilesChanged = dropped =>
            {
                if (dropped is { Count: > 0 })
                {
                    AddDroppedFiles(dropped);
                }
            },
        };

        var rows = new NodeList();
        for (int i = 0; i < items.Count; i++)
        {
            var file = items[i];
            string capturedId = file.Id;

            BadgeVariant badgeVar = file.Status switch
            {
                UploadItemStatus.Complete => BadgeVariant.Success,
                UploadItemStatus.Uploading => BadgeVariant.Accent,
                UploadItemStatus.Error => BadgeVariant.Danger,
                _ => BadgeVariant.Secondary,
            };

            ProgressTone barTone = file.Status switch
            {
                UploadItemStatus.Complete => ProgressTone.Success,
                UploadItemStatus.Error => ProgressTone.Danger,
                _ => ProgressTone.Accent,
            };

            var actionButtons = new NodeList();
            if (file.Status is UploadItemStatus.Queued or UploadItemStatus.Uploading)
            {
                actionButtons.Add(new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => AdvanceItem(capturedId),
                    Children = [new UIText(file.Status == UploadItemStatus.Queued ? "Start" : "Complete")],
                });
            }
            if (file.Status == UploadItemStatus.Error)
            {
                actionButtons.Add(new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => RetryItem(capturedId),
                    Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Retry")],
                });
            }
            actionButtons.Add(new Button
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => RemoveItem(capturedId),
                Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5")],
            });

            var rowChildren = new NodeList
            {
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 min-w-0",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.FileText, "size-4 text-secondary shrink-0"),
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(file.Name)] },
                                        new Span
                                        {
                                            Class = "text-[11px] text-muted tabular-nums",
                                            Children = [new UIText(FormatBytes(file.SizeBytes) + (file.ErrorMessage is not null ? " · " + file.ErrorMessage : ""))],
                                        },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 shrink-0",
                            Children =
                            [
                                new Badge { Variant = badgeVar, Children = [new UIText(file.Status.ToString())] },
                                new Div { Class = "flex items-center gap-1", Children = actionButtons },
                            ],
                        },
                    ],
                },
                new Progress
                {
                    Value = file.Progress,
                    Max = 100,
                    Tone = barTone,
                    Size = ControlSize.Small,
                },
            };

            rows.Add(new Div
            {
                Class = "rounded-panel border border-border-subtle bg-surface-raised p-3.5 flex flex-col gap-2.5",
                Children = rowChildren,
            });
        }

        var headerActions = new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(completed.ToString(CultureInfo.InvariantCulture) + " / " + items.Count.ToString(CultureInfo.InvariantCulture) + " uploaded")] },
                new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => AddSimulatedFile(),
                    Children = [BlockParts.Glyph(ArcIcons.Upload, "size-3.5"), new UIText("Add sample")],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-file-upload",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("File upload", "Validated dropzone with transfer progress, retries, and constraints", headerActions, ArcIcons.CloudUpload),
                new Div
                {
                    Class = "p-5 flex flex-col gap-4",
                    Children =
                    [
                        dropzone,
                        items.Count > 0
                            ? new Div { Class = "flex flex-col gap-2.5", Children = rows }
                            : new Div
                            {
                                Class = "rounded-panel border border-dashed border-border p-6 text-center text-xs text-muted",
                                Children = [new UIText("Queue is empty. Drop files or click Add sample to simulate an upload.")],
                            },
                        new BlockAnnouncer { Message = _announcement.Value },
                    ],
                },
            ]);
    }

    private void AddSimulatedFile()
    {
        int n = _seq.Peek();
        _seq.Value = n + 1;
        var next = new List<UploadFileItem>(_items.Peek())
        {
            new("f" + n.ToString(CultureInfo.InvariantCulture), "release-asset-" + n.ToString(CultureInfo.InvariantCulture) + ".png", 1_920_000, UploadItemStatus.Uploading, 45),
        };
        _items.Value = next;
        _announcement.Value = "Added release-asset-" + n.ToString(CultureInfo.InvariantCulture) + ".png to upload queue.";
    }

    private void AddDroppedFiles(IReadOnlyList<DroppedFileInfo> dropped)
    {
        int n = _seq.Peek();
        var next = new List<UploadFileItem>(_items.Peek());
        for (int i = 0; i < dropped.Count; i++)
        {
            var d = dropped[i];
            bool tooBig = d.SizeBytes > MaxFileSizeBytes;
            next.Add(new UploadFileItem(
                "f" + (n++).ToString(CultureInfo.InvariantCulture),
                d.Name,
                d.SizeBytes,
                tooBig ? UploadItemStatus.Error : UploadItemStatus.Queued,
                0,
                tooBig ? "Exceeds max file size" : null));
        }
        _seq.Value = n;
        _items.Value = next;
        _announcement.Value = "Queued " + dropped.Count.ToString(CultureInfo.InvariantCulture) + " file(s).";
    }

    private void AdvanceItem(string id)
    {
        var cur = _items.Peek();
        var next = new List<UploadFileItem>(cur.Count);
        for (int i = 0; i < cur.Count; i++)
        {
            var f = cur[i];
            if (f.Id == id)
            {
                next.Add(f.Status == UploadItemStatus.Queued
                    ? f with { Status = UploadItemStatus.Uploading, Progress = 65 }
                    : f with { Status = UploadItemStatus.Complete, Progress = 100 });
            }
            else next.Add(f);
        }
        _items.Value = next;
    }

    private void RetryItem(string id)
    {
        var cur = _items.Peek();
        var next = new List<UploadFileItem>(cur.Count);
        for (int i = 0; i < cur.Count; i++)
        {
            var f = cur[i];
            if (f.Id == id)
            {
                next.Add(f with { Status = UploadItemStatus.Complete, Progress = 100, SizeBytes = Math.Min(f.SizeBytes, 14_200_000), ErrorMessage = null });
                _announcement.Value = "Retried and uploaded " + f.Name;
            }
            else next.Add(f);
        }
        _items.Value = next;
    }

    private void RemoveItem(string id)
    {
        var cur = _items.Peek();
        var next = new List<UploadFileItem>(cur.Count);
        for (int i = 0; i < cur.Count; i++)
        {
            if (cur[i].Id != id) next.Add(cur[i]);
        }
        _items.Value = next;
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1024 * 1024) return (bytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
        if (bytes >= 1024) return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
        return bytes.ToString(CultureInfo.InvariantCulture) + " B";
    }
}
