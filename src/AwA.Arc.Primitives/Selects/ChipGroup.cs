using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>An option item displayed inside <see cref="ChipGroup"/>.</summary>
public sealed record ChipOption(
    string Value,
    string Label,
    SvgDocument? Icon = null,
    bool IsEnabled = true);

/// <summary>Single or multi-select Arc pill filter chip group.</summary>
public sealed partial class ChipGroup : Component
{
    private ControllableState<string> _single => field ??= new(StringComparer.Ordinal);
    private ControllableState<IReadOnlyList<string>> _multi => field ??= new(StringListComparer.Instance);

    public IReadOnlyList<ChipOption> Options { get; set; } = Array.Empty<ChipOption>();
    public string? Value { get; set; }
    public IReadOnlyList<string>? Values { get; set; }
    public bool Multiple { get; set; }
    public Action<string>? ValueChanged { get; set; }
    public Action<IReadOnlyList<string>>? ValuesChanged { get; set; }
    public string? Class { get; set; }

    protected override Node Build()
    {
        var options = Options ?? Array.Empty<ChipOption>();
        string currentSingle = _single.Sync(Value is not null, Value ?? "", "", ValueChanged);
        IReadOnlyList<string> currentMulti = _multi.Sync(
            Values is not null,
            Values ?? Array.Empty<string>(),
            Array.Empty<string>(),
            ValuesChanged);

        var group = new Div
        {
            Role = Role.Group,
            Class = ArcParts.Cn("inline-flex flex-wrap items-center gap-2", Class),
        };
        group.Attributes["data-slot"] = "arc-chip-group";
        group.Attributes["data-multiple"] = Multiple ? "true" : "false";

        for (int i = 0; i < options.Count; i++)
        {
            var option = options[i];
            bool selected = Multiple
                ? ContainsValue(currentMulti, option.Value)
                : string.Equals(currentSingle, option.Value, StringComparison.Ordinal);

            var chip = new UIButton
            {
                Disabled = !option.IsEnabled,
                Class = ArcParts.Cn(
                    "inline-flex min-h-[var(--arc-control-sm)] items-center gap-1.5 rounded-pill border px-3.5 text-sm font-medium " +
                    "arc-press-97 outline-none select-none cursor-pointer " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
                    "disabled:pointer-events-none disabled:opacity-45",
                    selected
                        ? "border-accent/45 bg-accent-subtle text-accent-strong hover:border-accent/65"
                        : "border-border bg-surface text-secondary hover:border-border-strong hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => ToggleOption(option, currentMulti),
            };
            chip.Attributes["type"] = "button";
            chip.Attributes["data-slot"] = "arc-chip";
            chip.Attributes["data-state"] = selected ? "on" : "off";
            chip.Attributes["aria-pressed"] = selected ? "true" : "false";

            if (selected)
            {
                chip.Children.Add(ArcParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-accent-strong pointer-events-none animate-arc-icon-pop"));
            }
            else if (option.Icon is not null)
            {
                chip.Children.Add(ArcParts.Glyph(option.Icon, "size-3.5 shrink-0 pointer-events-none"));
            }
            chip.Children.Add(new UIText(option.Label));

            group.Children.Add(chip);
        }

        return group;
    }

    private void ToggleOption(ChipOption option, IReadOnlyList<string> currentMulti)
    {
        if (!option.IsEnabled) return;

        if (!Multiple)
        {
            _single.Set(option.Value);
            return;
        }

        var next = new List<string>(currentMulti.Count + 1);
        bool removed = false;
        for (int i = 0; i < currentMulti.Count; i++)
        {
            if (string.Equals(currentMulti[i], option.Value, StringComparison.Ordinal))
            {
                removed = true;
            }
            else
            {
                next.Add(currentMulti[i]);
            }
        }
        if (!removed)
        {
            next.Add(option.Value);
        }
        _multi.Set(next);
    }

    private static bool ContainsValue(IReadOnlyList<string> list, string value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], value, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private sealed class StringListComparer : IEqualityComparer<IReadOnlyList<string>>
    {
        internal static readonly StringListComparer Instance = new();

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
