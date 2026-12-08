using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Floating bulk-action toolbar over a selectable item list with count, Select All, Tag/Archive/Delete actions, and Clear.</summary>
public sealed partial class SelectionToolbar : Component
{
    public sealed record SelectableRow(string Id, string Title, string Owner, string Tag, bool Archived = false);

    private readonly State<List<SelectableRow>> _rows = new(DefaultRows());
    private readonly State<HashSet<string>> _selectedIds = new(new HashSet<string>(StringComparer.Ordinal) { "r1", "r3" });
    private readonly State<string?> _feedback = new((string?)null);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<SelectableRow> DefaultRows() =>
    [
        new("r1", "Update OAuth callback validation", "Maya Lin", "Security"),
        new("r2", "Refactor billing invoice PDF renderer", "Devon Brooks", "Billing"),
        new("r3", "Add dark mode contrast checks to CI", "Claire Zhou", "Design"),
        new("r4", "Migrate webhook retry queue to v2", "Sam Okafor", "Platform"),
        new("r5", "Draft v2.4 release notes", "Priya Nair", "Docs"),
    ];

    protected override Node Build()
    {
        var rows = _rows.Value;
        var activeRows = rows.Where(r => !r.Archived).ToList();
        var selected = _selectedIds.Value;
        int selectedCount = activeRows.Count(r => selected.Contains(r.Id));
        bool allSelected = activeRows.Count > 0 && selectedCount == activeRows.Count;

        var header = BlockParts.HeaderBar(
            "Sprint backlog",
            activeRows.Count.ToString(CultureInfo.InvariantCulture) + " active items · Select rows to trigger bulk actions",
            new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    _rows.Value = DefaultRows();
                    _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal) { "r1", "r3" };
                    _feedback.Value = "Restored sample items";
                },
                Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Reset list")],
            },
            ArcIcons.ListChecks);

        var listNodes = new NodeList();
        if (activeRows.Count == 0)
        {
            listNodes.Add(new EmptyState
            {
                Icon = ArcIcons.Archive,
                Title = "All items cleared",
                Description = "Click Reset list to bring back the sample tasks.",
                Class = "py-8",
            });
        }
        else
        {
            foreach (var row in activeRows)
            {
                bool isChecked = selected.Contains(row.Id);
                string rid = row.Id;
                listNodes.Add(new Div
                {
                    Class = BlockParts.Cn(
                        "arc-app-row flex items-center justify-between gap-3 border-b border-border-subtle px-5 py-3 last:border-b-0",
                        isChecked ? "bg-accent-subtle/25" : "bg-surface hover:bg-surface-muted/40"),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-3 min-w-0",
                            Children =
                            [
                                new Checkbox
                                {
                                    Key = "chk-" + rid,
                                    Checked = isChecked,
                                    CheckedChanged = v =>
                                    {
                                        var next = new HashSet<string>(selected, StringComparer.Ordinal);
                                        if (v) next.Add(rid);
                                        else next.Remove(rid);
                                        _selectedIds.Value = next;
                                    },
                                },
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-sm font-medium text-foreground truncate", Children = [new UIText(row.Title)] },
                                        new Span { Class = "text-xs text-muted", Children = [new UIText(row.Owner)] },
                                    ],
                                },
                            ],
                        },
                        new Badge { Key = "tag-" + rid, Variant = BadgeVariant.Default, Children = [new UIText(row.Tag)] },
                    ],
                });
            }
        }

        var body = new NodeList
        {
            header,
            new Div { Class = "flex flex-col", Children = listNodes },
        };

        // Floating selection toolbar
        if (selectedCount > 0)
        {
            var bar = new Div
            {
                Class = "mx-5 my-4 flex items-center justify-between gap-3 rounded-surface border border-border-strong bg-foreground px-4 py-2.5 text-background shadow-floating flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5",
                        Children =
                        [
                            new Span
                            {
                                Class = "inline-flex items-center justify-center rounded-pill bg-accent px-2 py-0.5 text-xs font-semibold text-accent-foreground tabular-nums",
                                Children = [new AnimatedCounter { Value = selectedCount }],
                            },
                            new Span { Class = "text-xs font-medium", Children = [new UIText("selected")] },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Class = "text-background/80 hover:text-background hover:bg-background/10",
                                OnClick = _ =>
                                {
                                    _selectedIds.Value = allSelected
                                        ? new HashSet<string>(StringComparer.Ordinal)
                                        : new HashSet<string>(activeRows.Select(r => r.Id), StringComparer.Ordinal);
                                },
                                Children = [new UIText(allSelected ? "Deselect all" : "Select all")],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 flex-wrap",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _rows.Value = rows.Select(r => selected.Contains(r.Id) ? r with { Tag = "Priority" } : r).ToList();
                                    _feedback.Value = "Tagged " + selectedCount.ToString(CultureInfo.InvariantCulture) + " item(s) as Priority";
                                },
                                Children = [BlockParts.Glyph(ArcIcons.Tag, "size-3.5"), new UIText("Tag")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _rows.Value = rows.Select(r => selected.Contains(r.Id) ? r with { Archived = true } : r).ToList();
                                    _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal);
                                    _feedback.Value = "Archived " + selectedCount.ToString(CultureInfo.InvariantCulture) + " item(s)";
                                },
                                Children = [BlockParts.Glyph(ArcIcons.Archive, "size-3.5"), new UIText("Archive")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Danger,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _rows.Value = rows.Where(r => !selected.Contains(r.Id)).ToList();
                                    _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal);
                                    _feedback.Value = "Deleted " + selectedCount.ToString(CultureInfo.InvariantCulture) + " item(s)";
                                },
                                Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5"), new UIText("Delete")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Class = "text-background/80 hover:text-background hover:bg-background/10",
                                OnClick = _ => _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal),
                                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5"), new UIText("Clear")],
                            },
                        ],
                    },
                ],
            };
            body.Add(bar);
        }

        if (!string.IsNullOrEmpty(_feedback.Value))
        {
            body.Add(new Div
            {
                Class = "border-t border-border-subtle bg-surface-muted/30 px-5 py-2.5 text-xs text-secondary",
                Children = [new UIText(_feedback.Value)],
            });
        }

        body.Add(new BlockAnnouncer { Message = _feedback.Value });

        return BlockParts.Shell("arc-block-selection-toolbar", Class, Rest, body);
    }
}
