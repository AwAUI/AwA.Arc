using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>Single proportional segment inside an Arc Pro <see cref="SplitBar"/>.</summary>
public sealed record SplitBarSegment(
    string Id,
    string Label,
    double Value,
    Color? Color = null);

/// <summary>
/// Arc Pro 100% proportional split bar: translucent tinted fills with 3px solid trailing caps,
/// +4.5% hover widening with proportional sibling give-way, rolling odometer digits, outside label lane
/// with S-curve leader lines for narrow shares, and toggleable legend items with smooth spring reflow.
/// </summary>
public sealed partial class SplitBar : Component
{
    private static readonly Stroke s_leaderStroke = new(1.1f, StrokeCap.Round, StrokeJoin.Round);

    private readonly State<string?> _hoveredId = new((string?)null);
    private readonly State<HashSet<string>> _hiddenIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<string?> _shakeId = new((string?)null);
    private IDisposable? _shakeTimer;

    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Unit { get; set; }
    public string TotalLabel { get; set; } = "Total";
    public Func<double, string>? FormatValueFunc { get; set; }
    public IReadOnlyList<SplitBarSegment> Segments { get; set; } = Array.Empty<SplitBarSegment>();
    public bool ShowLegend { get; set; } = true;
    public Action<SplitBarSegment>? OnSegmentClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _shakeTimer?.Dispose();
        _shakeTimer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var segments = Segments ?? Array.Empty<SplitBarSegment>();
        string? hoveredId = _hoveredId.Value;
        var hidden = _hiddenIds.Value;
        string? shakeId = _shakeId.Value;

        double visibleTotal = 0;
        int visibleCount = 0;
        for (int i = 0; i < segments.Count; i++)
        {
            if (hidden.Contains(segments[i].Id)) continue;
            visibleTotal += Math.Max(0, segments[i].Value);
            visibleCount++;
        }
        if (visibleTotal <= 0) visibleTotal = 1;

        int hoveredIndex = -1;
        for (int i = 0; i < segments.Count; i++)
        {
            if (!hidden.Contains(segments[i].Id) && string.Equals(segments[i].Id, hoveredId, StringComparison.Ordinal))
            {
                hoveredIndex = i;
                break;
            }
        }

        // Compute normalized visible shares with Arc's +4.5% hover widen redistribution
        double[] shares = new double[segments.Count];
        for (int i = 0; i < segments.Count; i++)
        {
            shares[i] = hidden.Contains(segments[i].Id) ? 0.0 : Math.Max(0, segments[i].Value) / visibleTotal;
        }

        double[] displayShares = new double[segments.Count];
        Array.Copy(shares, displayShares, segments.Count);
        if (hoveredIndex >= 0 && visibleCount > 1)
        {
            double boost = Math.Min(Math.Max(0.045, 0.14 - shares[hoveredIndex]), Math.Max(0.0, 0.85 - shares[hoveredIndex]));
            double otherSum = 1.0 - shares[hoveredIndex];
            if (boost > 0.001 && otherSum > 0.001)
            {
                displayShares[hoveredIndex] = shares[hoveredIndex] + boost;
                for (int i = 0; i < segments.Count; i++)
                {
                    if (i != hoveredIndex && !hidden.Contains(segments[i].Id))
                    {
                        displayShares[i] = Math.Max(0.015, shares[i] - boost * (shares[i] / otherSum));
                    }
                }
            }
        }

        var rootChildren = new NodeList(4);

        // 1. Header row (Title / Description left, crossfading rolling readout right)
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description) || segments.Count > 0)
        {
            var leftStack = new NodeList();
            if (!string.IsNullOrEmpty(Title))
            {
                leftStack.Add(new UIText(Title) { Class = "text-[15px] font-semibold leading-snug text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                leftStack.Add(new UIText(Description) { Class = "text-[13px] text-secondary" });
            }

            string readoutKey;
            string readoutLabel;
            string readoutNum;
            string? readoutTail = null;
            Color? readoutColor = null;

            if (hoveredIndex >= 0)
            {
                var seg = segments[hoveredIndex];
                readoutColor = ResolveColor(tokens, hoveredIndex, seg.Color);
                readoutKey = seg.Id;
                readoutLabel = seg.Label;
                readoutNum = FormatValueCore(seg.Value);
                readoutTail = (string.IsNullOrWhiteSpace(Unit) ? "" : Unit + " · ")
                    + (shares[hoveredIndex] * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";
            }
            else
            {
                readoutKey = "__total";
                readoutLabel = TotalLabel;
                readoutNum = FormatValueCore(visibleTotal);
                readoutTail = string.IsNullOrWhiteSpace(Unit) ? null : Unit;
            }

            var readoutChildren = new NodeList();
            if (readoutColor.HasValue)
            {
                readoutChildren.Add(new Span
                {
                    Class = "size-2 rounded-pill shrink-0",
                    Style = "background-color: " + ToCss(readoutColor.Value, 1f) + ";",
                });
            }
            readoutChildren.Add(new UIText(readoutLabel) { Class = "text-[13px] text-secondary" });
            readoutChildren.Add(new ArcRollingDigits
            {
                Text = readoutNum,
                Class = "text-[15px] font-semibold tabular-nums text-foreground",
            });
            if (!string.IsNullOrEmpty(readoutTail))
            {
                readoutChildren.Add(new UIText(readoutTail) { Class = "text-xs tabular-nums text-muted" });
            }

            var header = new Div
            {
                Class = "flex items-center justify-between gap-3",
                Children =
                [
                    new Div { Class = "flex min-w-0 flex-col gap-0.5", Children = leftStack },
                    new Div
                    {
                        Class = "shrink-0",
                        Children =
                        [
                            new ArcBlurSwap
                            {
                                ContentKey = readoutKey,
                                Mode = ArcSwapMode.BlurSwap,
                                Content = new Div
                                {
                                    Class = "inline-flex items-baseline gap-2 whitespace-nowrap",
                                    Children = readoutChildren,
                                },
                            },
                        ],
                    },
                ],
            };
            header.Attributes["data-slot"] = "arc-split-bar-header";
            rootChildren.Add(header);
        }

        // 2. 44px Segmented bar with 2px gaps, translucent fill + 3px solid trailing cap strip
        var barChildren = new NodeList(segments.Count);
        var outsideLabels = new List<(int Index, SplitBarSegment Seg, double CenterPct, double SharePct, Color Color)>();
        double cursorPct = 0.0;

        int firstVisibleIdx = -1, lastVisibleIdx = -1;
        for (int i = 0; i < segments.Count; i++)
        {
            if (hidden.Contains(segments[i].Id)) continue;
            if (firstVisibleIdx < 0) firstVisibleIdx = i;
            lastVisibleIdx = i;
        }

        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            bool isHidden = hidden.Contains(seg.Id);
            var baseColor = ResolveColor(tokens, i, seg.Color);
            bool isHighlighted = hoveredIndex == i;
            bool isDimmed = hoveredIndex >= 0 && !isHighlighted;
            double pct = isHidden ? 0.0 : displayShares[i] * 100.0;
            double realPct = isHidden ? 0.0 : shares[i] * 100.0;

            if (!isHidden)
            {
                double centerPct = cursorPct + pct * 0.5;
                cursorPct += pct;
                if (pct < 11.5)
                {
                    outsideLabels.Add((i, seg, centerPct, realPct, baseColor));
                }
            }

            float fillAlpha = isHighlighted ? 0.36f : 0.22f;
            string bgCss = ToCss(baseColor, fillAlpha);
            string capCss = ToCss(baseColor, 1f);
            string radiusClass = i == firstVisibleIdx && i == lastVisibleIdx
                ? "rounded-[10px]"
                : i == firstVisibleIdx
                    ? "rounded-l-[10px] rounded-r-[4px]"
                    : i == lastVisibleIdx
                        ? "rounded-r-[10px] rounded-l-[4px]"
                        : "rounded-[4px]";

            var segChildren = new NodeList();
            if (!isHidden && pct >= 18.0)
            {
                segChildren.Add(new Div
                {
                    Class = "flex min-w-0 items-center gap-1.5 px-2.5 overflow-hidden",
                    Children =
                    [
                        new UIText(seg.Label) { Class = "truncate text-xs font-medium text-foreground" },
                        new ArcRollingDigits
                        {
                            Text = realPct.ToString("0.0", CultureInfo.InvariantCulture) + "%",
                            Class = "shrink-0 text-xs tabular-nums text-secondary",
                        },
                    ],
                });
            }
            else if (!isHidden && pct >= 11.5)
            {
                segChildren.Add(new Div
                {
                    Class = "flex min-w-0 items-center px-2 overflow-hidden",
                    Children =
                    [
                        new ArcRollingDigits
                        {
                            Text = realPct.ToString("0.0", CultureInfo.InvariantCulture) + "%",
                            Class = "shrink-0 text-xs font-medium tabular-nums text-foreground",
                        },
                    ],
                });
            }

            if (!isHidden)
            {
                segChildren.Add(new Span
                {
                    Class = "pointer-events-none absolute top-0 right-0 bottom-0 w-[3px]",
                    Style = "background-color: " + capCss + ";",
                });
            }

            var segBtn = new UIButton
            {
                Key = seg.Id,
                Class = ArcProParts.Cn(
                    "arc-split-seg relative flex h-[44px] items-center justify-start overflow-hidden border-0 p-0 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isHidden ? "min-w-0 pointer-events-none" : "min-w-[6px]",
                    radiusClass),
                Style = FormattableString.Invariant(
                    $"width: {pct:0.###}%; background-color: {bgCss}; opacity: {(isHidden ? "0" : isDimmed ? "0.45" : "1")};"),
                OnPointerEnter = _ => { if (!isHidden) _hoveredId.Value = seg.Id; },
                OnFocusIn = _ => { if (!isHidden) _hoveredId.Value = seg.Id; },
                OnClick = _ => OnSegmentClick?.Invoke(seg),
                Children = segChildren,
            };
            segBtn.Attributes["type"] = "button";
            segBtn.Attributes["aria-label"] = string.Format(
                CultureInfo.InvariantCulture,
                "{0}: {1} ({2:0.0}%)",
                seg.Label, FormatValue(seg.Value, Unit), realPct);
            segBtn.Attributes["data-slot"] = "arc-split-bar-segment";
            segBtn.Attributes["data-highlighted"] = isHighlighted ? "true" : "false";
            barChildren.Add(segBtn);
        }

        var barRow = new Div
        {
            Class = "flex w-full items-stretch gap-[2px]",
            OnPointerLeave = _ => _hoveredId.Value = null,
            Children = barChildren,
        };
        barRow.Attributes["data-slot"] = "arc-split-bar-track";
        rootChildren.Add(barRow);

        // 2b. Outside label lane with soft S-curve leader lines for narrow segments
        if (outsideLabels.Count > 0)
        {
            // Push outside label anchors apart horizontally so they never overlap
            double[] labelPcts = new double[outsideLabels.Count];
            for (int k = 0; k < outsideLabels.Count; k++) labelPcts[k] = Math.Clamp(outsideLabels[k].CenterPct, 10.0, 90.0);
            for (int pass = 0; pass < 4; pass++)
            {
                for (int k = 1; k < labelPcts.Length; k++)
                {
                    if (labelPcts[k] - labelPcts[k - 1] < 20.0)
                    {
                        double mid = (labelPcts[k] + labelPcts[k - 1]) * 0.5;
                        labelPcts[k - 1] = Math.Max(8.0, mid - 10.0);
                        labelPcts[k] = Math.Min(92.0, mid + 10.0);
                    }
                }
            }

            var leaderSnapshot = new (double SrcPct, double DstPct, Color Col)[outsideLabels.Count];
            for (int k = 0; k < outsideLabels.Count; k++)
            {
                leaderSnapshot[k] = (outsideLabels[k].CenterPct, labelPcts[k], outsideLabels[k].Color);
            }

            var leaderCanvas = new PaintSurface((dc, rect) =>
            {
                float w = rect.Width;
                float h = rect.Height;
                for (int k = 0; k < leaderSnapshot.Length; k++)
                {
                    var (sp, dp, col) = leaderSnapshot[k];
                    float x0 = (float)(sp / 100.0) * w;
                    float x1 = (float)(dp / 100.0) * w;
                    var pb = new PathBuilder();
                    pb.MoveTo(x0, 0f);
                    pb.CubicTo(new Point(x0, h * 0.65f), new Point(x1, h * 0.35f), new Point(x1, h));
                    dc.StrokePath(pb.ToPath(), new Color(col.R, col.G, col.B, 0.45f), s_leaderStroke);
                }
            })
            {
                Width = 540f,
                Height = 16f,
                Class = "w-full pointer-events-none",
            };

            var outsideTextNodes = new NodeList(outsideLabels.Count);
            for (int k = 0; k < outsideLabels.Count; k++)
            {
                var item = outsideLabels[k];
                outsideTextNodes.Add(new Span(string.Format(CultureInfo.InvariantCulture, "{0} {1:0.0}%", item.Seg.Label, item.SharePct))
                {
                    Key = "out-" + item.Seg.Id,
                    Class = "pointer-events-none absolute top-0 -translate-x-1/2 whitespace-nowrap text-[11px] font-medium tabular-nums text-secondary",
                    Style = FormattableString.Invariant($"left: {labelPcts[k]:0.##}%;"),
                });
            }

            rootChildren.Add(new Div
            {
                Class = "flex flex-col -mt-2",
                Children =
                [
                    leaderCanvas,
                    new Div { Class = "relative h-4 w-full", Children = outsideTextNodes },
                ],
            });
        }

        // 3. Synchronized toggleable legend with matching 12px capped swatches (click toggles visibility & reflows!)
        if (ShowLegend && segments.Count > 0)
        {
            var legendItems = new NodeList(segments.Count);
            for (int i = 0; i < segments.Count; i++)
            {
                var seg = segments[i];
                var baseColor = ResolveColor(tokens, i, seg.Color);
                bool isHidden = hidden.Contains(seg.Id);
                bool isHighlighted = hoveredIndex == i;
                bool isDimmed = hoveredIndex >= 0 && !isHighlighted && !isHidden;
                bool isShaking = string.Equals(shakeId, seg.Id, StringComparison.Ordinal);
                double realPct = shares[i] * 100.0;

                var swatch = new Span
                {
                    Class = ArcProParts.Cn(
                        "relative inline-block size-3 shrink-0 overflow-hidden rounded-[3px]",
                        isHidden ? "border border-border-strong bg-transparent" : null),
                    Style = isHidden ? "" : "background-color: " + ToCss(baseColor, 0.28f) + ";",
                    Children = isHidden
                        ? []
                        :
                        [
                            new Span
                            {
                                Class = "absolute top-0 right-0 bottom-0 w-[3px]",
                                Style = "background-color: " + ToCss(baseColor, 1f) + ";",
                            },
                        ],
                };

                var itemBtn = new UIButton
                {
                    Key = "leg-" + seg.Id,
                    Class = ArcProParts.Cn(
                        "inline-flex items-center gap-2 rounded-control border-0 bg-transparent px-2 py-1.5 text-[13px] transition-colors transition-opacity cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isHighlighted ? "bg-surface-muted text-foreground" : "hover:bg-surface-muted/70 text-foreground",
                        isHidden ? "opacity-55" : isDimmed ? "opacity-50" : "opacity-100",
                        isShaking ? "arc-split-shake" : null),
                    OnPointerEnter = _ => { if (!isHidden) _hoveredId.Value = seg.Id; },
                    OnPointerLeave = _ => _hoveredId.Value = null,
                    OnClick = _ =>
                    {
                        ToggleSegmentVisibility(seg.Id, segments.Count);
                        OnSegmentClick?.Invoke(seg);
                    },
                    Children =
                    [
                        swatch,
                        new UIText(seg.Label)
                        {
                            Class = ArcProParts.Cn("text-[13px] font-medium", isHidden ? "line-through text-muted" : "text-foreground"),
                        },
                        new UIText(isHidden ? "Off" : realPct.ToString("0.0", CultureInfo.InvariantCulture) + "%")
                        {
                            Class = "min-w-[36px] text-right text-[13px] tabular-nums text-secondary",
                        },
                    ],
                };
                itemBtn.Attributes["type"] = "button";
                itemBtn.Attributes["aria-pressed"] = isHidden ? "false" : "true";
                itemBtn.Attributes["data-slot"] = "arc-split-bar-legend-item";
                legendItems.Add(itemBtn);
            }

            rootChildren.Add(new Div
            {
                Class = "flex flex-wrap items-center gap-1",
                Children = legendItems,
            });
        }

        return ArcProParts.Style(
            new Div { Children = rootChildren },
            "arc-split-bar",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private void ToggleSegmentVisibility(string id, int totalSegments)
    {
        var cur = _hiddenIds.Peek();
        var next = new HashSet<string>(cur, StringComparer.Ordinal);
        if (!next.Remove(id))
        {
            // Refuse hiding the last visible segment with shake feedback!
            if (totalSegments - next.Count <= 1)
            {
                TriggerShake(id);
                return;
            }
            next.Add(id);
            if (string.Equals(_hoveredId.Peek(), id, StringComparison.Ordinal))
            {
                _hoveredId.Value = null;
            }
        }
        _hiddenIds.Value = next;
    }

    private void TriggerShake(string id)
    {
        _shakeTimer?.Dispose();
        _shakeId.Value = id;
        if (Root?.Clock is { } clock)
        {
            _shakeTimer = clock.Schedule(TimeSpan.FromMilliseconds(320), () =>
            {
                _shakeTimer = null;
                if (IsMounted) _shakeId.Value = null;
            });
        }
    }

    private static Color ResolveColor(ArcDesignTokens tokens, int index, Color? explicitColor)
    {
        if (explicitColor.HasValue) return explicitColor.Value;
        return index switch
        {
            0 => tokens.Series1,
            1 => tokens.Series2,
            2 => tokens.Series3,
            3 => tokens.Series4,
            4 => tokens.TextSecondary,
            _ => tokens.TextMuted,
        };
    }

    private static string ToCss(Color c, float alpha)
        => string.Format(
            CultureInfo.InvariantCulture,
            "rgba({0},{1},{2},{3:0.###})",
            (int)Math.Clamp(MathF.Round(c.R * 255f), 0f, 255f),
            (int)Math.Clamp(MathF.Round(c.G * 255f), 0f, 255f),
            (int)Math.Clamp(MathF.Round(c.B * 255f), 0f, 255f),
            Math.Clamp(alpha, 0f, 1f));

    private string FormatValueCore(double value)
        => FormatValueFunc is { } fn ? fn(value) : value.ToString("N0", CultureInfo.InvariantCulture);

    private string FormatValue(double value, string? unit)
    {
        string num = FormatValueCore(value);
        return string.IsNullOrWhiteSpace(unit) ? num : num + " " + unit;
    }
}
