using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Resolved link metadata card inside <see cref="LinkUnfurl"/>.</summary>
public sealed record LinkUnfurlPreview(
    string Address,
    string SiteName,
    string Title,
    string Description,
    int ArtKind = 0);

/// <summary>
/// Chat composer with instant link unfurling: pasting or clicking sample links resolves them into
/// collapsible preview cards with code-drawn vector artwork, toggleable chips, and a send action.
/// </summary>
public sealed partial class LinkUnfurl : Component
{
    private static readonly char[] s_wordSeparators = [' ', '\n', '\r', '\t'];

    private static readonly IReadOnlyList<LinkUnfurlPreview> s_defaultSamples =
    [
        new(
            "https://www.ridgeway.trails/routes/48213907",
            "Ridgeway",
            "Seven lakes loop above the timber line",
            "Day hike of 14 km with 900 m of climbing. Best from July once upper passes clear.",
            0),
        new(
            "https://panfold.kitchen/r/m82q/miso-butter-noodles",
            "Panfold",
            "Miso butter noodles, one pan",
            "Serves four · vegetarian · ready in twenty minutes.",
            1),
        new(
            "https://play.longwave.fm/ep/Zr4Kq8LmT2wVa9NcB1yXpE",
            "Longwave",
            "Maps that lied",
            "Episode 41 · 48 min · the history of phantom islands.",
            2),
    ];

    private readonly State<string> _text = new("Saturday's route is settled, details below https://www.ridgeway.trails/routes/48213907");
    private readonly State<HashSet<string>> _collapsed = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _dismissed = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<string?> _sentBanner = new((string?)null);

    public string Label { get; set; } = "Message #trail-club";
    public string Placeholder { get; set; } = "Write a message or paste a link...";
    public IReadOnlyList<LinkUnfurlPreview>? Samples { get; set; }
    public bool AutoExpand { get; set; } = true;
    public Action<string, IReadOnlyList<LinkUnfurlPreview>>? OnSend { get; set; }
    public Action<LinkUnfurlPreview>? OnLinkResolved { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<LinkUnfurlPreview> ExtractLinks(string text, IReadOnlyList<LinkUnfurlPreview> catalog, HashSet<string> dismissed)
    {
        var found = new List<LinkUnfurlPreview>();
        if (string.IsNullOrWhiteSpace(text)) return found;
        var words = text.Split(s_wordSeparators, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < words.Length; i++)
        {
            string w = words[i].Trim();
            if (!w.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !w.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (dismissed.Contains(w)) continue;
            bool dup = false;
            for (int j = 0; j < found.Count; j++)
            {
                if (string.Equals(found[j].Address, w, StringComparison.Ordinal)) { dup = true; break; }
            }
            if (dup) continue;

            LinkUnfurlPreview? matched = null;
            for (int k = 0; k < catalog.Count; k++)
            {
                if (string.Equals(catalog[k].Address, w, StringComparison.OrdinalIgnoreCase))
                {
                    matched = catalog[k];
                    break;
                }
            }
            found.Add(matched ?? BuildFallbackPreview(w));
        }
        return found;
    }

    private static LinkUnfurlPreview BuildFallbackPreview(string addr)
    {
        string trimmed = addr.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? addr[8..]
            : (addr.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? addr[7..] : addr);
        int slash = trimmed.IndexOf('/');
        string host = slash > 0 ? trimmed[..slash] : trimmed;
        string path = slash > 0 ? trimmed[slash..] : "/";
        return new LinkUnfurlPreview(addr, host, host + path, "Resolved link preview from message text.", 0);
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var catalog = Samples is { Count: > 0 } ? Samples : s_defaultSamples;
        string text = _text.Value;
        var collapsed = _collapsed.Value;
        var dismissed = _dismissed.Value;
        string? sent = _sentBanner.Value;

        var resolved = ExtractLinks(text, catalog, dismissed);

        var sampleButtons = new NodeList(catalog.Count);
        for (int i = 0; i < catalog.Count; i++)
        {
            var sample = catalog[i];
            var btn = new UIButton
            {
                Key = sample.Address,
                Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    var nextDis = new HashSet<string>(dismissed, StringComparer.Ordinal);
                    nextDis.Remove(sample.Address);
                    _dismissed.Value = nextDis;
                    string cur = _text.Peek();
                    if (!cur.Contains(sample.Address, StringComparison.OrdinalIgnoreCase))
                    {
                        _text.Value = string.IsNullOrWhiteSpace(cur) ? sample.Address : cur.TrimEnd() + " " + sample.Address;
                    }
                    _sentBanner.Value = null;
                    OnLinkResolved?.Invoke(sample);
                },
                Children = [ArcSpecialParts.Glyph(ArcIcons.Link, "size-3 text-accent"), new UIText("+ " + sample.SiteName)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-link-unfurl-sample";
            sampleButtons.Add(btn);
        }

        var previewCards = new NodeList(resolved.Count);
        for (int i = 0; i < resolved.Count; i++)
        {
            var link = resolved[i];
            bool isExpanded = AutoExpand ? !collapsed.Contains(link.Address) : collapsed.Contains(link.Address);

            var toggleBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface px-2.5 py-1 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    var next = new HashSet<string>(collapsed, StringComparer.Ordinal);
                    if (next.Contains(link.Address)) next.Remove(link.Address);
                    else next.Add(link.Address);
                    _collapsed.Value = next;
                },
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.Link2, "size-3 text-accent"),
                    new UIText(link.SiteName + " · " + link.Title) { Class = "max-w-[240px] truncate" },
                    ArcSpecialParts.Glyph(isExpanded ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3 text-muted"),
                ],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["data-slot"] = "arc-link-unfurl-chip";

            var removeBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    var next = new HashSet<string>(dismissed, StringComparer.Ordinal) { link.Address };
                    _dismissed.Value = next;
                },
                Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-3")],
            };
            removeBtn.Attributes["type"] = "button";

            var cardRows = new NodeList(2)
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children = [toggleBtn, removeBtn],
                },
            };

            if (isExpanded)
            {
                cardRows.Add(new Div
                {
                    Class = "flex overflow-hidden rounded-panel border border-border bg-surface-raised shadow-resting",
                    Children =
                    [
                        BuildThumbArt(tokens, link.ArtKind),
                        new Div
                        {
                            Class = "flex flex-1 flex-col justify-center gap-1 p-3",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-1.5 text-[10px] font-semibold uppercase tracking-wider text-accent",
                                    Children =
                                    [
                                        new UIText(link.SiteName),
                                        ArcSpecialParts.Glyph(ArcIcons.ExternalLink, "size-2.5"),
                                    ],
                                },
                                new UIText(link.Title) { Class = "text-xs font-bold text-foreground" },
                                new UIText(link.Description) { Class = "text-[11px] leading-snug text-secondary" },
                            ],
                        },
                    ],
                });
            }

            previewCards.Add(new Div { Key = link.Address, Class = "flex flex-col gap-1.5", Children = cardRows });
        }

        var input = new UIInput
        {
            Value = text,
            Placeholder = Placeholder,
            Class = "w-full rounded-control border border-border bg-surface-raised px-3 py-2 text-xs text-foreground outline-none focus:border-accent",
            OnInput = e =>
            {
                _text.Value = e.Value;
                _sentBanner.Value = null;
            },
        };
        input.Attributes["data-slot"] = "arc-link-unfurl-input";

        var sendBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1.5 rounded-control bg-accent px-3.5 py-2 text-xs font-semibold text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                string msg = _text.Peek().Trim();
                if (string.IsNullOrEmpty(msg)) return;
                OnSend?.Invoke(msg, resolved);
                _sentBanner.Value = FormattableString.Invariant($"Sent with {resolved.Count} unfurled preview(s)");
            },
            Children = [ArcSpecialParts.Glyph(ArcIcons.Send, "size-3.5"), new UIText("Send")],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["data-slot"] = "arc-link-unfurl-send";

        var children = new NodeList(5)
        {
            new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2",
                Children =
                [
                    new UIText(Label) { Class = "text-sm font-semibold text-foreground" },
                    new Div { Class = "flex flex-wrap items-center gap-1.5", Children = sampleButtons },
                ],
            },
            new Div { Class = "flex items-center gap-2", Children = [input, sendBtn] },
        };

        if (previewCards.Count > 0)
        {
            children.Add(new Div { Class = "flex flex-col gap-2.5", Children = previewCards });
        }

        if (!string.IsNullOrEmpty(sent))
        {
            children.Add(new Div
            {
                Class = "flex items-center gap-1.5 rounded-control bg-success-subtle px-3 py-1.5 text-xs font-medium text-success",
                Children = [ArcSpecialParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText(sent)],
            });
        }

        return ArcSpecialParts.Style(
            new Div { Children = children },
            "arc-link-unfurl",
            "flex w-full max-w-xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private static PaintSurface BuildThumbArt(ArcDesignTokens tokens, int kind)
    {
        var c1 = ArcSpecialParts.SeriesColor(tokens, kind);
        var c2 = ArcSpecialParts.SeriesColor(tokens, kind + 2);
        return new PaintSurface((dc, rect) =>
        {
            var bg = new LinearGradientBrush(
                new Point(0f, 0f),
                new Point(rect.Width, rect.Height),
                [new GradientStop(0f, c1), new GradientStop(1f, c2)]);
            dc.FillRect(new Rect(0f, 0f, rect.Width, rect.Height), bg);

            if (kind == 2)
            {
                // Waveform bars
                for (int i = 0; i < 12; i++)
                {
                    float h = 14f + (i * 19 % 34);
                    float x = 10f + i * 7.5f;
                    dc.FillRoundRect(new RoundRect(new Rect(x, (rect.Height - h) * 0.5f, 4f, h), 2f), ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.85f));
                }
            }
            else if (kind == 1)
            {
                // Bowl rings
                ArcSpecialParts.DrawCircle(dc, rect.Width * 0.5f, rect.Height * 0.5f, 28f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.85f));
                ArcSpecialParts.DrawCircle(dc, rect.Width * 0.5f, rect.Height * 0.5f, 18f, ArcSpecialParts.WithAlpha(c2, 0.7f));
            }
            else
            {
                // Mountain peaks
                var pb = new PathBuilder();
                pb.MoveTo(0f, rect.Height);
                pb.LineTo(rect.Width * 0.35f, rect.Height * 0.32f);
                pb.LineTo(rect.Width * 0.65f, rect.Height * 0.64f);
                pb.LineTo(rect.Width, rect.Height * 0.36f);
                pb.LineTo(rect.Width, rect.Height);
                pb.Close();
                dc.FillPath(pb.ToPath(), ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.35f));
            }
        })
        {
            Width = 108f,
            Height = 86f,
            Class = "shrink-0",
        };
    }
}
