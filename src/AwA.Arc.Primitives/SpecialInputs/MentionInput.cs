using System;
using System.Collections.Generic;
using System.Text;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Mention target kind: person (<c>@</c>) or channel (<c>#</c>).</summary>
public enum MentionKind
{
    Person,
    Channel,
}

/// <summary>A structured mention inside <see cref="MentionValue.Text"/>.</summary>
public sealed record Mention(MentionKind Kind, string Id, string Label, int Start, int End)
{
    public string Text => (Kind == MentionKind.Channel ? "#" : "@") + Label;
}

/// <summary>Immutable value of <see cref="MentionInput"/> combining plain text with structured mention spans.</summary>
public sealed class MentionValue : IEquatable<MentionValue>
{
    public static readonly MentionValue Empty = new("");

    public MentionValue(string? text, IEnumerable<Mention>? mentions = null)
    {
        Text = text ?? "";
        var list = mentions is null ? new List<Mention>() : new List<Mention>(mentions);
        list.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        Mentions = list.AsReadOnly();
    }

    public string Text { get; }
    public IReadOnlyList<Mention> Mentions { get; }

    public bool Equals(MentionValue? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (!string.Equals(Text, other.Text, StringComparison.Ordinal) || Mentions.Count != other.Mentions.Count) return false;
        for (int i = 0; i < Mentions.Count; i++)
        {
            if (!Mentions[i].Equals(other.Mentions[i])) return false;
        }
        return true;
    }

    public override bool Equals(object? obj) => obj is MentionValue other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Text, StringComparer.Ordinal);
        for (int i = 0; i < Mentions.Count; i++) hash.Add(Mentions[i]);
        return hash.ToHashCode();
    }

    public override string ToString() => MentionSerializer.Serialize(this);
}

/// <summary>Person offered after typing <c>@</c> in <see cref="MentionInput"/>.</summary>
public sealed record MentionPerson(string Id, string Name, string? Role = null);

/// <summary>Channel offered after typing <c>#</c> in <see cref="MentionInput"/>.</summary>
public sealed record MentionChannel(string Id, string Name, string? Description = null);

/// <summary>Serializes a <see cref="MentionValue"/> into storage markup (e.g. <c>@[Maya Chen](u-1)</c>).</summary>
public static class MentionSerializer
{
    public static string Serialize(MentionValue value)
    {
        if (value.Mentions.Count == 0) return value.Text;
        var sb = new StringBuilder(value.Text.Length + value.Mentions.Count * 12);
        int cursor = 0;
        for (int i = 0; i < value.Mentions.Count; i++)
        {
            var m = value.Mentions[i];
            int start = Math.Clamp(m.Start, cursor, value.Text.Length);
            int end = Math.Clamp(m.End, start, value.Text.Length);
            if (start > cursor) sb.Append(value.Text, cursor, start - cursor);
            sb.Append(m.Kind == MentionKind.Channel ? '#' : '@');
            sb.Append('[').Append(m.Label).Append("](").Append(m.Id).Append(')');
            cursor = end;
        }
        if (cursor < value.Text.Length) sb.Append(value.Text, cursor, value.Text.Length - cursor);
        return sb.ToString();
    }
}

/// <summary>
/// Arc mention input: multi-line composer built on <see cref="TokenTextEditor"/> supporting <c>@</c> people and
/// <c>#</c> channel mentions with live filtered suggestion popovers, keyboard navigation, and structured <see cref="MentionValue"/> output.
/// </summary>
public sealed partial class MentionInput : Component
{
    private static readonly IReadOnlyList<TokenTrigger> s_triggers = Array.AsReadOnly(new TokenTrigger[]
    {
        new('@', "Person", TokenTriggerPosition.AfterWhitespaceOrLineStart, AllowSpacesInQuery: true, MaxQuerySpaces: 1),
        new('#', "Channel", TokenTriggerPosition.AfterWhitespaceOrLineStart, AllowSpacesInQuery: false),
    });

    private ControllableState<MentionValue> _value => field ??= new();
    private State<bool> _dismissed => field ??= new(false);
    private Ref<Element> _editorRef => field ??= new();
    private ArcListHighlight _highlight => field ??= new();
    private List<Ref<Element>> _rowRefs => field ??= new();
    private int _activeSuggestion;
    private int _renderedSuggestionCount;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Controlled mention value (plain text + structured mention spans).</summary>
    public MentionValue? Value { get; set; }

    /// <summary>Initial value when uncontrolled.</summary>
    public MentionValue? DefaultValue { get; set; }

    /// <summary>Callback invoked whenever the text or mentions change.</summary>
    public Action<MentionValue>? ValueChanged { get; set; }

    /// <summary>Callback invoked when a mention suggestion is inserted.</summary>
    public Action<Mention>? OnMentionAdded { get; set; }

    /// <summary>Callback invoked when Enter submits (when <see cref="IsSubmitOnEnter"/> is true).</summary>
    public Action<MentionValue>? OnSubmit { get; set; }

    /// <summary>People offered when typing <c>@</c>.</summary>
    public IReadOnlyList<MentionPerson> People { get; set; } = Array.Empty<MentionPerson>();

    /// <summary>Channels offered when typing <c>#</c>.</summary>
    public IReadOnlyList<MentionChannel> Channels { get; set; } = Array.Empty<MentionChannel>();

    /// <summary>When true, Enter submits the message unless suggestions are open.</summary>
    public bool IsSubmitOnEnter { get; set; }

    /// <summary>Maximum number of suggestions listed in the popup (default 6).</summary>
    public int MaxSuggestions { get; set; } = 6;

    /// <summary>Minimum lines (default 2).</summary>
    public int MinLines { get; set; } = 2;

    /// <summary>Maximum lines before scrolling (default 6).</summary>
    public int MaxLines { get; set; } = 6;

    /// <summary>Placeholder hint.</summary>
    public string Placeholder { get; set; } = "Write a message... type @ to mention or # for channels";

    /// <summary>Disables editing.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        var current = _value.Sync(
            Value is not null,
            Value ?? MentionValue.Empty,
            DefaultValue ?? MentionValue.Empty,
            ValueChanged);

        var spans = ToSpans(current.Mentions);
        var activeTrigger = TokenTextEditor.DetectTrigger(current.Text, current.Text.Length, s_triggers, spans);
        bool hasTrigger = !Disabled && activeTrigger is not null && !_dismissed.Value;

        var suggestions = hasTrigger
            ? BuildSuggestions(activeTrigger!, People ?? Array.Empty<MentionPerson>(), Channels ?? Array.Empty<MentionChannel>(), Math.Max(1, MaxSuggestions))
            : new List<SuggestionItem>();

        bool popupOpen = hasTrigger;
        int activeIdx = suggestions.Count == 0 ? -1 : Math.Clamp(_activeSuggestion, 0, suggestions.Count - 1);
        _activeSuggestion = activeIdx;
        _renderedSuggestionCount = popupOpen ? suggestions.Count : 0;

        UseEffect(() =>
        {
            if (popupOpen && suggestions.Count > 0)
            {
                Root?.RequestAfterLayout(SyncHighlightToActive);
            }
            else
            {
                _highlight.Reset();
            }
            return null;
        }, popupOpen, activeTrigger?.Query ?? "", suggestions.Count);

        var editor = new TokenTextEditor
        {
            Text = current.Text,
            Tokens = spans,
            Triggers = s_triggers,
            MinLines = MinLines,
            MaxLines = MaxLines,
            Placeholder = Placeholder,
            Disabled = Disabled,
            SubmitOnEnter = IsSubmitOnEnter && !popupOpen,
            EditorRef = _editorRef,
            TextChanged = nextText =>
            {
                _activeSuggestion = 0;
                _dismissed.Value = false;
                _value.Set(new MentionValue(nextText, current.Mentions));
            },
            TokensChanged = nextSpans =>
            {
                _value.Set(new MentionValue(current.Text, FromSpans(nextSpans)));
            },
            OnSubmit = (txt, toks) => OnSubmit?.Invoke(new MentionValue(txt, FromSpans(toks))),
            OnEditorKeyDown = e =>
            {
                if (!popupOpen) return;
                switch (e.Key)
                {
                    case "ArrowDown":
                        e.PreventDefault();
                        if (suggestions.Count > 0) SetActiveSuggestion((_activeSuggestion + 1) % suggestions.Count);
                        break;
                    case "ArrowUp":
                        e.PreventDefault();
                        if (suggestions.Count > 0) SetActiveSuggestion((_activeSuggestion - 1 + suggestions.Count) % suggestions.Count);
                        break;
                    case "Enter":
                    case "Tab":
                        if ((uint)_activeSuggestion < (uint)suggestions.Count)
                        {
                            e.PreventDefault();
                            AcceptSuggestion(current, spans, activeTrigger!, suggestions[_activeSuggestion]);
                        }
                        break;
                    case "Escape":
                        e.PreventDefault();
                        _dismissed.Value = true;
                        break;
                }
            },
            Class = Class,
            Rest = Rest,
        };

        var popupContent = new Div
        {
            Ref = _highlight.ContainerRef,
            Class = "relative isolate flex max-h-60 min-w-[240px] flex-col gap-0.5 overflow-y-auto p-1.5",
        };
        popupContent.Attributes["data-slot"] = "arc-mention-suggestions";

        if (popupOpen && activeTrigger is not null)
        {
            bool isChannel = string.Equals(activeTrigger.Trigger.Kind, "Channel", StringComparison.Ordinal);
            popupContent.Children.Add(new UIText(isChannel ? "Channels" : "People")
            {
                Class = "relative z-10 px-2.5 pt-1 pb-1 text-[11px] font-medium uppercase tracking-wider text-muted select-none",
            });

            if (suggestions.Count == 0)
            {
                string emptyMsg = isChannel
                    ? $"No channels match \"{activeTrigger.Query}\""
                    : $"No people match \"{activeTrigger.Query}\"";
                popupContent.Children.Add(new UIText(emptyMsg) { Class = "px-3 py-4 text-center text-xs text-muted" });
            }
            else
            {
                for (int i = 0; i < _rowRefs.Count; i++)
                {
                    _rowRefs[i].Current?.SetAttributeOverride("aria-selected", null);
                    _rowRefs[i].Current?.SetAttributeOverride("data-highlighted", null);
                }
                while (_rowRefs.Count < suggestions.Count)
                {
                    _rowRefs.Add(new Ref<Element>());
                }

                popupContent.Children.Add(_highlight.BuildGlider("rounded-[12px]"));

                for (int i = 0; i < suggestions.Count; i++)
                {
                    int idx = i;
                    var item = suggestions[i];
                    bool active = idx == activeIdx;

                    Node leading = item.Kind == MentionKind.Channel
                        ? new Span
                        {
                            Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[8px] bg-surface-muted text-secondary",
                            Children = [ArcParts.Glyph(ArcIcons.Hash, "size-3.5 pointer-events-none")],
                        }
                        : new Span(Initials(item.Label))
                        {
                            Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-pill bg-accent-subtle text-[11px] font-semibold text-accent",
                        };

                    var textCol = new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col text-left",
                        Children = [new UIText(item.Label) { Class = "truncate text-sm font-medium text-foreground" }],
                    };
                    if (!string.IsNullOrEmpty(item.Meta))
                    {
                        textCol.Children.Add(new UIText(item.Meta) { Class = "truncate text-xs text-secondary" });
                    }

                    var captured = item;
                    var row = new UIButton
                    {
                        Key = item.Id,
                        Ref = _rowRefs[i],
                        Role = Role.Option,
                        Class = "relative z-10 flex w-full items-center gap-2.5 rounded-[12px] px-2.5 py-1.5 text-left transition-colors outline-none select-none cursor-pointer",
                        OnPointerEnter = _ => SetActiveSuggestion(idx),
                        OnClick = _ => AcceptSuggestion(current, spans, activeTrigger, captured),
                        Children = [leading, textCol],
                    };
                    row.Attributes["type"] = "button";
                    row.Attributes["data-slot"] = "arc-mention-suggestion-item";
                    row.Attributes["aria-selected"] = active ? "true" : "false";
                    row.Attributes["data-highlighted"] = active ? "true" : "false";
                    popupContent.Children.Add(row);
                }
            }
        }

        return new PopoverPrimitive.Root
        {
            Open = popupOpen,
            OnOpenChange = next =>
            {
                if (!next) _dismissed.Value = true;
            },
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [editor] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 6,
                            Class = "z-50 animate-arc-menu-in rounded-[18px] border border-border bg-surface-raised shadow-floating outline-none overflow-hidden",
                            OnOpenAutoFocus = e => e.PreventDefault(),
                            OnCloseAutoFocus = e => e.PreventDefault(),
                            OnFocusOutside = e =>
                            {
                                if (e.Target is not null && _editorRef.Current?.IsInclusiveAncestorOf(e.Target) == true)
                                {
                                    e.PreventDefault();
                                }
                            },
                            OnPointerDownOutside = e =>
                            {
                                if (e.Target is not null && _editorRef.Current?.IsInclusiveAncestorOf(e.Target) == true)
                                {
                                    e.PreventDefault();
                                }
                            },
                            Children = [popupContent],
                        },
                    ],
                },
            ],
        };
    }

    private void AcceptSuggestion(
        MentionValue current,
        IReadOnlyList<TokenSpan> spans,
        TokenTriggerState triggerState,
        SuggestionItem item)
    {
        var (nextText, nextSpans) = TokenTextEditor.ApplyInsertToken(current.Text, spans, triggerState, item.Id, item.Label);
        var mentions = FromSpans(nextSpans);
        var nextValue = new MentionValue(nextText, mentions);
        _activeSuggestion = 0;
        _dismissed.Value = false;
        _value.Set(nextValue);

        for (int i = 0; i < mentions.Count; i++)
        {
            if (mentions[i].Start == triggerState.Start && string.Equals(mentions[i].Id, item.Id, StringComparison.Ordinal))
            {
                OnMentionAdded?.Invoke(mentions[i]);
                break;
            }
        }
        _editorRef.Current?.Focus();
    }

    private void SetActiveSuggestion(int nextIndex)
    {
        if (nextIndex != _activeSuggestion)
        {
            if ((uint)_activeSuggestion < (uint)_renderedSuggestionCount)
            {
                _rowRefs[_activeSuggestion].Current?.SetAttributeOverride("aria-selected", "false");
                _rowRefs[_activeSuggestion].Current?.SetAttributeOverride("data-highlighted", "false");
            }
            _activeSuggestion = nextIndex;
            if ((uint)_activeSuggestion < (uint)_renderedSuggestionCount)
            {
                _rowRefs[_activeSuggestion].Current?.SetAttributeOverride("aria-selected", "true");
                _rowRefs[_activeSuggestion].Current?.SetAttributeOverride("data-highlighted", "true");
            }
        }

        if ((uint)_activeSuggestion < (uint)_renderedSuggestionCount)
        {
            _highlight.MoveTo(_rowRefs[_activeSuggestion].Current, isScrollable: true);
        }
        else
        {
            _highlight.Hide();
        }
    }

    private void SyncHighlightToActive()
    {
        if (!IsMounted) return;
        if ((uint)_activeSuggestion < (uint)_renderedSuggestionCount)
        {
            _highlight.MoveTo(_rowRefs[_activeSuggestion].Current, isScrollable: true);
        }
        else
        {
            _highlight.Hide();
        }
    }

    private static List<SuggestionItem> BuildSuggestions(
        TokenTriggerState state,
        IReadOnlyList<MentionPerson> people,
        IReadOnlyList<MentionChannel> channels,
        int limit)
    {
        string q = state.Query.Trim();
        var list = new List<SuggestionItem>(limit);
        if (string.Equals(state.Trigger.Kind, "Channel", StringComparison.Ordinal))
        {
            for (int i = 0; i < channels.Count && list.Count < limit; i++)
            {
                var c = channels[i];
                if (q.Length == 0 ||
                    c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    (c.Description is not null && c.Description.Contains(q, StringComparison.OrdinalIgnoreCase)))
                {
                    list.Add(new SuggestionItem(MentionKind.Channel, c.Id, c.Name, c.Description));
                }
            }
        }
        else
        {
            for (int i = 0; i < people.Count && list.Count < limit; i++)
            {
                var p = people[i];
                if (q.Length == 0 ||
                    p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    (p.Role is not null && p.Role.Contains(q, StringComparison.OrdinalIgnoreCase)))
                {
                    list.Add(new SuggestionItem(MentionKind.Person, p.Id, p.Name, p.Role));
                }
            }
        }
        return list;
    }

    private static IReadOnlyList<TokenSpan> ToSpans(IReadOnlyList<Mention> mentions)
    {
        if (mentions.Count == 0) return Array.Empty<TokenSpan>();
        var list = new TokenSpan[mentions.Count];
        for (int i = 0; i < mentions.Count; i++)
        {
            var m = mentions[i];
            list[i] = new TokenSpan(m.Kind == MentionKind.Channel ? "Channel" : "Person", m.Id, m.Label, m.Start, m.End);
        }
        return list;
    }

    private static IReadOnlyList<Mention> FromSpans(IReadOnlyList<TokenSpan> spans)
    {
        if (spans.Count == 0) return Array.Empty<Mention>();
        var list = new Mention[spans.Count];
        for (int i = 0; i < spans.Count; i++)
        {
            var s = spans[i];
            var kind = string.Equals(s.Kind, "Channel", StringComparison.OrdinalIgnoreCase)
                ? MentionKind.Channel
                : MentionKind.Person;
            list[i] = new Mention(kind, s.Id, s.Label, s.Start, s.End);
        }
        return list;
    }

    private static string Initials(string name)
    {
        string trimmed = name.Trim();
        if (trimmed.Length == 0) return "?";
        int space = trimmed.IndexOf(' ');
        if (space > 0 && space + 1 < trimmed.Length)
        {
            return string.Concat(char.ToUpperInvariant(trimmed[0]), char.ToUpperInvariant(trimmed[space + 1]));
        }
        return char.ToUpperInvariant(trimmed[0]).ToString();
    }

    private sealed record SuggestionItem(MentionKind Kind, string Id, string Label, string? Meta);
}
