using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>
/// Vector SVG path mark parser and official <see cref="OrbitLogos"/> sample catalogs matching
/// <c>ArcGallery/Demos/Playful/OrbitLogos/{Preview,Center,Connect}.axaml</c>.
/// </summary>
public static class OrbitLogosMarks
{
    /// <summary>Official 4-point sparkle star painted in the center hub disc when no custom center is supplied.</summary>
    public const string DefaultCenterPath = "M12 2l2.6 7.4L22 12l-7.4 2.6L12 22l-2.6-7.4L2 12l7.4-2.6z";

    private static readonly ConcurrentDictionary<string, SvgDocument?> s_markCache = new(StringComparer.Ordinal);
    private static SvgDocument? s_defaultCenterDoc;

    /// <summary>Cached 24×24 filled <see cref="SvgDocument"/> for the default center hub sparkle mark.</summary>
    public static SvgDocument DefaultCenterMark => s_defaultCenterDoc ??= TryParsePath(DefaultCenterPath)!;

    /// <summary>
    /// Parses a 24×24 filled SVG path string (Simple Icons / Arc <c>OrbitLogosMark</c> format, non-zero winding rule)
    /// into a cached <see cref="SvgDocument"/> that tints via <c>currentColor</c>.
    /// </summary>
    public static SvgDocument? TryParsePath(string? pathData)
    {
        if (string.IsNullOrWhiteSpace(pathData))
        {
            return null;
        }
        string trimmed = pathData.Trim();
        return s_markCache.GetOrAdd(trimmed, static d =>
        {
            // Reject XML attribute breakouts cleanly.
            if (d.IndexOfAny(['"', '<', '>', '&']) >= 0)
            {
                return null;
            }
            string svg =
                "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\">" +
                "<path fill=\"currentColor\" fill-rule=\"nonzero\" d=\"" + d + "\"/></svg>";
            return SvgDocument.TryParse(svg, out var doc, out _) && doc is not null && !doc.IsEmpty
                ? doc
                : null;
        });
    }

    /// <summary>Resolves the vector mark document for an <see cref="OrbitLogo"/>, or null if none is available.</summary>
    public static SvgDocument? ResolveMark(OrbitLogo logo)
    {
        if (logo.IconSvg is not null)
        {
            return logo.IconSvg;
        }
        if (!string.IsNullOrWhiteSpace(logo.IconPath))
        {
            return TryParsePath(logo.IconPath);
        }
        return null;
    }

    private static Color Hex(byte r, byte g, byte b) => Color.FromRgb(r, g, b);

    /// <summary>
    /// Official 14 integrations across 5 categories from <c>ArcGallery/Demos/Playful/OrbitLogos/Preview.axaml</c>.
    /// </summary>
    public static IReadOnlyList<OrbitLogo> PreviewLogos { get; } =
    [
        new("nimbus", "Nimbus", "NB", "Payments",
            "Starts trials and bills usage as customers grow.",
            Connected: true, Ring: 0, Color: Hex(0x4F, 0x7C, 0xFF),
            IconPath: "M7 18a5 5 0 0 1-.6-9.96A6 6 0 0 1 18 9a4.5 4.5 0 0 1-.5 9z",
            Href: "https://example.com/docs/nimbus"),
        new("ledgerly", "Ledgerly", "LD", "Payments",
            "Posts every invoice to the books the moment it is paid.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M4 4h16v4H4zM4 10h16v4H4zM4 16h10v4H4z"),
        new("coinwise", "Coinwise", "CW", "Payments",
            "Splits payouts between teams and partners.",
            Connected: false, Ring: 0, Color: Hex(0xE0, 0xA1, 0x2B),
            IconPath: "M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zM12 7a5 5 0 1 1 0 10 5 5 0 0 1 0-10z"),
        new("gitpost", "Gitpost", "GP", "Dev",
            "Comments preview links on every pull request.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M12 2l8.66 5v10L12 22l-8.66-5V7z",
            Href: "https://example.com/docs/gitpost"),
        new("buildkit", "Buildkit", "BK", "Dev",
            "Runs your pipeline and reports the result back here.",
            Connected: true, Ring: 0, Color: Hex(0x2F, 0xA3, 0x7C),
            IconPath: "M12 3l10 18H2z"),
        new("stackr", "Stackr", "ST", "Dev",
            "Keeps staging and production in step.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M12 2l10 10-10 10L2 12z"),
        new("chatterbox", "Chatterbox", "CB", "Comms",
            "Posts deploy alerts to your channels.",
            Connected: true, Ring: 0, Color: Hex(0x8A, 0x5C, 0xF6),
            IconPath: "M4 4h16a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2h-7l-5 4v-4H4a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z"),
        new("pingline", "Pingline", "PL", "Comms",
            "Pages whoever is on call when a check fails.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z"),
        new("mailroom", "Mailroom", "MR", "Comms",
            "Sends receipts and product updates from your own domain.",
            Connected: false, Ring: 0, Color: Hex(0xE5, 0x60, 0x3E),
            IconPath: "M5 4h17l-3 16H2z"),
        new("sketchpad", "Sketchpad", "SP", "Design",
            "Turns frames into tokens your app can read.",
            Connected: false, Ring: 1, Color: Hex(0xF2, 0x99, 0x4A),
            IconPath: "M12 2l3 7 7.5.6-5.7 4.9 1.8 7.3L12 17.8l-6.6 4 1.8-7.3L1.5 9.6 9 9z"),
        new("palettely", "Palettely", "PA", "Design",
            "Keeps brand colors in one shared list.",
            Connected: false, Ring: 0, Color: null,
            IconPath: "M12 2a10 10 0 1 0 10 10H12z"),
        new("vaultbox", "Vaultbox", "VB", "Storage",
            "Stores uploads with a link that expires.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M6 3h12a3 3 0 0 1 3 3v12a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3V6a3 3 0 0 1 3-3z",
            Href: "https://example.com/docs/vaultbox"),
        new("driftfile", "Driftfile", "DF", "Storage",
            "Syncs a folder of exports to the team drive.",
            Connected: false, Ring: 0, Color: Hex(0x3A, 0xA6, 0xD8),
            IconPath: "M3 5h7l2 3h9v11H3z"),
        new("archivo", "Archivo", "AR", "Storage",
            "Keeps a year of snapshots you can roll back to.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M10 3h4v7h7v4h-7v7h-4v-7H3v-4h7z"),
    ];

    /// <summary>
    /// Official 4 integrations from <c>ArcGallery/Demos/Playful/OrbitLogos/Center.axaml</c>.
    /// </summary>
    public static IReadOnlyList<OrbitLogo> CenterLogos { get; } =
    [
        new("quillpen", "Quillpen", "QP", "Writing",
            "Drafts release notes from your merged changes.",
            Connected: false, Ring: 0, Color: Hex(0x8A, 0x5C, 0xF6),
            IconPath: "M4 20L16 8l4 4L8 24zM17 7l2-2 4 4-2 2z"),
        new("markup", "Markup", "MU", "Writing",
            "Publishes docs straight from the repository.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M3 4h18v4H3zM3 10h12v4H3zM3 16h18v4H3z"),
        new("lenscap", "Lenscap", "LC", "Media",
            "Resizes and serves every image you upload.",
            Connected: false, Ring: 0, Color: Hex(0xE5, 0x60, 0x3E),
            IconPath: "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zM12 8a4 4 0 1 1 0 8 4 4 0 0 1 0-8z"),
        new("reelio", "Reelio", "RL", "Media",
            "Streams product videos without a player to maintain.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M5 4l15 8-15 8z"),
    ];

    /// <summary>
    /// Official 5 integrations from <c>ArcGallery/Demos/Playful/OrbitLogos/Connect.axaml</c>.
    /// </summary>
    public static IReadOnlyList<OrbitLogo> ConnectLogos { get; } =
    [
        new("parcel", "Parcel", "PC", "Shipping",
            "Prints labels and tracks every box.",
            Connected: false, Ring: 0, Color: Hex(0xE0, 0xA1, 0x2B),
            IconPath: "M12 2l9 5v10l-9 5-9-5V7z"),
        new("routely", "Routely", "RT", "Shipping",
            "Picks the cheapest route for each order.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M3 11l18-8-8 18-2-8z"),
        new("dockside", "Dockside", "DS", "Shipping",
            "Tells the warehouse what arrives today.",
            Connected: false, Ring: 0, Color: Hex(0x3A, 0xA6, 0xD8),
            IconPath: "M4 14h16l-2 6H6zM11 3h2v9h-2z"),
        new("tallyman", "Tallyman", "TM", "Inventory",
            "Counts stock and warns before a shelf runs dry.",
            Connected: false, Ring: 1, Color: null,
            IconPath: "M4 4h4v16H4zM10 4h4v16h-4zM16 4h4v16h-4z"),
        new("binwise", "Binwise", "BW", "Inventory",
            "Maps each product to its bin.",
            Connected: false, Ring: 1, Color: Hex(0x2F, 0xA3, 0x7C),
            IconPath: "M3 8l9-5 9 5v11H3z"),
    ];
}
