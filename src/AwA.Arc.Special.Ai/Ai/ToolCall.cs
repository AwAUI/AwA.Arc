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

/// <summary>Execution state of a <see cref="ToolCall"/> row.</summary>
public enum ToolCallStatus
{
    Running,
    Success,
    Error,
    Approval,
    Denied,
}

/// <summary>Key-value input parameter displayed in <see cref="ToolCall"/>.</summary>
public sealed record ToolCallArgument(string Key, string Value);

/// <summary>Metadata and payload for a single agent tool invocation.</summary>
public sealed record ToolCallItem(
    string Id,
    string ToolName,
    string Title,
    ToolCallStatus Status,
    IReadOnlyList<ToolCallArgument> Arguments,
    string? Summary = null,
    string? Message = null,
    string? Output = null,
    int? DurationMs = null);

/// <summary>
/// Expandable agent tool-call card supporting running, success, error, approval, and denied states,
/// with monospace input parameters, structured output preview, and Allow/Deny/Retry actions.
/// </summary>
public sealed partial class ToolCall : Component
{
    private static readonly ToolCallItem s_defaultItem = new(
        "tc-1",
        "finance_tickets",
        "Post monthly close summary to #finance-ops",
        ToolCallStatus.Approval,
        [
            new("channel", "#finance-ops"),
            new("period", "2026-10"),
            new("include_deltas", "true"),
        ],
        "4 reconciled items",
        "This tool will post a message visible to 18 workspace members.",
        "{ \"posted\": true, \"channel\": \"#finance-ops\", \"items\": 4, \"delta_usd\": 0 }",
        640);

    private readonly State<bool?> _expanded = new((bool?)null);
    private readonly State<ToolCallStatus?> _overrideStatus = new((ToolCallStatus?)null);
    private IDisposable? _timer;

    public ToolCallItem? Item { get; set; }
    public bool DefaultExpanded { get; set; } = true;
    public Action<ToolCallItem>? OnApprove { get; set; }
    public Action<ToolCallItem>? OnDeny { get; set; }
    public Action<ToolCallItem>? OnRetry { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var item = Item ?? s_defaultItem;
        var status = _overrideStatus.Value ?? item.Status;
        bool expanded = _expanded.Value ?? DefaultExpanded;

        (AwAUI.Svg.SvgDocument statusIcon, string iconClass, string borderClass, string badgeText) = status switch
        {
            ToolCallStatus.Running => (ArcIcons.Activity, "text-accent arc-ai-pulse", "border-accent/60", "Running"),
            ToolCallStatus.Success => (ArcIcons.CircleCheck, "text-success", "border-border", item.DurationMs.HasValue ? FormatDuration(item.DurationMs.Value) : "Done"),
            ToolCallStatus.Error => (ArcIcons.CircleAlert, "text-danger", "border-danger/60", "Failed"),
            ToolCallStatus.Approval => (ArcIcons.Wrench, "text-accent", "border-accent", "Needs approval"),
            _ => (ArcIcons.X, "text-muted", "border-border-subtle", "Denied"),
        };

        var headerBtn = new UIButton
        {
            Class = "flex w-full items-center justify-between gap-2.5 text-left cursor-pointer",
            OnClick = _ => _expanded.Value = !(_expanded.Peek() ?? DefaultExpanded),
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(statusIcon, ArcSpecialAiParts.Cn("size-4 shrink-0", iconClass)),
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(item.Title) { Class = "truncate text-xs font-semibold text-foreground" },
                                new UIText(item.ToolName + (string.IsNullOrEmpty(item.Summary) ? "" : " · " + item.Summary))
                                {
                                    Class = "truncate text-[11px] font-mono text-muted",
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 shrink-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[10px] font-medium tabular-nums text-secondary",
                            Children = [new UIText(badgeText)],
                        },
                        ArcSpecialAiParts.Glyph(expanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3.5 text-muted"),
                    ],
                },
            ],
        };
        headerBtn.Attributes["type"] = "button";
        headerBtn.Attributes["aria-expanded"] = expanded ? "true" : "false";
        headerBtn.Attributes["data-slot"] = "arc-tool-call-header";

        var children = new NodeList(4) { headerBtn };

        if ((status == ToolCallStatus.Approval || status == ToolCallStatus.Error) && !string.IsNullOrEmpty(item.Message))
        {
            children.Add(new UIText(item.Message)
            {
                Class = ArcSpecialAiParts.Cn(
                    "text-[11px] leading-relaxed",
                    status == ToolCallStatus.Error ? "text-danger" : "text-secondary"),
            });
        }

        if (status == ToolCallStatus.Approval)
        {
            var denyBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _overrideStatus.Value = ToolCallStatus.Denied;
                    OnDeny?.Invoke(item);
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3"), new UIText("Deny")],
            };
            denyBtn.Attributes["type"] = "button";
            denyBtn.Attributes["data-slot"] = "arc-tool-call-deny";

            var allowBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control bg-accent px-3 py-1 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer",
                OnClick = _ => RunApproved(item),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3"), new UIText("Allow")],
            };
            allowBtn.Attributes["type"] = "button";
            allowBtn.Attributes["data-slot"] = "arc-tool-call-approve";

            children.Add(new Div { Class = "flex items-center justify-end gap-1.5", Children = [denyBtn, allowBtn] });
        }
        else if (status == ToolCallStatus.Error)
        {
            var retryBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 self-end rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    RunApproved(item);
                    OnRetry?.Invoke(item);
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RefreshCw, "size-3"), new UIText("Retry")],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-tool-call-retry";
            children.Add(retryBtn);
        }

        if (expanded)
        {
            var details = new Div
            {
                Class = "flex flex-col gap-2 border-t border-border-subtle pt-2.5",
            };
            details.Attributes["data-slot"] = "arc-tool-call-body";

            if (item.Arguments.Count > 0)
            {
                var argList = new Div { Class = "flex flex-col gap-1 rounded-control bg-surface-muted/50 p-2.5 font-mono text-[11px]" };
                argList.Children.Add(new UIText("INPUT") { Class = "text-[10px] font-semibold tracking-wide text-muted mb-0.5" });
                for (int i = 0; i < item.Arguments.Count; i++)
                {
                    var arg = item.Arguments[i];
                    argList.Children.Add(new Div
                    {
                        Class = "flex items-baseline gap-2",
                        Children =
                        [
                            new UIText(arg.Key + ":") { Class = "text-muted shrink-0" },
                            new UIText(arg.Value) { Class = "text-foreground break-all" },
                        ],
                    });
                }
                details.Children.Add(argList);
            }

            if (status == ToolCallStatus.Success && !string.IsNullOrEmpty(item.Output))
            {
                details.Children.Add(new Div
                {
                    Class = "flex flex-col gap-1 rounded-control bg-surface-muted/50 p-2.5 font-mono text-[11px]",
                    Children =
                    [
                        new UIText("OUTPUT") { Class = "text-[10px] font-semibold tracking-wide text-muted" },
                        new UIText(item.Output) { Class = "text-secondary break-all" },
                    ],
                });
            }

            children.Add(details);
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-tool-call",
            ArcSpecialAiParts.Cn("flex w-full max-w-[480px] flex-col gap-2.5 rounded-panel border bg-surface p-3.5 shadow-resting", borderClass),
            Class,
            Rest);
    }

    private void RunApproved(ToolCallItem item)
    {
        OnApprove?.Invoke(item);
        _overrideStatus.Value = ToolCallStatus.Running;
        _timer?.Dispose();
        var clock = Root?.Clock;
        if (clock is null)
        {
            _overrideStatus.Value = ToolCallStatus.Success;
            return;
        }
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(650), () =>
        {
            _overrideStatus.Value = ToolCallStatus.Success;
            _timer = null;
        });
    }

    private static string FormatDuration(int ms) => ms >= 1000
        ? FormattableString.Invariant($"{ms / 1000.0:0.0}s")
        : FormattableString.Invariant($"{ms}ms");
}
