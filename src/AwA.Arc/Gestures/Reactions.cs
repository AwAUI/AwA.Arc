using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Reaction chip model rendered by <see cref="Reactions"/>.</summary>
public sealed record ReactionItem(
    string Id,
    string Emoji,
    string? Label = null,
    int Count = 0,
    bool Reacted = false);

/// <summary>
/// Interactive pill reaction chips that toggle active accent styling, increment or decrement counts,
/// and pop with P27 physical velocity-impulse spring overshoot on tap.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Per-reaction MotionValue instances are disposed in Component.OnUnmount.")]
public sealed partial class Reactions : Component
{
    private const string ChipBaseClass =
        "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium transition-colors outline-none select-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring " +
        "disabled:pointer-events-none disabled:opacity-45 " +
        "data-[reacted=true]:border-accent data-[reacted=true]:bg-accent-subtle data-[reacted=true]:text-foreground " +
        "data-[reacted=false]:border-border data-[reacted=false]:bg-surface data-[reacted=false]:text-secondary " +
        "data-[reacted=false]:hover:bg-surface-muted data-[reacted=false]:hover:text-foreground";

    private static readonly SpringSpec ImpulseSpring = SpringSpec.FromPhysical(420, 17);
    private const double ImpulseVelocity = 6.5;
    private const double ImpulseScaleFactor = 0.14;

    private readonly State<int> _revision = new(0);
    private Dictionary<string, (bool Reacted, int Count)>? _overrides;
    private Dictionary<string, MotionValue>? _impulses;
    private IReadOnlyList<ReactionItem>? _overrideSource;

    public IReadOnlyList<ReactionItem>? Items { get; set; }
    public Action<ReactionItem>? OnToggle { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        if (_impulses is not null)
        {
            foreach (var mv in _impulses.Values)
            {
                mv.Dispose();
            }
            _impulses.Clear();
            _impulses = null;
        }
        _overrides?.Clear();
        _overrides = null;
        _overrideSource = null;
    }

    protected override Node Build()
    {
        _ = _revision.Value;

        if (!ReferenceEquals(_overrideSource, Items))
        {
            _overrides?.Clear();
            if (_impulses is { Count: > 0 })
            {
                foreach (var mv in _impulses.Values)
                {
                    mv.Dispose();
                }
                _impulses.Clear();
            }
            _overrideSource = Items;
        }

        var chips = new NodeList(Items?.Count ?? 0);
        if (Items is not null)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                ReactionItem item = Items[i];
                string id = item.Id.Length > 0 ? item.Id : i.ToString(CultureInfo.InvariantCulture);

                bool reacted = item.Reacted;
                int count = item.Count;
                if (_overrides is not null && _overrides.TryGetValue(id, out var local))
                {
                    reacted = local.Reacted;
                    count = local.Count;
                }

                // Only read/subscribe to MotionValue if this chip was actually tapped (zero MotionValues at rest!)
                double impulseVal = (_impulses is not null && _impulses.TryGetValue(id, out var mv))
                    ? mv.Value
                    : 0.0;
                double scale = Math.Max(0.85, 1.0 + impulseVal * ImpulseScaleFactor);
                string chipStyle = Math.Abs(impulseVal) > 0.0005
                    ? "transform: scale(" + scale.ToString("0.####", CultureInfo.InvariantCulture) + ");"
                    : "";

                var chipChildren = new NodeList
                {
                    new UIText(item.Emoji) { Class = "text-[13px] leading-none" },
                };

                if (!string.IsNullOrEmpty(item.Label))
                {
                    chipChildren.Add(new UIText(item.Label) { Class = "leading-none" });
                }

                chipChildren.Add(new UIText(count.ToString(CultureInfo.InvariantCulture))
                {
                    Class = "tabular-nums leading-none",
                });

                var chip = new UIButton
                {
                    Key = id,
                    Disabled = Disabled,
                    Class = ChipBaseClass,
                    Style = chipStyle,
                    OnClick = e =>
                    {
                        if (e.DefaultPrevented || Disabled)
                        {
                            return;
                        }
                        ToggleItem(id, item, reacted, count);
                    },
                    Children = chipChildren,
                };
                chip.Attributes["type"] = "button";
                chip.Attributes["data-slot"] = "arc-reaction-chip";
                chip.Attributes["data-reacted"] = reacted ? "true" : "false";
                chip.Attributes["aria-pressed"] = reacted ? "true" : "false";
                if (!string.IsNullOrEmpty(item.Label))
                {
                    chip.Attributes["aria-label"] = item.Label + " (" + count.ToString(CultureInfo.InvariantCulture) + ")";
                }
                chips.Add(chip);
            }
        }

        var root = ArcParts.Style(
            new Div { Children = chips },
            "arc-reactions",
            "inline-flex flex-wrap items-center gap-1.5",
            Class,
            Rest);
        if (root.Role == Role.None)
        {
            root.Role = Role.Group;
        }
        return root;
    }

    private MotionValue GetImpulse(string id)
    {
        _impulses ??= new Dictionary<string, MotionValue>(StringComparer.Ordinal);
        if (!_impulses.TryGetValue(id, out var mv))
        {
            mv = new MotionValue(0);
            _impulses[id] = mv;
        }
        return mv;
    }

    private void ToggleItem(string id, ReactionItem original, bool currentReacted, int currentCount)
    {
        bool nextReacted = !currentReacted;
        int nextCount = Math.Max(0, currentCount + (nextReacted ? 1 : -1));
        (_overrides ??= new Dictionary<string, (bool, int)>(StringComparer.Ordinal))[id] = (nextReacted, nextCount);
        _revision.Value = _revision.Peek() + 1;

        var impulse = GetImpulse(id);
        double stackedVelocity = Math.Clamp(impulse.Velocity + ImpulseVelocity, -24.0, 24.0);
        impulse.AnimateTo(Root?.Clock, 0.0, ImpulseSpring, initialVelocity: stackedVelocity);

        ReactionItem updated = original with { Reacted = nextReacted, Count = nextCount };
        OnToggle?.Invoke(updated);
    }
}
