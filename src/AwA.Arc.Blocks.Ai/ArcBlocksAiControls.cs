using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Registers the <c>AwA.Arc.Blocks.Ai</c> Tailwind stylesheet.</summary>
public static class ArcBlocksAiControls
{
    public static void Register()
    {
        ArcControls.RegisterPrimitives();
        ArcChartsControls.Register();
        ArcTablesControls.Register();
        ArcExtrasControls.Register();
        ArcBlocksCoreControls.Register();
        ArcBlocksAiTailwind.Register();
    }
}

/// <summary>Reasoning effort level supported by AI models in pickers, composers, and chat headers.</summary>
public enum AiModelEffort
{
    Low,
    Medium,
    High,
}

/// <summary>Model metadata record shared across AI &amp; Agent blocks.</summary>
public sealed record AiModelDescriptor(
    string Id,
    string Name,
    string ShortName,
    string Provider,
    string ProviderDotClass,
    string Blurb,
    string Description,
    long ContextTokens,
    long MaxOutputTokens,
    decimal InputPricePerMillion,
    decimal OutputPricePerMillion,
    int LatencyMs,
    bool Featured = false,
    string? Tag = null,
    bool SupportsEffort = true,
    AiModelEffort DefaultEffort = AiModelEffort.Medium);

/// <summary>Default model catalog and formatting helpers shared across AI and Agent blocks.</summary>
public static class AiModelCatalog
{
    public static readonly AiModelDescriptor[] DefaultModels =
    [
        new(
            Id: "claude-sonnet-4.5",
            Name: "Claude Sonnet 4.5",
            ShortName: "Sonnet 4.5",
            Provider: "Anthropic",
            ProviderDotClass: "bg-warning",
            Blurb: "Balanced coding, analysis, and tool use",
            Description: "Default everyday frontier model tuned for multi-step coding, structured tool calls, and long-document synthesis.",
            ContextTokens: 200_000,
            MaxOutputTokens: 16_384,
            InputPricePerMillion: 3.00m,
            OutputPricePerMillion: 15.00m,
            LatencyMs: 620,
            Featured: true,
            Tag: "Recommended",
            SupportsEffort: true,
            DefaultEffort: AiModelEffort.Medium),
        new(
            Id: "claude-opus-4.5",
            Name: "Claude Opus 4.5",
            ShortName: "Opus 4.5",
            Provider: "Anthropic",
            ProviderDotClass: "bg-warning",
            Blurb: "Deepest architecture and research reasoning",
            Description: "Highest-capability reasoning model for complex refactors, deep research runs, and multi-agent orchestration.",
            ContextTokens: 200_000,
            MaxOutputTokens: 32_768,
            InputPricePerMillion: 15.00m,
            OutputPricePerMillion: 75.00m,
            LatencyMs: 1_140,
            Featured: true,
            Tag: "Deep",
            SupportsEffort: true,
            DefaultEffort: AiModelEffort.High),
        new(
            Id: "gpt-5.2",
            Name: "GPT-5.2",
            ShortName: "GPT-5.2",
            Provider: "OpenAI",
            ProviderDotClass: "bg-success",
            Blurb: "Fast structured synthesis and broad tooling",
            Description: "General-purpose reasoning and multimodal synthesis model with strong JSON schema adherence and low latency.",
            ContextTokens: 256_000,
            MaxOutputTokens: 32_768,
            InputPricePerMillion: 2.50m,
            OutputPricePerMillion: 10.00m,
            LatencyMs: 540,
            Featured: true,
            Tag: "Fast",
            SupportsEffort: true,
            DefaultEffort: AiModelEffort.Medium),
        new(
            Id: "gemini-2.5-pro",
            Name: "Gemini 2.5 Pro",
            ShortName: "Gemini 2.5 Pro",
            Provider: "Google",
            ProviderDotClass: "bg-accent",
            Blurb: "1M-token context for repositories and logs",
            Description: "Ultra-long context model ideal for ingesting full codebases, call transcripts, and multi-document extractions.",
            ContextTokens: 1_000_000,
            MaxOutputTokens: 65_536,
            InputPricePerMillion: 1.25m,
            OutputPricePerMillion: 10.00m,
            LatencyMs: 710,
            Featured: true,
            Tag: "1M ctx",
            SupportsEffort: true,
            DefaultEffort: AiModelEffort.Medium),
        new(
            Id: "gpt-5-mini",
            Name: "GPT-5 Mini",
            ShortName: "GPT-5 Mini",
            Provider: "OpenAI",
            ProviderDotClass: "bg-success",
            Blurb: "Low-cost triage and high-volume classification",
            Description: "Compact model built for routing, quick extraction, and sub-second inline suggestions at minimal cost.",
            ContextTokens: 128_000,
            MaxOutputTokens: 16_384,
            InputPricePerMillion: 0.30m,
            OutputPricePerMillion: 1.20m,
            LatencyMs: 280,
            Featured: false,
            Tag: "Economy",
            SupportsEffort: true,
            DefaultEffort: AiModelEffort.Low),
        new(
            Id: "gemini-2.5-flash",
            Name: "Gemini 2.5 Flash",
            ShortName: "Gemini Flash",
            Provider: "Google",
            ProviderDotClass: "bg-accent",
            Blurb: "Sub-300ms responses for live UI interactions",
            Description: "High-throughput streaming model for inline edits, search summaries, and real-time classification pipelines.",
            ContextTokens: 1_000_000,
            MaxOutputTokens: 32_768,
            InputPricePerMillion: 0.15m,
            OutputPricePerMillion: 0.60m,
            LatencyMs: 240,
            Featured: false,
            Tag: "Fast",
            SupportsEffort: true,
            DefaultEffort: AiModelEffort.Low),
        new(
            Id: "llama-4-maverick",
            Name: "Llama 4 Maverick",
            ShortName: "Llama 4",
            Provider: "Meta",
            ProviderDotClass: "bg-series-3",
            Blurb: "Open-weights deployment for private VPCs",
            Description: "Open-weights mixture-of-experts model suited for self-hosted, zero-retention enterprise workspaces.",
            ContextTokens: 256_000,
            MaxOutputTokens: 16_384,
            InputPricePerMillion: 0.45m,
            OutputPricePerMillion: 1.40m,
            LatencyMs: 390,
            Featured: false,
            Tag: "Open weights",
            SupportsEffort: false,
            DefaultEffort: AiModelEffort.Medium),
    ];

    public static AiModelDescriptor FindOrDefault(IReadOnlyList<AiModelDescriptor>? models, string? id)
    {
        var list = models is { Count: > 0 } ? models : DefaultModels;
        if (!string.IsNullOrEmpty(id))
        {
            foreach (var m in list)
            {
                if (string.Equals(m.Id, id, StringComparison.Ordinal))
                {
                    return m;
                }
            }
        }
        return list[0];
    }

    public static string EffortLabel(AiModelEffort effort) => effort switch
    {
        AiModelEffort.Low => "Low",
        AiModelEffort.High => "High",
        _ => "Medium",
    };

    public static string FormatTokens(long tokens)
    {
        if (tokens >= 1_000_000) return (tokens / 1_000_000.0).ToString("0.#", CultureInfo.InvariantCulture) + "M";
        if (tokens >= 1_000) return (tokens / 1_000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
        return tokens.ToString(CultureInfo.InvariantCulture);
    }

    public static string FormatPricePerMillion(decimal price)
        => "$" + price.ToString("0.00", CultureInfo.InvariantCulture) + "/1M";

    public static int EstimateTokens(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        return Math.Max(1, (int)Math.Ceiling(text.Length / 4.0));
    }
}

/// <summary>Internal UI composition helpers shared by AI and Agent blocks.</summary>
internal static class AiBlockParts
{
    public static Div RenderWordDiffInline(string before, string after, string? containerClass = null, WordDiffOptions? options = null)
    {
        var diff = WordDiff.Compute(before, after, options);
        var spans = new NodeList(diff.Segments.Count);
        foreach (var seg in diff.Segments)
        {
            spans.Add(seg.Kind switch
            {
                WordDiffKind.Delete => new Span
                {
                    Class = "arc-ai-diff-del rounded px-1 py-0.5 bg-danger-subtle text-danger",
                    Children = [new UIText(seg.Text)],
                },
                WordDiffKind.Insert => new Span
                {
                    Class = "arc-ai-diff-ins rounded px-1 py-0.5 bg-success-subtle text-success font-medium",
                    Children = [new UIText(seg.Text)],
                },
                _ => new Span
                {
                    Class = "text-foreground",
                    Children = [new UIText(seg.Text)],
                },
            });
        }

        return new Div
        {
            Class = BlockParts.Cn("text-sm leading-relaxed whitespace-pre-wrap break-words", containerClass),
            Children = spans,
        };
    }

    public static NodeList HighlightMatches(string text, string? query, string highlightClass = "rounded bg-warning-subtle px-0.5 font-medium text-foreground")
    {
        var nodes = new NodeList();
        if (string.IsNullOrEmpty(text)) return nodes;
        if (string.IsNullOrWhiteSpace(query))
        {
            nodes.Add(new UIText(text));
            return nodes;
        }

        var needle = query.Trim();
        int idx = 0;
        while (idx < text.Length)
        {
            int hit = text.IndexOf(needle, idx, StringComparison.OrdinalIgnoreCase);
            if (hit < 0)
            {
                nodes.Add(new UIText(text[idx..]));
                break;
            }
            if (hit > idx)
            {
                nodes.Add(new UIText(text[idx..hit]));
            }
            nodes.Add(new Span
            {
                Class = highlightClass,
                Children = [new UIText(text.Substring(hit, needle.Length))],
            });
            idx = hit + needle.Length;
        }
        return nodes;
    }

    public static UIButton CitationPill(int number, bool active, Action onClick)
    {
        var btn = new UIButton
        {
            Class = active
                ? "arc-ai-cite inline-flex size-5 items-center justify-center rounded-pill border border-accent bg-accent text-[10px] font-semibold text-accent-foreground cursor-pointer align-middle mx-0.5"
                : "arc-ai-cite inline-flex size-5 items-center justify-center rounded-pill border border-border bg-surface-muted text-[10px] font-semibold text-secondary hover:border-accent hover:text-accent cursor-pointer align-middle mx-0.5",
            OnClick = _ => onClick(),
            Children = [new UIText(number.ToString(CultureInfo.InvariantCulture))],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        return btn;
    }

    public static Div SectionHeading(string label, string? trailing = null)
    {
        var children = new NodeList
        {
            new Span { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText(label)] },
        };
        if (!string.IsNullOrEmpty(trailing))
        {
            children.Add(new Span { Class = "text-[11px] text-secondary tabular-nums", Children = [new UIText(trailing)] });
        }
        return new Div { Class = "flex items-center justify-between gap-2", Children = children };
    }
}
