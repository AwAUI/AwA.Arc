using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Registers the <c>AwA.Arc.Blocks.App</c> Tailwind stylesheet.</summary>
public static class ArcBlocksAppControls
{
    public static void Register()
    {
        // Base stylesheets must register before this package: same-layer plain utilities
        // (e.g. .flex-col) entering the cascade after the container-query variants would
        // win by document order and the wide-layout @[...] rules would never apply (AwAUI/AwA.Arc#14).
        ArcControls.RegisterPrimitives();
        ArcChartsControls.Register();
        ArcTablesControls.Register();
        ArcExtrasControls.Register();
        QrCode.ArcQrCodeControls.Register();
        ArcBlocksCoreControls.Register();
        ArcBlocksAppTailwind.Register();
    }
}

internal static class AppBlockHelpers
{
    public static Span Kbd(string text)
        => new Span { Class = "arc-app-kbd font-mono", Children = [new UIText(text)] };

    public static Div FieldLabel(string label, Node control, string? hint = null, string? error = null)
    {
        var children = new NodeList
        {
            new Div { Class = "text-xs font-medium text-foreground", Children = [new UIText(label)] },
            control,
        };
        if (!string.IsNullOrEmpty(error))
        {
            children.Add(new Div { Class = "text-xs text-danger", Children = [new UIText(error)] });
        }
        else if (!string.IsNullOrEmpty(hint))
        {
            children.Add(new Div { Class = "text-xs text-muted", Children = [new UIText(hint)] });
        }

        return new Div { Class = "flex flex-col gap-1.5", Children = children };
    }

    public static Node HighlightText(string text, string? query)
    {
        if (string.IsNullOrWhiteSpace(query) || string.IsNullOrEmpty(text))
        {
            return new UIText(text);
        }

        string needle = query.Trim();
        int idx = text.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
        {
            return new UIText(text);
        }

        var parts = new NodeList();
        int pos = 0;
        while (idx >= 0)
        {
            if (idx > pos)
            {
                parts.Add(new UIText(text[pos..idx]));
            }
            parts.Add(new Span
            {
                Class = "rounded bg-accent-subtle px-0.5 font-semibold text-accent",
                Children = [new UIText(text.Substring(idx, needle.Length))],
            });
            pos = idx + needle.Length;
            idx = text.IndexOf(needle, pos, StringComparison.OrdinalIgnoreCase);
        }
        if (pos < text.Length)
        {
            parts.Add(new UIText(text[pos..]));
        }

        return new Span { Class = "inline", Children = parts };
    }

    public static string FormatInt(int value)
        => value.ToString("N0", CultureInfo.InvariantCulture);

    public static IReadOnlyList<BlockPerson> SampleTeam() =>
    [
        new("maya", "Maya Lin", "Staff Engineer", "maya@acme.dev", "Platform", "ML", PresenceStatus.Online),
        new("devon", "Devon Brooks", "Design Lead", "devon@acme.dev", "Design", "DB", PresenceStatus.Online),
        new("priya", "Priya Nair", "Product Manager", "priya@acme.dev", "Product", "PN", PresenceStatus.Away),
        new("alex", "Alex Rivera", "Security Engineer", "alex@acme.dev", "Security", "AR", PresenceStatus.Online),
        new("sam", "Sam Okafor", "Data Engineer", "sam@acme.dev", "Data", "SO", PresenceStatus.Busy),
        new("claire", "Claire Zhou", "Frontend Engineer", "claire@acme.dev", "Core UI", "CZ", PresenceStatus.Offline),
    ];
}
