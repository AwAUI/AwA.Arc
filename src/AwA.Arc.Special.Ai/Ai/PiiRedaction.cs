using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Category of personal data detected by <see cref="PiiRedactor"/>.</summary>
public enum PiiType
{
    Name = 0,
    Email = 1,
    Phone = 2,
    Card = 3,
}

/// <summary>Workflow stage of <see cref="PiiRedaction"/>.</summary>
public enum PiiRedactionPhase
{
    Ready = 0,
    Scanning = 1,
    Redacted = 2,
    Replied = 3,
}

/// <summary>Detected sensitive span in source text.</summary>
public readonly record struct PiiMatch(PiiType Type, int Start, int End)
{
    public int Length => End - Start;
}

/// <summary>Redacted entity mapping an original sensitive value to its numbered placeholder token.</summary>
public sealed record PiiEntity(PiiType Type, int Start, int End, string Value, string Token);

/// <summary>Result of redacting a prompt.</summary>
public sealed record PiiRedactionResult(string SafePrompt, IReadOnlyList<PiiEntity> Entities);

/// <summary>
/// AOT-safe deterministic PII scanner, redactor, and local reply restorer (emails, Luhn-valid payment cards,
/// phone numbers, and known names).
/// </summary>
public static class PiiRedactor
{
    public static IReadOnlyList<PiiMatch> Detect(string? text, IEnumerable<string>? names = null)
    {
        if (string.IsNullOrEmpty(text)) return [];
        var found = new List<PiiMatch>();

        // 1. Emails
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] != '@') continue;
            int start = i - 1;
            while (start >= 0 && IsEmailChar(text[start])) start--;
            start++;
            int end = i + 1;
            bool hasDot = false;
            while (end < text.Length && (IsEmailChar(text[end]) || text[end] == '.'))
            {
                if (text[end] == '.') hasDot = true;
                end++;
            }
            while (end > i + 1 && text[end - 1] == '.') end--;
            if (start < i && end > i + 3 && hasDot)
            {
                found.Add(new PiiMatch(PiiType.Email, start, end));
                i = end;
            }
        }

        // 2. Card numbers (Luhn 13-19 digits) and phone numbers (7-15 digits)
        int pos = 0;
        while (pos < text.Length)
        {
            if (char.IsDigit(text[pos]) || (text[pos] == '+' && pos + 1 < text.Length && char.IsDigit(text[pos + 1])))
            {
                int start = pos;
                int digits = 0;
                while (pos < text.Length && (char.IsDigit(text[pos]) || text[pos] is '-' or ' ' or '(' or ')' or '+' or '.'))
                {
                    if (char.IsDigit(text[pos])) digits++;
                    pos++;
                }
                int end = pos;
                while (end > start && !char.IsDigit(text[end - 1])) end--;
                string slice = text.Substring(start, end - start);
                if (digits is >= 13 and <= 19 && PassesLuhn(slice))
                {
                    found.Add(new PiiMatch(PiiType.Card, start, end));
                }
                else if (digits is >= 7 and <= 15 && !IsIsoDate(slice))
                {
                    found.Add(new PiiMatch(PiiType.Phone, start, end));
                }
            }
            else
            {
                pos++;
            }
        }

        // 3. Explicit names
        if (names is not null)
        {
            foreach (var raw in names)
            {
                string name = raw?.Trim() ?? "";
                if (name.Length == 0) continue;
                int from = 0;
                while (from < text.Length)
                {
                    int at = text.IndexOf(name, from, StringComparison.OrdinalIgnoreCase);
                    if (at < 0) break;
                    int end = at + name.Length;
                    if (IsBoundary(text, at - 1) && IsBoundary(text, end))
                    {
                        found.Add(new PiiMatch(PiiType.Name, at, end));
                    }
                    from = end;
                }
            }
        }

        found.Sort(static (a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : b.Length.CompareTo(a.Length));
        var merged = new List<PiiMatch>(found.Count);
        int cursor = 0;
        foreach (var m in found)
        {
            if (m.Start >= cursor && m.Length > 0)
            {
                merged.Add(m);
                cursor = m.End;
            }
        }
        return merged;
    }

    public static PiiRedactionResult Redact(string? text, IEnumerable<PiiMatch>? matches)
    {
        text ??= "";
        var entities = new List<PiiEntity>();
        var counters = new int[4];
        var tokens = new Dictionary<(PiiType, string), string>();
        var sb = new StringBuilder(text.Length);
        int copied = 0;

        if (matches is not null)
        {
            foreach (var m in matches)
            {
                if (m.Start < copied || m.Start < 0 || m.End > text.Length || m.Length <= 0) continue;
                string value = text.Substring(m.Start, m.Length);
                var key = (m.Type, value.Trim().ToUpperInvariant());
                if (!tokens.TryGetValue(key, out string? token))
                {
                    string prefix = m.Type switch
                    {
                        PiiType.Name => "NAME",
                        PiiType.Email => "EMAIL",
                        PiiType.Phone => "PHONE",
                        _ => "CARD",
                    };
                    token = FormattableString.Invariant($"{prefix}_{++counters[(int)m.Type]}");
                    tokens[key] = token;
                }
                sb.Append(text, copied, m.Start - copied);
                sb.Append('[').Append(token).Append(']');
                entities.Add(new PiiEntity(m.Type, m.Start, m.End, value, token));
                copied = m.End;
            }
        }
        sb.Append(text, copied, text.Length - copied);
        return new PiiRedactionResult(sb.ToString(), entities);
    }

    public static string Restore(string? reply, IReadOnlyList<PiiEntity>? entities)
    {
        if (string.IsNullOrEmpty(reply) || entities is null || entities.Count == 0) return reply ?? "";
        string output = reply;
        for (int i = 0; i < entities.Count; i++)
        {
            output = output.Replace("[" + entities[i].Token + "]", entities[i].Value, StringComparison.Ordinal);
        }
        return output;
    }

    private static bool IsEmailChar(char c) => char.IsLetterOrDigit(c) || c is '.' or '_' or '%' or '+' or '-';

    private static bool IsBoundary(string s, int index)
        => index < 0 || index >= s.Length || !char.IsLetterOrDigit(s[index]);

    private static bool IsIsoDate(string s)
        => s.Length == 10 && s[4] == '-' && s[7] == '-';

    private static bool PassesLuhn(string s)
    {
        int sum = 0;
        bool alt = false;
        for (int i = s.Length - 1; i >= 0; i--)
        {
            if (!char.IsDigit(s[i])) continue;
            int n = s[i] - '0';
            if (alt)
            {
                n *= 2;
                if (n > 9) n -= 9;
            }
            sum += n;
            alt = !alt;
        }
        return sum > 0 && sum % 10 == 0;
    }
}

/// <summary>
/// Privacy-preserving AI prompt card that automatically detects names, emails, phones, and payment cards,
/// masks them with numbered placeholders before sending, and locally restores them in the model reply.
/// </summary>
public sealed partial class PiiRedaction : Component
{
    private const string DefaultMessage =
        "Please refund Clara Chen (clara.chen@acme.io, +1 415-555-0192) on card 4532-0151-1283-0366 for invoice #8841.";

    private static readonly IReadOnlyList<string> s_defaultNames = ["Clara Chen", "Maya Lin", "Alex Rivera"];

    private readonly State<string> _message = new(DefaultMessage);
    private readonly State<bool> _showOriginal = new(false);
    private readonly State<PiiRedactionPhase> _phase = new(PiiRedactionPhase.Redacted);
    private readonly State<string?> _reply = new((string?)null);
    private IDisposable? _timer;
    private bool _synced;

    /// <summary>Initial user message to scan and redact.</summary>
    public string? Message { get; set; }

    /// <summary>Known customer/user names to flag in addition to emails, phones, and cards.</summary>
    public IReadOnlyList<string>? Names { get; set; }

    /// <summary>Model badge label.</summary>
    public string ModelName { get; set; } = "Claude Sonnet 4";

    /// <summary>Allows editing the message inline to test live detection.</summary>
    public bool IsEditable { get; set; } = true;

    /// <summary>Initial state of the Show original / Masked toggle.</summary>
    public bool ShowOriginal { get; set; }

    /// <summary>Invoked when a prompt is redacted.</summary>
    public Action<PiiRedactionResult>? OnRedacted { get; set; }

    /// <summary>Invoked when a model reply has local entities restored.</summary>
    public Action<string>? OnReplyRestored { get; set; }

    /// <summary>Invoked when the redaction phase changes.</summary>
    public Action<PiiRedactionPhase>? OnPhaseChanged { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void SetPhase(PiiRedactionPhase next)
    {
        if (_phase.Peek() == next) return;
        _phase.Value = next;
        OnPhaseChanged?.Invoke(next);
    }

    private void SendSafely(PiiRedactionResult redaction)
    {
        _timer?.Dispose();
        _timer = null;
        OnRedacted?.Invoke(redaction);
        SetPhase(PiiRedactionPhase.Scanning);

        string template = redaction.Entities.Count > 0
            ? FormattableString.Invariant($"Refund queued for [{redaction.Entities[0].Token}]. Confirmation receipt dispatched safely without exposing raw PII to the model.")
            : "Request processed with zero sensitive fields detected.";

        var clock = Root?.Clock;
        if (clock is null)
        {
            FinishReply(template, redaction.Entities);
            return;
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(550), () =>
        {
            _timer = null;
            if (!IsMounted) return;
            FinishReply(template, redaction.Entities);
        });
    }

    private void FinishReply(string modelReply, IReadOnlyList<PiiEntity> entities)
    {
        string restored = PiiRedactor.Restore(modelReply, entities);
        _reply.Value = restored;
        SetPhase(PiiRedactionPhase.Replied);
        OnReplyRestored?.Invoke(restored);
    }

    private static string PillClass(PiiType type) => type switch
    {
        PiiType.Email => "bg-accent-subtle text-accent border-accent/30",
        PiiType.Phone => "bg-warning-subtle text-warning border-warning/30",
        PiiType.Card => "bg-danger-subtle text-danger border-danger/30",
        _ => "bg-success-subtle text-success border-success/30",
    };

    protected override Node Build()
    {
        if (!_synced)
        {
            _synced = true;
            if (Message is not null) _message.Value = Message;
            _showOriginal.Value = ShowOriginal;
        }

        string message = _message.Value;
        bool showOriginal = _showOriginal.Value;
        var phase = _phase.Value;
        string? reply = _reply.Value;

        var names = Names is { Count: > 0 } ? Names : s_defaultNames;
        var matches = PiiRedactor.Detect(message, names);
        var result = PiiRedactor.Redact(message, matches);

        // Build inline highlighted tokens
        var renderedSpans = new NodeList();
        int cursor = 0;
        for (int i = 0; i < result.Entities.Count; i++)
        {
            var e = result.Entities[i];
            if (e.Start > cursor)
            {
                renderedSpans.Add(new UIText(message.Substring(cursor, e.Start - cursor)));
            }
            renderedSpans.Add(new Span
            {
                Class = ArcSpecialAiParts.Cn("mx-0.5 inline-flex items-center rounded px-1.5 py-0.5 font-mono text-[11px] font-medium border", PillClass(e.Type)),
                Children = [new UIText(showOriginal ? e.Value : "[" + e.Token + "]")],
            });
            cursor = e.End;
        }
        if (cursor < message.Length)
        {
            renderedSpans.Add(new UIText(message.Substring(cursor)));
        }

        var toggleBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _showOriginal.Value = !_showOriginal.Peek(),
            Children =
            [
                ArcSpecialAiParts.Glyph(showOriginal ? ArcIcons.EyeOff : ArcIcons.Eye, "size-3 shrink-0"),
                new UIText(showOriginal ? "Mask PII" : "Reveal original"),
            ],
        };
        toggleBtn.Attributes["data-slot"] = "arc-pii-redaction-toggle";

        var sendBtn = new UIButton
        {
            Disabled = phase == PiiRedactionPhase.Scanning,
            Class = "inline-flex h-7 items-center gap-1.5 rounded-pill bg-accent px-3 text-[11px] font-medium text-accent-foreground disabled:opacity-50 cursor-pointer",
            OnClick = _ => SendSafely(result),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.ShieldCheck, "size-3 shrink-0"),
                new UIText(phase == PiiRedactionPhase.Scanning ? "Sending masked..." : "Send safe prompt"),
            ],
        };
        sendBtn.Attributes["data-slot"] = "arc-pii-redaction-send";

        var children = new NodeList
        {
            new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.ShieldCheck, "size-4 shrink-0 text-success"),
                            new UIText("PII Shield") { Class = "text-sm font-semibold text-foreground" },
                            new Span
                            {
                                Class = "rounded-pill bg-success-subtle px-2 py-0.5 text-[11px] font-medium text-success tabular-nums",
                                Children = [new UIText(FormattableString.Invariant($"{result.Entities.Count} masked"))],
                            },
                        ],
                    },
                    new Div { Class = "flex items-center gap-1.5", Children = [toggleBtn, sendBtn] },
                ],
            },
            new Div
            {
                Class = "rounded-panel border border-border-subtle bg-background p-3 text-xs leading-relaxed text-foreground",
                Children = renderedSpans,
            },
        };

        if (IsEditable)
        {
            var editor = new UIInput
            {
                Value = message,
                Placeholder = "Type a message with an email, phone, or card number...",
                Class = "w-full rounded-control border border-border-subtle bg-surface-muted/50 px-3 py-1.5 text-xs text-secondary outline-none focus:border-border-strong",
                OnInput = e =>
                {
                    _message.Value = e.Value;
                    _reply.Value = null;
                    SetPhase(PiiRedactionPhase.Redacted);
                },
            };
            editor.Attributes["data-slot"] = "arc-pii-redaction-input";
            children.Add(editor);
        }

        if (!string.IsNullOrEmpty(reply))
        {
            var replyBox = new Div
            {
                Class = "flex flex-col gap-1 rounded-panel border border-success/30 bg-success-subtle/40 p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-[11px] text-success font-medium",
                        Children =
                        [
                            new UIText("Restored locally from " + ModelName),
                            new UIText("0 PII leaked"),
                        ],
                    },
                    new UIText(reply) { Class = "text-xs text-foreground leading-relaxed" },
                ],
            };
            replyBox.Attributes["data-slot"] = "arc-pii-redaction-reply";
            children.Add(replyBox);
        }

        var root = new Div { Children = children };
        return ArcSpecialAiParts.Style(
            root,
            "arc-pii-redaction",
            "flex w-full max-w-2xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }
}
