using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special.Ai;

/// <summary>Category filter tab for <see cref="StarterPrompts"/>.</summary>
public sealed record StarterPromptCategory(string Id, string Label);

/// <summary>One suggested starter prompt card inside <see cref="StarterPrompts"/>.</summary>
public sealed record StarterPrompt(
    string Id,
    string Category,
    string Title,
    string Prompt,
    string? Description = null,
    string? AppName = null);

/// <summary>
/// Empty-state AI launcher with greeting, category filter tabs, shuffleable starter prompt cards,
/// and an integrated prompt composer with simulated or callback-driven submission.
/// </summary>
public sealed partial class StarterPrompts : Component
{
    private static readonly StarterPromptCategory[] s_defaultCategories =
    [
        new("all", "All"),
        new("write", "Write"),
        new("code", "Code"),
        new("analyze", "Analyze"),
    ];

    private static readonly StarterPrompt[] s_defaultPrompts =
    [
        new("p-1", "write", "Draft release notes", "Draft concise release notes highlighting streaming improvements and zero-allocation path drawing.", "Summarize shipped PRs into a crisp changelog", "Docs"),
        new("p-2", "code", "Audit async cancellation", "Inspect our HTTP client pipeline for missing CancellationToken propagation and suggest minimal fixes.", "Find uncancelled tasks and dangling timers", "Repository"),
        new("p-3", "analyze", "Compare Q3 latency cohorts", "Break down p50, p95, and p99 edge latencies by region and call out the top two regressions.", "Spot regional anomalies in edge telemetry", "Telemetry"),
        new("p-4", "write", "Reply to enterprise inquiry", "Write a warm, direct reply answering security compliance questions and offering a 20-minute walkthrough.", "Answer SOC 2 and deployment questions", "Mail"),
        new("p-5", "code", "Generate unit test matrix", "Generate xUnit v3 test cases covering boundary inputs, null states, and reduced-motion fallbacks.", "Cover edge cases and invariant formatting", "Repository"),
        new("p-6", "analyze", "Synthesize user interviews", "Cluster the last 8 onboarding call transcripts into top friction themes with direct quotes.", "Extract recurring onboarding blockers", "Docs"),
    ];

    private readonly State<string> _category = new("all");
    private readonly State<int> _shuffleOffset = new(0);
    private readonly State<string> _composerText = new("");
    private readonly State<bool> _sending = new(false);
    private readonly State<string?> _statusBanner = new((string?)null);
    private IDisposable? _timer;

    public string Greeting { get; set; } = "What would you like to work on?";
    public string Description { get; set; } = "Pick a starter below or write your own instruction.";
    public IReadOnlyList<StarterPromptCategory>? Categories { get; set; }
    public IReadOnlyList<StarterPrompt>? Prompts { get; set; }
    public int VisibleCount { get; set; } = 4;
    public bool ShowsComposer { get; set; } = true;
    public string Placeholder { get; set; } = "Ask anything...";
    public Action<StarterPrompt>? OnPromptSelected { get; set; }
    public Action<string>? OnSubmit { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var categories = Categories ?? s_defaultCategories;
        var prompts = Prompts ?? s_defaultPrompts;
        string activeCat = _category.Value;
        int offset = _shuffleOffset.Value;
        string text = _composerText.Value;
        bool sending = _sending.Value;
        string? banner = _statusBanner.Value;

        var filtered = new List<StarterPrompt>(prompts.Count);
        for (int i = 0; i < prompts.Count; i++)
        {
            if (string.Equals(activeCat, "all", StringComparison.OrdinalIgnoreCase)
                || string.Equals(prompts[i].Category, activeCat, StringComparison.OrdinalIgnoreCase))
            {
                filtered.Add(prompts[i]);
            }
        }

        int count = Math.Min(Math.Max(1, VisibleCount), filtered.Count);

        var tabsRow = new Div { Class = "flex flex-wrap items-center justify-between gap-2" };
        var tabs = new Div { Class = "flex flex-wrap items-center gap-1" };
        tabs.Attributes["data-slot"] = "arc-starter-prompts-tabs";
        for (int i = 0; i < categories.Count; i++)
        {
            var cat = categories[i];
            bool active = string.Equals(cat.Id, activeCat, StringComparison.OrdinalIgnoreCase);
            var tabBtn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "rounded-pill px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer",
                    active ? "bg-accent-subtle text-accent" : "text-muted hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _category.Value = cat.Id;
                    _shuffleOffset.Value = 0;
                },
                Children = [new UIText(cat.Label)],
            };
            tabBtn.Attributes["type"] = "button";
            tabBtn.Attributes["aria-pressed"] = active ? "true" : "false";
            tabs.Children.Add(tabBtn);
        }

        var shuffleBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control border border-border-subtle bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _shuffleOffset.Value = _shuffleOffset.Peek() + 1,
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.RefreshCw, "size-3 shrink-0"), new UIText("Shuffle")],
        };
        shuffleBtn.Attributes["type"] = "button";
        shuffleBtn.Attributes["data-slot"] = "arc-starter-prompts-shuffle";

        tabsRow.Children.Add(tabs);
        tabsRow.Children.Add(shuffleBtn);

        var grid = new Div { Class = "grid grid-cols-1 gap-2 sm:grid-cols-2" };
        grid.Attributes["data-slot"] = "arc-starter-prompts-grid";
        for (int i = 0; i < count; i++)
        {
            var item = filtered[(i + offset) % filtered.Count];
            var icon = CategoryIcon(item.Category);
            var card = new UIButton
            {
                Class = "flex flex-col items-start gap-1.5 rounded-control border border-border-subtle bg-surface-muted/40 p-3 text-left hover:border-accent/60 hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ =>
                {
                    _composerText.Value = item.Prompt;
                    _statusBanner.Value = null;
                    OnPromptSelected?.Invoke(item);
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "inline-flex items-center gap-1.5 text-xs font-medium text-foreground",
                                Children =
                                [
                                    ArcSpecialAiParts.Glyph(icon, "size-3.5 shrink-0 text-accent"),
                                    new UIText(item.Title),
                                ],
                            },
                            new UIText(item.AppName ?? "") { Class = "text-[10px] font-medium text-muted shrink-0" },
                        ],
                    },
                    new UIText(item.Description ?? item.Prompt) { Class = "line-clamp-2 text-[11px] leading-relaxed text-muted" },
                ],
            };
            card.Attributes["type"] = "button";
            card.Attributes["data-slot"] = "arc-starter-prompts-card";
            grid.Children.Add(card);
        }

        var children = new NodeList(5)
        {
            new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-4 shrink-0 text-accent"),
                            new UIText(Greeting) { Class = "text-base font-semibold text-foreground" },
                        ],
                    },
                    new UIText(Description) { Class = "text-xs text-muted" },
                ],
            },
            tabsRow,
            grid,
        };

        if (ShowsComposer)
        {
            var input = new UIInput
            {
                Value = text,
                Placeholder = Placeholder,
                Class = "flex-1 min-w-0 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
                OnInput = e => _composerText.Value = e.Value,
                OnSubmit = _ => SubmitPrompt(),
            };
            input.Attributes["data-slot"] = "arc-starter-prompts-input";

            var sendBtn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex items-center gap-1 rounded-control px-3 py-1.5 text-xs font-medium transition-colors cursor-pointer shrink-0",
                    sending
                        ? "bg-danger-subtle text-danger"
                        : "bg-accent text-accent-foreground hover:bg-accent-strong"),
                OnClick = _ =>
                {
                    if (sending) CancelSend();
                    else SubmitPrompt();
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(sending ? ArcIcons.X : ArcIcons.Send, "size-3.5 shrink-0"),
                    new UIText(sending ? "Stop" : "Send"),
                ],
            };
            sendBtn.Attributes["type"] = "button";
            sendBtn.Attributes["data-slot"] = "arc-starter-prompts-send";

            children.Add(new Div
            {
                Class = "flex items-center gap-2 rounded-control border border-border bg-surface pl-3 pr-1.5 py-1.5 focus-within:border-accent",
                Children = [input, sendBtn],
            });
        }

        if (!string.IsNullOrEmpty(banner))
        {
            children.Add(new Div
            {
                Class = "flex items-center gap-1.5 text-[11px] font-medium text-success",
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-3.5 shrink-0"), new UIText(banner)],
            });
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-starter-prompts",
            "flex w-full max-w-[560px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void SubmitPrompt()
    {
        string trimmed = _composerText.Peek().Trim();
        if (trimmed.Length == 0) return;

        OnSubmit?.Invoke(trimmed);
        _sending.Value = true;
        _statusBanner.Value = null;
        _timer?.Dispose();

        var clock = Root?.Clock;
        if (clock is null)
        {
            _sending.Value = false;
            _composerText.Value = "";
            _statusBanner.Value = "Prompt sent";
            return;
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(550), () =>
        {
            _sending.Value = false;
            _composerText.Value = "";
            _statusBanner.Value = "Prompt sent";
            _timer = null;
        });
    }

    private void CancelSend()
    {
        _timer?.Dispose();
        _timer = null;
        _sending.Value = false;
        _statusBanner.Value = "Stopped";
    }

    private static AwAUI.Svg.SvgDocument CategoryIcon(string category) => category switch
    {
        "code" => ArcIcons.Terminal,
        "analyze" => ArcIcons.ChartLine,
        "write" => ArcIcons.PenLine,
        _ => ArcIcons.Lightbulb,
    };
}
