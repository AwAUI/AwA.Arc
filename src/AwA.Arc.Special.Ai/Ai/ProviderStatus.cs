using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Health state of an upstream AI provider or historical day.</summary>
public enum ProviderStatusHealth
{
    Operational = 0,
    Degraded = 1,
    Outage = 2,
}

/// <summary>Lifecycle stage of an incident update.</summary>
public enum ProviderStatusStage
{
    Investigating = 0,
    Identified = 1,
    Monitoring = 2,
    Resolved = 3,
}

/// <summary>Single day entry in a 30-day uptime bar.</summary>
public sealed record ProviderStatusDay(string DateLabel, double Uptime, ProviderStatusHealth Health);

/// <summary>Timestamped incident timeline entry.</summary>
public sealed record ProviderStatusUpdate(ProviderStatusStage Stage, string AtText, string Message);

/// <summary>Active or recently resolved provider incident.</summary>
public sealed record ProviderStatusIncident(
    string Id,
    string Title,
    IReadOnlyList<ProviderStatusUpdate> Updates);

/// <summary>One upstream AI provider row in <see cref="ProviderStatus"/>.</summary>
public sealed record ProviderStatusItem(
    string Id,
    string Name,
    string Detail,
    ProviderStatusHealth Health,
    double? LatencyMs,
    IReadOnlyList<ProviderStatusDay> Days,
    ProviderStatusIncident? Incident = null);

/// <summary>
/// Upstream AI provider status dashboard with aggregate health summary, manual refresh with checking state,
/// tabular median latency, custom 30-day vector uptime bars, and expandable incident update timelines.
/// </summary>
public sealed partial class ProviderStatus : Component
{
    private static readonly IReadOnlyList<ProviderStatusItem> s_defaultProviders = BuildDefaultProviders();

    private readonly State<string?> _expandedId = new("openai");
    private readonly State<bool> _isChecking = new(false);
    private readonly State<string> _lastChecked = new("Just now");
    private IDisposable? _timer;
    private bool _synced;

    /// <summary>Card heading.</summary>
    public string Title { get; set; } = "AI Provider Status";

    /// <summary>Providers to render; defaults to 4 realistic providers with 30-day histories.</summary>
    public IReadOnlyList<ProviderStatusItem>? Providers { get; set; }

    /// <summary>Initially expanded incident provider id.</summary>
    public string? ExpandedId { get; set; }

    /// <summary>Invoked when a provider incident drawer opens or closes.</summary>
    public Action<string?>? OnExpandedChanged { get; set; }

    /// <summary>Invoked when the user clicks Refresh.</summary>
    public Action? OnRefresh { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private static IReadOnlyList<ProviderStatusItem> BuildDefaultProviders()
    {
        return
        [
            new(
                "anthropic",
                "Anthropic",
                "Claude Sonnet 4 · Opus 4",
                ProviderStatusHealth.Operational,
                318,
                MakeDays(30, degradedDay: -1, outageDay: -1)),
            new(
                "openai",
                "OpenAI",
                "GPT-4.1 · GPT-4o mini",
                ProviderStatusHealth.Degraded,
                1_420,
                MakeDays(30, degradedDay: 29, outageDay: 14),
                new ProviderStatusIncident(
                    "inc-oai-29",
                    "Elevated streaming latency on Responses API",
                    [
                        new(ProviderStatusStage.Monitoring, "14:22 UTC", "Traffic shifted to secondary us-east inference clusters; p95 latency trending down."),
                        new(ProviderStatusStage.Identified, "13:58 UTC", "Root cause isolated to a gateway connection pool regression in region us-east-1."),
                        new(ProviderStatusStage.Investigating, "13:41 UTC", "Investigating reports of elevated time-to-first-token on streaming completions."),
                    ])),
            new(
                "google",
                "Google AI",
                "Gemini 2.5 Pro · Flash",
                ProviderStatusHealth.Operational,
                274,
                MakeDays(30, degradedDay: 19, outageDay: -1)),
            new(
                "groq",
                "Groq",
                "Llama 3.3 70B · Whisper v3",
                ProviderStatusHealth.Operational,
                112,
                MakeDays(30, degradedDay: -1, outageDay: -1)),
        ];
    }

    private static IReadOnlyList<ProviderStatusDay> MakeDays(int count, int degradedDay, int outageDay)
    {
        var list = new List<ProviderStatusDay>(count);
        for (int i = 0; i < count; i++)
        {
            var h = i == outageDay
                ? ProviderStatusHealth.Outage
                : (i == degradedDay ? ProviderStatusHealth.Degraded : ProviderStatusHealth.Operational);
            double up = h == ProviderStatusHealth.Outage ? 98.4 : (h == ProviderStatusHealth.Degraded ? 99.6 : 100.0);
            list.Add(new ProviderStatusDay(FormattableString.Invariant($"Day {i + 1}"), up, h));
        }
        return list;
    }

    private static string FormatLatency(double? ms)
    {
        if (!ms.HasValue) return "—";
        if (ms.Value >= 1000.0) return FormattableString.Invariant($"{ms.Value / 1000.0:0.00} s");
        return FormattableString.Invariant($"{ms.Value:0} ms");
    }

    private void TriggerRefresh()
    {
        OnRefresh?.Invoke();
        _timer?.Dispose();
        _timer = null;
        _isChecking.Value = true;
        if (Root?.Clock is not { } clock)
        {
            _isChecking.Value = false;
            _lastChecked.Value = "Checked just now";
            return;
        }
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(550), () =>
        {
            _timer = null;
            if (!IsMounted) return;
            _isChecking.Value = false;
            _lastChecked.Value = "Checked just now";
        });
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var providers = Providers is { Count: > 0 } ? Providers : s_defaultProviders;

        if (!_synced)
        {
            _synced = true;
            if (ExpandedId is not null) _expandedId.Value = ExpandedId;
        }

        string? expandedId = _expandedId.Value;
        bool checking = _isChecking.Value;
        string checkedLabel = _lastChecked.Value;

        int degraded = 0;
        int outage = 0;
        for (int i = 0; i < providers.Count; i++)
        {
            if (providers[i].Health == ProviderStatusHealth.Degraded) degraded++;
            else if (providers[i].Health == ProviderStatusHealth.Outage) outage++;
        }

        string summaryText = outage > 0
            ? FormattableString.Invariant($"{outage} provider outage")
            : degraded > 0
                ? FormattableString.Invariant($"{degraded} provider degraded")
                : "All systems operational";
        string summaryDot = outage > 0 ? "bg-danger" : degraded > 0 ? "bg-warning" : "bg-success";

        var refreshBtn = new UIButton
        {
            Disabled = checking,
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground disabled:opacity-50 cursor-pointer",
            OnClick = _ => TriggerRefresh(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RefreshCw, "size-3 shrink-0"),
                new UIText(checking ? "Checking..." : "Refresh"),
            ],
        };
        refreshBtn.Attributes["data-slot"] = "arc-provider-status-refresh";

        Color okColor = tokens.Success;
        Color warnColor = tokens.Warning;
        Color errColor = tokens.Danger;

        var rows = new NodeList();
        foreach (var item in providers)
        {
            bool hasIncident = item.Incident is not null;
            bool isOpen = hasIncident && string.Equals(expandedId, item.Id, StringComparison.Ordinal);

            var days = item.Days;
            var uptimeBar = new PaintSurface((dc, rect) =>
            {
                int n = Math.Max(1, days.Count);
                float gap = 2f;
                float barW = Math.Max(2f, (rect.Width - gap * (n - 1)) / n);
                for (int i = 0; i < n; i++)
                {
                    Color c = days[i].Health switch
                    {
                        ProviderStatusHealth.Outage => errColor,
                        ProviderStatusHealth.Degraded => warnColor,
                        _ => okColor,
                    };
                    float h = days[i].Health == ProviderStatusHealth.Operational ? rect.Height : rect.Height * 0.72f;
                    float y = rect.Height - h;
                    dc.FillRoundRect(new RoundRect(new Rect(i * (barW + gap), y, barW, h), barW * 0.45f), c);
                }
            })
            {
                Width = 118f,
                Height = 18f,
                Class = "shrink-0",
            };
            uptimeBar.Attributes["data-slot"] = "arc-provider-status-uptime";

            string healthText = item.Health switch
            {
                ProviderStatusHealth.Outage => "Outage",
                ProviderStatusHealth.Degraded => "Degraded",
                _ => "Operational",
            };
            string healthClass = item.Health switch
            {
                ProviderStatusHealth.Outage => "text-danger",
                ProviderStatusHealth.Degraded => "text-warning",
                _ => "text-success",
            };
            var healthIcon = item.Health switch
            {
                ProviderStatusHealth.Outage => ArcIcons.CircleX,
                ProviderStatusHealth.Degraded => ArcIcons.CircleAlert,
                _ => ArcIcons.CircleCheck,
            };

            var mainRow = new UIButton
            {
                Disabled = !hasIncident,
                Class = ArcSpecialAiParts.Cn(
                    "flex w-full flex-wrap items-center justify-between gap-3 py-3 text-left",
                    hasIncident ? "cursor-pointer hover:bg-surface-muted/40 rounded-control px-2 -mx-2" : "cursor-default"),
                OnClick = _ =>
                {
                    if (!hasIncident) return;
                    string? next = isOpen ? null : item.Id;
                    _expandedId.Value = next;
                    OnExpandedChanged?.Invoke(next);
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            new Span
                            {
                                Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-control bg-surface-muted text-xs font-bold text-foreground",
                                Children = [new UIText(item.Name.Substring(0, 1).ToUpperInvariant())],
                            },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-1.5",
                                        Children =
                                        [
                                            new UIText(item.Name) { Class = "text-xs font-semibold text-foreground" },
                                            hasIncident
                                                ? ArcSpecialAiParts.Glyph(isOpen ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3 shrink-0 text-muted")
                                                : new Span(),
                                        ],
                                    },
                                    new UIText(item.Detail) { Class = "truncate text-[11px] text-muted" },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = ArcSpecialAiParts.Cn("inline-flex items-center gap-1 text-xs font-medium", healthClass),
                                Children =
                                [
                                    ArcSpecialAiParts.Glyph(healthIcon, "size-3.5 shrink-0"),
                                    new UIText(healthText),
                                ],
                            },
                            new UIText(FormatLatency(item.LatencyMs)) { Class = "w-14 text-right font-mono text-xs text-secondary tabular-nums" },
                            uptimeBar,
                        ],
                    },
                ],
            };
            mainRow.Attributes["data-slot"] = "arc-provider-status-row";

            var containerChildren = new NodeList { mainRow };
            if (isOpen && item.Incident is { } inc)
            {
                var updateNodes = new NodeList();
                foreach (var u in inc.Updates)
                {
                    updateNodes.Add(new Div
                    {
                        Class = "flex flex-col gap-0.5 border-l-2 border-warning/50 pl-2.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 text-[11px]",
                                Children =
                                [
                                    new UIText(u.Stage.ToString()) { Class = "font-semibold text-foreground" },
                                    new UIText(u.AtText) { Class = "font-mono text-muted tabular-nums" },
                                ],
                            },
                            new UIText(u.Message) { Class = "text-xs text-secondary leading-relaxed" },
                        ],
                    });
                }

                var panel = new Div
                {
                    Class = "mb-2 flex flex-col gap-2 rounded-panel border border-warning/30 bg-warning-subtle/40 p-3",
                    Children =
                    [
                        new UIText(inc.Title) { Class = "text-xs font-semibold text-foreground" },
                        new Div { Class = "flex flex-col gap-2", Children = updateNodes },
                    ],
                };
                panel.Attributes["data-slot"] = "arc-provider-status-incident";
                containerChildren.Add(panel);
            }

            rows.Add(new Div
            {
                Class = "flex flex-col border-b border-border-subtle/70 last:border-b-0",
                Children = containerChildren,
            });
        }

        var root = new Div
        {
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle pb-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        new Span { Class = ArcSpecialAiParts.Cn("size-2.5 rounded-pill", summaryDot) },
                                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                                    ],
                                },
                                new UIText(FormattableString.Invariant($"{summaryText} · 30-day history · {checkedLabel}"))
                                {
                                    Class = "text-xs text-muted",
                                },
                            ],
                        },
                        refreshBtn,
                    ],
                },
                new Div { Class = "flex flex-col", Children = rows },
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-provider-status",
            "flex w-full max-w-2xl flex-col gap-1 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }
}
