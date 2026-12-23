using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc;

/// <summary>
/// A structured token inside <see cref="TokenTextEditor.Text"/> spanning <see cref="Start"/>..<see cref="End"/>.
/// </summary>
public sealed record TokenSpan(string Kind, string Id, string Label, int Start, int End)
{
    /// <summary>Character length covered by this token.</summary>
    public int Length => End - Start;
}

/// <summary>Where a <see cref="TokenTrigger"/> symbol may open an active query.</summary>
public enum TokenTriggerPosition
{
    Anywhere,
    AfterWhitespaceOrLineStart,
    LineStart,
}

/// <summary>Descriptor for a trigger character (e.g. <c>@</c>, <c>#</c>, <c>/</c>) in <see cref="TokenTextEditor"/>.</summary>
public sealed record TokenTrigger(
    char Symbol,
    string Kind,
    TokenTriggerPosition Position = TokenTriggerPosition.AfterWhitespaceOrLineStart,
    bool AllowSpacesInQuery = false,
    int MaxQuerySpaces = 1,
    bool IsEnabled = true);

/// <summary>Active trigger query state detected at the end of the text/caret.</summary>
public sealed record TokenTriggerState(TokenTrigger Trigger, int Start, int End, string Query);

/// <summary>
/// Multi-line text editor that tracks structured <see cref="Tokens"/> (commands, variables, mentions) alongside plain
/// <see cref="Text"/>, detects active trigger queries (<see cref="Triggers"/>), renders inline removable token pills,
/// and supports atomic Backspace removal and Enter submission.
/// </summary>
public sealed partial class TokenTextEditor : Component
{
    private ControllableState<string> _text => field ??= new(StringComparer.Ordinal);
    private ControllableState<IReadOnlyList<TokenSpan>> _tokens => field ??= new(TokenListComparer.Instance);
    private Ref<Element> _editorRef => field ??= new();
    private TokenTriggerState? _lastReportedTrigger;

    /// <summary>Controlled plain text (including token text).</summary>
    public string? Text { get; set; }

    /// <summary>Initial plain text when uncontrolled.</summary>
    public string DefaultText { get; set; } = "";

    /// <summary>Callback invoked when plain text changes.</summary>
    public Action<string>? TextChanged { get; set; }

    /// <summary>Controlled token spans inside <see cref="Text"/>.</summary>
    public IReadOnlyList<TokenSpan>? Tokens { get; set; }

    /// <summary>Initial token spans when uncontrolled.</summary>
    public IReadOnlyList<TokenSpan>? DefaultTokens { get; set; }

    /// <summary>Callback invoked when the token span list changes.</summary>
    public Action<IReadOnlyList<TokenSpan>>? TokensChanged { get; set; }

    /// <summary>Trigger definitions scanned while typing.</summary>
    public IReadOnlyList<TokenTrigger> Triggers { get; set; } = Array.Empty<TokenTrigger>();

    /// <summary>Callback invoked whenever the active <see cref="TokenTriggerState"/> changes (null when no trigger is active).</summary>
    public Action<TokenTriggerState?>? TriggerChanged { get; set; }

    /// <summary>When true, pressing Enter without Shift invokes <see cref="OnSubmit"/>.</summary>
    public bool SubmitOnEnter { get; set; } = true;

    /// <summary>Callback invoked on submit with current text and tokens.</summary>
    public Action<string, IReadOnlyList<TokenSpan>>? OnSubmit { get; set; }

    /// <summary>Optional key-down interceptor called before editor handling (set <c>e.PreventDefault()</c> to consume).</summary>
    public Action<KeyEvent>? OnEditorKeyDown { get; set; }

    /// <summary>Minimum visible rows (default 2).</summary>
    public int MinLines { get; set; } = 2;

    /// <summary>Maximum visible rows (default 6).</summary>
    public int MaxLines { get; set; } = 6;

    /// <summary>Placeholder hint shown when empty.</summary>
    public string? Placeholder { get; set; } = "Type a message...";

    /// <summary>Shows a subtle token pill strip summarizing active structured tokens (default true).</summary>
    public bool ShowTokenBar { get; set; } = true;

    /// <summary>Disables editing.</summary>
    public bool Disabled { get; set; }

    /// <summary>Read-only mode.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Optional external ref for the inner textarea element.</summary>
    public Ref<Element>? EditorRef { get; set; }

    /// <summary>Additional Tailwind classes merged onto the container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string currentText = _text.Sync(Text is not null, Text ?? "", DefaultText, TextChanged);
        var currentTokens = _tokens.Sync(
            Tokens is not null,
            Tokens ?? Array.Empty<TokenSpan>(),
            DefaultTokens ?? Array.Empty<TokenSpan>(),
            TokensChanged);

        var activeTrigger = DetectTrigger(currentText, currentText.Length, Triggers ?? Array.Empty<TokenTrigger>(), currentTokens);

        UseEffect(() =>
        {
            if (!Equals(_lastReportedTrigger, activeTrigger))
            {
                _lastReportedTrigger = activeTrigger;
                TriggerChanged?.Invoke(activeTrigger);
            }
            return null;
        }, activeTrigger);

        int minLines = Math.Max(1, MinLines);
        int maxLines = Math.Max(minLines, MaxLines);
        int lineCount = CountLines(currentText);
        int visibleLines = Math.Clamp(lineCount, minLines, maxLines);
        int minHeightPx = visibleLines * 22 + 12;

        var textarea = new UITextArea
        {
            Ref = EditorRef ?? _editorRef,
            Value = currentText,
            Placeholder = Placeholder,
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Role = Role.TextBox,
            Class = "w-full resize-none border-0 bg-transparent px-3 py-2 text-sm leading-[22px] text-foreground placeholder:text-muted outline-none disabled:cursor-not-allowed",
            Style = "min-height: " + minHeightPx.ToString(CultureInfo.InvariantCulture) + "px;",
            OnInput = e => HandleTextEdit(currentText, e.Value, currentTokens),
            OnKeyDown = e =>
            {
                OnEditorKeyDown?.Invoke(e);
                if (e.DefaultPrevented || Disabled || ReadOnly) return;

                if (string.Equals(e.Key, "Backspace", StringComparison.Ordinal) && currentTokens.Count > 0)
                {
                    // Atomic removal if text ends right at a token boundary
                    var last = currentTokens[currentTokens.Count - 1];
                    if (last.End == currentText.Length)
                    {
                        e.PreventDefault();
                        RemoveToken(currentText, currentTokens, currentTokens.Count - 1);
                        return;
                    }
                }

                if (SubmitOnEnter &&
                    string.Equals(e.Key, "Enter", StringComparison.Ordinal) &&
                    !e.Modifiers.HasFlag(KeyModifiers.Shift))
                {
                    e.PreventDefault();
                    OnSubmit?.Invoke(currentText, currentTokens);
                }
            },
        };
        textarea.Attributes["data-slot"] = "arc-token-editor-input";
        textarea.Attributes["rows"] = visibleLines.ToString(CultureInfo.InvariantCulture);

        var children = new NodeList { textarea };

        if (ShowTokenBar && currentTokens.Count > 0)
        {
            var bar = new Div { Class = "flex flex-wrap items-center gap-1.5 border-t border-border-subtle px-3 py-2" };
            bar.Attributes["data-slot"] = "arc-token-editor-tokens";

            for (int i = 0; i < currentTokens.Count; i++)
            {
                int idx = i;
                var tok = currentTokens[i];
                bool isChannel = string.Equals(tok.Kind, "Channel", StringComparison.OrdinalIgnoreCase);

                var pill = new Div
                {
                    Key = tok.Id + "-" + tok.Start.ToString(CultureInfo.InvariantCulture),
                    Class = ArcParts.Cn(
                        "inline-flex items-center gap-1 rounded-pill px-2 py-0.5 text-xs font-medium",
                        isChannel
                            ? "bg-surface-muted text-foreground"
                            : "bg-accent-subtle text-accent"),
                    Children = [new UIText(tok.Label)],
                };
                pill.Attributes["data-slot"] = "arc-token-pill";
                pill.Attributes["data-kind"] = tok.Kind;

                if (!Disabled && !ReadOnly)
                {
                    var rm = new UIButton
                    {
                        Class = "inline-flex size-3.5 items-center justify-center rounded-pill opacity-70 hover:opacity-100 cursor-pointer",
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            RemoveToken(currentText, currentTokens, idx);
                        },
                        Children = [ArcParts.Glyph(ArcIcons.X, "size-2.5 pointer-events-none")],
                    };
                    rm.Attributes["type"] = "button";
                    rm.Attributes["aria-label"] = "Remove " + tok.Label;
                    pill.Children.Add(rm);
                }

                bar.Children.Add(pill);
            }
            children.Add(bar);
        }

        var root = ArcParts.Style(
            new Div { Children = children },
            "arc-token-text-editor",
            ArcParts.Cn(
                "flex w-full flex-col overflow-hidden rounded-control border border-border-strong bg-surface transition-colors focus-within:border-foreground",
                Disabled ? "pointer-events-none bg-surface-muted opacity-50" : null),
            Class,
            Rest);
        if (activeTrigger is not null)
        {
            root.Attributes["data-trigger-kind"] = activeTrigger.Trigger.Kind;
        }
        return root;
    }

    /// <summary>Pure helper that replaces a trigger range with a structured token + trailing space.</summary>
    public static (string NextText, IReadOnlyList<TokenSpan> NextTokens) ApplyInsertToken(
        string text,
        IReadOnlyList<TokenSpan> tokens,
        TokenTriggerState triggerState,
        string id,
        string label)
    {
        string tokenText = triggerState.Trigger.Symbol + label;
        int start = Math.Clamp(triggerState.Start, 0, text.Length);
        int end = Math.Clamp(triggerState.End, start, text.Length);
        string before = text.Substring(0, start);
        string after = text.Substring(end);
        bool addSpace = after.Length == 0 || !char.IsWhiteSpace(after[0]);
        string inserted = addSpace ? tokenText + " " : tokenText;
        string nextText = before + inserted + after;

        int delta = inserted.Length - (end - start);
        var nextTokens = new List<TokenSpan>(tokens.Count + 1);
        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            if (t.End <= start)
            {
                nextTokens.Add(t);
            }
            else if (t.Start >= end)
            {
                nextTokens.Add(t with { Start = t.Start + delta, End = t.End + delta });
            }
        }
        nextTokens.Add(new TokenSpan(triggerState.Trigger.Kind, id, label, start, start + tokenText.Length));
        nextTokens.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        return (nextText, nextTokens);
    }

    /// <summary>Detects an active trigger query immediately preceding <paramref name="caret"/>.</summary>
    public static TokenTriggerState? DetectTrigger(
        string text,
        int caret,
        IReadOnlyList<TokenTrigger> triggers,
        IReadOnlyList<TokenSpan> existingTokens)
    {
        if (string.IsNullOrEmpty(text) || triggers.Count == 0) return null;
        int pos = Math.Clamp(caret, 0, text.Length);
        if (pos == 0) return null;

        // Walk backward to find nearest trigger symbol on current line
        int scan = pos - 1;
        int spaces = 0;
        while (scan >= 0)
        {
            char c = text[scan];
            if (c == '\n' || c == '\r') break;

            // Stop if we enter an existing token
            if (IsInsideToken(scan, existingTokens)) break;

            for (int t = 0; t < triggers.Count; t++)
            {
                var trig = triggers[t];
                if (!trig.IsEnabled || trig.Symbol != c) continue;

                bool positionValid = trig.Position switch
                {
                    TokenTriggerPosition.Anywhere => true,
                    TokenTriggerPosition.LineStart => scan == 0 || text[scan - 1] is '\n' or '\r',
                    _ => scan == 0 || char.IsWhiteSpace(text[scan - 1]),
                };

                if (positionValid && (spaces == 0 || (trig.AllowSpacesInQuery && spaces <= trig.MaxQuerySpaces)))
                {
                    string query = text.Substring(scan + 1, pos - scan - 1);
                    return new TokenTriggerState(trig, scan, pos, query);
                }
            }

            if (c == ' ')
            {
                spaces++;
                if (spaces > 2) break;
            }
            scan--;
        }

        return null;
    }

    private void HandleTextEdit(string oldText, string newText, IReadOnlyList<TokenSpan> currentTokens)
    {
        var updatedTokens = ReconcileTokens(oldText, newText, currentTokens);
        _text.Set(newText);
        _tokens.Set(updatedTokens);
    }

    private void RemoveToken(string text, IReadOnlyList<TokenSpan> tokens, int index)
    {
        if ((uint)index >= (uint)tokens.Count) return;
        var target = tokens[index];
        int start = Math.Clamp(target.Start, 0, text.Length);
        int end = Math.Clamp(target.End, start, text.Length);
        if (end < text.Length && text[end] == ' ') end++;

        string nextText = text.Remove(start, end - start);
        int removedLen = end - start;
        var nextTokens = new List<TokenSpan>(tokens.Count - 1);
        for (int i = 0; i < tokens.Count; i++)
        {
            if (i == index) continue;
            var t = tokens[i];
            if (t.Start >= end)
            {
                nextTokens.Add(t with { Start = t.Start - removedLen, End = t.End - removedLen });
            }
            else if (t.End <= start)
            {
                nextTokens.Add(t);
            }
        }
        _text.Set(nextText);
        _tokens.Set(nextTokens);
    }

    private static List<TokenSpan> ReconcileTokens(string oldText, string newText, IReadOnlyList<TokenSpan> tokens)
    {
        if (tokens.Count == 0) return new List<TokenSpan>();
        // Compute minimal prefix/suffix diff to adjust token offsets or dissolve edited tokens
        int prefix = 0;
        int minLen = Math.Min(oldText.Length, newText.Length);
        while (prefix < minLen && oldText[prefix] == newText[prefix]) prefix++;

        int oldEnd = oldText.Length;
        int newEnd = newText.Length;
        while (oldEnd > prefix && newEnd > prefix && oldText[oldEnd - 1] == newText[newEnd - 1])
        {
            oldEnd--;
            newEnd--;
        }

        int delta = newText.Length - oldText.Length;
        var result = new List<TokenSpan>(tokens.Count);
        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            if (t.End <= prefix)
            {
                result.Add(t);
            }
            else if (t.Start >= oldEnd)
            {
                result.Add(t with { Start = t.Start + delta, End = t.End + delta });
            }
            // Otherwise edit touched inside token -> dissolve it cleanly
        }
        return result;
    }

    private static bool IsInsideToken(int index, IReadOnlyList<TokenSpan> tokens)
    {
        for (int i = 0; i < tokens.Count; i++)
        {
            if (index >= tokens[i].Start && index < tokens[i].End) return true;
        }
        return false;
    }

    private static int CountLines(string text)
    {
        int lines = 1;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n') lines++;
        }
        return lines;
    }

    private sealed class TokenListComparer : IEqualityComparer<IReadOnlyList<TokenSpan>>
    {
        internal static readonly TokenListComparer Instance = new();

        public bool Equals(IReadOnlyList<TokenSpan>? x, IReadOnlyList<TokenSpan>? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null || x.Count != y.Count) return false;
            for (int i = 0; i < x.Count; i++)
            {
                if (!x[i].Equals(y[i])) return false;
            }
            return true;
        }

        public int GetHashCode(IReadOnlyList<TokenSpan> obj)
        {
            var hash = new HashCode();
            for (int i = 0; i < obj.Count; i++) hash.Add(obj[i]);
            return hash.ToHashCode();
        }
    }
}
