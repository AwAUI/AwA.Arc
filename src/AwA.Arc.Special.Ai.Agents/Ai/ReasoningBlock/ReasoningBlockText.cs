using System;
using System.Collections.Generic;
using System.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure text and duration helpers for <see cref="ReasoningBlock"/>
/// (1:1 port of <c>TKCode.Arc.ReasoningBlockText</c> and <c>AiDuration.WholeSecondsFloor</c>).
/// </summary>
public static class ReasoningBlockText
{
    /// <summary>
    /// Official 4-step chain-of-thought reasoning sample used by default simulations and gallery showcases.
    /// </summary>
    public const string DefaultReasoning =
        "**Reading the webhook handler**\n\nThe handler in api/billing/webhook.ts checks the signature and then calls fulfillOrder for every invoice.paid event. Nothing records which events it already handled, so a redelivered event runs the whole path again.\n\n" +
        "**Checking when Stripe retries**\n\nStripe sends an event again when the endpoint times out or answers with an error. The logs show fulfillOrder taking 11 seconds, because the receipt PDF renders before the handler answers.\n\n" +
        "**Tracing the second charge**\n\nEvery double charge lines up with a redelivery. Each retry calls createUsageCharge again with a key built from Date.now(), so Stripe sees a new request instead of a repeat.\n\n" +
        "**Choosing a fix**\n\nRecord event.id in a processed_events table inside the same transaction, derive the idempotency key from the invoice id, and move the receipt render to a queue so the handler answers in well under a second.";

    /// <summary>Whole seconds, rounded down (never negative) — 1:1 with <c>AiDuration.WholeSecondsFloor</c>.</summary>
    public static long WholeSecondsFloor(TimeSpan span)
        => Math.Max(0L, (long)Math.Floor(span.TotalMilliseconds / 1000.0));

    /// <summary>
    /// The tail of the latest reasoning for the streaming preview: whitespace folded to single spaces, and when longer than
    /// <paramref name="max"/> characters, keeps the newest words from a word start behind an ellipsis (<c>…</c>).
    /// </summary>
    public static string Tail(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text) || max <= 0)
        {
            return string.Empty;
        }
        var folded = new StringBuilder(text.Length);
        bool space = false;
        foreach (char c in text.AsSpan().Trim())
        {
            if (char.IsWhiteSpace(c))
            {
                space = true;
                continue;
            }
            if (space && folded.Length > 0)
            {
                folded.Append(' ');
            }
            space = false;
            folded.Append(c);
        }
        if (folded.Length <= max)
        {
            return folded.ToString();
        }
        int start = folded.Length - max;
        string whole = folded.ToString();
        int gap = whole.IndexOf(' ', start);
        return "…" + (gap < 0 ? whole[start..] : whole[(gap + 1)..]);
    }

    /// <summary>
    /// Splits streamed reasoning into steps: blank lines split paragraphs, and a line written as <c>**Heading**</c> or
    /// <c>## Heading</c> starts a new step. A heading still streaming in (an opening <c>**</c> with no closing one on the
    /// last line) is left out until complete so raw asterisks never show.
    /// </summary>
    public static List<ReasoningStep> Parse(string? reasoning)
    {
        var steps = new List<ReasoningStep>();
        if (string.IsNullOrWhiteSpace(reasoning))
        {
            return steps;
        }

        string normalized = reasoning.Contains('\r') ? reasoning.Replace("\r\n", "\n").Replace('\r', '\n') : reasoning;
        string[] lines = normalized.Split('\n');
        string? heading = null;
        var body = new StringBuilder();
        bool started = false;

        void Flush()
        {
            if (started || body.Length > 0)
            {
                steps.Add(new ReasoningStep(heading, body.ToString().Trim()));
            }
            heading = null;
            body.Clear();
            started = false;
        }

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            bool isLast = i == lines.Length - 1;
            if (line.Length == 0)
            {
                if (body.Length > 0 && body[^1] != '\n')
                {
                    body.Append("\n\n");
                }
                continue;
            }
            if (TryHeading(line, out string title))
            {
                Flush();
                heading = title;
                started = true;
                continue;
            }
            if (isLast && line.StartsWith("**", StringComparison.Ordinal))
            {
                // A heading that has not finished streaming.
                Flush();
                started = false;
                continue;
            }
            if (body.Length > 0 && body[^1] != '\n')
            {
                body.Append(' ');
            }
            body.Append(line);
        }

        Flush();
        return steps;
    }

    /// <summary>
    /// The reasoning as plain text for the clipboard: each step's heading over its text, steps apart by a blank line.
    /// </summary>
    public static string PlainText(IEnumerable<ReasoningStep> steps)
    {
        var text = new StringBuilder();
        foreach (var step in steps)
        {
            if (text.Length > 0)
            {
                text.Append("\n\n");
            }
            if (!string.IsNullOrEmpty(step.Heading))
            {
                text.Append(step.Heading);
                if (!string.IsNullOrEmpty(step.Text))
                {
                    text.Append('\n');
                }
            }
            if (!string.IsNullOrEmpty(step.Text))
            {
                text.Append(step.Text);
            }
        }
        return text.ToString();
    }

    private static bool TryHeading(string line, out string title)
    {
        title = string.Empty;
        if (line.StartsWith("## ", StringComparison.Ordinal))
        {
            title = line[3..].Trim();
            return title.Length > 0;
        }
        if (line.Length > 4 && line.StartsWith("**", StringComparison.Ordinal) && line.EndsWith("**", StringComparison.Ordinal))
        {
            title = line[2..^2].Trim();
            return title.Length > 0;
        }
        return false;
    }
}
