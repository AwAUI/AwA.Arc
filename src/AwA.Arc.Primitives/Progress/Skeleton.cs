using System;
using System.Collections.Generic;
using System.Text;
using AwA.Arc.Motion;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Shape preset for <see cref="Skeleton"/> loading placeholders.</summary>
public enum SkeletonShape
{
    Rectangle,
    Circle,
    Text,
}

/// <summary>
/// Muted surface placeholder with a sweeping sheen wave while loading.
/// When <see cref="IsLoading"/> is false and <see cref="Children"/> are provided, reveals content with blur-swap motion.
/// </summary>
public sealed partial class Skeleton : Component
{
    private const string LightSheenStyle = "background: linear-gradient(90deg, transparent 0%, rgba(255,255,255,0.48) 50%, transparent 100%);";
    private const string DarkSheenStyle = "background: linear-gradient(90deg, transparent 0%, rgba(255,255,255,0.09) 50%, transparent 100%);";

    private static readonly Cva<SkeletonShape> s_shape = new(
        "relative block overflow-hidden bg-surface-muted",
        new Dictionary<SkeletonShape, string>
        {
            [SkeletonShape.Rectangle] = "rounded-control h-12 w-full",
            [SkeletonShape.Circle] = "rounded-pill size-10 shrink-0",
            [SkeletonShape.Text] = "rounded-pill h-3.5 w-full",
        });

    // One ref per sheen overlay; the shared ambient loop sweeps them on the compositor
    private List<Ref<Element>>? _sheenRefs;

    /// <summary>Visual shape of the placeholder.</summary>
    public SkeletonShape Shape { get; set; } = SkeletonShape.Rectangle;

    /// <summary>Optional CSS width override (for example <c>"120px"</c> or <c>"60%"</c>).</summary>
    public string? Width { get; set; }

    /// <summary>Optional CSS height override (for example <c>"40px"</c>).</summary>
    public string? Height { get; set; }

    /// <summary>Number of lines rendered when <see cref="Shape"/> is <see cref="SkeletonShape.Text"/> (default 1).</summary>
    public int Lines { get; set; } = 1;

    /// <summary>Whether the skeleton placeholder is loading (default true). When false, reveals <see cref="Children"/>.</summary>
    public bool IsLoading { get; set; } = true;

    /// <summary>Optional content revealed with blur-swap motion once <see cref="IsLoading"/> becomes false.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var theme = ArcThemeManager.Current;
        bool animate = theme.MotionLevel != ArcMotionLevel.Off;
        int sheenCount = !IsLoading || !animate ? 0 : Shape == SkeletonShape.Text && Lines > 1 ? Lines : 1;

        UseEffect(() =>
        {
            if (sheenCount == 0 || _sheenRefs is not { } refs || Root is not { } root)
            {
                return null;
            }

            var loops = new IDisposable?[Math.Min(sheenCount, refs.Count)];
            for (int i = 0; i < loops.Length; i++)
            {
                loops[i] = ArcAmbientMotion.Attach(root, refs[i], ArcAmbientEffect.SkeletonWave);
            }
            return () =>
            {
                foreach (var loop in loops) loop?.Dispose();
            };
        }, sheenCount);

        if (!IsLoading)
        {
            if (Children is { Count: > 0 })
            {
                var revealed = new Div
                {
                    Children = Children,
                };
                return ArcParts.Style(
                    revealed,
                    "arc-skeleton",
                    animate ? "animate-arc-blur-swap" : null,
                    Class,
                    Rest);
            }

            return new Fragment([]);
        }

        string sheenStyle = theme.Appearance == ArcAppearance.Dark ? DarkSheenStyle : LightSheenStyle;

        if (Shape == SkeletonShape.Text && Lines > 1)
        {
            int count = Math.Max(1, Lines);
            var rows = new NodeList(count);
            for (int i = 0; i < count; i++)
            {
                bool isLast = i == count - 1;
                var line = new Div
                {
                    Class = ArcParts.Cn(s_shape.Of(SkeletonShape.Text), isLast ? "w-3/4" : null),
                    Style = BuildSizeStyle(isLast ? null : Width, Height),
                    Children = animate ? new NodeList { BuildSheenOverlay(sheenStyle, i) } : new NodeList(),
                };
                line.Attributes["aria-hidden"] = "true";
                rows.Add(line);
            }

            var group = new Div
            {
                Children = rows,
            };
            group.Attributes["aria-hidden"] = "true";
            return ArcParts.Style(group, "arc-skeleton", "flex w-full flex-col gap-2", Class, Rest);
        }

        string? resolvedWidth = Width;
        string? resolvedHeight = Height;
        if (Shape == SkeletonShape.Circle)
        {
            resolvedWidth ??= Height;
            resolvedHeight ??= Width;
        }

        var node = new Div
        {
            Style = BuildSizeStyle(resolvedWidth, resolvedHeight),
            Children = animate ? new NodeList { BuildSheenOverlay(sheenStyle, 0) } : new NodeList(),
        };
        node.Attributes["aria-hidden"] = "true";
        return ArcParts.Style(node, "arc-skeleton", s_shape.Of(Shape), Class, Rest);
    }

    private Span BuildSheenOverlay(string sheenStyle, int index)
    {
        var refs = _sheenRefs ??= new List<Ref<Element>>(1);
        while (refs.Count <= index) refs.Add(new Ref<Element>());

        var sheen = new Span
        {
            Ref = refs[index],
            Class = "pointer-events-none absolute inset-0",
            Style = sheenStyle,
        };
        sheen.Attributes["data-slot"] = "arc-skeleton-sheen";
        sheen.Attributes["aria-hidden"] = "true";
        return sheen;
    }

    private static StyleValue BuildSizeStyle(string? width, string? height)
    {
        if (string.IsNullOrWhiteSpace(width) && string.IsNullOrWhiteSpace(height))
        {
            return default;
        }
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(width))
        {
            sb.Append("width: ").Append(width).Append(';');
        }
        if (!string.IsNullOrWhiteSpace(height))
        {
            if (sb.Length > 0) sb.Append(' ');
            sb.Append("height: ").Append(height).Append(';');
        }
        return sb.ToString();
    }
}
