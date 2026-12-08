using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Execution state of a single enriched cell in <see cref="EnrichColumn"/>.</summary>
public enum EnrichColumnCellStatus
{
    Idle = 0,
    Running = 1,
    Done = 2,
    Failed = 3,
}

/// <summary>One input row in an <see cref="EnrichColumn"/> table.</summary>
public sealed record EnrichColumnRow(string Id, string Primary, string Secondary);

/// <summary>Resolved enrichment result (or failure) for a row.</summary>
public sealed record EnrichColumnResult(
    string Value,
    string? Source = null,
    string? Error = null,
    string? Activity = null);

/// <summary>
/// Table card with an AI enrichment column: one prompt runs top-to-bottom across every row with staggered
/// shimmer activity, source citations, per-row retry on failure, and inline prompt editing.
/// </summary>
public sealed partial class EnrichColumn : Component
{
    private sealed class CellState
    {
        public EnrichColumnCellStatus Status;
        public string Value = "";
        public string? Source;
        public string? Error;
        public string Activity = "Searching...";
        public int Attempts;
    }

    private static readonly IReadOnlyList<EnrichColumnRow> s_defaultRows =
    [
        new("linear", "Linear", "linear.app"),
        new("vercel", "Vercel", "vercel.com"),
        new("stripe", "Stripe", "stripe.com"),
        new("raycast", "Raycast", "raycast.com"),
        new("supabase", "Supabase", "supabase.com"),
    ];

    private static readonly Dictionary<string, (string Value, string Source, bool FailFirst)> s_defaultAnswers = new(StringComparer.Ordinal)
    {
        ["linear"] = ("Free · $8/seat", "linear.app/pricing", false),
        ["vercel"] = ("Hobby · $20/mo Pro", "vercel.com/pricing", false),
        ["stripe"] = ("2.9% + 30c / txn", "stripe.com/pricing", true),
        ["raycast"] = ("Free · $8/mo Pro", "raycast.com/pricing", false),
        ["supabase"] = ("Free · $25/mo Pro", "supabase.com/pricing", false),
    };

    private static readonly string[] s_activities =
    [
        "Fetching pricing page...",
        "Extracting plan tiers...",
        "Verifying citation...",
    ];

    private readonly State<int> _revision = new(0);
    private readonly State<bool> _isRunning = new(false);
    private readonly State<bool> _isEditing = new(false);
    private readonly State<string> _promptDraft = new("");
    private readonly Dictionary<string, CellState> _cells = new(StringComparer.Ordinal);
    private readonly Queue<string> _queue = new();
    private IDisposable? _timer;
    private string? _activePrompt;
    private bool _didAutoRun;

    /// <summary>Table title in the top bar.</summary>
    public string Title { get; set; } = "Prospects";

    /// <summary>AI column heading.</summary>
    public string ColumnName { get; set; } = "Pricing model";

    /// <summary>Prompt run for each row.</summary>
    public string Prompt { get; set; } = "Find starting price and whether a free tier exists";

    /// <summary>Model name shown in the footer.</summary>
    public string ModelName { get; set; } = "Claude Sonnet 4";

    /// <summary>Rows to display and enrich.</summary>
    public IReadOnlyList<EnrichColumnRow>? Rows { get; set; }

    /// <summary>Optional custom synchronous resolver for each row (row, prompt, attempt).</summary>
    public Func<EnrichColumnRow, string, int, EnrichColumnResult>? Enrich { get; set; }

    /// <summary>Whether the user can edit the AI column prompt inline.</summary>
    public bool IsEditable { get; set; } = true;

    /// <summary>Automatically runs the enrichment pass on mount.</summary>
    public bool AutoRun { get; set; } = true;

    /// <summary>Invoked whenever a cell transitions state.</summary>
    public Action<EnrichColumnRow, EnrichColumnCellStatus, string?>? OnCellChanged { get; set; }

    /// <summary>Invoked when a full column run finishes.</summary>
    public Action<int, int>? OnRunCompleted { get; set; }

    /// <summary>Invoked when the prompt is edited and saved.</summary>
    public Action<string>? OnPromptChanged { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (AutoRun && !_didAutoRun)
        {
            _didAutoRun = true;
            RunAll();
        }
    }

    protected override void OnUnmount() => StopRun();

    private IReadOnlyList<EnrichColumnRow> EffectiveRows => Rows is { Count: > 0 } ? Rows : s_defaultRows;

    private string EffectivePrompt => _activePrompt ?? Prompt;

    private void StopRun()
    {
        _timer?.Dispose();
        _timer = null;
        _queue.Clear();
        if (_isRunning.Peek())
        {
            _isRunning.Value = false;
        }
    }

    private void RunAll()
    {
        StopRun();
        _queue.Clear();
        var rows = EffectiveRows;
        foreach (var row in rows)
        {
            _cells[row.Id] = new CellState { Status = EnrichColumnCellStatus.Idle };
            _queue.Enqueue(row.Id);
        }
        _isRunning.Value = true;
        _revision.Value = _revision.Peek() + 1;
        PumpNext(0);
    }

    private void RetryRow(EnrichColumnRow row)
    {
        if (!_cells.TryGetValue(row.Id, out var cell))
        {
            cell = new CellState();
            _cells[row.Id] = cell;
        }
        cell.Status = EnrichColumnCellStatus.Running;
        cell.Error = null;
        cell.Activity = "Retrying lookup...";
        _revision.Value = _revision.Peek() + 1;
        OnCellChanged?.Invoke(row, cell.Status, null);

        var clock = Root?.Clock;
        if (clock is null)
        {
            SettleRow(row, cell);
            return;
        }

        _timer?.Dispose();
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(420), () =>
        {
            _timer = null;
            if (!IsMounted) return;
            SettleRow(row, cell);
        });
    }

    private void PumpNext(int stepIndex)
    {
        if (!IsMounted) return;
        if (_queue.Count == 0)
        {
            _isRunning.Value = false;
            int done = 0;
            int failed = 0;
            foreach (var r in EffectiveRows)
            {
                if (_cells.TryGetValue(r.Id, out var c))
                {
                    if (c.Status == EnrichColumnCellStatus.Done) done++;
                    else if (c.Status == EnrichColumnCellStatus.Failed) failed++;
                }
            }
            OnRunCompleted?.Invoke(done, failed);
            _revision.Value = _revision.Peek() + 1;
            return;
        }

        string id = _queue.Dequeue();
        var row = FindRow(id);
        if (row is null)
        {
            PumpNext(stepIndex);
            return;
        }

        var cell = _cells.TryGetValue(id, out var existing) ? existing : (_cells[id] = new CellState());
        cell.Status = EnrichColumnCellStatus.Running;
        cell.Activity = s_activities[stepIndex % s_activities.Length];
        _revision.Value = _revision.Peek() + 1;
        OnCellChanged?.Invoke(row, cell.Status, null);

        var clock = Root?.Clock;
        if (clock is null)
        {
            SettleRow(row, cell);
            PumpNext(stepIndex + 1);
            return;
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(360), () =>
        {
            _timer = null;
            if (!IsMounted || !_isRunning.Peek()) return;
            SettleRow(row, cell);
            PumpNext(stepIndex + 1);
        });
    }

    private void SettleRow(EnrichColumnRow row, CellState cell)
    {
        cell.Attempts++;
        EnrichColumnResult res;
        if (Enrich is not null)
        {
            res = Enrich(row, EffectivePrompt, cell.Attempts);
        }
        else if (s_defaultAnswers.TryGetValue(row.Id, out var answer))
        {
            res = answer.FailFirst && cell.Attempts == 1
                ? new EnrichColumnResult("", null, "Rate limit (429)")
                : new EnrichColumnResult(answer.Value, answer.Source);
        }
        else
        {
            res = new EnrichColumnResult("Custom enterprise plan", row.Secondary);
        }

        if (!string.IsNullOrEmpty(res.Error))
        {
            cell.Status = EnrichColumnCellStatus.Failed;
            cell.Error = res.Error;
            cell.Value = "";
            cell.Source = null;
        }
        else
        {
            cell.Status = EnrichColumnCellStatus.Done;
            cell.Value = res.Value;
            cell.Source = res.Source;
            cell.Error = null;
        }

        _revision.Value = _revision.Peek() + 1;
        OnCellChanged?.Invoke(row, cell.Status, cell.Status == EnrichColumnCellStatus.Done ? cell.Value : cell.Error);
    }

    private EnrichColumnRow? FindRow(string id)
    {
        foreach (var row in EffectiveRows)
        {
            if (string.Equals(row.Id, id, StringComparison.Ordinal)) return row;
        }
        return null;
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        bool running = _isRunning.Value;
        bool editing = _isEditing.Value;
        var rows = EffectiveRows;
        string prompt = EffectivePrompt;

        int doneCount = 0;
        int failedCount = 0;
        foreach (var row in rows)
        {
            if (_cells.TryGetValue(row.Id, out var c))
            {
                if (c.Status == EnrichColumnCellStatus.Done) doneCount++;
                else if (c.Status == EnrichColumnCellStatus.Failed) failedCount++;
            }
        }

        var runBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-pill px-3 text-xs font-medium transition-colors cursor-pointer",
                running
                    ? "border border-border bg-surface-muted text-foreground"
                    : "bg-accent text-accent-foreground"),
            OnClick = _ =>
            {
                if (running) StopRun();
                else RunAll();
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(running ? ArcIcons.Pause : (doneCount > 0 ? ArcIcons.RotateCcw : ArcIcons.Sparkles), "size-3.5 shrink-0"),
                new UIText(running ? "Stop" : (doneCount > 0 ? "Re-run" : "Run column")),
            ],
        };
        runBtn.Attributes["data-slot"] = "arc-enrich-column-run";

        var header = new Div
        {
            Class = "flex items-center justify-between gap-3 border-b border-border-subtle px-4 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Table, "size-4 shrink-0 text-muted"),
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Span
                        {
                            Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-muted tabular-nums",
                            Children = [new UIText(FormattableString.Invariant($"{rows.Count} rows"))],
                        },
                    ],
                },
                runBtn,
            ],
        };

        // AI Column Header / Prompt Bar
        var colHeaderChildren = new NodeList();
        if (editing)
        {
            var promptInput = new UIInput
            {
                Value = _promptDraft.Value,
                Placeholder = "Describe what to extract for each row...",
                Class = "min-w-0 flex-1 rounded-control border border-border bg-background px-2.5 py-1 text-xs text-foreground outline-none",
                OnInput = e => _promptDraft.Value = e.Value,
                OnSubmit = _ =>
                {
                    string next = _promptDraft.Peek().Trim();
                    if (next.Length > 0)
                    {
                        _activePrompt = next;
                        OnPromptChanged?.Invoke(next);
                    }
                    _isEditing.Value = false;
                    RunAll();
                },
            };
            promptInput.Attributes["data-slot"] = "arc-enrich-column-prompt-input";

            var saveBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center rounded-pill bg-accent px-2.5 text-xs font-medium text-accent-foreground cursor-pointer",
                OnClick = _ =>
                {
                    string next = _promptDraft.Peek().Trim();
                    if (next.Length > 0)
                    {
                        _activePrompt = next;
                        OnPromptChanged?.Invoke(next);
                    }
                    _isEditing.Value = false;
                    RunAll();
                },
                Children = [new UIText("Save & run")],
            };
            colHeaderChildren.Add(new Div
            {
                Class = "flex w-full items-center gap-2",
                Children = [promptInput, saveBtn],
            });
        }
        else
        {
            var editBtn = new UIButton
            {
                Class = "inline-flex h-6 items-center gap-1 rounded-pill border border-border-subtle bg-surface px-2 text-[11px] text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _promptDraft.Value = prompt;
                    _isEditing.Value = true;
                },
                Children = [new UIText("Edit prompt")],
            };
            editBtn.Attributes["data-slot"] = "arc-enrich-column-edit";

            colHeaderChildren.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 w-full",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-1.5",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0 text-accent"),
                            new UIText(ColumnName) { Class = "text-xs font-semibold text-foreground shrink-0" },
                            new UIText("·") { Class = "text-xs text-muted" },
                            new UIText(prompt) { Class = "truncate text-xs text-muted" },
                        ],
                    },
                    IsEditable ? editBtn : new Span(),
                ],
            });
        }

        var promptBar = new Div
        {
            Class = "border-b border-border-subtle bg-surface-muted/60 px-4 py-2",
            Children = colHeaderChildren,
        };

        // Rows
        var rowNodes = new NodeList();
        foreach (var row in rows)
        {
            var cell = _cells.TryGetValue(row.Id, out var c) ? c : new CellState();
            Node rightContent;
            switch (cell.Status)
            {
                case EnrichColumnCellStatus.Running:
                    rightContent = new Div
                    {
                        Class = "flex items-center gap-1.5 text-xs text-accent arc-ai-pulse",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0"),
                            new UIText(cell.Activity),
                        ],
                    };
                    break;
                case EnrichColumnCellStatus.Done:
                    var doneItems = new NodeList
                    {
                        new UIText(cell.Value) { Class = "text-xs font-medium text-foreground" },
                    };
                    if (!string.IsNullOrEmpty(cell.Source))
                    {
                        doneItems.Add(new UIText(cell.Source) { Class = "text-[11px] text-muted" });
                    }
                    rightContent = new Div { Class = "flex flex-col items-end gap-0.5", Children = doneItems };
                    break;
                case EnrichColumnCellStatus.Failed:
                    var retryBtn = new UIButton
                    {
                        Class = "inline-flex h-6 items-center gap-1 rounded-pill border border-danger/30 bg-danger-subtle px-2 text-[11px] font-medium text-danger cursor-pointer",
                        OnClick = _ => RetryRow(row),
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 shrink-0"),
                            new UIText("Retry"),
                        ],
                    };
                    retryBtn.Attributes["data-slot"] = "arc-enrich-column-retry";
                    rightContent = new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new UIText(cell.Error ?? "Failed") { Class = "text-xs text-danger" },
                            retryBtn,
                        ],
                    };
                    break;
                default:
                    rightContent = new UIText("Pending") { Class = "text-xs text-muted" };
                    break;
            }

            var rowNode = new Div
            {
                Class = "flex items-center justify-between gap-4 border-b border-border-subtle/60 px-4 py-2.5 last:border-b-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 flex-col",
                        Children =
                        [
                            new UIText(row.Primary) { Class = "text-sm font-medium text-foreground" },
                            new UIText(row.Secondary) { Class = "text-xs text-muted" },
                        ],
                    },
                    rightContent,
                ],
            };
            rowNode.Attributes["data-slot"] = "arc-enrich-column-row";
            rowNodes.Add(rowNode);
        }

        string footerSummary = failedCount > 0
            ? FormattableString.Invariant($"{doneCount}/{rows.Count} enriched · {failedCount} failed")
            : FormattableString.Invariant($"{doneCount}/{rows.Count} enriched");

        var footer = new Div
        {
            Class = "flex items-center justify-between border-t border-border-subtle bg-surface-muted/40 px-4 py-2 text-[11px] text-muted",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Cpu, "size-3.5 shrink-0"),
                        new UIText(ModelName),
                    ],
                },
                new UIText(footerSummary) { Class = "tabular-nums" },
            ],
        };

        var root = new Div
        {
            Children =
            [
                header,
                promptBar,
                new Div { Class = "flex flex-col", Children = rowNodes },
                footer,
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-enrich-column",
            "flex w-full max-w-2xl flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }
}
