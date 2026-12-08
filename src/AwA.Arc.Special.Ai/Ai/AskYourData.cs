using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Visualization mode of an <see cref="AskYourData"/> answer.</summary>
public enum AskYourDataChartKind
{
    Bar,
    Line,
    Table,
}

/// <summary>Execution stage of an <see cref="AskYourData"/> query.</summary>
public enum AskYourDataStage
{
    Idle,
    Writing,
    Running,
    Done,
    Empty,
    Error,
}

/// <summary>One data series charted inside <see cref="AskYourData"/>.</summary>
public sealed record AskYourDataSeries(
    string Id,
    string Label,
    IReadOnlyList<double> Values,
    Color? Color = null);

/// <summary>Structured analytics result returned for a natural-language question.</summary>
public sealed record AskYourDataResult(
    string Title,
    string? Subtitle,
    IReadOnlyList<string> Categories,
    IReadOnlyList<AskYourDataSeries> Series,
    string Sql,
    string Insight);

/// <summary>
/// Natural-language database analytics card: ask a question, inspect generated SQL, switch between
/// interactive vector Bar chart, Line chart, and tabular views, and read the synthesized AI insight.
/// </summary>
public sealed partial class AskYourData : Component
{
    private static readonly TimeSpan QueryDelay = TimeSpan.FromMilliseconds(550);

    private static readonly string[] s_defaultSuggestions =
    [
        "Weekly signups by plan",
        "Monthly expansion MRR by region",
        "API error rate over last 6 weeks",
    ];

    private static readonly AskYourDataResult s_defaultResult = new(
        "Weekly signups by plan",
        "PostgreSQL · 6 weeks · 2,140 total signups · 184ms",
        ["W1", "W2", "W3", "W4", "W5", "W6"],
        [
            new("pro", "Pro", [180, 215, 240, 265, 310, 345]),
            new("team", "Team", [72, 84, 96, 112, 128, 152]),
        ],
        "SELECT date_trunc('week', created_at) AS week,\n       plan,\n       count(*) AS signups\nFROM workspaces\nWHERE created_at >= now() - interval '6 weeks'\nGROUP BY 1, 2 ORDER BY 1;",
        "Pro signups grew +91% over six weeks while Team conversions accelerated in W5–W6 after the SSO release.");

    private readonly State<string> _question = new("Weekly signups by plan");
    private readonly State<AskYourDataStage> _stage = new(AskYourDataStage.Done);
    private readonly State<AskYourDataChartKind> _chart = new(AskYourDataChartKind.Bar);
    private readonly State<bool> _sqlOpen = new(false);
    private readonly State<AskYourDataResult> _result = new(s_defaultResult);

    private IDisposable? _timer;

    public string SourceName { get; set; } = "analytics";
    public string Dialect { get; set; } = "PostgreSQL";
    public IReadOnlyList<string>? Suggestions { get; set; }
    public AskYourDataResult? InitialResult { get; set; }
    public Func<string, AskYourDataResult>? QueryHandler { get; set; }
    public Action<AskYourDataResult>? OnResultReady { get; set; }
    public Action<AskYourDataChartKind>? OnChartChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void RunQuestion(string q)
    {
        string trimmed = q.Trim();
        if (trimmed.Length == 0) return;

        StopTimer();
        _question.Value = trimmed;
        _stage.Value = AskYourDataStage.Writing;

        var computed = QueryHandler?.Invoke(trimmed) ?? BuildSampleResult(trimmed);
        if (Root?.Clock is not { } clock)
        {
            _result.Value = computed;
            _stage.Value = AskYourDataStage.Done;
            OnResultReady?.Invoke(computed);
            return;
        }

        _timer = clock.Schedule(QueryDelay, () =>
        {
            _timer = null;
            if (!IsMounted) return;
            _stage.Value = AskYourDataStage.Running;
            _timer = clock.Schedule(QueryDelay, () =>
            {
                _timer = null;
                if (!IsMounted) return;
                _result.Value = computed;
                _stage.Value = AskYourDataStage.Done;
                OnResultReady?.Invoke(computed);
            });
        });
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var suggestions = Suggestions is { Count: > 0 } s ? s : s_defaultSuggestions;
        string question = _question.Value;
        var stage = _stage.Value;
        var chart = _chart.Value;
        bool sqlOpen = _sqlOpen.Value;
        var result = InitialResult ?? _result.Value;

        // Question input bar
        var input = new UIInput
        {
            Value = question,
            Placeholder = "Ask a question about your data...",
            Class = "h-9 flex-1 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e => _question.Value = e.Value,
            OnSubmit = _ => RunQuestion(question),
        };
        input.Attributes["data-slot"] = "arc-ask-your-data-input";

        var askBtn = new UIButton("Run")
        {
            Disabled = stage is AskYourDataStage.Writing or AskYourDataStage.Running || string.IsNullOrWhiteSpace(question),
            Class = "inline-flex h-8 items-center rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:bg-accent-strong disabled:opacity-45 cursor-pointer shrink-0",
            OnClick = _ => RunQuestion(question),
        };
        askBtn.Attributes["type"] = "button";
        askBtn.Attributes["data-slot"] = "arc-ask-your-data-run";

        var queryBar = new Div
        {
            Class = "flex items-center gap-2 rounded-panel border border-border bg-surface-muted/35 px-3 py-1.5",
            Children =
            [
                new Span
                {
                    Class = "inline-flex items-center gap-1 rounded-pill bg-surface px-2 py-0.5 text-[10px] font-medium text-secondary border border-border-subtle shrink-0",
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.Database, "size-3 text-accent"), new UIText(SourceName)],
                },
                input,
                askBtn,
            ],
        };

        // Suggestion pills
        var sugNodes = new NodeList(suggestions.Count);
        for (int i = 0; i < suggestions.Count; i++)
        {
            string sg = suggestions[i];
            var btn = new UIButton(sg)
            {
                Key = "q-" + i.ToString(CultureInfo.InvariantCulture),
                Class = "rounded-pill border border-border-subtle bg-surface-muted/50 px-2.5 py-1 text-[11px] text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
                OnClick = _ => RunQuestion(sg),
            };
            btn.Attributes["type"] = "button";
            sugNodes.Add(btn);
        }

        var rootChildren = new NodeList
        {
            queryBar,
            new Div { Class = "flex flex-wrap items-center gap-1.5", Children = sugNodes },
        };

        if (stage is AskYourDataStage.Writing or AskYourDataStage.Running)
        {
            rootChildren.Add(new Div
            {
                Class = "flex items-center gap-2 rounded-panel border border-accent/30 bg-accent-subtle/40 px-3.5 py-6 text-xs text-accent",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-4 arc-ai-pulse"),
                    new UIText(stage == AskYourDataStage.Writing ? FormattableString.Invariant($"Writing {Dialect} query...") : "Scanning analytics tables..."),
                ],
            });
        }
        else if (stage == AskYourDataStage.Done)
        {
            // Chart header + view switcher + SQL toggle
            var viewSwitcher = new Div
            {
                Class = "flex items-center gap-1 rounded-pill bg-surface-muted p-0.5 shrink-0",
                Children =
                [
                    MakeViewBtn("Bar", chart == AskYourDataChartKind.Bar, "arc-ask-your-data-bar", () => { _chart.Value = AskYourDataChartKind.Bar; OnChartChanged?.Invoke(AskYourDataChartKind.Bar); }),
                    MakeViewBtn("Line", chart == AskYourDataChartKind.Line, "arc-ask-your-data-line", () => { _chart.Value = AskYourDataChartKind.Line; OnChartChanged?.Invoke(AskYourDataChartKind.Line); }),
                    MakeViewBtn("Table", chart == AskYourDataChartKind.Table, "arc-ask-your-data-table", () => { _chart.Value = AskYourDataChartKind.Table; OnChartChanged?.Invoke(AskYourDataChartKind.Table); }),
                ],
            };

            var sqlToggle = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1 rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                OnClick = _ => _sqlOpen.Value = !sqlOpen,
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Code, "size-3"), new UIText(sqlOpen ? "Hide SQL" : "SQL")],
            };
            sqlToggle.Attributes["type"] = "button";
            sqlToggle.Attributes["data-slot"] = "arc-ask-your-data-sql-toggle";

            rootChildren.Add(new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new UIText(result.Title) { Class = "text-sm font-semibold text-foreground" },
                            !string.IsNullOrEmpty(result.Subtitle)
                                ? new UIText(result.Subtitle) { Class = "text-[11px] text-muted tabular-nums" }
                                : new Span(),
                        ],
                    },
                    new Div { Class = "flex items-center gap-2", Children = [viewSwitcher, sqlToggle] },
                ],
            });

            if (sqlOpen)
            {
                rootChildren.Add(new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-muted/60 p-3 font-mono text-[11px] leading-relaxed text-secondary whitespace-pre-wrap",
                    Children = [new UIText(result.Sql)],
                });
            }

            if (chart == AskYourDataChartKind.Table)
            {
                rootChildren.Add(BuildTable(result));
            }
            else
            {
                rootChildren.Add(BuildChart(tokens, result, chart));
            }

            // Legend row
            var legendItems = new NodeList(result.Series.Count);
            for (int i = 0; i < result.Series.Count; i++)
            {
                var sr = result.Series[i];
                var col = ArcSpecialAiParts.SeriesColor(tokens, i, sr.Color);
                double sum = 0;
                for (int k = 0; k < sr.Values.Count; k++) sum += sr.Values[k];
                legendItems.Add(new Span
                {
                    Key = sr.Id,
                    Class = "inline-flex items-center gap-1.5 text-xs text-secondary tabular-nums",
                    Children =
                    [
                        new Span { Class = "size-2.5 rounded-pill", Style = "background:" + ArcSpecialAiParts.CssColor(col) + ";" },
                        new UIText(sr.Label) { Class = "font-medium text-foreground" },
                        new UIText(FormattableString.Invariant($"{sum:N0}")) { Class = "text-muted" },
                    ],
                });
            }
            rootChildren.Add(new Div { Class = "flex flex-wrap items-center gap-4", Children = legendItems });

            // AI Insight footer
            if (!string.IsNullOrEmpty(result.Insight))
            {
                rootChildren.Add(new Div
                {
                    Class = "flex items-start gap-2 rounded-panel border border-border-subtle bg-surface-muted/45 px-3 py-2 text-xs text-secondary",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 text-accent shrink-0 mt-0.5"),
                        new UIText(result.Insight),
                    ],
                });
            }
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = rootChildren },
            "arc-ask-your-data",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private static Div BuildChart(ArcDesignTokens tokens, AskYourDataResult result, AskYourDataChartKind kind)
    {
        int nCats = result.Categories.Count;
        double maxV = 1.0;
        for (int s = 0; s < result.Series.Count; s++)
        {
            var vals = result.Series[s].Values;
            for (int i = 0; i < vals.Count; i++)
            {
                if (vals[i] > maxV) maxV = vals[i];
            }
        }
        maxV *= 1.15;

        var surface = new PaintSurface((dc, rect) =>
        {
            dc.Save();
            dc.Translate(rect.X, rect.Y);
            float padL = 12f, padR = 12f, padT = 12f, padB = 14f;
            float pw = MathF.Max(20f, rect.Width - padL - padR);
            float ph = MathF.Max(20f, rect.Height - padT - padB);
            var gridStroke = new Stroke(1f);

            for (int g = 0; g <= 3; g++)
            {
                float gy = padT + ph * (g / 3f);
                dc.DrawLine(new Point(padL, gy), new Point(padL + pw, gy), tokens.BorderSubtle, gridStroke);
            }

            if (nCats > 0 && result.Series.Count > 0)
            {
                if (kind == AskYourDataChartKind.Bar)
                {
                    float groupW = pw / nCats;
                    float gap = MathF.Min(10f, groupW * 0.22f);
                    float barW = MathF.Max(6f, (groupW - gap) / result.Series.Count - 2f);
                    for (int c = 0; c < nCats; c++)
                    {
                        float gx = padL + c * groupW + gap * 0.5f;
                        for (int s = 0; s < result.Series.Count; s++)
                        {
                            double v = c < result.Series[s].Values.Count ? result.Series[s].Values[c] : 0.0;
                            float bh = MathF.Max(2f, (float)(v / maxV) * ph);
                            float bx = gx + s * (barW + 2f);
                            var col = ArcSpecialAiParts.SeriesColor(tokens, s, result.Series[s].Color);
                            dc.FillRoundRect(new RoundRect(new Rect(bx, padT + ph - bh, barW, bh), 4f), col);
                        }
                    }
                }
                else
                {
                    var lineStroke = new Stroke(2.2f, StrokeCap.Round, StrokeJoin.Round);
                    for (int s = 0; s < result.Series.Count; s++)
                    {
                        var col = ArcSpecialAiParts.SeriesColor(tokens, s, result.Series[s].Color);
                        var pb = new PathBuilder();
                        for (int c = 0; c < nCats; c++)
                        {
                            double v = c < result.Series[s].Values.Count ? result.Series[s].Values[c] : 0.0;
                            float x = nCats == 1 ? padL + pw * 0.5f : padL + (c / (float)(nCats - 1)) * pw;
                            float y = padT + ph - (float)(v / maxV) * ph;
                            if (c == 0) pb.MoveTo(x, y);
                            else pb.LineTo(x, y);
                        }
                        dc.StrokePath(pb.ToPath(), col, lineStroke);
                        for (int c = 0; c < nCats; c++)
                        {
                            double v = c < result.Series[s].Values.Count ? result.Series[s].Values[c] : 0.0;
                            float x = nCats == 1 ? padL + pw * 0.5f : padL + (c / (float)(nCats - 1)) * pw;
                            float y = padT + ph - (float)(v / maxV) * ph;
                            ArcSpecialAiParts.DrawCircle(dc, x, y, 3.5f, col);
                        }
                    }
                }
            }

            dc.Restore();
        })
        {
            Width = 440f,
            Height = 164f,
            Class = "block w-full",
        };
        surface.Attributes["data-slot"] = "arc-ask-your-data-chart";

        var catLabels = new NodeList(nCats);
        for (int i = 0; i < nCats; i++)
        {
            catLabels.Add(new UIText(result.Categories[i]) { Class = "text-[10px] text-muted tabular-nums" });
        }

        return new Div
        {
            Class = "flex flex-col gap-1 rounded-panel border border-border-subtle bg-surface-muted/20 p-2",
            Children =
            [
                surface,
                new Div { Class = "flex items-center justify-between px-3 pb-1", Children = catLabels },
            ],
        };
    }

    private static Div BuildTable(AskYourDataResult result)
    {
        var rows = new NodeList(result.Categories.Count + 1);
        var headerCols = new NodeList(result.Series.Count + 1)
        {
            new UIText("Period") { Class = "flex-1 text-[11px] font-semibold text-muted" },
        };
        for (int s = 0; s < result.Series.Count; s++)
        {
            headerCols.Add(new UIText(result.Series[s].Label) { Class = "w-20 text-right text-[11px] font-semibold text-muted" });
        }
        rows.Add(new Div { Class = "flex items-center border-b border-border-subtle px-3 py-1.5", Children = headerCols });

        for (int c = 0; c < result.Categories.Count; c++)
        {
            var cols = new NodeList(result.Series.Count + 1)
            {
                new UIText(result.Categories[c]) { Class = "flex-1 text-xs font-medium text-foreground" },
            };
            for (int s = 0; s < result.Series.Count; s++)
            {
                double v = c < result.Series[s].Values.Count ? result.Series[s].Values[c] : 0.0;
                cols.Add(new UIText(FormattableString.Invariant($"{v:N0}")) { Class = "w-20 text-right text-xs text-secondary tabular-nums" });
            }
            rows.Add(new Div { Key = "tr-" + c.ToString(CultureInfo.InvariantCulture), Class = "flex items-center border-b border-border-subtle/50 px-3 py-1.5 last:border-b-0", Children = cols });
        }

        return new Div { Class = "flex flex-col rounded-panel border border-border-subtle bg-surface-muted/20", Children = rows };
    }

    private static UIButton MakeViewBtn(string label, bool active, string slot, Action onClick)
    {
        var btn = new UIButton(label)
        {
            Class = ArcSpecialAiParts.Cn(
                "rounded-pill border-0 px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static AskYourDataResult BuildSampleResult(string q)
    {
        if (q.Contains("MRR", StringComparison.OrdinalIgnoreCase))
        {
            return new AskYourDataResult(
                "Monthly expansion MRR by region ($k)",
                "PostgreSQL · 6 months · $284k expansion · 142ms",
                ["May", "Jun", "Jul", "Aug", "Sep", "Oct"],
                [
                    new("na", "North America", [28, 34, 38, 44, 52, 61]),
                    new("eu", "Europe", [16, 19, 24, 27, 33, 39]),
                ],
                "SELECT date_trunc('month', billed_at) AS month, region, sum(delta_mrr)/1000 AS mrr_k\nFROM billing_events WHERE event_type = 'expansion' GROUP BY 1, 2 ORDER BY 1;",
                "North America accounts for 62% of expansion MRR, with Europe growing 2.4x since May.");
        }
        return s_defaultResult with { Title = q };
    }
}
