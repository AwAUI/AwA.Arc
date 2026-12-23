using System;
using System.Collections.Generic;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Visual tone of an <see cref="Alert"/> banner.</summary>
public enum AlertTone
{
    Neutral,
    Info,
    Success,
    Warning,
    Danger,
}

/// <summary>Arc rounded-panel inline alert banner with semantic tint, tone icon, and optional dismiss control.</summary>
public sealed partial class Alert : Component
{
    private static readonly Cva<AlertTone> s_banner = new(
        "relative flex w-full items-start gap-3 rounded-control border border-border bg-surface p-4 text-sm text-foreground shadow-resting transition-colors",
        new Dictionary<AlertTone, string>
        {
            [AlertTone.Neutral] = "bg-surface border-border text-foreground",
            [AlertTone.Info] = "bg-surface border-border text-foreground",
            [AlertTone.Success] = "bg-surface border-border text-foreground",
            [AlertTone.Warning] = "bg-surface border-border text-foreground",
            [AlertTone.Danger] = "bg-surface border-border text-foreground",
        });

    private static readonly Cva<AlertTone> s_iconTone = new(
        "size-[18px] shrink-0 mt-0.5 pointer-events-none",
        new Dictionary<AlertTone, string>
        {
            [AlertTone.Neutral] = "text-secondary",
            [AlertTone.Info] = "text-accent",
            [AlertTone.Success] = "text-success",
            [AlertTone.Warning] = "text-warning",
            [AlertTone.Danger] = "text-danger",
        });

    private State<bool> _dismissed => field ??= new(false);

    /// <summary>Semantic tone of the alert banner.</summary>
    public AlertTone Tone { get; set; } = AlertTone.Neutral;

    /// <summary>Optional heading shown above the description.</summary>
    public string? Title { get; set; }

    /// <summary>Optional body text.</summary>
    public string? Description { get; set; }

    /// <summary>Optional custom glyph overriding the default tone icon.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>When true, renders a dismiss button that hides the alert.</summary>
    public bool Dismissible { get; set; }

    /// <summary>Invoked when the user dismisses the alert.</summary>
    public Action? OnDismiss { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Optional custom body content rendered beneath the description.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        if (_dismissed.Value)
        {
            return new Fragment();
        }

        var iconDoc = Icon ?? DefaultIcon(Tone);
        var bodyChildren = new NodeList();
        if (!string.IsNullOrEmpty(Title))
        {
            bodyChildren.Add(new UIText(Title) { Class = "font-medium leading-snug text-foreground" });
        }
        if (!string.IsNullOrEmpty(Description))
        {
            bodyChildren.Add(new UIText(Description) { Class = "text-xs text-secondary leading-relaxed" });
        }
        if (Children is { Count: > 0 })
        {
            bodyChildren.Add(new Div { Class = "mt-1", Children = Children });
        }

        var rootChildren = new NodeList
        {
            ArcParts.Glyph(iconDoc, s_iconTone.Of(Tone)),
            new Div { Class = "flex min-w-0 flex-1 flex-col gap-1", Children = bodyChildren },
        };

        if (Dismissible)
        {
            rootChildren.Add(ArcParts.IconButton(
                ArcIcons.X,
                "Dismiss alert",
                _ =>
                {
                    _dismissed.Value = true;
                    OnDismiss?.Invoke();
                },
                "size-7 rounded-pill arc-press-96 -mr-1 -mt-0.5 shrink-0"));
        }

        var root = new Div
        {
            Role = Role.Alert,
            Children = rootChildren,
        };
        root.Attributes["data-tone"] = Tone.ToString().ToLowerInvariant();
        return ArcParts.Style(root, "arc-alert", s_banner.Of(Tone), Class, Rest);
    }

    private static SvgDocument DefaultIcon(AlertTone tone) => tone switch
    {
        AlertTone.Success => ArcIcons.CircleCheck,
        AlertTone.Warning => ArcIcons.TriangleAlert,
        AlertTone.Danger => ArcIcons.CircleAlert,
        _ => ArcIcons.Info,
    };
}
