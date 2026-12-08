using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class BlackHoleDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "BlackHole",
            new SpecialDemoItem(
                "BlackHole",
                "Gravitational lensing, logarithmic-spiral item ingestion, neutral photon ring & collapse shockwave around arbitrary live content.",
                static () => new BlackHoleDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="BlackHole"/>:
/// <list type="bullet">
/// <item><b>Mailbox</b> — interactive 5-message inbox modeled 1:1 on <c>BlackHoleMailbox.cs</c> / <c>Preview.axaml</c>.</item>
/// <item><b>Files</b> — selectable file tile wrap grid with Delete/Restore &amp; live event log (<c>Files.axaml</c>).</item>
/// <item><b>Origin</b> — hole opens directly on the Delete button over a 2-second swallow (<c>Origin.axaml</c>).</item>
/// <item><b>Reduced</b> — reduced-motion 200 ms fade fallback (<c>Reduced.axaml</c>).</item>
/// </list>
/// </summary>
public sealed partial class BlackHoleDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Mailbox", "Select conversations and click Delete (or press Delete / Backspace on a row). The real rendered rows spiral into the hole while the rest of the list bends around it; Undo spins them back out."),
        ("Files", "A wrap grid of file tiles inside BlackHole. Delete selected swallows them with live TransitionStarted / TransitionCompleted events; Restore spirals them back out."),
        ("Origin", "The hole opens directly on the Delete button instead of the rows' centre, and runs for 2 seconds. On Undo the button is gone, so the hole opens at the restored rows' centre."),
        ("Reduced", "With reduced motion enabled, selected rows fade out cleanly in 200 ms and fade back in on Undo — nothing spirals or warps."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool isSelected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none",
                    isSelected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"black-hole-demo-tab-{Tabs[i].Label.ToLowerInvariant()}";
            tabButtons.Add(btn);
        }

        Node activeDemo = active switch
        {
            1 => new BlackHoleFilesView { Key = "bh-tab-files" },
            2 => new BlackHoleMailboxView
            {
                Key = "bh-tab-origin",
                OriginOnDeleteButton = true,
                SwallowDuration = TimeSpan.FromSeconds(2),
            },
            3 => new BlackHoleMailboxView
            {
                Key = "bh-tab-reduced",
                MotionLevelOverride = ArcMotionLevel.Reduced,
            },
            _ => new BlackHoleMailboxView { Key = "bh-tab-mailbox" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 520px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-start justify-center pt-2",
                    Children = [activeDemo],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[520px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>
/// Interactive Mailbox showcase modeled 1:1 on official ArcGallery <c>BlackHoleMailbox.cs</c>:
/// selectable conversation rows, Delete button, Delete/Backspace shortcuts, and floating Undo pill.
/// </summary>
public sealed partial class BlackHoleMailboxView : Component
{
    private readonly State<HashSet<string>> _selectedIds = new(() => new HashSet<string>(BlackHoleSamples.InitiallySelected, StringComparer.Ordinal));
    private readonly State<HashSet<string>> _removedIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _releasingIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<int> _lastRemovedCount = new(0);
    private readonly State<string?> _lastStatus = new((string?)null);

    private readonly Dictionary<string, Ref<Element>> _rowRefs = new(StringComparer.Ordinal);
    private readonly Ref<Element> _deleteBtnRef = new();
    private List<string> _lastBatch = new();
    private BlackHole? _hole;
    private bool _busy;

    /// <summary>When true (Origin tab), opens the hole directly on the Delete button.</summary>
    public bool OriginOnDeleteButton { get; set; }

    /// <summary>Optional swallow duration override (Origin tab uses 2 seconds).</summary>
    public TimeSpan? SwallowDuration { get; set; }

    /// <summary>Optional motion level override (Reduced tab uses <see cref="ArcMotionLevel.Reduced"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional narrow card width override (e.g. 320px hides timestamp column).</summary>
    public float? CardMaxWidth { get; set; }

    /// <summary>Exposes the live wrapped <see cref="BlackHole"/> instance (for tests).</summary>
    public BlackHole? Hole => _hole;

    private Ref<Element> GetRowRef(string id)
    {
        if (!_rowRefs.TryGetValue(id, out var r))
        {
            r = new Ref<Element>();
            _rowRefs[id] = r;
        }
        return r;
    }

    private void Toggle(string id)
    {
        if (_busy || (_hole?.IsRunning ?? false)) return;
        var next = new HashSet<string>(_selectedIds.Peek(), StringComparer.Ordinal);
        if (!next.Add(id)) next.Remove(id);
        _selectedIds.Value = next;
    }

    private BlackHoleOptions? BuildOptions(bool isSwallow)
    {
        if (!OriginOnDeleteButton && SwallowDuration is null)
        {
            return null;
        }
        return new BlackHoleOptions
        {
            OriginElement = OriginOnDeleteButton && isSwallow ? _deleteBtnRef.Current : null,
            Duration = SwallowDuration,
        };
    }

    public async Task DeleteAsync()
    {
        if (_busy || (_hole?.IsRunning ?? false)) return;
        var selected = _selectedIds.Peek();
        var removed = _removedIds.Peek();
        var batch = new List<string>();
        var targets = new List<Element>();

        foreach (var msg in BlackHoleSamples.Messages)
        {
            if (removed.Contains(msg.Id) || !selected.Contains(msg.Id)) continue;
            batch.Add(msg.Id);
            if (_rowRefs.TryGetValue(msg.Id, out var r) && r.Current is { } el)
            {
                targets.Add(el);
            }
        }
        if (batch.Count == 0) return;

        _busy = true;
        try
        {
            if (_hole is not null && targets.Count > 0)
            {
                await _hole.SwallowAsync(targets, BuildOptions(isSwallow: true));
            }

            var nextRemoved = new HashSet<string>(_removedIds.Peek(), StringComparer.Ordinal);
            var nextSelected = new HashSet<string>(_selectedIds.Peek(), StringComparer.Ordinal);
            foreach (var id in batch)
            {
                nextRemoved.Add(id);
                nextSelected.Remove(id);
            }
            _lastBatch = batch;
            _removedIds.Value = nextRemoved;
            _selectedIds.Value = nextSelected;
            _lastRemovedCount.Value = batch.Count;
            _lastStatus.Value = BlackHoleSamples.RemovedLabel(batch.Count);
        }
        finally
        {
            _busy = false;
        }
    }

    public async Task UndoAsync()
    {
        if (_busy || (_hole?.IsRunning ?? false) || _lastBatch.Count == 0) return;
        var batch = _lastBatch;
        _lastBatch = new List<string>();
        _busy = true;
        try
        {
            var nextRemoved = new HashSet<string>(_removedIds.Peek(), StringComparer.Ordinal);
            var nextReleasing = new HashSet<string>(batch, StringComparer.Ordinal);
            foreach (var id in batch)
            {
                nextRemoved.Remove(id);
            }
            _releasingIds.Value = nextReleasing;
            _removedIds.Value = nextRemoved;
            _lastRemovedCount.Value = 0;

            if (_hole is not null)
            {
                await _hole.ReleaseAsync(() =>
                {
                    var els = new List<Element>(batch.Count);
                    foreach (var id in batch)
                    {
                        if (_rowRefs.TryGetValue(id, out var r) && r.Current is { } el)
                        {
                            els.Add(el);
                        }
                    }
                    return els;
                }, BuildOptions(isSwallow: false));
            }

            _releasingIds.Value = new HashSet<string>(StringComparer.Ordinal);
        }
        finally
        {
            _busy = false;
        }
    }

    protected override Node Build()
    {
        var selected = _selectedIds.Value;
        var removed = _removedIds.Value;
        var releasing = _releasingIds.Value;
        int removedCount = _lastRemovedCount.Value;
        bool showTime = !CardMaxWidth.HasValue || CardMaxWidth.Value > 340f;

        int selectedCount = 0;
        foreach (var msg in BlackHoleSamples.Messages)
        {
            if (!removed.Contains(msg.Id) && selected.Contains(msg.Id))
            {
                selectedCount++;
            }
        }

        // Delete N button (Arc Secondary Small)
        var deleteBtn = new ArcButton
        {
            Ref = _deleteBtnRef,
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Disabled = _busy || selectedCount == 0,
            Class = TailwindMerge.Cn(
                "transition-opacity",
                selectedCount > 0 ? "opacity-100" : "opacity-0 pointer-events-none"),
            OnClick = ev => { _ = DeleteAsync(); },
            Rest = new AttributeDictionary { ["data-slot"] = "mailbox-delete-button" },
            Children =
            [
                new AwAUI.UI.Svg(ArcIcons.Trash2) { Class = "size-4 shrink-0 pointer-events-none" },
                new UIText(selectedCount > 0 ? BlackHoleSamples.DeleteLabel(selectedCount) : "Delete"),
            ],
        };

        var header = new Div
        {
            Class = "flex items-center justify-between border-b border-border-subtle",
            Style = "height: 60px; padding: 8px 12px 8px 18px;",
            Children =
            [
                new UIText(BlackHoleSamples.Title)
                {
                    Class = "text-foreground font-medium",
                    Style = "font-size: 16px; letter-spacing: -0.16px;",
                },
                deleteBtn,
            ],
        };

        var rows = new NodeList(BlackHoleSamples.Messages.Count);
        foreach (var msg in BlackHoleSamples.Messages)
        {
            if (removed.Contains(msg.Id)) continue;
            bool isSel = selected.Contains(msg.Id);
            bool isRel = releasing.Contains(msg.Id);
            string id = msg.Id;

            var rowChildren = new NodeList(4)
            {
                // Selection circle (18x18)
                new Div
                {
                    Class = TailwindMerge.Cn(
                        "flex items-center justify-center shrink-0 rounded-full border",
                        isSel ? "border-foreground bg-foreground text-surface" : "border-border-strong bg-transparent"),
                    Style = "width: 18px; height: 18px;",
                    Children = isSel
                        ? [new AwAUI.UI.Svg(ArcIcons.Check) { Class = "size-3 pointer-events-none" }]
                        : [],
                },
                // Official dual-layer HSL gradient avatar
                BlackHole.BuildHslAvatar(msg.Hues),
                // Sender + subject
                new Div
                {
                    Class = "flex flex-col min-w-0 flex-1",
                    Children =
                    [
                        new UIText(msg.Sender)
                        {
                            Class = "text-foreground font-medium truncate",
                            Style = "font-size: 14px; line-height: 19.6px;",
                        },
                        new UIText(msg.Subject)
                        {
                            Class = "text-secondary truncate",
                            Style = "font-size: 14px; line-height: 19.6px; margin-top: 1px;",
                        },
                    ],
                },
            };

            if (showTime)
            {
                rowChildren.Add(new Span(msg.Time)
                {
                    Class = "text-muted shrink-0",
                    Style = "font-size: 12px; line-height: 16.8px; font-variant-numeric: tabular-nums;",
                });
            }

            var row = new UIButton
            {
                Ref = GetRowRef(id),
                Key = id,
                Class = TailwindMerge.Cn(
                    "flex w-full items-center gap-3 text-left cursor-pointer transition-colors",
                    isSel ? "bg-surface-muted" : "bg-surface hover:bg-surface-muted"),
                Style = isRel
                    ? "padding: 10px 12px; border-radius: 20px; min-height: 60px; opacity: 0;"
                    : "padding: 10px 12px; border-radius: 20px; min-height: 60px;",
                OnClick = _ => Toggle(id),
                OnKeyDown = e =>
                {
                    if (e.Key is "Delete" or "Backspace")
                    {
                        _ = DeleteAsync();
                    }
                },
                Children = rowChildren,
            };
            row.Attributes["type"] = "button";
            row.Attributes["data-slot"] = "mailbox-row";
            row.Attributes["data-black-hole-key"] = id;
            rows.Add(row);
        }

        double listHeight = BlackHoleSamples.Messages.Count * 60.2 + 12.0;
        var rowsPanel = new Div
        {
            Class = "flex flex-col w-full",
            Style = FormattableString.Invariant($"padding: 6px; min-height: {listHeight:0.#}px;"),
            Children = rows,
        };

        // In Origin mode, wrap header + rows together so the black core & shockwave render directly on the Delete button!
        Node cardBody = OriginOnDeleteButton
            ? new BlackHole
            {
                OnReady = h => _hole = h,
                MotionLevelOverride = MotionLevelOverride,
                Duration = SwallowDuration ?? TimeSpan.FromSeconds(1.3),
                Child = new Div
                {
                    Class = "flex flex-col w-full bg-surface",
                    Children = [header, rowsPanel],
                },
            }
            : new Div
            {
                Class = "flex flex-col w-full",
                Children =
                [
                    header,
                    new BlackHole
                    {
                        OnReady = h => _hole = h,
                        MotionLevelOverride = MotionLevelOverride,
                        Duration = SwallowDuration ?? TimeSpan.FromSeconds(1.3),
                        Child = rowsPanel,
                    },
                ],
            };

        var card = new Div
        {
            Class = "w-full rounded-surface border border-border bg-surface overflow-hidden",
            Children = [cardBody],
        };

        // Floating Undo toast pill
        var undoBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Disabled = _busy || removedCount == 0,
            OnClick = ev => { _ = UndoAsync(); },
            Rest = new AttributeDictionary { ["data-slot"] = "mailbox-undo-button" },
            Children = [new UIText(BlackHoleSamples.Undo)],
        };

        var toastPill = new Div
        {
            Class = TailwindMerge.Cn(
                "inline-flex items-center gap-1 rounded-pill border border-border bg-surface shadow-resting transition-opacity",
                removedCount > 0 ? "opacity-100" : "opacity-0 pointer-events-none"),
            Style = "height: 38px; padding: 0 4px 0 14px;",
            Children =
            [
                new UIText(_lastStatus.Value ?? BlackHoleSamples.RemovedLabel(1))
                {
                    Class = "text-secondary",
                    Style = "font-size: 14px;",
                },
                undoBtn,
            ],
        };

        float maxWidth = CardMaxWidth ?? 480f;
        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Style = FormattableString.Invariant($"max-width: {maxWidth:0}px;"),
            Children =
            [
                card,
                new Div
                {
                    Class = "flex w-full items-center justify-center",
                    Style = "height: 40px;",
                    Children = [toastPill],
                },
            ],
        };
    }
}

/// <summary>
/// File tile wrap-grid showcase modeled 1:1 on official ArcGallery <c>Files.axaml</c> / <c>Files.axaml.cs</c>:
/// selectable file tiles, Delete selected / Restore toolbar, and live transition event log.
/// </summary>
public sealed partial class BlackHoleFilesView : Component
{
    private static readonly string[] FileNames =
    [
        "brief.md",
        "q3-plan.xlsx",
        "logo-draft.svg",
        "notes.txt",
        "export.csv",
        "sketch.png",
    ];

    private readonly State<HashSet<string>> _selected = new(() => new HashSet<string>(StringComparer.Ordinal) { "q3-plan.xlsx", "notes.txt" });
    private readonly State<HashSet<string>> _removed = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _releasing = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<List<string>> _log = new(() => new List<string>());
    private readonly Dictionary<string, Ref<Element>> _tileRefs = new(StringComparer.Ordinal);
    private List<string> _lastRemoved = new();
    private BlackHole? _hole;
    private bool _busy;

    private Ref<Element> GetTileRef(string name)
    {
        if (!_tileRefs.TryGetValue(name, out var r))
        {
            r = new Ref<Element>();
            _tileRefs[name] = r;
        }
        return r;
    }

    private void AttachHole(BlackHole hole)
    {
        if (ReferenceEquals(_hole, hole)) return;
        if (_hole is not null)
        {
            _hole.TransitionStarted -= OnStarted;
            _hole.TransitionCompleted -= OnCompleted;
        }
        _hole = hole;
        _hole.TransitionStarted += OnStarted;
        _hole.TransitionCompleted += OnCompleted;
    }

    private void OnStarted(object? sender, BlackHoleTransitionEventArgs e)
        => AppendLog($"{e.Direction} started ({e.Count})");

    private void OnCompleted(object? sender, BlackHoleTransitionEventArgs e)
        => AppendLog($"{e.Direction} completed ({e.Count})");

    private void AppendLog(string line)
    {
        var next = new List<string>(_log.Peek()) { line };
        if (next.Count > 4) next.RemoveAt(0);
        _log.Value = next;
    }

    private void ToggleTile(string name)
    {
        if (_busy || (_hole?.IsRunning ?? false)) return;
        var next = new HashSet<string>(_selected.Peek(), StringComparer.Ordinal);
        if (!next.Add(name)) next.Remove(name);
        _selected.Value = next;
    }

    private async Task OnDeleteAsync()
    {
        if (_busy || (_hole?.IsRunning ?? false)) return;
        var sel = _selected.Peek();
        var rem = _removed.Peek();
        var targets = new List<string>();
        var elements = new List<Element>();

        foreach (var name in FileNames)
        {
            if (rem.Contains(name) || !sel.Contains(name)) continue;
            targets.Add(name);
            if (_tileRefs.TryGetValue(name, out var r) && r.Current is { } el)
            {
                elements.Add(el);
            }
        }
        if (targets.Count == 0) return;

        _busy = true;
        try
        {
            if (_hole is not null && elements.Count > 0)
            {
                await _hole.SwallowAsync(elements);
            }
            var nextRem = new HashSet<string>(_removed.Peek(), StringComparer.Ordinal);
            var nextSel = new HashSet<string>(_selected.Peek(), StringComparer.Ordinal);
            foreach (var name in targets)
            {
                nextRem.Add(name);
                nextSel.Remove(name);
            }
            _lastRemoved = targets;
            _removed.Value = nextRem;
            _selected.Value = nextSel;
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task OnRestoreAsync()
    {
        if (_busy || (_hole?.IsRunning ?? false) || _lastRemoved.Count == 0) return;
        var restored = _lastRemoved;
        _lastRemoved = new List<string>();
        _busy = true;
        try
        {
            var nextRem = new HashSet<string>(_removed.Peek(), StringComparer.Ordinal);
            var nextRel = new HashSet<string>(restored, StringComparer.Ordinal);
            foreach (var name in restored)
            {
                nextRem.Remove(name);
            }
            _releasing.Value = nextRel;
            _removed.Value = nextRem;

            if (_hole is not null)
            {
                await _hole.ReleaseAsync(() =>
                {
                    var els = new List<Element>(restored.Count);
                    foreach (var name in restored)
                    {
                        if (_tileRefs.TryGetValue(name, out var r) && r.Current is { } el)
                        {
                            els.Add(el);
                        }
                    }
                    return els;
                });
            }

            _releasing.Value = new HashSet<string>(StringComparer.Ordinal);
        }
        finally
        {
            _busy = false;
        }
    }

    protected override Node Build()
    {
        var sel = _selected.Value;
        var rem = _removed.Value;
        var rel = _releasing.Value;
        var logLines = _log.Value;

        var tiles = new NodeList(FileNames.Length);
        foreach (var name in FileNames)
        {
            if (rem.Contains(name)) continue;
            bool on = sel.Contains(name);
            bool isRel = rel.Contains(name);
            string fileName = name;

            var tile = new UIButton
            {
                Ref = GetTileRef(fileName),
                Key = fileName,
                Class = TailwindMerge.Cn(
                    "flex items-center gap-2 border px-3 text-left cursor-pointer transition-colors",
                    on
                        ? "border-border-strong bg-surface-muted text-foreground"
                        : "border-border bg-surface text-foreground hover:bg-surface-muted"),
                Style = isRel
                    ? "width: 160px; height: 52px; border-radius: 14px; opacity: 0;"
                    : "width: 160px; height: 52px; border-radius: 14px;",
                OnClick = _ => ToggleTile(fileName),
                Children =
                [
                    new AwAUI.UI.Svg(ArcIcons.File) { Class = "size-4 shrink-0 text-secondary pointer-events-none" },
                    new UIText(fileName) { Class = "truncate text-foreground", Style = "font-size: 13px;" },
                ],
            };
            tile.Attributes["type"] = "button";
            tile.Attributes["data-slot"] = "files-tile";
            tile.Attributes["data-black-hole-key"] = fileName;
            tiles.Add(tile);
        }

        var deleteBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Disabled = _busy || sel.Count == 0,
            OnClick = ev => { _ = OnDeleteAsync(); },
            Rest = new AttributeDictionary { ["data-slot"] = "files-delete-button" },
            Children = [new UIText("Delete selected")],
        };

        var restoreBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Disabled = _busy || _lastRemoved.Count == 0,
            OnClick = ev => { _ = OnRestoreAsync(); },
            Rest = new AttributeDictionary { ["data-slot"] = "files-restore-button" },
            Children = [new UIText("Restore")],
        };

        string logText = logLines.Count > 0
            ? string.Join("\n", logLines)
            : "Select tiles, then Delete selected.";

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Style = "max-width: 520px;",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children = [deleteBtn, restoreBtn],
                },
                new BlackHole
                {
                    OnReady = AttachHole,
                    Child = new Div
                    {
                        Class = "flex flex-wrap content-start gap-2 rounded-surface border border-border-subtle bg-background p-3",
                        Style = "min-height: 184px;",
                        Children = tiles,
                    },
                },
                new UIText(logText)
                {
                    Class = "text-muted whitespace-pre-wrap",
                    Style = "font-size: 12px; line-height: 18px;",
                },
            ],
        };
    }
}
