using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Arc multi-tag input field with removable pill chips, Enter/comma creation, and Backspace deletion.</summary>
public sealed partial class TagInput : Component
{
    private ControllableState<IReadOnlyList<string>> _tags => field ??= new(TagListComparer.Instance);
    private State<string> _draft => field ??= new("");
    private Ref<Element> _inputRef => field ??= new();

    public IReadOnlyList<string>? Tags { get; set; }
    public IReadOnlyList<string>? DefaultTags { get; set; }
    public Action<IReadOnlyList<string>>? TagsChanged { get; set; }
    public string? Placeholder { get; set; } = "Add tag...";
    public int? MaxTags { get; set; }
    public bool AllowDuplicates { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }

    protected override Node Build()
    {
        IReadOnlyList<string> current = _tags.Sync(
            Tags is not null,
            Tags ?? Array.Empty<string>(),
            DefaultTags ?? Array.Empty<string>(),
            TagsChanged);

        bool canAddMore = !Disabled && (!MaxTags.HasValue || current.Count < MaxTags.Value);

        var root = new Div
        {
            Class = ArcParts.Cn(
                "flex min-h-[var(--arc-control-md)] w-full flex-wrap items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 py-1.5 shadow-resting " +
                "transition-[border-color,box-shadow] hover:border-border-strong " +
                "focus-within:border-border-strong focus-within:ring-2 focus-within:ring-focus-ring",
                Disabled ? "pointer-events-none opacity-50" : null,
                Class),
            OnPointerDown = e =>
            {
                if (Disabled || e.DefaultPrevented) return;
                if (e.Target is not null && !string.Equals(e.Target.Tag, "button", StringComparison.OrdinalIgnoreCase))
                {
                    _inputRef.Current?.Focus();
                }
            },
        };
        root.Attributes["data-slot"] = "arc-tag-input";
        if (Disabled) root.Attributes["data-disabled"] = "true";

        for (int i = 0; i < current.Count; i++)
        {
            int index = i;
            string tag = current[i];

            var pill = new Div
            {
                Class = "inline-flex items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted py-0.5 pr-1.5 pl-2.5 text-xs font-medium text-foreground",
                Children = [new UIText(tag) { Class = "max-w-[180px] truncate" }],
            };
            pill.Attributes["data-slot"] = "arc-tag-pill";

            if (!Disabled)
            {
                var removeBtn = new UIButton
                {
                    Class = "inline-flex size-4 items-center justify-center rounded-pill text-muted transition-colors hover:bg-control-track hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        RemoveAt(current, index);
                    },
                    Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
                };
                removeBtn.Attributes["type"] = "button";
                removeBtn.Attributes["aria-label"] = "Remove " + tag;
                pill.Children.Add(removeBtn);
            }

            root.Children.Add(pill);
        }

        if (canAddMore)
        {
            var input = new UIInput
            {
                Value = _draft.Value,
                Placeholder = current.Count == 0 ? Placeholder : null,
                Disabled = Disabled,
                Ref = _inputRef,
                Class = "h-7 min-w-[84px] flex-1 border-0 bg-transparent px-1 text-sm text-foreground placeholder:text-muted outline-none",
                OnInput = e => HandleInput(current, e.Value),
                OnKeyDown = e =>
                {
                    if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) ||
                        string.Equals(e.Key, ",", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        CommitDraft(current);
                    }
                    else if (string.Equals(e.Key, "Backspace", StringComparison.Ordinal) &&
                             _draft.Peek().Length == 0 &&
                             current.Count > 0)
                    {
                        e.PreventDefault();
                        RemoveAt(current, current.Count - 1);
                    }
                },
                OnBlur = _ =>
                {
                    if (!string.IsNullOrWhiteSpace(_draft.Peek()))
                    {
                        CommitDraft(current);
                    }
                },
            };
            input.Attributes["data-slot"] = "arc-tag-input-control";
            root.Children.Add(input);
        }

        return root;
    }

    private void HandleInput(IReadOnlyList<string> current, string text)
    {
        if (!text.Contains(',', StringComparison.Ordinal))
        {
            _draft.Value = text;
            return;
        }

        string[] segments = text.Split(',');
        var list = new List<string>(current);
        bool changed = false;

        for (int i = 0; i < segments.Length - 1; i++)
        {
            if (TryAppend(list, segments[i]))
            {
                changed = true;
            }
        }

        _draft.Value = segments[segments.Length - 1];
        if (changed)
        {
            _tags.Set(list);
        }
    }

    private void CommitDraft(IReadOnlyList<string> current)
    {
        string raw = _draft.Peek();
        _draft.Value = "";
        var list = new List<string>(current);
        if (TryAppend(list, raw))
        {
            _tags.Set(list);
        }
    }

    private bool TryAppend(List<string> list, string raw)
    {
        string trimmed = raw.Trim();
        if (trimmed.Length == 0) return false;
        if (MaxTags.HasValue && list.Count >= MaxTags.Value) return false;
        if (!AllowDuplicates)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
        }
        list.Add(trimmed);
        return true;
    }

    private void RemoveAt(IReadOnlyList<string> current, int index)
    {
        if ((uint)index >= (uint)current.Count) return;
        var next = new List<string>(current.Count - 1);
        for (int i = 0; i < current.Count; i++)
        {
            if (i != index) next.Add(current[i]);
        }
        _tags.Set(next);
    }

    private sealed class TagListComparer : IEqualityComparer<IReadOnlyList<string>>
    {
        internal static readonly TagListComparer Instance = new();

        public bool Equals(IReadOnlyList<string>? x, IReadOnlyList<string>? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null || x.Count != y.Count) return false;
            for (int i = 0; i < x.Count; i++)
            {
                if (!string.Equals(x[i], y[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        public int GetHashCode(IReadOnlyList<string> obj)
        {
            var hash = new HashCode();
            for (int i = 0; i < obj.Count; i++)
            {
                hash.Add(obj[i], StringComparer.Ordinal);
            }
            return hash.ToHashCode();
        }
    }
}
