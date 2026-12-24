using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcProgress = AwA.Arc.Progress;
using ArcSelect = AwA.Arc.Select;
using ArcTable = AwA.Arc.Table;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>4-step CSV import wizard: Drop/sample preview -> Column mapping with confidence badges -> Validation cleanup -> Batch import summary.</summary>
public sealed partial class ImportWizard : Component
{
    private sealed record ColumnMap(string Source, string Target, int ConfidencePct);
    private sealed record ValidationIssue(string Id, int RowNum, string Field, string Value, string Reason, string SuggestedFix, bool Fixed);

    private readonly State<int> _step = new(0); // 0=upload, 1=map, 2=validate, 3=import
    private readonly State<IReadOnlyList<DroppedFileInfo>> _files = new([new DroppedFileInfo("customers_q3_export.csv", 18_420, "text/csv")]);
    private readonly State<List<ColumnMap>> _mappings = new(
    [
        new("full_name", "Name", 99),
        new("work_email", "Email", 97),
        new("plan_tier", "Plan", 86),
        new("mrr_usd", "Monthly Spend", 74),
    ]);
    private readonly State<List<ValidationIssue>> _issues = new(
    [
        new("i1", 14, "Email", "alex@acme..dev", "Double dot in domain", "alex@acme.dev", false),
        new("i2", 37, "Plan", "pro-annual", "Unknown tier alias", "Pro", false),
        new("i3", 82, "Monthly Spend", "$290/mo", "Non-numeric currency text", "290", false),
    ]);
    private readonly State<int> _importedBatches = new(0); // 0..4

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int step = _step.Value;
        var files = _files.Value;
        string? selectedFileName = files.Count > 0 ? files[0].Name : null;
        var issues = _issues.Value;
        int remainingIssues = issues.Count(i => !i.Fixed);

        var steps = new StepItem[]
        {
            new("Upload", "Select CSV", step > 0 ? StepStatus.Completed : StepStatus.Active),
            new("Map columns", "Match fields", step > 1 ? StepStatus.Completed : step == 1 ? StepStatus.Active : StepStatus.Pending),
            new("Clean up", remainingIssues.ToString(CultureInfo.InvariantCulture) + " issues", step > 2 ? StepStatus.Completed : step == 2 ? StepStatus.Active : StepStatus.Pending),
            new("Import", "Batch run", step == 3 && _importedBatches.Value >= 4 ? StepStatus.Completed : step == 3 ? StepStatus.Active : StepStatus.Pending),
        };

        var header = BlockParts.HeaderBar(
            "CSV import wizard",
            selectedFileName is not null ? "Import customers from " + selectedFileName : "Select a CSV file to begin",
            new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(selectedFileName is not null ? "120 rows detected" : "No file loaded")] },
            ArcIcons.FileSpreadsheet);

        var body = new NodeList
        {
            header,
            new Div
            {
                Class = "border-b border-border-subtle bg-surface-muted/30 px-5 py-3.5",
                Children = [new Stepper { Steps = steps, ActiveIndex = step }],
            },
        };

        if (step == 0)
        {
            var previewCols = new TableColumn[]
            {
                new("full_name", "name", Sortable: false),
                new("work_email", "email", Sortable: false),
                new("plan_tier", "plan", Sortable: false),
                new("mrr_usd", "mrr", AlignRight: true, Sortable: false),
            };
            var previewRows = new TableRow[]
            {
                new("p1", new Dictionary<string, string> { ["name"] = "Maya Lin", ["email"] = "maya@acme.dev", ["plan"] = "Pro", ["mrr"] = "290" }),
                new("p2", new Dictionary<string, string> { ["name"] = "Devon Brooks", ["email"] = "devon@northstar.io", ["plan"] = "Enterprise", ["mrr"] = "1200" }),
                new("p3", new Dictionary<string, string> { ["name"] = "Priya Nair", ["email"] = "priya@studio.co", ["plan"] = "Starter", ["mrr"] = "49" }),
            };

            body.Add(new Div
            {
                Class = "flex flex-col gap-4 p-5",
                Children =
                [
                    new FileDropzone
                    {
                        Accept = ".csv",
                        Multiple = false,
                        Title = "Drop a CSV file here or select a sample",
                        Subtitle = selectedFileName is not null
                            ? "UTF-8 CSV up to 25 MB · Currently loaded: " + selectedFileName
                            : "UTF-8 CSV up to 25 MB · No file currently loaded",
                        Files = files,
                        FilesChanged = next => _files.Value = next,
                        OnBrowseClick = () => _files.Value = [new DroppedFileInfo("workspace_contacts_2026.csv", 24_810, "text/csv")],
                    },
                    new Div { Class = "text-xs font-semibold text-muted uppercase tracking-wide", Children = [new UIText("Preview (first 3 rows)")] },
                    new ArcTable { Columns = previewCols, Rows = previewRows },
                ],
            });
        }
        else if (step == 1)
        {
            var maps = _mappings.Value;
            var mapNodes = new NodeList();
            for (int i = 0; i < maps.Count; i++)
            {
                int idx = i;
                var m = maps[i];
                var confVariant = m.ConfidencePct >= 90 ? BadgeVariant.Success : m.ConfidencePct >= 80 ? BadgeVariant.Secondary : BadgeVariant.Warning;

                mapNodes.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 rounded-panel border border-border bg-surface-raised px-4 py-3 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5",
                            Children =
                            [
                                new Span { Class = "font-mono text-xs font-semibold text-foreground", Children = [new UIText(m.Source)] },
                                BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5 text-muted"),
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2.5",
                            Children =
                            [
                                new ArcSelect
                                {
                                    Key = "map-" + idx.ToString(CultureInfo.InvariantCulture),
                                    Value = m.Target,
                                    ValueChanged = v =>
                                    {
                                        var next = new List<ColumnMap>(maps);
                                        next[idx] = m with { Target = v, ConfidencePct = 100 };
                                        _mappings.Value = next;
                                    },
                                    Size = ControlSize.Small,
                                    Class = "w-44",
                                    Options =
                                    [
                                        new("Name", "Customer Name"),
                                        new("Email", "Email Address"),
                                        new("Plan", "Subscription Plan"),
                                        new("Monthly Spend", "Monthly Spend (USD)"),
                                        new("Ignore", "Skip column"),
                                    ],
                                },
                                new Badge { Key = "conf-" + idx.ToString(CultureInfo.InvariantCulture), Variant = confVariant, Children = [new UIText(m.ConfidencePct.ToString(CultureInfo.InvariantCulture) + "% match")] },
                            ],
                        },
                    ],
                });
            }

            body.Add(new Div { Class = "flex flex-col gap-2.5 p-5", Children = mapNodes });
        }
        else if (step == 2)
        {
            var issueRows = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new Span
                        {
                            Class = "text-xs font-medium text-secondary",
                            Children = [new UIText(remainingIssues == 0 ? "All rows validated cleanly." : remainingIssues.ToString(CultureInfo.InvariantCulture) + " cell(s) need attention before import")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = remainingIssues == 0,
                            OnClick = _ => _issues.Value = issues.Select(x => x with { Fixed = true }).ToList(),
                            Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-3.5"), new UIText("Auto-fix all")],
                        },
                    ],
                },
            };

            foreach (var issue in issues)
            {
                string iid = issue.Id;
                issueRows.Add(new Div
                {
                    Class = BlockParts.Cn(
                        "flex items-center justify-between gap-3 rounded-panel border px-4 py-3 flex-wrap",
                        issue.Fixed ? "border-success/30 bg-success-subtle/20" : "border-warning/30 bg-warning-subtle/20"),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2 text-xs",
                                    Children =
                                    [
                                        new Badge { Key = "row-" + iid, Variant = BadgeVariant.Outline, Children = [new UIText("Row " + issue.RowNum.ToString(CultureInfo.InvariantCulture))] },
                                        new Span { Class = "font-semibold text-foreground", Children = [new UIText(issue.Field)] },
                                        new Span { Class = "font-mono text-danger", Children = [new UIText(issue.Value)] },
                                        BlockParts.Glyph(ArcIcons.ArrowRight, "size-3 text-muted"),
                                        new Span { Class = "font-mono text-success", Children = [new UIText(issue.SuggestedFix)] },
                                    ],
                                },
                                new Span { Class = "text-[11px] text-secondary", Children = [new UIText(issue.Reason)] },
                            ],
                        },
                        new ArcButton
                        {
                            Key = "fix-" + iid,
                            Variant = issue.Fixed ? ButtonVariant.Ghost : ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            Disabled = issue.Fixed,
                            OnClick = _ => _issues.Value = issues.Select(x => string.Equals(x.Id, iid, StringComparison.Ordinal) ? x with { Fixed = true } : x).ToList(),
                            Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText(issue.Fixed ? "Fixed" : "Apply fix")],
                        },
                    ],
                });
            }

            body.Add(new Div { Class = "flex flex-col gap-3 p-5", Children = issueRows });
        }
        else
        {
            int batches = _importedBatches.Value;
            int skippedRows = remainingIssues;
            int importableRows = Math.Max(0, 120 - skippedRows);
            bool finished = batches >= 4;
            int importedRows = finished ? importableRows : Math.Min(importableRows, batches * 30);
            body.Add(new Div
            {
                Class = "flex flex-col gap-4 p-5",
                Children =
                [
                    new ArcProgress
                    {
                        Value = importedRows,
                        Max = Math.Max(1, importableRows),
                        Tone = finished ? ProgressTone.Success : ProgressTone.Accent,
                        ShowLabel = true,
                        Label = finished
                            ? "Import complete (" + importedRows.ToString(CultureInfo.InvariantCulture) + " / " + importableRows.ToString(CultureInfo.InvariantCulture) + " rows)"
                            : "Importing batch " + batches.ToString(CultureInfo.InvariantCulture) + " of 4...",
                    },
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                        Children =
                        [
                            BlockParts.KpiTile("Imported", importedRows.ToString(CultureInfo.InvariantCulture), positive: true),
                            BlockParts.KpiTile("Cleaned cells", issues.Count(i => i.Fixed).ToString(CultureInfo.InvariantCulture)),
                            BlockParts.KpiTile("Skipped", skippedRows.ToString(CultureInfo.InvariantCulture)),
                        ],
                    },
                    finished
                        ? new Alert
                        {
                            Tone = AlertTone.Success,
                            Title = importedRows.ToString(CultureInfo.InvariantCulture) + " records imported successfully",
                            Description = skippedRows > 0
                                ? "Contacts from " + (selectedFileName ?? "CSV") + " are searchable (" + skippedRows.ToString(CultureInfo.InvariantCulture) + " invalid row(s) skipped)."
                                : "All contacts from " + (selectedFileName ?? "CSV") + " are now searchable in your workspace.",
                        }
                        : new Div
                        {
                            Class = "flex justify-end",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _importedBatches.Value = Math.Min(4, batches + 1),
                                    Children = [BlockParts.Glyph(ArcIcons.Play, "size-3.5"), new UIText("Run next batch (+30 rows)")],
                                },
                            ],
                        },
                ],
            });
        }

        // Footer controls
        body.Add(new Div
        {
            Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/30 px-5 py-3.5",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    Disabled = step == 0,
                    OnClick = _ => _step.Value = Math.Max(0, step - 1),
                    Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"), new UIText("Back")],
                },
                step < 3
                    ? new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        Disabled = step == 0 && selectedFileName is null,
                        OnClick = _ =>
                        {
                            int nextStep = step + 1;
                            _step.Value = nextStep;
                            // Start at batch 1 so the user can step through remaining batches.
                            if (nextStep == 3 && _importedBatches.Value == 0) _importedBatches.Value = 1;
                        },
                        Children = [new UIText(step == 2 ? "Start import" : "Continue"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5")],
                    }
                    : new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _step.Value = 0;
                            _importedBatches.Value = 0;
                            _issues.Value = _issues.Value.Select(i => i with { Fixed = false }).ToList();
                        },
                        Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Import another file")],
                    },
            ],
        });

        return BlockParts.Shell("arc-block-import-wizard", Class, Rest, body);
    }
}
