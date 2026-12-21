using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Inline CC0 vector brand marks, deterministic seeded company emblems, and CRM-specific Lucide glyphs
/// used by <see cref="CrmContacts"/>.
/// </summary>
internal static class CrmContactsIcons
{
    public static readonly SvgDocument Building = ParseStrokeSvg(
        "<path d=\"M6 22V4a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v18Z\"/>" +
        "<path d=\"M6 12H4a2 2 0 0 0-2 2v6a2 2 0 0 0 2 2h2\"/>" +
        "<path d=\"M18 9h2a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2h-2\"/>" +
        "<path d=\"M10 6h4\"/><path d=\"M10 10h4\"/><path d=\"M10 14h4\"/><path d=\"M10 18h4\"/>");

    public static readonly SvgDocument Briefcase = ParseStrokeSvg(
        "<path d=\"M16 20V4a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16\"/>" +
        "<rect width=\"20\" height=\"14\" x=\"2\" y=\"6\" rx=\"2\"/>");

    public static readonly SvgDocument Handshake = ParseStrokeSvg(
        "<path d=\"m11 17 2 2a1 1 0 1 0 3-3\"/>" +
        "<path d=\"m14 14 2.5 2.5a1 1 0 1 0 3-3l-3.88-3.88a3 3 0 0 0-4.24 0l-.88.88a1 1 0 1 1-3-3l2.81-2.81a5.79 5.79 0 0 1 7.06-.87l.47.28a2 2 0 0 0 1.42.25L21 4\"/>" +
        "<path d=\"m21 3 1 11h-2\"/><path d=\"M3 3 2 14l6.5 6.5a1 1 0 1 0 3-3\"/>" +
        "<path d=\"M3 4h8\"/>");

    public static readonly SvgDocument StarFilled = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"currentColor\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<polygon points=\"12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2\"/></svg>");

    public static readonly SvgDocument Snowflake = ParseStrokeSvg(
        "<line x1=\"2\" x2=\"22\" y1=\"12\" y2=\"12\"/><line x1=\"12\" x2=\"12\" y1=\"2\" y2=\"22\"/>" +
        "<path d=\"m20 16-4-4 4-4\"/><path d=\"m4 8 4 4-4 4\"/>" +
        "<path d=\"m16 4-4 4-4-4\"/><path d=\"m8 20 4-4 4 4\"/>");

    public static readonly SvgDocument VelaMark = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\">" +
        "<path d=\"M4.5 5.5L11.2 19.2c.33.68 1.27.68 1.6 0L19.5 5.5\" stroke=\"currentColor\" stroke-width=\"2.4\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
        "<circle cx=\"12\" cy=\"6.5\" r=\"2\" fill=\"currentColor\"/></svg>");

    // Real brand marks (CC0 Simple Icons paths)
    public static readonly SvgDocument BrandStripe = ParseFillSvg(
        "#635BFF",
        "M13.976 9.15c-2.172-.806-3.356-1.426-3.356-2.409 0-.831.683-1.305 1.901-1.305 2.227 0 4.515.858 6.09 1.631l.89-5.494C18.252.975 15.697 0 12.165 0 9.667 0 7.589.654 6.104 1.872 4.56 3.147 3.757 4.992 3.757 7.218c0 4.039 2.467 5.76 6.476 7.219 2.585.92 3.445 1.574 3.445 2.583 0 .98-.84 1.545-2.354 1.545-1.875 0-4.965-.921-6.99-2.109l-.9 5.555C5.175 22.99 8.385 24 11.714 24c2.641 0 4.843-.624 6.328-1.813 1.664-1.305 2.525-3.236 2.525-5.732 0-4.128-2.524-5.851-6.594-7.305h.003z");

    public static readonly SvgDocument BrandSpotify = ParseFillSvg(
        "#1ED760",
        "M12 0C5.4 0 0 5.4 0 12s5.4 12 12 12 12-5.4 12-12S18.66 0 12 0zm5.521 17.34c-.24.359-.66.48-1.021.24-2.82-1.74-6.36-2.101-10.561-1.141-.418.122-.779-.179-.899-.539-.12-.421.18-.78.54-.9 4.56-1.021 8.52-.6 11.64 1.32.42.18.479.659.301 1.02zm1.44-3.3c-.301.42-.841.6-1.262.3-3.239-1.98-8.159-2.58-11.939-1.38-.479.12-1.02-.12-1.14-.6-.12-.48.12-1.021.6-1.141C9.6 9.9 15 10.561 18.72 12.84c.361.181.54.78.241 1.2zm.12-3.36C15.24 8.4 8.82 8.16 5.16 9.301c-.6.179-1.2-.181-1.38-.721-.18-.601.18-1.2.72-1.381 4.26-1.26 11.28-1.02 15.72 1.621.539.3.719 1.02.419 1.56-.299.421-1.02.599-1.559.3z");

    public static readonly SvgDocument BrandGitHub = ParseFillSvg(
        "currentColor",
        "M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12");

    public static readonly SvgDocument BrandNetflix = ParseFillSvg(
        "#E50914",
        "M5.398 0v.006c3.028 8.556 5.37 15.175 8.348 23.596 2.344.058 4.85.398 4.854.398-2.8-7.924-5.923-16.747-8.487-24zm8.489 0v9.63L18.6 22.951c-.043-7.86-.004-15.913.002-22.95zM5.398 1.05V24c1.873-.225 2.81-.312 4.715-.398v-9.22z");

    public static readonly SvgDocument BrandCoinbase = ParseFillSvg(
        "#0052FF",
        "M12 0C5.373 0 0 5.373 0 12s5.373 12 12 12 12-5.373 12-12S18.627 0 12 0zm0 18.08c-3.36 0-6.08-2.72-6.08-6.08S8.64 5.92 12 5.92c2.99 0 5.47 2.16 5.98 5.01h-3.65a2.49 2.49 0 0 0-2.33-1.63 2.5 2.5 0 0 0 0 5c1.07 0 1.98-.67 2.33-1.61h3.65c-.51 2.85-2.99 5.39-5.98 5.39z");

    public static readonly SvgDocument BrandNvidia = ParseFillSvg(
        "#76B900",
        "M8.948 8.798v-1.43a6.7 6.7 0 0 1 .424-.018c3.922-.124 6.493 3.374 6.493 3.374s-2.774 3.851-5.75 3.851c-.398 0-.787-.062-1.158-.185v-4.346c1.528.185 1.837.857 2.747 2.385l2.04-1.714s-1.492-1.952-4-1.952a6.016 6.016 0 0 0-.796.035m0-4.735v2.138l.424-.027c5.45-.185 9.01 4.47 9.01 4.47s-4.08 4.964-8.33 4.964c-.37 0-.733-.035-1.095-.097v1.325c.3.035.61.062.91.062 3.957 0 6.82-2.023 9.593-4.408.459.371 2.34 1.263 2.73 1.652-2.633 2.208-8.772 3.984-12.253 3.984-.335 0-.653-.018-.971-.053v1.864H24V4.063zm0 10.326v1.131c-3.657-.654-4.673-4.46-4.673-4.46s1.758-1.944 4.673-2.262v1.237H8.94c-1.528-.186-2.73 1.245-2.73 1.245s.68 2.412 2.739 3.11M2.456 10.9s2.164-3.197 6.5-3.533V6.201C4.153 6.59 0 10.653 0 10.653s2.35 6.802 8.948 7.42v-1.237c-4.84-.6-6.492-5.936-6.492-5.936z");

    public static readonly SvgDocument BrandSubstack = ParseFillSvg(
        "#FF6719",
        "M22.539 8.242H1.46V5.406h21.08v2.836zM1.46 10.812V24L12 18.11 22.54 24V10.812H1.46zM22.54 0H1.46v2.836h21.08V0z");

    public static readonly SvgDocument BrandLinkedIn = ParseFillSvg(
        "#0A66C2",
        "M20.447 20.452h-3.554v-5.569c0-1.328-.027-3.037-1.852-3.037-1.853 0-2.136 1.445-2.136 2.939v5.667H9.351V9h3.414v1.561h.046c.477-.9 1.637-1.85 3.37-1.85 3.601 0 4.267 2.37 4.267 5.455v6.286zM5.337 7.433c-1.144 0-2.063-.926-2.063-2.065 0-1.138.92-2.063 2.063-2.063 1.14 0 2.064.925 2.064 2.063 0 1.139-.925 2.065-2.064 2.065zm1.782 13.019H3.555V9h3.564v11.452zM22.225 0H1.771C.792 0 0 .774 0 1.729v20.542C0 23.227.792 24 1.771 24h20.451C23.2 24 24 23.227 24 22.271V1.729C24 .774 23.2 0 22.222 0h.003z");

    public static SvgDocument? ResolveBrandSvg(string? brand, string? company)
    {
        string key = !string.IsNullOrWhiteSpace(brand) ? brand.Trim() : (company ?? "").Trim();
        if (key.Length == 0) return null;
        return key.ToLowerInvariant() switch
        {
            "stripe" => BrandStripe,
            "spotify" => BrandSpotify,
            "github" => BrandGitHub,
            "netflix" => BrandNetflix,
            "coinbase" => BrandCoinbase,
            "nvidia" => BrandNvidia,
            "substack" => BrandSubstack,
            _ => null,
        };
    }

    public static Node CompanyMark(string? brand, string? company, string sizeClass = "size-4")
    {
        var brandSvg = ResolveBrandSvg(brand, company);
        if (brandSvg is not null)
        {
            var wrap = new Span
            {
                Class = BlockParts.Cn("inline-flex shrink-0 items-center justify-center rounded-[5px] bg-surface-muted/80 p-0.5 text-foreground", sizeClass),
                Children = [BlockParts.Glyph(brandSvg, "size-full")],
            };
            wrap.Attributes["data-slot"] = "arc-crm-brand-mark";
            return wrap;
        }

        string label = string.IsNullOrWhiteSpace(company) ? "?" : company.Trim();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        double hue = SeededHue(label);
        var bg = isDark ? Oklch.ToColor(0.32, 0.08, hue) : Oklch.ToColor(0.91, 0.06, hue);
        var fg = isDark ? Oklch.ToColor(0.88, 0.09, hue) : Oklch.ToColor(0.36, 0.13, hue);
        string initial = label.Substring(0, 1).ToUpperInvariant();

        var badge = new Span
        {
            Class = BlockParts.Cn("inline-flex shrink-0 items-center justify-center rounded-[5px] text-[10px] font-semibold leading-none select-none", sizeClass),
            Style = "background-color: " + Oklch.ToCssHex(bg) + "; color: " + Oklch.ToCssHex(fg) + ";",
            Children = [new UIText(initial)],
        };
        badge.Attributes["data-slot"] = "arc-crm-seeded-mark";
        badge.Attributes["aria-hidden"] = "true";
        return badge;
    }

    public static SvgDocument StatusIcon(string? tag) => (tag ?? "").Trim().ToLowerInvariant() switch
    {
        "customer" => ArcIcons.CircleCheck,
        "lead" => ArcIcons.Sparkles,
        "partner" => Handshake,
        "at risk" => ArcIcons.TriangleAlert,
        _ => ArcIcons.CircleDot,
    };

    public static SvgDocument ActivityKindIcon(string? kind) => (kind ?? "").Trim().ToLowerInvariant() switch
    {
        "call" => ArcIcons.Phone,
        "note" => ArcIcons.SquarePen,
        "email" => ArcIcons.Mail,
        "deal" => ArcIcons.DollarSign,
        "meeting" => ArcIcons.Calendar,
        _ => ArcIcons.Activity,
    };

    public static bool IsLinkedInSource(string? source)
        => !string.IsNullOrWhiteSpace(source) && source.Contains("linkedin", StringComparison.OrdinalIgnoreCase);

    private static double SeededHue(string input)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < input.Length; i++)
        {
            hash ^= char.ToLowerInvariant(input[i]);
            hash *= 16777619u;
        }
        return hash % 360u;
    }

    private static SvgDocument ParseStrokeSvg(string inner)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            inner + "</svg>");

    private static SvgDocument ParseFillSvg(string fill, string pathData)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"" + fill + "\">" +
            "<path d=\"" + pathData + "\"/></svg>");
}
