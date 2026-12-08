using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Overlapping stack of circular <see cref="Avatar"/> items with an automatic <c>+N</c> overflow badge.</summary>
public sealed partial class AvatarGroup : Component
{
    private static readonly Cva<ControlSize> s_spacing = new(
        "inline-flex items-center",
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "-space-x-2",
            [ControlSize.Medium] = "-space-x-2.5",
            [ControlSize.Large] = "-space-x-3",
        });

    private static readonly Cva<ControlSize> s_overflowSize = new(
        "relative inline-flex shrink-0 items-center justify-center rounded-pill border border-border bg-surface-muted font-semibold text-secondary ring-2 ring-surface select-none tabular-nums",
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "size-8 text-xs",
            [ControlSize.Medium] = "size-10 text-xs",
            [ControlSize.Large] = "size-12 text-sm",
        });

    /// <summary>Maximum number of visible avatars before collapsing the remainder into a <c>+N</c> badge (default 4).</summary>
    public int Max { get; set; } = 4;

    /// <summary>Size applied to avatars created from <see cref="Items"/> and to the overflow badge.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Optional tuple list of <c>(Name, Src)</c> entries to render as <see cref="Avatar"/> nodes.</summary>
    public IReadOnlyList<(string Name, string? Src)>? Items { get; set; }

    /// <summary>Optional explicit child nodes rendered when <see cref="Items"/> is not supplied.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        int max = Math.Max(0, Max);
        var rendered = new NodeList();
        int overflow = 0;

        if (Items is { Count: > 0 } items)
        {
            int visible = max > 0 ? Math.Min(max, items.Count) : items.Count;
            overflow = items.Count - visible;
            for (int i = 0; i < visible; i++)
            {
                var (name, src) = items[i];
                var itemWrap = new Div
                {
                    Key = i,
                    Class = "relative inline-flex rounded-pill",
                    Children =
                    [
                        new Avatar
                        {
                            Name = name,
                            Src = src,
                            Size = Size,
                            Class = "ring-2 ring-surface",
                        },
                    ],
                };
                itemWrap.Attributes["data-slot"] = "arc-avatar-item";
                rendered.Add(itemWrap);
            }
        }
        else if (Children is { Count: > 0 } childNodes)
        {
            int visible = max > 0 ? Math.Min(max, childNodes.Count) : childNodes.Count;
            overflow = childNodes.Count - visible;
            for (int i = 0; i < visible; i++)
            {
                var itemWrap = new Div
                {
                    Key = i,
                    Class = "relative inline-flex rounded-pill ring-2 ring-surface",
                    Children = [childNodes[i]],
                };
                itemWrap.Attributes["data-slot"] = "arc-avatar-item";
                rendered.Add(itemWrap);
            }
        }

        if (overflow > 0)
        {
            var badge = new Div
            {
                Class = s_overflowSize.Of(Size),
                AriaLabel = string.Format(CultureInfo.InvariantCulture, "{0} more", overflow),
                Children = [new UIText("+" + overflow.ToString(CultureInfo.InvariantCulture))],
            };
            badge.Attributes["data-slot"] = "arc-avatar-overflow";
            rendered.Add(badge);
        }

        var root = new Div
        {
            Role = Role.Group,
            Class = ArcParts.Cn(s_spacing.Of(Size), Class),
            Children = rendered,
        };
        root.Attributes["data-slot"] = "arc-avatar-group";
        return root;
    }
}
