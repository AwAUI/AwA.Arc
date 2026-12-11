using System;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle phase of an AI response tracked by <see cref="GenerationStats"/>.</summary>
public enum GenerationStatus
{
    /// <summary>Nothing has been sent yet: every value reads a dash.</summary>
    Idle = 0,

    /// <summary>The request is out and no token has arrived: time to first token counts live.</summary>
    Waiting = 1,

    /// <summary>Tokens are arriving: output, speed and cost count up and the sparkline draws.</summary>
    Streaming = 2,

    /// <summary>The response finished: every value settles on its exact number ("Done in 4.18s").</summary>
    Done = 3,

    /// <summary>Backward-compatible alias for <see cref="Done"/>.</summary>
    Complete = Done,

    /// <summary>The request failed: "Failed", with the reason and Retry in a row under the stats.</summary>
    Error = 4,

    /// <summary>The person stopped the response ("Stopped at 1.90s").</summary>
    Stopped = 5,
}

/// <summary>Visual layout mode for <see cref="GenerationStats"/>.</summary>
public enum GenerationStatsVariant
{
    /// <summary>A bordered card with four cells, for dev panels and run views.</summary>
    Card = 0,

    /// <summary>One quiet wrapping line for the space under a chat message; the breakdown opens as a panel below it.</summary>
    Inline = 1,
}

/// <summary>
/// The model that answered: its name as people know it, your key for its provider, its API id and, optionally, its mark.
/// </summary>
public sealed class GenerationModel
{
    /// <summary>Creates an empty model; set <see cref="Name"/> before showing it.</summary>
    public GenerationModel()
    {
    }

    /// <summary>Creates a model.</summary>
    /// <param name="name">The name as people know it.</param>
    /// <param name="provider">Your key for the provider, written as given into the copied JSON; null leaves it out.</param>
    /// <param name="id">The API id that goes into the copied JSON.</param>
    public GenerationModel(string name, string? provider = null, string? id = null)
    {
        Name = name ?? string.Empty;
        Provider = provider;
        Id = id;
    }

    /// <summary>The name as people know it; the strip is named after it and its monogram is the name's first letter.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Your key for the provider, written as given into the copied JSON; null or empty leaves it out.</summary>
    public string? Provider { get; set; }

    /// <summary>The API id, written into the copied JSON.</summary>
    public string? Id { get; set; }

    /// <summary>An optional stroked SVG mark drawn as the model's mark; null draws a rounded monogram.</summary>
    public SvgDocument? Mark { get; set; }

    /// <summary>The mark's tint color; null uses the secondary foreground color.</summary>
    public Color? MarkColor { get; set; }

    /// <inheritdoc />
    public override string ToString() => Name;
}

/// <summary>
/// The token usage and timing of one response, all optional. Make a new one (or a copy with <c>with</c>) whenever a value
/// changes: update <see cref="OutputTokens"/> as chunks arrive, set <see cref="Ttft"/> on the first token and
/// <see cref="Duration"/> on the last. Speed and cost are derived unless you pass <see cref="TokensPerSecond"/> or
/// <see cref="CostUsd"/>. Also supports the legacy 6-argument positional constructor and millisecond aliases.
/// </summary>
public sealed record GenerationUsage
{
    /// <summary>Creates an empty usage record (all fields unset).</summary>
    public GenerationUsage()
    {
    }

    /// <summary>Backward-compatible positional constructor accepting token counts and millisecond timings.</summary>
    public GenerationUsage(
        long inputTokens,
        long cachedTokens = 0,
        long outputTokens = 0,
        long reasoningTokens = 0,
        double timeToFirstTokenMs = 0,
        double durationMs = 0)
    {
        InputTokens = inputTokens;
        CachedTokens = cachedTokens;
        OutputTokens = outputTokens;
        ReasoningTokens = reasoningTokens;
        Ttft = timeToFirstTokenMs > 0 ? TimeSpan.FromMilliseconds(timeToFirstTokenMs) : null;
        Duration = durationMs > 0 ? TimeSpan.FromMilliseconds(durationMs) : null;
    }

    /// <summary>Input (prompt) tokens, cached ones included.</summary>
    public long? InputTokens { get; init; }

    /// <summary>The part of the input read from the prompt cache.</summary>
    public long? CachedTokens { get; init; }

    /// <summary>Output tokens so far, reasoning tokens not included.</summary>
    public long? OutputTokens { get; init; }

    /// <summary>Reasoning (thinking) tokens; they bill at the output rate.</summary>
    public long? ReasoningTokens { get; init; }

    /// <summary>Time to the first token, from when the request was sent.</summary>
    public TimeSpan? Ttft { get; init; }

    /// <summary>Total time, from when the request was sent to the last token.</summary>
    public TimeSpan? Duration { get; init; }

    /// <summary>The speed your provider reports; null derives it from the output tokens and the generation time.</summary>
    public double? TokensPerSecond { get; init; }

    /// <summary>The cost your provider reports, in US dollars; null derives it from <see cref="GenerationStats.Pricing"/>.</summary>
    public double? CostUsd { get; init; }

    /// <summary>Backward-compatible millisecond alias for <see cref="Ttft"/>.</summary>
    public double? TimeToFirstTokenMs
    {
        get => Ttft?.TotalMilliseconds;
        init => Ttft = value is { } ms ? TimeSpan.FromMilliseconds(ms) : null;
    }

    /// <summary>Backward-compatible millisecond alias for <see cref="Duration"/>.</summary>
    public double? DurationMs
    {
        get => Duration?.TotalMilliseconds;
        init => Duration = value is { } ms ? TimeSpan.FromMilliseconds(ms) : null;
    }

    /// <summary>Backward-compatible deconstruction into token counts and millisecond timings.</summary>
    public void Deconstruct(
        out long inputTokens,
        out long cachedTokens,
        out long outputTokens,
        out long reasoningTokens,
        out double timeToFirstTokenMs,
        out double durationMs)
    {
        inputTokens = InputTokens ?? 0;
        cachedTokens = CachedTokens ?? 0;
        outputTokens = OutputTokens ?? 0;
        reasoningTokens = ReasoningTokens ?? 0;
        timeToFirstTokenMs = Ttft?.TotalMilliseconds ?? 0;
        durationMs = Duration?.TotalMilliseconds ?? 0;
    }
}

/// <summary>Prices in US dollars per million tokens. Reasoning tokens bill at the output rate.</summary>
public sealed record GenerationPricing
{
    /// <summary>Creates prices.</summary>
    public GenerationPricing()
    {
    }

    /// <summary>Creates prices.</summary>
    /// <param name="input">Input, per million tokens.</param>
    /// <param name="output">Output, per million tokens.</param>
    /// <param name="cachedInput">Cached input, per million tokens; null bills cached tokens at the input rate.</param>
    public GenerationPricing(double input, double output, double? cachedInput = null)
    {
        Input = input;
        Output = output;
        CachedInput = cachedInput;
    }

    /// <summary>Input, per million tokens.</summary>
    public double Input { get; init; }

    /// <summary>Cached input, per million tokens; null bills cached tokens at the input rate.</summary>
    public double? CachedInput { get; init; }

    /// <summary>Output (and reasoning), per million tokens.</summary>
    public double Output { get; init; }

    /// <summary>Backward-compatible alias for <see cref="Input"/>.</summary>
    public double InputPerMillion
    {
        get => Input;
        init => Input = value;
    }

    /// <summary>Backward-compatible alias for <see cref="CachedInput"/> (defaults to <see cref="Input"/> when unset).</summary>
    public double CachedInputPerMillion
    {
        get => CachedInput ?? Input;
        init => CachedInput = value;
    }

    /// <summary>Backward-compatible alias for <see cref="Output"/>.</summary>
    public double OutputPerMillion
    {
        get => Output;
        init => Output = value;
    }
}

/// <summary>Event data for <see cref="GenerationStats.DetailsToggled"/>.</summary>
public sealed class GenerationStatsDetailsToggledEventArgs : EventArgs
{
    /// <summary>Creates the event data.</summary>
    public GenerationStatsDetailsToggledEventArgs(bool isExpanded)
    {
        IsExpanded = isExpanded;
    }

    /// <summary>Whether the breakdown is now open.</summary>
    public bool IsExpanded { get; }
}
