using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Comment composer with @mention autocomplete, <c>Cmd/Ctrl+Enter</c> submission, <c>Escape</c> cancellation,
/// and lazy on-demand suggestion list mounting (zero suggestion DOM nodes when closed).
/// Supports both the full bottom composer (<see cref="IsCompact"/> = false) and the compact inline editor (<see cref="IsCompact"/> = true).
/// </summary>
internal sealed partial class CommentThreadComposer : Component
{
    private readonly State<int> _draftVersion = new(0);
    private readonly State<bool> _suggestionsDismissed = new(false);
    private readonly ArcListHighlight _highlight = new();
    private readonly List<Ref<Element>> _rowRefs = new(5);
    private int _activeIndex;
    private int _renderedSuggestionCount;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    private string _draft = string.Empty;
    private string? _lastInitial;

    public bool IsCompact { get; set; }
    public bool IsNarrow { get; set; }
    public CommentAuthor? LeadingAuthor { get; set; }
    public IReadOnlyList<CommentAuthor> People { get; set; } = Array.Empty<CommentAuthor>();
    public string InitialText { get; set; } = string.Empty;
    public string Placeholder { get; set; } = "Reply, or @mention someone";
    public string SubmitLabel { get; set; } = "Send";
    public string CancelLabel { get; set; } = "Cancel";
    public string MentionsLabel { get; set; } = "People";
    public bool IsDark { get; set; }
    public Action<string>? OnSubmit { get; set; }
    public Action? OnCancel { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        if (IsCompact && !string.Equals(_lastInitial, InitialText, StringComparison.Ordinal))
        {
            _lastInitial = InitialText;
            _draft = InitialText ?? string.Empty;
        }

        _ = _draftVersion.Value;
        string draft = _draft;
        bool dismissed = _suggestionsDismissed.Value;

        var query = dismissed ? null : CommentThreadTree.MatchMentionQuery(draft);
        List<CommentAuthor>? suggestions = query is { } q
            ? CommentThreadTree.FilterSuggestions(People, q.Term, maxCount: 5)
            : null;
        bool isSuggestionsOpen = suggestions is { Count: > 0 };
        int active = isSuggestionsOpen ? Math.Clamp(_activeIndex, 0, suggestions!.Count - 1) : 0;
        _activeIndex = active;
        _renderedSuggestionCount = isSuggestionsOpen ? suggestions!.Count : 0;

        UseEffect(() =>
        {
            if (isSuggestionsOpen)
            {
                Root?.RequestAfterLayout(SyncHighlightToActive);
            }
            else
            {
                _highlight.Reset();
            }
            return null;
        }, isSuggestionsOpen, query?.Term ?? "", _renderedSuggestionCount);

        string trimmed = draft.Trim();
        bool canSubmit = trimmed.Length > 0 && (!IsCompact || !string.Equals(trimmed, (InitialText ?? "").Trim(), StringComparison.Ordinal));

        var input = new UIInput
        {
            Value = draft,
            Placeholder = Placeholder,
            Class = IsCompact
                ? "w-full min-h-[38px] rounded-[14px] border border-border bg-surface px-3 py-2 text-sm text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "flex-1 min-w-0 min-h-[38px] rounded-[14px] border border-border bg-surface px-3 py-2 text-sm text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnInput = e =>
            {
                _activeIndex = 0;
                _suggestionsDismissed.Value = false;
                _draft = e.Value;
                _draftVersion.Value = _draftVersion.Peek() + 1;
            },
            OnSubmit = e =>
            {
                if (isSuggestionsOpen)
                {
                    InsertMention(suggestions![Math.Clamp(_activeIndex, 0, suggestions.Count - 1)], query!.Value);
                    return;
                }
                SubmitDraft(e.Value);
            },
            OnKeyDown = e => HandleKeyDown(e, isSuggestionsOpen, suggestions, query),
        };
        input.Attributes["aria-label"] = Placeholder;
        input.Attributes["data-slot"] = IsCompact ? "arc-comment-edit-input" : "arc-comment-composer-input";

        var fieldChildren = new NodeList(isSuggestionsOpen ? 2 : 1);
        fieldChildren.Add(input);

        // Lazy on-demand: @mention suggestion list is ONLY mounted when open!
        if (isSuggestionsOpen)
        {
            for (int i = 0; i < _rowRefs.Count; i++)
            {
                _rowRefs[i].Current?.SetAttributeOverride("aria-selected", null);
                _rowRefs[i].Current?.SetAttributeOverride("data-highlighted", null);
            }
            while (_rowRefs.Count < suggestions!.Count)
            {
                _rowRefs.Add(new Ref<Element>());
            }

            var rows = new NodeList(suggestions.Count + 1);
            rows.Add(_highlight.BuildGlider("rounded-[10px]"));

            for (int i = 0; i < suggestions.Count; i++)
            {
                var person = suggestions[i];
                bool isActive = i == active;
                int capturedIndex = i;
                var rowBtn = new UIButton
                {
                    Key = "mention-" + person.Id,
                    Ref = _rowRefs[i],
                    Class = "relative z-10 w-full h-8 px-2 rounded-[10px] flex items-center gap-2 text-left text-xs font-medium text-secondary hover:text-foreground transition-colors cursor-pointer outline-none",
                    OnClick = _ => InsertMention(person, query!.Value),
                    OnPointerEnter = _ => SetActiveIndex(capturedIndex),
                    Children =
                    [
                        CommentThreadVisuals.RenderAvatar(person, CommentThreadTokens.SuggestionAvatarDiameter, IsDark),
                        new UIText(person.Name) { Class = "truncate" },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["role"] = "option";
                rowBtn.Attributes["aria-selected"] = isActive ? "true" : "false";
                rowBtn.Attributes["data-highlighted"] = isActive ? "true" : "false";
                rowBtn.Attributes["data-slot"] = "arc-comment-mention-option";
                rows.Add(rowBtn);
            }

            var list = new Div
            {
                Ref = _highlight.ContainerRef,
                Class = "relative isolate mt-1.5 p-1 rounded-[14px] border border-border bg-surface shadow-sm flex flex-col gap-0.5",
                Children = rows,
            };
            list.Attributes["role"] = "listbox";
            list.Attributes["aria-label"] = MentionsLabel;
            list.Attributes["data-slot"] = "arc-comment-mentions";
            fieldChildren.Add(list);
        }

        var fieldColumn = new Div
        {
            Class = "flex-1 min-w-0 flex flex-col",
            Children = fieldChildren,
        };

        var actionButtons = new NodeList(OnCancel is not null ? 2 : 1);
        if (OnCancel is not null)
        {
            var cancelBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
                    IsCompact ? "h-8" : "h-[38px]"),
                OnClick = _ => OnCancel?.Invoke(),
                Children = [new UIText(CancelLabel)],
            };
            cancelBtn.Attributes["type"] = "button";
            cancelBtn.Attributes["data-slot"] = "arc-comment-cancel";
            actionButtons.Add(cancelBtn);
        }

        var sendBtn = new UIButton
        {
            Disabled = !canSubmit,
            Class = ArcParts.Cn(
                "inline-flex items-center justify-center gap-1.5 rounded-pill bg-control-on px-3.5 text-xs font-medium text-control-glyph arc-press-97 hover:opacity-90 disabled:opacity-35 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
                IsCompact ? "h-8" : "h-[38px]"),
            OnClick = _ => SubmitDraft(_draft),
            Children = [new UIText(SubmitLabel)],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["data-slot"] = IsCompact ? "arc-comment-save" : "arc-comment-send";
        actionButtons.Add(sendBtn);

        var actionsRow = new Div
        {
            Class = IsCompact ? "flex items-center justify-end gap-1 mt-2" : "flex items-start gap-1 shrink-0",
            Children = actionButtons,
        };

        if (IsCompact)
        {
            var compactRoot = new Div
            {
                Class = "mt-1 flex flex-col",
                Children = [fieldColumn, actionsRow],
            };
            compactRoot.Attributes["data-slot"] = "arc-comment-editor";
            return compactRoot;
        }

        var rowChildren = new NodeList(3);
        if (!IsNarrow && LeadingAuthor is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "pt-[5px] shrink-0",
                Children = [CommentThreadVisuals.RenderAvatar(LeadingAuthor, CommentThreadTokens.AvatarDiameter, IsDark)],
            });
        }
        rowChildren.Add(fieldColumn);
        rowChildren.Add(actionsRow);

        var root = new Div
        {
            Class = "flex items-start gap-2.5",
            Children = rowChildren,
        };
        root.Attributes["data-slot"] = "arc-comment-composer";
        return root;
    }

    private void SetActiveIndex(int nextIndex)
    {
        if (nextIndex != _activeIndex)
        {
            if ((uint)_activeIndex < (uint)_renderedSuggestionCount)
            {
                _rowRefs[_activeIndex].Current?.SetAttributeOverride("aria-selected", "false");
                _rowRefs[_activeIndex].Current?.SetAttributeOverride("data-highlighted", "false");
            }
            _activeIndex = nextIndex;
            if ((uint)_activeIndex < (uint)_renderedSuggestionCount)
            {
                _rowRefs[_activeIndex].Current?.SetAttributeOverride("aria-selected", "true");
                _rowRefs[_activeIndex].Current?.SetAttributeOverride("data-highlighted", "true");
            }
        }
        if ((uint)_activeIndex < (uint)_renderedSuggestionCount)
        {
            _highlight.MoveTo(_rowRefs[_activeIndex].Current);
        }
        else
        {
            _highlight.Hide();
        }
    }

    private void SyncHighlightToActive()
    {
        if (!IsMounted) return;
        if ((uint)_activeIndex < (uint)_renderedSuggestionCount)
        {
            _highlight.MoveTo(_rowRefs[_activeIndex].Current);
        }
        else
        {
            _highlight.Hide();
        }
    }

    private void HandleKeyDown(
        KeyEvent e,
        bool isSuggestionsOpen,
        List<CommentAuthor>? suggestions,
        (int Start, string Term)? query)
    {
        if (isSuggestionsOpen && suggestions is not null && query is { } q)
        {
            if (e.PhysicalKey == PhysicalKey.ArrowDown || e.PhysicalKey == PhysicalKey.ArrowUp)
            {
                e.PreventDefault();
                int step = e.PhysicalKey == PhysicalKey.ArrowDown ? 1 : -1;
                SetActiveIndex((_activeIndex + step + suggestions.Count) % suggestions.Count);
                return;
            }
            if (e.PhysicalKey == PhysicalKey.Enter || e.PhysicalKey == PhysicalKey.Tab)
            {
                e.PreventDefault();
                InsertMention(suggestions[Math.Clamp(_activeIndex, 0, suggestions.Count - 1)], q);
                return;
            }
            if (e.PhysicalKey == PhysicalKey.Escape)
            {
                e.PreventDefault();
                _suggestionsDismissed.Value = true;
                return;
            }
        }

        if (e.PhysicalKey == PhysicalKey.Enter && (e.Modifiers.HasFlag(KeyModifiers.Meta) || e.Modifiers.HasFlag(KeyModifiers.Control)))
        {
            e.PreventDefault();
            SubmitDraft(_draft);
            return;
        }

        if (e.PhysicalKey == PhysicalKey.Escape && OnCancel is not null)
        {
            e.PreventDefault();
            OnCancel.Invoke();
        }
    }

    private void InsertMention(CommentAuthor person, (int Start, string Term) query)
    {
        string current = _draft;
        int prefixEnd = Math.Clamp(query.Start, 0, current.Length);
        string next = current.Substring(0, prefixEnd) + "@" + person.Name + " ";
        _activeIndex = 0;
        _suggestionsDismissed.Value = true;
        _draft = next;
        _draftVersion.Value = _draftVersion.Peek() + 1;
    }

    private void SubmitDraft(string? raw)
    {
        string trimmed = (raw ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return;
        }
        if (IsCompact && string.Equals(trimmed, (InitialText ?? "").Trim(), StringComparison.Ordinal))
        {
            return;
        }

        OnSubmit?.Invoke(trimmed);
        if (!IsCompact)
        {
            _draft = string.Empty;
            _draftVersion.Value = _draftVersion.Peek() + 1;
        }
        _activeIndex = 0;
        _suggestionsDismissed.Value = false;
    }
}
