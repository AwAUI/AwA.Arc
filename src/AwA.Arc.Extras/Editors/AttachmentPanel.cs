using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Reusable multi-file attachment manager extending <see cref="FileDropzone"/> conventions with per-file upload progress,
/// cancel/retry hooks, list vs thumbnail view toggle, category grouping/filtering, inline rename, download, delete,
/// inline or callback preview, and empty/error states. 100% NativeAOT-safe.
/// </summary>
public sealed partial class AttachmentPanel : Component
{
    private readonly ControllableState<IReadOnlyList<AttachmentItem>> _items = new();
    private readonly ControllableState<AttachmentViewMode> _viewMode = new();
    private readonly ControllableState<string> _categoryFilter = new();

    private readonly State<bool> _dragOver = new(false);
    private readonly State<string?> _editingId = new((string?)null);
    private readonly State<string> _editingDraft = new("");
    private readonly State<string?> _previewId = new((string?)null);

    // ---- Public Props ----

    /// <summary>Controlled attachment list. Leave null for uncontrolled mode.</summary>
    public IReadOnlyList<AttachmentItem>? Items { get; set; }

    /// <summary>Initial attachment list used in uncontrolled mode.</summary>
    public IReadOnlyList<AttachmentItem>? DefaultItems { get; set; }

    /// <summary>Callback invoked whenever the attachment list changes (add, rename, delete, cancel, retry).</summary>
    public Action<IReadOnlyList<AttachmentItem>>? ItemsChanged { get; set; }

    /// <summary>Controlled view layout mode (List or Thumbnail).</summary>
    public AttachmentViewMode? ViewMode { get; set; }

    /// <summary>Initial uncontrolled view mode (default <see cref="AttachmentViewMode.List"/>).</summary>
    public AttachmentViewMode DefaultViewMode { get; set; } = AttachmentViewMode.List;

    /// <summary>Callback invoked when the user switches between List and Thumbnail view.</summary>
    public Action<AttachmentViewMode>? ViewModeChanged { get; set; }

    /// <summary>Optional explicit category order for filter chips. Auto-derived from items when omitted.</summary>
    public IReadOnlyList<string>? Categories { get; set; }

    /// <summary>Controlled active category filter (<c>"All"</c> or empty shows every category).</summary>
    public string? CategoryFilter { get; set; }

    /// <summary>Initial uncontrolled category filter.</summary>
    public string DefaultCategoryFilter { get; set; } = "All";

    /// <summary>Callback invoked when the active category filter changes.</summary>
    public Action<string>? CategoryFilterChanged { get; set; }

    /// <summary>When true, groups visible attachments under category headings.</summary>
    public bool GroupByCategory { get; set; }

    /// <summary>Shows the category filter chip bar when categories exist (default true).</summary>
    public bool ShowCategoryFilter { get; set; } = true;

    /// <summary>Shows the List / Thumbnail view toggle in the header (default true).</summary>
    public bool ShowViewToggle { get; set; } = true;

    /// <summary>Shows the drag-and-drop upload zone (default true).</summary>
    public bool ShowDropzone { get; set; } = true;

    /// <summary>Allows selecting or dropping multiple files (default true).</summary>
    public bool Multiple { get; set; } = true;

    /// <summary>Accepted format hint displayed inside the dropzone (e.g. <c>".pdf, .png, .xlsx"</c>).</summary>
    public string? Accept { get; set; }

    /// <summary>Panel heading text (default <c>"Attachments"</c>).</summary>
    public string Title { get; set; } = "Attachments";

    /// <summary>Empty state message displayed when no attachments match.</summary>
    public string EmptyText { get; set; } = "No attachments yet.";

    /// <summary>Optional panel-level error message displayed as an error state banner.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Optional callback invoked when clicking Retry on the panel-level error state.</summary>
    public Action? OnRetryError { get; set; }

    /// <summary>When true, disables adding, renaming, canceling, retrying, and deleting items.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>When true (default), allows expanding inline preview for items with preview data when clicked.</summary>
    public bool EnableInlinePreview { get; set; } = true;

    /// <summary>Invoked when the user clicks the browse button or dropzone area.</summary>
    public Action? OnBrowseClick { get; set; }

    /// <summary>Invoked when new files are dropped onto the panel.</summary>
    public Action<IReadOnlyList<AttachmentItem>>? OnFilesAdded { get; set; }

    /// <summary>Invoked when the user cancels an in-flight upload.</summary>
    public Action<AttachmentItem>? OnCancelUpload { get; set; }

    /// <summary>Invoked when the user retries a failed or canceled upload.</summary>
    public Action<AttachmentItem>? OnRetryUpload { get; set; }

    /// <summary>Invoked when the user confirms renaming an attachment.</summary>
    public Action<AttachmentItem, string>? OnRename { get; set; }

    /// <summary>Invoked when the user clicks Download for an attachment.</summary>
    public Action<AttachmentItem>? OnDownload { get; set; }

    /// <summary>Invoked when the user deletes an attachment.</summary>
    public Action<AttachmentItem>? OnDelete { get; set; }

    /// <summary>Invoked when the user requests preview of an attachment.</summary>
    public Action<AttachmentItem>? OnPreview { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Build ----

    protected override Node Build()
    {
        var allItems = _items.Sync(
            Items is not null,
            Items ?? Array.Empty<AttachmentItem>(),
            DefaultItems ?? Array.Empty<AttachmentItem>(),
            ItemsChanged);
        var viewMode = _viewMode.Sync(ViewMode, DefaultViewMode, ViewModeChanged);
        string activeFilter = _categoryFilter.Sync(CategoryFilter, DefaultCategoryFilter ?? "All", CategoryFilterChanged);
        if (string.IsNullOrWhiteSpace(activeFilter)) activeFilter = "All";

        bool isDragOver = _dragOver.Value;
        string? editingId = _editingId.Value;
        string editingDraft = _editingDraft.Value;
        string? previewId = _previewId.Value;

        var categories = AttachmentPanelHelpers.CollectCategories(allItems, Categories);
        var filtered = new List<AttachmentItem>(allItems.Count);
        for (int i = 0; i < allItems.Count; i++)
        {
            if (AttachmentPanelHelpers.PassesCategoryFilter(allItems[i], activeFilter))
            {
                filtered.Add(allItems[i]);
            }
        }

        var rootChildren = new NodeList(6);

        // ---- Header ----
        var headerActions = new NodeList(2);
        if (ShowViewToggle)
        {
            var listBtn = BuildViewToggleButton(AttachmentViewMode.List, viewMode == AttachmentViewMode.List, "List view", ArcIcons.List, "arc-attachment-view-list");
            var thumbBtn = BuildViewToggleButton(AttachmentViewMode.Thumbnail, viewMode == AttachmentViewMode.Thumbnail, "Thumbnail view", ArcIcons.LayoutGrid, "arc-attachment-view-thumbnail");
            var toggleGroup = new Div
            {
                Role = Role.Group,
                AriaLabel = "View mode",
                Class = "inline-flex items-center gap-0.5 rounded-control border border-border bg-surface-muted p-0.5",
                Children = [listBtn, thumbBtn],
            };
            headerActions.Add(toggleGroup);
        }

        if (!ReadOnly && OnBrowseClick is not null)
        {
            var uploadBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => OnBrowseClick?.Invoke(),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Upload, "size-3.5 pointer-events-none"),
                    new UIText("Add"),
                ],
            };
            uploadBtn.Attributes["type"] = "button";
            uploadBtn.Attributes["data-slot"] = "arc-attachment-add";
            headerActions.Add(uploadBtn);
        }

        var countBadge = new UIText(allItems.Count.ToString(CultureInfo.InvariantCulture))
        {
            Class = "inline-flex min-w-[1.25rem] items-center justify-center rounded-pill bg-surface-muted px-1.5 py-0.5 text-[11px] font-medium tabular-nums text-secondary",
        };
        countBadge.Attributes["data-slot"] = "arc-attachment-count";

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0",
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.Paperclip, "size-4 shrink-0 text-secondary pointer-events-none"),
                        new UIText(Title) { Class = "truncate text-sm font-semibold text-foreground" },
                        countBadge,
                    ],
                },
                new Div { Class = "flex items-center gap-2", Children = headerActions },
            ],
        };
        rootChildren.Add(header);

        // ---- Dropzone ----
        if (ShowDropzone && !ReadOnly)
        {
            rootChildren.Add(BuildDropzone(allItems, isDragOver));
        }

        // ---- Panel-level Error Banner ----
        if (!string.IsNullOrWhiteSpace(ErrorMessage))
        {
            rootChildren.Add(BuildErrorBanner(ErrorMessage!));
        }

        // ---- Category Filter Chips ----
        if (ShowCategoryFilter && categories.Count > 1)
        {
            var chips = new NodeList(categories.Count + 1)
            {
                BuildCategoryChip("All", activeFilter, allItems.Count),
            };
            for (int i = 0; i < categories.Count; i++)
            {
                string cat = categories[i];
                int catCount = 0;
                for (int j = 0; j < allItems.Count; j++)
                {
                    if (string.Equals(allItems[j].ResolvedCategory, cat, StringComparison.OrdinalIgnoreCase))
                    {
                        catCount++;
                    }
                }
                chips.Add(BuildCategoryChip(cat, activeFilter, catCount));
            }
            var filterBar = new Div
            {
                Role = Role.TabList,
                AriaLabel = "Filter attachments by category",
                Class = "flex flex-wrap items-center gap-1.5",
                Children = chips,
            };
            filterBar.Attributes["data-slot"] = "arc-attachment-filters";
            rootChildren.Add(filterBar);
        }

        // ---- Attachment Items / Empty State ----
        if (filtered.Count == 0)
        {
            var emptyNode = new Div
            {
                Class = "flex flex-col items-center justify-center gap-1.5 rounded-panel border border-border-subtle bg-surface-muted/50 px-4 py-8 text-center",
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Inbox, "size-6 text-muted pointer-events-none"),
                    new UIText(allItems.Count == 0 ? EmptyText : "No attachments in this category.")
                    {
                        Class = "text-xs font-medium text-muted",
                    },
                ],
            };
            emptyNode.Attributes["data-slot"] = "arc-attachment-empty";
            rootChildren.Add(emptyNode);
        }
        else if (GroupByCategory && string.Equals(activeFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            var groups = GroupItems(filtered);
            var groupNodes = new NodeList(groups.Count);
            for (int g = 0; g < groups.Count; g++)
            {
                var (catName, catItems) = groups[g];
                var groupHeader = new Div
                {
                    Class = "flex items-center justify-between gap-2 pt-1",
                    Children =
                    [
                        new UIText(catName) { Class = "text-[11px] font-semibold uppercase tracking-wide text-secondary" },
                        new UIText(catItems.Count.ToString(CultureInfo.InvariantCulture)) { Class = "text-[11px] tabular-nums text-muted" },
                    ],
                };
                groupHeader.Attributes["data-slot"] = "arc-attachment-group-header";
                groupHeader.Attributes["data-category"] = catName;

                var section = new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        groupHeader,
                        BuildCollection(allItems, catItems, viewMode, editingId, editingDraft, previewId),
                    ],
                };
                section.Attributes["data-slot"] = "arc-attachment-group";
                groupNodes.Add(section);
            }
            rootChildren.Add(new Div { Class = "flex flex-col gap-3", Children = groupNodes });
        }
        else
        {
            rootChildren.Add(BuildCollection(allItems, filtered, viewMode, editingId, editingDraft, previewId));
        }

        // ---- Inline Preview Panel ----
        if (EnableInlinePreview && previewId is not null)
        {
            AttachmentItem? previewItem = null;
            for (int i = 0; i < allItems.Count; i++)
            {
                if (string.Equals(allItems[i].Id, previewId, StringComparison.Ordinal))
                {
                    previewItem = allItems[i];
                    break;
                }
            }
            if (previewItem is not null)
            {
                rootChildren.Add(BuildInlinePreview(previewItem));
            }
        }

        var root = ArcParts.Style(
            new Div
            {
                Role = Role.Region,
                AriaLabel = Title,
                Children = rootChildren,
            },
            "arc-attachment-panel",
            "flex w-full flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
        root.Attributes["data-view"] = viewMode == AttachmentViewMode.Thumbnail ? "thumbnail" : "list";
        root.Attributes["data-count"] = allItems.Count.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-filter"] = activeFilter;
        return root;
    }

    // ---- Section Builders ----

    private Node BuildDropzone(IReadOnlyList<AttachmentItem> existing, bool isDragOver)
    {
        string heading = Multiple ? "Drop files here or click to browse" : "Drop a file here or click to browse";
        string hint = !string.IsNullOrWhiteSpace(Accept)
            ? "Accepted formats: " + Accept
            : "Upload documents, images, or archives";

        var area = new Div
        {
            Role = Role.Region,
            AriaLabel = heading,
            Class = ArcParts.Cn(
                "flex w-full flex-col items-center justify-center gap-1 rounded-panel border-2 border-dashed px-4 py-5 text-center transition-colors cursor-pointer",
                isDragOver ? "border-accent bg-accent-subtle" : "border-border bg-surface-muted hover:border-border-strong"),
            OnClick = _ => OnBrowseClick?.Invoke(),
            OnDragEnter = HandleDragHover,
            OnDragOver = HandleDragHover,
            OnDragLeave = _ => _dragOver.Value = false,
            OnDrop = e => HandleDrop(e, existing),
            Children =
            [
                ArcParts.Glyph(ArcIcons.CloudUpload, ArcParts.Cn("size-5 pointer-events-none", isDragOver ? "text-accent" : "text-secondary")),
                new UIText(heading) { Class = "text-xs font-semibold text-foreground" },
                new UIText(hint) { Class = "text-[11px] text-muted" },
            ],
        };
        area.Attributes["data-slot"] = "arc-attachment-dropzone";
        area.Attributes["data-drag-over"] = isDragOver ? "true" : "false";
        return area;
    }

    private Node BuildErrorBanner(string message)
    {
        var children = new NodeList(3)
        {
            ArcParts.Glyph(ArcIcons.TriangleAlert, "size-4 shrink-0 text-danger pointer-events-none"),
            new UIText(message) { Class = "min-w-0 flex-1 text-xs font-medium text-danger" },
        };
        if (OnRetryError is not null)
        {
            var retryBtn = new UIButton("Retry")
            {
                Class = "inline-flex h-6 shrink-0 items-center rounded-control border border-danger/40 bg-surface px-2 text-[11px] font-medium text-danger hover:bg-danger-subtle transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => OnRetryError?.Invoke(),
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-attachment-error-retry";
            children.Add(retryBtn);
        }

        var banner = new Div
        {
            Role = Role.Alert,
            Class = "flex items-center gap-2 rounded-control border border-danger/40 bg-danger-subtle px-3 py-2",
            Children = children,
        };
        banner.Attributes["data-slot"] = "arc-attachment-error";
        return banner;
    }

    private UIButton BuildViewToggleButton(AttachmentViewMode mode, bool active, string ariaLabel, AwAUI.Svg.SvgDocument icon, string slot)
    {
        var btn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex size-6 items-center justify-center rounded-[5px] transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                active ? "bg-surface text-foreground shadow-resting" : "text-secondary hover:text-foreground"),
            OnClick = _ => _viewMode.Set(mode),
            Children = [ArcParts.Glyph(icon, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private UIButton BuildCategoryChip(string category, string activeFilter, int count)
    {
        bool active = string.Equals(category, activeFilter, StringComparison.OrdinalIgnoreCase);
        var btn = new UIButton
        {
            Role = Role.Tab,
            Class = ArcParts.Cn(
                "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                active
                    ? "border-accent bg-accent text-accent-foreground"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => _categoryFilter.Set(category),
            Children =
            [
                new UIText(category),
                new UIText(count.ToString(CultureInfo.InvariantCulture))
                {
                    Class = ArcParts.Cn("text-[10px] tabular-nums", active ? "opacity-85" : "text-muted"),
                },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-selected"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-attachment-filter-chip";
        btn.Attributes["data-category"] = category;
        return btn;
    }

    private Node BuildCollection(
        IReadOnlyList<AttachmentItem> allItems,
        IReadOnlyList<AttachmentItem> visibleItems,
        AttachmentViewMode viewMode,
        string? editingId,
        string editingDraft,
        string? previewId)
    {
        var nodes = new NodeList(visibleItems.Count);
        for (int i = 0; i < visibleItems.Count; i++)
        {
            var item = visibleItems[i];
            bool isEditing = editingId is not null && string.Equals(editingId, item.Id, StringComparison.Ordinal);
            bool isPreviewing = previewId is not null && string.Equals(previewId, item.Id, StringComparison.Ordinal);
            nodes.Add(viewMode == AttachmentViewMode.Thumbnail
                ? BuildThumbnailCard(allItems, item, isEditing, editingDraft, isPreviewing)
                : BuildListRow(allItems, item, isEditing, editingDraft, isPreviewing));
        }

        var container = new Div
        {
            Role = Role.List,
            AriaLabel = Title,
            Class = viewMode == AttachmentViewMode.Thumbnail
                ? "grid grid-cols-2 gap-2.5 sm:grid-cols-3"
                : "flex flex-col gap-2",
            Children = nodes,
        };
        container.Attributes["data-slot"] = viewMode == AttachmentViewMode.Thumbnail
            ? "arc-attachment-grid"
            : "arc-attachment-list";
        return container;
    }

    private Node BuildListRow(IReadOnlyList<AttachmentItem> allItems, AttachmentItem item, bool isEditing, string editingDraft, bool isPreviewing)
    {
        var bodyChildren = new NodeList(3);

        if (isEditing)
        {
            bodyChildren.Add(BuildRenameEditor(allItems, item, editingDraft));
        }
        else
        {
            bodyChildren.Add(new UIText(item.Name) { Class = "truncate text-sm font-medium text-foreground" });
        }

        string meta = FormatMeta(item);
        bodyChildren.Add(new UIText(meta)
        {
            Class = ArcParts.Cn(
                "truncate text-xs tabular-nums",
                item.Status == AttachmentStatus.Failed ? "text-danger" : "text-muted"),
        });

        if (item.Status is AttachmentStatus.Uploading or AttachmentStatus.Pending)
        {
            bodyChildren.Add(BuildProgressBar(item));
        }

        var row = new Div
        {
            Key = item.Id,
            Role = Role.ListItem,
            Class = ArcParts.Cn(
                "flex items-center gap-3 rounded-control border bg-surface px-3 py-2.5 shadow-resting transition-colors",
                isPreviewing ? "border-accent" : item.Status == AttachmentStatus.Failed ? "border-danger/50" : "border-border"),
            Children =
            [
                new Div
                {
                    Class = "flex size-9 shrink-0 items-center justify-center rounded-control bg-surface-muted text-secondary",
                    Children = [ArcParts.Glyph(AttachmentPanelHelpers.IconFor(item), "size-4 pointer-events-none")],
                },
                new Div { Class = "flex min-w-0 flex-1 flex-col gap-1", Children = bodyChildren },
                BuildItemActions(allItems, item, isEditing, isPreviewing),
            ],
        };
        row.Attributes["data-slot"] = "arc-attachment-item";
        row.Attributes["data-id"] = item.Id;
        row.Attributes["data-status"] = item.Status.ToString().ToLowerInvariant();
        row.Attributes["data-category"] = item.ResolvedCategory;
        return row;
    }

    private Node BuildThumbnailCard(IReadOnlyList<AttachmentItem> allItems, AttachmentItem item, bool isEditing, string editingDraft, bool isPreviewing)
    {
        var thumbChildren = new NodeList(2)
        {
            ArcParts.Glyph(AttachmentPanelHelpers.IconFor(item), "size-7 text-secondary pointer-events-none"),
            new UIText(item.ResolvedCategory)
            {
                Class = "rounded-pill bg-surface/90 px-1.5 py-0.5 text-[10px] font-medium text-muted",
            },
        };

        var thumb = new Div
        {
            Class = "relative flex h-20 w-full flex-col items-center justify-center gap-1 rounded-t-control border-b border-border-subtle bg-surface-muted cursor-pointer",
            OnClick = _ => TriggerPreview(item, isPreviewing),
            Children = thumbChildren,
        };
        thumb.Attributes["data-slot"] = "arc-attachment-thumb";

        var infoChildren = new NodeList(4)
        {
            isEditing
                ? BuildRenameEditor(allItems, item, editingDraft)
                : new UIText(item.Name) { Class = "truncate text-xs font-medium text-foreground" },
            new UIText(FormatMeta(item))
            {
                Class = ArcParts.Cn("truncate text-[11px] tabular-nums", item.Status == AttachmentStatus.Failed ? "text-danger" : "text-muted"),
            },
        };

        if (item.Status is AttachmentStatus.Uploading or AttachmentStatus.Pending)
        {
            infoChildren.Add(BuildProgressBar(item));
        }

        infoChildren.Add(new Div
        {
            Class = "flex items-center justify-end gap-0.5 pt-1",
            Children = [BuildItemActions(allItems, item, isEditing, isPreviewing)],
        });

        var card = new Div
        {
            Key = item.Id,
            Role = Role.ListItem,
            Class = ArcParts.Cn(
                "flex flex-col overflow-hidden rounded-control border bg-surface shadow-resting transition-colors",
                isPreviewing ? "border-accent" : item.Status == AttachmentStatus.Failed ? "border-danger/50" : "border-border"),
            Children =
            [
                thumb,
                new Div { Class = "flex flex-col gap-1 p-2.5", Children = infoChildren },
            ],
        };
        card.Attributes["data-slot"] = "arc-attachment-item";
        card.Attributes["data-id"] = item.Id;
        card.Attributes["data-status"] = item.Status.ToString().ToLowerInvariant();
        card.Attributes["data-category"] = item.ResolvedCategory;
        return card;
    }

    private Node BuildProgressBar(AttachmentItem item)
    {
        double pct = double.IsFinite(item.Progress) ? Math.Clamp(item.Progress, 0.0, 100.0) : 0.0;
        var fill = new Div
        {
            Class = "h-full rounded-pill bg-accent transition-all",
            Style = string.Create(CultureInfo.InvariantCulture, $"width: {pct:0.#}%;"),
        };

        var track = new Div
        {
            Role = Role.ProgressBar,
            AriaLabel = "Upload progress for " + item.Name,
            Class = "h-1.5 w-full overflow-hidden rounded-pill bg-surface-muted",
            Children = [fill],
        };
        track.Attributes["aria-valuemin"] = "0";
        track.Attributes["aria-valuemax"] = "100";
        track.Attributes["aria-valuenow"] = Math.Round(pct).ToString(CultureInfo.InvariantCulture);
        track.Attributes["data-slot"] = "arc-attachment-progress";
        return track;
    }

    private Node BuildRenameEditor(IReadOnlyList<AttachmentItem> allItems, AttachmentItem item, string draft)
    {
        var input = new UIInput
        {
            Value = draft,
            AriaLabel = "Rename " + item.Name,
            Class = "h-7 min-w-0 flex-1 rounded-control border border-accent bg-surface px-2 text-xs text-foreground outline-none focus:ring-2 focus:ring-focus-ring",
            OnInput = e => _editingDraft.Value = e.Value ?? "",
            OnKeyDown = e =>
            {
                if (e.Key == "Enter")
                {
                    e.PreventDefault();
                    CommitRename(allItems, item);
                }
                else if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    CancelRename();
                }
            },
        };
        input.Attributes["data-slot"] = "arc-attachment-rename-input";

        var saveBtn = ArcParts.IconButton(ArcIcons.Check, "Save rename", e => { e.StopPropagation(); CommitRename(allItems, item); }, "size-6 text-success");
        saveBtn.Attributes["data-slot"] = "arc-attachment-rename-save";

        var cancelBtn = ArcParts.IconButton(ArcIcons.X, "Cancel rename", e => { e.StopPropagation(); CancelRename(); }, "size-6");
        cancelBtn.Attributes["data-slot"] = "arc-attachment-rename-cancel";

        return new Div { Class = "flex items-center gap-1", Children = [input, saveBtn, cancelBtn] };
    }

    private Node BuildItemActions(IReadOnlyList<AttachmentItem> allItems, AttachmentItem item, bool isEditing, bool isPreviewing)
    {
        var actions = new NodeList(5);

        if (item.Status is AttachmentStatus.Uploading or AttachmentStatus.Pending)
        {
            if (!ReadOnly)
            {
                var cancelBtn = ArcParts.IconButton(
                    ArcIcons.X,
                    "Cancel upload " + item.Name,
                    e => { e.StopPropagation(); CancelItem(allItems, item); },
                    "size-7");
                cancelBtn.Attributes["data-slot"] = "arc-attachment-cancel";
                actions.Add(cancelBtn);
            }
        }
        else if (item.Status is AttachmentStatus.Failed or AttachmentStatus.Canceled)
        {
            if (!ReadOnly)
            {
                var retryBtn = ArcParts.IconButton(
                    ArcIcons.RefreshCw,
                    "Retry upload " + item.Name,
                    e => { e.StopPropagation(); RetryItem(allItems, item); },
                    "size-7 text-accent");
                retryBtn.Attributes["data-slot"] = "arc-attachment-retry";
                actions.Add(retryBtn);
            }
        }
        else
        {
            if (OnPreview is not null || (EnableInlinePreview && item.HasInlinePreview))
            {
                var previewBtn = ArcParts.IconButton(
                    isPreviewing ? ArcIcons.EyeOff : ArcIcons.Eye,
                    (isPreviewing ? "Close preview " : "Preview ") + item.Name,
                    e => { e.StopPropagation(); TriggerPreview(item, isPreviewing); },
                    "size-7");
                previewBtn.Attributes["data-slot"] = "arc-attachment-preview-btn";
                actions.Add(previewBtn);
            }
            if (OnDownload is not null)
            {
                var dlBtn = ArcParts.IconButton(
                    ArcIcons.Download,
                    "Download " + item.Name,
                    e => { e.StopPropagation(); OnDownload?.Invoke(item); },
                    "size-7");
                dlBtn.Attributes["data-slot"] = "arc-attachment-download";
                actions.Add(dlBtn);
            }
        }

        if (!ReadOnly && !isEditing)
        {
            var renameBtn = ArcParts.IconButton(
                ArcIcons.Pencil,
                "Rename " + item.Name,
                e =>
                {
                    e.StopPropagation();
                    _editingId.Value = item.Id;
                    _editingDraft.Value = item.Name;
                },
                "size-7");
            renameBtn.Attributes["data-slot"] = "arc-attachment-rename";
            actions.Add(renameBtn);

            var deleteBtn = ArcParts.IconButton(
                ArcIcons.Trash2,
                "Delete " + item.Name,
                e => { e.StopPropagation(); DeleteItem(allItems, item); },
                "size-7 hover:text-danger");
            deleteBtn.Attributes["data-slot"] = "arc-attachment-delete";
            actions.Add(deleteBtn);
        }

        return new Div { Class = "flex shrink-0 items-center gap-0.5", Children = actions };
    }

    private Node BuildInlinePreview(AttachmentItem item)
    {
        Node content;
        if (item.PreviewNode is not null)
        {
            content = item.PreviewNode;
        }
        else if (!string.IsNullOrEmpty(item.PreviewText))
        {
            content = new UIText(item.PreviewText)
            {
                Class = "whitespace-pre-wrap rounded-control border border-border-subtle bg-surface p-3 font-mono text-xs text-foreground",
            };
        }
        else
        {
            content = new Div
            {
                Class = "flex flex-col items-center justify-center gap-1 rounded-control border border-border-subtle bg-surface p-5 text-center",
                Children =
                [
                    ArcParts.Glyph(AttachmentPanelHelpers.IconFor(item), "size-8 text-secondary pointer-events-none"),
                    new UIText(item.ContentType ?? item.ResolvedCategory) { Class = "text-xs text-muted" },
                    new UIText(ArcFormatting.Bytes(item.SizeBytes)) { Class = "text-[11px] tabular-nums text-muted" },
                ],
            };
        }

        var closeBtn = ArcParts.IconButton(ArcIcons.X, "Close preview", _ => _previewId.Value = null, "size-6");
        closeBtn.Attributes["data-slot"] = "arc-attachment-preview-close";

        var preview = new Div
        {
            Role = Role.Region,
            AriaLabel = "Preview " + item.Name,
            Class = "flex flex-col gap-2 rounded-control border border-accent/40 bg-accent-subtle/40 p-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText("Preview · " + item.Name) { Class = "truncate text-xs font-semibold text-foreground" },
                        closeBtn,
                    ],
                },
                content,
            ],
        };
        preview.Attributes["data-slot"] = "arc-attachment-preview";
        preview.Attributes["data-id"] = item.Id;
        return preview;
    }

    // ---- Interactions ----

    private void HandleDragHover(DragEvent e)
    {
        if (e.AllowedEffects == DragDropEffects.None) return;
        e.Effect = (e.AllowedEffects & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : e.AllowedEffects;
        _dragOver.Value = true;
    }

    private void HandleDrop(DragEvent e, IReadOnlyList<AttachmentItem> existing)
    {
        _dragOver.Value = false;
        if (e.AllowedEffects != DragDropEffects.None)
        {
            e.Effect = (e.AllowedEffects & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : e.AllowedEffects;
        }
        var dropped = e.Data.Files;
        if (dropped.Count == 0) return;

        int limit = Multiple ? dropped.Count : 1;
        var incoming = new List<AttachmentItem>(limit);
        for (int i = 0; i < limit; i++)
        {
            var sf = dropped[i];
            long size = TryGetFileSize(sf.Path);
            var info = new DroppedFileInfo(sf.Name, size, AttachmentPanelHelpers.GuessContentType(sf.Name));
            incoming.Add(AttachmentItem.FromDroppedFile(info));
        }

        List<AttachmentItem> next;
        if (Multiple && existing.Count > 0)
        {
            next = new List<AttachmentItem>(existing.Count + incoming.Count);
            next.AddRange(existing);
            next.AddRange(incoming);
        }
        else
        {
            next = incoming;
        }

        _items.Set(next);
        OnFilesAdded?.Invoke(incoming);
    }

    private void CommitRename(IReadOnlyList<AttachmentItem> allItems, AttachmentItem item)
    {
        string trimmed = _editingDraft.Peek().Trim();
        _editingId.Value = null;
        _editingDraft.Value = "";
        if (trimmed.Length == 0 || string.Equals(trimmed, item.Name, StringComparison.Ordinal))
        {
            return;
        }
        var updated = ReplaceItem(allItems, item.Id, item with { Name = trimmed });
        _items.Set(updated);
        OnRename?.Invoke(item, trimmed);
    }

    private void CancelRename()
    {
        _editingId.Value = null;
        _editingDraft.Value = "";
    }

    private void CancelItem(IReadOnlyList<AttachmentItem> allItems, AttachmentItem item)
    {
        var updated = ReplaceItem(allItems, item.Id, item with { Status = AttachmentStatus.Canceled });
        _items.Set(updated);
        OnCancelUpload?.Invoke(item);
    }

    private void RetryItem(IReadOnlyList<AttachmentItem> allItems, AttachmentItem item)
    {
        var updated = ReplaceItem(allItems, item.Id, item with { Status = AttachmentStatus.Uploading, Progress = 0.0, ErrorMessage = null });
        _items.Set(updated);
        OnRetryUpload?.Invoke(item);
    }

    private void DeleteItem(IReadOnlyList<AttachmentItem> allItems, AttachmentItem item)
    {
        var next = new List<AttachmentItem>(Math.Max(0, allItems.Count - 1));
        for (int i = 0; i < allItems.Count; i++)
        {
            if (!string.Equals(allItems[i].Id, item.Id, StringComparison.Ordinal))
            {
                next.Add(allItems[i]);
            }
        }
        if (string.Equals(_previewId.Peek(), item.Id, StringComparison.Ordinal))
        {
            _previewId.Value = null;
        }
        _items.Set(next);
        OnDelete?.Invoke(item);
    }

    private void TriggerPreview(AttachmentItem item, bool isPreviewing)
    {
        if (EnableInlinePreview)
        {
            _previewId.Value = isPreviewing ? null : item.Id;
        }
        OnPreview?.Invoke(item);
    }

    private static List<AttachmentItem> ReplaceItem(IReadOnlyList<AttachmentItem> allItems, string id, AttachmentItem replacement)
    {
        var next = new List<AttachmentItem>(allItems.Count);
        for (int i = 0; i < allItems.Count; i++)
        {
            next.Add(string.Equals(allItems[i].Id, id, StringComparison.Ordinal) ? replacement : allItems[i]);
        }
        return next;
    }

    private static List<(string Category, List<AttachmentItem> Items)> GroupItems(List<AttachmentItem> items)
    {
        var result = new List<(string Category, List<AttachmentItem> Items)>();
        var indexByCat = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            string cat = item.ResolvedCategory;
            if (!indexByCat.TryGetValue(cat, out int idx))
            {
                idx = result.Count;
                indexByCat[cat] = idx;
                result.Add((cat, new List<AttachmentItem>()));
            }
            result[idx].Items.Add(item);
        }
        return result;
    }

    private static string FormatMeta(AttachmentItem item)
    {
        string size = ArcFormatting.Bytes(item.SizeBytes);
        if (item.Status == AttachmentStatus.Uploading)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0} · {1:0}%", size, Math.Clamp(item.Progress, 0.0, 100.0));
        }
        if (item.Status == AttachmentStatus.Failed)
        {
            return string.IsNullOrWhiteSpace(item.ErrorMessage) ? size + " · Upload failed" : size + " · " + item.ErrorMessage;
        }
        if (item.Status is AttachmentStatus.Pending or AttachmentStatus.Canceled)
        {
            return size + " · " + AttachmentPanelHelpers.StatusLabel(item.Status);
        }
        if (!string.IsNullOrWhiteSpace(item.UploadedAt))
        {
            return size + " · " + item.UploadedAt;
        }
        if (!string.IsNullOrWhiteSpace(item.ContentType))
        {
            return size + " · " + item.ContentType;
        }
        return size;
    }

    private static long TryGetFileSize(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return 0;
        try
        {
            var info = new FileInfo(path);
            return info.Exists ? info.Length : 0;
        }
        catch (IOException) { return 0; }
        catch (UnauthorizedAccessException) { return 0; }
        catch (SecurityException) { return 0; }
        catch (ArgumentException) { return 0; }
    }
}
