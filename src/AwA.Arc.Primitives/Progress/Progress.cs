using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Semantic fill tone for <see cref="Progress"/>.</summary>
public enum ProgressTone
{
    Accent,
    Success,
    Warning,
    Danger,
}

/// <summary>Arc linear progress bar with pill track, smooth fill bar, and optional label readout.</summary>
public sealed partial class Progress : Component
{
    private static readonly Cva<ControlSize> s_trackSize = new(
        "relative w-full overflow-hidden rounded-pill border border-border bg-surface-muted",
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "h-1.5",
            [ControlSize.Medium] = "h-[7px]",
            [ControlSize.Large] = "h-3",
        });

    private static readonly Cva<ProgressTone> s_fillTone = new(
        "h-full rounded-pill transition-[width,background-color] duration-[717ms] ease-[var(--ease-arc-smooth)]",
        new Dictionary<ProgressTone, string>
        {
            [ProgressTone.Accent] = "bg-accent",
            [ProgressTone.Success] = "bg-success",
            [ProgressTone.Warning] = "bg-warning",
            [ProgressTone.Danger] = "bg-danger",
        });

    private Ref<Element> _fillRef => field ??= new();

    /// <summary>Current progress value between 0 and <see cref="Max"/>.</summary>
    public double Value { get; set; }

    /// <summary>Maximum progress value (default 100).</summary>
    public double Max { get; set; } = 100;

    /// <summary>When true, displays an indeterminate shimmer bar instead of a percentage fill.</summary>
    public bool Indeterminate { get; set; }

    /// <summary>Semantic color tone of the filled portion.</summary>
    public ProgressTone Tone { get; set; } = ProgressTone.Accent;

    /// <summary>Track thickness preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>When true, shows a header row with percentage readout (and <see cref="Label"/> if provided).</summary>
    public bool ShowLabel { get; set; }

    /// <summary>Optional descriptive label displayed above the track.</summary>
    public string? Label { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root wrapper.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        double max = Max > 0 ? Max : 100;
        double clamped = double.IsNaN(Value) ? 0 : Math.Clamp(Value, 0, max);
        double percent = (clamped / max) * 100.0;

        bool indeterminate = Indeterminate;
        UseEffect(
            () => indeterminate && ArcAmbientMotion.Attach(Root, _fillRef, ArcAmbientEffect.Breathe) is { } loop ? loop.Dispose : null,
            indeterminate);

        var fill = new Div
        {
            Ref = indeterminate ? _fillRef : null,
            Class = indeterminate
                ? ArcParts.Cn(s_fillTone.Of(Tone), "w-2/5")
                : s_fillTone.Of(Tone),
            Style = indeterminate
                ? (string?)null
                : string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}%", percent),
        };
        fill.Attributes["data-slot"] = "arc-progress-fill";

        var track = new Div
        {
            Role = Role.ProgressBar,
            Class = s_trackSize.Of(Size),
            Children = [fill],
        };
        track.Attributes["data-slot"] = "arc-progress-track";
        track.Attributes["aria-valuemin"] = "0";
        track.Attributes["aria-valuemax"] = max.ToString("0.##", CultureInfo.InvariantCulture);
        if (!Indeterminate)
        {
            track.Attributes["aria-valuenow"] = clamped.ToString("0.##", CultureInfo.InvariantCulture);
        }
        if (!string.IsNullOrEmpty(Label))
        {
            track.AriaLabel = Label;
        }

        var children = new NodeList();
        if (ShowLabel || !string.IsNullOrEmpty(Label))
        {
            var headerChildren = new NodeList();
            if (!string.IsNullOrEmpty(Label))
            {
                headerChildren.Add(new UIText(Label) { Class = "text-xs font-medium text-foreground" });
            }
            if (ShowLabel && !Indeterminate)
            {
                headerChildren.Add(new UIText(string.Format(CultureInfo.InvariantCulture, "{0:0}%", percent))
                {
                    Class = "ml-auto text-xs font-medium text-secondary tabular-nums",
                });
            }
            children.Add(new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children = headerChildren,
            });
        }

        children.Add(track);

        var root = new Div { Children = children };
        root.Attributes["data-tone"] = Tone.ToString().ToLowerInvariant();
        if (Indeterminate)
        {
            root.Attributes["data-indeterminate"] = "true";
        }
        return ArcParts.Style(root, "arc-progress", "flex w-full flex-col gap-1.5", Class, Rest);
    }
}
