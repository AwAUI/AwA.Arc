using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Metadata describing a file selected or dropped into a <see cref="FileDropzone"/>.</summary>
public sealed record DroppedFileInfo(string Name, long SizeBytes, string? ContentType = null);

/// <summary>Dashed Arc file dropzone supporting drag-and-drop, browse action, and a removable selected file list.</summary>
public sealed partial class FileDropzone : Component
{
    private readonly ControllableState<IReadOnlyList<DroppedFileInfo>> _files = new();
    private readonly State<bool> _dragOver = new(false);

    /// <summary>Controlled list of selected files. Leave null for uncontrolled mode.</summary>
    public IReadOnlyList<DroppedFileInfo>? Files { get; set; }

    /// <summary>Callback invoked whenever files are added or removed.</summary>
    public Action<IReadOnlyList<DroppedFileInfo>>? FilesChanged { get; set; }

    /// <summary>Optional accepted extensions or MIME filter hint displayed in the subtitle (for example <c>".png, .jpg, .pdf"</c>).</summary>
    public string? Accept { get; set; }

    /// <summary>When true (default), allows dropping and accumulating multiple files.</summary>
    public bool Multiple { get; set; } = true;

    /// <summary>Primary dropzone heading.</summary>
    public string? Title { get; set; }

    /// <summary>Secondary hint line displayed beneath the title.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Callback invoked when the user clicks the drop area or browse button.</summary>
    public Action? OnBrowseClick { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        var currentFiles = _files.Sync(
            Files is not null,
            Files ?? Array.Empty<DroppedFileInfo>(),
            Array.Empty<DroppedFileInfo>(),
            FilesChanged);

        bool isDragOver = _dragOver.Value;
        string heading = string.IsNullOrWhiteSpace(Title)
            ? (Multiple ? "Drop files here or click to browse" : "Drop a file here or click to browse")
            : Title!;
        string hint = !string.IsNullOrWhiteSpace(Subtitle)
            ? Subtitle!
            : !string.IsNullOrWhiteSpace(Accept)
                ? "Accepted formats: " + Accept
                : Multiple
                    ? "Upload one or more files"
                    : "Upload a single file";

        var dropContent = new NodeList
        {
            new Div
            {
                Class = ArcParts.Cn(
                    "flex size-11 items-center justify-center rounded-pill border transition-colors",
                    isDragOver
                        ? "border-accent bg-accent text-accent-foreground"
                        : "border-border bg-surface text-secondary shadow-resting"),
                Children = [ArcParts.Glyph(ArcIcons.CloudUpload, "size-5 pointer-events-none")],
            },
            new UIText(heading) { Class = "mt-1 text-sm font-semibold text-foreground" },
            new UIText(hint) { Class = "text-xs text-muted" },
        };

        if (OnBrowseClick is not null)
        {
            var browseButton = new UIButton("Browse files")
            {
                Class = "mt-2 inline-flex h-8 items-center justify-center rounded-pill border border-border bg-surface px-3.5 text-xs font-medium text-foreground shadow-resting hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = e =>
                {
                    e.StopPropagation();
                    OnBrowseClick?.Invoke();
                },
            };
            browseButton.Attributes["type"] = "button";
            dropContent.Add(browseButton);
        }

        var dropArea = new Div
        {
            Role = Role.Region,
            AriaLabel = heading,
            Class = ArcParts.Cn(
                "flex w-full flex-col items-center justify-center gap-1 rounded-panel border-2 border-dashed px-6 py-8 text-center transition-colors cursor-pointer",
                isDragOver
                    ? "border-accent bg-accent-subtle"
                    : "border-border bg-surface-muted hover:border-border-strong"),
            OnClick = _ => OnBrowseClick?.Invoke(),
            OnDragEnter = HandleDragHover,
            OnDragOver = HandleDragHover,
            OnDragLeave = _ => _dragOver.Value = false,
            OnDrop = e => HandleDrop(e, currentFiles),
            Children = dropContent,
        };
        dropArea.Attributes["data-slot"] = "arc-file-dropzone-area";
        dropArea.Attributes["data-drag-over"] = isDragOver ? "true" : "false";

        var rootChildren = new NodeList { dropArea };

        if (currentFiles.Count > 0)
        {
            var listRows = new NodeList(currentFiles.Count);
            for (int i = 0; i < currentFiles.Count; i++)
            {
                var file = currentFiles[i];
                int capturedIndex = i;

                var metaText = string.IsNullOrWhiteSpace(file.ContentType)
                    ? ArcFormatting.Bytes(file.SizeBytes)
                    : ArcFormatting.Bytes(file.SizeBytes) + " · " + file.ContentType;

                var row = new Div
                {
                    Role = Role.ListItem,
                    Class = "flex items-center gap-3 rounded-control border border-border bg-surface px-3.5 py-2.5 shadow-resting",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex size-8 shrink-0 items-center justify-center rounded-control bg-surface-muted text-secondary",
                            Children = [ArcParts.Glyph(ArcIcons.File, "size-4 pointer-events-none")],
                        },
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                            Children =
                            [
                                new UIText(file.Name) { Class = "truncate text-sm font-medium text-foreground" },
                                new UIText(metaText) { Class = "text-xs text-muted tabular-nums" },
                            ],
                        },
                        ArcParts.IconButton(
                            ArcIcons.X,
                            "Remove " + file.Name,
                            _ => RemoveFileAt(currentFiles, capturedIndex),
                            "size-7 shrink-0"),
                    ],
                };
                row.Attributes["data-slot"] = "arc-file-dropzone-item";
                listRows.Add(row);
            }

            rootChildren.Add(new Div
            {
                Role = Role.List,
                AriaLabel = "Selected files",
                Class = "flex flex-col gap-2",
                Children = listRows,
            });
        }

        var root = new Div
        {
            Class = ArcParts.Cn("flex w-full flex-col gap-3", Class),
            Children = rootChildren,
        };
        root.Attributes["data-slot"] = "arc-file-dropzone";
        return root;
    }

    private void HandleDragHover(DragEvent e)
    {
        if (e.AllowedEffects == DragDropEffects.None)
        {
            return;
        }
        e.Effect = (e.AllowedEffects & DragDropEffects.Copy) != 0
            ? DragDropEffects.Copy
            : e.AllowedEffects;
        _dragOver.Value = true;
    }

    private void HandleDrop(DragEvent e, IReadOnlyList<DroppedFileInfo> existing)
    {
        _dragOver.Value = false;
        if (e.AllowedEffects != DragDropEffects.None)
        {
            e.Effect = (e.AllowedEffects & DragDropEffects.Copy) != 0
                ? DragDropEffects.Copy
                : e.AllowedEffects;
        }

        var dropped = e.Data.Files;
        if (dropped.Count == 0)
        {
            return;
        }

        var incoming = new List<DroppedFileInfo>(Multiple ? dropped.Count : 1);
        int limit = Multiple ? dropped.Count : 1;
        for (int i = 0; i < limit; i++)
        {
            var sf = dropped[i];
            long size = TryGetLocalFileSize(sf.Path);
            incoming.Add(new DroppedFileInfo(sf.Name, size, GuessContentType(sf.Name)));
        }

        if (Multiple && existing.Count > 0)
        {
            var merged = new List<DroppedFileInfo>(existing.Count + incoming.Count);
            merged.AddRange(existing);
            merged.AddRange(incoming);
            _files.Set(merged);
        }
        else
        {
            _files.Set(incoming);
        }
    }

    private void RemoveFileAt(IReadOnlyList<DroppedFileInfo> existing, int index)
    {
        if ((uint)index >= (uint)existing.Count)
        {
            return;
        }
        var next = new List<DroppedFileInfo>(existing.Count - 1);
        for (int i = 0; i < existing.Count; i++)
        {
            if (i != index)
            {
                next.Add(existing[i]);
            }
        }
        _files.Set(next);
    }

    private static long TryGetLocalFileSize(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return 0;
        }
        try
        {
            var info = new FileInfo(path);
            return info.Exists ? info.Length : 0;
        }
        catch (IOException)
        {
            return 0;
        }
        catch (UnauthorizedAccessException)
        {
            return 0;
        }
        catch (SecurityException)
        {
            return 0;
        }
        catch (ArgumentException)
        {
            return 0;
        }
    }

    private static string? GuessContentType(string fileName)
    {
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrEmpty(ext))
        {
            return null;
        }
        return ext.ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            ".pdf" => "application/pdf",
            ".json" => "application/json",
            ".txt" => "text/plain",
            ".md" => "text/markdown",
            ".csv" => "text/csv",
            ".zip" => "application/zip",
            _ => null,
        };
    }
}
