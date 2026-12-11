using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Ranked breakdown item for <see cref="MetricsDashboard"/>.</summary>
public sealed record MetricsBreakdownRow(string Name, string Subtitle, double Value, double DeltaPercent);

/// <summary>Analytics site property inside <see cref="MetricsDashboard"/>.</summary>
public sealed record MetricsSite(
    string Id,
    string Name,
    string Detail,
    string Tone,
    double BaseVisitors,
    double GrowthPerDay,
    double PagesPerVisit,
    double ConversionRate,
    double BounceRate,
    double VisitDurationSeconds,
    double WeekendFactor,
    int RealtimeBase);

/// <summary>Top-level KPI metric specification inside <see cref="MetricsDashboard"/>.</summary>
public sealed record MetricsMetricSpec(string Key, string Label, string Unit, bool LowerIsBetter = false);

/// <summary>Static dimension catalog item (page, referrer, country, device, etc.) inside <see cref="MetricsDashboard"/>.</summary>
public sealed record MetricsDimensionItem(
    string Id,
    string Label,
    double Share,
    string? Logo = null,
    string? Code = null,
    double Conv = 1.0,
    double Bounce = 1.0,
    double Duration = 1.0);

/// <summary>Active dimension filter applied to <see cref="MetricsDashboard"/>.</summary>
public sealed record MetricsFilter(string Dim, string Id);

/// <summary>Inclusive day-index span (0..199 where 199 is 2026-11-11).</summary>
public sealed record MetricsDateSpan(int Start, int End);

/// <summary>Saved analytics view preset in the sidebar of <see cref="MetricsDashboard"/>.</summary>
public sealed record MetricsSavedView(
    string Id,
    string Label,
    string Site,
    string Range,
    MetricsDateSpan? Custom,
    IReadOnlyList<MetricsFilter> Filters);

/// <summary>Conversion goal specification inside <see cref="MetricsDashboard"/>.</summary>
public sealed record MetricsGoalSpec(string Id, string Label, string Detail, double Rate, double PerVisitor, string BaseMetric);

/// <summary>Daily aggregated metrics point for a single day in <see cref="MetricsDashboard"/>.</summary>
public sealed record MetricsDayPoint(double Visitors, double Pageviews, double Signups, double Bounce, double Duration);

/// <summary>Computed KPI summary (current, previous, signed delta) for a date range.</summary>
public sealed record MetricsSummary(double Value, double Previous, double Delta);

/// <summary>Computed ranked breakdown row for a dimension under current filters &amp; range.</summary>
public sealed record MetricsComputedRow(
    string Dim,
    string Id,
    string Label,
    string? Logo,
    string? Code,
    double Share,
    double Visitors,
    double Previous,
    double Pageviews,
    double Signups,
    double Bounce,
    double Duration);

/// <summary>Selected row or goal open in the floating detail drawer.</summary>
public sealed record MetricsDetailSelection(string Kind, string? Dim, string Id);

/// <summary>Date range preset option in the range selector.</summary>
public sealed record MetricsRangePreset(string Key, string Label, string ShortLabel);

/// <summary>
/// Full-page Web Analytics Metrics Dashboard screen (1:1 port of official <c>uiarc.dev/components/screens/metrics-dashboard</c>):
/// <para>
/// Features Halden multi-site analytics (<c>halden.io</c>, <c>docs.halden.io</c>, <c>status.halden.io</c>),
/// primary nav (<c>Overview</c>, <c>Pages</c>, <c>Sources</c>, <c>Locations</c>, <c>Devices</c>, <c>Goals</c>),
/// saved views (<c>Launch week</c>, <c>Pricing page</c>, <c>Organic search</c>, <c>DACH visitors</c>) with save-view creation,
/// realtime <c>Online now</c> 30-bar pulse card, date range dropdown &amp; CSV export, interactive filter chips &amp; searchable
/// filter popover, a single retained 60fps <see cref="DrawingSurface"/> rendering the 5-KPI hero card, monotone cubic spline
/// area chart with previous-period dashed overlay, hover crosshair + tooltip, drag-to-zoom brush selection, breakdown cards,
/// sortable drilldown tables, and an isolated floating right detail drawer — all with 0 root VDOM rebuilds and 0 idle timers.
/// </para>
/// </summary>
public sealed partial class MetricsDashboard : Component
{
    public static readonly DateTime ReferenceDate = new(2026, 11, 11, 0, 0, 0, DateTimeKind.Utc);
    private const int HistoryDays = 200;
    private const int MorphGridPoints = 64;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly string[] s_months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private static readonly string[] s_shortWeekdays = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

    private static readonly float[] s_prevDashes = [4.0f, 4.0f];
    private static readonly double[] s_niceMultipliers = [1.0, 2.0, 2.5, 5.0, 10.0];
    private static readonly char[] s_csvChars = [',', '"', '\n', '\r'];
    private static readonly Stroke s_gridStroke = new(1.0f);
    private static readonly Stroke s_borderStroke = new(1.0f);
    private static readonly Stroke s_lineStroke = new(1.85f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_prevStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round, dashes: s_prevDashes, dashOffset: 0f);
    private static readonly Stroke s_crosshairStroke = new(1.0f);
    private static readonly Stroke s_arrowStroke = new(1.6f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusStroke = new(2.0f);

    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 10f, 28f, 0f, Color.FromRgba(0, 0, 0, 22));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 12f, 32f, 0f, Color.FromRgba(0, 0, 0, 96));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, 0f, Color.FromRgba(0, 0, 0, 52));

    // ---- Official Reference Datasets ----

    public static IReadOnlyList<MetricsMetricSpec> AllMetrics { get; } =
    [
        new("visitors", "Visitors", "count", LowerIsBetter: false),
        new("pageviews", "Page views", "count", LowerIsBetter: false),
        new("signups", "Signups", "count", LowerIsBetter: false),
        new("bounce", "Bounce rate", "percent", LowerIsBetter: true),
        new("duration", "Visit duration", "seconds", LowerIsBetter: false),
    ];

    public static IReadOnlyList<MetricsSite> DefaultSites { get; } =
    [
        new("web", "halden.io", "Marketing site", "violet", 1380, 2.1, 2.9, 3.6, 41, 148, 0.74, 142),
        new("docs", "docs.halden.io", "Developer docs", "sky", 760, 1.4, 4.6, 1.1, 29, 262, 0.52, 87),
        new("status", "status.halden.io", "Status page", "amber", 210, 0.3, 1.6, 0.2, 63, 71, 0.86, 19),
    ];

    public static IReadOnlyList<MetricsRangePreset> AllRangePresets { get; } =
    [
        new("7d", "Last 7 days", "7 days"),
        new("30d", "Last 30 days", "30 days"),
        new("90d", "Last 90 days", "90 days"),
        new("mtd", "Month to date", "Nov"),
        new("lastMonth", "Last month", "Oct"),
    ];

    public static IReadOnlyList<MetricsGoalSpec> AllGoals { get; } =
    [
        new("signed-up", "Signed up", "Account created", 1.0, 1.0, "signups"),
        new("invited", "Invited a teammate", "From onboarding", 0.61, 1.8, "signups"),
        new("first-invoice", "Sent first invoice", "Within 7 days of signup", 0.47, 1.0, "signups"),
        new("checkout", "Started checkout", "Plan picker opened", 0.42, 1.3, "signups"),
        new("upgraded", "Upgraded to Pro", "Paid plan started", 0.18, 1.0, "signups"),
        new("docs-search", "Searched docs", "From the site header", 0.09, 2.4, "visitors"),
    ];

    public static IReadOnlyList<MetricsSavedView> DefaultSavedViews { get; } =
    [
        new("view-launch", "Launch week", "web", "custom", new MetricsDateSpan(191, 197), Array.Empty<MetricsFilter>()),
        new("view-pricing", "Pricing page", "web", "30d", null, [new MetricsFilter("page", "/pricing")]),
        new("view-organic", "Organic search", "web", "90d", null, [new MetricsFilter("source", "google")]),
        new("view-dach", "DACH visitors", "web", "30d", null, [new MetricsFilter("country", "DE"), new MetricsFilter("country", "CH")]),
    ];

    private static readonly Dictionary<string, string> s_dimLabels = new(StringComparer.Ordinal)
    {
        ["page"] = "Page",
        ["entry"] = "Entry page",
        ["source"] = "Source",
        ["campaign"] = "Campaign",
        ["country"] = "Country",
        ["city"] = "City",
        ["device"] = "Device",
        ["browser"] = "Browser",
        ["os"] = "OS",
    };

    private static readonly string[] s_filterableDims = ["page", "source", "campaign", "country", "device", "browser", "os"];

    private sealed record BreakdownTab(string Dim, string Label, string Noun);
    private sealed record BreakdownGroup(string Id, string Label, IReadOnlyList<BreakdownTab> Tabs);

    private static readonly BreakdownGroup[] s_groups =
    [
        new("pages", "Pages", [new("page", "Top pages", "pages"), new("entry", "Entry pages", "entry pages")]),
        new("sources", "Sources", [new("source", "Referrers", "referrers"), new("campaign", "Campaigns", "campaigns")]),
        new("locations", "Locations", [new("country", "Countries", "countries"), new("city", "Cities", "cities")]),
        new("devices", "Devices", [new("device", "Devices", "device types"), new("browser", "Browsers", "browsers"), new("os", "Systems", "systems")]),
    ];

    private static readonly Dictionary<string, MetricsDimensionItem[]> s_pagesBySite = new(StringComparer.Ordinal)
    {
        ["web"] =
        [
            new("/", "/", 0.58),
            new("/pricing", "/pricing", 0.27, Conv: 2.1, Bounce: 0.7),
            new("/product/invoicing", "/product/invoicing", 0.16, Conv: 1.3),
            new("/signup", "/signup", 0.12, Conv: 4.2, Bounce: 0.4),
            new("/blog/net-30-is-dead", "/blog/net-30-is-dead", 0.094, Conv: 0.4, Bounce: 1.5, Duration: 1.6),
            new("/customers", "/customers", 0.081, Conv: 1.2),
            new("/changelog", "/changelog", 0.066, Duration: 1.3),
            new("/integrations/stripe", "/integrations/stripe", 0.052, Conv: 1.4),
            new("/blog/eu-vat-rules-2027", "/blog/eu-vat-rules-2027", 0.044, Conv: 0.5, Bounce: 1.4, Duration: 1.7),
            new("/about", "/about", 0.031),
            new("/careers", "/careers", 0.024, Conv: 0.1),
            new("/security", "/security", 0.019, Conv: 1.6),
        ],
        ["docs"] =
        [
            new("/", "/", 0.46),
            new("/quickstart", "/quickstart", 0.31, Conv: 1.8),
            new("/api/invoices", "/api/invoices", 0.22, Duration: 1.3),
            new("/api/webhooks", "/api/webhooks", 0.17, Duration: 1.4),
            new("/guides/recurring-billing", "/guides/recurring-billing", 0.12, Duration: 1.5),
            new("/sdks/node", "/sdks/node", 0.10),
            new("/api/authentication", "/api/authentication", 0.089),
            new("/guides/tax", "/guides/tax", 0.061, Duration: 1.4),
            new("/changelog", "/changelog", 0.052),
            new("/sdks/python", "/sdks/python", 0.047),
            new("/errors", "/errors", 0.038, Bounce: 0.8),
            new("/guides/migrate-from-stripe-billing", "/guides/migrate-from-stripe-billing", 0.029, Conv: 2.4),
        ],
        ["status"] =
        [
            new("/", "/", 0.81),
            new("/incidents/2026-11-04-api-latency", "/incidents/2026-11-04-api-latency", 0.24, Duration: 1.4),
            new("/history", "/history", 0.12),
            new("/incidents/2026-10-21-webhook-delays", "/incidents/2026-10-21-webhook-delays", 0.09),
            new("/subscribe", "/subscribe", 0.046, Conv: 6.0),
            new("/uptime", "/uptime", 0.041),
        ],
    };

    private static readonly Dictionary<string, MetricsDimensionItem[]> s_entriesBySite = new(StringComparer.Ordinal)
    {
        ["web"] =
        [
            new("/", "/", 0.44),
            new("/blog/net-30-is-dead", "/blog/net-30-is-dead", 0.13, Conv: 0.4, Bounce: 1.5),
            new("/pricing", "/pricing", 0.11, Conv: 2.1),
            new("/product/invoicing", "/product/invoicing", 0.07, Conv: 1.3),
            new("/blog/eu-vat-rules-2027", "/blog/eu-vat-rules-2027", 0.05, Conv: 0.5, Bounce: 1.4),
            new("/integrations/stripe", "/integrations/stripe", 0.04, Conv: 1.4),
            new("/customers", "/customers", 0.03),
            new("/changelog", "/changelog", 0.025),
        ],
        ["docs"] =
        [
            new("/quickstart", "/quickstart", 0.29, Conv: 1.8),
            new("/", "/", 0.24),
            new("/api/webhooks", "/api/webhooks", 0.12),
            new("/api/invoices", "/api/invoices", 0.10),
            new("/errors", "/errors", 0.06),
            new("/guides/migrate-from-stripe-billing", "/guides/migrate-from-stripe-billing", 0.04, Conv: 2.4),
        ],
        ["status"] =
        [
            new("/", "/", 0.71),
            new("/incidents/2026-11-04-api-latency", "/incidents/2026-11-04-api-latency", 0.19),
            new("/incidents/2026-10-21-webhook-delays", "/incidents/2026-10-21-webhook-delays", 0.07),
        ],
    };

    private static readonly MetricsDimensionItem[] s_sources =
    [
        new("direct", "Direct", 0.36, Logo: "direct"),
        new("google", "Google", 0.27, Logo: "google", Conv: 1.2, Bounce: 0.9),
        new("x", "X", 0.085, Logo: "x", Conv: 0.6, Bounce: 1.25),
        new("hackernews", "Hacker News", 0.062, Logo: "hackernews", Conv: 0.5, Bounce: 1.35, Duration: 0.8),
        new("github", "GitHub", 0.048, Logo: "github", Conv: 1.4, Duration: 1.3),
        new("linkedin", "LinkedIn", 0.041, Logo: "linkedin", Conv: 1.1),
        new("substack", "Substack", 0.033, Logo: "substack", Conv: 1.6, Duration: 1.4),
        new("youtube", "YouTube", 0.022, Logo: "youtube", Duration: 1.2),
        new("bluesky", "Bluesky", 0.018, Logo: "bluesky", Conv: 0.8),
        new("chatgpt.com", "chatgpt.com", 0.015, Logo: "web", Conv: 1.9),
        new("producthunt.com", "producthunt.com", 0.012, Logo: "web", Bounce: 1.2),
    ];

    private static readonly MetricsDimensionItem[] s_campaigns =
    [
        new("launch-week-26", "launch-week-26", 0.048, Conv: 1.5),
        new("bf-early-access", "bf-early-access", 0.021, Conv: 2.2),
        new("halden-weekly-nov", "halden-weekly-nov", 0.019, Conv: 1.6),
        new("x-ads-q4", "x-ads-q4", 0.017, Conv: 0.7, Bounce: 1.3),
        new("linkedin-cfo-series", "linkedin-cfo-series", 0.011, Conv: 1.3),
        new("partner-stripe", "partner-stripe", 0.008, Conv: 1.8),
    ];

    private static readonly MetricsDimensionItem[] s_countries =
    [
        new("US", "United States", 0.34, Code: "US"),
        new("DE", "Germany", 0.11, Code: "DE", Conv: 1.1),
        new("GB", "United Kingdom", 0.09, Code: "GB"),
        new("CH", "Switzerland", 0.06, Code: "CH", Conv: 1.3),
        new("FR", "France", 0.05, Code: "FR"),
        new("NL", "Netherlands", 0.04, Code: "NL", Conv: 1.2),
        new("CA", "Canada", 0.04, Code: "CA"),
        new("IN", "India", 0.035, Code: "IN", Conv: 0.6, Bounce: 1.2),
        new("AU", "Australia", 0.025, Code: "AU"),
        new("SE", "Sweden", 0.02, Code: "SE", Conv: 1.2),
        new("ES", "Spain", 0.018, Code: "ES"),
        new("BR", "Brazil", 0.015, Code: "BR", Conv: 0.7),
    ];

    private static readonly MetricsDimensionItem[] s_cities =
    [
        new("san-francisco", "San Francisco", 0.07, Code: "US", Conv: 1.2),
        new("new-york", "New York", 0.065, Code: "US"),
        new("london", "London", 0.055, Code: "GB"),
        new("berlin", "Berlin", 0.04, Code: "DE", Conv: 1.1),
        new("zurich", "Z\u00FCrich", 0.032, Code: "CH", Conv: 1.3),
        new("austin", "Austin", 0.03, Code: "US"),
        new("paris", "Paris", 0.028, Code: "FR"),
        new("seattle", "Seattle", 0.028, Code: "US"),
        new("amsterdam", "Amsterdam", 0.025, Code: "NL"),
        new("munich", "Munich", 0.022, Code: "DE"),
        new("toronto", "Toronto", 0.02, Code: "CA"),
        new("bengaluru", "Bengaluru", 0.018, Code: "IN"),
        new("hamburg", "Hamburg", 0.016, Code: "DE"),
        new("sydney", "Sydney", 0.014, Code: "AU"),
        new("geneva", "Geneva", 0.012, Code: "CH"),
        new("manchester", "Manchester", 0.012, Code: "GB"),
        new("stockholm", "Stockholm", 0.011, Code: "SE"),
        new("madrid", "Madrid", 0.009, Code: "ES"),
        new("lyon", "Lyon", 0.008, Code: "FR"),
        new("sao-paulo", "S\u00E3o Paulo", 0.008, Code: "BR"),
    ];

    private static readonly MetricsDimensionItem[] s_devices =
    [
        new("desktop", "Desktop", 0.63, Conv: 1.3, Bounce: 0.85, Duration: 1.2),
        new("mobile", "Mobile", 0.34, Conv: 0.55, Bounce: 1.3, Duration: 0.7),
        new("tablet", "Tablet", 0.03, Conv: 0.8),
    ];

    private static readonly MetricsDimensionItem[] s_browsers =
    [
        new("chrome", "Chrome", 0.52),
        new("safari", "Safari", 0.27),
        new("firefox", "Firefox", 0.07, Conv: 1.1),
        new("edge", "Edge", 0.06),
        new("arc", "Arc", 0.05, Conv: 1.4),
        new("brave", "Brave", 0.02),
        new("samsung", "Samsung Internet", 0.01, Conv: 0.6),
    ];

    private static readonly MetricsDimensionItem[] s_os =
    [
        new("macos", "macOS", 0.46, Conv: 1.3),
        new("windows", "Windows", 0.24),
        new("ios", "iOS", 0.19, Conv: 0.6, Bounce: 1.25),
        new("android", "Android", 0.08, Conv: 0.5, Bounce: 1.3),
        new("linux", "Linux", 0.03, Conv: 1.2),
    ];

    private sealed record SpikeSpec(int DayIndex, double Lift, double Decay, string[] Sites);

    private static readonly SpikeSpec[] s_spikes =
    [
        new(IndexOfDate(2026, 10, 21), 1.3, 0.45, ["web", "docs"]),
        new(IndexOfDate(2026, 11, 3), 0.75, 0.72, ["web", "docs"]),
        new(IndexOfDate(2026, 11, 4), 2.6, 0.35, ["status"]),
        new(IndexOfDate(2026, 10, 21), 1.4, 0.4, ["status"]),
    ];

    // Static cache of raw 200-day base site series
    private static readonly Dictionary<string, MetricsDayPoint[]> s_baseSeriesCache = new(StringComparer.Ordinal);

    // Official brand vector logos (24x24 viewBox, filled)
    private sealed record BrandLogoSpec(string PathData, Color? BrandColor);

    private static readonly Dictionary<string, BrandLogoSpec> s_brandLogos = new(StringComparer.Ordinal)
    {
        ["google"] = new("M12.48 10.92v3.28h7.84c-.24 1.84-.853 3.187-1.787 4.133-1.147 1.147-2.933 2.4-6.053 2.4-4.827 0-8.6-3.893-8.6-8.72s3.773-8.72 8.6-8.72c2.6 0 4.507 1.027 5.907 2.347l2.307-2.307C18.747 1.44 16.133 0 12.48 0 5.867 0 .307 5.387.307 12s5.56 12 12.173 12c3.573 0 6.267-1.173 8.373-3.36 2.16-2.16 2.84-5.213 2.84-7.667 0-.76-.053-1.467-.173-2.053H12.48z", Color.FromRgba(66, 133, 244, 255)),
        ["x"] = new("M18.901 1.153h3.68l-8.04 9.19L24 22.846h-7.406l-5.8-7.584-6.638 7.584H.474l8.6-9.83L0 1.154h7.594l5.243 6.932ZM17.61 20.644h2.039L6.486 3.24H4.298Z", null),
        ["github"] = new("M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12", null),
        ["linkedin"] = new("M20.447 20.452h-3.554v-5.569c0-1.328-.027-3.037-1.852-3.037-1.853 0-2.136 1.445-2.136 2.939v5.667H9.351V9h3.414v1.561h.046c.477-.9 1.637-1.85 3.37-1.85 3.601 0 4.267 2.37 4.267 5.455v6.286zM5.337 7.433c-1.144 0-2.063-.926-2.063-2.065 0-1.138.92-2.063 2.063-2.063 1.14 0 2.064.925 2.064 2.063 0 1.139-.925 2.065-2.064 2.065zm1.782 13.019H3.555V9h3.564v11.452zM22.225 0H1.771C.792 0 0 .774 0 1.729v20.542C0 23.227.792 24 1.771 24h20.451C23.2 24 24 23.227 24 22.271V1.729C24 .774 23.2 0 22.222 0h.003z", Color.FromRgba(10, 102, 194, 255)),
        ["youtube"] = new("M23.498 6.186a3.016 3.016 0 0 0-2.122-2.136C19.505 3.545 12 3.545 12 3.545s-7.505 0-9.377.505A3.017 3.017 0 0 0 .502 6.186C0 8.07 0 12 0 12s0 3.93.502 5.814a3.016 3.016 0 0 0 2.122 2.136c1.871.505 9.376.505 9.376.505s7.505 0 9.377-.505a3.015 3.015 0 0 0 2.122-2.136C24 15.93 24 12 24 12s0-3.93-.502-5.814zM9.545 15.568V8.432L15.818 12l-6.273 3.568z", Color.FromRgba(255, 0, 0, 255)),
        ["bluesky"] = new("M12 10.8c-1.087-2.114-4.046-6.053-6.798-7.995C2.566.944 1.561 1.266.902 1.565.139 1.908 0 3.08 0 3.768c0 .69.378 5.65.624 6.479.815 2.736 3.713 3.66 6.383 3.364.136-.02.275-.039.415-.056-.138.022-.276.04-.415.056-3.912.58-7.387 2.005-2.83 7.078 5.013 5.19 6.87-1.113 7.823-4.308.953 3.195 2.05 9.271 7.733 4.308 4.267-4.308 1.172-6.498-2.74-7.078a8.741 8.741 0 0 1-.415-.056c.14.017.279.036.415.056 2.67.297 5.568-.628 6.383-3.364.246-.828.624-5.79.624-6.478 0-.69-.139-1.861-.902-2.206-.659-.298-1.664-.62-4.3 1.24C16.046 4.748 13.087 8.687 12 10.8Z", Color.FromRgba(17, 133, 254, 255)),
        ["hackernews"] = new("M0 24V0h24v24H0zM6.951 5.896l4.112 7.708v5.064h1.583v-4.972l4.148-7.799h-1.749l-2.457 4.875c-.372.745-.688 1.434-.688 1.434s-.297-.708-.651-1.434L8.831 5.896h-1.88z", Color.FromRgba(255, 102, 0, 255)),
        ["substack"] = new("M22.539 8.242H1.46V5.406h21.08v2.836zM1.46 10.812V24L12 18.11 22.54 24V10.812H1.46zM22.54 0H1.46v2.836h21.08V0z", Color.FromRgba(255, 103, 25, 255)),
    };

    private static readonly Dictionary<string, SvgDocument> s_brandSvgCache = new(StringComparer.Ordinal);

    // ---- Isolated Reactive Leaf States (NEVER read inside MetricsDashboard.Build() -> 0 root rebuilds!) ----
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _headerVersion = new(0);
    private readonly State<int> _toolbarVersion = new(0);
    private readonly State<int> _detailVersion = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _surfaceRef = new();

    // Cached delegates (zero per-frame allocations)
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // ---- Mutable Workspace State (plain fields) ----
    private string _siteId = "web";
    private string _navId = "overview"; // "overview", "pages", "sources", "locations", "devices", "goals", or "view-*"
    private string _rangeKey = "30d";   // "7d", "30d", "90d", "mtd", "lastMonth", "custom"
    private MetricsDateSpan? _customSpan;
    private string? _preZoomRange;
    private string _metricKey = "visitors";
    private bool _compare;
    private bool _excludeInternal = true;
    private bool _weeklyEmail = true;
    private readonly List<MetricsFilter> _filters = new();
    private readonly List<MetricsSavedView> _savedViews = new();
    private readonly Dictionary<string, string> _groupTabs = new(StringComparer.Ordinal)
    {
        ["pages"] = "page",
        ["sources"] = "source",
        ["locations"] = "country",
        ["devices"] = "device",
    };

    private MetricsDetailSelection? _detail;
    private string _tableSortKey = "visitors";
    private bool _tableSortAsc;
    private string _tableSearch = "";
    private bool _siteMenuOpen;
    private bool _accountMenuOpen;
    private bool _rangeMenuOpen;
    private bool _filterPopOpen;
    private string _filterSearch = "";
    private int _filterActiveIndex;
    private bool _exported;
    private string _lastExportedCsv = "";
    private bool _detailCopied;
    private int _savedViewSeq;

    // Computed Analytics Cache (recomputed when site/range/filters/excludeInternal changes)
    private FilterProfile _profile;
    private MetricsDateSpan _currentSpan = new(170, 199);
    private MetricsDateSpan _prevSpan = new(140, 169);
    private MetricsDayPoint[] _fullSeries = Array.Empty<MetricsDayPoint>();
    private MetricsDayPoint[] _curSeries = Array.Empty<MetricsDayPoint>();
    private MetricsDayPoint[] _prevSeries = Array.Empty<MetricsDayPoint>();
    private readonly Dictionary<string, MetricsSummary> _totals = new(StringComparer.Ordinal);
    private BaseMetrics _baseMetrics;
    private readonly Dictionary<string, List<MetricsComputedRow>> _rowsCache = new(StringComparer.Ordinal);
    private ChartScale _scale;
    private double[] _curChartValues = Array.Empty<double>();
    private double[] _prevChartValues = Array.Empty<double>();

    // 60Hz Animation State (springs -> 0 idle timers when settled!)
    private readonly double[] _kpiCur = new double[5];
    private readonly double[] _kpiVel = new double[5];
    private readonly double[] _kpiTarget = new double[5];

    private readonly double[] _curGridVal = new double[MorphGridPoints];
    private readonly double[] _curGridVel = new double[MorphGridPoints];
    private readonly double[] _curGridTarget = new double[MorphGridPoints];
    private readonly double[] _prevGridVal = new double[MorphGridPoints];
    private readonly double[] _prevGridVel = new double[MorphGridPoints];
    private readonly double[] _prevGridTarget = new double[MorphGridPoints];
    private double _compareAlpha;
    private double _compareAlphaVel;
    private double _compareAlphaTarget;
    private readonly Dictionary<string, BarSpring> _barSprings = new(StringComparer.Ordinal);

    // Interactive Chart Scrubbing, Brush Zoom & Hover State
    private int? _hoveredPointIndex;
    private bool _brushing;
    private int _brushFrom;
    private int _brushTo;
    private bool _hasBrushSelection;
    private string? _hoveredHitKey;
    private bool _surfaceFocused;

    // Recorded Hit-Test Geometry (surface-local coordinates, rebuilt during Paint)
    private Rect _plotRect;
    private bool _hasPlotRect;
    private Rect _compareToggleRect;
    private bool _hasCompareToggleRect;
    private Rect _resetZoomRect;
    private bool _hasResetZoomRect;
    private readonly List<KpiHit> _kpiHits = new();
    private readonly List<CardTabHit> _cardTabHits = new();
    private readonly List<RowHit> _rowHits = new();
    private readonly List<ViewAllHit> _viewAllHits = new();
    private readonly List<SortColHit> _sortColHits = new();

    // Animation loop & cached rendering resources
    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;
    private float _lastMeasuredHeight = -1f;

    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private readonly Dictionary<IconCacheKey, DisplayList> _iconCache = new();
    private readonly Dictionary<AreaPaintKey, Paint> _areaPaintCache = new();

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public MetricsDashboard()
    {
        _paintDelegate = PaintWorkspace;
        _measureDelegate = MeasureWorkspace;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerLeaveDelegate = _ => HandlePointerLeave();
        _pointerDownDelegate = HandlePointerDown;
        _pointerUpDelegate = HandlePointerUp;
        _pointerCancelDelegate = _ => CancelBrush();
        _keyDownDelegate = HandleKeyDown;
        _focusDelegate = HandleFocus;
        _blurDelegate = HandleBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public Properties (backwards compatible + official Arc props) ----

    public string Title { get; set; } = "Metrics dashboard";
    public string DefaultSite { get; set; } = "web";
    public string DefaultRange { get; set; } = "30d";
    public string DefaultMetric { get; set; } = "visitors";
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<MetricsDashboard>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Inspection Properties ----

    public string ActiveSiteId => _siteId;
    public string ActiveNavId => _navId;
    public string ActivePage => FindSavedView(_navId) is not null ? "overview" : _navId;
    public string ActiveRange => _rangeKey;
    public MetricsDateSpan CurrentSpan => _currentSpan;
    public MetricsDateSpan PreviousSpan => _prevSpan;
    public string ActiveMetricKey => _metricKey;
    public bool ComparePrevious => _compare;
    public bool IsZoomed => _rangeKey == "custom" && _preZoomRange is not null;
    public bool ExcludeInternalTraffic => _excludeInternal;
    public bool WeeklyEmailReport => _weeklyEmail;
    public IReadOnlyList<MetricsFilter> Filters => _filters;
    public IReadOnlyList<MetricsSavedView> SavedViews => _savedViews;
    public MetricsDetailSelection? SelectedDetail => _detail;
    public int? HoveredPointIndex => _hoveredPointIndex;
    public string TableSortKey => _tableSortKey;
    public bool TableSortAscending => _tableSortAsc;
    public string TableSearch => _tableSearch;
    public string LastExportedCsv => _lastExportedCsv;
    public int SeriesPointCount => _curSeries.Length;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Public Commands (Zero Root Rebuilds)

    /// <summary>Switches the active Halden site (<c>"web"</c>, <c>"docs"</c>, <c>"status"</c>).</summary>
    public void SelectSite(string siteId)
    {
        EnsureInitialized();
        var site = FindSite(siteId);
        if (site is null) return;

        _siteId = site.Id;
        _detail = null;
        _detailCopied = false;
        _siteMenuOpen = false;
        _exported = false;
        _hoveredPointIndex = null;
        _hasBrushSelection = false;
        _brushing = false;

        // Drop filters whose ID doesn't exist on the newly selected site
        for (int i = _filters.Count - 1; i >= 0; i--)
        {
            var f = _filters[i];
            if (!CatalogContains(_siteId, f.Dim, f.Id))
            {
                _filters.RemoveAt(i);
            }
        }
        LeaveSavedViewIfActive();

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeAnalytics(animate);
        BumpAllLeaves();
        _announcement.Value = "Switched site to " + site.Name;
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Navigates to a main section (<c>"overview"</c>, <c>"pages"</c>, <c>"sources"</c>, <c>"locations"</c>, <c>"devices"</c>, <c>"goals"</c>) or a saved view ID.</summary>
    public void Navigate(string id)
    {
        EnsureInitialized();
        _detail = null;
        _detailCopied = false;
        _siteMenuOpen = false;
        _rangeMenuOpen = false;
        _filterPopOpen = false;
        _accountMenuOpen = false;
        _exported = false;
        _hoveredPointIndex = null;
        _hasBrushSelection = false;
        _brushing = false;
        _tableSearch = "";

        var sv = FindSavedView(id);
        if (sv is not null)
        {
            _siteId = sv.Site;
            _filters.Clear();
            _filters.AddRange(sv.Filters);
            _rangeKey = sv.Range;
            _customSpan = sv.Custom;
            _preZoomRange = null;
            _navId = sv.Id;
        }
        else
        {
            string normalized = id switch
            {
                "overview" or "pages" or "sources" or "locations" or "devices" or "goals" => id,
                _ => "overview",
            };
            _navId = normalized;
        }

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeAnalytics(animate);
        BumpAllLeaves();
        _announcement.Value = "Opened " + CurrentPageTitle();
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Selects a preset date range (<c>"7d"</c>, <c>"30d"</c>, <c>"90d"</c>, <c>"mtd"</c>, <c>"lastMonth"</c>) or custom span.</summary>
    public void SelectRange(string rangeKey, MetricsDateSpan? custom = null)
    {
        EnsureInitialized();
        _rangeKey = rangeKey;
        _customSpan = custom;
        if (rangeKey != "custom")
        {
            _preZoomRange = null;
        }
        _rangeMenuOpen = false;
        _exported = false;
        _hoveredPointIndex = null;
        _hasBrushSelection = false;
        _brushing = false;
        LeaveSavedViewIfActive();

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeAnalytics(animate);
        BumpSidebar();
        BumpHeader();
        BumpToolbar();
        if (_detail is not null) BumpDetail();
        _announcement.Value = "Range set to " + CurrentRangeLabel();
        TriggerRender(animate, layoutChanged: false);
    }

    /// <summary>Zooms into a day-offset slice <c>[fromOffset..toOffset]</c> within the current span.</summary>
    public void ZoomRange(int fromOffset, int toOffset)
    {
        EnsureInitialized();
        int lo = Math.Clamp(Math.Min(fromOffset, toOffset), 0, Math.Max(0, _curSeries.Length - 1));
        int hi = Math.Clamp(Math.Max(fromOffset, toOffset), 0, Math.Max(0, _curSeries.Length - 1));
        if (hi - lo < 2) return;

        if (_rangeKey != "custom")
        {
            _preZoomRange = _rangeKey;
        }
        int absStart = _currentSpan.Start + lo;
        int absEnd = _currentSpan.Start + hi;
        _rangeKey = "custom";
        _customSpan = new MetricsDateSpan(absStart, absEnd);
        _hoveredPointIndex = null;
        _hasBrushSelection = false;
        _brushing = false;
        _exported = false;
        LeaveSavedViewIfActive();

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeAnalytics(animate);
        BumpSidebar();
        BumpHeader();
        BumpToolbar();
        if (_detail is not null) BumpDetail();
        _announcement.Value = "Zoomed to " + FormatRange(_currentSpan);
        TriggerRender(animate, layoutChanged: false);
    }

    /// <summary>Resets a custom zoomed range back to the previous preset.</summary>
    public void ResetZoom()
    {
        EnsureInitialized();
        string restore = _preZoomRange ?? "30d";
        _preZoomRange = null;
        SelectRange(restore, null);
    }

    /// <summary>Selects the active KPI metric plotted on the chart (<c>"visitors"</c>, <c>"pageviews"</c>, <c>"signups"</c>, <c>"bounce"</c>, <c>"duration"</c>).</summary>
    public void SelectMetric(string metricKey)
    {
        EnsureInitialized();
        if (FindMetric(metricKey) is null) return;
        if (string.Equals(_metricKey, metricKey, StringComparison.Ordinal)) return;

        _metricKey = metricKey;
        _hoveredPointIndex = null;
        _hasBrushSelection = false;

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        UpdateChartTargets(animate);
        _announcement.Value = "Inspecting " + FindMetric(metricKey)!.Label;
        TriggerRender(animate, layoutChanged: false);
    }

    /// <summary>Enables or disables previous-period dashed comparison overlay on the chart.</summary>
    public void SetCompare(bool compare)
    {
        EnsureInitialized();
        if (_compare == compare) return;
        _compare = compare;

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        UpdateChartTargets(animate);
        BumpToolbar();
        _announcement.Value = compare ? "Comparing with previous period" : "Hidden previous period comparison";
        TriggerRender(animate, layoutChanged: false);
    }

    /// <summary>Toggles a dimension filter chip on or off.</summary>
    public void ToggleFilter(string dim, string id)
    {
        EnsureInitialized();
        int idx = -1;
        for (int i = 0; i < _filters.Count; i++)
        {
            if (string.Equals(_filters[i].Dim, dim, StringComparison.Ordinal)
                && string.Equals(_filters[i].Id, id, StringComparison.Ordinal))
            {
                idx = i;
                break;
            }
        }
        bool added;
        if (idx >= 0)
        {
            _filters.RemoveAt(idx);
            added = false;
        }
        else
        {
            _filters.Add(new MetricsFilter(dim, id));
            added = true;
        }

        _filterPopOpen = false;
        _filterSearch = "";
        _filterActiveIndex = 0;
        _exported = false;
        LeaveSavedViewIfActive();

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeAnalytics(animate);
        BumpSidebar();
        BumpHeader();
        BumpToolbar();
        if (_detail is not null) BumpDetail();
        string itemLabel = FindCatalogItem(_siteId, dim, id)?.Label ?? id;
        _announcement.Value = (added ? "Filtered by " : "Removed filter ") + DimLabel(dim) + " " + itemLabel;
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Clears all active filters.</summary>
    public void ClearFilters()
    {
        EnsureInitialized();
        if (_filters.Count == 0) return;
        _filters.Clear();
        _exported = false;
        LeaveSavedViewIfActive();

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeAnalytics(animate);
        BumpSidebar();
        BumpHeader();
        BumpToolbar();
        if (_detail is not null) BumpDetail();
        _announcement.Value = "Cleared all filters";
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Switches the active sub-tab within a breakdown group (<c>pages</c>, <c>sources</c>, <c>locations</c>, <c>devices</c>).</summary>
    public void SetGroupTab(string groupId, string dim)
    {
        EnsureInitialized();
        if (_groupTabs.TryGetValue(groupId, out string? cur) && string.Equals(cur, dim, StringComparison.Ordinal)) return;
        _groupTabs[groupId] = dim;
        _tableSearch = "";

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        SyncBarTargets(animate);
        BumpToolbar();
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Opens the floating detail drawer for a dimension row.</summary>
    public void OpenRowDetail(string dim, string id)
    {
        EnsureInitialized();
        _detail = new MetricsDetailSelection("row", dim, id);
        _detailCopied = false;
        BumpDetail();
        InvalidateSurfacePaint();
    }

    /// <summary>Opens the floating detail drawer for a conversion goal.</summary>
    public void OpenGoalDetail(string goalId)
    {
        EnsureInitialized();
        _detail = new MetricsDetailSelection("goal", null, goalId);
        _detailCopied = false;
        BumpDetail();
        InvalidateSurfacePaint();
    }

    /// <summary>Closes the floating detail drawer.</summary>
    public void CloseDetail()
    {
        if (_detail is null) return;
        _detail = null;
        _detailCopied = false;
        BumpDetail();
        InvalidateSurfacePaint();
    }

    /// <summary>Saves the current site, range, and filter combination as a new sidebar saved view.</summary>
    public MetricsSavedView SaveCurrentView()
    {
        EnsureInitialized();
        string label;
        if (_filters.Count > 0)
        {
            var sb = new StringBuilder();
            int take = Math.Min(2, _filters.Count);
            for (int i = 0; i < take; i++)
            {
                if (i > 0) sb.Append(", ");
                var f = _filters[i];
                sb.Append(FindCatalogItem(_siteId, f.Dim, f.Id)?.Label ?? f.Id);
            }
            if (_filters.Count > 2)
            {
                sb.Append(" and ");
                sb.Append((_filters.Count - 2).ToString(CultureInfo.InvariantCulture));
                sb.Append(" more");
            }
            label = sb.ToString();
        }
        else if (_rangeKey == "custom" && _customSpan is not null)
        {
            label = FormatRange(_customSpan);
        }
        else
        {
            label = CurrentRangeLabel();
        }

        string id = "view-saved-" + (++_savedViewSeq).ToString(CultureInfo.InvariantCulture);
        var created = new MetricsSavedView(id, label, _siteId, _rangeKey, _customSpan, _filters.ToArray());
        if (_savedViews.Count >= 8)
        {
            _savedViews.RemoveAt(0);
        }
        _savedViews.Add(created);
        _navId = id;
        BumpSidebar();
        BumpHeader();
        _announcement.Value = "Saved view " + label;
        return created;
    }

    /// <summary>Generates a CSV export for the active view and toggles the header Export confirmation state.</summary>
    public string ExportCsv()
    {
        EnsureInitialized();
        var sb = new StringBuilder();
        string page = ActivePage;
        if (page == "overview")
        {
            sb.AppendLine("date,visitors,pageviews,signups,bounce,duration");
            for (int i = 0; i < _curSeries.Length; i++)
            {
                var p = _curSeries[i];
                var d = DateAtIndex(_currentSpan.Start + i);
                sb.Append(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
                  .Append(((long)Math.Round(p.Visitors)).ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(((long)Math.Round(p.Pageviews)).ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(((long)Math.Round(p.Signups)).ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(p.Bounce.ToString("0.0", CultureInfo.InvariantCulture)).Append(',')
                  .Append(((long)Math.Round(p.Duration)).ToString(CultureInfo.InvariantCulture)).AppendLine();
            }
        }
        else if (page == "goals")
        {
            sb.AppendLine("goal,uniques,total");
            for (int i = 0; i < AllGoals.Count; i++)
            {
                var g = AllGoals[i];
                double u = GoalValue(g, usePrevious: false);
                sb.Append(CsvEscape(g.Label)).Append(',')
                  .Append(((long)Math.Round(u)).ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(((long)Math.Round(u * g.PerVisitor)).ToString(CultureInfo.InvariantCulture)).AppendLine();
            }
        }
        else
        {
            string dim = _groupTabs.GetValueOrDefault(page, "page");
            sb.Append(DimLabel(dim).ToLowerInvariant()).AppendLine(",visitors,pageviews,bounce_rate,visit_duration_s,signups");
            var rows = GetRows(dim);
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                sb.Append(CsvEscape(r.Label)).Append(',')
                  .Append(((long)Math.Round(r.Visitors)).ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(((long)Math.Round(r.Pageviews)).ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(r.Bounce.ToString("0.0", CultureInfo.InvariantCulture)).Append(',')
                  .Append(((long)Math.Round(r.Duration)).ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(((long)Math.Round(r.Signups)).ToString(CultureInfo.InvariantCulture)).AppendLine();
            }
        }

        _lastExportedCsv = sb.ToString();
        _exported = true;
        BumpHeader();
        _announcement.Value = "CSV exported";
        return _lastExportedCsv;
    }

    /// <summary>Updates sort column &amp; direction for drilldown tables.</summary>
    public void SetSort(string sortKey)
    {
        EnsureInitialized();
        if (string.Equals(_tableSortKey, sortKey, StringComparison.Ordinal))
        {
            _tableSortAsc = !_tableSortAsc;
        }
        else
        {
            _tableSortKey = sortKey;
            _tableSortAsc = string.Equals(sortKey, "label", StringComparison.Ordinal);
        }
        InvalidateSurfacePaint();
    }

    /// <summary>Updates the search filter string for drilldown tables.</summary>
    public void SetTableSearch(string query)
    {
        EnsureInitialized();
        if (string.Equals(_tableSearch, query, StringComparison.Ordinal)) return;
        _tableSearch = query;
        BumpToolbar();
        InvalidateSurfaceLayout();
    }

    /// <summary>Toggles internal traffic exclusion (scales traffic by 0.968 like official Arc).</summary>
    public void SetExcludeInternal(bool exclude)
    {
        EnsureInitialized();
        if (_excludeInternal == exclude) return;
        _excludeInternal = exclude;
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeAnalytics(animate);
        BumpSidebar();
        if (_detail is not null) BumpDetail();
        _announcement.Value = exclude ? "Excluding internal traffic" : "Including internal traffic";
        TriggerRender(animate, layoutChanged: false);
    }

    /// <summary>Toggles weekly email report setting in the account menu.</summary>
    public void SetWeeklyEmail(bool enabled)
    {
        EnsureInitialized();
        if (_weeklyEmail == enabled) return;
        _weeklyEmail = enabled;
        BumpSidebar();
        _announcement.Value = enabled ? "Weekly email report enabled" : "Weekly email report disabled";
    }

    /// <summary>Returns the computed summary for the given metric key (<c>"visitors"</c>, <c>"pageviews"</c>, <c>"signups"</c>, <c>"bounce"</c>, <c>"duration"</c>).</summary>
    public MetricsSummary GetSummary(string metricKey)
    {
        EnsureInitialized();
        return _totals.TryGetValue(metricKey, out var s) ? s : new MetricsSummary(0, 0, 0);
    }

    /// <summary>Returns the computed ranked breakdown rows for a dimension under the current site, range, and filters.</summary>
    public IReadOnlyList<MetricsComputedRow> GetBreakdownRows(string dim)
    {
        EnsureInitialized();
        return GetRows(dim);
    }

    // ---- Internal Test Hit-Rect Inspection Helpers ----

    internal bool TryGetKpiTabRect(string metricKey, out Rect rect)
    {
        for (int i = 0; i < _kpiHits.Count; i++)
        {
            if (string.Equals(_kpiHits[i].MetricKey, metricKey, StringComparison.Ordinal))
            {
                rect = _kpiHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetPlotRect(out Rect rect)
    {
        rect = _plotRect;
        return _hasPlotRect;
    }

    internal bool TryGetCompareToggleRect(out Rect rect)
    {
        rect = _compareToggleRect;
        return _hasCompareToggleRect;
    }

    internal bool TryGetResetZoomRect(out Rect rect)
    {
        rect = _resetZoomRect;
        return _hasResetZoomRect;
    }

    internal bool TryGetCardTabRect(string groupId, string dim, out Rect rect)
    {
        for (int i = 0; i < _cardTabHits.Count; i++)
        {
            if (string.Equals(_cardTabHits[i].GroupId, groupId, StringComparison.Ordinal)
                && string.Equals(_cardTabHits[i].Dim, dim, StringComparison.Ordinal))
            {
                rect = _cardTabHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetBreakdownRowRect(string detailKey, out Rect rect)
    {
        for (int i = 0; i < _rowHits.Count; i++)
        {
            if (string.Equals(_rowHits[i].DetailKey, detailKey, StringComparison.Ordinal))
            {
                rect = _rowHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetViewAllRect(string groupId, out Rect rect)
    {
        for (int i = 0; i < _viewAllHits.Count; i++)
        {
            if (string.Equals(_viewAllHits[i].GroupId, groupId, StringComparison.Ordinal))
            {
                rect = _viewAllHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetSortHeaderRect(string sortKey, out Rect rect)
    {
        for (int i = 0; i < _sortColHits.Count; i++)
        {
            if (string.Equals(_sortColHits[i].SortKey, sortKey, StringComparison.Ordinal))
            {
                rect = _sortColHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    // ----------------------------------------------------------------- Lifecycle & Root Build

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _themeChangedDelegate;
        }
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _themeChangedDelegate;
        }
    }

    protected override Node Build()
    {
        BuildCount++;
        EnsureInitialized();

        // Single retained 60fps DrawingSurface for Hero Chart + Breakdown Cards + Drilldown Tables
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = false,
            Class = "block w-full select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = "Analytics workspace",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnPointerDown = _pointerDownDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        surface.Attributes["data-slot"] = "arc-metrics-canvas";

        var mainScroll = new Div
        {
            Class = "flex-1 min-w-0 min-h-0 overflow-y-auto bg-background",
            Children = [surface],
        };

        var bodyWrap = new Div
        {
            Class = "relative flex flex-1 min-w-0 min-h-0 flex-row",
            Children =
            [
                mainScroll,
                new DetailDrawerLeaf { Owner = this, Version = _detailVersion },
            ],
        };

        var mainCol = new Div
        {
            Class = "relative flex flex-1 min-w-0 min-h-0 flex-col bg-background",
            Children =
            [
                new HeaderLeaf { Owner = this, Version = _headerVersion },
                new FilterToolbarLeaf { Owner = this, Version = _toolbarVersion },
                bodyWrap,
            ],
        };

        var announcer = new Div
        {
            Class = "sr-only",
            Children = [UIText.Bind(() => _announcement.Value)],
        };
        announcer.Attributes["data-slot"] = "arc-block-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var root = new Div
        {
            Children =
            [
                new SidebarLeaf { Owner = this, Version = _sidebarVersion },
                mainCol,
                announcer,
            ],
        };

        return BlockParts.Style(
            root,
            "arc-screen-metrics-dashboard",
            "relative flex w-full h-[760px] flex-row overflow-hidden rounded-[16px] border border-border bg-background text-foreground shadow-resting",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Initialization & Official Analytics Math

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        _siteId = FindSite(DefaultSite)?.Id ?? "web";
        _rangeKey = DefaultRange is "7d" or "30d" or "90d" or "mtd" or "lastMonth" ? DefaultRange : "30d";
        _metricKey = FindMetric(DefaultMetric)?.Key ?? "visitors";
        _savedViews.Clear();
        _savedViews.AddRange(DefaultSavedViews);

        RecomputeAnalytics(animate: false);
    }

    private void RecomputeAnalytics(bool animate)
    {
        _profile = ComputeFilterProfile(_siteId, _filters, _excludeInternal);
        _fullSeries = ComputeFilteredSeries(_siteId, _profile);
        _currentSpan = ComputeDateSpan(_rangeKey, _customSpan);
        int spanLen = _currentSpan.End - _currentSpan.Start + 1;
        _prevSpan = new MetricsDateSpan(_currentSpan.Start - spanLen, _currentSpan.Start - 1);

        _curSeries = SliceSeries(_fullSeries, _currentSpan);
        _prevSeries = SliceSeries(_fullSeries, _prevSpan);

        for (int i = 0; i < AllMetrics.Count; i++)
        {
            var m = AllMetrics[i];
            double cur = AggregateMetric(_curSeries, m.Key);
            double prev = AggregateMetric(_prevSeries, m.Key);
            double delta = m.Unit == "percent" ? cur - prev : PercentDelta(cur, prev);
            _totals[m.Key] = new MetricsSummary(cur, prev, delta);

            _kpiTarget[i] = cur;
            if (!animate)
            {
                _kpiCur[i] = cur;
                _kpiVel[i] = 0.0;
            }
        }

        double vis = _totals["visitors"].Value;
        double prevVis = _totals["visitors"].Previous;
        double visSafe = vis > 0.0 ? vis : 1.0;
        _baseMetrics = new BaseMetrics(
            vis,
            prevVis,
            _totals["pageviews"].Value / visSafe,
            _totals["bounce"].Value,
            _totals["duration"].Value,
            _totals["signups"].Value / visSafe);

        _rowsCache.Clear();
        UpdateChartTargets(animate);
        SyncBarTargets(animate);
    }

    private void UpdateChartTargets(bool animate)
    {
        var metric = FindMetric(_metricKey) ?? AllMetrics[0];
        int n = _curSeries.Length;
        _curChartValues = new double[n];
        _prevChartValues = new double[n];

        double minVal = double.PositiveInfinity;
        double maxVal = double.NegativeInfinity;

        for (int i = 0; i < n; i++)
        {
            double cv = ExtractMetric(_curSeries[i], metric.Key);
            double pv = i < _prevSeries.Length ? ExtractMetric(_prevSeries[i], metric.Key) : 0.0;
            _curChartValues[i] = cv;
            _prevChartValues[i] = pv;
            if (cv < minVal) minVal = cv;
            if (cv > maxVal) maxVal = cv;
            if (_compare)
            {
                if (pv < minVal) minVal = pv;
                if (pv > maxVal) maxVal = pv;
            }
        }

        if (n == 0 || !double.IsFinite(minVal))
        {
            minVal = 0;
            maxVal = 100;
        }

        _scale = ComputeNiceScale(minVal, maxVal, metric.Unit);
        double span = _scale.Max - _scale.Min;
        if (span <= 1e-9) span = 1.0;

        for (int g = 0; g < MorphGridPoints; g++)
        {
            double frac = g / (double)(MorphGridPoints - 1);
            double curVal = SampleLinear(_curChartValues, frac);
            double prevVal = SampleLinear(_prevChartValues, frac);
            double curNorm = Math.Clamp((curVal - _scale.Min) / span, 0.0, 1.05);
            double prevNorm = Math.Clamp((prevVal - _scale.Min) / span, 0.0, 1.05);

            _curGridTarget[g] = curNorm;
            _prevGridTarget[g] = prevNorm;
            if (!animate)
            {
                _curGridVal[g] = curNorm;
                _curGridVel[g] = 0.0;
                _prevGridVal[g] = prevNorm;
                _prevGridVel[g] = 0.0;
            }
        }

        _compareAlphaTarget = _compare ? 1.0 : 0.0;
        if (!animate)
        {
            _compareAlpha = _compareAlphaTarget;
            _compareAlphaVel = 0.0;
        }
    }

    private void SyncBarTargets(bool animate)
    {
        for (int g = 0; g < s_groups.Length; g++)
        {
            string dim = _groupTabs.GetValueOrDefault(s_groups[g].Id, s_groups[g].Tabs[0].Dim);
            var rows = GetRows(dim);
            double maxV = 1.0;
            int topCount = Math.Min(7, rows.Count);
            for (int i = 0; i < topCount; i++)
            {
                if (rows[i].Visitors > maxV) maxV = rows[i].Visitors;
            }
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                string key = dim + ":" + r.Id;
                double target = Math.Clamp(r.Visitors / maxV, 0.0, 1.0);
                if (!animate || !_barSprings.TryGetValue(key, out var st))
                {
                    _barSprings[key] = new BarSpring(target, 0.0, target);
                }
                else
                {
                    _barSprings[key] = new BarSpring(st.Current, st.Velocity, target);
                }
            }
        }

        double visSafe = Math.Max(1.0, _totals["visitors"].Value);
        for (int i = 0; i < AllGoals.Count; i++)
        {
            var goal = AllGoals[i];
            double pct = GoalValue(goal, false) / visSafe * 100.0;
            double target = Math.Clamp(pct / 6.0, 0.0, 1.0);
            string key = "goal:" + goal.Id;
            if (!animate || !_barSprings.TryGetValue(key, out var st))
            {
                _barSprings[key] = new BarSpring(target, 0.0, target);
            }
            else
            {
                _barSprings[key] = new BarSpring(st.Current, st.Velocity, target);
            }
        }
    }

    private List<MetricsComputedRow> GetRows(string dim)
    {
        if (_rowsCache.TryGetValue(dim, out var cached)) return cached;
        var computed = ComputeDimensionRows(_siteId, dim, _filters, _baseMetrics, _profile.Key);
        _rowsCache[dim] = computed;
        return computed;
    }

    private static MetricsDayPoint[] GetBaseSiteSeries(string siteId)
    {
        if (s_baseSeriesCache.TryGetValue(siteId, out var cached)) return cached;
        var site = FindSite(siteId) ?? DefaultSites[0];
        double seed = 10.0 * HashUnit(siteId);
        var arr = new MetricsDayPoint[HistoryDays];

        for (int i = 0; i < HistoryDays; i++)
        {
            var dt = DateAtIndex(i);
            bool weekend = dt.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            double wkFactor = weekend ? site.WeekendFactor : 1.0;

            double spikeMult = 1.0;
            for (int s = 0; s < s_spikes.Length; s++)
            {
                var sp = s_spikes[s];
                bool applies = false;
                for (int k = 0; k < sp.Sites.Length; k++)
                {
                    if (string.Equals(sp.Sites[k], siteId, StringComparison.Ordinal)) { applies = true; break; }
                }
                if (!applies) continue;
                int dtDays = i - sp.DayIndex;
                if (dtDays >= 0)
                {
                    spikeMult += sp.Lift * Math.Pow(sp.Decay, dtDays);
                }
            }

            double visitors = (site.BaseVisitors + i * site.GrowthPerDay) * wkFactor * spikeMult * (1.0 + 0.09 * Harmonic(i, seed));
            double convPct = site.ConversionRate * (1.0 + 0.10 * Harmonic(i, seed + 4.0)) * (spikeMult > 1.4 ? 0.82 : 1.0);
            double pageviews = visitors * site.PagesPerVisit * (1.0 + 0.05 * Harmonic(i, seed + 2.0));
            double signups = visitors * convPct / 100.0;
            double bounce = site.BounceRate * (1.0 + 0.05 * Harmonic(i, seed + 7.0)) * (spikeMult > 1.4 ? 1.12 : 1.0);
            double duration = site.VisitDurationSeconds * (1.0 + 0.07 * Harmonic(i, seed + 9.0));
            arr[i] = new MetricsDayPoint(visitors, pageviews, signups, bounce, duration);
        }

        s_baseSeriesCache[siteId] = arr;
        return arr;
    }

    private static FilterProfile ComputeFilterProfile(string siteId, List<MetricsFilter> filters, bool excludeInternal)
    {
        double factor = excludeInternal ? 0.968 : 1.0;
        double conv = 1.0;
        double bounce = 1.0;
        double duration = 1.0;
        double ppv = 1.0;

        var seenDims = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < filters.Count; i++)
        {
            seenDims.Add(filters[i].Dim);
        }

        foreach (string dim in seenDims)
        {
            var catalog = GetCatalog(siteId, dim);
            double sumShare = 0.0;
            int matchCount = 0;
            double convNum = 0.0, bounceNum = 0.0, durNum = 0.0;

            for (int c = 0; c < catalog.Length; c++)
            {
                var item = catalog[c];
                bool matched = false;
                for (int f = 0; f < filters.Count; f++)
                {
                    if (string.Equals(filters[f].Dim, dim, StringComparison.Ordinal)
                        && string.Equals(filters[f].Id, item.Id, StringComparison.Ordinal))
                    {
                        matched = true;
                        break;
                    }
                }
                if (!matched) continue;
                matchCount++;
                sumShare += item.Share;
                convNum += item.Conv * item.Share;
                bounceNum += item.Bounce * item.Share;
                durNum += item.Duration * item.Share;
            }

            if (sumShare <= 0.0) continue;
            factor *= Math.Min(1.0, dim == "page" ? sumShare * (matchCount > 1 ? 0.85 : 1.0) : sumShare);
            conv *= convNum / sumShare;
            bounce *= bounceNum / sumShare;
            duration *= durNum / sumShare;
            if (dim == "page") ppv *= 0.55;
        }

        bounce = Math.Min(bounce, 1.9);

        string key = "";
        if (filters.Count > 0)
        {
            var parts = new string[filters.Count];
            for (int i = 0; i < filters.Count; i++) parts[i] = filters[i].Dim + ":" + filters[i].Id;
            Array.Sort(parts, StringComparer.Ordinal);
            key = string.Join("|", parts);
        }

        double seed = (Fnv1a(siteId + key) % 1000u) / 100.0;
        return new FilterProfile(factor, conv, bounce, duration, ppv, seed, key);
    }

    private static MetricsDayPoint[] ComputeFilteredSeries(string siteId, FilterProfile profile)
    {
        var raw = GetBaseSiteSeries(siteId);
        bool hasShift = profile.Key.Length > 0;
        var outArr = new MetricsDayPoint[raw.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            var p = raw[i];
            double mult = hasShift ? 1.0 + 0.14 * Harmonic(i, profile.Seed) : 1.0;
            double v = p.Visitors * profile.Factor * mult;
            double pv = v * (p.Pageviews / Math.Max(1e-6, p.Visitors)) * profile.Ppv;
            double su = p.Signups * profile.Factor * mult * profile.Conv;
            double bo = Math.Min(92.0, p.Bounce * profile.Bounce);
            double du = p.Duration * profile.Duration;
            outArr[i] = new MetricsDayPoint(v, pv, su, bo, du);
        }
        return outArr;
    }

    private static List<MetricsComputedRow> ComputeDimensionRows(
        string siteId,
        string dim,
        IReadOnlyList<MetricsFilter> filters,
        BaseMetrics baseMetrics,
        string profileKey)
    {
        var catalog = GetCatalog(siteId, dim);
        var dimFilters = new List<string>();
        var countryFilters = new List<string>();
        for (int i = 0; i < filters.Count; i++)
        {
            if (string.Equals(filters[i].Dim, dim, StringComparison.Ordinal)) dimFilters.Add(filters[i].Id);
            if (string.Equals(filters[i].Dim, "country", StringComparison.Ordinal)) countryFilters.Add(filters[i].Id);
        }

        var items = new List<MetricsDimensionItem>(catalog.Length);
        for (int i = 0; i < catalog.Length; i++)
        {
            var item = catalog[i];
            if (dimFilters.Count > 0 && !dimFilters.Contains(item.Id)) continue;
            if (dim == "city" && countryFilters.Count > 0 && (item.Code is null || !countryFilters.Contains(item.Code))) continue;
            items.Add(item);
        }

        var weighted = new double[items.Count];
        double weightSum = 0.0;
        double rawShareSum = 0.0;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            double jitter = profileKey.Length > 0 ? 0.62 + 0.76 * HashUnit(profileKey + dim + item.Id) : 1.0;
            weighted[i] = item.Share * jitter;
            weightSum += weighted[i];
            rawShareSum += item.Share;
        }
        if (weightSum <= 0.0) weightSum = 1.0;

        double normMult = 1.0;
        if (dimFilters.Count > 0)
        {
            normMult = 1.0 / Math.Max(rawShareSum, 1e-4);
        }
        else if (dim == "city" && countryFilters.Count > 0)
        {
            double cSum = 0.0;
            for (int i = 0; i < s_countries.Length; i++)
            {
                if (countryFilters.Contains(s_countries[i].Id)) cSum += s_countries[i].Share;
            }
            normMult = 1.0 / Math.Max(1e-4, cSum);
        }

        var result = new List<MetricsComputedRow>(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            double share = dimFilters.Count > 0
                ? item.Share * normMult
                : (weighted[i] / weightSum) * rawShareSum * normMult;
            share = Math.Min(1.0, share);

            double vis = baseMetrics.Visitors * share;
            double prevJitter = 0.88 + 0.20 * HashUnit(item.Id + dim + "prev");
            double prev = baseMetrics.PreviousVisitors * share * prevJitter;
            double pv = vis * (dim == "page" ? 1.34 : baseMetrics.Ppv);
            double su = vis * baseMetrics.Conv * item.Conv;
            double bo = Math.Min(92.0, baseMetrics.Bounce * item.Bounce * (0.88 + 0.24 * HashUnit(item.Id + dim + "bounce")));
            double du = baseMetrics.Duration * item.Duration * (0.84 + 0.32 * HashUnit(item.Id + dim + "time"));

            result.Add(new MetricsComputedRow(dim, item.Id, item.Label, item.Logo, item.Code, share, vis, prev, pv, su, bo, du));
        }

        result.Sort(static (a, b) => b.Visitors.CompareTo(a.Visitors));
        return result;
    }

    private static MetricsDateSpan ComputeDateSpan(string rangeKey, MetricsDateSpan? custom) => rangeKey switch
    {
        "7d" => new MetricsDateSpan(193, 199),
        "30d" => new MetricsDateSpan(170, 199),
        "90d" => new MetricsDateSpan(110, 199),
        "mtd" => new MetricsDateSpan(IndexOfDate(2026, 11, 1), 199),
        "lastMonth" => new MetricsDateSpan(IndexOfDate(2026, 10, 1), IndexOfDate(2026, 10, 31)),
        "custom" => custom ?? new MetricsDateSpan(170, 199),
        _ => new MetricsDateSpan(170, 199),
    };

    private static MetricsDayPoint[] SliceSeries(MetricsDayPoint[] full, MetricsDateSpan span)
    {
        int start = Math.Clamp(span.Start, 0, full.Length);
        int end = Math.Clamp(span.End, start - 1, full.Length - 1);
        int len = Math.Max(0, end - start + 1);
        var slice = new MetricsDayPoint[len];
        if (len > 0) Array.Copy(full, start, slice, 0, len);
        return slice;
    }

    private static double AggregateMetric(MetricsDayPoint[] slice, string key)
    {
        if (slice.Length == 0) return 0.0;
        if (key is "visitors" or "pageviews" or "signups")
        {
            double sum = 0.0;
            for (int i = 0; i < slice.Length; i++) sum += ExtractMetric(slice[i], key);
            return sum;
        }
        double visSum = 0.0;
        double weighted = 0.0;
        for (int i = 0; i < slice.Length; i++)
        {
            double v = slice[i].Visitors;
            visSum += v;
            weighted += ExtractMetric(slice[i], key) * v;
        }
        return visSum > 0.0 ? weighted / visSum : 0.0;
    }

    private static double ExtractMetric(in MetricsDayPoint p, string key) => key switch
    {
        "pageviews" => p.Pageviews,
        "signups" => p.Signups,
        "bounce" => p.Bounce,
        "duration" => p.Duration,
        _ => p.Visitors,
    };

    private double GoalValue(MetricsGoalSpec goal, bool usePrevious)
    {
        var src = goal.BaseMetric == "signups" ? _totals["signups"] : _totals["visitors"];
        return (usePrevious ? src.Previous : src.Value) * goal.Rate;
    }

    private static ChartScale ComputeNiceScale(double minVal, double maxVal, string unit)
    {
        double floor = unit == "count" ? 0.0 : Math.Max(0.0, minVal - (maxVal - minVal) * 0.8);
        double rawStep = (maxVal - floor) / 3.0;
        if (rawStep <= 1e-6) rawStep = 1.0;
        double mag = Math.Pow(10.0, Math.Floor(Math.Log10(rawStep)));
        double step = rawStep;
        for (int i = 0; i < s_niceMultipliers.Length; i++)
        {
            double cand = s_niceMultipliers[i] * mag;
            if (cand >= rawStep - 1e-9) { step = cand; break; }
        }
        double niceMin = Math.Floor(floor / step) * step;
        double[] ticks = [niceMin, niceMin + step, niceMin + 2.0 * step, niceMin + 3.0 * step];
        return new ChartScale(niceMin, niceMin + 3.0 * step, ticks);
    }

    private static double SampleLinear(double[] values, double frac)
    {
        if (values.Length == 0) return 0.0;
        if (values.Length == 1) return values[0];
        double idx = Math.Clamp(frac, 0.0, 1.0) * (values.Length - 1);
        int i0 = (int)Math.Floor(idx);
        int i1 = Math.Min(values.Length - 1, i0 + 1);
        double t = idx - i0;
        return values[i0] + (values[i1] - values[i0]) * t;
    }

    // ----------------------------------------------------------------- 60Hz Zero-Idle-Timer Animation Loop

    private void TriggerRender(bool animate, bool layoutChanged)
    {
        if (layoutChanged) InvalidateSurfaceLayout();
        else InvalidateSurfacePaint();
        if (animate) EnsureLoop();
    }

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || Root?.Clock is not { } clock) return;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
    }

    private void StopLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _frameSchedule = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasLastTickTime = false;
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.05) dt = 0.016;

        FrameTickCount++;
        bool anyMoving = false;
        var smooth = ArcMotionPresets.Smooth;
        var snappy = ArcMotionPresets.Snappy;

        for (int i = 0; i < 5; i++)
        {
            double posEps = Math.Max(0.05, Math.Abs(_kpiTarget[i]) * 0.0004);
            anyMoving |= StepSpring(ref _kpiCur[i], ref _kpiVel[i], _kpiTarget[i], dt, smooth, posEps, posEps * 4.0);
        }

        for (int g = 0; g < MorphGridPoints; g++)
        {
            anyMoving |= StepSpring(ref _curGridVal[g], ref _curGridVel[g], _curGridTarget[g], dt, smooth, 0.0008, 0.004);
            anyMoving |= StepSpring(ref _prevGridVal[g], ref _prevGridVel[g], _prevGridTarget[g], dt, smooth, 0.0008, 0.004);
        }

        anyMoving |= StepSpring(ref _compareAlpha, ref _compareAlphaVel, _compareAlphaTarget, dt, snappy, 0.003, 0.01);

        if (_barSprings.Count > 0)
        {
            var keys = new List<string>(_barSprings.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                var b = _barSprings[k];
                double cur = b.Current;
                double vel = b.Velocity;
                if (StepSpring(ref cur, ref vel, b.Target, dt, smooth, 0.001, 0.005))
                {
                    anyMoving = true;
                }
                _barSprings[k] = new BarSpring(cur, vel, b.Target);
            }
        }

        InvalidateSurfacePaint();

        if (anyMoving)
        {
            _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private static bool StepSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec, double posEps, double velEps)
    {
        double disp = value - target;
        if (Math.Abs(disp) <= posEps && Math.Abs(velocity) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDisp, nextVel) = SpringSolver.Evaluate(spec, disp, velocity, dt);
        if (Math.Abs(nextDisp) <= posEps && Math.Abs(nextVel) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        value = target + nextDisp;
        velocity = nextVel;
        return true;
    }

    // ----------------------------------------------------------------- Retained Surface Measure & Paint

    private Size MeasureWorkspace(DrawingSurfaceMeasureContext ctx)
    {
        EnsureInitialized();
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 920f;
        float h = EstimateContentHeight(w);
        _lastMeasuredHeight = h;
        return new Size(w, MathF.Max(600f, h));
    }

    private float EstimateContentHeight(float width)
    {
        bool compact = width < 600f;
        float padTop = compact ? 12f : 16f;
        float padBottom = compact ? 24f : 28f;
        float gap = compact ? 12f : 14f;
        float y = padTop;
        string page = ActivePage;

        if (page == "overview")
        {
            // Hero chart card (KPI strip + chart head + plot + x-axis)
            float kpiH = compact ? 78f : 86f;
            float plotH = compact ? 176f : 216f;
            y += kpiH + 12f + 34f + 6f + plotH + 22f + 10f;
            y += gap;

            // Breakdown cards grid (Pages, Sources, Locations, Devices + Goals spanning 2 cols on 2/3-col)
            float stdCardH = 326f;
            float goalsCardH = 334f;
            if (width >= 900f)
            {
                // 3-col grid: Row 1 (Pages, Sources, Locations), Row 2 (Devices + Goals[span 2])
                y += stdCardH + gap + MathF.Max(stdCardH, goalsCardH);
            }
            else if (width >= 600f)
            {
                // 2-col grid: Row 1 (Pages, Sources), Row 2 (Locations, Devices), Row 3 (Goals[span 2])
                y += stdCardH + gap + stdCardH + gap + goalsCardH;
            }
            else
            {
                // 1-col grid: 4 cards + goals card
                y += 4f * (stdCardH + gap) + goalsCardH;
            }
        }
        else if (page == "goals")
        {
            y += 38f + 40f + AllGoals.Count * 46f + 24f;
        }
        else
        {
            string dim = _groupTabs.GetValueOrDefault(page, "page");
            int count = GetFilteredSortedTableRows(dim).Count;
            y += 42f + 40f + Math.Max(1, count) * 40f + 44f;
        }

        return MathF.Ceiling(y + padBottom);
    }

    private void PaintWorkspace(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        EnsureInitialized();

        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        if (w <= 20f) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        EnsureTextEngine(engine);

        _hasPlotRect = false;
        _hasCompareToggleRect = false;
        _hasResetZoomRect = false;
        _kpiHits.Clear();
        _cardTabHits.Clear();
        _rowHits.Clear();
        _viewAllHits.Clear();
        _sortColHits.Clear();

        bool compact = w < 600f;
        float padX = compact ? 12f : 22f;
        float padTop = compact ? 12f : 16f;
        float contentW = MathF.Max(160f, w - padX * 2f);
        float leftX = bounds.Left + padX;
        float y = bounds.Top + padTop;

        string page = ActivePage;
        if (page == "overview")
        {
            y = PaintOverview(dc, engine, tokens, isDark, leftX, y, contentW, compact);
        }
        else if (page == "goals")
        {
            y = PaintGoalsTable(dc, engine, tokens, isDark, leftX, y, contentW, compact);
        }
        else
        {
            var group = FindGroup(page) ?? s_groups[0];
            y = PaintDimensionTable(dc, engine, tokens, isDark, group, leftX, y, contentW, compact);
        }

        float actualH = (y - bounds.Top) + (compact ? 24f : 32f);
        if (_lastMeasuredHeight > 0 && MathF.Abs(actualH - _lastMeasuredHeight) > 40f)
        {
            _lastMeasuredHeight = actualH;
        }
    }

    // ----------------------------------------------------------------- Overview: Hero Chart Card + Breakdown Grid

    private float PaintOverview(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        float x, float y, float w, bool compact)
    {
        float gap = compact ? 12f : 14f;

        // 1. Hero Chart Card
        y = PaintHeroChartCard(dc, engine, tokens, isDark, x, y, w, compact);
        y += gap;

        // 2. Breakdown Cards Grid
        int cols = w >= 900f ? 3 : w >= 600f ? 2 : 1;
        float colW = (w - gap * (cols - 1)) / cols;
        float cardH = 326f;

        if (cols == 3)
        {
            // Row 1: Pages, Sources, Locations
            PaintBreakdownCard(dc, engine, tokens, isDark, s_groups[0], x, y, colW, cardH);
            PaintBreakdownCard(dc, engine, tokens, isDark, s_groups[1], x + colW + gap, y, colW, cardH);
            PaintBreakdownCard(dc, engine, tokens, isDark, s_groups[2], x + (colW + gap) * 2f, y, colW, cardH);
            y += cardH + gap;

            // Row 2: Devices (1 col) + Goals (2 cols)
            float row2H = 338f;
            PaintBreakdownCard(dc, engine, tokens, isDark, s_groups[3], x, y, colW, row2H);
            PaintGoalsCard(dc, engine, tokens, isDark, x + colW + gap, y, colW * 2f + gap, row2H, compact: false);
            y += row2H;
        }
        else if (cols == 2)
        {
            PaintBreakdownCard(dc, engine, tokens, isDark, s_groups[0], x, y, colW, cardH);
            PaintBreakdownCard(dc, engine, tokens, isDark, s_groups[1], x + colW + gap, y, colW, cardH);
            y += cardH + gap;

            PaintBreakdownCard(dc, engine, tokens, isDark, s_groups[2], x, y, colW, cardH);
            PaintBreakdownCard(dc, engine, tokens, isDark, s_groups[3], x + colW + gap, y, colW, cardH);
            y += cardH + gap;

            float goalsH = 338f;
            PaintGoalsCard(dc, engine, tokens, isDark, x, y, w, goalsH, compact: false);
            y += goalsH;
        }
        else
        {
            for (int g = 0; g < s_groups.Length; g++)
            {
                PaintBreakdownCard(dc, engine, tokens, isDark, s_groups[g], x, y, w, cardH);
                y += cardH + gap;
            }
            float goalsH = 338f;
            PaintGoalsCard(dc, engine, tokens, isDark, x, y, w, goalsH, compact: true);
            y += goalsH;
        }

        return y;
    }

    private float PaintHeroChartCard(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        float x, float y, float w, bool compact)
    {
        float kpiH = compact ? 78f : 86f;
        float bodyPadX = compact ? 12f : 18f;
        float headH = 34f;
        float plotH = compact ? 176f : 216f;
        float xAxisH = 22f;
        float cardH = kpiH + 12f + headH + 6f + plotH + xAxisH + 10f;

        var cardRect = new Rect(x, y, w, cardH);
        var cardRR = new RoundRect(cardRect, 12f);
        dc.FillRoundRect(cardRR, tokens.Surface);
        dc.StrokeRoundRect(cardRR, tokens.Border, s_borderStroke);

        // ---- KPI Strip (5 selectable metric tabs) ----
        Color hoverTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.06 : 0.045);
        Color activeTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.09 : 0.07);
        var fgPaint = new Paint(tokens.Foreground);
        var secPaint = new Paint(tokens.TextSecondary);
        var mutedPaint = new Paint(tokens.TextMuted);

        int tabCount = AllMetrics.Count;
        float tabW = w / tabCount;

        dc.Save();
        dc.ClipRoundRect(cardRR, antiAlias: true);

        for (int i = 0; i < tabCount; i++)
        {
            var m = AllMetrics[i];
            float tx = x + i * tabW;
            var tabRect = new Rect(tx, y, tabW, kpiH);
            _kpiHits.Add(new KpiHit(m.Key, tabRect));

            bool active = string.Equals(_metricKey, m.Key, StringComparison.Ordinal);
            bool hovered = string.Equals(_hoveredHitKey, "kpi:" + m.Key, StringComparison.Ordinal);

            if (active)
            {
                dc.FillRect(tabRect, activeTint);
                // Crisp subtle accent bar at top of selected KPI tab
                dc.FillRect(new Rect(tx, y, tabW, 2.5f), tokens.Series1);
            }
            else if (hovered)
            {
                dc.FillRect(tabRect, hoverTint);
            }

            if (i > 0)
            {
                dc.DrawLine(new Point(tx + 0.5f, y), new Point(tx + 0.5f, y + kpiH), tokens.BorderSubtle, s_borderStroke);
            }

            float innerPadX = compact ? 8f : 16f;
            float innerW = MathF.Max(24f, tabW - innerPadX * 2f);
            float ty = y + (compact ? 10f : 12f);

            var lbl = GetText(engine, m.Label, compact ? 11f : 12.5f, FontWeight.Normal, false, innerW, 1, true);
            lbl.Paint(dc, new Point(tx + innerPadX, ty), active ? fgPaint : secPaint);
            ty += (compact ? 15f : 18f);

            string valStr = FormatMetricValue(m, _kpiCur[i]);
            var valLayout = GetText(engine, valStr, compact ? 16.5f : 22f, FontWeight.Medium, true, innerW, 1, true);
            valLayout.Paint(dc, new Point(tx + innerPadX, ty), fgPaint);
            ty += (compact ? 22f : 29f);

            var summary = _totals.GetValueOrDefault(m.Key, new MetricsSummary(0, 0, 0));
            PaintDeltaBadge(dc, engine, tokens, summary.Delta, m.Unit, m.LowerIsBetter, tx + innerPadX, ty, compact ? 10.5f : 12f);
        }

        // Bottom divider below KPI strip
        dc.DrawLine(new Point(x, y + kpiH + 0.5f), new Point(x + w, y + kpiH + 0.5f), tokens.BorderSubtle, s_borderStroke);
        dc.Restore();

        // ---- Chart Header Row (Legend + Hint/Reset Zoom + Compare Toggle) ----
        float bodyY = y + kpiH + 12f;
        float bodyX = x + bodyPadX;
        float bodyW = w - bodyPadX * 2f;
        var activeMetric = FindMetric(_metricKey) ?? AllMetrics[0];

        float legX = bodyX;
        float headMidY = bodyY + headH * 0.5f;

        // Current series swatch + label
        dc.FillRoundRect(new RoundRect(new Rect(legX, headMidY - 1.25f, 12f, 2.5f), 1.25f), tokens.Series1);
        legX += 18f;
        var legLbl = GetText(engine, activeMetric.Label, 12.5f, FontWeight.Normal, false, 160f, 1, true);
        legLbl.Paint(dc, new Point(legX, headMidY - legLbl.Height * 0.5f), secPaint);
        legX += legLbl.Width + 16f;

        // Previous period legend item when compare is on
        if (_compareAlpha > 0.05)
        {
            Color prevSwatch = Oklch.WithAlpha(tokens.TextMuted, _compareAlpha);
            dc.FillRoundRect(new RoundRect(new Rect(legX, headMidY - 1.25f, 3.5f, 2.5f), 1f), prevSwatch);
            dc.FillRoundRect(new RoundRect(new Rect(legX + 5.5f, headMidY - 1.25f, 3.5f, 2.5f), 1f), prevSwatch);
            dc.FillRoundRect(new RoundRect(new Rect(legX + 11f, headMidY - 1.25f, 3f, 2.5f), 1f), prevSwatch);
            legX += 20f;
            var prevLbl = GetText(engine, "Previous period", 12.5f, FontWeight.Normal, false, 160f, 1, true);
            prevLbl.Paint(dc, new Point(legX, headMidY - prevLbl.Height * 0.5f), new Paint(Oklch.WithAlpha(tokens.TextSecondary, _compareAlpha)));
        }

        // Right-aligned controls: Compare toggle + Reset zoom / Hint
        float rightCursor = bodyX + bodyW;

        // Compare toggle pill (Track + Thumb + "Compare" label)
        var cmpLbl = GetText(engine, "Compare", 12.5f, FontWeight.Normal, false, 90f, 1, true);
        float cmpW = 36f + 8f + cmpLbl.Width + 8f;
        float cmpX = rightCursor - cmpW;
        var cmpRect = new Rect(cmpX, bodyY + (headH - 30f) * 0.5f, cmpW, 30f);
        _compareToggleRect = cmpRect;
        _hasCompareToggleRect = true;

        bool cmpHovered = string.Equals(_hoveredHitKey, "compare-toggle", StringComparison.Ordinal);
        if (cmpHovered)
        {
            dc.FillRoundRect(new RoundRect(cmpRect, 8f), hoverTint);
        }

        float trackX = cmpX + 4f;
        float trackY = headMidY - 10f;
        var trackRR = new RoundRect(new Rect(trackX, trackY, 34f, 20f), 10f);
        Color trackColor = _compare ? tokens.ControlOn : tokens.ControlTrack;
        dc.FillRoundRect(trackRR, trackColor);
        float thumbX = trackX + 2f + (float)(_compareAlpha * 14.0);
        dc.FillCircle(new Point(thumbX + 8f, trackY + 10f), 8f, _compare ? tokens.ControlThumbOn : tokens.ControlThumb);
        cmpLbl.Paint(dc, new Point(trackX + 42f, headMidY - cmpLbl.Height * 0.5f), _compare ? fgPaint : secPaint);
        rightCursor = cmpX - 12f;

        // Reset zoom button OR "Drag across the chart to zoom" hint
        if (IsZoomed)
        {
            var rstLbl = GetText(engine, "Reset zoom", 12f, FontWeight.Medium, false, 100f, 1, true);
            float rstW = 14f + 6f + rstLbl.Width + 16f;
            float rstX = rightCursor - rstW;
            var rstRect = new Rect(rstX, bodyY + (headH - 28f) * 0.5f, rstW, 28f);
            _resetZoomRect = rstRect;
            _hasResetZoomRect = true;

            bool rstHov = string.Equals(_hoveredHitKey, "reset-zoom", StringComparison.Ordinal);
            dc.FillRoundRect(new RoundRect(rstRect, 7f), rstHov ? activeTint : hoverTint);
            dc.StrokeRoundRect(new RoundRect(rstRect, 7f), tokens.Border, s_borderStroke);
            DrawCachedIcon(dc, ArcIcons.RotateCcw, new Rect(rstX + 8f, headMidY - 6.5f, 13f, 13f), tokens.Foreground);
            rstLbl.Paint(dc, new Point(rstX + 25f, headMidY - rstLbl.Height * 0.5f), fgPaint);
        }
        else if (!compact && rightCursor - legX > 180f)
        {
            var hintLbl = GetText(engine, "Drag across the chart to zoom", 12f, FontWeight.Normal, false, 200f, 1, true);
            hintLbl.Paint(dc, new Point(rightCursor - hintLbl.Width, headMidY - hintLbl.Height * 0.5f), mutedPaint);
        }

        // ---- Plot Area (Y-Axis Gutter + Grid + Splines + Crosshair + Brush + Tooltip + X-Axis) ----
        float yGutter = compact ? 38f : 46f;
        float plotX = bodyX + yGutter;
        float plotY = bodyY + headH + 6f;
        float plotW = MathF.Max(80f, bodyW - yGutter);
        _plotRect = new Rect(plotX, plotY, plotW, plotH);
        _hasPlotRect = true;

        // 4 Horizontal Gridlines & Y-Axis Ticks
        double[] ticks = _scale.Ticks;
        for (int i = 0; i < ticks.Length; i++)
        {
            double frac = i / (double)(ticks.Length - 1);
            float gy = plotY + plotH - (float)(frac * plotH);
            Color lineCol = i == 0 ? tokens.Border : tokens.BorderSubtle;
            dc.DrawLine(new Point(plotX, gy + 0.5f), new Point(plotX + plotW, gy + 0.5f), lineCol, s_gridStroke);

            string tStr = FormatYAxisTick(activeMetric, ticks[i]);
            var tLayout = GetText(engine, tStr, 11.5f, FontWeight.Normal, true, yGutter - 6f, 1, true);
            tLayout.Paint(dc, new Point(plotX - 10f - tLayout.Width, gy - tLayout.Height * 0.5f), mutedPaint);
        }

        // Build smooth monotone cubic paths from animated 64-point normalized morph grids
        var curPts = new Point[MorphGridPoints];
        var prevPts = new Point[MorphGridPoints];
        for (int g = 0; g < MorphGridPoints; g++)
        {
            float px = plotX + (float)(g / (double)(MorphGridPoints - 1) * plotW);
            float cy = plotY + plotH - (float)(Math.Clamp(_curGridVal[g], 0.0, 1.02) * plotH);
            float py = plotY + plotH - (float)(Math.Clamp(_prevGridVal[g], 0.0, 1.02) * plotH);
            curPts[g] = new Point(px, cy);
            prevPts[g] = new Point(px, py);
        }

        var areaPath = BuildMonotoneAreaPath(curPts, plotY + plotH);
        var linePath = BuildMonotoneLinePath(curPts);
        if (areaPath is not null)
        {
            var areaPaint = GetAreaPaint(tokens.Series1, isDark ? 0.18 : 0.12, plotY, plotY + plotH);
            dc.FillPath(areaPath, areaPaint);
        }

        if (_compareAlpha > 0.01)
        {
            var prevPath = BuildMonotoneLinePath(prevPts);
            if (prevPath is not null)
            {
                Color prevCol = Oklch.WithAlpha(tokens.TextMuted, _compareAlpha);
                dc.StrokePath(prevPath, prevCol, s_prevStroke);
            }
        }

        if (linePath is not null)
        {
            dc.StrokePath(linePath, tokens.Series1, s_lineStroke);
        }

        // Brush Selection Band (while dragging or Shift+Arrow selecting)
        int n = _curSeries.Length;
        if (_hasBrushSelection && _brushFrom != _brushTo && n > 1)
        {
            int lo = Math.Clamp(Math.Min(_brushFrom, _brushTo), 0, n - 1);
            int hi = Math.Clamp(Math.Max(_brushFrom, _brushTo), 0, n - 1);
            float sx0 = plotX + (float)(lo / (double)(n - 1) * plotW);
            float sx1 = plotX + (float)(hi / (double)(n - 1) * plotW);
            var selRect = new Rect(sx0, plotY, MathF.Max(2f, sx1 - sx0), plotH);
            dc.FillRect(selRect, Oklch.WithAlpha(tokens.Series1, isDark ? 0.16 : 0.11));
            Color edgeCol = Oklch.WithAlpha(tokens.Series1, 0.55);
            dc.DrawLine(new Point(sx0 + 0.5f, plotY), new Point(sx0 + 0.5f, plotY + plotH), edgeCol, s_crosshairStroke);
            dc.DrawLine(new Point(sx1 + 0.5f, plotY), new Point(sx1 + 0.5f, plotY + plotH), edgeCol, s_crosshairStroke);
        }

        // Crosshair, Glowing Dots & Floating Tooltip Card
        if (_hoveredPointIndex is int hiIdx && hiIdx >= 0 && hiIdx < n && n > 0)
        {
            double frac = n == 1 ? 0.5 : hiIdx / (double)(n - 1);
            float cx = plotX + (float)(frac * plotW);
            dc.DrawLine(new Point(cx + 0.5f, plotY), new Point(cx + 0.5f, plotY + plotH), tokens.BorderStrong, s_crosshairStroke);

            double scaleSpan = Math.Max(1e-6, _scale.Max - _scale.Min);
            double curVal = _curChartValues[hiIdx];
            double prevVal = _prevChartValues[hiIdx];
            float dotY = plotY + plotH - (float)(Math.Clamp((curVal - _scale.Min) / scaleSpan, 0.0, 1.0) * plotH);

            if (_compareAlpha > 0.05)
            {
                float prevDotY = plotY + plotH - (float)(Math.Clamp((prevVal - _scale.Min) / scaleSpan, 0.0, 1.0) * plotH);
                dc.FillCircle(new Point(cx, prevDotY), 5.0f, tokens.Surface);
                dc.FillCircle(new Point(cx, prevDotY), 3.3f, Oklch.WithAlpha(tokens.TextMuted, _compareAlpha));
            }

            dc.FillCircle(new Point(cx, dotY), 7.5f, Oklch.WithAlpha(tokens.Series1, 0.24));
            dc.FillCircle(new Point(cx, dotY), 5.0f, tokens.Surface);
            dc.FillCircle(new Point(cx, dotY), 3.5f, tokens.Series1);

            PaintChartTooltip(dc, engine, tokens, isDark, plotX, plotY, plotW, cx, frac, hiIdx, activeMetric, curVal, prevVal);
        }

        // Focus ring when keyboard-focused on canvas
        if (_surfaceFocused)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(plotX - 2f, plotY - 2f, plotW + 4f, plotH + 4f), 6f), tokens.FocusRing, s_focusStroke);
        }

        // X-Axis Date Labels
        if (n > 0)
        {
            int maxTicks = Math.Clamp((int)MathF.Floor(plotW / 115f), 2, 7);
            int step = Math.Max(1, (int)Math.Ceiling(n / (double)maxTicks));
            float xLblY = plotY + plotH + 7f;
            for (int i = 0; i < n; i++)
            {
                bool isLast = i == n - 1;
                if (i % step != 0 && !isLast) continue;
                if (!isLast && (n - 1 - i) < step * 0.6) continue;

                double frac = n == 1 ? 0.5 : i / (double)(n - 1);
                string dStr = FormatShortDate(DateAtIndex(_currentSpan.Start + i));
                var dLayout = GetText(engine, dStr, 11.5f, FontWeight.Normal, true, 80f, 1, true);
                float dx = plotX + (float)(frac * plotW);
                if (i == 0) { /* left aligned */ }
                else if (isLast) dx -= dLayout.Width;
                else dx -= dLayout.Width * 0.5f;
                dLayout.Paint(dc, new Point(dx, xLblY), mutedPaint);
            }
        }

        return y + cardH;
    }

    private void PaintChartTooltip(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        float plotX, float plotY, float plotW, float cx, double frac,
        int dayOffset, MetricsMetricSpec metric, double curVal, double prevVal)
    {
        string dateText = FormatTooltipDate(DateAtIndex(_currentSpan.Start + dayOffset));
        string curStr = FormatMetricValue(metric, curVal);
        string prevStr = FormatMetricValue(metric, prevVal);
        double pctDelta = PercentDelta(curVal, prevVal);
        bool showDelta = _compare && metric.Unit == "count" && prevVal > 0;

        float tipW = showDelta ? 206f : 182f;
        float tipH = 18f + 18f + 20f + (_compare ? 20f : 0f) + (showDelta ? 18f : 0f);
        float tipX = frac > 0.55 ? cx - tipW - 12f : cx + 12f;
        tipX = Math.Clamp(tipX, plotX + 4f, plotX + plotW - tipW - 4f);
        float tipY = plotY + 8f;

        var rr = new RoundRect(new Rect(tipX, tipY, tipW, tipH), 10f);
        if (isDark)
        {
            dc.DrawBoxShadow(rr, s_tipShadowDark1);
            dc.DrawBoxShadow(rr, s_tipShadowDark2);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_tipShadowLight1);
            dc.DrawBoxShadow(rr, s_tipShadowLight2);
        }
        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, tokens.Border, s_borderStroke);

        float pad = 10f;
        float ry = tipY + 9f;
        var mutedPaint = new Paint(tokens.TextMuted);
        var secPaint = new Paint(tokens.TextSecondary);
        var fgPaint = new Paint(tokens.Foreground);

        var dateL = GetText(engine, dateText, 11.5f, FontWeight.Normal, true, tipW - pad * 2f, 1, true);
        dateL.Paint(dc, new Point(tipX + pad, ry), mutedPaint);
        ry += 18f;

        // Current row
        dc.FillRoundRect(new RoundRect(new Rect(tipX + pad, ry + 6.5f, 10f, 2.5f), 1.25f), tokens.Series1);
        var mLbl = GetText(engine, metric.Label, 12f, FontWeight.Normal, false, 100f, 1, true);
        mLbl.Paint(dc, new Point(tipX + pad + 16f, ry), secPaint);
        var cValL = GetText(engine, curStr, 12f, FontWeight.Medium, true, 90f, 1, true);
        cValL.Paint(dc, new Point(tipX + tipW - pad - cValL.Width, ry), fgPaint);
        ry += 20f;

        // Previous row
        if (_compare)
        {
            dc.FillRoundRect(new RoundRect(new Rect(tipX + pad, ry + 6.5f, 3.5f, 2.5f), 1f), tokens.TextMuted);
            dc.FillRoundRect(new RoundRect(new Rect(tipX + pad + 5.5f, ry + 6.5f, 3.5f, 2.5f), 1f), tokens.TextMuted);
            var pLbl = GetText(engine, "Previous", 12f, FontWeight.Normal, false, 100f, 1, true);
            pLbl.Paint(dc, new Point(tipX + pad + 16f, ry), secPaint);
            var pValL = GetText(engine, prevStr, 12f, FontWeight.Medium, true, 90f, 1, true);
            pValL.Paint(dc, new Point(tipX + tipW - pad - pValL.Width, ry), fgPaint);
            ry += 20f;
        }

        if (showDelta)
        {
            string dText = (pctDelta >= 0 ? "+" : "") + pctDelta.ToString("0.0", CultureInfo.InvariantCulture) + "% on the previous period";
            Color dCol = pctDelta >= 0 ? tokens.Success : tokens.Danger;
            var dL = GetText(engine, dText, 11.5f, FontWeight.Normal, true, tipW - pad * 2f, 1, true);
            dL.Paint(dc, new Point(tipX + pad, ry), new Paint(dCol));
        }
    }

    // ----------------------------------------------------------------- Breakdown Cards (Pages, Sources, Locations, Devices, Goals)

    private void PaintBreakdownCard(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        BreakdownGroup group, float x, float y, float w, float h)
    {
        var rr = new RoundRect(new Rect(x, y, w, h), 12f);
        dc.FillRoundRect(rr, tokens.Surface);
        dc.StrokeRoundRect(rr, tokens.Border, s_borderStroke);

        string activeDim = _groupTabs.GetValueOrDefault(group.Id, group.Tabs[0].Dim);
        var rows = GetRows(activeDim);
        int showCount = Math.Min(7, rows.Count);

        var fgPaint = new Paint(tokens.Foreground);
        var secPaint = new Paint(tokens.TextSecondary);
        var mutedPaint = new Paint(tokens.TextMuted);
        Color hoverTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.06 : 0.045);
        Color activeTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.09 : 0.07);
        Color barTint = Oklch.WithAlpha(tokens.Series1, isDark ? 0.16 : 0.11);
        Color barActiveTint = Oklch.WithAlpha(tokens.Series1, isDark ? 0.24 : 0.17);

        // Card Header: Segmented sub-tabs on left, "Visitors" column label on right
        float headX = x + 10f;
        float headY = y + 9f;
        float tabH = 28f;
        float tabCursor = headX;

        // Pill track behind sub-tabs
        float totalTabsW = 0f;
        var tabWidths = new float[group.Tabs.Count];
        for (int t = 0; t < group.Tabs.Count; t++)
        {
            var tL = GetText(engine, group.Tabs[t].Label, 12f, FontWeight.Medium, false, 140f, 1, true);
            tabWidths[t] = tL.Width + 16f;
            totalTabsW += tabWidths[t];
        }
        float trackW = MathF.Min(w - 86f, totalTabsW + 4f);
        dc.FillRoundRect(new RoundRect(new Rect(headX, headY, trackW, tabH), 8f), tokens.SurfaceMuted);

        tabCursor = headX + 2f;
        for (int t = 0; t < group.Tabs.Count; t++)
        {
            var tab = group.Tabs[t];
            float tw = MathF.Min(tabWidths[t], MathF.Max(40f, (trackW - 4f) / group.Tabs.Count + 10f));
            if (tabCursor + tw > headX + trackW - 2f) tw = MathF.Max(28f, headX + trackW - 2f - tabCursor);
            var tRect = new Rect(tabCursor, headY + 2f, tw, tabH - 4f);
            bool isTabOn = string.Equals(activeDim, tab.Dim, StringComparison.Ordinal);
            _cardTabHits.Add(new CardTabHit(group.Id, tab.Dim, tRect));

            if (isTabOn)
            {
                dc.FillRoundRect(new RoundRect(tRect, 6f), tokens.SurfaceRaised);
                dc.StrokeRoundRect(new RoundRect(tRect, 6f), tokens.BorderSubtle, s_borderStroke);
            }
            var tL = GetText(engine, tab.Label, 12f, isTabOn ? FontWeight.Medium : FontWeight.Normal, false, tw - 8f, 1, true);
            tL.Paint(dc, new Point(tRect.Left + (tRect.Width - tL.Width) * 0.5f, tRect.Top + (tRect.Height - tL.Height) * 0.5f), isTabOn ? fgPaint : secPaint);
            tabCursor += tw;
        }

        var colLbl = GetText(engine, "Visitors", 12f, FontWeight.Normal, false, 64f, 1, true);
        colLbl.Paint(dc, new Point(x + w - 14f - colLbl.Width, headY + (tabH - colLbl.Height) * 0.5f), mutedPaint);

        // Ranked Rows (up to 7)
        float ry = y + 46f;
        float rowH = 32f;
        string? activeDetailKey = DetailKeyOf(_detail);

        if (showCount == 0)
        {
            var tabSpec = FindTab(group, activeDim);
            var emptyL = GetText(engine, "No " + (tabSpec?.Noun ?? "rows") + " for these filters", 12.5f, FontWeight.Normal, false, w - 28f, 1, true);
            emptyL.Paint(dc, new Point(x + 14f, ry + 10f), mutedPaint);
        }
        else
        {
            for (int i = 0; i < showCount; i++)
            {
                var r = rows[i];
                string dKey = r.Dim + ":" + r.Id;
                var rowRect = new Rect(x + 6f, ry, w - 12f, rowH);
                _rowHits.Add(new RowHit("row", r.Dim, r.Id, dKey, rowRect));

                bool selected = string.Equals(activeDetailKey, dKey, StringComparison.Ordinal);
                bool hovered = string.Equals(_hoveredHitKey, "row:" + dKey, StringComparison.Ordinal);

                if (selected) dc.FillRoundRect(new RoundRect(rowRect, 7f), activeTint);
                else if (hovered) dc.FillRoundRect(new RoundRect(rowRect, 7f), hoverTint);

                // Animated proportional bar
                double barRatio = _barSprings.TryGetValue(dKey, out var bs) ? Math.Clamp(bs.Current, 0.0, 1.0) : r.Share;
                float barW = MathF.Max(4f, (float)((rowRect.Width - 6f) * barRatio));
                dc.FillRoundRect(new RoundRect(new Rect(rowRect.Left + 3f, rowRect.Top + 3f, barW, rowRect.Height - 6f), 5f), selected ? barActiveTint : barTint);

                float lx = rowRect.Left + 10f;
                float midY = rowRect.Top + rowRect.Height * 0.5f;

                // Optional source logo or country code marker
                if (r.Logo is not null)
                {
                    PaintRowLogo(dc, r.Logo, new Rect(lx, midY - 7.5f, 15f, 15f), tokens);
                    lx += 22f;
                }
                else if (r.Code is not null && (r.Dim == "country" || r.Dim == "city"))
                {
                    var codeL = GetText(engine, r.Code, 11f, FontWeight.Medium, true, 22f, 1, true);
                    codeL.Paint(dc, new Point(lx, midY - codeL.Height * 0.5f), mutedPaint);
                    lx += 24f;
                }

                // Right-aligned visitor count + share% on hover/selected
                string vStr = FormatInt(r.Visitors);
                var valL = GetText(engine, vStr, 12.5f, FontWeight.Normal, true, 68f, 1, true);
                float valX = rowRect.Right - 10f - valL.Width;
                valL.Paint(dc, new Point(valX, midY - valL.Height * 0.5f), fgPaint);

                float rightLimit = valX - 8f;
                if (hovered || selected)
                {
                    string shStr = FormatSharePct(r.Share);
                    var shL = GetText(engine, shStr, 11.5f, FontWeight.Normal, true, 48f, 1, true);
                    float shX = rightLimit - shL.Width;
                    if (shX > lx + 40f)
                    {
                        shL.Paint(dc, new Point(shX, midY - shL.Height * 0.5f), mutedPaint);
                        rightLimit = shX - 8f;
                    }
                }

                float nameMaxW = MathF.Max(24f, rightLimit - lx);
                var nameL = GetText(engine, r.Label, 13f, FontWeight.Normal, false, nameMaxW, 1, true);
                nameL.Paint(dc, new Point(lx, midY - nameL.Height * 0.5f), fgPaint);

                ry += rowH + 2f;
            }
        }

        // Card Footer: "View all N pages ›"
        var activeTabSpec = FindTab(group, activeDim);
        string footText = rows.Count > 1
            ? string.Format(CultureInfo.InvariantCulture, "View all {0} {1}", rows.Count, activeTabSpec?.Noun ?? "items")
            : "Open the full table";
        var footRect = new Rect(x + 6f, y + h - 36f, w - 12f, 30f);
        _viewAllHits.Add(new ViewAllHit(group.Id, footRect));

        bool footHov = string.Equals(_hoveredHitKey, "viewall:" + group.Id, StringComparison.Ordinal);
        if (footHov)
        {
            dc.FillRoundRect(new RoundRect(footRect, 7f), hoverTint);
        }
        var footL = GetText(engine, footText, 12.5f, FontWeight.Normal, false, footRect.Width - 32f, 1, true);
        float fMidY = footRect.Top + footRect.Height * 0.5f;
        footL.Paint(dc, new Point(footRect.Left + 10f, fMidY - footL.Height * 0.5f), footHov ? fgPaint : secPaint);
        DrawCachedIcon(dc, ArcIcons.ChevronRight, new Rect(footRect.Left + 14f + footL.Width, fMidY - 6.5f, 13f, 13f), footHov ? tokens.Foreground : tokens.TextSecondary);
    }

    private void PaintGoalsCard(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        float x, float y, float w, float h, bool compact)
    {
        var rr = new RoundRect(new Rect(x, y, w, h), 12f);
        dc.FillRoundRect(rr, tokens.Surface);
        dc.StrokeRoundRect(rr, tokens.Border, s_borderStroke);

        var fgPaint = new Paint(tokens.Foreground);
        var mutedPaint = new Paint(tokens.TextMuted);
        Color hoverTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.06 : 0.045);
        Color activeTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.09 : 0.07);
        Color meterBg = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.12 : 0.08);

        // Header
        float headY = y + 14f;
        var titleL = GetText(engine, "Goals", 13f, FontWeight.Medium, false, 120f, 1, true);
        titleL.Paint(dc, new Point(x + 14f, headY), fgPaint);

        bool showMeter = !compact && w >= 420f;
        float convColW = showMeter ? 168f : 68f;
        float uniqColW = 72f;
        float convRight = x + w - 16f;
        float uniqRight = convRight - convColW - 8f;

        var convHdr = GetText(engine, "Conversion", 12f, FontWeight.Normal, false, 80f, 1, true);
        convHdr.Paint(dc, new Point(convRight - convHdr.Width, headY + 1f), mutedPaint);
        var uniqHdr = GetText(engine, "Uniques", 12f, FontWeight.Normal, false, 72f, 1, true);
        uniqHdr.Paint(dc, new Point(uniqRight - uniqHdr.Width, headY + 1f), mutedPaint);

        // 6 Goal Rows
        float ry = y + 46f;
        float rowH = 44f;
        double visSafe = Math.Max(1.0, _totals["visitors"].Value);
        string? activeDetailKey = DetailKeyOf(_detail);

        for (int i = 0; i < AllGoals.Count; i++)
        {
            var g = AllGoals[i];
            string dKey = "goal:" + g.Id;
            var rowRect = new Rect(x + 6f, ry, w - 12f, rowH);
            _rowHits.Add(new RowHit("goal", null, g.Id, dKey, rowRect));

            bool selected = string.Equals(activeDetailKey, dKey, StringComparison.Ordinal);
            bool hovered = string.Equals(_hoveredHitKey, "row:" + dKey, StringComparison.Ordinal);
            if (selected) dc.FillRoundRect(new RoundRect(rowRect, 7f), activeTint);
            else if (hovered) dc.FillRoundRect(new RoundRect(rowRect, 7f), hoverTint);

            double uniques = GoalValue(g, false);
            double convPct = uniques / visSafe * 100.0;
            double meterRatio = _barSprings.TryGetValue(dKey, out var bs) ? Math.Clamp(bs.Current, 0.0, 1.0) : Math.Clamp(convPct / 6.0, 0.0, 1.0);

            float midY = rowRect.Top + rowRect.Height * 0.5f;
            float nameMaxW = MathF.Max(60f, uniqRight - uniqColW - (rowRect.Left + 10f));

            var gNameL = GetText(engine, g.Label, 13f, FontWeight.Normal, false, nameMaxW, 1, true);
            gNameL.Paint(dc, new Point(rowRect.Left + 10f, rowRect.Top + 6f), fgPaint);
            var gSubL = GetText(engine, g.Detail, 11.5f, FontWeight.Normal, false, nameMaxW, 1, true);
            gSubL.Paint(dc, new Point(rowRect.Left + 10f, rowRect.Top + 23f), mutedPaint);

            var uL = GetText(engine, FormatInt(uniques), 13f, FontWeight.Normal, true, uniqColW, 1, true);
            uL.Paint(dc, new Point(uniqRight - uL.Width, midY - uL.Height * 0.5f), fgPaint);

            string pctStr = convPct.ToString("0.00", CultureInfo.InvariantCulture) + "%";
            var pctL = GetText(engine, pctStr, 13f, FontWeight.Normal, true, 64f, 1, true);
            pctL.Paint(dc, new Point(convRight - pctL.Width, midY - pctL.Height * 0.5f), fgPaint);

            if (showMeter)
            {
                float meterW = 88f;
                float meterX = convRight - 66f - meterW;
                var mRect = new Rect(meterX, midY - 2f, meterW, 4f);
                dc.FillRoundRect(new RoundRect(mRect, 2f), meterBg);
                float fillW = MathF.Max(2f, (float)(meterW * meterRatio));
                dc.FillRoundRect(new RoundRect(new Rect(meterX, midY - 2f, fillW, 4f), 2f), tokens.Series1);
            }

            ry += rowH + 2f;
        }
    }

    // ----------------------------------------------------------------- Full Drilldown Dimension Table View

    private float PaintDimensionTable(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        BreakdownGroup group, float x, float y, float w, bool compact)
    {
        string activeDim = _groupTabs.GetValueOrDefault(group.Id, group.Tabs[0].Dim);
        var activeTab = FindTab(group, activeDim) ?? group.Tabs[0];
        var allRows = GetRows(activeDim);
        var sortedRows = GetFilteredSortedTableRows(activeDim);

        var fgPaint = new Paint(tokens.Foreground);
        var secPaint = new Paint(tokens.TextSecondary);
        var mutedPaint = new Paint(tokens.TextMuted);
        Color hoverTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.06 : 0.045);
        Color activeTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.09 : 0.07);
        Color barTint = Oklch.WithAlpha(tokens.Series1, isDark ? 0.16 : 0.11);
        Color barActiveTint = Oklch.WithAlpha(tokens.Series1, isDark ? 0.24 : 0.17);

        // Tools bar: Dimension Sub-tabs + Row count
        float tabH = 30f;
        float totalTabsW = 0f;
        var tabWidths = new float[group.Tabs.Count];
        for (int t = 0; t < group.Tabs.Count; t++)
        {
            var tL = GetText(engine, group.Tabs[t].Label, 12.5f, FontWeight.Medium, false, 150f, 1, true);
            tabWidths[t] = tL.Width + 20f;
            totalTabsW += tabWidths[t];
        }
        float trackW = totalTabsW + 4f;
        dc.FillRoundRect(new RoundRect(new Rect(x, y, trackW, tabH), 8f), tokens.SurfaceMuted);

        float tabCursor = x + 2f;
        for (int t = 0; t < group.Tabs.Count; t++)
        {
            var tab = group.Tabs[t];
            var tRect = new Rect(tabCursor, y + 2f, tabWidths[t], tabH - 4f);
            bool on = string.Equals(activeDim, tab.Dim, StringComparison.Ordinal);
            _cardTabHits.Add(new CardTabHit(group.Id, tab.Dim, tRect));

            if (on)
            {
                dc.FillRoundRect(new RoundRect(tRect, 6f), tokens.SurfaceRaised);
                dc.StrokeRoundRect(new RoundRect(tRect, 6f), tokens.BorderSubtle, s_borderStroke);
            }
            var tL = GetText(engine, tab.Label, 12.5f, on ? FontWeight.Medium : FontWeight.Normal, false, tRect.Width - 8f, 1, true);
            tL.Paint(dc, new Point(tRect.Left + (tRect.Width - tL.Width) * 0.5f, tRect.Top + (tRect.Height - tL.Height) * 0.5f), on ? fgPaint : secPaint);
            tabCursor += tabWidths[t];
        }

        string countStr = string.Format(CultureInfo.InvariantCulture, "{0} of {1} {2}", sortedRows.Count, allRows.Count, activeTab.Noun);
        var countL = GetText(engine, countStr, 12.5f, FontWeight.Normal, true, 220f, 1, true);
        countL.Paint(dc, new Point(x + trackW + 12f, y + (tabH - countL.Height) * 0.5f), mutedPaint);
        y += tabH + 12f;

        // Table Container Card
        float hdrH = 38f;
        float rowH = 40f;
        float bodyH = sortedRows.Count > 0 ? sortedRows.Count * rowH + 8f : 56f;
        float cardH = hdrH + bodyH + 6f;

        var cardRR = new RoundRect(new Rect(x, y, w, cardH), 12f);
        dc.FillRoundRect(cardRR, tokens.Surface);
        dc.StrokeRoundRect(cardRR, tokens.Border, s_borderStroke);

        // Responsive Column Visibility
        bool showSignups = w >= 820f;
        bool showDuration = w >= 700f;
        bool showViews = w >= 600f;
        bool showBounce = w >= 500f;
        bool showChange = w >= 420f;

        // Compute column right edges from right to left
        float rCursor = x + w - 16f;
        float signupsRight = rCursor; if (showSignups) rCursor -= 96f;
        float durationRight = rCursor; if (showDuration) rCursor -= 78f;
        float bounceRight = rCursor; if (showBounce) rCursor -= 86f;
        float viewsRight = rCursor; if (showViews) rCursor -= 90f;
        float changeRight = rCursor; if (showChange) rCursor -= 78f;
        float visitorsRight = rCursor; rCursor -= 84f;
        float nameLeft = x + 12f;
        float nameWidth = MathF.Max(90f, rCursor - nameLeft);

        // Header Row (sortable columns)
        float hdrMidY = y + hdrH * 0.5f;
        PaintSortHeader(dc, engine, tokens, "label", DimLabel(activeDim), nameLeft, hdrMidY, alignRight: false);
        PaintSortHeader(dc, engine, tokens, "visitors", "Visitors", visitorsRight, hdrMidY, alignRight: true);
        if (showChange) PaintSortHeader(dc, engine, tokens, "change", "Change", changeRight, hdrMidY, alignRight: true);
        if (showViews) PaintSortHeader(dc, engine, tokens, "pageviews", "Page views", viewsRight, hdrMidY, alignRight: true);
        if (showBounce) PaintSortHeader(dc, engine, tokens, "bounce", "Bounce rate", bounceRight, hdrMidY, alignRight: true);
        if (showDuration) PaintSortHeader(dc, engine, tokens, "duration", "Duration", durationRight, hdrMidY, alignRight: true);
        if (showSignups) PaintSortHeader(dc, engine, tokens, "signups", "Signups", signupsRight, hdrMidY, alignRight: true);

        dc.DrawLine(new Point(x + 6f, y + hdrH + 0.5f), new Point(x + w - 6f, y + hdrH + 0.5f), tokens.BorderSubtle, s_borderStroke);

        // Table Rows
        float ry = y + hdrH + 4f;
        double maxVisitors = 1.0;
        for (int i = 0; i < allRows.Count; i++)
        {
            if (allRows[i].Visitors > maxVisitors) maxVisitors = allRows[i].Visitors;
        }
        string? activeDetailKey = DetailKeyOf(_detail);

        if (sortedRows.Count == 0)
        {
            string emptyMsg = string.IsNullOrWhiteSpace(_tableSearch)
                ? "No " + activeTab.Noun + " for these filters"
                : "No " + activeTab.Noun + " match \u201C" + _tableSearch.Trim() + "\u201D";
            var emptyL = GetText(engine, emptyMsg, 12.5f, FontWeight.Normal, false, w - 32f, 1, true);
            emptyL.Paint(dc, new Point(x + 16f, ry + 16f), mutedPaint);
        }
        else
        {
            for (int i = 0; i < sortedRows.Count; i++)
            {
                var r = sortedRows[i];
                string dKey = r.Dim + ":" + r.Id;
                var rowRect = new Rect(x + 6f, ry, w - 12f, rowH);
                _rowHits.Add(new RowHit("row", r.Dim, r.Id, dKey, rowRect));

                bool selected = string.Equals(activeDetailKey, dKey, StringComparison.Ordinal);
                bool hovered = string.Equals(_hoveredHitKey, "row:" + dKey, StringComparison.Ordinal);
                if (selected) dc.FillRoundRect(new RoundRect(rowRect, 7f), activeTint);
                else if (hovered) dc.FillRoundRect(new RoundRect(rowRect, 7f), hoverTint);

                float midY = rowRect.Top + rowRect.Height * 0.5f;

                // Proportional bar inside name cell
                double shareBar = Math.Clamp(r.Visitors / maxVisitors, 0.0, 1.0);
                float barW = MathF.Max(4f, (float)(nameWidth * shareBar));
                dc.FillRoundRect(new RoundRect(new Rect(nameLeft, rowRect.Top + 4f, barW, rowRect.Height - 8f), 6f), selected ? barActiveTint : barTint);

                float lx = nameLeft + 8f;
                if (r.Logo is not null)
                {
                    PaintRowLogo(dc, r.Logo, new Rect(lx, midY - 7.5f, 15f, 15f), tokens);
                    lx += 22f;
                }
                else if (r.Code is not null && (r.Dim == "country" || r.Dim == "city"))
                {
                    var codeL = GetText(engine, r.Code, 11f, FontWeight.Medium, true, 22f, 1, true);
                    codeL.Paint(dc, new Point(lx, midY - codeL.Height * 0.5f), mutedPaint);
                    lx += 24f;
                }

                var nameL = GetText(engine, r.Label, 13f, FontWeight.Normal, false, MathF.Max(40f, nameLeft + nameWidth - lx - 6f), 1, true);
                nameL.Paint(dc, new Point(lx, midY - nameL.Height * 0.5f), fgPaint);

                var visL = GetText(engine, FormatInt(r.Visitors), 13f, FontWeight.Normal, true, 76f, 1, true);
                visL.Paint(dc, new Point(visitorsRight - visL.Width, midY - visL.Height * 0.5f), fgPaint);

                if (showChange)
                {
                    double ch = PercentDelta(r.Visitors, r.Previous);
                    PaintDeltaBadgeRight(dc, engine, tokens, ch, "count", false, changeRight, midY - 7f, 12f);
                }
                if (showViews)
                {
                    var pvL = GetText(engine, FormatInt(r.Pageviews), 13f, FontWeight.Normal, true, 82f, 1, true);
                    pvL.Paint(dc, new Point(viewsRight - pvL.Width, midY - pvL.Height * 0.5f), fgPaint);
                }
                if (showBounce)
                {
                    var bL = GetText(engine, r.Bounce.ToString("0.0", CultureInfo.InvariantCulture) + "%", 13f, FontWeight.Normal, true, 72f, 1, true);
                    bL.Paint(dc, new Point(bounceRight - bL.Width, midY - bL.Height * 0.5f), fgPaint);
                }
                if (showDuration)
                {
                    var dL = GetText(engine, FormatDuration(r.Duration), 13f, FontWeight.Normal, true, 70f, 1, true);
                    dL.Paint(dc, new Point(durationRight - dL.Width, midY - dL.Height * 0.5f), fgPaint);
                }
                if (showSignups)
                {
                    string pct = " " + (r.Signups / Math.Max(1.0, r.Visitors) * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                    var pctL = GetText(engine, pct, 12f, FontWeight.Normal, true, 44f, 1, true);
                    pctL.Paint(dc, new Point(signupsRight - pctL.Width, midY - pctL.Height * 0.5f), mutedPaint);
                    var sL = GetText(engine, FormatInt(r.Signups), 13f, FontWeight.Normal, true, 52f, 1, true);
                    sL.Paint(dc, new Point(signupsRight - pctL.Width - sL.Width, midY - sL.Height * 0.5f), fgPaint);
                }

                ry += rowH;
            }
        }

        y += cardH + 12f;

        // Footer averages note
        string avgNote = string.Format(
            CultureInfo.InvariantCulture,
            "Averages for this range: {0} per visit, {1:0.0}% bounce rate, {2:0.0} pages per visit.",
            FormatDuration(_baseMetrics.Duration),
            _baseMetrics.Bounce,
            _baseMetrics.Ppv);
        var avgL = GetText(engine, avgNote, 12.5f, FontWeight.Normal, false, w, 2, false);
        avgL.Paint(dc, new Point(x + 2f, y), mutedPaint);
        return y + avgL.Height;
    }

    // ----------------------------------------------------------------- Full Goals Table View

    private float PaintGoalsTable(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        float x, float y, float w, bool compact)
    {
        var fgPaint = new Paint(tokens.Foreground);
        var mutedPaint = new Paint(tokens.TextMuted);
        Color hoverTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.06 : 0.045);
        Color activeTint = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.09 : 0.07);

        string countStr = string.Format(CultureInfo.InvariantCulture, "{0} goals, counted once per visitor", AllGoals.Count);
        var countL = GetText(engine, countStr, 12.5f, FontWeight.Normal, false, w, 1, true);
        countL.Paint(dc, new Point(x, y + 6f), mutedPaint);
        y += 34f;

        float hdrH = 38f;
        float rowH = 46f;
        float cardH = hdrH + AllGoals.Count * rowH + 12f;
        var cardRR = new RoundRect(new Rect(x, y, w, cardH), 12f);
        dc.FillRoundRect(cardRR, tokens.Surface);
        dc.StrokeRoundRect(cardRR, tokens.Border, s_borderStroke);

        bool showChange = w >= 420f;
        bool showTotal = w >= 520f;

        float rCursor = x + w - 16f;
        float changeRight = rCursor; if (showChange) rCursor -= 88f;
        float convRight = rCursor; rCursor -= 96f;
        float totalRight = rCursor; if (showTotal) rCursor -= 96f;
        float uniqRight = rCursor; rCursor -= 88f;
        float nameLeft = x + 16f;
        float nameMaxW = MathF.Max(80f, rCursor - nameLeft);

        float hdrMidY = y + hdrH * 0.5f;
        var hGoal = GetText(engine, "Goal", 12f, FontWeight.Normal, false, 80f, 1, true);
        hGoal.Paint(dc, new Point(nameLeft, hdrMidY - hGoal.Height * 0.5f), mutedPaint);
        PaintRightLabel(dc, engine, "Uniques", uniqRight, hdrMidY, 12f, mutedPaint);
        if (showTotal) PaintRightLabel(dc, engine, "Total", totalRight, hdrMidY, 12f, mutedPaint);
        PaintRightLabel(dc, engine, "Conversion", convRight, hdrMidY, 12f, mutedPaint);
        if (showChange) PaintRightLabel(dc, engine, "Change", changeRight, hdrMidY, 12f, mutedPaint);

        dc.DrawLine(new Point(x + 6f, y + hdrH + 0.5f), new Point(x + w - 6f, y + hdrH + 0.5f), tokens.BorderSubtle, s_borderStroke);

        float ry = y + hdrH + 4f;
        double visSafe = Math.Max(1.0, _totals["visitors"].Value);
        string? activeDetailKey = DetailKeyOf(_detail);

        for (int i = 0; i < AllGoals.Count; i++)
        {
            var g = AllGoals[i];
            string dKey = "goal:" + g.Id;
            var rowRect = new Rect(x + 6f, ry, w - 12f, rowH);
            _rowHits.Add(new RowHit("goal", null, g.Id, dKey, rowRect));

            bool selected = string.Equals(activeDetailKey, dKey, StringComparison.Ordinal);
            bool hovered = string.Equals(_hoveredHitKey, "row:" + dKey, StringComparison.Ordinal);
            if (selected) dc.FillRoundRect(new RoundRect(rowRect, 7f), activeTint);
            else if (hovered) dc.FillRoundRect(new RoundRect(rowRect, 7f), hoverTint);

            double uniq = GoalValue(g, false);
            double prevU = GoalValue(g, true);
            float midY = rowRect.Top + rowRect.Height * 0.5f;

            var nameL = GetText(engine, g.Label, 13f, FontWeight.Normal, false, nameMaxW, 1, true);
            nameL.Paint(dc, new Point(nameLeft, rowRect.Top + 7f), fgPaint);
            var subL = GetText(engine, g.Detail, 12f, FontWeight.Normal, false, nameMaxW, 1, true);
            subL.Paint(dc, new Point(nameLeft, rowRect.Top + 25f), mutedPaint);

            PaintRightLabel(dc, engine, FormatInt(uniq), uniqRight, midY, 13f, fgPaint, tabular: true);
            if (showTotal) PaintRightLabel(dc, engine, FormatInt(uniq * g.PerVisitor), totalRight, midY, 13f, fgPaint, tabular: true);
            PaintRightLabel(dc, engine, (uniq / visSafe * 100.0).ToString("0.00", CultureInfo.InvariantCulture) + "%", convRight, midY, 13f, fgPaint, tabular: true);
            if (showChange) PaintDeltaBadgeRight(dc, engine, tokens, PercentDelta(uniq, prevU), "count", false, changeRight, midY - 7f, 12f);

            ry += rowH;
        }

        return y + cardH;
    }

    // ----------------------------------------------------------------- Canvas Drawing Primitives

    private void PaintSortHeader(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens,
        string sortKey, string label, float anchorX, float midY, bool alignRight)
    {
        bool active = string.Equals(_tableSortKey, sortKey, StringComparison.Ordinal);
        bool hovered = string.Equals(_hoveredHitKey, "sort:" + sortKey, StringComparison.Ordinal);
        Color col = (active || hovered) ? tokens.Foreground : tokens.TextMuted;
        var lbl = GetText(engine, label, 12f, active ? FontWeight.Medium : FontWeight.Normal, false, 110f, 1, true);

        float iconW = 14f;
        float totalW = lbl.Width + iconW;
        float sx = alignRight ? anchorX - totalW : anchorX;
        var hitRect = new Rect(sx - 4f, midY - 14f, totalW + 8f, 28f);
        _sortColHits.Add(new SortColHit(sortKey, hitRect));

        lbl.Paint(dc, new Point(sx, midY - lbl.Height * 0.5f), new Paint(col));
        if (active || hovered)
        {
            var arrowDoc = active && _tableSortAsc ? ArcIcons.ArrowUp : ArcIcons.ArrowDown;
            DrawCachedIcon(dc, arrowDoc, new Rect(sx + lbl.Width + 3f, midY - 5.5f, 11f, 11f), col);
        }
    }

    private void PaintRightLabel(DrawingContext dc, TextEngine engine, string text, float rightX, float midY, float fontSize, Paint paint, bool tabular = false)
    {
        var l = GetText(engine, text, fontSize, FontWeight.Normal, tabular, 110f, 1, true);
        l.Paint(dc, new Point(rightX - l.Width, midY - l.Height * 0.5f), paint);
    }

    private void PaintDeltaBadge(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens,
        double delta, string unit, bool lowerIsBetter, float x, float y, float fontSize)
    {
        bool isFlat = Math.Abs(delta) < 0.05;
        bool isGood = !isFlat && (lowerIsBetter ? delta < 0 : delta > 0);
        Color col = isFlat ? tokens.TextMuted : (isGood ? tokens.Success : tokens.Danger);
        bool up = delta >= 0;

        PaintMiniTrendArrow(dc, x + 1f, y + fontSize * 0.5f, up, col);
        string text = FormatDeltaText(delta, unit);
        var lbl = GetText(engine, text, fontSize, FontWeight.Medium, true, 90f, 1, true);
        lbl.Paint(dc, new Point(x + 12f, y), new Paint(col));
    }

    private void PaintDeltaBadgeRight(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens,
        double delta, string unit, bool lowerIsBetter, float rightX, float y, float fontSize)
    {
        string text = FormatDeltaText(delta, unit);
        var lbl = GetText(engine, text, fontSize, FontWeight.Medium, true, 80f, 1, true);
        PaintDeltaBadge(dc, engine, tokens, delta, unit, lowerIsBetter, rightX - lbl.Width - 12f, y, fontSize);
    }

    private static void PaintMiniTrendArrow(DrawingContext dc, float x, float midY, bool up, Color col)
    {
        if (up)
        {
            // Diagonal up-right arrow
            dc.DrawLine(new Point(x + 1f, midY + 3f), new Point(x + 7.5f, midY - 3f), col, s_arrowStroke);
            dc.DrawLine(new Point(x + 3.5f, midY - 3f), new Point(x + 7.5f, midY - 3f), col, s_arrowStroke);
            dc.DrawLine(new Point(x + 7.5f, midY - 3f), new Point(x + 7.5f, midY + 1f), col, s_arrowStroke);
        }
        else
        {
            // Diagonal down-right arrow
            dc.DrawLine(new Point(x + 1f, midY - 3f), new Point(x + 7.5f, midY + 3f), col, s_arrowStroke);
            dc.DrawLine(new Point(x + 3.5f, midY + 3f), new Point(x + 7.5f, midY + 3f), col, s_arrowStroke);
            dc.DrawLine(new Point(x + 7.5f, midY - 1f), new Point(x + 7.5f, midY + 3f), col, s_arrowStroke);
        }
    }

    private void PaintRowLogo(DrawingContext dc, string logoId, Rect target, ArcDesignTokens tokens)
    {
        if (logoId == "direct")
        {
            DrawCachedIcon(dc, ArcIcons.ArrowUpRight, target, tokens.TextMuted);
            return;
        }
        if (logoId == "web")
        {
            DrawCachedIcon(dc, ArcIcons.Globe, target, tokens.TextMuted);
            return;
        }
        if (s_brandLogos.TryGetValue(logoId, out var spec))
        {
            var doc = GetBrandSvg(logoId);
            Color col = spec.BrandColor ?? tokens.Foreground;
            DrawCachedIcon(dc, doc, target, col);
        }
    }

    private void DrawCachedIcon(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (target.Width <= 0.5f || target.Height <= 0.5f) return;
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new IconCacheKey(doc, PackColor(color), sizeTenths);
        if (!_iconCache.TryGetValue(key, out var list))
        {
            if (_iconCache.Count > 256) _iconCache.Clear();
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _iconCache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    private Paint GetAreaPaint(Color baseColor, double topAlpha, float topY, float bottomY)
    {
        if (_areaPaintCache.Count > 64) _areaPaintCache.Clear();
        int alphaStep = Math.Clamp((int)Math.Round(topAlpha * 64.0), 0, 64);
        int topPx = (int)MathF.Round(topY);
        int botPx = (int)MathF.Round(bottomY);
        var key = new AreaPaintKey(PackColor(baseColor), alphaStep, topPx, botPx);
        if (!_areaPaintCache.TryGetValue(key, out var paint))
        {
            double qa = alphaStep / 64.0;
            var brush = new LinearGradientBrush(
                new Point(0f, topPx),
                new Point(0f, MathF.Max(topPx + 1f, botPx)),
                [
                    new GradientStop(0.0f, Oklch.WithAlpha(baseColor, qa)),
                    new GradientStop(0.85f, Oklch.WithAlpha(baseColor, qa * 0.25)),
                    new GradientStop(1.0f, Oklch.WithAlpha(baseColor, 0.0)),
                ]);
            paint = new Paint(brush);
            _areaPaintCache[key] = paint;
        }
        return paint;
    }

    private static VectorPath? BuildMonotoneLinePath(Point[] pts)
    {
        if (pts.Length < 2) return null;
        var pb = new PathBuilder();
        AppendMonotoneCubic(pb, pts);
        return pb.ToPath();
    }

    private static VectorPath? BuildMonotoneAreaPath(Point[] pts, float baselineY)
    {
        if (pts.Length < 2) return null;
        var pb = new PathBuilder();
        AppendMonotoneCubic(pb, pts);
        pb.LineTo(pts[^1].X, baselineY);
        pb.LineTo(pts[0].X, baselineY);
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>Fritsch-Carlson monotone cubic spline matching official <c>eL</c> in metrics-dashboard.</summary>
    private static void AppendMonotoneCubic(PathBuilder pb, Point[] pts)
    {
        int n = pts.Length;
        pb.MoveTo(pts[0]);
        if (n < 3)
        {
            for (int i = 1; i < n; i++) pb.LineTo(pts[i]);
            return;
        }

        var d = new float[n - 1];
        for (int i = 0; i < n - 1; i++)
        {
            float dx = pts[i + 1].X - pts[i].X;
            d[i] = MathF.Abs(dx) > 1e-5f ? (pts[i + 1].Y - pts[i].Y) / dx : 0f;
        }

        var m = new float[n];
        m[0] = d[0];
        m[n - 1] = d[n - 2];
        for (int i = 1; i < n - 1; i++)
        {
            float s0 = d[i - 1];
            float s1 = d[i];
            m[i] = s0 * s1 <= 0f ? 0f : (2f * s0 * s1) / (s0 + s1);
        }

        for (int i = 0; i < n - 1; i++)
        {
            float x0 = pts[i].X, y0 = pts[i].Y;
            float x1 = pts[i + 1].X, y1 = pts[i + 1].Y;
            float dx3 = (x1 - x0) / 3f;
            pb.CubicTo(
                new Point(x0 + dx3, y0 + m[i] * dx3),
                new Point(x1 - dx3, y1 - m[i + 1] * dx3),
                new Point(x1, y1));
        }
    }

    // ----------------------------------------------------------------- Pointer & Keyboard Handlers (Zero Root Rebuilds)

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToLocalPoint(e.Position, out var pt)) return;

        if (_brushing && _hasPlotRect)
        {
            int idx = PlotXToIndex(pt.X);
            if (_hoveredPointIndex != idx || _brushTo != idx)
            {
                _hoveredPointIndex = idx;
                _brushTo = idx;
                _hasBrushSelection = _brushFrom != _brushTo;
                InvalidateSurfacePaint();
            }
            return;
        }

        // Hover scrubbing inside plot area
        if (_hasPlotRect && _plotRect.Contains(pt) && _curSeries.Length > 0)
        {
            int idx = PlotXToIndex(pt.X);
            bool changed = _hoveredPointIndex != idx || _hoveredHitKey is not null;
            _hoveredPointIndex = idx;
            _hoveredHitKey = null;
            _surfaceRef.Current?.SetStyleOverride("cursor", "crosshair");
            if (changed) InvalidateSurfacePaint();
            return;
        }

        bool clearedHoverPt = false;
        if (_hoveredPointIndex is not null && !_hasBrushSelection)
        {
            _hoveredPointIndex = null;
            clearedHoverPt = true;
        }

        string? hitKey = HitTestInteractiveKey(pt, out string cursor);
        if (!string.Equals(hitKey, _hoveredHitKey, StringComparison.Ordinal) || clearedHoverPt)
        {
            _hoveredHitKey = hitKey;
            _surfaceRef.Current?.SetStyleOverride("cursor", cursor);
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerLeave()
    {
        if (_brushing) return;
        bool changed = false;
        if (_hoveredPointIndex is not null && !_hasBrushSelection)
        {
            _hoveredPointIndex = null;
            changed = true;
        }
        if (_hoveredHitKey is not null)
        {
            _hoveredHitKey = null;
            changed = true;
        }
        if (changed)
        {
            _surfaceRef.Current?.SetStyleOverride("cursor", "default");
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        BlockFocusModality.MarkPointer();
        if (!TryToLocalPoint(e.Position, out var pt)) return;

        // Close any open header/toolbar popovers when clicking canvas
        CloseAllPopovers();

        // 1. Plot area -> start brush selection / inspect day
        if (_hasPlotRect && _plotRect.Contains(pt) && _curSeries.Length > 0)
        {
            int idx = PlotXToIndex(pt.X);
            _brushing = true;
            _brushFrom = idx;
            _brushTo = idx;
            _hasBrushSelection = false;
            _hoveredPointIndex = idx;
            InvalidateSurfacePaint();
            return;
        }

        // 2. KPI metric tabs
        for (int i = 0; i < _kpiHits.Count; i++)
        {
            if (_kpiHits[i].Bounds.Contains(pt))
            {
                SelectMetric(_kpiHits[i].MetricKey);
                return;
            }
        }

        // 3. Compare toggle switch
        if (_hasCompareToggleRect && _compareToggleRect.Contains(pt))
        {
            SetCompare(!_compare);
            return;
        }

        // 4. Reset zoom pill
        if (_hasResetZoomRect && _resetZoomRect.Contains(pt))
        {
            ResetZoom();
            return;
        }

        // 5. Breakdown card / table sub-tabs
        for (int i = 0; i < _cardTabHits.Count; i++)
        {
            if (_cardTabHits[i].Bounds.Contains(pt))
            {
                SetGroupTab(_cardTabHits[i].GroupId, _cardTabHits[i].Dim);
                return;
            }
        }

        // 6. View all footer links
        for (int i = 0; i < _viewAllHits.Count; i++)
        {
            if (_viewAllHits[i].Bounds.Contains(pt))
            {
                Navigate(_viewAllHits[i].GroupId);
                return;
            }
        }

        // 7. Sortable table column headers
        for (int i = 0; i < _sortColHits.Count; i++)
        {
            if (_sortColHits[i].Bounds.Contains(pt))
            {
                SetSort(_sortColHits[i].SortKey);
                return;
            }
        }

        // 8. Breakdown / table / goal rows -> open floating Detail Drawer
        for (int i = 0; i < _rowHits.Count; i++)
        {
            var r = _rowHits[i];
            if (r.Bounds.Contains(pt))
            {
                if (r.Kind == "goal") OpenGoalDetail(r.Id);
                else if (r.Dim is not null) OpenRowDetail(r.Dim, r.Id);
                return;
            }
        }

        // Clicking empty space closes open detail drawer
        if (_detail is not null)
        {
            CloseDetail();
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (!_brushing) return;
        _brushing = false;
        if (_hasBrushSelection && Math.Abs(_brushTo - _brushFrom) >= 2)
        {
            int from = _brushFrom;
            int to = _brushTo;
            _hasBrushSelection = false;
            ZoomRange(from, to);
        }
        else
        {
            _hasBrushSelection = false;
            InvalidateSurfacePaint();
        }
    }

    private void CancelBrush()
    {
        if (!_brushing && !_hasBrushSelection) return;
        _brushing = false;
        _hasBrushSelection = false;
        InvalidateSurfacePaint();
    }

    private void HandleKeyDown(KeyEvent e)
    {
        BlockFocusModality.MarkKeyboard();
        int last = _curSeries.Length - 1;

        if (e.Key == "Enter" && _hasBrushSelection && Math.Abs(_brushTo - _brushFrom) >= 2)
        {
            e.PreventDefault();
            int from = _brushFrom;
            int to = _brushTo;
            _hasBrushSelection = false;
            ZoomRange(from, to);
            return;
        }

        if (e.Key == "Escape")
        {
            if (_hasBrushSelection || _hoveredPointIndex is not null)
            {
                e.PreventDefault();
                _hasBrushSelection = false;
                _hoveredPointIndex = null;
                InvalidateSurfacePaint();
                return;
            }
            if (_detail is not null)
            {
                e.PreventDefault();
                CloseDetail();
                return;
            }
        }

        if (ActivePage == "overview" && last >= 0 && e.Key is "ArrowLeft" or "ArrowRight" or "Home" or "End")
        {
            e.PreventDefault();
            int cur = _hoveredPointIndex ?? last;
            int next = e.Key switch
            {
                "Home" => 0,
                "End" => last,
                "ArrowRight" => Math.Min(last, cur + 1),
                _ => Math.Max(0, cur - 1),
            };
            bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
            if (shift)
            {
                if (!_hasBrushSelection) _brushFrom = cur;
                _brushTo = next;
                _hasBrushSelection = _brushFrom != _brushTo;
            }
            else
            {
                _hasBrushSelection = false;
            }
            _hoveredPointIndex = next;
            InvalidateSurfacePaint();
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        _surfaceFocused = true;
        InvalidateSurfacePaint();
    }

    private void HandleBlur(FocusEvent e)
    {
        _surfaceFocused = false;
        _hoveredPointIndex = null;
        _hasBrushSelection = false;
        InvalidateSurfacePaint();
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _iconCache.Clear();
        _areaPaintCache.Clear();
        InvalidateSurfacePaint();
        BumpAllLeaves();
    }

    private int PlotXToIndex(float localX)
    {
        int n = _curSeries.Length;
        if (n <= 1 || _plotRect.Width <= 1f) return 0;
        float frac = Math.Clamp((localX - _plotRect.Left) / _plotRect.Width, 0f, 1f);
        return (int)MathF.Round(frac * (n - 1));
    }

    private string? HitTestInteractiveKey(Point pt, out string cursor)
    {
        for (int i = 0; i < _kpiHits.Count; i++)
        {
            if (_kpiHits[i].Bounds.Contains(pt)) { cursor = "pointer"; return "kpi:" + _kpiHits[i].MetricKey; }
        }
        if (_hasCompareToggleRect && _compareToggleRect.Contains(pt)) { cursor = "pointer"; return "compare-toggle"; }
        if (_hasResetZoomRect && _resetZoomRect.Contains(pt)) { cursor = "pointer"; return "reset-zoom"; }
        for (int i = 0; i < _cardTabHits.Count; i++)
        {
            if (_cardTabHits[i].Bounds.Contains(pt)) { cursor = "pointer"; return "tab:" + _cardTabHits[i].GroupId + ":" + _cardTabHits[i].Dim; }
        }
        for (int i = 0; i < _viewAllHits.Count; i++)
        {
            if (_viewAllHits[i].Bounds.Contains(pt)) { cursor = "pointer"; return "viewall:" + _viewAllHits[i].GroupId; }
        }
        for (int i = 0; i < _sortColHits.Count; i++)
        {
            if (_sortColHits[i].Bounds.Contains(pt)) { cursor = "pointer"; return "sort:" + _sortColHits[i].SortKey; }
        }
        for (int i = 0; i < _rowHits.Count; i++)
        {
            if (_rowHits[i].Bounds.Contains(pt)) { cursor = "pointer"; return "row:" + _rowHits[i].DetailKey; }
        }
        cursor = "default";
        return null;
    }

    private bool TryToLocalPoint(Point clientPos, out Point localPos)
    {
        if (_surfaceRef.Current is not { } surfEl)
        {
            localPos = default;
            return false;
        }
        var rect = surfEl.BoundingRect;
        if (!rect.IsFinite) rect = surfEl.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            localPos = default;
            return false;
        }
        localPos = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private void CloseAllPopovers()
    {
        bool sChanged = _siteMenuOpen || _accountMenuOpen;
        bool hChanged = _rangeMenuOpen;
        bool tChanged = _filterPopOpen;
        _siteMenuOpen = false;
        _accountMenuOpen = false;
        _rangeMenuOpen = false;
        _filterPopOpen = false;
        if (sChanged) BumpSidebar();
        if (hChanged) BumpHeader();
        if (tChanged) BumpToolbar();
    }

    private void LeaveSavedViewIfActive()
    {
        if (_navId.StartsWith("view-", StringComparison.Ordinal))
        {
            _navId = "overview";
        }
    }

    private void BumpSidebar() => _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    private void BumpHeader() => _headerVersion.Value = _headerVersion.Peek() + 1;
    private void BumpToolbar() => _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
    private void BumpDetail() => _detailVersion.Value = _detailVersion.Peek() + 1;

    private void BumpAllLeaves()
    {
        BumpSidebar();
        BumpHeader();
        BumpToolbar();
        BumpDetail();
    }

    private void InvalidateSurfacePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateSurfaceLayout()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
            dse.InvalidatePaint();
        }
    }

    // ----------------------------------------------------------------- Cached TextLayout & Helper Queries

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
    }

    private TextLayout GetText(TextEngine engine, string text, float fontSize, FontWeight weight, bool tabular, float maxWidth, int maxLines, bool ellipsis)
    {
        int widthBucket = Math.Max(20, ((int)MathF.Ceiling(maxWidth) + 7) & ~7);
        var key = new TextCacheKey(text, (int)MathF.Round(fontSize * 10f), weight.GetHashCode(), tabular, widthBucket, maxLines, ellipsis);
        if (_textCache.TryGetValue(key, out var cached)) return cached;
        if (_textCache.Count > 1024) _textCache.Clear();

        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : null,
            },
            MaxLines = maxLines,
            WhiteSpace = ellipsis ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = ellipsis ? "\u2026" : null,
        };
        var layout = engine.CreateLayout(text, para, widthBucket);
        _textCache[key] = layout;
        return layout;
    }

    private List<MetricsComputedRow> GetFilteredSortedTableRows(string dim)
    {
        var all = GetRows(dim);
        string q = _tableSearch.Trim();
        var filtered = new List<MetricsComputedRow>(all.Count);
        for (int i = 0; i < all.Count; i++)
        {
            if (q.Length == 0 || all[i].Label.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                filtered.Add(all[i]);
            }
        }

        string sortKey = _tableSortKey;
        bool asc = _tableSortAsc;
        filtered.Sort((a, b) =>
        {
            int cmp = sortKey switch
            {
                "label" => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase),
                "change" => PercentDelta(a.Visitors, a.Previous).CompareTo(PercentDelta(b.Visitors, b.Previous)),
                "pageviews" => a.Pageviews.CompareTo(b.Pageviews),
                "bounce" => a.Bounce.CompareTo(b.Bounce),
                "duration" => a.Duration.CompareTo(b.Duration),
                "signups" => a.Signups.CompareTo(b.Signups),
                _ => a.Visitors.CompareTo(b.Visitors),
            };
            return asc ? cmp : -cmp;
        });

        return filtered;
    }

    private string CurrentPageTitle()
    {
        var sv = FindSavedView(_navId);
        if (sv is not null) return sv.Label;
        return _navId switch
        {
            "pages" => "Pages",
            "sources" => "Sources",
            "locations" => "Locations",
            "devices" => "Devices",
            "goals" => "Goals",
            _ => "Overview",
        };
    }

    private string CurrentRangeLabel()
    {
        if (_rangeKey == "custom") return FormatRange(_currentSpan);
        for (int i = 0; i < AllRangePresets.Count; i++)
        {
            if (string.Equals(AllRangePresets[i].Key, _rangeKey, StringComparison.Ordinal))
                return AllRangePresets[i].Label;
        }
        return "Last 30 days";
    }

    private MetricsSavedView? FindSavedView(string id)
    {
        for (int i = 0; i < _savedViews.Count; i++)
        {
            if (string.Equals(_savedViews[i].Id, id, StringComparison.Ordinal)) return _savedViews[i];
        }
        return null;
    }

    private static MetricsSite? FindSite(string id)
    {
        for (int i = 0; i < DefaultSites.Count; i++)
        {
            if (string.Equals(DefaultSites[i].Id, id, StringComparison.Ordinal)) return DefaultSites[i];
        }
        return null;
    }

    private static MetricsMetricSpec? FindMetric(string key)
    {
        for (int i = 0; i < AllMetrics.Count; i++)
        {
            if (string.Equals(AllMetrics[i].Key, key, StringComparison.Ordinal)) return AllMetrics[i];
        }
        return null;
    }

    private static BreakdownGroup? FindGroup(string id)
    {
        for (int i = 0; i < s_groups.Length; i++)
        {
            if (string.Equals(s_groups[i].Id, id, StringComparison.Ordinal)) return s_groups[i];
        }
        return null;
    }

    private static BreakdownTab? FindTab(BreakdownGroup group, string dim)
    {
        for (int i = 0; i < group.Tabs.Count; i++)
        {
            if (string.Equals(group.Tabs[i].Dim, dim, StringComparison.Ordinal)) return group.Tabs[i];
        }
        return null;
    }

    private static MetricsDimensionItem[] GetCatalog(string siteId, string dim) => dim switch
    {
        "page" => s_pagesBySite.GetValueOrDefault(siteId, s_pagesBySite["web"]),
        "entry" => s_entriesBySite.GetValueOrDefault(siteId, s_entriesBySite["web"]),
        "source" => s_sources,
        "campaign" => s_campaigns,
        "country" => s_countries,
        "city" => s_cities,
        "device" => s_devices,
        "browser" => s_browsers,
        "os" => s_os,
        _ => Array.Empty<MetricsDimensionItem>(),
    };

    private static MetricsDimensionItem? FindCatalogItem(string siteId, string dim, string id)
    {
        var list = GetCatalog(siteId, dim);
        for (int i = 0; i < list.Length; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal)) return list[i];
        }
        return null;
    }

    private static bool CatalogContains(string siteId, string dim, string id) => FindCatalogItem(siteId, dim, id) is not null;

    private static string DimLabel(string dim) => s_dimLabels.GetValueOrDefault(dim, dim);

    private static string? DetailKeyOf(MetricsDetailSelection? d)
        => d is null ? null : (d.Kind == "goal" ? "goal:" + d.Id : d.Dim + ":" + d.Id);

    private static SvgDocument GetBrandSvg(string id)
    {
        if (s_brandSvgCache.TryGetValue(id, out var doc)) return doc;
        string path = s_brandLogos.TryGetValue(id, out var spec) ? spec.PathData : "";
        doc = SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"currentColor\">" +
            "<path d=\"" + path + "\"/></svg>");
        s_brandSvgCache[id] = doc;
        return doc;
    }

    private static Node BuildBrandGlyphNode(string? logoId, string sizeClass = "size-3.5 shrink-0")
    {
        if (string.IsNullOrEmpty(logoId)) return new Span();
        if (logoId == "direct") return BlockParts.Glyph(ArcIcons.ArrowUpRight, sizeClass + " text-muted");
        if (logoId == "web") return BlockParts.Glyph(ArcIcons.Globe, sizeClass + " text-muted");
        if (s_brandLogos.TryGetValue(logoId, out var spec))
        {
            var svg = new AwAUI.UI.Svg(GetBrandSvg(logoId)) { Class = sizeClass };
            svg.Attributes["aria-hidden"] = "true";
            if (spec.BrandColor is { } c)
            {
                svg.Style = "color: " + Oklch.ToCssHex(c);
            }
            return svg;
        }
        return new Span();
    }

    private static Color ResolveSiteToneColor(string tone, bool isDark)
    {
        double l = isDark ? 0.72 : 0.54;
        double c = isDark ? 0.14 : 0.15;
        double h = tone switch
        {
            "violet" => 285.0,
            "sky" => 232.0,
            "amber" => 72.0,
            _ => 240.0,
        };
        return Oklch.ToColor(l, c, h);
    }

    // ---- Deterministic Hash, Math & Invariant Formatting ----

    public static DateTime DateAtIndex(int index) => ReferenceDate.AddDays(-(199 - index));

    public static int IndexOfDate(int year, int month, int day)
    {
        var dt = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc);
        return 199 - (int)Math.Round((ReferenceDate - dt).TotalDays);
    }

    private static uint Fnv1a(string input)
    {
        uint hash = 0x811c9dc5u;
        for (int i = 0; i < input.Length; i++)
        {
            hash = unchecked((hash ^ input[i]) * 0x1000193u);
        }
        return hash;
    }

    private static double HashUnit(string input) => (Fnv1a(input) % 10000u) / 10000.0;

    private static double Harmonic(int x, double phase)
        => 0.5 * Math.Sin(0.9 * x + phase) + 0.35 * Math.Sin(0.23 * x + 2.0 * phase) + 0.15 * Math.Sin(2.1 * x + 3.0 * phase);

    private static double PercentDelta(double cur, double prev) => prev > 0.0 ? (cur - prev) / prev * 100.0 : 0.0;

    public static string FormatShortDate(DateTime dt)
        => s_months[dt.Month - 1] + " " + dt.Day.ToString(CultureInfo.InvariantCulture);

    public static string FormatTooltipDate(DateTime dt)
        => s_shortWeekdays[(int)dt.DayOfWeek] + ", " + FormatShortDate(dt);

    public static string FormatRange(MetricsDateSpan span)
        => FormatShortDate(DateAtIndex(span.Start)) + " to " + FormatShortDate(DateAtIndex(span.End));

    public static string FormatDuration(double seconds)
    {
        int s = Math.Max(0, (int)Math.Round(seconds));
        if (s < 60) return s.ToString(CultureInfo.InvariantCulture) + "s";
        int m = s / 60;
        int rem = s % 60;
        return m.ToString(CultureInfo.InvariantCulture) + "m " + rem.ToString("00", CultureInfo.InvariantCulture) + "s";
    }

    public static string FormatInt(double value)
        => ((long)Math.Round(value)).ToString("#,##0", CultureInfo.InvariantCulture);

    public static string FormatMetricValue(MetricsMetricSpec metric, double value) => metric.Unit switch
    {
        "percent" => value.ToString("0.0", CultureInfo.InvariantCulture) + "%",
        "seconds" => FormatDuration(value),
        _ => FormatInt(value),
    };

    private static string FormatYAxisTick(MetricsMetricSpec metric, double value)
    {
        if (metric.Unit == "percent") return value.ToString("0", CultureInfo.InvariantCulture) + "%";
        if (metric.Unit == "seconds") return FormatDuration(value);
        double abs = Math.Abs(value);
        if (abs >= 1_000_000) return (value / 1_000_000.0).ToString("0.#", CultureInfo.InvariantCulture) + "M";
        if (abs >= 1_000) return (value / 1_000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
        return ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture);
    }

    private static string FormatDeltaText(double delta, string unit)
        => unit == "percent"
            ? Math.Abs(delta).ToString("0.0", CultureInfo.InvariantCulture) + " pts"
            : Math.Abs(delta).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string FormatSharePct(double share)
        => (share * 100.0).ToString(share < 0.1 ? "0.0" : "0", CultureInfo.InvariantCulture) + "%";

    private static string CsvEscape(string s)
        => s.IndexOfAny(s_csvChars) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    private static uint PackColor(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    private static double[] ComputeRealtimeBars(string siteId, int baseCount)
    {
        double phase = siteId == "web" ? 1.3 : siteId == "docs" ? 2.1 : 3.7;
        var bars = new double[30];
        for (int i = 0; i < 29; i++)
        {
            bars[i] = Math.Max(1.0, baseCount * (0.62 + 0.16 * Math.Sin(0.55 * i + phase) + 0.09 * Math.Sin(1.9 * i + 2.0 * phase) + 0.006 * i));
        }
        bars[29] = 0.66 * baseCount;
        return bars;
    }

    // ----------------------------------------------------------------- Isolated Leaf Components

    /// <summary>Left sidebar: Halden site switcher, primary nav, saved views, realtime pulse widget, and Chloe Nguyen account footer.</summary>
    private sealed partial class SidebarLeaf : Component
    {
        public MetricsDashboard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            var site = FindSite(o._siteId) ?? DefaultSites[0];
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            Color toneColor = ResolveSiteToneColor(site.Tone, isDark);
            string toneHex = Oklch.ToCssHex(toneColor);

            // Site switcher trigger
            var siteMark = new Div
            {
                Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] font-semibold text-xs",
                Style = "background: " + Oklch.ToCssHex(Oklch.WithAlpha(toneColor, isDark ? 0.22 : 0.14)) + "; color: " + toneHex,
                Children = [new UIText("H")],
            };

            var siteBtn = new UIButton
            {
                Class = "flex w-full items-center gap-2.5 rounded-[8px] px-2 py-1.5 text-left hover:bg-surface-muted/70 cursor-pointer outline-none",
                AriaLabel = "Switch site",
                OnClick = _ =>
                {
                    o._siteMenuOpen = !o._siteMenuOpen;
                    o._accountMenuOpen = false;
                    o.BumpSidebar();
                },
                Children =
                [
                    siteMark,
                    new Div
                    {
                        Class = "flex flex-1 min-w-0 flex-col",
                        Children =
                        [
                            new Span { Class = "text-[13px] font-semibold text-foreground truncate leading-tight", Children = [new UIText(site.Name)] },
                            new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText(site.Detail)] },
                        ],
                    },
                    BlockParts.Glyph(ArcIcons.ChevronsUpDown, "size-3.5 shrink-0 text-muted"),
                ],
            };
            siteBtn.Attributes["type"] = "button";
            siteBtn.Attributes["data-slot"] = "arc-metrics-site-trigger";

            var siteWrapChildren = new NodeList { siteBtn };
            if (o._siteMenuOpen)
            {
                var optNodes = new NodeList();
                for (int i = 0; i < DefaultSites.Count; i++)
                {
                    var s = DefaultSites[i];
                    string sid = s.Id;
                    bool on = string.Equals(sid, o._siteId, StringComparison.Ordinal);
                    Color sc = ResolveSiteToneColor(s.Tone, isDark);
                    var opt = new UIButton
                    {
                        Class = on
                            ? "flex w-full items-center gap-2 rounded-[7px] bg-surface-muted px-2 py-1.5 text-left text-xs text-foreground cursor-pointer"
                            : "flex w-full items-center gap-2 rounded-[7px] px-2 py-1.5 text-left text-xs text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer",
                        OnClick = _ => o.SelectSite(sid),
                        Children =
                        [
                            new Span
                            {
                                Class = "size-2 shrink-0 rounded-pill",
                                Style = "background: " + Oklch.ToCssHex(sc),
                            },
                            new Div
                            {
                                Class = "flex flex-1 min-w-0 flex-col",
                                Children =
                                [
                                    new Span { Class = "font-medium truncate", Children = [new UIText(s.Name)] },
                                    new Span { Class = "text-[10.5px] text-muted truncate", Children = [new UIText(s.Detail)] },
                                ],
                            },
                            on ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-foreground") : new Span(),
                        ],
                    };
                    opt.Attributes["type"] = "button";
                    opt.Attributes["data-site"] = sid;
                    optNodes.Add(opt);
                }

                var menu = new Div
                {
                    Class = "absolute left-2 right-2 top-full mt-1 z-30 flex flex-col gap-0.5 rounded-[10px] border border-border bg-surface-raised p-1 shadow-floating",
                    Children = optNodes,
                };
                menu.Attributes["data-slot"] = "arc-metrics-site-menu";
                siteWrapChildren.Add(menu);
            }

            var siteHeader = new Div
            {
                Class = "relative px-2 py-2.5 border-b border-border-subtle",
                Children = siteWrapChildren,
            };

            // Primary Navigation (6 items)
            var navList = new Div
            {
                Class = "flex flex-col gap-0.5 px-2 py-2",
                Children =
                [
                    BuildNavItem("overview", "Overview", ArcIcons.LayoutGrid, o._navId == "overview", null, () => o.Navigate("overview")),
                    BuildNavItem("pages", "Pages", ArcIcons.FileText, o._navId == "pages", null, () => o.Navigate("pages")),
                    BuildNavItem("sources", "Sources", ArcIcons.Link2, o._navId == "sources", null, () => o.Navigate("sources")),
                    BuildNavItem("locations", "Locations", ArcIcons.Globe, o._navId == "locations", null, () => o.Navigate("locations")),
                    BuildNavItem("devices", "Devices", ArcIcons.Monitor, o._navId == "devices", null, () => o.Navigate("devices")),
                    BuildNavItem("goals", "Goals", ArcIcons.CircleDot, o._navId == "goals", AllGoals.Count.ToString(CultureInfo.InvariantCulture), () => o.Navigate("goals")),
                ],
            };

            // Saved Views Section
            var saveBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-[6px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                AriaLabel = "Save current view",
                OnClick = _ => o.SaveCurrentView(),
                Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5")],
            };
            saveBtn.Attributes["type"] = "button";
            saveBtn.Attributes["data-slot"] = "arc-metrics-save-view";

            var viewNodes = new NodeList();
            for (int i = 0; i < o._savedViews.Count; i++)
            {
                var sv = o._savedViews[i];
                string svId = sv.Id;
                bool active = string.Equals(o._navId, svId, StringComparison.Ordinal);
                string meta = sv.Range == "custom" && sv.Custom is not null
                    ? FormatShortDate(DateAtIndex(sv.Custom.Start))
                    : sv.Range switch
                    {
                        "7d" => "7d",
                        "30d" => "30d",
                        "90d" => "90d",
                        "mtd" => "Nov",
                        "lastMonth" => "Oct",
                        _ => "",
                    };

                Node glyph = BuildSavedViewGlyph(sv);
                var rowBtn = new UIButton
                {
                    Class = active
                        ? "flex w-full h-8 items-center gap-2 rounded-[8px] bg-surface-muted px-2.5 text-left text-[13px] font-medium text-foreground cursor-pointer outline-none"
                        : "flex w-full h-8 items-center gap-2 rounded-[8px] px-2.5 text-left text-[13px] text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
                    OnClick = _ => o.Navigate(svId),
                    Children =
                    [
                        new Span { Class = "flex size-4 shrink-0 items-center justify-center text-muted", Children = [glyph] },
                        new Span { Class = "flex-1 min-w-0 truncate", Children = [new UIText(sv.Label)] },
                        new Span { Class = "shrink-0 text-[11px] text-muted tabular-nums", Children = [new UIText(meta)] },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["data-slot"] = "arc-metrics-saved-view";
                rowBtn.Attributes["data-view"] = svId;
                if (active) rowBtn.Attributes["aria-current"] = "page";
                viewNodes.Add(rowBtn);
            }

            var savedSection = new Div
            {
                Class = "flex flex-1 min-h-0 flex-col gap-1 px-2 pt-1 pb-2 overflow-y-auto",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between px-2 py-1",
                        Children =
                        [
                            new Span { Class = "text-[11px] font-medium uppercase tracking-wider text-muted", Children = [new UIText("Saved views")] },
                            saveBtn,
                        ],
                    },
                    new Div { Class = "flex flex-col gap-0.5", Children = viewNodes },
                ],
            };

            // Realtime "Online now" Widget (static 30-bar pulse, ZERO idle timers!)
            var tokens = ArcThemeManager.PeekTokens();
            string rtBarDimHex = Oklch.ToCssHex(Oklch.WithAlpha(tokens.Series1, isDark ? 0.36 : 0.30));
            string rtBarLastHex = Oklch.ToCssHex(tokens.Series1);
            double[] rtBars = ComputeRealtimeBars(site.Id, site.RealtimeBase);
            double rtMax = 1.0;
            for (int i = 0; i < rtBars.Length; i++) if (rtBars[i] > rtMax) rtMax = rtBars[i];

            var barNodes = new NodeList();
            for (int i = 0; i < rtBars.Length; i++)
            {
                double barPx = Math.Clamp(rtBars[i] / rtMax, 0.08, 1.0) * 28.0;
                bool isLast = i == rtBars.Length - 1;
                barNodes.Add(new Div
                {
                    Class = "flex-1 rounded-t-[2px]",
                    Style = string.Format(
                        CultureInfo.InvariantCulture,
                        "height: {0:0.0}px; background: {1};",
                        barPx,
                        isLast ? rtBarLastHex : rtBarDimHex),
                });
            }

            var realtimeCard = new Div
            {
                Class = "mx-2 border-t border-border-subtle px-2 pt-3 pb-2.5 flex flex-col gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 text-[13px]",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Activity, "size-3.5 shrink-0 text-success"),
                            new Span { Class = "flex-1 text-secondary", Children = [new UIText("Online now")] },
                            new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText(site.RealtimeBase.ToString(CultureInfo.InvariantCulture))] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex h-7 items-end gap-[2px]",
                        Children = barNodes,
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between text-[11px] text-muted tabular-nums",
                        Children =
                        [
                            new Span { Children = [new UIText("30 min ago")] },
                            new Span { Children = [new UIText("Now")] },
                        ],
                    },
                ],
            };
            realtimeCard.Attributes["data-slot"] = "arc-metrics-realtime";

            // Account footer with Chloe Nguyen & settings menu
            var accountBtn = new UIButton
            {
                Class = "flex w-full items-center gap-2.5 rounded-[8px] px-2 py-1.5 text-left hover:bg-surface-muted/70 cursor-pointer outline-none",
                AriaLabel = "Account settings",
                OnClick = _ =>
                {
                    o._accountMenuOpen = !o._accountMenuOpen;
                    o._siteMenuOpen = false;
                    o.BumpSidebar();
                },
                Children =
                [
                    new Avatar { Name = "Chloe Nguyen", Size = ControlSize.Small, Class = "size-7 text-[11px]" },
                    new Div
                    {
                        Class = "flex flex-1 min-w-0 flex-col",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate leading-tight", Children = [new UIText("Chloe Nguyen")] },
                            new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText("chloe@halden.io")] },
                        ],
                    },
                ],
            };
            accountBtn.Attributes["type"] = "button";
            accountBtn.Attributes["data-slot"] = "arc-metrics-account-trigger";

            var acctChildren = new NodeList { accountBtn };
            if (o._accountMenuOpen)
            {
                var menu = new Div
                {
                    Class = "absolute left-2 right-2 bottom-full mb-1 z-30 flex flex-col gap-0.5 rounded-[10px] border border-border bg-surface-raised p-1 shadow-floating",
                    Children =
                    [
                        BuildAccountToggle("Weekly email report", ArcIcons.Mail, o._weeklyEmail, () => o.SetWeeklyEmail(!o._weeklyEmail), "weekly"),
                        BuildAccountToggle("Exclude internal traffic", ArcIcons.EyeOff, o._excludeInternal, () => o.SetExcludeInternal(!o._excludeInternal), "internal"),
                    ],
                };
                menu.Attributes["data-slot"] = "arc-metrics-account-menu";
                acctChildren.Add(menu);
            }

            var accountFooter = new Div
            {
                Class = "relative border-t border-border-subtle px-2 py-2",
                Children = acctChildren,
            };

            var aside = new Div
            {
                Class = "hidden md:flex w-[228px] shrink-0 flex-col border-r border-border bg-surface",
                Children = [siteHeader, navList, savedSection, realtimeCard, accountFooter],
            };
            aside.Attributes["data-slot"] = "arc-metrics-sidebar";
            return aside;
        }

        private static UIButton BuildNavItem(string id, string label, SvgDocument icon, bool active, string? badge, Action onClick)
        {
            var children = new NodeList
            {
                BlockParts.Glyph(icon, "size-3.5 shrink-0"),
                new Span { Class = "flex-1 truncate text-[13px]", Children = [new UIText(label)] },
            };
            if (!string.IsNullOrEmpty(badge))
            {
                children.Add(new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(badge)] });
            }

            var btn = new UIButton
            {
                Class = active
                    ? "flex w-full h-8 items-center gap-2.5 rounded-[8px] bg-surface-muted px-2.5 text-left font-medium text-foreground cursor-pointer outline-none"
                    : "flex w-full h-8 items-center gap-2.5 rounded-[8px] px-2.5 text-left text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-metrics-nav-item";
            btn.Attributes["data-nav"] = id;
            if (active) btn.Attributes["aria-current"] = "page";
            return btn;
        }

        private static UIButton BuildAccountToggle(string label, SvgDocument icon, bool isChecked, Action onClick, string key)
        {
            var btn = new UIButton
            {
                Class = "flex w-full items-center gap-2 rounded-[7px] px-2 py-1.5 text-left text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => onClick(),
                Children =
                [
                    BlockParts.Glyph(icon, "size-3.5 shrink-0 text-muted"),
                    new Span { Class = "flex-1 truncate", Children = [new UIText(label)] },
                    isChecked ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-foreground") : new Span { Class = "size-3.5 shrink-0" },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-setting"] = key;
            return btn;
        }

        private static Node BuildSavedViewGlyph(MetricsSavedView sv)
        {
            if (sv.Filters.Count > 0)
            {
                var f = sv.Filters[0];
                var item = FindCatalogItem(sv.Site, f.Dim, f.Id);
                if (item?.Logo is not null) return BuildBrandGlyphNode(item.Logo, "size-3.5 shrink-0");
                var doc = f.Dim switch
                {
                    "page" or "entry" => ArcIcons.FileText,
                    "country" or "city" => ArcIcons.Globe,
                    "source" or "campaign" => ArcIcons.Link2,
                    _ => ArcIcons.Monitor,
                };
                return BlockParts.Glyph(doc, "size-3.5 shrink-0");
            }
            return BlockParts.Glyph(ArcIcons.CalendarRange, "size-3.5 shrink-0");
        }
    }

    /// <summary>Top header bar with site breadcrumbs, page title, date range dropdown, CSV export button, and mobile nav bar.</summary>
    private sealed partial class HeaderLeaf : Component
    {
        public MetricsDashboard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            var site = FindSite(o._siteId) ?? DefaultSites[0];
            bool isSavedView = o.FindSavedView(o._navId) is not null;

            var crumbs = new NodeList
            {
                new Span { Class = "text-xs text-muted truncate", Children = [new UIText(site.Name)] },
            };
            if (isSavedView)
            {
                crumbs.Add(new Span { Class = "text-xs text-muted", Children = [new UIText("/")] });
                crumbs.Add(new Span { Class = "text-xs text-muted", Children = [new UIText("Saved views")] });
            }

            var leftCol = new Div
            {
                Class = "flex flex-col min-w-0",
                Children =
                [
                    new Div { Class = "flex items-center gap-1.5 min-w-0", Children = crumbs },
                    new Span { Class = "text-sm font-semibold text-foreground truncate leading-snug", Children = [new UIText(o.CurrentPageTitle())] },
                ],
            };

            // Date range dropdown trigger + floating menu
            var rangeTrigger = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-surface-raised px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none",
                AriaLabel = "Select date range",
                OnClick = _ =>
                {
                    o._rangeMenuOpen = !o._rangeMenuOpen;
                    o._filterPopOpen = false;
                    o.BumpHeader();
                    o.BumpToolbar();
                },
                Children =
                [
                    BlockParts.Glyph(ArcIcons.CalendarDays, "size-3.5 text-muted"),
                    new Span { Class = "whitespace-nowrap tabular-nums", Children = [new UIText(o.CurrentRangeLabel())] },
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted"),
                ],
            };
            rangeTrigger.Attributes["type"] = "button";
            rangeTrigger.Attributes["data-slot"] = "arc-metrics-range-trigger";

            var rangeChildren = new NodeList { rangeTrigger };
            if (o._rangeMenuOpen)
            {
                var items = new NodeList();
                for (int i = 0; i < AllRangePresets.Count; i++)
                {
                    var p = AllRangePresets[i];
                    string key = p.Key;
                    bool on = string.Equals(o._rangeKey, key, StringComparison.Ordinal);
                    var itemBtn = new UIButton
                    {
                        Class = on
                            ? "flex w-full items-center gap-2 rounded-[7px] bg-surface-muted px-2.5 py-1.5 text-left text-xs font-medium text-foreground cursor-pointer"
                            : "flex w-full items-center gap-2 rounded-[7px] px-2.5 py-1.5 text-left text-xs text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer",
                        OnClick = _ => o.SelectRange(key),
                        Children =
                        [
                            new Span
                            {
                                Class = "flex size-3.5 shrink-0 items-center justify-center",
                                Children = on ? [BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-foreground")] : new NodeList(),
                            },
                            new Span { Class = "flex-1 whitespace-nowrap", Children = [new UIText(p.Label)] },
                        ],
                    };
                    itemBtn.Attributes["type"] = "button";
                    itemBtn.Attributes["data-range"] = key;
                    items.Add(itemBtn);
                }

                var menu = new Div
                {
                    Class = "absolute right-0 top-full mt-1.5 z-30 flex w-[176px] flex-col gap-0.5 rounded-[10px] border border-border bg-surface-raised p-1 shadow-floating",
                    Children = items,
                };
                menu.Attributes["data-slot"] = "arc-metrics-range-menu";
                rangeChildren.Add(menu);
            }

            var rangeWrap = new Div
            {
                Class = "relative",
                Children = rangeChildren,
            };

            // Export CSV button
            var exportBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-surface-raised px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none",
                AriaLabel = o._exported ? "Exported" : "Export CSV",
                OnClick = _ => o.ExportCsv(),
                Children =
                [
                    BlockParts.Glyph(o._exported ? ArcIcons.Check : ArcIcons.Download, "size-3.5"),
                    new Span { Class = "hidden sm:inline", Children = [new UIText(o._exported ? "Exported" : "Export")] },
                ],
            };
            exportBtn.Attributes["type"] = "button";
            exportBtn.Attributes["data-slot"] = "arc-metrics-export-button";

            var topBar = new Div
            {
                Class = "flex items-center justify-between gap-3 px-4 md:px-6 py-2.5",
                Children =
                [
                    leftCol,
                    new Div { Class = "flex items-center gap-2 shrink-0", Children = [rangeWrap, exportBtn] },
                ],
            };

            // Compact mobile view strip (< md) so narrow 420px viewports can navigate all 6 views
            var mobileNav = new Div
            {
                Class = "flex md:hidden items-center gap-1 px-3 pb-2 overflow-x-auto",
                Children =
                [
                    BuildMobilePill("Overview", "overview", o.ActivePage == "overview", () => o.Navigate("overview")),
                    BuildMobilePill("Pages", "pages", o.ActivePage == "pages", () => o.Navigate("pages")),
                    BuildMobilePill("Sources", "sources", o.ActivePage == "sources", () => o.Navigate("sources")),
                    BuildMobilePill("Locations", "locations", o.ActivePage == "locations", () => o.Navigate("locations")),
                    BuildMobilePill("Devices", "devices", o.ActivePage == "devices", () => o.Navigate("devices")),
                    BuildMobilePill("Goals", "goals", o.ActivePage == "goals", () => o.Navigate("goals")),
                ],
            };

            var header = new Div
            {
                Class = "relative z-20 flex flex-col border-b border-border bg-surface shrink-0",
                Children = [topBar, mobileNav],
            };
            header.Attributes["data-slot"] = "arc-metrics-header";
            return header;
        }

        private static UIButton BuildMobilePill(string label, string navId, bool active, Action onClick)
        {
            var btn = new UIButton
            {
                Class = active
                    ? "inline-flex h-7 shrink-0 items-center rounded-[7px] bg-surface-muted px-2.5 text-xs font-medium text-foreground cursor-pointer"
                    : "inline-flex h-7 shrink-0 items-center rounded-[7px] px-2.5 text-xs text-secondary hover:bg-surface-muted/60 hover:text-foreground cursor-pointer",
                OnClick = _ => onClick(),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-mobile-nav"] = navId;
            return btn;
        }
    }

    /// <summary>Filter toolbar with active filter chips, searchable Filter Popover, Clear all, optional table search, and range note.</summary>
    private sealed partial class FilterToolbarLeaf : Component
    {
        public MetricsDashboard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;

            var chipNodes = new NodeList();
            for (int i = 0; i < o._filters.Count; i++)
            {
                var f = o._filters[i];
                string dim = f.Dim;
                string id = f.Id;
                var item = FindCatalogItem(o._siteId, dim, id);
                string label = item?.Label ?? id;

                var cChildren = new NodeList();
                if (item?.Logo is not null)
                {
                    cChildren.Add(BuildBrandGlyphNode(item.Logo, "size-3.5 shrink-0"));
                }
                cChildren.Add(new Span { Class = "text-muted shrink-0", Children = [new UIText(DimLabel(dim) + " is")] });
                cChildren.Add(new Span { Class = "font-medium text-foreground truncate max-w-[140px]", Children = [new UIText(label)] });
                cChildren.Add(BlockParts.Glyph(ArcIcons.X, "size-3 shrink-0 text-muted"));

                var chip = new UIButton
                {
                    Class = "inline-flex h-7 max-w-[260px] items-center gap-1.5 rounded-[8px] border border-border bg-surface-raised pl-2.5 pr-1.5 text-xs text-foreground hover:border-border-strong cursor-pointer outline-none",
                    AriaLabel = "Remove filter: " + DimLabel(dim) + " is " + label,
                    OnClick = _ => o.ToggleFilter(dim, id),
                    Children = cChildren,
                };
                chip.Attributes["type"] = "button";
                chip.Attributes["data-slot"] = "arc-metrics-filter-chip";
                chip.Attributes["data-filter"] = dim + ":" + id;
                chipNodes.Add(chip);
            }

            // + Filter popover trigger + popover
            var addBtn = new UIButton
            {
                Class = o._filterPopOpen
                    ? "inline-flex h-7 items-center gap-1.5 rounded-[8px] bg-surface-muted px-2.5 text-xs font-medium text-foreground cursor-pointer outline-none"
                    : "inline-flex h-7 items-center gap-1.5 rounded-[8px] px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                AriaLabel = "Add filter",
                OnClick = _ =>
                {
                    o._filterPopOpen = !o._filterPopOpen;
                    o._rangeMenuOpen = false;
                    if (!o._filterPopOpen)
                    {
                        o._filterSearch = "";
                        o._filterActiveIndex = 0;
                    }
                    o.BumpToolbar();
                    o.BumpHeader();
                },
                Children =
                [
                    BlockParts.Glyph(ArcIcons.ListFilter, "size-3.5"),
                    new UIText("Filter"),
                ],
            };
            addBtn.Attributes["type"] = "button";
            addBtn.Attributes["data-slot"] = "arc-metrics-add-filter";

            var filterWrapChildren = new NodeList { addBtn };
            if (o._filterPopOpen)
            {
                filterWrapChildren.Add(BuildFilterPopover(o));
            }
            chipNodes.Add(new Div { Class = "relative inline-flex items-center", Children = filterWrapChildren });

            if (o._filters.Count > 1)
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center rounded-[8px] px-2 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.ClearFilters(),
                    Children = [new UIText("Clear all")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["data-slot"] = "arc-metrics-clear-filters";
                chipNodes.Add(clearBtn);
            }

            // Right side: optional drilldown search input + range note
            var rightNodes = new NodeList();
            string page = o.ActivePage;
            if (page is "pages" or "sources" or "locations" or "devices")
            {
                var grp = FindGroup(page) ?? s_groups[0];
                string dim = o._groupTabs.GetValueOrDefault(page, grp.Tabs[0].Dim);
                var tab = FindTab(grp, dim) ?? grp.Tabs[0];

                var searchInput = new UIInput
                {
                    Value = o._tableSearch,
                    Placeholder = "Search " + tab.Noun,
                    Class = "h-7 w-[170px] rounded-[7px] border border-border bg-surface-raised px-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-foreground",
                    OnInput = e => o.SetTableSearch(e.Value),
                };
                searchInput.Attributes["data-slot"] = "arc-metrics-table-search";
                rightNodes.Add(searchInput);
            }

            string note = o._compare && page == "overview"
                ? FormatRange(o._currentSpan) + ", compared with " + FormatRange(o._prevSpan)
                : FormatRange(o._currentSpan);

            var noteSpan = new Span
            {
                Class = "hidden lg:inline shrink-0 text-xs text-muted whitespace-nowrap tabular-nums",
                Children = [new UIText(note)],
            };
            noteSpan.Attributes["data-slot"] = "arc-metrics-range-note";
            rightNodes.Add(noteSpan);

            var bar = new Div
            {
                Class = "relative z-10 flex min-h-[46px] shrink-0 items-center justify-between gap-3 border-b border-border-subtle bg-background px-4 md:px-6 py-2 flex-wrap",
                Children =
                [
                    new Div { Class = "flex flex-1 min-w-0 flex-wrap items-center gap-1.5", Children = chipNodes },
                    new Div { Class = "flex items-center gap-2 shrink-0", Children = rightNodes },
                ],
            };
            bar.Attributes["data-slot"] = "arc-metrics-toolbar";
            return bar;
        }

        private static Div BuildFilterPopover(MetricsDashboard o)
        {
            string q = o._filterSearch.Trim();
            var candidates = new List<(string Dim, MetricsDimensionItem Item, bool Applied)>();

            for (int d = 0; d < s_filterableDims.Length; d++)
            {
                string dim = s_filterableDims[d];
                var catalog = GetCatalog(o._siteId, dim);
                int limit = q.Length > 0 ? 12 : 4;
                int added = 0;
                for (int i = 0; i < catalog.Length && added < limit; i++)
                {
                    var item = catalog[i];
                    if (q.Length > 0
                        && !item.Label.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !DimLabel(dim).Contains(q, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    bool applied = false;
                    for (int f = 0; f < o._filters.Count; f++)
                    {
                        if (string.Equals(o._filters[f].Dim, dim, StringComparison.Ordinal)
                            && string.Equals(o._filters[f].Id, item.Id, StringComparison.Ordinal))
                        {
                            applied = true;
                            break;
                        }
                    }
                    candidates.Add((dim, item, applied));
                    added++;
                }
            }

            int activeIdx = candidates.Count > 0 ? Math.Clamp(o._filterActiveIndex, 0, candidates.Count - 1) : 0;

            var searchInput = new UIInput
            {
                Value = o._filterSearch,
                Placeholder = "Filter by page, source, country\u2026",
                Class = "h-full flex-1 min-w-0 border-0 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
                OnInput = e =>
                {
                    o._filterSearch = e.Value;
                    o._filterActiveIndex = 0;
                    o.BumpToolbar();
                },
                OnKeyDown = e =>
                {
                    if (e.Key == "Escape")
                    {
                        e.PreventDefault();
                        o._filterPopOpen = false;
                        o._filterSearch = "";
                        o.BumpToolbar();
                    }
                    else if (e.Key == "ArrowDown" && candidates.Count > 0)
                    {
                        e.PreventDefault();
                        o._filterActiveIndex = (activeIdx + 1) % candidates.Count;
                        o.BumpToolbar();
                    }
                    else if (e.Key == "ArrowUp" && candidates.Count > 0)
                    {
                        e.PreventDefault();
                        o._filterActiveIndex = (activeIdx - 1 + candidates.Count) % candidates.Count;
                        o.BumpToolbar();
                    }
                    else if (e.Key == "Enter" && candidates.Count > 0)
                    {
                        e.PreventDefault();
                        var pick = candidates[activeIdx];
                        o.ToggleFilter(pick.Dim, pick.Item.Id);
                    }
                },
            };
            searchInput.Attributes["data-slot"] = "arc-metrics-filter-search";

            var searchRow = new Div
            {
                Class = "flex h-10 items-center gap-2 border-b border-border-subtle px-3 text-muted",
                Children = [BlockParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0"), searchInput],
            };

            var listNodes = new NodeList();
            if (candidates.Count == 0)
            {
                listNodes.Add(new Div
                {
                    Class = "px-3 py-3 text-xs text-muted",
                    Children = [new UIText("No values match \u201C" + q + "\u201D")],
                });
            }
            else
            {
                string? lastDim = null;
                for (int i = 0; i < candidates.Count; i++)
                {
                    var c = candidates[i];
                    if (!string.Equals(lastDim, c.Dim, StringComparison.Ordinal))
                    {
                        lastDim = c.Dim;
                        listNodes.Add(new Div
                        {
                            Class = "px-2.5 pt-2 pb-1 text-[11px] font-medium text-muted",
                            Children = [new UIText(DimLabel(c.Dim))],
                        });
                    }

                    string cDim = c.Dim;
                    string cId = c.Item.Id;
                    bool isFocused = i == activeIdx;

                    Node marker;
                    if (c.Item.Logo is not null) marker = BuildBrandGlyphNode(c.Item.Logo, "size-3.5 shrink-0");
                    else if (c.Item.Code is not null && c.Dim == "country")
                        marker = new Span { Class = "text-[10.5px] font-medium text-muted tabular-nums", Children = [new UIText(c.Item.Code)] };
                    else marker = new Span();

                    var optBtn = new UIButton
                    {
                        Class = isFocused
                            ? "flex w-full h-8 items-center gap-2 rounded-[7px] bg-surface-muted px-2.5 text-left text-xs text-foreground cursor-pointer"
                            : "flex w-full h-8 items-center gap-2 rounded-[7px] px-2.5 text-left text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => o.ToggleFilter(cDim, cId),
                        Children =
                        [
                            new Span { Class = "flex w-4 shrink-0 items-center justify-center", Children = [marker] },
                            new Span { Class = "flex-1 min-w-0 truncate", Children = [new UIText(c.Item.Label)] },
                            c.Applied ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-foreground") : new Span(),
                        ],
                    };
                    optBtn.Attributes["type"] = "button";
                    optBtn.Attributes["data-filter-option"] = cDim + ":" + cId;
                    listNodes.Add(optBtn);
                }
            }

            var pop = new Div
            {
                Class = "absolute left-0 top-full mt-1.5 z-30 flex w-[290px] max-w-[calc(100%-16px)] flex-col overflow-hidden rounded-[12px] border border-border bg-surface-raised shadow-floating",
                Children =
                [
                    searchRow,
                    new Div { Class = "max-h-[280px] overflow-y-auto p-1", Children = listNodes },
                ],
            };
            pop.Attributes["data-slot"] = "arc-metrics-filter-popover";
            return pop;
        }
    }

    /// <summary>Floating right detail drawer for any clicked breakdown row or goal.</summary>
    private sealed partial class DetailDrawerLeaf : Component
    {
        public MetricsDashboard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            var sel = o._detail;
            if (sel is null)
            {
                return new Div { Class = "hidden" };
            }

            var site = FindSite(o._siteId) ?? DefaultSites[0];
            var tokens = ArcThemeManager.PeekTokens();
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;

            string kindLabel;
            string title;
            Node? marker = null;
            string subtitle;
            double figure;
            string unitLabel;
            double delta;
            double[] daily;
            (string Label, string Value)[] stats;
            string listTitle;
            List<(string Id, string Label, string? Logo, double Value)> subList;
            (string Label, string Text)? copyAction;
            MetricsFilter? filterTarget;

            if (sel.Kind == "goal")
            {
                MetricsGoalSpec? goal = null;
                for (int i = 0; i < AllGoals.Count; i++)
                    if (string.Equals(AllGoals[i].Id, sel.Id, StringComparison.Ordinal)) { goal = AllGoals[i]; break; }
                if (goal is null) return new Div { Class = "hidden" };

                double u = o.GoalValue(goal, false);
                double p = o.GoalValue(goal, true);
                double visSafe = Math.Max(1.0, o._totals["visitors"].Value);
                string evtName = goal.Id.Replace('-', '_');

                kindLabel = "Goal";
                title = goal.Label;
                subtitle = goal.Detail;
                figure = u;
                unitLabel = "uniques";
                delta = PercentDelta(u, p);
                daily = new double[o._curSeries.Length];
                for (int i = 0; i < o._curSeries.Length; i++)
                {
                    double b = goal.BaseMetric == "signups" ? o._curSeries[i].Signups : o._curSeries[i].Visitors;
                    daily[i] = b * goal.Rate * (1.0 + 0.08 * Math.Sin(1.3 * i + 9.0 * goal.Rate));
                }
                stats =
                [
                    ("Total events", FormatInt(u * goal.PerVisitor)),
                    ("Conversion", (u / visSafe * 100.0).ToString("0.00", CultureInfo.InvariantCulture) + "%"),
                    ("Per visitor", goal.PerVisitor.ToString("0.0", CultureInfo.InvariantCulture)),
                    ("Event name", evtName),
                ];
                listTitle = "Top sources";
                var srcRows = o.GetRows("source");
                subList = new List<(string, string, string?, double)>(5);
                var tmp = new List<(MetricsComputedRow R, double V)>(srcRows.Count);
                for (int i = 0; i < srcRows.Count; i++) tmp.Add((srcRows[i], srcRows[i].Signups * goal.Rate));
                tmp.Sort(static (a, b) => b.V.CompareTo(a.V));
                for (int i = 0; i < Math.Min(5, tmp.Count); i++)
                    subList.Add((tmp[i].R.Id, tmp[i].R.Label, tmp[i].R.Logo, tmp[i].V));
                copyAction = ("Copy event name", evtName);
                filterTarget = null;
            }
            else
            {
                string dim = sel.Dim ?? "page";
                var rows = o.GetRows(dim);
                MetricsComputedRow? row = null;
                for (int i = 0; i < rows.Count; i++)
                    if (string.Equals(rows[i].Id, sel.Id, StringComparison.Ordinal)) { row = rows[i]; break; }
                if (row is null)
                {
                    var fallback = ComputeDimensionRows(o._siteId, dim, Array.Empty<MetricsFilter>(), o._baseMetrics, "");
                    for (int i = 0; i < fallback.Count; i++)
                        if (string.Equals(fallback[i].Id, sel.Id, StringComparison.Ordinal)) { row = fallback[i]; break; }
                }
                if (row is null) return new Div { Class = "hidden" };

                kindLabel = DimLabel(dim);
                title = row.Label;
                if (row.Logo is not null) marker = BuildBrandGlyphNode(row.Logo, "size-4 shrink-0");
                else if (row.Code is not null && (dim == "country" || dim == "city"))
                    marker = new Span { Class = "text-xs font-medium text-muted", Children = [new UIText(row.Code)] };
                subtitle = (row.Share * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% of visitors";
                figure = row.Visitors;
                unitLabel = "visitors";
                delta = PercentDelta(row.Visitors, row.Previous);
                daily = new double[o._curSeries.Length];
                for (int i = 0; i < o._curSeries.Length; i++)
                {
                    daily[i] = o._curSeries[i].Visitors * row.Share * (1.0 + 0.12 * Math.Sin(0.8 * i + row.Label.Length));
                }
                stats =
                [
                    ("Page views", FormatInt(row.Pageviews)),
                    ("Bounce rate", row.Bounce.ToString("0.0", CultureInfo.InvariantCulture) + "%"),
                    ("Visit duration", FormatDuration(row.Duration)),
                    ("Signups", FormatInt(row.Signups)),
                ];

                string crossDim = dim is "source" or "campaign" ? "page" : dim == "country" ? "city" : "source";
                var crossFilters = new List<MetricsFilter>(o._filters.Count + 1);
                for (int i = 0; i < o._filters.Count; i++)
                    if (!string.Equals(o._filters[i].Dim, dim, StringComparison.Ordinal)) crossFilters.Add(o._filters[i]);
                crossFilters.Add(new MetricsFilter(dim, row.Id));
                var crossBase = o._baseMetrics with { Visitors = row.Visitors, PreviousVisitors = row.Previous };
                var crossRows = ComputeDimensionRows(o._siteId, crossDim, crossFilters, crossBase, o._profile.Key + row.Id);

                listTitle = crossDim == "page" ? "Top pages" : crossDim == "city" ? "Top cities" : "Top sources";
                subList = new List<(string, string, string?, double)>(5);
                for (int i = 0; i < Math.Min(5, crossRows.Count); i++)
                    subList.Add((crossRows[i].Id, crossRows[i].Label, crossRows[i].Logo, crossRows[i].Visitors));

                copyAction = dim is "page" or "entry"
                    ? ("Copy URL", "https://" + site.Name + (row.Id == "/" ? "" : row.Id))
                    : null;
                filterTarget = new MetricsFilter(dim, row.Id);
            }

            // Close button
            var closeBtn = new UIButton
            {
                Class = "absolute top-3 right-3 z-10 inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                AriaLabel = "Close details",
                OnClick = _ => o.CloseDetail(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["data-slot"] = "arc-metrics-detail-close";

            // Title row
            var titleChildren = new NodeList();
            if (marker is not null) titleChildren.Add(marker);
            titleChildren.Add(new Span { Class = "min-w-0 truncate", Children = [new UIText(title)] });

            string subLower = subtitle.Length > 0 ? char.ToLowerInvariant(subtitle[0]) + subtitle[1..] : "";

            // Delta badge
            bool isFlat = Math.Abs(delta) < 0.05;
            bool isGood = !isFlat && delta > 0;
            string deltaClass = isFlat ? "text-muted" : (isGood ? "text-success" : "text-danger");

            // Inline monotone SVG sparkline
            var sparkSvg = new AwAUI.UI.Svg(BuildSparklineSvg(daily, tokens.Series1, isDark))
            {
                Class = "block w-full h-[68px] mt-3",
            };
            sparkSvg.Attributes["aria-hidden"] = "true";

            // 2x2 Stats Grid
            var statCells = new NodeList();
            for (int i = 0; i < stats.Length; i++)
            {
                statCells.Add(new Div
                {
                    Class = "flex flex-col gap-0.5 bg-surface-raised px-3 py-2.5",
                    Children =
                    [
                        new Span { Class = "text-[11.5px] text-muted", Children = [new UIText(stats[i].Label)] },
                        new Span { Class = "text-[13.5px] font-medium text-foreground truncate tabular-nums", Children = [new UIText(stats[i].Value)] },
                    ],
                });
            }

            // Secondary top-5 breakdown list
            double maxSub = 1.0;
            for (int i = 0; i < subList.Count; i++) if (subList[i].Value > maxSub) maxSub = subList[i].Value;
            string detailBarHex = Oklch.ToCssHex(Oklch.WithAlpha(tokens.Series1, isDark ? 0.18 : 0.12));

            var subNodes = new NodeList();
            for (int i = 0; i < subList.Count; i++)
            {
                var item = subList[i];
                double pct = Math.Clamp(item.Value / maxSub, 0.02, 1.0) * 100.0;
                var rowChildren = new NodeList
                {
                    new Div
                    {
                        Class = "absolute top-0.5 bottom-0.5 left-0 rounded-[5px] pointer-events-none",
                        Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.0}%; background: {1};", pct, detailBarHex),
                    },
                };
                if (item.Logo is not null)
                {
                    rowChildren.Add(new Span { Class = "relative z-10 flex size-4 shrink-0 items-center justify-center", Children = [BuildBrandGlyphNode(item.Logo, "size-3.5")] });
                }
                rowChildren.Add(new Span { Class = "relative z-10 flex-1 min-w-0 truncate text-[12.5px] text-foreground", Children = [new UIText(item.Label)] });
                rowChildren.Add(new Span { Class = "relative z-10 shrink-0 text-[12.5px] text-foreground tabular-nums", Children = [new UIText(FormatInt(item.Value))] });

                subNodes.Add(new Div
                {
                    Class = "relative flex h-[30px] items-center gap-2 px-2",
                    Children = rowChildren,
                });
            }

            var scrollBody = new Div
            {
                Class = "flex-1 min-h-0 overflow-y-auto p-4",
                Children =
                [
                    new Div { Class = "flex items-center gap-2 pr-7 text-[16px] font-medium text-foreground leading-snug", Children = titleChildren },
                    new Div { Class = "mt-0.5 text-xs text-muted", Children = [new UIText(kindLabel + ", " + subLower)] },
                    new Div
                    {
                        Class = "mt-4 flex items-baseline gap-2",
                        Children =
                        [
                            new Span { Class = "text-[26px] font-medium tracking-tight text-foreground tabular-nums leading-none", Children = [new UIText(FormatInt(figure))] },
                            new Span { Class = "text-xs text-secondary", Children = [new UIText(unitLabel)] },
                            new Span
                            {
                                Class = BlockParts.Cn("ml-auto text-xs font-medium tabular-nums", deltaClass),
                                Children = [new UIText((delta >= 0 ? "\u2197 " : "\u2198 ") + FormatDeltaText(delta, "count"))],
                            },
                        ],
                    },
                    sparkSvg,
                    new Div
                    {
                        Class = "mt-1 flex items-center justify-between text-[11px] text-muted tabular-nums",
                        Children =
                        [
                            new Span { Children = [new UIText(FormatShortDate(DateAtIndex(o._currentSpan.Start)))] },
                            new Span { Children = [new UIText(FormatShortDate(DateAtIndex(o._currentSpan.End)))] },
                        ],
                    },
                    new Div
                    {
                        Class = "mt-4 grid grid-cols-2 gap-[1px] overflow-hidden rounded-[10px] border border-border-subtle bg-border-subtle",
                        Children = statCells,
                    },
                    new Div { Class = "mt-4 mb-1.5 text-xs font-medium text-foreground", Children = [new UIText(listTitle)] },
                    new Div { Class = "flex flex-col gap-0.5", Children = subNodes },
                ],
            };

            // Footer Actions
            var actionBtns = new NodeList();
            if (filterTarget is { } ft)
            {
                bool applied = false;
                for (int i = 0; i < o._filters.Count; i++)
                {
                    if (string.Equals(o._filters[i].Dim, ft.Dim, StringComparison.Ordinal)
                        && string.Equals(o._filters[i].Id, ft.Id, StringComparison.Ordinal))
                    {
                        applied = true;
                        break;
                    }
                }
                string fDim = ft.Dim;
                string fId = ft.Id;
                var filterBtn = new UIButton
                {
                    Class = "inline-flex flex-1 h-8 items-center justify-center gap-1.5 rounded-[8px] bg-foreground px-3 text-xs font-medium text-background hover:opacity-90 cursor-pointer",
                    OnClick = _ => o.ToggleFilter(fDim, fId),
                    Children =
                    [
                        BlockParts.Glyph(applied ? ArcIcons.X : ArcIcons.ListFilter, "size-3.5"),
                        new UIText(applied ? "Remove filter" : "Add filter"),
                    ],
                };
                filterBtn.Attributes["type"] = "button";
                filterBtn.Attributes["data-slot"] = "arc-metrics-detail-filter";
                actionBtns.Add(filterBtn);
            }

            if (copyAction is { } ca)
            {
                var copyBtn = new UIButton
                {
                    Class = "inline-flex flex-1 h-8 items-center justify-center gap-1.5 rounded-[8px] border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ =>
                    {
                        o._detailCopied = !o._detailCopied;
                        o._announcement.Value = o._detailCopied ? "Copied " + ca.Text : "";
                        o.BumpDetail();
                    },
                    Children =
                    [
                        BlockParts.Glyph(o._detailCopied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5"),
                        new UIText(o._detailCopied ? "Copied" : ca.Label),
                    ],
                };
                copyBtn.Attributes["type"] = "button";
                copyBtn.Attributes["data-slot"] = "arc-metrics-detail-copy";
                actionBtns.Add(copyBtn);
            }

            var footer = new Div
            {
                Class = "flex shrink-0 items-center gap-2 border-t border-border-subtle px-3.5 py-3",
                Children = actionBtns,
            };

            var aside = new Div
            {
                Class = "absolute top-2.5 right-2.5 bottom-2.5 z-20 flex w-[348px] max-w-[calc(100%-20px)] flex-col overflow-hidden rounded-[12px] border border-border bg-surface-raised shadow-floating",
                Children = [closeBtn, scrollBody, footer],
            };
            aside.Attributes["data-slot"] = "arc-metrics-detail-drawer";
            return aside;
        }

        private static SvgDocument BuildSparklineSvg(double[] values, Color seriesColor, bool isDark)
        {
            string strokeHex = Oklch.ToCssHex(seriesColor);
            string fillOpacity = isDark ? "0.20" : "0.14";
            if (values.Length == 0)
            {
                return SvgDocument.Parse("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 300 72\"></svg>");
            }

            double max = 1.0, min = 0.0;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] > max) max = values[i];
                if (values[i] < min) min = values[i];
            }
            double span = Math.Max(1e-6, max - min);

            var pts = new Point[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                float px = values.Length == 1 ? 150f : (float)(i / (double)(values.Length - 1) * 300.0);
                float py = 70f - (float)((values[i] - min) / span * 62.0);
                pts[i] = new Point(px, py);
            }

            string dLine = BuildMonotoneSvgPathD(pts);
            string dArea = dLine + " L300 72 L0 72 Z";
            return SvgDocument.Parse(
                "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"300\" height=\"72\" viewBox=\"0 0 300 72\" preserveAspectRatio=\"none\">" +
                "<path d=\"" + dArea + "\" fill=\"" + strokeHex + "\" fill-opacity=\"" + fillOpacity + "\" stroke=\"none\"/>" +
                "<path d=\"" + dLine + "\" fill=\"none\" stroke=\"" + strokeHex + "\" stroke-width=\"1.75\" stroke-linejoin=\"round\"/>" +
                "</svg>");
        }

        private static string BuildMonotoneSvgPathD(Point[] pts)
        {
            var sb = new StringBuilder();
            int n = pts.Length;
            sb.Append('M')
              .Append(pts[0].X.ToString("0.0", CultureInfo.InvariantCulture)).Append(' ')
              .Append(pts[0].Y.ToString("0.0", CultureInfo.InvariantCulture));

            if (n < 3)
            {
                for (int i = 1; i < n; i++)
                {
                    sb.Append(" L")
                      .Append(pts[i].X.ToString("0.0", CultureInfo.InvariantCulture)).Append(' ')
                      .Append(pts[i].Y.ToString("0.0", CultureInfo.InvariantCulture));
                }
                return sb.ToString();
            }

            var d = new float[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                float dx = pts[i + 1].X - pts[i].X;
                d[i] = MathF.Abs(dx) > 1e-5f ? (pts[i + 1].Y - pts[i].Y) / dx : 0f;
            }

            var m = new float[n];
            m[0] = d[0];
            m[n - 1] = d[n - 2];
            for (int i = 1; i < n - 1; i++)
            {
                float s0 = d[i - 1], s1 = d[i];
                m[i] = s0 * s1 <= 0f ? 0f : (2f * s0 * s1) / (s0 + s1);
            }

            for (int i = 0; i < n - 1; i++)
            {
                float x0 = pts[i].X, y0 = pts[i].Y;
                float x1 = pts[i + 1].X, y1 = pts[i + 1].Y;
                float dx3 = (x1 - x0) / 3f;
                sb.Append(" C")
                  .Append((x0 + dx3).ToString("0.0", CultureInfo.InvariantCulture)).Append(' ')
                  .Append((y0 + m[i] * dx3).ToString("0.0", CultureInfo.InvariantCulture)).Append(' ')
                  .Append((x1 - dx3).ToString("0.0", CultureInfo.InvariantCulture)).Append(' ')
                  .Append((y1 - m[i + 1] * dx3).ToString("0.0", CultureInfo.InvariantCulture)).Append(' ')
                  .Append(x1.ToString("0.0", CultureInfo.InvariantCulture)).Append(' ')
                  .Append(y1.ToString("0.0", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }
    }

    // ----------------------------------------------------------------- Internal Value Types

    private readonly record struct FilterProfile(double Factor, double Conv, double Bounce, double Duration, double Ppv, double Seed, string Key);
    private readonly record struct BaseMetrics(double Visitors, double PreviousVisitors, double Ppv, double Bounce, double Duration, double Conv);
    private readonly record struct ChartScale(double Min, double Max, double[] Ticks);
    private readonly record struct BarSpring(double Current, double Velocity, double Target);

    private readonly record struct KpiHit(string MetricKey, Rect Bounds);
    private readonly record struct CardTabHit(string GroupId, string Dim, Rect Bounds);
    private readonly record struct RowHit(string Kind, string? Dim, string Id, string DetailKey, Rect Bounds);
    private readonly record struct ViewAllHit(string GroupId, Rect Bounds);
    private readonly record struct SortColHit(string SortKey, Rect Bounds);

    private readonly record struct TextCacheKey(string Text, int SizeTenths, int WeightHash, bool Tabular, int WidthBucket, int MaxLines, bool Ellipsis);
    private readonly record struct IconCacheKey(SvgDocument Doc, uint ColorRgba, int SizeTenths);
    private readonly record struct AreaPaintKey(uint ColorRgba, int AlphaStep, int TopPx, int BottomPx);
}
