using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using ArcInput = AwA.Arc.Input;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Color option for <see cref="ProductDetail"/> (preserved for compatibility).</summary>
public sealed record ProductDetailColor(string Id, string Name, string Hex, string FinishNote);

/// <summary>Size and stock option for <see cref="ProductDetail"/> (preserved for compatibility).</summary>
public sealed record ProductDetailSize(string Code, int Stock);

/// <summary>Customer review displayed inside <see cref="ProductDetail"/> (preserved for compatibility).</summary>
public sealed record ProductDetailReview(string Author, int Stars, string Title, string Body, string Date);

/// <summary>Editorial studio photo entry belonging to a product or finish.</summary>
public sealed record ProductPhotoSpec(string Id, string Alt);

/// <summary>Product finish swatch and associated studio photography sequence.</summary>
public sealed record ProductFinishSpec(string Id, string Name, string SwatchHex, IReadOnlyList<ProductPhotoSpec> Images);

/// <summary>Product size option with base pricing, physical dimension note, and initial sold-out finishes.</summary>
public sealed record ProductSizeSpec(string Id, string Name, int Price, string Note, IReadOnlyList<string>? SoldOutIn = null);

/// <summary>Editable merchant variant state for a <c>finish:size</c> combination.</summary>
public sealed record ProductVariantState(
    string Key,
    string FinishId,
    string SizeId,
    int Price,
    int? CompareAt,
    int Cost,
    string Sku,
    string Barcode,
    bool Track,
    bool Oversell);

/// <summary>Fulfillment studio or warehouse location.</summary>
public sealed record ProductLocationSpec(string Id, string Name, string Detail);

/// <summary>Storefront shipping or warranty highlight row.</summary>
public sealed record ProductShippingPerk(string Title, string Text);

/// <summary>Expandable storefront accordion section (Details, Materials and dimensions, Care).</summary>
public sealed record ProductInfoSection(string Id, string Title, IReadOnlyList<string> Body);

/// <summary>Traffic acquisition source row shown in Analytics.</summary>
public sealed record ProductTrafficSource(string Id, string Label, int Visits, int Orders);

/// <summary>Recent product order shown in Analytics.</summary>
public sealed record ProductOrderRecord(string Id, string CustomerId, string VariantKey, int Quantity, int Total, string When, string Status);

/// <summary>Inventory or product audit trail entry shown in Inventory History.</summary>
public sealed record ProductActivityRecord(string Id, string PersonId, string Text, string When);

/// <summary>Pending inbound inventory transfer banner data.</summary>
public sealed record ProductTransferSpec(string Id, string From, string ToLocationId, IReadOnlyDictionary<string, int> Items, string Eta);

/// <summary>Sidebar recently edited catalog item.</summary>
public sealed record RecentProductSummary(string Id, string Name, string ImageId, string Status, int Available);

/// <summary>Line item stored inside the interactive Storefront shopping bag.</summary>
public sealed record StorefrontBagItem(
    string VariantKey,
    string ProductName,
    string FinishName,
    string SizeName,
    string SwatchHex,
    string ImageId,
    int UnitPrice,
    int Quantity);

/// <summary>Verified customer review shown inside the Storefront PDP reviews section.</summary>
public sealed record StorefrontReviewItem(
    string Id,
    string Author,
    string Location,
    int Stars,
    string FinishName,
    string SizeName,
    string Title,
    string Body,
    string Date,
    int HelpfulCount,
    bool Verified);

/// <summary>
/// Full-page Product Detail merchant &amp; storefront workspace (1:1 port of official
/// <c>uiarc.dev/components/screens/product-detail</c> for Fernhill's <c>Arch ceramic lamp</c>):
/// <para>
/// Features the Fernhill store sidebar (navigation + Recently edited catalog + Sofia Ramirez account),
/// live Save / Discard / Preview header, 4 product tabs (<c>Overview</c>, <c>Inventory</c>, <c>Analytics</c>,
/// <c>Storefront</c>), docked right Variant Editor panel (pricing with live profit/margin, multi-location stock
/// steppers, tracking/oversell switches, SKU/barcode, 30-day sparkline, <c>J</c>/<c>K</c> variant stepping),
/// incoming Transfer <c>T-0193</c> receiving, 7/30/90-day Analytics daily Revenue/Units/Views bar chart,
/// and the live embedded Storefront PDP (Clay/Oat/Charcoal finishes, Small/Large sizes, swipeable studio
/// photography carousel with lightbox zoom, wishlist, back-in-stock notify, shipping perks, interactive
/// rating histogram &amp; verified reviews, accordions, and slide-over Bag drawer) — powered by retained 60fps
/// <see cref="DrawingSurface"/> rendering with cached <see cref="TextLayout"/>s, zero idle timers, full
/// <see cref="ArcMotionLevel.Reduced"/> support, and zero root <see cref="Component.Build"/> rebuilds.
/// </para>
/// </summary>
public sealed partial class ProductDetail : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_thinStroke = new(1f);
    private static readonly Stroke s_medStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_cordStroke = new(2.4f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_archOutlineStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round);

    private const string ProductId = "arch-lamp";
    private const string DefaultCollection = "Lighting";
    private const string DefaultVendor = "Atelier Barro";
    private const string DefaultProductType = "Table lamp";
    private const string DefaultSkuPrefix = "FH-LGT-021";
    private const string DefaultSummaryText = "A hand thrown stoneware base under a washed linen shade. Warm, even light for a side table or a sideboard.";
    private const string DefaultUpdatedText = "Nov 11";
    private const string AccountId = "sofia-ramirez";
    private const string AccountName = "Sofia Ramirez";
    private const string AccountEmail = "sofia@fernhill.co";

    // ---- Official Lucide & Brand SVG Icons (parsed once and cached) ----
    private static readonly SvgDocument s_iconTruck = ParseStrokeIcon(
        "M14 18V6a2 2 0 0 0-2-2H4a2 2 0 0 0-2 2v11a1 1 0 0 0 1 1h2 M15 18H9 M19 18h2a1 1 0 0 0 1-1v-3.65a1 1 0 0 0-.22-.624l-3.48-4.35A1 1 0 0 0 17.52 8H14 M15 18a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z M5 18a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z");
    private static readonly SvgDocument s_iconWarehouse = ParseStrokeIcon(
        "M18 21V10a1 1 0 0 0-1-1H7a1 1 0 0 0-1 1v11 M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V8a2 2 0 0 1 1.132-1.803l7.95-3.974a2 2 0 0 1 1.837 0l7.948 3.974A2 2 0 0 1 22 8z M6 13h12 M6 17h12");
    private static readonly SvgDocument s_iconReceipt = ParseStrokeIcon(
        "M13 16H8 M14 8H8 M16 12H8 M4 3a1 1 0 0 1 1-1 1.3 1.3 0 0 1 .7.2l.933.6a1.3 1.3 0 0 0 1.4 0l.934-.6a1.3 1.3 0 0 1 1.4 0l.933.6a1.3 1.3 0 0 0 1.4 0l.933-.6a1.3 1.3 0 0 1 1.4 0l.934.6a1.3 1.3 0 0 0 1.4 0l.933-.6A1.3 1.3 0 0 1 19 2a1 1 0 0 1 1 1v18a1 1 0 0 1-1 1 1.3 1.3 0 0 1-.7-.2l-.933-.6a1.3 1.3 0 0 0-1.4 0l-.934.6a1.3 1.3 0 0 1-1.4 0l-.933-.6a1.3 1.3 0 0 0-1.4 0l-.933.6a1.3 1.3 0 0 1-1.4 0l-.934-.6a1.3 1.3 0 0 0-1.4 0l-.933.6a1.3 1.3 0 0 1-.7.2 1 1 0 0 1-1-1z");
    private static readonly SvgDocument s_iconBadgePercent = ParseStrokeIcon(
        "M3.85 8.62a4 4 0 0 1 4.78-4.77 4 4 0 0 1 6.74 0 4 4 0 0 1 4.78 4.78 4 4 0 0 1 0 6.74 4 4 0 0 1-4.77 4.78 4 4 0 0 1-6.75 0 4 4 0 0 1-4.78-4.77 4 4 0 0 1 0-6.76Z M15 9l-6 6 M9 9h.01 M15 15h.01");
    private static readonly SvgDocument s_iconStore = ParseStrokeIcon(
        "M15 21v-5a1 1 0 0 0-1-1h-4a1 1 0 0 0-1 1v5 M17.774 10.31a1.12 1.12 0 0 0-1.549 0 2.5 2.5 0 0 1-3.451 0 1.12 1.12 0 0 0-1.548 0 2.5 2.5 0 0 1-3.452 0 1.12 1.12 0 0 0-1.549 0 2.5 2.5 0 0 1-3.77-3.248l2.889-4.184A2 2 0 0 1 7 2h10a2 2 0 0 1 1.653.873l2.895 4.192a2.5 2.5 0 0 1-3.774 3.244 M4 10.95V19a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-8.05");
    private static readonly SvgDocument s_iconShoppingBag = ParseStrokeIcon(
        "M16 10a4 4 0 0 1-8 0 M3.103 6.034h17.794 M3.4 5.467a2 2 0 0 0-.4 1.2V20a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6.667a2 2 0 0 0-.4-1.2l-2-2.667A2 2 0 0 0 17 2H7a2 2 0 0 0-1.6.8z");
    private static readonly SvgDocument s_iconImagePlus = ParseStrokeIcon(
        "M16 5h6 M19 2v6 M21 11.5V19a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h7.5 M21 15l-3.086-3.086a2 2 0 0 0-2.828 0L6 21 M7 9a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z");
    private static readonly SvgDocument s_iconArrowDownToLine = ParseStrokeIcon(
        "M12 17V3 M6 11l6 6 6-6 M19 21H5");
    private static readonly SvgDocument s_iconHistory = ParseStrokeIcon(
        "M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8 M3 3v5h5 M12 7v5l4 2");
    private static readonly SvgDocument s_iconChartCol = ParseStrokeIcon(
        "M3 3v16a2 2 0 0 0 2 2h16 M18 17V9 M13 17V5 M8 17v-3");
    private static readonly SvgDocument s_iconStarFilled = ParseFilledIcon(
        "M11.525 2.295a.53.53 0 0 1 .95 0l2.31 4.679a2.123 2.123 0 0 0 1.595 1.16l5.166.756a.53.53 0 0 1 .294.904l-3.736 3.638a2.123 2.123 0 0 0-.611 1.878l.882 5.14a.53.53 0 0 1-.771.56l-4.618-2.428a2.122 2.122 0 0 0-1.973 0L6.396 21.01a.53.53 0 0 1-.77-.56l.881-5.139a2.122 2.122 0 0 0-.611-1.879L2.16 9.795a.53.53 0 0 1 .294-.906l5.165-.755a2.122 2.122 0 0 0 1.597-1.16z");
    private static readonly SvgDocument s_iconHeartFilled = ParseFilledIcon(
        "M2 9.5a5.5 5.5 0 0 1 9.591-3.676.56.56 0 0 0 .818 0A5.49 5.49 0 0 1 22 9.5c0 2.29-1.5 4-3 5.5l-5.492 5.313a2 2 0 0 1-3 .019L5 15c-1.5-1.5-3-3.2-3-5.5");

    // Brand channel marks from official ProductDetail chunk
    private static readonly SvgDocument s_brandInstagram = ParseFilledIcon(
        "M7.0301.084c-1.2768.0602-2.1487.264-2.911.5634-.7888.3075-1.4575.72-2.1228 1.3877-.6652.6677-1.075 1.3368-1.3802 2.127-.2954.7638-.4956 1.6365-.552 2.914-.0564 1.2775-.0689 1.6882-.0626 4.947.0062 3.2586.0206 3.6671.0825 4.9473.061 1.2765.264 2.1482.5635 2.9107.308.7889.72 1.4573 1.388 2.1228.6679.6655 1.3365 1.0743 2.1285 1.38.7632.295 1.6361.4961 2.9134.552 1.2773.056 1.6884.069 4.9462.0627 3.2578-.0062 3.668-.0207 4.9478-.0814 1.28-.0607 2.147-.2652 2.9098-.5633.7889-.3086 1.4578-.72 2.1228-1.3881.665-.6682 1.0745-1.3378 1.3795-2.1284.2957-.7632.4966-1.636.552-2.9124.056-1.2809.0692-1.6898.063-4.948-.0063-3.2583-.021-3.6668-.0817-4.9465-.0607-1.2797-.264-2.1487-.5633-2.9117-.3084-.7889-.72-1.4568-1.3876-2.1228C21.2982 1.33 20.628.9208 19.8378.6165 19.074.321 18.2017.1197 16.9244.0645 15.6471.0093 15.236-.005 11.977.0014 8.718.0076 8.31.0215 7.0301.0839m.1402 21.6932c-1.17-.0509-1.8053-.2453-2.2287-.408-.5606-.216-.96-.4771-1.3819-.895-.422-.4178-.6811-.8186-.9-1.378-.1644-.4234-.3624-1.058-.4171-2.228-.0595-1.2645-.072-1.6442-.079-4.848-.007-3.2037.0053-3.583.0607-4.848.05-1.169.2456-1.805.408-2.2282.216-.5613.4762-.96.895-1.3816.4188-.4217.8184-.6814 1.3783-.9003.423-.1651 1.0575-.3614 2.227-.4171 1.2655-.06 1.6447-.072 4.848-.079 3.2033-.007 3.5835.005 4.8495.0608 1.169.0508 1.8053.2445 2.228.408.5608.216.96.4754 1.3816.895.4217.4194.6816.8176.9005 1.3787.1653.4217.3617 1.056.4169 2.2263.0602 1.2655.0739 1.645.0796 4.848.0058 3.203-.0055 3.5834-.061 4.848-.051 1.17-.245 1.8055-.408 2.2294-.216.5604-.4763.96-.8954 1.3814-.419.4215-.8181.6811-1.3783.9-.4224.1649-1.0577.3617-2.2262.4174-1.2656.0595-1.6448.072-4.8493.079-3.2045.007-3.5825-.006-4.848-.0608M16.953 5.5864A1.44 1.44 0 1 0 18.39 4.144a1.44 1.44 0 0 0-1.437 1.4424M5.8385 12.012c.0067 3.4032 2.7706 6.1557 6.173 6.1493 3.4026-.0065 6.157-2.7701 6.1506-6.1733-.0065-3.4032-2.771-6.1565-6.174-6.1498-3.403.0067-6.156 2.771-6.1496 6.1738M8 12.0077a4 4 0 1 1 4.008 3.9921A3.9996 3.9996 0 0 1 8 12.0077");
    private static readonly SvgDocument s_brandTikTok = ParseFilledIcon(
        "M12.53.02c1.31-.02 2.61-.01 3.91-.02.08 1.53.63 3.09 1.75 4.17 1.12 1.11 2.7 1.62 4.24 1.79v4.03c-1.44-.05-2.89-.35-4.2-.97-.57-.26-1.1-.59-1.62-.93-.01 2.92.01 5.84-.02 8.75-.08 1.4-.54 2.79-1.35 3.94-1.31 1.92-3.58 3.17-5.91 3.21-1.43.08-2.86-.31-4.08-1.03-2.02-1.19-3.44-3.37-3.65-5.71-.02-.5-.03-1-.01-1.49.18-1.9 1.12-3.72 2.58-4.96 1.66-1.44 3.98-2.13 6.15-1.72.02 1.48-.04 2.96-.04 4.44-.99-.32-2.15-.23-3.02.37-.63.41-1.11 1.04-1.36 1.75-.21.51-.15 1.07-.14 1.61.24 1.64 1.82 3.02 3.5 2.87 1.12-.01 2.19-.66 2.77-1.61.19-.33.4-.67.41-1.06.1-1.79.06-3.57.07-5.36.01-4.03-.01-8.05.02-12.07z");
    private static readonly SvgDocument s_brandGoogle = ParseFilledIcon(
        "M12.48 10.92v3.28h7.84c-.24 1.84-.853 3.187-1.787 4.133-1.147 1.147-2.933 2.4-6.053 2.4-4.827 0-8.6-3.893-8.6-8.72s3.773-8.72 8.6-8.72c2.6 0 4.507 1.027 5.907 2.347l2.307-2.307C18.747 1.44 16.133 0 12.48 0 5.867 0 .307 5.387.307 12s5.56 12 12.173 12c3.573 0 6.267-1.173 8.373-3.36 2.16-2.16 2.84-5.213 2.84-7.667 0-.76-.053-1.467-.173-2.053H12.48z");
    private static readonly SvgDocument s_brandAmazon = ParseFilledIcon(
        "M.045 18.02c.072-.116.187-.124.348-.022 3.636 2.11 7.594 3.166 11.87 3.166 2.852 0 5.668-.533 8.447-1.595l.315-.14c.138-.06.234-.1.293-.13.226-.088.39-.046.525.13.12.174.09.336-.12.48-.256.19-.6.41-1.006.654-1.244.743-2.64 1.316-4.185 1.726a17.617 17.617 0 0 1-10.951-.577 17.88 17.88 0 0 1-5.43-3.35c-.1-.074-.151-.15-.151-.22 0-.047.021-.09.051-.13zm6.565-6.218c0-1.005.247-1.863.743-2.577.495-.71 1.17-1.25 2.04-1.615.796-.335 1.756-.575 2.912-.72.39-.046 1.033-.103 1.92-.174v-.37c0-.93-.105-1.558-.3-1.875-.302-.43-.78-.65-1.44-.65h-.182c-.48.046-.896.196-1.246.46-.35.27-.575.63-.675 1.096-.06.3-.206.465-.435.51l-2.52-.315c-.248-.06-.372-.18-.372-.39 0-.046.007-.09.022-.15.247-1.29.855-2.25 1.82-2.88.976-.616 2.1-.975 3.39-1.05h.54c1.65 0 2.957.434 3.888 1.29.135.15.27.3.405.48.12.165.224.314.283.45.075.134.15.33.195.57.06.254.105.42.135.51.03.104.062.3.076.615.01.313.02.493.02.553v5.28c0 .376.06.72.165 1.036.105.313.21.54.315.674l.51.674c.09.136.136.256.136.36 0 .12-.06.226-.18.314-1.2 1.05-1.86 1.62-1.963 1.71-.165.135-.375.15-.63.045a6.062 6.062 0 0 1-.526-.496l-.31-.347a9.391 9.391 0 0 1-.317-.42l-.3-.435c-.81.886-1.603 1.44-2.4 1.665-.494.15-1.093.227-1.83.227-1.11 0-2.04-.343-2.76-1.034-.72-.69-1.08-1.665-1.08-2.94l-.05-.076zm3.753-.438c0 .566.14 1.02.425 1.364.285.34.675.512 1.155.512.045 0 .106-.007.195-.02.09-.016.134-.023.166-.023.614-.16 1.08-.553 1.424-1.178.165-.28.285-.58.36-.91.09-.32.12-.59.135-.8.015-.195.015-.54.015-1.005v-.54c-.84 0-1.484.06-1.92.18-1.275.36-1.92 1.17-1.92 2.43l-.035-.02zm9.162 7.027c.03-.06.075-.11.132-.17.362-.243.714-.41 1.05-.5a8.094 8.094 0 0 1 1.612-.24c.14-.012.28 0 .41.03.65.06 1.05.168 1.172.33.063.09.099.228.099.39v.15c0 .51-.149 1.11-.424 1.8-.278.69-.664 1.248-1.156 1.68-.073.06-.14.09-.197.09-.03 0-.06 0-.09-.012-.09-.044-.107-.12-.064-.24.54-1.26.806-2.143.806-2.64 0-.15-.03-.27-.087-.344-.145-.166-.55-.257-1.224-.257-.243 0-.533.016-.87.046-.363.045-.7.09-1 .135-.09 0-.148-.014-.18-.044-.03-.03-.036-.047-.02-.077 0-.017.006-.03.02-.063v-.06z");

    private static readonly SegmentedOption[] s_statusOptions =
    [
        new("active", "Active"),
        new("draft", "Draft"),
        new("archived", "Archived"),
    ];

    private static readonly SegmentedOption[] s_rangeOptions =
    [
        new("7", "7 days"),
        new("30", "30 days"),
        new("90", "90 days"),
    ];

    private static readonly SegmentedOption[] s_metricOptions =
    [
        new("revenue", "Revenue"),
        new("units", "Units"),
        new("views", "Views"),
    ];

    private static readonly SegmentedOption[] s_deviceOptions =
    [
        new("desktop", "Desktop"),
        new("mobile", "Mobile"),
    ];

    private static readonly SegmentedOption[] s_reviewSortOptions =
    [
        new("helpful", "Helpful"),
        new("newest", "Newest"),
        new("highest", "Top"),
    ];

    private static readonly SvgDocument[] s_perkIcons = [ArcIcons.Package, ArcIcons.RotateCcw, ArcIcons.ShieldCheck];
    private static readonly Dictionary<string, SvgDocument> s_sparklineCache = new(StringComparer.Ordinal);
    private static readonly SvgDocument s_emptySparkline = SvgDocument.Parse("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 28\"></svg>");

    private static readonly (string Id, string Label)[] s_productTabs =
    [
        ("overview", "Overview"),
        ("inventory", "Inventory"),
        ("analytics", "Analytics"),
        ("storefront", "Storefront"),
    ];

    private static readonly string[] s_allChannels = ["online", "instagram", "tiktok", "amazon"];

    private static readonly Dictionary<string, (string Label, string Text)> s_elsewhereCopy = new(StringComparer.Ordinal)
    {
        ["home"] = ("Home", "Today's sales, orders to fulfil and tasks for the store."),
        ["orders"] = ("Orders", "14 orders are waiting to be fulfilled."),
        ["products-list"] = ("Products", "All 14 products in the catalog."),
        ["inventory"] = ("Inventory", "Stock for every product across both locations."),
        ["customers"] = ("Customers", "1,286 customers, 312 of them repeat buyers."),
        ["discounts"] = ("Discounts", "WINTER15 runs until Dec 1."),
        ["analytics"] = ("Analytics", "Store wide sales, traffic and conversion."),
    };

    private static readonly Dictionary<string, string> s_photoAlts = new(StringComparer.Ordinal)
    {
        ["ceramic-lamp"] = "A sculptural ceramic lamp with a linen shade on a walnut sideboard",
        ["living-room"] = "A bright living room with timber beams, arched windows, and cream sofas",
        ["home-office"] = "A home office with a wooden desk and deep green walls",
        ["stacked-bowls"] = "Two stacked speckled ceramic bowls against a dark wall",
        ["table-lamp"] = "A white mushroom table lamp glowing beside books and a small vase",
        ["sunroom"] = "A sunroom with a round dining table, plants, and windows on three sides",
        ["bedroom"] = "A made bed with striped linen pillows against an oak headboard",
        ["linen-throw"] = "Folded natural linen throws with fringed edges in soft window light",
        ["reading-chair"] = "A grey armchair and ottoman with a knit throw in a dark green room",
        ["stoneware-cups"] = "Two speckled stoneware cups with a lid on a pale table",
        ["glass-carafe"] = "A hand pouring water from a ribbed glass carafe into tumblers",
        ["lounge-chair"] = "A woven oak lounge chair with a sheepskin and linen cushion on a concrete floor",
        ["restaurant"] = "A warm restaurant dining room with woven pendant lights and a tree",
    };

    private static readonly Dictionary<string, string> s_sceneTitles = new(StringComparer.Ordinal)
    {
        ["ceramic-lamp"] = "Studio front · Walnut sideboard",
        ["table-lamp"] = "Warm table glow · Oat ceramic",
        ["home-office"] = "In-room · Heritage green study",
        ["living-room"] = "In-room · Arched sunlit lounge",
        ["stacked-bowls"] = "Glaze detail · Hand-thrown Porto",
        ["sunroom"] = "Morning light · Sunroom table",
        ["bedroom"] = "Evening ambient · Oak nightstand",
        ["linen-throw"] = "Materials & dimensions blueprint",
        ["reading-chair"] = "Reading nook · Charcoal silhouette",
        ["stoneware-cups"] = "Stoneware kiln family",
        ["glass-carafe"] = "Studio pairing · Glass carafe",
    };

    private static readonly Dictionary<string, SvgDocument> s_thumbSvgCache = new(StringComparer.Ordinal);

    /// <summary>Official 3 ceramic lamp finishes (Clay, Oat, Charcoal) matching uiarc.dev.</summary>
    public static IReadOnlyList<ProductFinishSpec> DefaultFinishes { get; } =
    [
        new("clay", "Clay", "#b56a4c", [Photo("ceramic-lamp"), Photo("living-room"), Photo("home-office"), Photo("stacked-bowls")]),
        new("oat", "Oat", "#d8cbb3", [Photo("table-lamp"), Photo("sunroom"), Photo("bedroom"), Photo("linen-throw")]),
        new("charcoal", "Charcoal", "#3b3a38", [Photo("home-office"), Photo("ceramic-lamp"), Photo("reading-chair"), Photo("stoneware-cups")]),
    ];

    /// <summary>Official 2 sizes (Small $180, Large $240) matching uiarc.dev.</summary>
    public static IReadOnlyList<ProductSizeSpec> DefaultSizes { get; } =
    [
        new("small", "Small", 180, "38 cm tall"),
        new("large", "Large", 240, "52 cm tall", ["charcoal"]),
    ];

    /// <summary>Official rating score (4.7) and review count (128).</summary>
    public const double DefaultRating = 4.7;
    public const int DefaultReviewCount = 128;

    /// <summary>Official 5-star to 1-star rating histogram counts ([98, 20, 6, 3, 1]).</summary>
    public static IReadOnlyList<int> DefaultRatingDistribution { get; } = [98, 20, 6, 3, 1];

    /// <summary>Official 3 shipping and warranty perks.</summary>
    public static IReadOnlyList<ProductShippingPerk> DefaultShipping { get; } =
    [
        new("Free delivery", "Arrives Nov 17 to Nov 19"),
        new("30 day returns", "Free pickup from your door"),
        new("Two year warranty", "Covers the wiring and the base"),
    ];

    /// <summary>Official 3 storefront detail accordion sections.</summary>
    public static IReadOnlyList<ProductInfoSection> DefaultSections { get; } =
    [
        new("details", "Details", [
            "Each base is thrown and glazed by hand in Porto, so the glaze pools a little differently on every lamp.",
            "Dimmable E27 socket, 2 m braided cable with an inline switch.",
        ]),
        new("dimensions", "Materials and dimensions", [
            "Base: glazed stoneware. Shade: stonewashed linen on a steel frame.",
            "Small: 38 cm tall, 26 cm shade. Large: 52 cm tall, 34 cm shade.",
        ]),
        new("care", "Care", [
            "Dust the base with a dry cloth. Spot clean the shade with a damp cloth and let it air dry.",
            "Use a bulb up to 40 W, or a warm 2700 K LED.",
        ]),
    ];

    /// <summary>Official 2 inventory fulfillment locations (Porto studio, Brooklyn warehouse).</summary>
    public static IReadOnlyList<ProductLocationSpec> DefaultLocations { get; } =
    [
        new("porto", "Porto studio", "Rua do Almada 212"),
        new("brooklyn", "Brooklyn warehouse", "Industry City, NY"),
    ];

    /// <summary>Official 90-day daily unit sales series ending 2026-11-11.</summary>
    public static IReadOnlyList<int> DefaultDailyUnits { get; } = BuildOfficialDailyUnits();

    /// <summary>Official 90-day daily page views series ending 2026-11-11.</summary>
    public static IReadOnlyList<int> DefaultDailyViews { get; } = BuildOfficialDailyViews(DefaultDailyUnits);

    /// <summary>Official last day of analytics data (<c>2026-11-11</c>).</summary>
    public static DateOnly AnalyticsLastDay { get; } = new(2026, 11, 11);

    /// <summary>Official 5 traffic acquisition sources (30-day baseline).</summary>
    public static IReadOnlyList<ProductTrafficSource> DefaultTrafficSources { get; } =
    [
        new("instagram", "Instagram", 3412, 27),
        new("google", "Google search", 2286, 21),
        new("direct", "Direct", 1388, 14),
        new("tiktok", "TikTok", 1540, 9),
        new("email", "Newsletter", 1214, 8),
    ];

    /// <summary>Official 6 recent product orders.</summary>
    public static IReadOnlyList<ProductOrderRecord> DefaultOrders { get; } =
    [
        new("F-10482", "hannah-walsh", "clay:small", 1, 180, "Nov 11, 4:12 pm", "Paid"),
        new("F-10479", "daniel-kim", "oat:large", 1, 240, "Nov 11, 9:40 am", "Paid"),
        new("F-10471", "ava-mitchell", "clay:large", 2, 480, "Nov 10, 6:05 pm", "Fulfilled"),
        new("F-10466", "jordan-reyes", "charcoal:small", 1, 180, "Nov 10, 11:18 am", "Fulfilled"),
        new("F-10458", "olivia-bennett", "oat:small", 1, 180, "Nov 9, 2:51 pm", "Refunded"),
        new("F-10452", "tyler-hayes", "clay:small", 1, 180, "Nov 9, 10:02 am", "Fulfilled"),
    ];

    /// <summary>Official 4 initial inventory &amp; product history entries.</summary>
    public static IReadOnlyList<ProductActivityRecord> DefaultActivity { get; } =
    [
        new("a1", "sofia-ramirez", "changed the price of Large to $240", "Nov 11, 3:20 pm"),
        new("a2", "mateo-alvarez", "received transfer T-0188, 18 units at Brooklyn warehouse", "Nov 8, 10:45 am"),
        new("a3", "chloe-nguyen", "added 2 photos of the Oat finish", "Nov 6, 1:10 pm"),
        new("a4", "sofia-ramirez", "listed the lamp on Instagram", "Oct 29, 9:30 am"),
    ];

    /// <summary>Official inbound transfer T-0193 from Atelier Barro to Brooklyn warehouse.</summary>
    public static ProductTransferSpec DefaultTransfer { get; } = new(
        "T-0193",
        "Atelier Barro",
        "brooklyn",
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["oat:large"] = 12,
            ["charcoal:large"] = 8,
        },
        "Nov 18");

    /// <summary>Official 5 recently edited sibling products in Fernhill catalog.</summary>
    public static IReadOnlyList<RecentProductSummary> DefaultRecentProducts { get; } =
    [
        new("dome-lamp", "Dome table lamp", "table-lamp", "active", 24),
        new("rattan-pendant", "Rattan pendant", "restaurant", "active", 3),
        new("oak-lounge-chair", "Oak lounge chair", "lounge-chair", "active", 7),
        new("linen-throw", "Washed linen throw", "linen-throw", "draft", 40),
        new("speckled-cups", "Speckled cup set", "stoneware-cups", "active", 0),
    ];

    /// <summary>Additional studio photos available via the "+ Add photo" picker (up to 8 total).</summary>
    public static IReadOnlyList<ProductPhotoSpec> ExtraPhotoLibrary { get; } =
    [
        Photo("sunroom"),
        Photo("reading-chair"),
        Photo("linen-throw"),
        Photo("stoneware-cups"),
        Photo("glass-carafe"),
    ];

    /// <summary>Verified customer reviews for the Arch ceramic lamp shown in the Storefront tab.</summary>
    public static IReadOnlyList<StorefrontReviewItem> DefaultStorefrontReviews { get; } =
    [
        new("r1", "Clara M.", "Brooklyn, NY", 5, "Clay", "Small", "Warmest bedside glow",
            "The terracotta glaze has subtle kiln variations that catch morning sun, and the linen shade diffuses a 2700K bulb without any glare.",
            "Nov 4, 2026", 19, true),
        new("r2", "Henrik S.", "Portland, OR", 5, "Oat", "Large", "Architectural presence on our sideboard",
            "Large at 52 cm anchors the whole credenza. Heavy stoneware base feels substantial and the braided cord switch is tactile.",
            "Oct 26, 2026", 14, true),
        new("r3", "Nadia K.", "Chicago, IL", 4, "Clay", "Large", "Beautiful glaze, slightly wider shade than expected",
            "Check the 34 cm shade diameter before putting it on a narrow shelf. Looks gorgeous on our living room console.",
            "Oct 18, 2026", 9, true),
        new("r4", "Devon P.", "Austin, TX", 5, "Charcoal", "Small", "Quiet matte finish",
            "Deep charcoal basalt texture against our oak desk looks calm and intentional. Zero wobble, arrived double-boxed.",
            "Oct 9, 2026", 11, true),
        new("r5", "Tessa R.", "Seattle, WA", 3, "Oat", "Small", "Lovely lamp, wish a bulb was included",
            "The lamp itself is crafted beautifully in Porto, though I had to wait an extra day to pick up a warm E27 LED bulb.",
            "Sep 29, 2026", 5, true),
    ];

    private static readonly Dictionary<string, int> s_defaultCommitted = new(StringComparer.Ordinal)
    {
        ["clay:small"] = 3,
        ["clay:large"] = 1,
        ["oat:small"] = 2,
        ["oat:large"] = 1,
        ["charcoal:small"] = 2,
        ["charcoal:large"] = 0,
    };

    private static readonly Dictionary<string, int> s_defaultSold30 = new(StringComparer.Ordinal)
    {
        ["clay:small"] = 37,
        ["clay:large"] = 14,
        ["oat:small"] = 21,
        ["oat:large"] = 11,
        ["charcoal:small"] = 13,
        ["charcoal:large"] = 6,
    };

    // ---- Isolated leaf states (NONE are read inside ProductDetail.Build()!) ----
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _headerVersion = new(0);
    private readonly State<int> _mainVersion = new(0);
    private readonly State<int> _variantVersion = new(0);
    private readonly State<int> _bagVersion = new(0);
    private readonly State<int> _lightboxVersion = new(0);
    private readonly State<int> _toastVersion = new(0);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _gallerySurfaceRef = new();
    private readonly Ref<Element> _analyticsSurfaceRef = new();
    private readonly Ref<Element> _storefrontSurfaceRef = new();

    // ---- Cached delegates (zero per-build allocations) ----
    private readonly Action<DrawingSurfacePaintContext> _paintOverviewGalleryDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureOverviewGalleryDelegate;
    private readonly Action<PointerEvent> _overviewGalleryMoveDelegate;
    private readonly Action<PointerEvent> _overviewGalleryLeaveDelegate;
    private readonly Action<PointerEvent> _overviewGalleryDownDelegate;

    private readonly Action<DrawingSurfacePaintContext> _paintAnalyticsChartDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureAnalyticsChartDelegate;
    private readonly Action<PointerEvent> _analyticsMoveDelegate;
    private readonly Action<PointerEvent> _analyticsLeaveDelegate;
    private readonly Action<PointerEvent> _analyticsDownDelegate;

    private readonly Action<DrawingSurfacePaintContext> _paintStorefrontGalleryDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureStorefrontGalleryDelegate;
    private readonly Action<PointerEvent> _storefrontDownDelegate;
    private readonly Action<PointerEvent> _storefrontMoveDelegate;
    private readonly Action<PointerEvent> _storefrontUpDelegate;
    private readonly Action<PointerEvent> _storefrontLeaveDelegate;

    private readonly Action<KeyEvent> _rootKeyDownDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // ---- Mutable screen model (never triggers ProductDetail.Build) ----
    private readonly List<string> _variantKeys = new(6);
    private DraftSnapshot _saved = null!;
    private DraftSnapshot _draft = null!;
    private Dictionary<string, Dictionary<string, int>> _stock = new(StringComparer.Ordinal);
    private List<ProductActivityRecord> _activity = [];

    private string _activeNav = "products"; // "products", "products-list", "home", "orders", "inventory", "customers", "discounts", "analytics", "product:<id>"
    private string _activeView = "overview"; // "overview", "inventory", "analytics", "storefront"
    private string _selectedVariantKey = "clay:small";
    private string _activeOverviewPhotoId = "ceramic-lamp";
    private string _variantFinishFilter = "all";
    private bool _lowStockOnly;
    private bool _showCost = true;
    private bool _transferReceived;
    private string _updatedLabel = DefaultUpdatedText;
    private string _saveState = "idle"; // "idle", "saved"
    private string _lastStockAdjCell = "";
    private string _lastStockAdjId = "";
    private int _lastStockAdjFrom;
    private string _tagDraftInput = "";

    // Analytics tab state
    private int _analyticsRangeDays = 30;
    private string _analyticsMetric = "revenue"; // "revenue", "units", "views"
    private int? _hoveredBarIndex;
    private int? _pinnedBarIndex;
    private readonly List<Rect> _analyticsBarRects = new(90);

    // Storefront PDP state
    private string _storefrontDevice = "desktop"; // "desktop", "mobile"
    private string _storefrontFinishId = "clay";
    private string _storefrontSizeId = "small";
    private int _storefrontSlideIndex;
    private int _storefrontQuantity = 1;
    private bool _wishlisted;
    private string _addButtonState = "idle"; // "idle", "added"
    private readonly HashSet<string> _notifiedVariants = new(StringComparer.Ordinal);
    private readonly HashSet<string> _openAccordions = new(StringComparer.Ordinal) { "details" };
    private int? _reviewStarFilter;
    private string _reviewSort = "helpful"; // "helpful", "newest", "highest"
    private readonly List<StorefrontBagItem> _bagItems = new(4);
    private bool _bagOpen;
    private bool _lightboxOpen;
    private string _lightboxPhotoId = "ceramic-lamp";
    private string _lightboxFinishId = "clay";
    private string _lightboxSizeId = "small";

    // Responsive narrow drawer flags
    private bool _narrowSidebarOpen;
    private bool _narrowVariantOpen;

    // Floating toast & sequence
    private string? _toastMessage;
    private string _toastTone = "neutral";
    private int _nextSeq = 100;

    // ---- 60Hz Animation & Pointer Physics State (Zero Idle Timers) ----
    private double _galleryFadeProgress = 1.0;
    private double _galleryFadeVel;
    private string _prevOverviewPhotoId = "ceramic-lamp";
    private float _overviewLightX = 0.5f;
    private float _overviewLightY = 0.35f;
    private bool _overviewHovered;

    private double _carouselPos;
    private double _carouselTarget;
    private double _carouselVel;
    private bool _carouselDragging;
    private long _carouselDragPointerId = -1;
    private float _carouselDragStartX;
    private float _carouselDragOffsetPx;
    private float _storefrontCanvasWidth = 420f;
    private float _storefrontLightX = 0.5f;
    private float _storefrontLightY = 0.35f;
    private bool _storefrontHovered;
    private Rect _storefrontPrevHit;
    private Rect _storefrontNextHit;

    private double _chartReveal = 1.0;
    private double _chartRevealVel;

    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;

    // ---- Cached TextLayouts (theme-independent: shaped with Color.Black, painted with runtime Paint) ----
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new(128);
    private readonly PathBuilder _pathBuilder = new();

    // ---- Retained DisplayList Caches (zero per-frame PathBuilder/Gradient/Grid recording) ----
    private readonly record struct StudioSceneKey(
        string SceneId,
        string FinishId,
        string SizeId,
        int WidthTenths,
        int HeightTenths,
        bool ShowSceneBadge);

    private readonly record struct StudioSceneLayers(DisplayList Back, DisplayList Front);

    private readonly record struct AnalyticsBackdropKey(
        int WidthTenths,
        int HeightTenths,
        bool IsDark,
        int Days,
        string Metric,
        double AxisMaxRounded);

    private readonly DrawingContext _cacheDc = new(0);
    private readonly Dictionary<StudioSceneKey, StudioSceneLayers> _studioSceneCache = new(16);
    private AnalyticsBackdropKey _analyticsBackdropKey;
    private DisplayList? _cachedAnalyticsBackdrop;

    // ---- Paint & Query Caches (zero per-frame LINQ / array / Stroke allocations) ----
    private AnalyticsSeriesData? _cachedAnalyticsSeries;
    private int _cachedAnalyticsDays;
    private string? _cachedAnalyticsMetric;
    private double _cachedAnalyticsAvgPrice;
    private string? _cachedSfImagesFinishId;
    private List<ProductPhotoSpec>? _cachedSfImagesSource;
    private IReadOnlyList<ProductPhotoSpec>? _cachedSfImages;
    private float _cachedSheenWidth = -1f;
    private Stroke _cachedSheenStroke = s_medStroke;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public ProductDetail()
    {
        _paintOverviewGalleryDelegate = PaintOverviewGalleryCanvas;
        _measureOverviewGalleryDelegate = MeasureOverviewGalleryCanvas;
        _overviewGalleryMoveDelegate = HandleOverviewGalleryPointerMove;
        _overviewGalleryLeaveDelegate = HandleOverviewGalleryPointerLeave;
        _overviewGalleryDownDelegate = HandleOverviewGalleryPointerDown;

        _paintAnalyticsChartDelegate = PaintAnalyticsChartCanvas;
        _measureAnalyticsChartDelegate = MeasureAnalyticsChartCanvas;
        _analyticsMoveDelegate = HandleAnalyticsPointerMove;
        _analyticsLeaveDelegate = HandleAnalyticsPointerLeave;
        _analyticsDownDelegate = HandleAnalyticsPointerDown;

        _paintStorefrontGalleryDelegate = PaintStorefrontGalleryCanvas;
        _measureStorefrontGalleryDelegate = MeasureStorefrontGalleryCanvas;
        _storefrontDownDelegate = HandleStorefrontPointerDown;
        _storefrontMoveDelegate = HandleStorefrontPointerMove;
        _storefrontUpDelegate = HandleStorefrontPointerUp;
        _storefrontLeaveDelegate = HandleStorefrontPointerLeave;

        _rootKeyDownDelegate = HandleRootKeyDown;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public Properties (preserving legacy API + official extensions) ----
    public string Brand { get; set; } = "Fernhill";
    public string ProductName { get; set; } = "Arch ceramic lamp";
    public double Price { get; set; } = 180.0;
    public double CompareAtPrice { get; set; } = 0.0;
    public string DefaultView { get; set; } = "overview";
    public string DefaultFinish { get; set; } = "clay";
    public string DefaultSize { get; set; } = "small";
    public int MaxQuantity { get; set; } = 9;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<ProductDetail>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Read-Only Inspection Properties ----
    public string ActiveView => _activeView;
    public string ActiveNav => _activeNav;
    public string SelectedVariantKey => _selectedVariantKey;
    public string ActiveOverviewPhotoId => _activeOverviewPhotoId;
    public string DraftName => _draft.Name;
    public string DraftSummary => _draft.Summary;
    public string DraftStatus => _draft.Status;
    public IReadOnlyList<string> DraftTags => _draft.Tags;
    public IReadOnlyList<string> DraftChannels => _draft.Channels;
    public IReadOnlyList<ProductPhotoSpec> DraftImages => _draft.Images;
    public int DirtyChangeCount => ComputeDirtyChangeCount();
    public bool IsDirty => DirtyChangeCount > 0;
    public string UpdatedLabel => _updatedLabel;
    public bool ShowCost => _showCost;
    public bool TransferReceived => _transferReceived;
    public IReadOnlyList<ProductActivityRecord> Activity => _activity;
    public int AnalyticsRangeDays => _analyticsRangeDays;
    public string AnalyticsMetric => _analyticsMetric;
    public int? HoveredAnalyticsBarIndex => _hoveredBarIndex ?? _pinnedBarIndex;
    public string StorefrontDevice => _storefrontDevice;
    public string StorefrontFinishId => _storefrontFinishId;
    public string StorefrontSizeId => _storefrontSizeId;
    public int StorefrontSlideIndex => _storefrontSlideIndex;
    public int StorefrontQuantity => _storefrontQuantity;
    public bool IsWishlisted => _wishlisted;
    public bool IsBagOpen => _bagOpen;
    public bool IsLightboxOpen => _lightboxOpen;
    public int BagItemCount => ComputeBagCount();
    public int BagSubtotal => ComputeBagSubtotal();
    public IReadOnlyList<StorefrontBagItem> BagItems => _bagItems;
    public int? ReviewStarFilter => _reviewStarFilter;
    public string ReviewSort => _reviewSort;
    public string? ToastMessage => _toastMessage;
    public int TotalOnHand
    {
        get
        {
            int sum = 0;
            for (int i = 0; i < _variantKeys.Count; i++) sum += GetOnHand(_variantKeys[i]);
            return sum;
        }
    }

    public int TotalCommitted
    {
        get
        {
            int sum = 0;
            for (int i = 0; i < _variantKeys.Count; i++) sum += GetCommitted(_variantKeys[i]);
            return sum;
        }
    }

    public int TotalAvailable => TotalOnHand - TotalCommitted;

    public int TotalIncoming
    {
        get
        {
            if (_transferReceived) return 0;
            int sum = 0;
            foreach (var kv in DefaultTransfer.Items) sum += kv.Value;
            return sum;
        }
    }

    public int LowOrOutVariantCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _variantKeys.Count; i++)
            {
                if (!string.Equals(GetStockLevel(_variantKeys[i]), "in", StringComparison.Ordinal)) count++;
            }
            return count;
        }
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Public Static Calculations & Formatting

    /// <summary>Formats whole-dollar USD currency using InvariantCulture (e.g. <c>$180</c>, <c>$15,240</c>).</summary>
    public static string FormatMoney(double amount)
    {
        string sign = amount < 0 ? "-" : "";
        return sign + "$" + Math.Round(Math.Abs(amount), MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture);
    }

    /// <summary>Formats an integer with InvariantCulture thousands separators.</summary>
    public static string FormatInt(int value)
        => value.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>Formats a person slug (e.g. <c>sofia-ramirez</c>) into display case (<c>Sofia Ramirez</c>).</summary>
    public static string FormatPersonName(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug)) return "";
        var parts = slug.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var sb = new StringBuilder(slug.Length);
        for (int i = 0; i < parts.Length; i++)
        {
            if (i > 0) sb.Append(' ');
            sb.Append(char.ToUpperInvariant(parts[i][0]));
            if (parts[i].Length > 1) sb.Append(parts[i][1..]);
        }
        return sb.ToString();
    }

    /// <summary>Computes stock level token (<c>in</c>, <c>low</c>, <c>out</c>) matching official <c>W()</c>.</summary>
    public static string ComputeStockLevel(int available, ProductVariantState variant)
    {
        if (!variant.Track) return "in";
        if (available <= 0) return variant.Oversell ? "low" : "out";
        if (available <= 5) return "low";
        return "in";
    }

    /// <summary>Formats human-readable stock status label matching official <c>E()</c>.</summary>
    public static string FormatStockStatus(string level, ProductVariantState variant, int available)
    {
        if (!variant.Track) return "Not tracked";
        if (string.Equals(level, "out", StringComparison.Ordinal)) return "Sold out";
        if (available <= 0) return "Backorder";
        if (string.Equals(level, "low", StringComparison.Ordinal)) return "Low, " + available.ToString(CultureInfo.InvariantCulture) + " left";
        return "In stock";
    }

    /// <summary>Formats an analytics date at index <paramref name="dayIndex"/> within the 90-day window.</summary>
    public static string FormatAnalyticsDay(int dayIndex, int totalDays, bool includeWeekday = false)
    {
        var date = AnalyticsLastDay.AddDays(-(totalDays - 1 - dayIndex));
        return includeWeekday
            ? date.ToString("ddd, MMM d", CultureInfo.InvariantCulture)
            : date.ToString("MMM d", CultureInfo.InvariantCulture);
    }

    // ----------------------------------------------------------------- Public Query Helpers

    public ProductVariantState GetVariant(string key)
        => _draft.Variants.TryGetValue(key, out var v) ? v : _draft.Variants[_variantKeys[0]];

    public int GetLocationStock(string variantKey, string locationId)
        => _stock.TryGetValue(variantKey, out var map) && map.TryGetValue(locationId, out int qty) ? qty : 0;

    public int GetOnHand(string variantKey)
    {
        if (!_stock.TryGetValue(variantKey, out var map)) return 0;
        int sum = 0;
        foreach (var kv in map) sum += kv.Value;
        return sum;
    }

    public int GetCommitted(string variantKey)
        => s_defaultCommitted.TryGetValue(variantKey, out int c) ? c : 0;

    public int GetAvailable(string variantKey)
        => GetOnHand(variantKey) - GetCommitted(variantKey);

    public string GetStockLevel(string variantKey)
        => ComputeStockLevel(GetAvailable(variantKey), GetVariant(variantKey));

    public bool IsVariantSoldOut(string variantKey)
    {
        if (!_draft.Variants.TryGetValue(variantKey, out var v)) return true;
        return string.Equals(ComputeStockLevel(GetAvailable(variantKey), v), "out", StringComparison.Ordinal);
    }

    public string GetVariantDisplayName(string variantKey)
    {
        int sep = variantKey.IndexOf(':');
        string fId = sep > 0 ? variantKey[..sep] : variantKey;
        string sId = sep > 0 && sep + 1 < variantKey.Length ? variantKey[(sep + 1)..] : "";
        string fName = DefaultFinishes.FirstOrDefault(f => string.Equals(f.Id, fId, StringComparison.Ordinal))?.Name ?? fId;
        string sName = DefaultSizes.FirstOrDefault(s => string.Equals(s.Id, sId, StringComparison.Ordinal))?.Name ?? sId;
        return fName + ", " + sName;
    }

    public bool IsAccordionOpen(string sectionId) => _openAccordions.Contains(sectionId);
    public bool IsVariantNotified(string variantKey) => _notifiedVariants.Contains(variantKey);

    // ----------------------------------------------------------------- Public Interactive Actions (0 Root Rebuilds!)

    /// <summary>Switches active product tab (<c>overview</c>, <c>inventory</c>, <c>analytics</c>, <c>storefront</c>).</summary>
    public void SetView(string view)
    {
        if (view is not ("overview" or "inventory" or "analytics" or "storefront")) view = "overview";
        if (string.Equals(_activeView, view, StringComparison.Ordinal) && string.Equals(_activeNav, "products", StringComparison.Ordinal)) return;

        _activeNav = "products";
        _activeView = view;
        _narrowSidebarOpen = false;
        if (view == "analytics")
        {
            _hoveredBarIndex = null;
            _pinnedBarIndex = null;
            StartChartReveal();
        }
        BumpSidebar();
        BumpHeader();
        BumpMain();
        BumpVariant();
        _announcement.Value = "Viewing " + view;
    }

    /// <summary>Navigates sidebar section (<c>products</c>, <c>products-list</c>, <c>home</c>, <c>orders</c>, <c>inventory</c>, <c>customers</c>, <c>discounts</c>, <c>analytics</c>, or <c>product:&lt;id&gt;</c>).</summary>
    public void SetNavSection(string navId)
    {
        if (string.IsNullOrWhiteSpace(navId)) navId = "products";
        if (string.Equals(_activeNav, navId, StringComparison.Ordinal)) return;

        _activeNav = navId;
        _narrowSidebarOpen = false;
        BumpSidebar();
        BumpHeader();
        BumpMain();
        BumpVariant();
    }

    public void SetNarrowSidebarOpen(bool open)
    {
        if (_narrowSidebarOpen == open) return;
        _narrowSidebarOpen = open;
        if (open) _narrowVariantOpen = false;
        BumpSidebar();
        BumpVariant();
    }

    public void SetNarrowVariantOpen(bool open)
    {
        if (_narrowVariantOpen == open) return;
        _narrowVariantOpen = open;
        if (open) _narrowSidebarOpen = false;
        BumpVariant();
        BumpSidebar();
    }

    /// <summary>Updates draft product title (falls back to default if blurred empty).</summary>
    public void SetProductTitle(string title)
    {
        string next = title ?? "";
        if (string.Equals(_draft.Name, next, StringComparison.Ordinal)) return;
        _draft = _draft with { Name = next };
        _saveState = "idle";
        BumpSidebar();
        BumpHeader();
        BumpMain();
    }

    /// <summary>Updates draft product status (<c>active</c>, <c>draft</c>, <c>archived</c>).</summary>
    public void SetProductStatus(string status)
    {
        if (status is not ("active" or "draft" or "archived")) return;
        if (string.Equals(_draft.Status, status, StringComparison.Ordinal)) return;
        _draft = _draft with { Status = status };
        _saveState = "idle";
        BumpSidebar();
        BumpHeader();
        BumpMain();
        _announcement.Value = "Status set to " + status;
    }

    /// <summary>Updates draft product summary description.</summary>
    public void SetProductSummary(string summary)
    {
        string next = summary ?? "";
        if (string.Equals(_draft.Summary, next, StringComparison.Ordinal)) return;
        _draft = _draft with { Summary = next };
        _saveState = "idle";
        BumpHeader();
        BumpMain();
    }

    /// <summary>Adds a capitalized tag to the product draft.</summary>
    public void AddTag(string rawTag)
    {
        string trimmed = (rawTag ?? "").Trim();
        if (string.IsNullOrEmpty(trimmed)) return;
        string normalized = char.ToUpperInvariant(trimmed[0]) + (trimmed.Length > 1 ? trimmed[1..] : "");
        if (_draft.Tags.Any(t => string.Equals(t, normalized, StringComparison.OrdinalIgnoreCase))) return;

        var next = new List<string>(_draft.Tags) { normalized };
        _draft = _draft with { Tags = next };
        _tagDraftInput = "";
        _saveState = "idle";
        BumpHeader();
        BumpMain();
    }

    /// <summary>Removes a tag from the product draft.</summary>
    public void RemoveTag(string tag)
    {
        var next = _draft.Tags.Where(t => !string.Equals(t, tag, StringComparison.Ordinal)).ToList();
        if (next.Count == _draft.Tags.Count) return;
        _draft = _draft with { Tags = next };
        _saveState = "idle";
        BumpHeader();
        BumpMain();
    }

    /// <summary>Toggles listing on a sales channel (<c>online</c>, <c>instagram</c>, <c>tiktok</c>, <c>amazon</c>).</summary>
    public void ToggleChannel(string channelId, bool enabled)
    {
        var next = enabled
            ? s_allChannels.Where(c => string.Equals(c, channelId, StringComparison.Ordinal) || _draft.Channels.Contains(c, StringComparer.Ordinal)).ToList()
            : _draft.Channels.Where(c => !string.Equals(c, channelId, StringComparison.Ordinal)).ToList();
        if (next.SequenceEqual(_draft.Channels, StringComparer.Ordinal)) return;
        _draft = _draft with { Channels = next };
        _saveState = "idle";
        BumpHeader();
        BumpMain();
    }

    /// <summary>Selects a photo on the Overview media stage with smooth crossfade.</summary>
    public void SelectOverviewPhoto(string photoId)
    {
        if (!_draft.Images.Any(p => string.Equals(p.Id, photoId, StringComparison.Ordinal))) return;
        if (string.Equals(_activeOverviewPhotoId, photoId, StringComparison.Ordinal)) return;

        _prevOverviewPhotoId = _activeOverviewPhotoId;
        _activeOverviewPhotoId = photoId;
        StartGalleryFade();
        BumpMain();
    }

    /// <summary>Promotes a photo to index 0 (cover photo).</summary>
    public void MakeCoverPhoto(string photoId)
    {
        int idx = _draft.Images.FindIndex(p => string.Equals(p.Id, photoId, StringComparison.Ordinal));
        if (idx <= 0) return;
        MovePhoto(idx, 0);
        ShowToast("Set as cover photo");
    }

    /// <summary>Moves a photo within the Overview gallery order.</summary>
    public void MovePhoto(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= _draft.Images.Count || toIndex < 0 || toIndex >= _draft.Images.Count || fromIndex == toIndex) return;
        var next = new List<ProductPhotoSpec>(_draft.Images);
        var item = next[fromIndex];
        next.RemoveAt(fromIndex);
        next.Insert(toIndex, item);
        _draft = _draft with { Images = next };
        _saveState = "idle";
        BumpSidebar();
        BumpHeader();
        BumpMain();
    }

    /// <summary>Removes a photo from the product gallery (minimum 1 photo enforced).</summary>
    public void RemovePhoto(string photoId)
    {
        if (_draft.Images.Count <= 1)
        {
            ShowToast("A product needs at least one photo");
            return;
        }
        int idx = _draft.Images.FindIndex(p => string.Equals(p.Id, photoId, StringComparison.Ordinal));
        if (idx < 0) return;
        var next = _draft.Images.Where(p => !string.Equals(p.Id, photoId, StringComparison.Ordinal)).ToList();
        _draft = _draft with { Images = next };
        _prevOverviewPhotoId = _activeOverviewPhotoId;
        _activeOverviewPhotoId = next[Math.Min(idx, next.Count - 1)].Id;
        _saveState = "idle";
        StartGalleryFade();
        BumpSidebar();
        BumpHeader();
        BumpMain();
        ShowToast("Photo removed");
    }

    /// <summary>Adds the next unused photo from the studio library (up to 8 photos).</summary>
    public void AddExtraPhoto()
    {
        var candidate = ExtraPhotoLibrary.FirstOrDefault(p => !_draft.Images.Any(x => string.Equals(x.Id, p.Id, StringComparison.Ordinal)));
        if (candidate is null || _draft.Images.Count >= 8)
        {
            ShowToast("Up to 8 photos in this preview");
            return;
        }
        var next = new List<ProductPhotoSpec>(_draft.Images) { candidate };
        _draft = _draft with { Images = next };
        _prevOverviewPhotoId = _activeOverviewPhotoId;
        _activeOverviewPhotoId = candidate.Id;
        _saveState = "idle";
        StartGalleryFade();
        BumpHeader();
        BumpMain();
    }

    /// <summary>Selects a variant for inspection and editing in the right Variant panel.</summary>
    public void SelectVariant(string variantKey, bool openNarrowPanel = false)
    {
        if (!_draft.Variants.ContainsKey(variantKey)) return;
        bool changed = !string.Equals(_selectedVariantKey, variantKey, StringComparison.Ordinal);
        _selectedVariantKey = variantKey;
        if (openNarrowPanel) _narrowVariantOpen = true;
        if (changed || openNarrowPanel)
        {
            BumpMain();
            BumpVariant();
            _announcement.Value = "Selected variant " + GetVariantDisplayName(variantKey);
        }
    }

    /// <summary>Steps to the next (+1) or previous (-1) variant (used by J/K shortcuts and panel arrows).</summary>
    public void StepVariant(int delta)
    {
        int idx = _variantKeys.IndexOf(_selectedVariantKey);
        if (idx < 0) idx = 0;
        int next = (idx + delta + _variantKeys.Count) % _variantKeys.Count;
        SelectVariant(_variantKeys[next]);
    }

    public void SetVariantFinishFilter(string finishId)
    {
        if (string.Equals(_variantFinishFilter, finishId, StringComparison.Ordinal)) return;
        _variantFinishFilter = finishId;
        BumpMain();
    }

    public void SetLowStockOnly(bool lowOnly)
    {
        if (_lowStockOnly == lowOnly) return;
        _lowStockOnly = lowOnly;
        BumpMain();
    }

    public void PatchVariantPrice(string key, int price)
    {
        if (!_draft.Variants.TryGetValue(key, out var v)) return;
        int clamped = Math.Clamp(price, 0, 99999);
        if (v.Price == clamped) return;
        ReplaceVariant(key, v with { Price = clamped });
    }

    public void PatchVariantCompareAt(string key, int? compareAt)
    {
        if (!_draft.Variants.TryGetValue(key, out var v)) return;
        int? clamped = compareAt.HasValue ? Math.Clamp(compareAt.Value, 0, 99999) : null;
        if (v.CompareAt == clamped) return;
        ReplaceVariant(key, v with { CompareAt = clamped });
    }

    public void PatchVariantCost(string key, int cost)
    {
        if (!_draft.Variants.TryGetValue(key, out var v)) return;
        int clamped = Math.Clamp(cost, 0, 99999);
        if (v.Cost == clamped) return;
        ReplaceVariant(key, v with { Cost = clamped });
    }

    public void PatchVariantSku(string key, string sku)
    {
        if (!_draft.Variants.TryGetValue(key, out var v)) return;
        string clean = (sku ?? "").ToUpperInvariant();
        if (string.Equals(v.Sku, clean, StringComparison.Ordinal)) return;
        ReplaceVariant(key, v with { Sku = clean });
    }

    public void PatchVariantBarcode(string key, string barcode)
    {
        if (!_draft.Variants.TryGetValue(key, out var v)) return;
        var sb = new StringBuilder(13);
        if (barcode is not null)
        {
            for (int i = 0; i < barcode.Length && sb.Length < 13; i++)
            {
                if (char.IsDigit(barcode[i])) sb.Append(barcode[i]);
            }
        }
        string clean = sb.ToString();
        if (string.Equals(v.Barcode, clean, StringComparison.Ordinal)) return;
        ReplaceVariant(key, v with { Barcode = clean });
    }

    public void PatchVariantTrack(string key, bool track)
    {
        if (!_draft.Variants.TryGetValue(key, out var v) || v.Track == track) return;
        ReplaceVariant(key, v with { Track = track });
    }

    public void PatchVariantOversell(string key, bool oversell)
    {
        if (!_draft.Variants.TryGetValue(key, out var v) || v.Oversell == oversell) return;
        ReplaceVariant(key, v with { Oversell = oversell });
    }

    /// <summary>Updates stock units for a variant at a location and records/coalesces an Inventory History entry.</summary>
    public void SetLocationStock(string variantKey, string locationId, int units)
    {
        int clamped = Math.Clamp(units, 0, 999);
        if (!_stock.TryGetValue(variantKey, out var locMap)) return;
        int prev = locMap.TryGetValue(locationId, out int p) ? p : 0;
        if (prev == clamped) return;

        locMap[locationId] = clamped;
        string cell = variantKey + "@" + locationId;
        string locName = DefaultLocations.FirstOrDefault(l => string.Equals(l.Id, locationId, StringComparison.Ordinal))?.Name ?? locationId;

        if (string.Equals(_lastStockAdjCell, cell, StringComparison.Ordinal))
        {
            int delta = clamped - _lastStockAdjFrom;
            string text = "set " + GetVariantDisplayName(variantKey) + " at " + locName + " to " + clamped.ToString(CultureInfo.InvariantCulture)
                + " (" + (delta >= 0 ? "+" : "") + delta.ToString(CultureInfo.InvariantCulture) + ")";
            for (int i = 0; i < _activity.Count; i++)
            {
                if (string.Equals(_activity[i].Id, _lastStockAdjId, StringComparison.Ordinal))
                {
                    _activity[i] = _activity[i] with { Text = text, When = "Nov 12, 2:24 pm" };
                    break;
                }
            }
        }
        else
        {
            int delta = clamped - prev;
            string id = NextId("adj");
            _lastStockAdjCell = cell;
            _lastStockAdjId = id;
            _lastStockAdjFrom = prev;
            string text = "set " + GetVariantDisplayName(variantKey) + " at " + locName + " to " + clamped.ToString(CultureInfo.InvariantCulture)
                + " (" + (delta >= 0 ? "+" : "") + delta.ToString(CultureInfo.InvariantCulture) + ")";
            _activity.Insert(0, new ProductActivityRecord(id, AccountId, text, "Nov 12, 2:24 pm"));
        }

        BumpSidebar();
        BumpMain();
        BumpVariant();
    }

    /// <summary>Marks inbound Transfer T-0193 received, adding 12 Oat Large and 8 Charcoal Large to Brooklyn warehouse.</summary>
    public void ReceiveTransfer()
    {
        if (_transferReceived) return;
        _transferReceived = true;
        _lastStockAdjCell = "";

        int added = 0;
        foreach (var kv in DefaultTransfer.Items)
        {
            if (_stock.TryGetValue(kv.Key, out var locMap))
            {
                int cur = locMap.TryGetValue(DefaultTransfer.ToLocationId, out int c) ? c : 0;
                locMap[DefaultTransfer.ToLocationId] = cur + kv.Value;
                added += kv.Value;
            }
        }

        string destName = DefaultLocations.FirstOrDefault(l => string.Equals(l.Id, DefaultTransfer.ToLocationId, StringComparison.Ordinal))?.Name ?? DefaultTransfer.ToLocationId;
        _activity.Insert(0, new ProductActivityRecord(
            NextId("rcv"),
            AccountId,
            "received transfer " + DefaultTransfer.Id + ", " + added.ToString(CultureInfo.InvariantCulture) + " units at " + destName,
            "Nov 12, 2:25 pm"));

        BumpSidebar();
        BumpMain();
        BumpVariant();
        ShowToast(added.ToString(CultureInfo.InvariantCulture) + " units added from " + DefaultTransfer.Id);
    }

    /// <summary>Persists unsaved draft edits, clears dirty count, and logs a save event in History.</summary>
    public void SaveChanges()
    {
        int changes = ComputeDirtyChangeCount();
        if (changes <= 0) return;

        if (string.IsNullOrWhiteSpace(_draft.Name))
        {
            _draft = _draft with { Name = ProductName };
        }

        _saved = _draft.DeepCopy();
        _updatedLabel = "just now";
        _saveState = "saved";
        _lastStockAdjCell = "";

        _activity.Insert(0, new ProductActivityRecord(
            NextId("save"),
            AccountId,
            "saved " + changes.ToString(CultureInfo.InvariantCulture) + (changes == 1 ? " change" : " changes") + " to the product",
            "Nov 12, 2:26 pm"));

        BumpSidebar();
        BumpHeader();
        BumpMain();
        BumpVariant();
        ShowToast("Saved " + changes.ToString(CultureInfo.InvariantCulture) + (changes == 1 ? " change" : " changes"));
    }

    /// <summary>Discards unsaved draft edits and restores the last saved snapshot.</summary>
    public void DiscardChanges()
    {
        if (!IsDirty) return;
        _draft = _saved.DeepCopy();
        if (!_draft.Images.Any(p => string.Equals(p.Id, _activeOverviewPhotoId, StringComparison.Ordinal)))
        {
            _activeOverviewPhotoId = _draft.Images[0].Id;
        }
        _saveState = "idle";
        BumpSidebar();
        BumpHeader();
        BumpMain();
        BumpVariant();
        ShowToast("Changes discarded");
    }

    /// <summary>Resets all product edits, inventory adjustments, transfer state, and bag to initial official demo data.</summary>
    public void ResetDemoData()
    {
        InitializeDemoState();
        _activeNav = "products";
        _activeView = "overview";
        _selectedVariantKey = _variantKeys[0];
        _storefrontFinishId = DefaultFinishes[0].Id;
        _storefrontSizeId = DefaultSizes[0].Id;
        _storefrontSlideIndex = 0;
        _carouselPos = 0;
        _carouselTarget = 0;
        _storefrontQuantity = 1;
        _wishlisted = false;
        _addButtonState = "idle";
        _notifiedVariants.Clear();
        _bagItems.Clear();
        _bagOpen = false;
        _lightboxOpen = false;
        _reviewStarFilter = null;
        _reviewSort = "helpful";
        _analyticsRangeDays = 30;
        _analyticsMetric = "revenue";
        _hoveredBarIndex = null;
        _pinnedBarIndex = null;
        _narrowSidebarOpen = false;
        _narrowVariantOpen = false;

        BumpAll();
        ShowToast("Demo data reset");
    }

    public void ToggleShowCost()
    {
        _showCost = !_showCost;
        BumpSidebar();
        BumpVariant();
    }

    public void CopyProductLink()
    {
        ShowToast("Product link copied");
    }

    // ---- Analytics Actions ----

    public void SetAnalyticsRange(int days)
    {
        if (days is not (7 or 30 or 90)) days = 30;
        if (_analyticsRangeDays == days) return;
        _analyticsRangeDays = days;
        _hoveredBarIndex = null;
        _pinnedBarIndex = null;
        StartChartReveal();
        BumpMain();
    }

    public void SetAnalyticsMetric(string metric)
    {
        if (metric is not ("revenue" or "units" or "views")) metric = "revenue";
        if (string.Equals(_analyticsMetric, metric, StringComparison.Ordinal)) return;
        _analyticsMetric = metric;
        _hoveredBarIndex = null;
        _pinnedBarIndex = null;
        StartChartReveal();
        BumpMain();
    }

    // ---- Storefront PDP Actions ----

    public void SetStorefrontDevice(string device)
    {
        if (device is not ("desktop" or "mobile")) device = "desktop";
        if (string.Equals(_storefrontDevice, device, StringComparison.Ordinal)) return;
        _storefrontDevice = device;
        BumpMain();
    }

    public void SelectStorefrontFinish(string finishId)
    {
        if (!DefaultFinishes.Any(f => string.Equals(f.Id, finishId, StringComparison.Ordinal))) return;
        if (string.Equals(_storefrontFinishId, finishId, StringComparison.Ordinal)) return;
        _storefrontFinishId = finishId;
        _addButtonState = "idle";
        _storefrontSlideIndex = 0;
        SnapOrAnimateCarousel(0);
        StartGalleryFade();
        BumpMain();
        _announcement.Value = "Selected finish " + GetFinishSpec(finishId).Name;
    }

    public void SelectStorefrontSize(string sizeId)
    {
        if (!DefaultSizes.Any(s => string.Equals(s.Id, sizeId, StringComparison.Ordinal))) return;
        if (string.Equals(_storefrontSizeId, sizeId, StringComparison.Ordinal)) return;
        _storefrontSizeId = sizeId;
        _addButtonState = "idle";
        StartGalleryFade();
        BumpMain();
        _announcement.Value = "Selected size " + GetSizeSpec(sizeId).Name;
    }

    public void SetStorefrontQuantity(int qty)
    {
        int max = Math.Max(1, MaxQuantity);
        int clamped = Math.Clamp(qty, 1, max);
        if (_storefrontQuantity == clamped) return;
        _storefrontQuantity = clamped;
        _addButtonState = "idle";
        BumpMain();
    }

    public void SelectStorefrontSlide(int index)
    {
        var imgs = GetStorefrontImages(_storefrontFinishId);
        int clamped = Math.Clamp(index, 0, Math.Max(0, imgs.Count - 1));
        _storefrontSlideIndex = clamped;
        SnapOrAnimateCarousel(clamped);
        BumpMain();
    }

    public void StepStorefrontSlide(int delta)
        => SelectStorefrontSlide(_storefrontSlideIndex + delta);

    public void ToggleWishlist()
    {
        _wishlisted = !_wishlisted;
        BumpMain();
        ShowToast(_wishlisted ? "Saved to wishlist" : "Removed from wishlist");
    }

    /// <summary>Adds the currently selected storefront finish/size/quantity to the shopping bag.</summary>
    public void AddToBag()
    {
        string key = _storefrontFinishId + ":" + _storefrontSizeId;
        if (IsVariantSoldOut(key)) return;

        var finish = GetFinishSpec(_storefrontFinishId);
        var size = GetSizeSpec(_storefrontSizeId);
        var variant = GetVariant(key);
        var imgs = GetStorefrontImages(_storefrontFinishId);
        string imageId = imgs.Count > 0 ? imgs[0].Id : "ceramic-lamp";

        int existingIdx = _bagItems.FindIndex(b => string.Equals(b.VariantKey, key, StringComparison.Ordinal));
        if (existingIdx >= 0)
        {
            var cur = _bagItems[existingIdx];
            _bagItems[existingIdx] = cur with { UnitPrice = variant.Price, Quantity = Math.Min(99, cur.Quantity + _storefrontQuantity) };
        }
        else
        {
            _bagItems.Add(new StorefrontBagItem(
                key,
                string.IsNullOrWhiteSpace(_draft.Name) ? ProductName : _draft.Name,
                finish.Name,
                size.Name,
                finish.SwatchHex,
                imageId,
                variant.Price,
                _storefrontQuantity));
        }

        _addButtonState = "added";
        BumpMain();
        BumpBag();
        ShowToast(_storefrontQuantity.ToString(CultureInfo.InvariantCulture) + " " + (_draft.Name.Length > 0 ? _draft.Name : ProductName) + " added to bag");
    }

    /// <summary>Registers a back-in-stock notification request for the currently selected sold-out storefront variant.</summary>
    public void RequestBackInStockNotify()
    {
        string key = _storefrontFinishId + ":" + _storefrontSizeId;
        if (!IsVariantSoldOut(key) || _notifiedVariants.Contains(key)) return;
        _notifiedVariants.Add(key);
        BumpMain();
        var finish = GetFinishSpec(_storefrontFinishId);
        var size = GetSizeSpec(_storefrontSizeId);
        ShowToast("We will email you when " + finish.Name + ", " + size.Name + " is back");
    }

    public void ToggleAccordion(string sectionId)
    {
        if (!_openAccordions.Remove(sectionId)) _openAccordions.Add(sectionId);
        BumpMain();
    }

    public void SetReviewStarFilter(int? stars)
    {
        if (_reviewStarFilter == stars) _reviewStarFilter = null;
        else _reviewStarFilter = stars;
        BumpMain();
    }

    public void SetReviewSort(string sort)
    {
        if (sort is not ("helpful" or "newest" or "highest")) sort = "helpful";
        if (string.Equals(_reviewSort, sort, StringComparison.Ordinal)) return;
        _reviewSort = sort;
        BumpMain();
    }

    public void SetBagOpen(bool open)
    {
        if (_bagOpen == open) return;
        _bagOpen = open;
        if (open) _lightboxOpen = false;
        BumpBag();
        BumpLightbox();
    }

    public void UpdateBagItemQuantity(string variantKey, int delta)
    {
        int idx = _bagItems.FindIndex(b => string.Equals(b.VariantKey, variantKey, StringComparison.Ordinal));
        if (idx < 0) return;
        int nextQty = _bagItems[idx].Quantity + delta;
        if (nextQty <= 0) _bagItems.RemoveAt(idx);
        else _bagItems[idx] = _bagItems[idx] with { Quantity = Math.Min(99, nextQty) };
        BumpMain();
        BumpBag();
    }

    public void RemoveBagItem(string variantKey)
    {
        int removed = _bagItems.RemoveAll(b => string.Equals(b.VariantKey, variantKey, StringComparison.Ordinal));
        if (removed == 0) return;
        BumpMain();
        BumpBag();
        ShowToast("Removed from bag");
    }

    public void CheckoutBag()
    {
        if (_bagItems.Count == 0) return;
        int count = ComputeBagCount();
        int total = ComputeBagSubtotal();
        _bagItems.Clear();
        _bagOpen = false;
        _addButtonState = "idle";
        BumpMain();
        BumpBag();
        ShowToast("Order preview placed · " + count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " item" : " items") + " (" + FormatMoney(total) + ")");
    }

    public void SetLightboxOpen(bool open, string? photoId = null, string? finishId = null, string? sizeId = null)
    {
        if (open)
        {
            _lightboxPhotoId = photoId ?? (_activeView == "storefront"
                ? GetStorefrontImages(_storefrontFinishId)[Math.Clamp(_storefrontSlideIndex, 0, Math.Max(0, GetStorefrontImages(_storefrontFinishId).Count - 1))].Id
                : _activeOverviewPhotoId);
            _lightboxFinishId = finishId ?? (_activeView == "storefront" ? _storefrontFinishId : GetVariant(_selectedVariantKey).FinishId);
            _lightboxSizeId = sizeId ?? (_activeView == "storefront" ? _storefrontSizeId : GetVariant(_selectedVariantKey).SizeId);
            _bagOpen = false;
        }
        _lightboxOpen = open;
        BumpLightbox();
        BumpBag();
    }

    public void DismissToast()
    {
        if (_toastMessage is null) return;
        _toastMessage = null;
        BumpToast();
    }

    // ---- Internal Test Helpers ----
    internal bool TryGetAnalyticsBarRect(int index, out Rect rect)
    {
        if (index >= 0 && index < _analyticsBarRects.Count)
        {
            rect = _analyticsBarRects[index];
            return true;
        }
        rect = default;
        return false;
    }

    internal Rect GetStorefrontNextHitRect() => _storefrontNextHit;
    internal Rect GetStorefrontPrevHitRect() => _storefrontPrevHit;

    // ----------------------------------------------------------------- Lifecycle & One-Time Root Build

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

        // 1. Desktop Docked Left Sidebar Leaf
        var sidebarLeaf = new SidebarLeaf
        {
            Owner = this,
            Version = _sidebarVersion,
            OverlayOnly = false,
        };

        // 2. Center Main Workspace Column (Header + Tabs + Active Tab Pane)
        var headerLeaf = new HeaderLeaf
        {
            Owner = this,
            Version = _headerVersion,
        };

        var mainLeaf = new MainContentLeaf
        {
            Owner = this,
            Version = _mainVersion,
        };

        var centerColumn = new Div
        {
            Class = "flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden bg-background",
            Children = [headerLeaf, mainLeaf],
        };

        // 3. Desktop Docked Right Variant Editor Panel Leaf
        var variantLeaf = new VariantPanelLeaf
        {
            Owner = this,
            Version = _variantVersion,
            OverlayOnly = false,
        };

        // 4. Slide-Over Overlays (placed AFTER main content so hit-testing always lands on overlays!)
        var narrowSidebarOverlay = new SidebarLeaf
        {
            Owner = this,
            Version = _sidebarVersion,
            OverlayOnly = true,
        };

        var narrowVariantOverlay = new VariantPanelLeaf
        {
            Owner = this,
            Version = _variantVersion,
            OverlayOnly = true,
        };

        var bagDrawerLeaf = new BagDrawerLeaf
        {
            Owner = this,
            Version = _bagVersion,
        };

        var lightboxLeaf = new LightboxLeaf
        {
            Owner = this,
            Version = _lightboxVersion,
        };

        var toastLeaf = new ToastLeaf
        {
            Owner = this,
            Version = _toastVersion,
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
            TabIndex = 0,
            OnKeyDown = _rootKeyDownDelegate,
            Children =
            [
                sidebarLeaf,
                centerColumn,
                variantLeaf,
                narrowSidebarOverlay,
                narrowVariantOverlay,
                bagDrawerLeaf,
                lightboxLeaf,
                toastLeaf,
                announcer,
            ],
        };

        return BlockParts.Style(
            root,
            "arc-screen-product-detail",
            "@container relative flex flex-row w-full h-[760px] min-w-0 overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting outline-none",
            Class,
            Rest);
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        _variantKeys.Clear();
        for (int f = 0; f < DefaultFinishes.Count; f++)
        {
            for (int s = 0; s < DefaultSizes.Count; s++)
            {
                _variantKeys.Add(DefaultFinishes[f].Id + ":" + DefaultSizes[s].Id);
            }
        }

        InitializeDemoState();

        string initView = DefaultView is ("overview" or "inventory" or "analytics" or "storefront") ? DefaultView : "overview";
        _activeView = initView;

        string initFinish = DefaultFinishes.Any(f => string.Equals(f.Id, DefaultFinish, StringComparison.Ordinal)) ? DefaultFinish : DefaultFinishes[0].Id;
        string initSize = DefaultSizes.Any(s => string.Equals(s.Id, DefaultSize, StringComparison.Ordinal)) ? DefaultSize : DefaultSizes[0].Id;
        _storefrontFinishId = initFinish;
        _storefrontSizeId = initSize;
        string initKey = initFinish + ":" + initSize;
        _selectedVariantKey = _variantKeys.Contains(initKey) ? initKey : _variantKeys[0];
    }

    private void InitializeDemoState()
    {
        var variants = new Dictionary<string, ProductVariantState>(StringComparer.Ordinal);
        long barcode = 0x5182397ba18L; // 5601234567704
        for (int f = 0; f < DefaultFinishes.Count; f++)
        {
            var fin = DefaultFinishes[f];
            for (int s = 0; s < DefaultSizes.Count; s++)
            {
                var sz = DefaultSizes[s];
                string key = fin.Id + ":" + sz.Id;
                barcode += 7;
                int basePrice = sz.Id == "small" && Price > 0 ? (int)Math.Round(Price) : sz.Price;
                int? baseCompare = sz.Id == "small" && CompareAtPrice > basePrice ? (int)Math.Round(CompareAtPrice) : null;
                int cost = sz.Id == "small" ? 64 : 88;
                string sku = DefaultSkuPrefix + "-" + Abbrev(fin.Id, 2) + "-" + Abbrev(sz.Id, 1);
                variants[key] = new ProductVariantState(
                    key,
                    fin.Id,
                    sz.Id,
                    basePrice,
                    baseCompare,
                    cost,
                    sku,
                    barcode.ToString(CultureInfo.InvariantCulture),
                    Track: true,
                    Oversell: false);
            }
        }

        // Deduplicate initial photos (first photo from each finish, then remaining, up to 6) matching official D()
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var images = new List<ProductPhotoSpec>(6);
        for (int f = 0; f < DefaultFinishes.Count; f++)
        {
            if (DefaultFinishes[f].Images.Count > 0 && seen.Add(DefaultFinishes[f].Images[0].Id))
            {
                images.Add(DefaultFinishes[f].Images[0]);
            }
        }
        for (int f = 0; f < DefaultFinishes.Count && images.Count < 6; f++)
        {
            for (int i = 1; i < DefaultFinishes[f].Images.Count && images.Count < 6; i++)
            {
                if (seen.Add(DefaultFinishes[f].Images[i].Id))
                {
                    images.Add(DefaultFinishes[f].Images[i]);
                }
            }
        }

        string initialName = string.IsNullOrWhiteSpace(ProductName) ? "Arch ceramic lamp" : ProductName;
        _saved = new DraftSnapshot(
            initialName,
            DefaultSummaryText,
            "active",
            ["Handmade", "Stoneware", "Holiday 2026"],
            ["online", "instagram"],
            images,
            variants);
        _draft = _saved.DeepCopy();
        _activeOverviewPhotoId = images[0].Id;
        _prevOverviewPhotoId = images[0].Id;

        _stock = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal)
        {
            ["clay:small"] = new(StringComparer.Ordinal) { ["porto"] = 14, ["brooklyn"] = 22 },
            ["clay:large"] = new(StringComparer.Ordinal) { ["porto"] = 6, ["brooklyn"] = 3 },
            ["oat:small"] = new(StringComparer.Ordinal) { ["porto"] = 8, ["brooklyn"] = 11 },
            ["oat:large"] = new(StringComparer.Ordinal) { ["porto"] = 2, ["brooklyn"] = 0 },
            ["charcoal:small"] = new(StringComparer.Ordinal) { ["porto"] = 5, ["brooklyn"] = 4 },
            ["charcoal:large"] = new(StringComparer.Ordinal) { ["porto"] = 0, ["brooklyn"] = 0 },
        };

        _activity = new List<ProductActivityRecord>(DefaultActivity);
        _transferReceived = false;
        _updatedLabel = DefaultUpdatedText;
        _saveState = "idle";
        _lastStockAdjCell = "";
        _galleryFadeProgress = 1.0;
        _chartReveal = 1.0;
    }

    // ----------------------------------------------------------------- 60Hz Animation Loop (Zero Idle Timers)

    private void StartGalleryFade()
    {
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _galleryFadeProgress = 1.0;
            _galleryFadeVel = 0;
            InvalidateActiveSurface();
            return;
        }
        _galleryFadeProgress = 0.0;
        _galleryFadeVel = 0;
        EnsureLoop();
    }

    private void SnapOrAnimateCarousel(int targetIndex)
    {
        _carouselTarget = targetIndex;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _carouselPos = targetIndex;
            _carouselVel = 0;
            InvalidateActiveSurface();
            return;
        }
        if (Math.Abs(_carouselPos - _carouselTarget) > 0.002)
        {
            EnsureLoop();
        }
        else
        {
            _carouselPos = targetIndex;
            InvalidateActiveSurface();
        }
    }

    private void StartChartReveal()
    {
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _chartReveal = 1.0;
            _chartRevealVel = 0;
            InvalidateActiveSurface();
            return;
        }
        _chartReveal = 0.12;
        _chartRevealVel = 0;
        EnsureLoop();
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

        double rawDt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        double dt = rawDt <= 0.0 ? 0.016 : Math.Clamp(rawDt, 1.0 / 240.0, 0.05);

        FrameTickCount++;
        bool anyMoving = false;

        // 1. Gallery crossfade spring
        if (_galleryFadeProgress < 1.0)
        {
            double disp = _galleryFadeProgress - 1.0;
            var (nextDisp, nextVel) = SpringSolver.Evaluate(ArcMotionPresets.Snappy, disp, _galleryFadeVel, dt);
            if (Math.Abs(nextDisp) <= 0.002 && Math.Abs(nextVel) <= 0.01)
            {
                _galleryFadeProgress = 1.0;
                _galleryFadeVel = 0;
            }
            else
            {
                _galleryFadeProgress = Math.Clamp(1.0 + nextDisp, 0.0, 1.0);
                _galleryFadeVel = nextVel;
                anyMoving = true;
            }
        }

        // 2. Storefront carousel slide spring
        if (!_carouselDragging && (Math.Abs(_carouselPos - _carouselTarget) > 0.002 || Math.Abs(_carouselVel) > 0.008))
        {
            double disp = _carouselPos - _carouselTarget;
            var (nextDisp, nextVel) = SpringSolver.Evaluate(ArcMotionPresets.Smooth, disp, _carouselVel, dt);
            if (Math.Abs(nextDisp) <= 0.002 && Math.Abs(nextVel) <= 0.008)
            {
                _carouselPos = _carouselTarget;
                _carouselVel = 0;
            }
            else
            {
                _carouselPos = _carouselTarget + nextDisp;
                _carouselVel = nextVel;
                anyMoving = true;
            }
        }

        // 3. Analytics bar chart reveal spring
        if (_chartReveal < 1.0)
        {
            double disp = _chartReveal - 1.0;
            var (nextDisp, nextVel) = SpringSolver.Evaluate(ArcMotionPresets.Smooth, disp, _chartRevealVel, dt);
            if (Math.Abs(nextDisp) <= 0.002 && Math.Abs(nextVel) <= 0.01)
            {
                _chartReveal = 1.0;
                _chartRevealVel = 0;
            }
            else
            {
                _chartReveal = Math.Clamp(1.0 + nextDisp, 0.0, 1.0);
                _chartRevealVel = nextVel;
                anyMoving = true;
            }
        }

        InvalidateActiveSurface();

        if (anyMoving)
        {
            _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void InvalidateActiveSurface()
    {
        if (_activeView == "overview") (_gallerySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        else if (_activeView == "analytics") (_analyticsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        else if (_activeView == "storefront") (_storefrontSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ----------------------------------------------------------------- DrawingSurface 1: Overview Studio Gallery

    private static Size MeasureOverviewGalleryCanvas(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0 ? ctx.AvailableWidth : 260f;
        return new Size(w, Math.Clamp(w, 180f, 272f));
    }

    private void PaintOverviewGalleryCanvas(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var engine = ctx.TextEngine;
        EnsureTextEngine(engine);

        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        var variant = GetVariant(_selectedVariantKey);
        string finishId = ResolveFinishForPhoto(_activeOverviewPhotoId, variant.FinishId);
        string sizeId = variant.SizeId;

        dc.Save();
        dc.ClipRoundRect(new RoundRect(bounds, 12f));

        PaintStudioScene(
            dc,
            engine,
            bounds,
            _activeOverviewPhotoId,
            finishId,
            sizeId,
            _overviewHovered ? _overviewLightX : 0.42f,
            _overviewHovered ? _overviewLightY : 0.30f,
            (float)_galleryFadeProgress,
            showSceneBadge: true);

        dc.Restore();
    }

    private void HandleOverviewGalleryPointerMove(PointerEvent e)
    {
        if (!TryToLocal(_gallerySurfaceRef.Current, e.Position, out var pt, out var rect)) return;
        float nx = Math.Clamp(pt.X / MathF.Max(1f, rect.Width), 0f, 1f);
        float ny = Math.Clamp(pt.Y / MathF.Max(1f, rect.Height), 0f, 1f);
        if (_overviewHovered && MathF.Abs(nx - _overviewLightX) < 0.002f && MathF.Abs(ny - _overviewLightY) < 0.002f) return;
        _overviewHovered = true;
        _overviewLightX = nx;
        _overviewLightY = ny;
        (_gallerySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandleOverviewGalleryPointerLeave(PointerEvent _)
    {
        if (!_overviewHovered) return;
        _overviewHovered = false;
        (_gallerySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandleOverviewGalleryPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        var variant = GetVariant(_selectedVariantKey);
        SetLightboxOpen(true, _activeOverviewPhotoId, ResolveFinishForPhoto(_activeOverviewPhotoId, variant.FinishId), variant.SizeId);
    }

    // ----------------------------------------------------------------- DrawingSurface 2: Analytics Daily Bar Chart

    private static Size MeasureAnalyticsChartCanvas(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0 ? ctx.AvailableWidth : 560f;
        return new Size(w, 224f);
    }

    private void PaintAnalyticsChartCanvas(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;

        EnsureTextEngine(engine);
        _analyticsBarRects.Clear();

        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 24f || h <= 24f) return;

        var series = ComputeAnalyticsSeries();
        int n = series.Values.Length;
        if (n == 0) return;

        double maxVal = 1.0;
        for (int i = 0; i < n; i++)
        {
            if (series.Values[i] > maxVal) maxVal = series.Values[i];
        }
        double axisMax = maxVal * 1.12;

        float leftGutter = 46f;
        float rightPad = 12f;
        float topPad = 14f;
        float bottomPad = 24f;
        float plotX = bounds.Left + leftGutter;
        float plotY = bounds.Top + topPad;
        float plotW = MathF.Max(40f, w - leftGutter - rightPad);
        float plotH = MathF.Max(40f, h - topPad - bottomPad);

        var paintMuted = new Paint(tokens.TextMuted);
        var paintFg = new Paint(tokens.Foreground);
        Color sky = isDark ? Oklch.ToColor(0.74, 0.14, 232) : Oklch.ToColor(0.56, 0.16, 232);
        Color barBase = ArcColor.LerpOklab(tokens.Surface, sky, 0.78);
        Color barDim = ArcColor.LerpOklab(tokens.Surface, sky, 0.30);

        dc.Save();

        // 1. Cached static chart backdrop (surface + batched Y-gridlines + Y-axis & X-axis labels)
        var backdropKey = new AnalyticsBackdropKey(
            (int)MathF.Round(w * 10f),
            (int)MathF.Round(h * 10f),
            isDark,
            n,
            _analyticsMetric,
            Math.Round(axisMax, 2));
        if (_cachedAnalyticsBackdrop is null || _analyticsBackdropKey != backdropKey)
        {
            _cacheDc.Reset(1024);
            var localBounds = new Rect(0f, 0f, w, h);
            float localPlotX = leftGutter;
            float localPlotY = topPad;
            _cacheDc.FillRect(localBounds, tokens.Surface);

            // Batch all 3 horizontal gridlines in a single FillRects command
            ReadOnlySpan<double> tickFracs = [1.0, 0.5, 0.0];
            Span<Rect> gridRects = stackalloc Rect[3];
            for (int t = 0; t < tickFracs.Length; t++)
            {
                float gy = localPlotY + plotH * (float)(1.0 - tickFracs[t]);
                gridRects[t] = new Rect(localPlotX, gy, plotW, 1f);
                double tickVal = Math.Round(axisMax * tickFracs[t], MidpointRounding.AwayFromZero);
                string tickStr = FormatMetricValue(tickVal, _analyticsMetric);
                var layout = GetCachedText(engine, tickStr, 10.5f, FontWeight.Normal, tabular: true, maxWidth: leftGutter - 8f, ellipsis: true);
                layout.Paint(_cacheDc, new Point(localPlotX - 8f - layout.Width, gy - layout.Height * 0.5f), paintMuted);
            }
            _cacheDc.FillRects(gridRects, tokens.BorderSubtle);

            // X-axis date ticks (stride matches official: 1 for 7d, 7 for 30d, 21 for 90d)
            float xGap = n <= 7 ? 14f : n <= 30 ? 3.5f : 1.5f;
            float xBarW = MathF.Max(1.5f, (plotW - xGap * (n - 1)) / n);
            int stride = n <= 7 ? 1 : n <= 30 ? 7 : 21;
            for (int i = 0; i < n; i++)
            {
                if ((n - 1 - i) % stride != 0) continue;
                float cx = localPlotX + i * (xBarW + xGap) + xBarW * 0.5f;
                var xLbl = GetCachedText(engine, series.Labels[i], 10.5f, FontWeight.Normal, tabular: false, maxWidth: 68f, ellipsis: false);
                float lx = Math.Clamp(cx - xLbl.Width * 0.5f, localPlotX, localPlotX + plotW - xLbl.Width);
                xLbl.Paint(_cacheDc, new Point(lx, localPlotY + plotH + 6f), paintMuted);
            }

            _cachedAnalyticsBackdrop = _cacheDc.Finish();
            _analyticsBackdropKey = backdropKey;
        }

        dc.Save();
        dc.Translate(bounds.Left, bounds.Top);
        dc.DrawDisplayList(_cachedAnalyticsBackdrop);
        dc.Restore();

        // 2. Daily bars — batched into a single FillRoundRects call (+1 FillRoundRect for active bar)
        float gap = n <= 7 ? 14f : n <= 30 ? 3.5f : 1.5f;
        float barW = MathF.Max(1.5f, (plotW - gap * (n - 1)) / n);
        int? activeIdx = _hoveredBarIndex ?? _pinnedBarIndex;
        float reveal = (float)_chartReveal;
        float barRadius = n <= 30 ? 3f : 1.5f;
        float hitStep = plotW / n;

        Rect[]? rentedBars = n > 128 ? System.Buffers.ArrayPool<Rect>.Shared.Rent(n) : null;
        Span<Rect> batchBars = rentedBars is not null ? rentedBars.AsSpan(0, n) : stackalloc Rect[n];
        int batchCount = 0;
        Rect activeBarRect = default;
        bool hasActiveBar = false;

        for (int i = 0; i < n; i++)
        {
            float bx = plotX + i * (barW + gap);
            float frac = (float)Math.Clamp(series.Values[i] / axisMax, 0.0, 1.0) * reveal;
            float bh = MathF.Max(2f, plotH * frac);
            float by = plotY + plotH - bh;
            var barRect = new Rect(bx, by, barW, bh);

            if (activeIdx.HasValue && activeIdx.Value == i)
            {
                activeBarRect = barRect;
                hasActiveBar = true;
            }
            else
            {
                batchBars[batchCount++] = barRect;
            }

            // Store hit rect in surface-local coordinates (full column height for easy scrubbing)
            _analyticsBarRects.Add(new Rect((plotX - bounds.Left) + i * hitStep, plotY - bounds.Top, hitStep, plotH));
        }

        if (batchCount > 0)
        {
            dc.FillRoundRects(batchBars[..batchCount], barRadius, activeIdx.HasValue ? barDim : barBase);
        }
        if (hasActiveBar)
        {
            dc.FillRoundRect(new RoundRect(activeBarRect, barRadius, barRadius, 1f, 1f), sky);
        }
        if (rentedBars is not null)
        {
            System.Buffers.ArrayPool<Rect>.Shared.Return(rentedBars);
        }

        // Floating tooltip card for hovered or pinned bar
        if (activeIdx is int idx && idx >= 0 && idx < n)
        {
            float cx = plotX + idx * (barW + gap) + barW * 0.5f;
            string dayStr = series.Labels[idx];
            string valStr = FormatMetricValue(series.Values[idx], _analyticsMetric);

            var dayLay = GetCachedText(engine, dayStr, 10.5f, FontWeight.Normal, tabular: false, maxWidth: 110f, ellipsis: true);
            var valLay = GetCachedText(engine, valStr, 12f, FontWeight.SemiBold, tabular: true, maxWidth: 110f, ellipsis: true);
            float tipW = MathF.Max(92f, MathF.Max(dayLay.Width, valLay.Width) + 20f);
            float tipH = 38f;
            float tipX = Math.Clamp(cx - tipW * 0.5f, plotX + 4f, plotX + plotW - tipW - 4f);
            float tipY = bounds.Top + 4f;
            var tipRect = new Rect(tipX, tipY, tipW, tipH);

            dc.FillRoundRect(new RoundRect(tipRect, 8f), tokens.SurfaceRaised);
            dc.StrokeRoundRect(new RoundRect(tipRect, 8f), tokens.Border, s_thinStroke);
            dayLay.Paint(dc, new Point(tipX + 10f, tipY + 5f), paintMuted);
            valLay.Paint(dc, new Point(tipX + 10f, tipY + 19f), paintFg);
        }

        dc.Restore();
    }

    private void HandleAnalyticsPointerMove(PointerEvent e)
    {
        if (!TryToLocal(_analyticsSurfaceRef.Current, e.Position, out var pt, out _)) return;
        int? hit = HitTestAnalyticsBar(pt);
        if (hit != _hoveredBarIndex)
        {
            _hoveredBarIndex = hit;
            (_analyticsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void HandleAnalyticsPointerLeave(PointerEvent _)
    {
        if (_hoveredBarIndex is not null)
        {
            _hoveredBarIndex = null;
            (_analyticsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void HandleAnalyticsPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        if (!TryToLocal(_analyticsSurfaceRef.Current, e.Position, out var pt, out _)) return;
        int? hit = HitTestAnalyticsBar(pt);
        if (hit is int idx)
        {
            _pinnedBarIndex = _pinnedBarIndex == idx ? null : idx;
            (_analyticsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private int? HitTestAnalyticsBar(Point localPt)
    {
        for (int i = 0; i < _analyticsBarRects.Count; i++)
        {
            if (_analyticsBarRects[i].Contains(localPt)) return i;
        }
        return null;
    }

    // ----------------------------------------------------------------- DrawingSurface 3: Storefront Gallery Carousel

    private static Size MeasureStorefrontGalleryCanvas(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0 ? ctx.AvailableWidth : 400f;
        float h = w < 380f ? w : Math.Clamp(w * 1.05f, 320f, 440f);
        return new Size(w, h);
    }

    private void PaintStorefrontGalleryCanvas(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();

        EnsureTextEngine(engine);
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        _storefrontCanvasWidth = bounds.Width;
        var imgs = GetStorefrontImages(_storefrontFinishId);
        int count = imgs.Count;
        if (count == 0) return;

        float slideW = bounds.Width;
        float dragSlides = _carouselDragging ? -_carouselDragOffsetPx / MathF.Max(1f, slideW) : 0f;
        double currentPos = _carouselPos + dragSlides;

        dc.Save();
        dc.ClipRoundRect(new RoundRect(bounds, 14f));

        // Paint visible slides (at most 2 during horizontal spring slide or drag)
        int firstVis = Math.Clamp((int)Math.Floor(currentPos), 0, count - 1);
        int lastVis = Math.Clamp((int)Math.Ceiling(currentPos), 0, count - 1);

        for (int i = firstVis; i <= lastVis; i++)
        {
            float offsetX = (float)((i - currentPos) * slideW);
            var slideRect = new Rect(bounds.Left + offsetX, bounds.Top, slideW, bounds.Height);
            PaintStudioScene(
                dc,
                engine,
                slideRect,
                imgs[i].Id,
                _storefrontFinishId,
                _storefrontSizeId,
                _storefrontHovered ? _storefrontLightX : 0.44f,
                _storefrontHovered ? _storefrontLightY : 0.28f,
                (float)_galleryFadeProgress,
                showSceneBadge: true);
        }

        // Subtle carousel prev/next arrow pills on canvas + counter badge (matching official e9)
        if (count > 1)
        {
            float btnSz = 34f;
            float btnY = bounds.Top + (bounds.Height - btnSz) * 0.5f;
            var prevRect = new Rect(bounds.Left + 12f, btnY, btnSz, btnSz);
            var nextRect = new Rect(bounds.Right - 12f - btnSz, btnY, btnSz, btnSz);
            _storefrontPrevHit = new Rect(prevRect.Left - bounds.Left, prevRect.Top - bounds.Top, btnSz, btnSz);
            _storefrontNextHit = new Rect(nextRect.Left - bounds.Left, nextRect.Top - bounds.Top, btnSz, btnSz);

            Color pillBg = ArcColor.WithOpacity(tokens.Surface, 0.86);
            if (_storefrontSlideIndex > 0)
            {
                dc.FillRoundRect(new RoundRect(prevRect, btnSz * 0.5f), pillBg);
                dc.StrokeRoundRect(new RoundRect(prevRect, btnSz * 0.5f), ArcColor.WithOpacity(tokens.Foreground, 0.10), s_thinStroke);
                DrawChevron(dc, prevRect.Center, -1f, tokens.Foreground);
            }
            if (_storefrontSlideIndex < count - 1)
            {
                dc.FillRoundRect(new RoundRect(nextRect, btnSz * 0.5f), pillBg);
                dc.StrokeRoundRect(new RoundRect(nextRect, btnSz * 0.5f), ArcColor.WithOpacity(tokens.Foreground, 0.10), s_thinStroke);
                DrawChevron(dc, nextRect.Center, 1f, tokens.Foreground);
            }

            // Bottom-right "1 / 4" counter pill
            string counterText = (_storefrontSlideIndex + 1).ToString(CultureInfo.InvariantCulture) + " / " + count.ToString(CultureInfo.InvariantCulture);
            var cLay = GetCachedText(engine, counterText, 11f, FontWeight.Medium, tabular: true, maxWidth: 64f, ellipsis: false);
            float cw = cLay.Width + 18f;
            float ch = 22f;
            var cRect = new Rect(bounds.Right - 12f - cw, bounds.Bottom - 12f - ch, cw, ch);
            dc.FillRoundRect(new RoundRect(cRect, 11f), ArcColor.WithOpacity(tokens.Foreground, 0.62));
            cLay.Paint(dc, new Point(cRect.Left + (cw - cLay.Width) * 0.5f, cRect.Top + (ch - cLay.Height) * 0.5f), new Paint(tokens.Background));
        }

        dc.Restore();
    }

    private void HandleStorefrontPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        if (!TryToLocal(_storefrontSurfaceRef.Current, e.Position, out var pt, out _)) return;

        var imgs = GetStorefrontImages(_storefrontFinishId);
        if (imgs.Count > 1)
        {
            if (_storefrontSlideIndex > 0 && _storefrontPrevHit.Contains(pt))
            {
                StepStorefrontSlide(-1);
                return;
            }
            if (_storefrontSlideIndex < imgs.Count - 1 && _storefrontNextHit.Contains(pt))
            {
                StepStorefrontSlide(1);
                return;
            }
        }

        _carouselDragging = true;
        _carouselDragPointerId = e.PointerId;
        _carouselDragStartX = pt.X;
        _carouselDragOffsetPx = 0f;
    }

    private void HandleStorefrontPointerMove(PointerEvent e)
    {
        if (!TryToLocal(_storefrontSurfaceRef.Current, e.Position, out var pt, out var rect)) return;
        float nx = Math.Clamp(pt.X / MathF.Max(1f, rect.Width), 0f, 1f);
        float ny = Math.Clamp(pt.Y / MathF.Max(1f, rect.Height), 0f, 1f);

        bool draggingThis = _carouselDragging && e.PointerId == _carouselDragPointerId;
        if (draggingThis)
        {
            float nextOffset = pt.X - _carouselDragStartX;
            if (MathF.Abs(nextOffset - _carouselDragOffsetPx) < 0.25f) return;
            _carouselDragOffsetPx = nextOffset;
        }
        else if (_storefrontHovered && MathF.Abs(nx - _storefrontLightX) < 0.002f && MathF.Abs(ny - _storefrontLightY) < 0.002f)
        {
            return;
        }

        _storefrontHovered = true;
        _storefrontLightX = nx;
        _storefrontLightY = ny;
        (_storefrontSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandleStorefrontPointerUp(PointerEvent e)
    {
        if (!_carouselDragging || e.PointerId != _carouselDragPointerId) return;
        float dx = _carouselDragOffsetPx;
        _carouselDragging = false;
        _carouselDragPointerId = -1;
        _carouselDragOffsetPx = 0f;

        float threshold = MathF.Max(32f, _storefrontCanvasWidth * 0.14f);
        if (dx <= -threshold) StepStorefrontSlide(1);
        else if (dx >= threshold) StepStorefrontSlide(-1);
        else SnapOrAnimateCarousel(_storefrontSlideIndex);
    }

    private void HandleStorefrontPointerLeave(PointerEvent _)
    {
        if (_carouselDragging)
        {
            _carouselDragging = false;
            _carouselDragPointerId = -1;
            _carouselDragOffsetPx = 0f;
            SnapOrAnimateCarousel(_storefrontSlideIndex);
        }
        if (_storefrontHovered)
        {
            _storefrontHovered = false;
            (_storefrontSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    // ----------------------------------------------------------------- Procedural Studio Photography Artwork Engine

    private void PaintStudioScene(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        string sceneId,
        string finishId,
        string sizeId,
        float lightX,
        float lightY,
        float fadeAlpha,
        bool showSceneBadge)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 1f || h <= 1f) return;

        var key = new StudioSceneKey(
            sceneId,
            finishId,
            sizeId,
            (int)MathF.Round(w * 10f),
            (int)MathF.Round(h * 10f),
            showSceneBadge);

        if (!_studioSceneCache.TryGetValue(key, out var layers))
        {
            if (_studioSceneCache.Count >= 32) _studioSceneCache.Clear();
            layers = RecordStudioSceneLayers(engine, w, h, sceneId, finishId, sizeId, showSceneBadge);
            _studioSceneCache[key] = layers;
        }

        var (wallTop, _, _, _, _) = GetScenePalette(sceneId);

        dc.Save();
        dc.Translate(bounds.Left, bounds.Top);
        dc.DrawDisplayList(layers.Back);

        // Diagonal pointer-reactive soft studio light beam (dynamic per-frame layer)
        var localBounds = new Rect(0f, 0f, w, h);
        var beamBrush = new RadialGradientBrush(
            new Point(w * lightX, h * lightY),
            MathF.Max(w, h) * 0.72f,
            [
                new GradientStop(0f, ArcColor.WithOpacity(Color.FromRgb(255, 248, 232), 0.22)),
                new GradientStop(1f, ArcColor.WithOpacity(Color.FromRgb(255, 248, 232), 0.0)),
            ]);
        dc.FillRect(localBounds, new Paint(beamBrush));

        dc.DrawDisplayList(layers.Front);

        // Crossfade veil during active transition
        if (fadeAlpha < 0.99f)
        {
            dc.FillRect(localBounds, ArcColor.WithOpacity(wallTop, Math.Clamp(1.0 - fadeAlpha, 0.0, 0.35)));
        }

        dc.Restore();
    }

    private StudioSceneLayers RecordStudioSceneLayers(
        TextEngine engine,
        float w,
        float h,
        string sceneId,
        string finishId,
        string sizeId,
        bool showSceneBadge)
    {
        var bounds = new Rect(0f, 0f, w, h);
        bool isLarge = string.Equals(sizeId, "large", StringComparison.Ordinal);

        // 1. Finish stoneware palette (Clay terracotta, Oat warm stoneware, Charcoal matte basalt)
        var (baseCol, baseHi, baseDark, glazeSpec) = GetFinishPalette(finishId);

        // 2. Scene wall + studio environment backdrop (Back DisplayList)
        var (wallTop, wallBot, tableTop, tableFront, warmGlow) = GetScenePalette(sceneId);
        _cacheDc.Reset(1024);
        var wallBrush = new LinearGradientBrush(
            new Point(bounds.Left, bounds.Top),
            new Point(bounds.Right, bounds.Bottom),
            [
                new GradientStop(0f, wallTop),
                new GradientStop(1f, wallBot),
            ]);
        _cacheDc.FillRect(bounds, new Paint(wallBrush));

        // Architectural background details per scene
        if (sceneId is "living-room" or "sunroom")
        {
            // Sunlit arched architectural window pane behind the lamp
            float winW = w * 0.44f;
            float winH = h * 0.56f;
            float winX = bounds.Left + w * 0.08f;
            float winY = bounds.Top + h * 0.08f;
            var winPath = _pathBuilder.Clear()
                .MoveTo(winX, winY + winH)
                .LineTo(winX, winY + winW * 0.5f)
                .CubicTo(
                    new Point(winX, winY),
                    new Point(winX + winW, winY),
                    new Point(winX + winW, winY + winW * 0.5f))
                .LineTo(winX + winW, winY + winH)
                .Close()
                .ToPath();
            _cacheDc.FillPath(winPath, ArcColor.WithOpacity(Color.FromRgb(255, 250, 240), 0.34));
            Span<LineSegment> winMullions =
            [
                new LineSegment(new Point(winX + winW * 0.5f, winY), new Point(winX + winW * 0.5f, winY + winH)),
                new LineSegment(new Point(winX, winY + winH * 0.52f), new Point(winX + winW, winY + winH * 0.52f)),
            ];
            _cacheDc.DrawLines(winMullions, ArcColor.WithOpacity(wallBot, 0.55), s_medStroke);
        }
        else if (sceneId == "bedroom")
        {
            // Warm oak headboard horizontal band
            float hbY = bounds.Top + h * 0.42f;
            _cacheDc.FillRoundRect(new RoundRect(new Rect(bounds.Left - 8f, hbY, w * 0.62f, h * 0.36f), 10f), Color.FromRgb(183, 146, 108));
            _cacheDc.FillRoundRect(new RoundRect(new Rect(bounds.Left + w * 0.04f, hbY + h * 0.14f, w * 0.36f, h * 0.22f), 14f), Color.FromRgb(236, 230, 220));
        }
        else if (sceneId == "reading-chair")
        {
            // Moody architectural reading chair silhouette on left
            float chX = bounds.Left + w * 0.04f;
            float chY = bounds.Top + h * 0.44f;
            _cacheDc.FillRoundRect(new RoundRect(new Rect(chX, chY, w * 0.34f, h * 0.34f), 22f), Color.FromRgb(78, 86, 82));
            _cacheDc.FillRoundRect(new RoundRect(new Rect(chX + w * 0.04f, chY + h * 0.16f, w * 0.28f, h * 0.14f), 12f), Color.FromRgb(196, 184, 166));
        }
        var backList = _cacheDc.Finish();

        // 3. Foreground studio subject + badge (Front DisplayList)
        _cacheDc.Reset(2048);
        if (sceneId == "stacked-bowls")
        {
            PaintGlazeDetailScene(_cacheDc, bounds, baseCol, baseHi, baseDark, glazeSpec);
        }
        else if (sceneId == "linen-throw")
        {
            PaintBlueprintDimensionsScene(_cacheDc, engine, bounds, baseCol, baseHi, baseDark, isLarge);
        }
        else if (sceneId is "stoneware-cups" or "glass-carafe")
        {
            PaintStillLifeScene(_cacheDc, bounds, sceneId, baseCol, baseHi, baseDark, tableTop, tableFront);
        }
        else
        {
            // Walnut sideboard / oak desk / studio plinth surface
            float surfaceY = bounds.Top + h * 0.76f;
            _cacheDc.FillRect(new Rect(bounds.Left, surfaceY, w, h * 0.03f), tableTop);
            var plankBrush = new LinearGradientBrush(
                new Point(bounds.Left, surfaceY),
                new Point(bounds.Left, bounds.Bottom),
                [
                    new GradientStop(0f, tableTop),
                    new GradientStop(0.25f, tableFront),
                    new GradientStop(1f, ArcColor.LerpOklab(tableFront, Color.Black, 0.24)),
                ]);
            _cacheDc.FillRect(new Rect(bounds.Left, surfaceY, w, bounds.Bottom - surfaceY), new Paint(plankBrush));
            _cacheDc.FillRect(new Rect(bounds.Left, surfaceY, w, 1f), ArcColor.WithOpacity(Color.White, 0.18));

            // Optional styling props on sideboard for table-lamp & home-office scenes
            if (sceneId == "table-lamp")
            {
                // Stacked design books on the left
                _cacheDc.FillRoundRect(new RoundRect(new Rect(bounds.Left + w * 0.08f, surfaceY - 12f, w * 0.22f, 12f), 2f), Color.FromRgb(220, 212, 198));
                _cacheDc.FillRoundRect(new RoundRect(new Rect(bounds.Left + w * 0.10f, surfaceY - 22f, w * 0.18f, 10f), 2f), Color.FromRgb(148, 120, 98));
            }
            else if (sceneId == "home-office")
            {
                // Minimal leather notebook & brass pen on desk
                _cacheDc.FillRoundRect(new RoundRect(new Rect(bounds.Left + w * 0.08f, surfaceY + 8f, w * 0.24f, 10f), 3f), Color.FromRgb(64, 52, 44));
                _cacheDc.DrawLine(new Point(bounds.Left + w * 0.12f, surfaceY + 4f), new Point(bounds.Left + w * 0.28f, surfaceY + 4f), Color.FromRgb(204, 174, 114), s_medStroke);
            }

            // Sculptural Arch Ceramic Lamp centered on the sideboard
            float cx = bounds.Left + w * (sceneId is "living-room" or "reading-chair" or "bedroom" ? 0.62f : 0.50f);
            float scale = MathF.Min(w, h) * (isLarge ? 0.00335f : 0.00285f);
            PaintArchCeramicLamp(_cacheDc, cx, surfaceY + 2f, scale, baseCol, baseHi, baseDark, glazeSpec, warmGlow, wallBot);
        }

        // Subtle scene caption pill top-left (in Storefront or Overview)
        if (showSceneBadge && w >= 190f)
        {
            string caption = s_sceneTitles.TryGetValue(sceneId, out var t) ? t : "Studio view";
            string fullCaption = caption + " · " + (isLarge ? "52 cm" : "38 cm");
            var lay = GetCachedText(engine, fullCaption, 10f, FontWeight.Medium, tabular: true, maxWidth: w - 32f, ellipsis: true);
            float pw = lay.Width + 16f;
            float ph = 20f;
            var pRect = new Rect(bounds.Left + 10f, bounds.Top + 10f, pw, ph);
            _cacheDc.FillRoundRect(new RoundRect(pRect, 10f), ArcColor.WithOpacity(Color.FromRgb(22, 20, 18), 0.56));
            lay.Paint(_cacheDc, new Point(pRect.Left + 8f, pRect.Top + (ph - lay.Height) * 0.5f), new Paint(Color.FromRgb(248, 245, 240)));
        }
        var frontList = _cacheDc.Finish();

        return new StudioSceneLayers(backList, frontList);
    }

    private void PaintArchCeramicLamp(
        DrawingContext dc,
        float cx,
        float baseY,
        float s,
        Color baseCol,
        Color baseHi,
        Color baseDark,
        Color glazeSpec,
        Color warmGlow,
        Color backdropCol)
    {
        float archW = 104f * s;
        float archH = 112f * s;
        float shadeTopW = 124f * s;
        float shadeBotW = 166f * s;
        float shadeH = 88f * s;
        float shadeBotY = baseY - archH + 14f * s;
        float shadeTopY = shadeBotY - shadeH;

        // 1. Ambient 2700K lamp glow radiating behind & below shade
        var glowBrush = new RadialGradientBrush(
            new Point(cx, shadeBotY - shadeH * 0.25f),
            shadeBotW * 1.15f,
            [
                new GradientStop(0f, ArcColor.WithOpacity(warmGlow, 0.62)),
                new GradientStop(0.5f, ArcColor.WithOpacity(warmGlow, 0.22)),
                new GradientStop(1f, ArcColor.WithOpacity(warmGlow, 0.0)),
            ]);
        dc.FillCircle(new Point(cx, shadeBotY - shadeH * 0.25f), shadeBotW * 1.15f, new Paint(glowBrush));

        // 2. Soft cast shadow on walnut sideboard
        var shadowPath = _pathBuilder.Clear()
            .AddEllipse(new Rect(cx - archW * 0.72f, baseY - 7f * s, archW * 1.44f, 16f * s))
            .ToPath();
        dc.FillPath(shadowPath, ArcColor.WithOpacity(Color.Black, 0.22));

        // 3. Braided textile cord with inline brass switch trailing right
        var cordPath = _pathBuilder.Clear()
            .MoveTo(cx + archW * 0.38f, baseY - 8f * s)
            .CubicTo(
                new Point(cx + archW * 0.85f, baseY - 4f * s),
                new Point(cx + archW * 1.12f, baseY + 12f * s),
                new Point(cx + archW * 1.55f, baseY + 8f * s))
            .ToPath();
        dc.StrokePath(cordPath, Color.FromRgb(74, 66, 58), s_cordStroke);

        // 4. Sculptural hand-thrown stoneware Arch base (outer arch silhouette)
        float leftX = cx - archW * 0.5f;
        float rightX = cx + archW * 0.5f;
        float archTopY = baseY - archH;

        var outerArch = _pathBuilder.Clear()
            .MoveTo(leftX, baseY)
            .LineTo(leftX, archTopY + archW * 0.48f)
            .CubicTo(
                new Point(leftX, archTopY - 4f * s),
                new Point(rightX, archTopY - 4f * s),
                new Point(rightX, archTopY + archW * 0.48f))
            .LineTo(rightX, baseY)
            .Close()
            .ToPath();

        var ceramicBrush = new LinearGradientBrush(
            new Point(leftX, archTopY),
            new Point(rightX, baseY),
            [
                new GradientStop(0f, baseHi),
                new GradientStop(0.45f, baseCol),
                new GradientStop(1f, baseDark),
            ]);
        dc.FillPath(outerArch, new Paint(ceramicBrush));

        // Glaze specular sheen along left stoneware shoulder
        var sheenPath = _pathBuilder.Clear()
            .MoveTo(leftX + 10f * s, baseY - 12f * s)
            .LineTo(leftX + 10f * s, archTopY + archW * 0.48f)
            .CubicTo(
                new Point(leftX + 10f * s, archTopY + 16f * s),
                new Point(cx - 8f * s, archTopY + 10f * s),
                new Point(cx - 4f * s, archTopY + 14f * s))
            .ToPath();
        float sheenW = MathF.Round(MathF.Max(1.8f, 3.2f * s) * 4f) * 0.25f;
        if (sheenW != _cachedSheenWidth)
        {
            _cachedSheenWidth = sheenW;
            _cachedSheenStroke = new Stroke(sheenW, StrokeCap.Round);
        }
        dc.StrokePath(sheenPath, ArcColor.WithOpacity(glazeSpec, 0.42), _cachedSheenStroke);

        // Inner negative-space arch portal (cutout showing warm backdrop & inner rim depth)
        float innerW = archW * 0.42f;
        float innerH = archH * 0.58f;
        float inL = cx - innerW * 0.5f;
        float inR = cx + innerW * 0.5f;
        float inTopY = baseY - innerH;

        var innerRim = _pathBuilder.Clear()
            .MoveTo(inL - 3f * s, baseY)
            .LineTo(inL - 3f * s, inTopY + innerW * 0.5f)
            .CubicTo(
                new Point(inL - 3f * s, inTopY - 2f * s),
                new Point(inR + 3f * s, inTopY - 2f * s),
                new Point(inR + 3f * s, inTopY + innerW * 0.5f))
            .LineTo(inR + 3f * s, baseY)
            .Close()
            .ToPath();
        dc.FillPath(innerRim, ArcColor.LerpOklab(baseDark, Color.Black, 0.16));

        var innerCutout = _pathBuilder.Clear()
            .MoveTo(inL + 2f * s, baseY)
            .LineTo(inL + 2f * s, inTopY + innerW * 0.52f)
            .CubicTo(
                new Point(inL + 2f * s, inTopY + 3f * s),
                new Point(inR - 2f * s, inTopY + 3f * s),
                new Point(inR - 2f * s, inTopY + innerW * 0.52f))
            .LineTo(inR - 2f * s, baseY)
            .Close()
            .ToPath();
        dc.FillPath(innerCutout, ArcColor.LerpOklab(backdropCol, warmGlow, 0.18));

        // Subtle kiln mineral speckles on stoneware
        Color speckCol = ArcColor.WithOpacity(baseDark, 0.45);
        dc.FillCircle(new Point(leftX + 16f * s, baseY - 28f * s), MathF.Max(0.9f, 1.3f * s), speckCol);
        dc.FillCircle(new Point(leftX + 22f * s, baseY - 58f * s), MathF.Max(0.8f, 1.1f * s), speckCol);
        dc.FillCircle(new Point(rightX - 15f * s, baseY - 36f * s), MathF.Max(0.9f, 1.2f * s), speckCol);
        dc.FillCircle(new Point(rightX - 18f * s, baseY - 68f * s), MathF.Max(0.8f, 1.1f * s), speckCol);

        // 5. Brass E27 neck collar
        dc.FillRoundRect(new RoundRect(new Rect(cx - 8f * s, archTopY - 12f * s, 16f * s, 16f * s), 3f * s), Color.FromRgb(196, 164, 108));

        // 6. Stonewashed Linen Shade (warm luminous trapezoid with underside ellipse glow)
        var underside = _pathBuilder.Clear()
            .AddEllipse(new Rect(cx - shadeBotW * 0.5f, shadeBotY - 11f * s, shadeBotW, 22f * s))
            .ToPath();
        dc.FillPath(underside, Color.FromRgb(252, 232, 188));

        var shadePath = _pathBuilder.Clear()
            .MoveTo(cx - shadeTopW * 0.5f, shadeTopY)
            .LineTo(cx + shadeTopW * 0.5f, shadeTopY)
            .LineTo(cx + shadeBotW * 0.5f, shadeBotY)
            .QuadTo(new Point(cx, shadeBotY + 12f * s), new Point(cx - shadeBotW * 0.5f, shadeBotY))
            .Close()
            .ToPath();

        var linenBrush = new LinearGradientBrush(
            new Point(cx - shadeBotW * 0.5f, shadeTopY),
            new Point(cx + shadeBotW * 0.5f, shadeBotY),
            [
                new GradientStop(0f, Color.FromRgb(248, 242, 230)),
                new GradientStop(0.42f, Color.FromRgb(255, 249, 236)),
                new GradientStop(0.78f, Color.FromRgb(242, 232, 214)),
                new GradientStop(1f, Color.FromRgb(226, 214, 194)),
            ]);
        dc.FillPath(shadePath, new Paint(linenBrush));

        // Warm 2700K internal bulb radiance showing softly through stonewashed linen
        var bulbGlow = new RadialGradientBrush(
            new Point(cx, shadeBotY - shadeH * 0.36f),
            shadeBotW * 0.45f,
            [
                new GradientStop(0f, ArcColor.WithOpacity(Color.FromRgb(255, 224, 160), 0.52)),
                new GradientStop(1f, ArcColor.WithOpacity(Color.FromRgb(255, 224, 160), 0.0)),
            ]);
        dc.FillPath(shadePath, new Paint(bulbGlow));

        // Delicate linen weave vertical texture lines + top rim
        Color weaveCol = ArcColor.WithOpacity(Color.FromRgb(166, 150, 128), 0.16);
        for (int i = -3; i <= 3; i++)
        {
            float frac = i / 4.2f;
            float tx = cx + shadeTopW * 0.5f * frac;
            float bx = cx + shadeBotW * 0.5f * frac;
            dc.DrawLine(new Point(tx, shadeTopY + 3f * s), new Point(bx, shadeBotY + 2f * s), weaveCol, s_thinStroke);
        }

        dc.StrokePath(shadePath, ArcColor.WithOpacity(Color.FromRgb(140, 124, 102), 0.28), s_archOutlineStroke);
        dc.DrawLine(new Point(cx - shadeTopW * 0.5f, shadeTopY), new Point(cx + shadeTopW * 0.5f, shadeTopY), Color.FromRgb(210, 198, 178), s_medStroke);
    }

    private void PaintGlazeDetailScene(DrawingContext dc, Rect bounds, Color baseCol, Color baseHi, Color baseDark, Color glazeSpec)
    {
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.36f;

        // Macro ceramic vessel curves showing hand-thrown stoneware glaze pooling
        var curve1 = _pathBuilder.Clear()
            .AddEllipse(new Rect(cx - r * 1.05f, cy - r * 0.42f, r * 2.1f, r * 1.45f))
            .ToPath();
        var glazeBrush = new LinearGradientBrush(
            new Point(cx - r, cy - r * 0.5f),
            new Point(cx + r, cy + r),
            [
                new GradientStop(0f, baseHi),
                new GradientStop(0.5f, baseCol),
                new GradientStop(1f, baseDark),
            ]);
        dc.FillPath(curve1, new Paint(glazeBrush));

        var curve2 = _pathBuilder.Clear()
            .AddEllipse(new Rect(cx - r * 0.78f, cy - r * 0.82f, r * 1.56f, r * 1.12f))
            .ToPath();
        dc.FillPath(curve2, new Paint(glazeBrush));
        dc.StrokePath(curve2, ArcColor.WithOpacity(glazeSpec, 0.45), s_medStroke);

        // Kiln glaze droplets & speckle detail
        for (int i = 0; i < 14; i++)
        {
            float ang = i * 0.72f;
            float dist = r * (0.22f + (i % 4) * 0.16f);
            float sx = cx + MathF.Cos(ang) * dist;
            float sy = cy + MathF.Sin(ang) * dist * 0.7f;
            dc.FillCircle(new Point(sx, sy), 1.4f + (i % 3) * 0.5f, ArcColor.WithOpacity(i % 2 == 0 ? glazeSpec : baseDark, 0.42));
        }
    }

    private void PaintBlueprintDimensionsScene(DrawingContext dc, TextEngine engine, Rect bounds, Color baseCol, Color baseHi, Color baseDark, bool isLarge)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        float cx = bounds.Left + w * 0.48f;
        float baseY = bounds.Top + h * 0.80f;
        float s = MathF.Min(w, h) * (isLarge ? 0.0031f : 0.00265f);

        // Architectural drafting grid
        Color gridCol = ArcColor.WithOpacity(Color.FromRgb(120, 110, 96), 0.12);
        for (float x = bounds.Left + 24f; x < bounds.Right; x += 24f)
            dc.DrawLine(new Point(x, bounds.Top), new Point(x, bounds.Bottom), gridCol, s_thinStroke);
        for (float y = bounds.Top + 24f; y < bounds.Bottom; y += 24f)
            dc.DrawLine(new Point(bounds.Left, y), new Point(bounds.Right, y), gridCol, s_thinStroke);

        PaintArchCeramicLamp(dc, cx, baseY, s, baseCol, baseHi, baseDark, Color.White, Color.FromRgb(255, 224, 168), Color.FromRgb(236, 230, 220));

        // Technical dimension arrows & callouts
        Color dimCol = Color.FromRgb(92, 84, 76);
        float topY = baseY - (112f + 88f - 14f) * s;
        float dimX = cx + 104f * s;
        dc.DrawLine(new Point(dimX, topY), new Point(dimX, baseY), dimCol, s_thinStroke);
        dc.DrawLine(new Point(dimX - 5f, topY), new Point(dimX + 5f, topY), dimCol, s_thinStroke);
        dc.DrawLine(new Point(dimX - 5f, baseY), new Point(dimX + 5f, baseY), dimCol, s_thinStroke);

        string hText = isLarge ? "52 cm" : "38 cm";
        var hLay = GetCachedText(engine, hText, 10.5f, FontWeight.SemiBold, tabular: true, maxWidth: 60f, ellipsis: false);
        hLay.Paint(dc, new Point(MathF.Min(bounds.Right - hLay.Width - 8f, dimX + 6f), (topY + baseY - hLay.Height) * 0.5f), new Paint(dimCol));

        float shadeHalf = 83f * s;
        float shadeLineY = topY - 12f;
        dc.DrawLine(new Point(cx - shadeHalf, shadeLineY), new Point(cx + shadeHalf, shadeLineY), dimCol, s_thinStroke);
        string wText = isLarge ? "Ø 34 cm linen shade" : "Ø 26 cm linen shade";
        var wLay = GetCachedText(engine, wText, 10f, FontWeight.Medium, tabular: true, maxWidth: w - 24f, ellipsis: true);
        wLay.Paint(dc, new Point(cx - wLay.Width * 0.5f, MathF.Max(bounds.Top + 34f, shadeLineY - wLay.Height - 4f)), new Paint(dimCol));
    }

    private void PaintStillLifeScene(DrawingContext dc, Rect bounds, string sceneId, Color baseCol, Color baseHi, Color baseDark, Color tableTop, Color tableFront)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        float surfaceY = bounds.Top + h * 0.74f;
        dc.FillRect(new Rect(bounds.Left, surfaceY, w, bounds.Bottom - surfaceY), tableFront);
        dc.FillRect(new Rect(bounds.Left, surfaceY, w, 2f), tableTop);

        float cx = bounds.Center.X;
        float r = MathF.Min(w, h) * 0.15f;
        if (sceneId == "stoneware-cups")
        {
            dc.FillRoundRect(new RoundRect(new Rect(cx - r * 1.45f, surfaceY - r * 1.7f, r * 1.25f, r * 1.7f), 10f, 10f, 16f, 16f), baseCol);
            dc.FillRoundRect(new RoundRect(new Rect(cx + r * 0.2f, surfaceY - r * 1.4f, r * 1.25f, r * 1.4f), 10f, 10f, 16f, 16f), baseHi);
            dc.FillRoundRect(new RoundRect(new Rect(cx + r * 0.12f, surfaceY - r * 1.54f, r * 1.41f, r * 0.22f), 6f), baseDark);
        }
        else
        {
            // Ribbed glass carafe silhouette
            var carafe = _pathBuilder.Clear()
                .MoveTo(cx - r * 0.55f, surfaceY - r * 2.4f)
                .LineTo(cx + r * 0.55f, surfaceY - r * 2.4f)
                .LineTo(cx + r * 0.92f, surfaceY)
                .LineTo(cx - r * 0.92f, surfaceY)
                .Close()
                .ToPath();
            dc.FillPath(carafe, ArcColor.WithOpacity(Color.FromRgb(220, 232, 238), 0.55));
            dc.StrokePath(carafe, ArcColor.WithOpacity(Color.White, 0.75), s_medStroke);
        }
    }

    private static (Color Base, Color Highlight, Color Dark, Color Specular) GetFinishPalette(string finishId) => finishId switch
    {
        "oat" => (Color.FromRgb(216, 203, 179), Color.FromRgb(236, 226, 208), Color.FromRgb(166, 152, 128), Color.FromRgb(255, 252, 245)),
        "charcoal" => (Color.FromRgb(59, 58, 56), Color.FromRgb(94, 91, 88), Color.FromRgb(32, 31, 30), Color.FromRgb(186, 182, 176)),
        _ => (Color.FromRgb(181, 106, 76), Color.FromRgb(208, 134, 102), Color.FromRgb(126, 67, 45), Color.FromRgb(248, 214, 196)),
    };

    private static (Color WallTop, Color WallBot, Color TableTop, Color TableFront, Color WarmGlow) GetScenePalette(string sceneId) => sceneId switch
    {
        "home-office" => (Color.FromRgb(47, 65, 56), Color.FromRgb(30, 44, 38), Color.FromRgb(164, 122, 82), Color.FromRgb(118, 84, 54), Color.FromRgb(255, 218, 146)),
        "reading-chair" => (Color.FromRgb(52, 62, 58), Color.FromRgb(34, 42, 39), Color.FromRgb(124, 96, 72), Color.FromRgb(88, 66, 48), Color.FromRgb(255, 214, 142)),
        "stacked-bowls" => (Color.FromRgb(58, 53, 50), Color.FromRgb(38, 35, 33), Color.FromRgb(90, 78, 68), Color.FromRgb(64, 54, 46), Color.FromRgb(255, 224, 176)),
        "table-lamp" => (Color.FromRgb(242, 236, 226), Color.FromRgb(226, 216, 202), Color.FromRgb(186, 150, 112), Color.FromRgb(146, 114, 82), Color.FromRgb(255, 230, 176)),
        "sunroom" => (Color.FromRgb(245, 240, 232), Color.FromRgb(228, 222, 210), Color.FromRgb(192, 158, 118), Color.FromRgb(154, 124, 88), Color.FromRgb(255, 236, 190)),
        "bedroom" => (Color.FromRgb(228, 220, 210), Color.FromRgb(204, 194, 182), Color.FromRgb(176, 138, 102), Color.FromRgb(138, 106, 76), Color.FromRgb(255, 220, 154)),
        "linen-throw" => (Color.FromRgb(244, 240, 233), Color.FromRgb(233, 227, 217), Color.FromRgb(180, 168, 152), Color.FromRgb(154, 142, 128), Color.FromRgb(255, 232, 186)),
        _ => (Color.FromRgb(239, 232, 222), Color.FromRgb(222, 212, 198), Color.FromRgb(132, 92, 62), Color.FromRgb(94, 63, 42), Color.FromRgb(255, 228, 172)),
    };

    private static void DrawChevron(DrawingContext dc, Point center, float dir, Color col)
    {
        float d = 4.2f * dir;
        dc.DrawLine(new Point(center.X - d * 0.5f, center.Y - 4.5f), new Point(center.X + d * 0.5f, center.Y), col, s_medStroke);
        dc.DrawLine(new Point(center.X + d * 0.5f, center.Y), new Point(center.X - d * 0.5f, center.Y + 4.5f), col, s_medStroke);
    }

    // ----------------------------------------------------------------- Keyboard & Theme Handling

    private void HandleRootKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            if (_lightboxOpen)
            {
                e.PreventDefault();
                SetLightboxOpen(false);
                return;
            }
            if (_bagOpen)
            {
                e.PreventDefault();
                SetBagOpen(false);
                return;
            }
            if (_narrowVariantOpen)
            {
                e.PreventDefault();
                SetNarrowVariantOpen(false);
                return;
            }
            if (_narrowSidebarOpen)
            {
                e.PreventDefault();
                SetNarrowSidebarOpen(false);
                return;
            }
            if (_toastMessage is not null)
            {
                e.PreventDefault();
                DismissToast();
                return;
            }
        }

        // Cmd+S / Ctrl+S saves unsaved merchant changes
        bool primaryMod = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (primaryMod && string.Equals(e.Key, "s", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            SaveChanges();
            return;
        }

        if (e.Modifiers != KeyModifiers.None) return;
        if (e.Target is Element el && (string.Equals(el.Tag, "input", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.Tag, "textarea", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        if (_lightboxOpen || (_activeNav == "products" && _activeView == "storefront"))
        {
            if (e.Key == "ArrowRight")
            {
                e.PreventDefault();
                StepStorefrontSlide(1);
                return;
            }
            if (e.Key == "ArrowLeft")
            {
                e.PreventDefault();
                StepStorefrontSlide(-1);
                return;
            }
        }

        if (_activeNav == "products" && _activeView != "storefront")
        {
            if (e.Key == "j")
            {
                e.PreventDefault();
                StepVariant(1);
            }
            else if (e.Key == "k")
            {
                e.PreventDefault();
                StepVariant(-1);
            }
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        InvalidateActiveSurface();
        BumpAll();
    }

    // ----------------------------------------------------------------- Internal Model & Calculation Helpers

    private void ReplaceVariant(string key, ProductVariantState updated)
    {
        var next = new Dictionary<string, ProductVariantState>(_draft.Variants, StringComparer.Ordinal)
        {
            [key] = updated,
        };
        _draft = _draft with { Variants = next };
        _saveState = "idle";
        BumpSidebar();
        BumpHeader();
        BumpMain();
        BumpVariant();
    }

    private int ComputeDirtyChangeCount()
    {
        int n = 0;
        if (!string.Equals(_draft.Name, _saved.Name, StringComparison.Ordinal)) n++;
        if (!string.Equals(_draft.Summary, _saved.Summary, StringComparison.Ordinal)) n++;
        if (!string.Equals(_draft.Status, _saved.Status, StringComparison.Ordinal)) n++;

        bool tagsSame = _draft.Tags.Count == _saved.Tags.Count;
        if (tagsSame)
        {
            for (int i = 0; i < _draft.Tags.Count; i++)
            {
                if (!string.Equals(_draft.Tags[i], _saved.Tags[i], StringComparison.Ordinal)) { tagsSame = false; break; }
            }
        }
        if (!tagsSame) n++;

        bool channelsSame = _draft.Channels.Count == _saved.Channels.Count;
        if (channelsSame)
        {
            for (int i = 0; i < _draft.Channels.Count; i++)
            {
                if (!_saved.Channels.Contains(_draft.Channels[i], StringComparer.Ordinal)) { channelsSame = false; break; }
            }
        }
        if (!channelsSame) n++;

        bool imgsSame = _draft.Images.Count == _saved.Images.Count;
        if (imgsSame)
        {
            for (int i = 0; i < _draft.Images.Count; i++)
            {
                if (!string.Equals(_draft.Images[i].Id, _saved.Images[i].Id, StringComparison.Ordinal)) { imgsSame = false; break; }
            }
        }
        if (!imgsSame) n++;

        for (int i = 0; i < _variantKeys.Count; i++)
        {
            string k = _variantKeys[i];
            if (!_draft.Variants.TryGetValue(k, out var a) || !_saved.Variants.TryGetValue(k, out var b) || !a.Equals(b))
            {
                n++;
            }
        }
        return n;
    }

    private double ComputeWeightedAveragePrice()
    {
        double weightSum = 0;
        double priceSum = 0;
        for (int i = 0; i < _variantKeys.Count; i++)
        {
            string k = _variantKeys[i];
            int w = s_defaultSold30.TryGetValue(k, out int s) ? s : 1;
            weightSum += w;
            priceSum += GetVariant(k).Price * w;
        }
        return weightSum > 0 ? priceSum / weightSum : 180.0;
    }

    private AnalyticsSeriesData ComputeAnalyticsSeries()
    {
        int u = _analyticsRangeDays;
        double avgPrice = ComputeWeightedAveragePrice();
        if (_cachedAnalyticsSeries is not null
            && _cachedAnalyticsDays == u
            && string.Equals(_cachedAnalyticsMetric, _analyticsMetric, StringComparison.Ordinal)
            && Math.Abs(_cachedAnalyticsAvgPrice - avgPrice) < 0.0001)
        {
            return _cachedAnalyticsSeries;
        }

        int total = DefaultDailyUnits.Count;
        int start = Math.Max(0, total - u);
        int len = total - start;

        var values = new double[len];
        var labels = new string[len];
        int sumUnits = 0;
        int sumViews = 0;
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            int units = DefaultDailyUnits[idx];
            int views = DefaultDailyViews[idx];
            sumUnits += units;
            sumViews += views;
            values[i] = _analyticsMetric switch
            {
                "units" => units,
                "views" => views,
                _ => units * avgPrice,
            };
            labels[i] = FormatAnalyticsDay(idx, total, includeWeekday: u <= 7);
        }

        int? trendPct = null;
        if (start >= u)
        {
            int prevUnits = 0;
            for (int i = start - u; i < start; i++) prevUnits += DefaultDailyUnits[i];
            trendPct = (int)Math.Round((sumUnits - prevUnits) / (double)Math.Max(1, prevUnits) * 100.0, MidpointRounding.AwayFromZero);
        }

        int orders = (int)Math.Round(0.92 * sumUnits, MidpointRounding.AwayFromZero);
        double revenue = Math.Round(sumUnits * avgPrice, MidpointRounding.AwayFromZero);
        double conv = sumViews > 0 ? orders / (double)sumViews * 100.0 : 0.0;
        double aov = orders > 0 ? Math.Round(revenue / orders, MidpointRounding.AwayFromZero) : 0.0;
        string rangeLabel = FormatAnalyticsDay(start, total) + " to " + FormatAnalyticsDay(total - 1, total);

        var result = new AnalyticsSeriesData(values, labels, revenue, orders, sumUnits, conv, aov, trendPct, rangeLabel);
        _cachedAnalyticsSeries = result;
        _cachedAnalyticsDays = u;
        _cachedAnalyticsMetric = _analyticsMetric;
        _cachedAnalyticsAvgPrice = avgPrice;
        return result;
    }

    private IReadOnlyList<ProductPhotoSpec> GetStorefrontImages(string finishId)
    {
        if (_cachedSfImages is not null
            && ReferenceEquals(_cachedSfImagesSource, _draft.Images)
            && string.Equals(_cachedSfImagesFinishId, finishId, StringComparison.Ordinal))
        {
            return _cachedSfImages;
        }

        var fin = GetFinishSpec(finishId);
        List<ProductPhotoSpec>? filtered = null;
        for (int i = 0; i < _draft.Images.Count; i++)
        {
            var img = _draft.Images[i];
            for (int j = 0; j < fin.Images.Count; j++)
            {
                if (string.Equals(fin.Images[j].Id, img.Id, StringComparison.Ordinal))
                {
                    filtered ??= new List<ProductPhotoSpec>(fin.Images.Count);
                    filtered.Add(img);
                    break;
                }
            }
        }

        IReadOnlyList<ProductPhotoSpec> result = filtered is { Count: > 0 } ? filtered : fin.Images;
        _cachedSfImagesFinishId = finishId;
        _cachedSfImagesSource = _draft.Images;
        _cachedSfImages = result;
        return result;
    }

    private ProductPhotoSpec GetVariantImage(string variantKey)
    {
        int sep = variantKey.IndexOf(':');
        string finishId = sep > 0 ? variantKey[..sep] : variantKey;
        var fin = GetFinishSpec(finishId);
        if (fin.Images.Count > 0)
        {
            string firstId = fin.Images[0].Id;
            for (int i = 0; i < _draft.Images.Count; i++)
            {
                if (string.Equals(_draft.Images[i].Id, firstId, StringComparison.Ordinal)) return _draft.Images[i];
            }
            for (int i = 0; i < _draft.Images.Count; i++)
            {
                string id = _draft.Images[i].Id;
                for (int j = 0; j < fin.Images.Count; j++)
                {
                    if (string.Equals(fin.Images[j].Id, id, StringComparison.Ordinal)) return _draft.Images[i];
                }
            }
            return fin.Images[0];
        }
        return _draft.Images[0];
    }

    private static ProductFinishSpec GetFinishSpec(string finishId)
    {
        for (int i = 0; i < DefaultFinishes.Count; i++)
        {
            if (string.Equals(DefaultFinishes[i].Id, finishId, StringComparison.Ordinal)) return DefaultFinishes[i];
        }
        return DefaultFinishes[0];
    }

    private static ProductSizeSpec GetSizeSpec(string sizeId)
    {
        for (int i = 0; i < DefaultSizes.Count; i++)
        {
            if (string.Equals(DefaultSizes[i].Id, sizeId, StringComparison.Ordinal)) return DefaultSizes[i];
        }
        return DefaultSizes[0];
    }

    private static string ResolveFinishForPhoto(string photoId, string fallbackFinishId)
    {
        if (photoId == "table-lamp" || photoId == "sunroom" || photoId == "bedroom" || photoId == "linen-throw") return "oat";
        if (photoId == "home-office" || photoId == "reading-chair" || photoId == "stoneware-cups") return "charcoal";
        if (photoId == "ceramic-lamp" || photoId == "living-room" || photoId == "stacked-bowls") return "clay";
        return fallbackFinishId;
    }

    private int ComputeBagCount()
    {
        int sum = 0;
        for (int i = 0; i < _bagItems.Count; i++) sum += _bagItems[i].Quantity;
        return sum;
    }

    private int ComputeBagSubtotal()
    {
        int sum = 0;
        for (int i = 0; i < _bagItems.Count; i++) sum += _bagItems[i].UnitPrice * _bagItems[i].Quantity;
        return sum;
    }

    private void ShowToast(string message, string tone = "neutral")
    {
        _toastMessage = message;
        _toastTone = tone;
        _announcement.Value = message;
        BumpToast();
    }

    private string NextId(string prefix)
        => prefix + "-" + (++_nextSeq).ToString(CultureInfo.InvariantCulture);

    private void BumpSidebar() => _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    private void BumpHeader() => _headerVersion.Value = _headerVersion.Peek() + 1;
    private void BumpMain() => _mainVersion.Value = _mainVersion.Peek() + 1;
    private void BumpVariant() => _variantVersion.Value = _variantVersion.Peek() + 1;
    private void BumpBag() => _bagVersion.Value = _bagVersion.Peek() + 1;
    private void BumpLightbox() => _lightboxVersion.Value = _lightboxVersion.Peek() + 1;
    private void BumpToast() => _toastVersion.Value = _toastVersion.Peek() + 1;

    private void BumpAll()
    {
        BumpSidebar();
        BumpHeader();
        BumpMain();
        BumpVariant();
        BumpBag();
        BumpLightbox();
    }

    private static bool TryToLocal(Element? el, Point clientPos, out Point localPos, out Rect rect)
    {
        if (el is null)
        {
            localPos = default;
            rect = default;
            return false;
        }
        rect = el.BoundingRect;
        if (!rect.IsFinite) rect = el.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            localPos = default;
            return false;
        }
        localPos = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _textCache.Clear();
            _lastTextEngine = engine;
        }
        else if (_textCache.Count > 1024)
        {
            _textCache.Clear();
        }
    }

    private TextLayout GetCachedText(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth,
        bool ellipsis)
    {
        int mwBucket = (int)MathF.Ceiling(MathF.Max(14f, maxWidth) / 4f) * 4;
        var key = new TextCacheKey(text, (int)MathF.Round(fontSize * 10f), weight.GetHashCode(), tabular, mwBucket, ellipsis);
        if (_textCache.TryGetValue(key, out var cached)) return cached;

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
            MaxLines = 1,
            WhiteSpace = ellipsis ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = ellipsis ? "\u2026" : null,
        };
        var layout = engine.CreateLayout(text, para, MathF.Max(14f, maxWidth));
        _textCache[key] = layout;
        return layout;
    }

    private static string FormatMetricValue(double value, string metric)
        => metric == "revenue" ? FormatMoney(value) : FormatInt((int)Math.Round(value, MidpointRounding.AwayFromZero));

    private static ProductPhotoSpec Photo(string id)
        => new(id, s_photoAlts.TryGetValue(id, out var alt) ? alt : id);

    private static string Abbrev(string s, int len)
    {
        var sb = new StringBuilder(len);
        for (int i = 0; i < s.Length && sb.Length < len; i++)
        {
            if (char.IsLetterOrDigit(s[i])) sb.Append(char.ToUpperInvariant(s[i]));
        }
        return sb.ToString();
    }

    private static int[] BuildOfficialDailyUnits()
    {
        double[] dow = [0.7, 0.9, 1.0, 1.0, 1.1, 1.5, 1.35];
        var arr = new int[90];
        for (int t = 0; t < 90; t++)
        {
            double a = dow[t % 7];
            double raw = (1.3 + t / 89.0 * 2.1) * a + 1.6 * (((37 * t + 11) % 9) / 9.0 - 0.42);
            arr[t] = Math.Max(0, (int)Math.Round(raw, MidpointRounding.AwayFromZero));
        }
        return arr;
    }

    private static int[] BuildOfficialDailyViews(IReadOnlyList<int> units)
    {
        var arr = new int[units.Count];
        for (int t = 0; t < units.Count; t++)
        {
            double raw = 92 + 24 * units[t] + (53 * t % 41) + 0.9 * t;
            arr[t] = (int)Math.Round(raw, MidpointRounding.AwayFromZero);
        }
        return arr;
    }

    private static SvgDocument ParseStrokeIcon(string pathData)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");

    private static SvgDocument ParseFilledIcon(string pathData)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"currentColor\"><path d=\"" + pathData + "\"/></svg>");

    /// <summary>Generates and caches a crisp miniature studio illustration SVG for thumbnails and variant previews.</summary>
    private static SvgDocument GetSceneThumbSvg(string sceneId, string finishId)
    {
        string key = sceneId + "|" + finishId;
        if (s_thumbSvgCache.TryGetValue(key, out var cached)) return cached;

        var (bg1, bg2, tableHex, baseHex, shadeHex) = sceneId switch
        {
            "home-office" => ("#2F4138", "#1E2C26", "#9A724B", finishId == "clay" ? "#B56A4C" : "#3B3A38", "#F4EAD8"),
            "reading-chair" => ("#343E3A", "#222A27", "#7C6048", "#3B3A38", "#EFE4D0"),
            "stacked-bowls" => ("#3A3532", "#262321", "#5A4E44", "#B56A4C", "#D08666"),
            "table-lamp" => ("#F2ECE2", "#E2D8CA", "#BA9670", "#D8CBB3", "#FAF5EA"),
            "sunroom" => ("#F5F0E8", "#E4DED2", "#C09E76", "#D8CBB3", "#FCF8EF"),
            "bedroom" => ("#E4DCD2", "#CCC2B6", "#B08A66", "#D8CBB3", "#FAF2E2"),
            "linen-throw" => ("#F4F0E9", "#E9E3D9", "#B4A898", "#D8CBB3", "#FAF6EE"),
            "stoneware-cups" => ("#E8E2D8", "#D6CEC2", "#A89886", "#54524E", "#E6DED0"),
            "lounge-chair" => ("#E6E2DC", "#D2CCC2", "#A68A6B", "#B89A74", "#F2ECE4"),
            "restaurant" => ("#3E352C", "#2A231C", "#8C6848", "#C89D6C", "#F6DEB0"),
            _ => ("#EFE8DE", "#DED4C6", "#845C3E", finishId == "oat" ? "#D8CBB3" : finishId == "charcoal" ? "#3B3A38" : "#B56A4C", "#F8F2E6"),
        };

        string svg =
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"64\" height=\"64\" viewBox=\"0 0 64 64\" preserveAspectRatio=\"xMidYMid slice\">" +
            "<rect width=\"64\" height=\"64\" fill=\"" + bg1 + "\"/>" +
            "<rect y=\"48\" width=\"64\" height=\"16\" fill=\"" + tableHex + "\"/>" +
            "<circle cx=\"32\" cy=\"26\" r=\"16\" fill=\"#FFE4A8\" fill-opacity=\"0.35\"/>" +
            "<path d=\"M23 49 V36 C23 29 41 29 41 36 V49 Z\" fill=\"" + baseHex + "\"/>" +
            "<path d=\"M28.5 49 V40 C28.5 36.5 35.5 36.5 35.5 40 V49 Z\" fill=\"" + bg2 + "\"/>" +
            "<path d=\"M21 15 H43 L47 32 Q32 34.5 17 32 Z\" fill=\"" + shadeHex + "\" stroke=\"#A89882\" stroke-width=\"0.8\"/>" +
            "</svg>";

        var doc = SvgDocument.Parse(svg);
        s_thumbSvgCache[key] = doc;
        return doc;
    }

    private static Div BuildThumbVisual(string sceneId, string finishId, int sizePx, int radiusPx = 8)
    {
        return new Div
        {
            Class = "relative shrink-0 overflow-hidden border border-border-subtle bg-surface-muted flex items-center justify-center",
            Style = string.Format(CultureInfo.InvariantCulture, "width:{0}px;height:{0}px;border-radius:{1}px;", sizePx, radiusPx),
            Children = [new Svg { Document = GetSceneThumbSvg(sceneId, finishId), Class = "w-full h-full" }],
        };
    }

    private static UIButton BuildToggleSwitch(bool isChecked, bool disabled, string slot, string ariaLabel, Action<bool> onChanged)
    {
        var thumb = new Span
        {
            Class = BlockParts.Cn(
                "pointer-events-none block size-4 rounded-pill bg-surface shadow-resting transition-transform",
                isChecked ? "translate-x-[14px]" : "translate-x-0"),
        };

        var btn = new UIButton
        {
            Role = Role.Switch,
            Disabled = disabled,
            Class = BlockParts.Cn(
                "inline-flex h-5 w-9 shrink-0 items-center rounded-pill p-0.5 border border-transparent cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:cursor-not-allowed",
                isChecked ? "bg-accent" : "bg-border-strong"),
            OnClick = _ =>
            {
                if (!disabled) onChanged(!isChecked);
            },
            Children = [thumb],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-checked"] = isChecked ? "true" : "false";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static SvgDocument StockLevelIcon(string level, bool tracked) => !tracked
        ? ArcIcons.CircleMinus
        : level switch
        {
            "out" => ArcIcons.CircleX,
            "low" => ArcIcons.TriangleAlert,
            _ => ArcIcons.CircleCheck,
        };

    private static string StockLevelIconClass(string level, bool tracked) => !tracked
        ? "text-muted"
        : level switch
        {
            "out" => "text-danger",
            "low" => "text-warning",
            _ => "text-success",
        };

    private static Div BuildAvatarBadge(string personSlug, int sizePx = 24)
    {
        string name = FormatPersonName(personSlug);
        string bgHex = personSlug switch
        {
            "sofia-ramirez" => "#5B4CE6",
            "mateo-alvarez" => "#D97706",
            "chloe-nguyen" => "#0D9488",
            "hannah-walsh" => "#E11D48",
            "daniel-kim" => "#2563EB",
            "ava-mitchell" => "#9333EA",
            "jordan-reyes" => "#16A34A",
            "olivia-bennett" => "#0284C7",
            _ => "#52525B",
        };
        return new Div
        {
            Class = "inline-flex shrink-0 items-center justify-center rounded-pill font-semibold text-white select-none",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "width:{0}px;height:{0}px;background-color:{1};font-size:{2}px;",
                sizePx,
                bgHex,
                sizePx <= 22 ? 9 : 10),
            Children = [new UIText(BlockParts.InitialsOf(name))],
        };
    }

    private static SvgDocument GetCachedVariantSparklineSvg(string variantKey, double share)
    {
        if (s_sparklineCache.TryGetValue(variantKey, out var cached)) return cached;

        int start = Math.Max(0, DefaultDailyUnits.Count - 30);
        int count = DefaultDailyUnits.Count - start;
        if (count <= 0) return s_emptySparkline;

        var values = new double[count];
        for (int i = 0; i < count; i++) values[i] = DefaultDailyUnits[start + i] * share;
        var doc = BuildSparklineSvg(values);
        s_sparklineCache[variantKey] = doc;
        return doc;
    }

    private static SvgDocument BuildSparklineSvg(IReadOnlyList<double> values)
    {
        if (values.Count == 0) return s_emptySparkline;
        double max = 1.0;
        for (int i = 0; i < values.Count; i++)
        {
            if (values[i] > max) max = values[i];
        }
        double step = values.Count > 1 ? 100.0 / (values.Count - 1) : 100.0;
        var pts = new StringBuilder(values.Count * 12);
        for (int i = 0; i < values.Count; i++)
        {
            if (i > 0) pts.Append(" L");
            double x = i * step;
            double y = 26.0 - values[i] / max * 22.0;
            pts.Append(x.ToString("0.0", CultureInfo.InvariantCulture))
               .Append(',')
               .Append(y.ToString("0.0", CultureInfo.InvariantCulture));
        }
        string line = pts.ToString();
        string svg =
            "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 28\" preserveAspectRatio=\"none\">" +
            "<path d=\"M0,28 L" + line + " L100,28 Z\" fill=\"#38BDF8\" fill-opacity=\"0.16\"/>" +
            "<path d=\"M" + line + "\" fill=\"none\" stroke=\"#0EA5E9\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
            "</svg>";
        return SvgDocument.Parse(svg);
    }

    private static (string Name, string Detail, SvgDocument Icon, string ToneClass) GetChannelMeta(string id) => id switch
    {
        "online" => ("Online store", "fernhill.co", s_iconStore, "text-secondary"),
        "instagram" => ("Instagram", "Shop tab and tagged posts", s_brandInstagram, "text-[#E4405F]"),
        "tiktok" => ("TikTok Shop", "Needs a product video", s_brandTikTok, "text-foreground"),
        "amazon" => ("Amazon", "Fulfilled by merchant", s_brandAmazon, "text-[#FF9900]"),
        _ => (id, "", s_iconStore, "text-secondary"),
    };

    private static (SvgDocument Icon, string ToneClass) GetSourceMark(string id) => id switch
    {
        "instagram" => (s_brandInstagram, "text-[#E4405F]"),
        "google" => (s_brandGoogle, "text-[#4285F4]"),
        "tiktok" => (s_brandTikTok, "text-foreground"),
        "email" => (ArcIcons.Mail, "text-secondary"),
        _ => (ArcIcons.Globe, "text-secondary"),
    };

    private static int ParseWholeInt(string? raw, int fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        var sb = new StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            if (char.IsDigit(raw[i])) sb.Append(raw[i]);
        }
        return int.TryParse(sb.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;
    }

    // ----------------------------------------------------------------- Private Data Records

    private sealed record DraftSnapshot(
        string Name,
        string Summary,
        string Status,
        List<string> Tags,
        List<string> Channels,
        List<ProductPhotoSpec> Images,
        Dictionary<string, ProductVariantState> Variants)
    {
        public DraftSnapshot DeepCopy() => new(
            Name,
            Summary,
            Status,
            new List<string>(Tags),
            new List<string>(Channels),
            new List<ProductPhotoSpec>(Images),
            new Dictionary<string, ProductVariantState>(Variants, StringComparer.Ordinal));
    }

    private sealed record AnalyticsSeriesData(
        double[] Values,
        string[] Labels,
        double Revenue,
        int Orders,
        int Units,
        double ConversionPct,
        double AverageOrder,
        int? TrendPct,
        string RangeLabel);

    private readonly record struct TextCacheKey(
        string Text,
        int FontSizeDeciPt,
        int WeightHash,
        bool Tabular,
        int MaxWidthBucket,
        bool Ellipsis);

    // =================================================================================================
    // ISOLATED LEAF 1: Left Fernhill Store Sidebar (Docked Desktop + Narrow Slide-Over Overlay)
    // =================================================================================================
    private sealed partial class SidebarLeaf : Component
    {
        public ProductDetail Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;
        public bool OverlayOnly { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;

            if (OverlayOnly && !owner._narrowSidebarOpen)
            {
                return new Fragment();
            }

            var content = BuildSidebarInner(owner, OverlayOnly);
            if (!OverlayOnly)
            {
                var aside = new Div
                {
                    Class = "hidden @[820px]:flex! w-[216px] shrink-0 flex-col border-r border-border-subtle bg-surface-raised min-h-0 overflow-hidden",
                    Children = [content],
                };
                aside.Attributes["data-slot"] = "arc-pd-sidebar";
                return aside;
            }

            var drawer = new Div
            {
                Class = "absolute top-0 left-0 bottom-0 flex w-[256px] max-w-[calc(100%-48px)] flex-col border-r border-border bg-surface-raised shadow-floating overflow-hidden",
                OnPointerDown = e => e.StopPropagation(),
                Children = [content],
            };
            drawer.Attributes["data-slot"] = "arc-pd-sidebar-overlay";

            return new Div
            {
                Class = "@[820px]:hidden! absolute inset-0 z-30 bg-scrim",
                OnPointerDown = _ => owner.SetNarrowSidebarOpen(false),
                Children = [drawer],
            };
        }

        private static Div BuildSidebarInner(ProductDetail owner, bool showClose)
        {
            // Workspace header
            var wsMark = new Div
            {
                Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[8px] bg-[#16A34A]/15 text-[#15803D] font-semibold text-xs",
                Children = [new UIText(BlockParts.InitialsOf(owner.Brand))],
            };

            var wsHeaderChildren = new NodeList
            {
                wsMark,
                new Div
                {
                    Class = "flex flex-1 min-w-0 flex-col",
                    Children =
                    [
                        new Span { Class = "text-[13px] font-semibold text-foreground truncate leading-tight", Children = [new UIText(owner.Brand)] },
                        new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText("Home goods, 2 locations")] },
                    ],
                },
            };

            if (showClose)
            {
                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetNarrowSidebarOpen(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["aria-label"] = "Close navigation";
                wsHeaderChildren.Add(closeBtn);
            }

            var wsHeader = new Div
            {
                Class = "flex items-center gap-2.5 border-b border-border-subtle px-3 py-3 shrink-0",
                Children = wsHeaderChildren,
            };

            // Primary nav items matching official eX
            int lowCount = owner.LowOrOutVariantCount;
            (string Id, string Label, SvgDocument Icon, int? Count)[] navItems =
            [
                ("home", "Home", ArcIcons.House, null),
                ("orders", "Orders", s_iconReceipt, 14),
                ("products", "Products", ArcIcons.Package, null),
                ("inventory", "Inventory", s_iconWarehouse, lowCount > 0 ? lowCount : null),
                ("customers", "Customers", ArcIcons.Users, null),
                ("discounts", "Discounts", s_iconBadgePercent, null),
                ("analytics", "Analytics", s_iconChartCol, null),
            ];

            string activePrimary = owner._activeNav == "products-list" || owner._activeNav.StartsWith("product:", StringComparison.Ordinal)
                ? "products"
                : owner._activeNav;

            var navList = new NodeList();
            for (int i = 0; i < navItems.Length; i++)
            {
                var item = navItems[i];
                bool isActive = string.Equals(activePrimary, item.Id, StringComparison.Ordinal);
                string target = item.Id == "products"
                    ? (owner._activeNav == "products" ? "products-list" : "products")
                    : item.Id;

                var btnChildren = new NodeList
                {
                    BlockParts.Glyph(item.Icon, BlockParts.Cn("size-4 shrink-0", isActive ? "text-foreground" : "text-muted")),
                    new Span { Class = "flex-1 truncate text-left", Children = [new UIText(item.Label)] },
                };
                if (item.Count.HasValue)
                {
                    btnChildren.Add(new Span
                    {
                        Class = "text-[11px] text-muted tabular-nums",
                        Children = [new UIText(item.Count.Value.ToString(CultureInfo.InvariantCulture))],
                    });
                }

                var navBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex h-8 w-full items-center gap-2.5 rounded-[8px] px-2.5 text-[13px] cursor-pointer transition-colors",
                        isActive ? "bg-surface-muted font-medium text-foreground" : "text-secondary hover:bg-surface-muted/70 hover:text-foreground"),
                    OnClick = _ => owner.SetNavSection(target),
                    Children = btnChildren,
                };
                navBtn.Attributes["type"] = "button";
                navBtn.Attributes["data-slot"] = "arc-pd-nav-" + item.Id;
                navList.Add(navBtn);
            }

            // Recently edited products list matching official eJ
            var recentList = new NodeList();
            var allRecent = new List<RecentProductSummary>(1 + DefaultRecentProducts.Count)
            {
                new(ProductId, string.IsNullOrWhiteSpace(owner._draft.Name) ? owner.ProductName : owner._draft.Name,
                    owner._draft.Images[0].Id, owner._draft.Status, owner.TotalAvailable),
            };
            allRecent.AddRange(DefaultRecentProducts);

            string? activeRecentId = owner._activeNav == "products"
                ? ProductId
                : owner._activeNav.StartsWith("product:", StringComparison.Ordinal)
                    ? owner._activeNav[8..]
                    : null;

            for (int i = 0; i < allRecent.Count; i++)
            {
                var p = allRecent[i];
                bool current = string.Equals(p.Id, activeRecentId, StringComparison.Ordinal);
                string pId = p.Id;

                (string MetaText, string MetaClass) = p.Status switch
                {
                    "draft" => ("Draft", "text-muted"),
                    "archived" => ("Archived", "text-muted"),
                    _ when p.Available <= 0 => ("Sold out", "text-danger"),
                    _ when p.Available <= 5 => (p.Available.ToString(CultureInfo.InvariantCulture) + " left", "text-warning"),
                    _ => (p.Available.ToString(CultureInfo.InvariantCulture), "text-muted"),
                };

                var rowBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex h-9 w-full items-center gap-2.5 rounded-[8px] px-2 text-[12.5px] cursor-pointer transition-colors",
                        current ? "bg-surface-muted font-medium text-foreground" : "text-secondary hover:bg-surface-muted/70 hover:text-foreground"),
                    OnClick = _ => owner.SetNavSection(pId == ProductId ? "products" : "product:" + pId),
                    Children =
                    [
                        BuildThumbVisual(p.ImageId, p.Id == ProductId ? "clay" : "oat", 20, 5),
                        new Span { Class = "flex-1 truncate text-left", Children = [new UIText(p.Name)] },
                        new Span { Class = BlockParts.Cn("shrink-0 text-[11px] tabular-nums", MetaClass), Children = [new UIText(MetaText)] },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["data-slot"] = "arc-pd-recent-" + p.Id;
                recentList.Add(rowBtn);
            }

            var scrollBody = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto px-2.5 py-3 min-h-0",
                Children =
                [
                    new Div { Class = "flex flex-col gap-0.5", Children = navList },
                    new Div
                    {
                        Class = "flex flex-col gap-1 pt-2 border-t border-border-subtle",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 px-2 py-1 text-[11px] font-medium text-muted",
                                Children =
                                [
                                    BlockParts.Glyph(s_iconHistory, "size-3.5"),
                                    new UIText("Recently edited"),
                                ],
                            },
                            new Div { Class = "flex flex-col gap-0.5", Children = recentList },
                        ],
                    },
                ],
            };

            // Footer: quick actions + Sofia Ramirez account
            var costBtn = new UIButton
            {
                Class = "flex h-7 w-full items-center justify-between rounded-[7px] px-2 text-[11.5px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.ToggleShowCost(),
                Children =
                [
                    new Span { Class = "truncate", Children = [new UIText("Show cost and margin")] },
                    new Span { Class = BlockParts.Cn("text-[11px] font-medium", owner._showCost ? "text-accent" : "text-muted"), Children = [new UIText(owner._showCost ? "On" : "Off")] },
                ],
            };
            costBtn.Attributes["type"] = "button";
            costBtn.Attributes["data-slot"] = "arc-pd-toggle-cost";

            var resetBtn = new UIButton
            {
                Class = "flex h-7 w-full items-center gap-1.5 rounded-[7px] px-2 text-[11.5px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.ResetDemoData(),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.RotateCcw, "size-3 text-muted"),
                    new UIText("Reset demo data"),
                ],
            };
            resetBtn.Attributes["type"] = "button";
            resetBtn.Attributes["data-slot"] = "arc-pd-reset-demo";

            var footer = new Div
            {
                Class = "flex flex-col gap-1 border-t border-border-subtle px-2.5 py-2.5 shrink-0",
                Children =
                [
                    costBtn,
                    resetBtn,
                    new Div
                    {
                        Class = "flex items-center gap-2.5 px-1.5 pt-2 mt-1 border-t border-border-subtle",
                        Children =
                        [
                            BuildAvatarBadge(AccountId, 26),
                            new Div
                            {
                                Class = "flex flex-1 min-w-0 flex-col",
                                Children =
                                [
                                    new Span { Class = "text-xs font-medium text-foreground truncate leading-tight", Children = [new UIText(AccountName)] },
                                    new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText(AccountEmail)] },
                                ],
                            },
                        ],
                    },
                ],
            };

            return new Div
            {
                Class = "flex flex-1 flex-col min-h-0",
                Children = [wsHeader, scrollBody, footer],
            };
        }
    }

    // =================================================================================================
    // ISOLATED LEAF 2: Top Product Header + Section Tabs (Overview / Inventory / Analytics / Storefront)
    // =================================================================================================
    private sealed partial class HeaderLeaf : Component
    {
        public ProductDetail Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            bool onProduct = owner._activeNav == "products";
            int dirty = owner.DirtyChangeCount;
            string displayTitle = onProduct
                ? (string.IsNullOrWhiteSpace(owner._draft.Name) ? owner.ProductName : owner._draft.Name)
                : ResolveElsewhereTitle(owner._activeNav);

            // Narrow menu trigger
            var menuBtn = new UIButton
            {
                Class = "inline-flex @[820px]:hidden! size-8 shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetNarrowSidebarOpen(!owner._narrowSidebarOpen),
                Children = [BlockParts.Glyph(ArcIcons.Menu, "size-4")],
            };
            menuBtn.Attributes["type"] = "button";
            menuBtn.Attributes["aria-label"] = "Open navigation";
            menuBtn.Attributes["data-slot"] = "arc-pd-menu-btn";

            var storeCrumb = new UIButton
            {
                Class = "text-[11.5px] text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetNavSection("home"),
                Children = [new UIText(owner.Brand)],
            };
            storeCrumb.Attributes["type"] = "button";

            var productsCrumb = new UIButton
            {
                Class = "text-[11.5px] text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetNavSection("products-list"),
                Children = [new UIText("Products")],
            };
            productsCrumb.Attributes["type"] = "button";

            var crumbs = new NodeList { storeCrumb };
            if (onProduct || owner._activeNav.StartsWith("product:", StringComparison.Ordinal))
            {
                crumbs.Add(new Span { Class = "text-[11px] text-muted", Children = [new UIText("/")] });
                crumbs.Add(productsCrumb);
            }

            string metaText = dirty > 0
                ? dirty.ToString(CultureInfo.InvariantCulture) + (dirty == 1 ? " unsaved change" : " unsaved changes")
                : "Saved, updated " + owner._updatedLabel;

            var titleBlock = new Div
            {
                Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                Children =
                [
                    new Div { Class = "flex items-center gap-1.5", Children = crumbs },
                    new Div
                    {
                        Class = "flex items-baseline gap-2.5 min-w-0",
                        Children =
                        [
                            new Span { Class = "text-[16px] font-semibold tracking-tight text-foreground truncate", Children = [new UIText(displayTitle)] },
                            onProduct
                                ? new Span
                                {
                                    Class = BlockParts.Cn("hidden @[560px]:inline! text-xs whitespace-nowrap", dirty > 0 ? "text-secondary font-medium" : "text-muted"),
                                    Children = [new UIText(metaText)],
                                }
                                : new Fragment(),
                        ],
                    },
                ],
            };

            var actionNodes = new NodeList();
            if (onProduct)
            {
                if (dirty > 0)
                {
                    var discardBtn = new UIButton
                    {
                        Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => owner.DiscardChanges(),
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5"),
                            new Span { Class = "hidden @[500px]:inline!", Children = [new UIText("Discard")] },
                        ],
                    };
                    discardBtn.Attributes["type"] = "button";
                    discardBtn.Attributes["aria-label"] = "Discard changes";
                    discardBtn.Attributes["data-slot"] = "arc-pd-discard";
                    actionNodes.Add(discardBtn);
                }

                var previewBtn = new UIButton
                {
                    Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => owner.SetView("storefront"),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Eye, "size-3.5 text-secondary"),
                        new Span { Class = "hidden @[460px]:inline!", Children = [new UIText("Preview")] },
                    ],
                };
                previewBtn.Attributes["type"] = "button";
                previewBtn.Attributes["aria-label"] = "Preview in store";
                previewBtn.Attributes["data-slot"] = "arc-pd-preview";
                actionNodes.Add(previewBtn);

                bool canSave = dirty > 0;
                bool justSaved = owner._saveState == "saved" && dirty == 0;
                var saveBtn = new UIButton
                {
                    Disabled = !canSave && !justSaved,
                    Class = BlockParts.Cn(
                        "inline-flex h-8 min-w-[60px] @[460px]:min-w-[76px]! items-center justify-center gap-1.5 rounded-[8px] px-2.5 @[460px]:px-3! text-xs font-medium cursor-pointer transition-opacity disabled:opacity-45 disabled:cursor-default",
                        "bg-accent text-accent-foreground hover:opacity-95"),
                    OnClick = _ => owner.SaveChanges(),
                    Children =
                    [
                        justSaved ? BlockParts.Glyph(ArcIcons.Check, "size-3.5") : new Fragment(),
                        new UIText(justSaved ? "Saved" : "Save"),
                    ],
                };
                saveBtn.Attributes["type"] = "button";
                saveBtn.Attributes["data-slot"] = "arc-pd-save";
                actionNodes.Add(saveBtn);

                // Narrow Variant inspector toggle button
                var variantToggle = new UIButton
                {
                    Class = "inline-flex @[1060px]:hidden! size-8 shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetNarrowVariantOpen(!owner._narrowVariantOpen),
                    Children = [BlockParts.Glyph(ArcIcons.PanelRight, "size-4")],
                };
                variantToggle.Attributes["type"] = "button";
                variantToggle.Attributes["aria-label"] = "Open variant editor";
                variantToggle.Attributes["data-slot"] = "arc-pd-variant-drawer-btn";
                actionNodes.Add(variantToggle);
            }

            var topRow = new Div
            {
                Class = "flex items-center gap-2.5 px-3.5 pt-3 pb-2.5 min-w-0 overflow-hidden",
                Children =
                [
                    menuBtn,
                    titleBlock,
                    new Div { Class = "flex items-center gap-1.5 shrink-0", Children = actionNodes },
                ],
            };

            var headerChildren = new NodeList { topRow };

            if (onProduct)
            {
                var tabButtons = new NodeList();
                for (int i = 0; i < s_productTabs.Length; i++)
                {
                    var t = s_productTabs[i];
                    bool active = string.Equals(owner._activeView, t.Id, StringComparison.Ordinal);
                    string tabId = t.Id;
                    var tabBtn = new UIButton
                    {
                        Role = Role.Tab,
                        Class = BlockParts.Cn(
                            "relative inline-flex h-9 items-center px-3 text-[13px] font-medium cursor-pointer transition-colors border-b-2 -mb-px whitespace-nowrap",
                            active
                                ? "border-foreground text-foreground"
                                : "border-transparent text-muted hover:text-foreground"),
                        OnClick = _ => owner.SetView(tabId),
                        Children = [new UIText(t.Label)],
                    };
                    tabBtn.Attributes["type"] = "button";
                    tabBtn.Attributes["aria-selected"] = active ? "true" : "false";
                    tabBtn.Attributes["data-slot"] = "arc-pd-tab-" + t.Id;
                    tabButtons.Add(tabBtn);
                }

                headerChildren.Add(new Div
                {
                    Class = "flex items-center gap-1 px-3.5 border-t border-border-subtle/50 overflow-x-auto min-w-0",
                    Children = tabButtons,
                });
            }

            var header = new Div
            {
                Class = "flex flex-col border-b border-border-subtle bg-surface shrink-0 min-w-0 overflow-hidden",
                Children = headerChildren,
            };
            header.Attributes["data-slot"] = "arc-pd-header";
            return header;
        }

        private static string ResolveElsewhereTitle(string navId)
        {
            if (navId.StartsWith("product:", StringComparison.Ordinal))
            {
                string id = navId[8..];
                return DefaultRecentProducts.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.Ordinal))?.Name ?? "Product";
            }
            return s_elsewhereCopy.TryGetValue(navId, out var pair) ? pair.Label : "Products";
        }
    }

    // =================================================================================================
    // ISOLATED LEAF 3: Main Scrollable Workspace (Overview / Inventory / Analytics / Storefront / Elsewhere)
    // =================================================================================================
    private sealed partial class MainContentLeaf : Component
    {
        public ProductDetail Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;

            if (owner._activeNav != "products")
            {
                return BuildElsewherePane(owner);
            }

            Node inner = owner._activeView switch
            {
                "inventory" => BuildInventoryTab(owner),
                "analytics" => BuildAnalyticsTab(owner),
                "storefront" => BuildStorefrontTab(owner),
                _ => BuildOverviewTab(owner),
            };

            string padClass = owner._activeView == "storefront" ? "p-0" : "p-3";
            var scroller = new Div
            {
                Class = BlockParts.Cn("flex-1 min-h-0 overflow-y-auto bg-background", padClass),
                Children = [inner],
            };
            scroller.Attributes["data-slot"] = "arc-pd-main";
            return scroller;
        }

        // ------------------------------------------------------------- Elsewhere Placeholder View
        private static Div BuildElsewherePane(ProductDetail owner)
        {
            string title;
            string body;
            if (owner._activeNav.StartsWith("product:", StringComparison.Ordinal))
            {
                string pId = owner._activeNav[8..];
                var prod = DefaultRecentProducts.FirstOrDefault(p => string.Equals(p.Id, pId, StringComparison.Ordinal));
                title = prod?.Name ?? "Product";
                body = prod is null
                    ? "Product catalog preview."
                    : prod.Status == "draft"
                        ? "A draft, hidden from every channel. This preview opens on one product."
                        : prod.Available <= 0
                            ? "Sold out at both locations. This preview opens on one product."
                            : prod.Available.ToString(CultureInfo.InvariantCulture) + " available across both locations. This preview opens on one product.";
            }
            else if (s_elsewhereCopy.TryGetValue(owner._activeNav, out var pair))
            {
                title = pair.Label;
                body = pair.Text + " This preview opens on one product.";
            }
            else
            {
                title = "Products";
                body = "All 14 products in the catalog. This preview opens on one product.";
            }

            var backBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer mt-2",
                OnClick = _ => owner.SetNavSection("products"),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"),
                    new UIText("Back to " + (string.IsNullOrWhiteSpace(owner._draft.Name) ? owner.ProductName : owner._draft.Name)),
                ],
            };
            backBtn.Attributes["type"] = "button";
            backBtn.Attributes["data-slot"] = "arc-pd-back-to-product";

            var box = new Div
            {
                Class = "flex flex-1 min-h-0 items-start justify-center overflow-y-auto p-10 bg-background",
                Children =
                [
                    new Div
                    {
                        Class = "flex max-w-[420px] flex-col items-start gap-2 rounded-[14px] border border-border bg-surface p-6",
                        Children =
                        [
                            new Span { Class = "text-base font-semibold text-foreground", Children = [new UIText(title)] },
                            new Span { Class = "text-[13px] text-secondary leading-relaxed", Children = [new UIText(body)] },
                            backBtn,
                        ],
                    },
                ],
            };
            box.Attributes["data-slot"] = "arc-pd-elsewhere";
            return box;
        }

        // ------------------------------------------------------------- TAB 1: Overview (Hero + Variants + Channels)
        private static Div BuildOverviewTab(ProductDetail owner)
        {
            var images = owner._draft.Images;
            int activeIdx = Math.Max(0, images.FindIndex(p => string.Equals(p.Id, owner._activeOverviewPhotoId, StringComparison.Ordinal)));
            var activePhoto = images[activeIdx];

            // 1A. Retained 60fps Studio Gallery Stage
            var gallerySurface = new DrawingSurface(owner._paintOverviewGalleryDelegate)
            {
                Ref = owner._gallerySurfaceRef,
                Measure = owner._measureOverviewGalleryDelegate,
                ClipToBounds = true,
                Class = "block w-full rounded-[12px] border border-border-subtle bg-surface-muted select-none cursor-pointer",
                Style = "width: 100%; height: 184px;",
                Role = Role.Image,
                AriaLabel = activePhoto.Alt,
                OnPointerMove = owner._overviewGalleryMoveDelegate,
                OnPointerLeave = owner._overviewGalleryLeaveDelegate,
                OnPointerDown = owner._overviewGalleryDownDelegate,
            };
            gallerySurface.Attributes["data-slot"] = "arc-pd-gallery-canvas";

            Node coverAction;
            if (activeIdx == 0)
            {
                coverAction = new Span
                {
                    Class = "inline-flex h-6 items-center rounded-pill bg-surface/90 px-2.5 text-[11.5px] font-medium text-foreground shadow-resting",
                    Children = [new UIText("Cover")],
                };
            }
            else
            {
                var makeCoverBtn = new UIButton
                {
                    Class = "inline-flex h-6 items-center rounded-pill bg-surface/90 px-2.5 text-[11.5px] font-medium text-foreground shadow-resting hover:bg-surface cursor-pointer",
                    OnClick = _ => owner.MakeCoverPhoto(activePhoto.Id),
                    Children = [new UIText("Make cover")],
                };
                makeCoverBtn.Attributes["type"] = "button";
                makeCoverBtn.Attributes["data-slot"] = "arc-pd-make-cover";
                coverAction = makeCoverBtn;
            }

            var removePhotoBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-pill bg-surface/90 text-foreground shadow-resting hover:bg-surface cursor-pointer",
                OnClick = _ => owner.RemovePhoto(activePhoto.Id),
                Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5")],
            };
            removePhotoBtn.Attributes["type"] = "button";
            removePhotoBtn.Attributes["aria-label"] = "Remove this photo";
            removePhotoBtn.Attributes["data-slot"] = "arc-pd-remove-photo";

            var stageWrap = new Div
            {
                Class = "relative w-full",
                Children =
                [
                    gallerySurface,
                    new Div
                    {
                        Class = "absolute inset-x-2.5 bottom-2.5 flex items-center justify-between gap-2",
                        Children = [coverAction, removePhotoBtn],
                    },
                ],
            };

            // Thumbnail strip + Add Photo
            var thumbItems = new NodeList();
            for (int i = 0; i < images.Count; i++)
            {
                var img = images[i];
                bool isCurrent = string.Equals(img.Id, activePhoto.Id, StringComparison.Ordinal);
                string pId = img.Id;
                var tBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "relative size-10 shrink-0 overflow-hidden rounded-[8px] p-0 cursor-pointer border transition-opacity",
                        isCurrent ? "border-foreground ring-1 ring-foreground opacity-100" : "border-border-subtle opacity-75 hover:opacity-100"),
                    OnClick = _ => owner.SelectOverviewPhoto(pId),
                    Children = [new Svg { Document = GetSceneThumbSvg(img.Id, ResolveFinishForPhoto(img.Id, "clay")), Class = "w-full h-full" }],
                };
                tBtn.Attributes["type"] = "button";
                tBtn.Attributes["aria-label"] = "Photo " + (i + 1).ToString(CultureInfo.InvariantCulture) + " of " + images.Count.ToString(CultureInfo.InvariantCulture);
                tBtn.Attributes["data-slot"] = "arc-pd-thumb-" + img.Id;
                thumbItems.Add(tBtn);
            }

            var addPhotoBtn = new UIButton
            {
                Disabled = images.Count >= 8,
                Class = "inline-flex size-10 shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-45 disabled:cursor-default",
                OnClick = _ => owner.AddExtraPhoto(),
                Children = [BlockParts.Glyph(s_iconImagePlus, "size-4")],
            };
            addPhotoBtn.Attributes["type"] = "button";
            addPhotoBtn.Attributes["aria-label"] = "Add photo";
            addPhotoBtn.Attributes["data-slot"] = "arc-pd-add-photo";
            thumbItems.Add(addPhotoBtn);

            var mediaCol = new Div
            {
                Class = "flex w-full @[560px]:w-[248px]! max-w-full shrink-0 flex-col gap-2.5 min-w-0",
                Children =
                [
                    stageWrap,
                    new Div { Class = "flex flex-wrap items-center gap-1.5", Children = thumbItems },
                    new Span
                    {
                        Class = "text-[11.5px] text-muted",
                        Children = [new UIText(images.Count.ToString(CultureInfo.InvariantCulture) + " photos. Click to inspect; the first is the cover.")],
                    },
                ],
            };

            // 1B. Product Details Form Column
            string statusNote = owner._draft.Status switch
            {
                "active" => "Live on " + owner._draft.Channels.Count.ToString(CultureInfo.InvariantCulture) + (owner._draft.Channels.Count == 1 ? " channel" : " channels"),
                "draft" => "Hidden from every channel",
                _ => "Archived products stay in old orders",
            };

            var tagChips = new NodeList();
            for (int i = 0; i < owner._draft.Tags.Count; i++)
            {
                string tag = owner._draft.Tags[i];
                var rmBtn = new UIButton
                {
                    Class = "inline-flex size-4 items-center justify-center rounded-pill text-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.RemoveTag(tag),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3")],
                };
                rmBtn.Attributes["type"] = "button";
                rmBtn.Attributes["aria-label"] = "Remove tag " + tag;
                rmBtn.Attributes["data-slot"] = "arc-pd-tag-remove-" + tag.ToLowerInvariant().Replace(" ", "-");

                tagChips.Add(new Span
                {
                    Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-muted px-2.5 py-0.5 text-xs font-medium text-foreground",
                    Children = [new UIText(tag), rmBtn],
                });
            }

            var addTagInput = new ArcInput
            {
                Value = owner._tagDraftInput,
                Placeholder = "Add a tag",
                Size = ControlSize.Small,
                Class = "w-[132px]",
                ValueChanged = v => owner._tagDraftInput = v,
                Rest = new AttributeDictionary { ["data-slot"] = "arc-pd-tag-input" },
            };
            var addTagBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.AddTag(owner._tagDraftInput),
                Children = [new UIText("Add")],
            };
            addTagBtn.Attributes["type"] = "button";
            addTagBtn.Attributes["data-slot"] = "arc-pd-tag-add";

            var facts = new Div
            {
                Class = "flex flex-wrap gap-2 border-t border-border-subtle pt-2",
                Children =
                [
                    BuildFactCell("Collection", DefaultCollection),
                    BuildFactCell("Vendor", DefaultVendor),
                    BuildFactCell("Type", DefaultProductType),
                    new Div
                    {
                        Class = "flex flex-1 min-w-[76px] flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-[11.5px] text-muted", Children = [new UIText("Rating")] },
                            new Div
                            {
                                Class = "flex items-center gap-1 text-[13px] text-foreground tabular-nums",
                                Children =
                                [
                                    BlockParts.Glyph(s_iconStarFilled, "size-3.5 text-[#F59E0B]"),
                                    new UIText(DefaultRating.ToString("0.0", CultureInfo.InvariantCulture)),
                                    new Span { Class = "text-[11.5px] text-muted", Children = [new UIText(DefaultReviewCount.ToString(CultureInfo.InvariantCulture) + " reviews")] },
                                ],
                            },
                        ],
                    },
                ],
            };

            string descHint = owner._draft.Summary.Length.ToString(CultureInfo.InvariantCulture) + " characters"
                + (owner._draft.Summary.Length < 80 ? ", aim for 80 or more" : "");

            var detailsCol = new Div
            {
                Class = "flex flex-1 min-w-0 @[560px]:min-w-[240px]! flex-col gap-1.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText("Title")] },
                            new ArcInput
                            {
                                Value = owner._draft.Name,
                                Size = ControlSize.Small,
                                ValueChanged = owner.SetProductTitle,
                                Rest = new AttributeDictionary { ["data-slot"] = "arc-pd-title-input" },
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText("Status")] },
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-2.5",
                                Children =
                                [
                                    new SegmentedControl
                                    {
                                        Options = s_statusOptions,
                                        Value = owner._draft.Status,
                                        ValueChanged = owner.SetProductStatus,
                                        Size = ControlSize.Small,
                                    },
                                    new Span { Class = "text-xs text-muted", Children = [new UIText(statusNote)] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText("Description")] },
                            new Textarea
                            {
                                Value = owner._draft.Summary,
                                Rows = 2,
                                ValueChanged = owner.SetProductSummary,
                                Rest = new AttributeDictionary { ["data-slot"] = "arc-pd-summary-input" },
                            },
                            new Span { Class = "text-[11.5px] text-muted tabular-nums", Children = [new UIText(descHint)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText("Tags")] },
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-1.5",
                                Children = [new Fragment { Children = tagChips }, addTagInput, addTagBtn],
                            },
                        ],
                    },
                    facts,
                ],
            };

            var heroRow = new Div
            {
                Class = "flex flex-col @[560px]:flex-row! items-start gap-4 rounded-[12px] border border-border bg-surface p-3 min-w-0 overflow-hidden",
                Children = [mediaCol, detailsCol],
            };

            // 2. Variants Card
            var variantsCard = BuildVariantsCard(owner);

            // 3. Sales Channels Card
            var channelsCard = BuildChannelsCard(owner);

            return new Div
            {
                Class = "flex flex-col gap-2.5",
                Children = [heroRow, variantsCard, channelsCard],
            };
        }

        private static Div BuildFactCell(string label, string value) => new()
        {
            Class = "flex flex-1 min-w-[92px] flex-col gap-0.5",
            Children =
            [
                new Span { Class = "text-[11.5px] text-muted", Children = [new UIText(label)] },
                new Span { Class = "text-[13px] text-foreground truncate", Children = [new UIText(value)] },
            ],
        };

        private static Div BuildVariantsCard(ProductDetail owner)
        {
            var finishOpts = new SegmentedOption[1 + DefaultFinishes.Count];
            finishOpts[0] = new("all", "All");
            for (int i = 0; i < DefaultFinishes.Count; i++)
            {
                finishOpts[i + 1] = new(DefaultFinishes[i].Id, DefaultFinishes[i].Name);
            }

            var visibleKeys = owner._variantKeys.Where(k =>
            {
                var v = owner.GetVariant(k);
                bool finMatch = owner._variantFinishFilter == "all" || string.Equals(v.FinishId, owner._variantFinishFilter, StringComparison.Ordinal);
                bool lowMatch = !owner._lowStockOnly || !string.Equals(owner.GetStockLevel(k), "in", StringComparison.Ordinal);
                return finMatch && lowMatch;
            }).ToList();

            int maxOnHand = Math.Max(12, owner._variantKeys.Max(owner.GetOnHand));

            var rows = new NodeList();
            if (visibleKeys.Count == 0)
            {
                rows.Add(new Div
                {
                    Class = "px-4 py-6 text-center text-xs text-muted",
                    Children = [new UIText("No variants are low on stock")],
                });
            }
            else
            {
                for (int i = 0; i < visibleKeys.Count; i++)
                {
                    string key = visibleKeys[i];
                    var v = owner.GetVariant(key);
                    int avail = owner.GetAvailable(key);
                    int onHand = owner.GetOnHand(key);
                    string level = ComputeStockLevel(avail, v);
                    int sold30 = s_defaultSold30.TryGetValue(key, out int s30) ? s30 : 0;
                    bool selected = string.Equals(key, owner._selectedVariantKey, StringComparison.Ordinal);
                    double fillPct = Math.Clamp(onHand / (double)maxOnHand * 100.0, 0.0, 100.0);

                    string meterColor = level switch
                    {
                        "out" => "bg-danger",
                        "low" => "bg-warning",
                        _ => "bg-foreground/45",
                    };

                    var rowBtn = new UIButton
                    {
                        Role = Role.Option,
                        Class = BlockParts.Cn(
                            "flex w-full items-center gap-3 rounded-[10px] px-3 py-2.5 text-left cursor-pointer transition-colors",
                            selected ? "bg-surface-muted" : "hover:bg-surface-muted/60"),
                        OnClick = _ => owner.SelectVariant(key),
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-1 min-w-0 items-center gap-2.5",
                                Children =
                                [
                                    BuildThumbVisual(owner.GetVariantImage(key).Id, v.FinishId, 32, 8),
                                    new Div
                                    {
                                        Class = "flex flex-col min-w-0",
                                        Children =
                                        [
                                            new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText(owner.GetVariantDisplayName(key))] },
                                            new Span { Class = "text-[11.5px] text-muted tabular-nums truncate", Children = [new UIText(v.Sku)] },
                                        ],
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex w-[64px] @[520px]:w-[76px]! shrink-0 items-baseline gap-1.5 text-[13px] text-foreground tabular-nums",
                                Children =
                                [
                                    new UIText(FormatMoney(v.Price)),
                                    v.CompareAt.HasValue && v.CompareAt.Value > v.Price
                                        ? new Span { Class = "text-[11px] text-muted line-through", Children = [new UIText(FormatMoney(v.CompareAt.Value))] }
                                        : new Fragment(),
                                ],
                            },
                            new Div
                            {
                                Class = "hidden @[520px]:flex! w-[112px] shrink-0 items-center gap-2",
                                Children =
                                [
                                    new Span
                                    {
                                        Class = "w-7 text-xs text-foreground tabular-nums",
                                        Children = [new UIText(v.Track ? avail.ToString(CultureInfo.InvariantCulture) : "—")],
                                    },
                                    v.Track
                                        ? new Div
                                        {
                                            Class = "h-1 flex-1 overflow-hidden rounded-pill bg-foreground/10",
                                            Children =
                                            [
                                                new Div
                                                {
                                                    Class = BlockParts.Cn("h-full rounded-pill", meterColor),
                                                    Style = "width: " + fillPct.ToString("0.0", CultureInfo.InvariantCulture) + "%;",
                                                },
                                            ],
                                        }
                                        : new Span { Class = "text-[11px] text-muted", Children = [new UIText("Untracked")] },
                                ],
                            },
                            new Span
                            {
                                Class = "hidden @[640px]:inline! w-[58px] shrink-0 text-right text-xs text-secondary tabular-nums",
                                Children = [new UIText(sold30.ToString(CultureInfo.InvariantCulture))],
                            },
                            new Div
                            {
                                Class = "flex w-[92px] @[520px]:w-[104px]! shrink-0 items-center justify-end gap-1.5 text-xs text-secondary",
                                Children =
                                [
                                    BlockParts.Glyph(StockLevelIcon(level, v.Track), BlockParts.Cn("size-3.5 shrink-0", StockLevelIconClass(level, v.Track))),
                                    new Span { Class = "truncate", Children = [new UIText(FormatStockStatus(level, v, avail))] },
                                ],
                            },
                        ],
                    };
                    rowBtn.Attributes["type"] = "button";
                    rowBtn.Attributes["aria-selected"] = selected ? "true" : "false";
                    rowBtn.Attributes["data-slot"] = "arc-pd-variant-" + key.Replace(":", "-");
                    rows.Add(rowBtn);
                }
            }

            var lowToggle = BuildToggleSwitch(owner._lowStockOnly, false, "arc-pd-low-stock-toggle", "Low stock only", owner.SetLowStockOnly);

            return new Div
            {
                Class = "flex flex-col overflow-hidden rounded-[12px] border border-border bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2 px-4 py-2.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-baseline gap-1.5",
                                Children =
                                [
                                    new Span { Class = "text-[13.5px] font-medium text-foreground", Children = [new UIText("Variants")] },
                                    new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(owner._variantKeys.Count.ToString(CultureInfo.InvariantCulture))] },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-3",
                                Children =
                                [
                                    new SegmentedControl
                                    {
                                        Options = finishOpts,
                                        Value = owner._variantFinishFilter,
                                        ValueChanged = owner.SetVariantFinishFilter,
                                        Size = ControlSize.Small,
                                    },
                                    new Div
                                    {
                                        Class = "flex items-center gap-2",
                                        Children =
                                        [
                                            lowToggle,
                                            new Span { Class = "text-xs text-secondary", Children = [new UIText("Low stock")] },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-3 border-y border-border-subtle px-4 py-1.5 text-[11.5px] text-muted",
                        Children =
                        [
                            new Span { Class = "flex-1 min-w-0", Children = [new UIText("Variant")] },
                            new Span { Class = "w-[64px] @[520px]:w-[76px]! shrink-0", Children = [new UIText("Price")] },
                            new Span { Class = "hidden @[520px]:inline! w-[112px] shrink-0", Children = [new UIText("Available")] },
                            new Span { Class = "hidden @[640px]:inline! w-[58px] shrink-0 text-right", Children = [new UIText("Sold, 30d")] },
                            new Span { Class = "w-[92px] @[520px]:w-[104px]! shrink-0 text-right", Children = [new UIText("Status")] },
                        ],
                    },
                    new Div { Class = "flex flex-col p-1", Children = rows },
                ],
            };
        }

        private static Div BuildChannelsCard(ProductDetail owner)
        {
            var rows = new NodeList();
            for (int i = 0; i < s_allChannels.Length; i++)
            {
                string id = s_allChannels[i];
                var meta = GetChannelMeta(id);
                bool listed = owner._draft.Channels.Contains(id, StringComparer.Ordinal);
                string sub = listed
                    ? (owner._draft.Status == "active" ? meta.Detail : "Waiting for the product to be active")
                    : "Not listed";

                rows.Add(new Div
                {
                    Class = "flex items-center gap-3 border-t border-border-subtle py-2.5",
                    Children =
                    [
                        new Span
                        {
                            Class = BlockParts.Cn("inline-flex size-5 shrink-0 items-center justify-center", meta.ToneClass),
                            Children = [BlockParts.Glyph(meta.Icon, "size-4")],
                        },
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col",
                            Children =
                            [
                                new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText(meta.Name)] },
                                new Span { Class = "text-xs text-muted truncate", Children = [new UIText(sub)] },
                            ],
                        },
                        BuildToggleSwitch(listed, false, "arc-pd-channel-" + id, "List on " + meta.Name, on => owner.ToggleChannel(id, on)),
                    ],
                });
            }

            return new Div
            {
                Class = "flex flex-col overflow-hidden rounded-[12px] border border-border bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between px-4 py-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-baseline gap-1.5",
                                Children =
                                [
                                    new Span { Class = "text-[13.5px] font-medium text-foreground", Children = [new UIText("Sales channels")] },
                                    new Span
                                    {
                                        Class = "text-xs text-muted tabular-nums",
                                        Children = [new UIText(owner._draft.Channels.Count.ToString(CultureInfo.InvariantCulture) + " of " + s_allChannels.Length.ToString(CultureInfo.InvariantCulture))],
                                    },
                                ],
                            },
                        ],
                    },
                    new Div { Class = "flex flex-col px-4 pb-2", Children = rows },
                ],
            };
        }

        // ------------------------------------------------------------- TAB 2: Inventory
        private static Div BuildInventoryTab(ProductDetail owner)
        {
            var stats = new Div
            {
                Class = "flex flex-wrap overflow-hidden rounded-[12px] border border-border bg-surface",
                Children =
                [
                    BuildKpiCell("On hand", FormatInt(owner.TotalOnHand), "Across " + DefaultLocations.Count.ToString(CultureInfo.InvariantCulture) + " locations"),
                    BuildKpiCell("Committed", FormatInt(owner.TotalCommitted), "In unfulfilled orders"),
                    BuildKpiCell("Available", FormatInt(owner.TotalAvailable), "Ready to sell"),
                    BuildKpiCell("Incoming", FormatInt(owner.TotalIncoming), owner.TotalIncoming > 0 ? "Expected " + DefaultTransfer.Eta : "Nothing on the way"),
                ],
            };

            // Transfer T-0193 banner
            string destName = DefaultLocations.First(l => l.Id == DefaultTransfer.ToLocationId).Name;
            string itemListText = string.Join(" · ", DefaultTransfer.Items.Select(kv => owner.GetVariantDisplayName(kv.Key) + ", " + kv.Value.ToString(CultureInfo.InvariantCulture)));

            Node transferAction;
            if (owner._transferReceived)
            {
                transferAction = new Span
                {
                    Class = "inline-flex items-center gap-1.5 text-xs font-medium text-success shrink-0",
                    Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Received today")],
                };
            }
            else
            {
                var rcvBtn = new UIButton
                {
                    Class = "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] border border-border bg-surface-raised px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => owner.ReceiveTransfer(),
                    Children = [BlockParts.Glyph(s_iconArrowDownToLine, "size-3.5"), new UIText("Mark received")],
                };
                rcvBtn.Attributes["type"] = "button";
                rcvBtn.Attributes["data-slot"] = "arc-pd-receive-transfer";
                transferAction = rcvBtn;
            }

            var transferBanner = new Div
            {
                Class = "flex flex-wrap items-center gap-3 rounded-[12px] border border-border bg-surface px-4 py-3",
                Children =
                [
                    BlockParts.Glyph(s_iconTruck, "size-4 text-secondary shrink-0"),
                    new Div
                    {
                        Class = "flex flex-1 min-w-[180px] flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText("Transfer " + DefaultTransfer.Id + " from " + DefaultTransfer.From + " to " + destName)] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText(itemListText)] },
                        ],
                    },
                    transferAction,
                ],
            };

            // Stock by location table
            var stockRows = new NodeList();
            for (int i = 0; i < owner._variantKeys.Count; i++)
            {
                string key = owner._variantKeys[i];
                var v = owner.GetVariant(key);
                int porto = owner.GetLocationStock(key, "porto");
                int brooklyn = owner.GetLocationStock(key, "brooklyn");
                int comm = owner.GetCommitted(key);
                int avail = owner.GetAvailable(key);
                string level = ComputeStockLevel(avail, v);
                bool selected = string.Equals(key, owner._selectedVariantKey, StringComparison.Ordinal);

                var rowBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex w-full items-center gap-3 rounded-[10px] px-3 py-2.5 text-left cursor-pointer transition-colors",
                        selected ? "bg-surface-muted" : "hover:bg-surface-muted/60"),
                    OnClick = _ => owner.SelectVariant(key),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 items-center gap-2.5",
                            Children =
                            [
                                BuildThumbVisual(owner.GetVariantImage(key).Id, v.FinishId, 28, 7),
                                new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText(owner.GetVariantDisplayName(key))] },
                            ],
                        },
                        new Span { Class = "hidden @[480px]:inline! w-[74px] shrink-0 text-right text-xs text-foreground tabular-nums", Children = [new UIText(porto.ToString(CultureInfo.InvariantCulture))] },
                        new Span { Class = "w-[64px] @[480px]:w-[86px]! shrink-0 text-right text-xs text-foreground tabular-nums", Children = [new UIText(brooklyn.ToString(CultureInfo.InvariantCulture))] },
                        new Span { Class = "hidden @[560px]:inline! w-[72px] shrink-0 text-right text-xs text-muted tabular-nums", Children = [new UIText(comm.ToString(CultureInfo.InvariantCulture))] },
                        new Div
                        {
                            Class = "flex w-[64px] @[480px]:w-[72px]! shrink-0 items-center justify-end gap-1.5 text-xs tabular-nums",
                            Children =
                            [
                                BlockParts.Glyph(StockLevelIcon(level, v.Track), BlockParts.Cn("size-3.5", StockLevelIconClass(level, v.Track))),
                                new Span { Class = "text-foreground font-medium", Children = [new UIText(avail.ToString(CultureInfo.InvariantCulture))] },
                            ],
                        },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["data-slot"] = "arc-pd-inv-row-" + key.Replace(":", "-");
                stockRows.Add(rowBtn);
            }

            var stockCard = new Div
            {
                Class = "flex flex-col overflow-hidden rounded-[12px] border border-border bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 px-4 py-3",
                        Children =
                        [
                            new Span { Class = "text-[13.5px] font-medium text-foreground", Children = [new UIText("Stock by location")] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText("Open a variant to adjust its stock")] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-3 border-y border-border-subtle px-4 py-1.5 text-[11.5px] text-muted",
                        Children =
                        [
                            new Span { Class = "flex-1 min-w-0", Children = [new UIText("Variant")] },
                            new Span { Class = "hidden @[480px]:inline! w-[74px] shrink-0 text-right", Children = [new UIText("Porto studio")] },
                            new Span { Class = "w-[64px] @[480px]:w-[86px]! shrink-0 text-right", Children = [new UIText("Brooklyn")] },
                            new Span { Class = "hidden @[560px]:inline! w-[72px] shrink-0 text-right", Children = [new UIText("Committed")] },
                            new Span { Class = "w-[64px] @[480px]:w-[72px]! shrink-0 text-right", Children = [new UIText("Available")] },
                        ],
                    },
                    new Div { Class = "flex flex-col p-1", Children = stockRows },
                ],
            };

            // History Card
            var histRows = new NodeList();
            int showCount = Math.Min(7, owner._activity.Count);
            for (int i = 0; i < showCount; i++)
            {
                var ev = owner._activity[i];
                histRows.Add(new Div
                {
                    Class = "flex items-center gap-2.5 border-t border-border-subtle py-2.5",
                    Children =
                    [
                        BuildAvatarBadge(ev.PersonId, 24),
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-wrap items-baseline gap-1 text-[12.5px] text-secondary",
                            Children =
                            [
                                new Span { Class = "font-medium text-foreground", Children = [new UIText(FormatPersonName(ev.PersonId))] },
                                new UIText(ev.Text),
                            ],
                        },
                        new Span { Class = "shrink-0 text-[11.5px] text-muted tabular-nums", Children = [new UIText(ev.When)] },
                    ],
                });
            }

            var historyCard = new Div
            {
                Class = "flex flex-col overflow-hidden rounded-[12px] border border-border bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "px-4 py-3",
                        Children = [new Span { Class = "text-[13.5px] font-medium text-foreground", Children = [new UIText("History")] }],
                    },
                    new Div { Class = "flex flex-col px-4 pb-2", Children = histRows },
                ],
            };

            return new Div
            {
                Class = "flex flex-col gap-4",
                Children = [stats, transferBanner, stockCard, historyCard],
            };
        }

        // ------------------------------------------------------------- TAB 3: Analytics
        private static Div BuildAnalyticsTab(ProductDetail owner)
        {
            var data = owner.ComputeAnalyticsSeries();
            string trendText = data.TrendPct.HasValue
                ? (data.TrendPct.Value >= 0 ? "+" : "") + data.TrendPct.Value.ToString(CultureInfo.InvariantCulture) + "% on the period before"
                : "No earlier period to compare";
            string trendTone = data.TrendPct.HasValue
                ? (data.TrendPct.Value >= 0 ? "text-success" : "text-danger")
                : "text-muted";

            var toolbar = new Div
            {
                Class = "flex flex-wrap items-center gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Options = s_rangeOptions,
                        Value = owner._analyticsRangeDays.ToString(CultureInfo.InvariantCulture),
                        ValueChanged = v => owner.SetAnalyticsRange(ParseWholeInt(v, 30)),
                        Size = ControlSize.Small,
                    },
                    new Span { Class = "text-xs text-muted", Children = [new UIText(data.RangeLabel)] },
                ],
            };

            var stats = new Div
            {
                Class = "flex flex-wrap overflow-hidden rounded-[12px] border border-border bg-surface",
                Children =
                [
                    BuildKpiCell("Revenue", FormatMoney(data.Revenue), trendText, trendTone),
                    BuildKpiCell("Orders", FormatInt(data.Orders), FormatInt(data.Units) + " units"),
                    BuildKpiCell("Conversion", data.ConversionPct.ToString("0.00", CultureInfo.InvariantCulture) + "%", "Store average 0.71%"),
                    BuildKpiCell("Average order", FormatMoney(data.AverageOrder), "Including multi lamp orders"),
                ],
            };

            string chartHeading = owner._analyticsMetric switch
            {
                "units" => "Units sold by day",
                "views" => "Page views by day",
                _ => "Revenue by day",
            };

            var chartSurface = new DrawingSurface(owner._paintAnalyticsChartDelegate)
            {
                Ref = owner._analyticsSurfaceRef,
                Measure = owner._measureAnalyticsChartDelegate,
                ClipToBounds = true,
                Class = "block w-full select-none cursor-crosshair",
                Style = "width: 100%; height: 224px;",
                Role = Role.Image,
                AriaLabel = chartHeading,
                OnPointerMove = owner._analyticsMoveDelegate,
                OnPointerLeave = owner._analyticsLeaveDelegate,
                OnPointerDown = owner._analyticsDownDelegate,
            };
            chartSurface.Attributes["data-slot"] = "arc-pd-analytics-canvas";

            var chartCard = new Div
            {
                Class = "flex flex-col overflow-hidden rounded-[12px] border border-border bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2 px-4 py-2.5",
                        Children =
                        [
                            new Span { Class = "text-[13.5px] font-medium text-foreground", Children = [new UIText(chartHeading)] },
                            new SegmentedControl
                            {
                                Options = s_metricOptions,
                                Value = owner._analyticsMetric,
                                ValueChanged = owner.SetAnalyticsMetric,
                                Size = ControlSize.Small,
                            },
                        ],
                    },
                    new Div { Class = "px-2 pb-2", Children = [chartSurface] },
                ],
            };

            // Traffic sources card (scaled by range / 30)
            double scale = owner._analyticsRangeDays / 30.0;
            var scaledSources = DefaultTrafficSources
                .Select(s => new ProductTrafficSource(s.Id, s.Label, (int)Math.Round(s.Visits * scale), (int)Math.Round(s.Orders * scale)))
                .ToList();
            int maxVisits = Math.Max(1, scaledSources.Max(s => s.Visits));

            var sourceRows = new NodeList();
            for (int i = 0; i < scaledSources.Count; i++)
            {
                var s = scaledSources[i];
                var (icon, toneCls) = GetSourceMark(s.Id);
                double pct = Math.Clamp(s.Visits / (double)maxVisits * 100.0, 2.0, 100.0);
                sourceRows.Add(new Div
                {
                    Class = "flex items-center gap-3 py-2",
                    Children =
                    [
                        new Span { Class = BlockParts.Cn("inline-flex size-5 shrink-0 items-center justify-center", toneCls), Children = [BlockParts.Glyph(icon, "size-4")] },
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col gap-1.5",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-2 text-[12.5px]",
                                    Children =
                                    [
                                        new Span { Class = "text-foreground truncate", Children = [new UIText(s.Label)] },
                                        new Span { Class = "text-foreground tabular-nums", Children = [new UIText(FormatInt(s.Visits))] },
                                    ],
                                },
                                new Div
                                {
                                    Class = "h-1 w-full overflow-hidden rounded-pill bg-foreground/10",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "h-full rounded-pill bg-[#0EA5E9]/80",
                                            Style = "width: " + pct.ToString("0.0", CultureInfo.InvariantCulture) + "%;",
                                        },
                                    ],
                                },
                            ],
                        },
                        new Span
                        {
                            Class = "w-[68px] shrink-0 text-right text-xs text-foreground tabular-nums",
                            Children =
                            [
                                new UIText(s.Orders.ToString(CultureInfo.InvariantCulture)),
                                new Span { Class = "text-muted", Children = [new UIText(" orders")] },
                            ],
                        },
                    ],
                });
            }

            var sourcesCard = new Div
            {
                Class = "flex flex-1 min-w-0 @[560px]:min-w-[260px]! flex-col overflow-hidden rounded-[12px] border border-border bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between px-4 py-3",
                        Children =
                        [
                            new Span { Class = "text-[13.5px] font-medium text-foreground", Children = [new UIText("Traffic sources")] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText("Visits and orders")] },
                        ],
                    },
                    new Div { Class = "flex flex-col px-4 pb-3", Children = sourceRows },
                ],
            };

            // Recent orders card (top 5)
            var orderRows = new NodeList();
            int orderShow = Math.Min(5, DefaultOrders.Count);
            for (int i = 0; i < orderShow; i++)
            {
                var ord = DefaultOrders[i];
                bool refunded = string.Equals(ord.Status, "Refunded", StringComparison.Ordinal);
                orderRows.Add(new Div
                {
                    Class = "flex items-center gap-2.5 border-t border-border-subtle py-2.5",
                    Children =
                    [
                        BuildAvatarBadge(ord.CustomerId, 24),
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col",
                            Children =
                            [
                                new Span { Class = "text-[12.5px] font-medium text-foreground truncate", Children = [new UIText(FormatPersonName(ord.CustomerId))] },
                                new Span
                                {
                                    Class = "text-[11.5px] text-muted truncate",
                                    Children = [new UIText(ord.Id + ", " + owner.GetVariantDisplayName(ord.VariantKey) + (ord.Quantity > 1 ? " × " + ord.Quantity.ToString(CultureInfo.InvariantCulture) : ""))],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex shrink-0 flex-col items-end",
                            Children =
                            [
                                new Span
                                {
                                    Class = BlockParts.Cn("text-[12.5px] font-medium tabular-nums", refunded ? "text-muted line-through" : "text-foreground"),
                                    Children = [new UIText(FormatMoney(ord.Total))],
                                },
                                new Span { Class = "text-[11px] text-muted", Children = [new UIText(refunded ? "Refunded" : ord.When)] },
                            ],
                        },
                    ],
                });
            }

            var ordersCard = new Div
            {
                Class = "flex flex-1 min-w-0 @[560px]:min-w-[260px]! flex-col overflow-hidden rounded-[12px] border border-border bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between px-4 py-3",
                        Children =
                        [
                            new Span { Class = "text-[13.5px] font-medium text-foreground", Children = [new UIText("Recent orders")] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText(DefaultOrders.Count.ToString(CultureInfo.InvariantCulture) + " this week")] },
                        ],
                    },
                    new Div { Class = "flex flex-col px-4 pb-2", Children = orderRows },
                ],
            };

            return new Div
            {
                Class = "flex flex-col gap-4",
                Children =
                [
                    toolbar,
                    stats,
                    chartCard,
                    new Div { Class = "flex flex-wrap items-start gap-4", Children = [sourcesCard, ordersCard] },
                ],
            };
        }

        private static Div BuildKpiCell(string label, string value, string meta, string? metaClass = null) => new()
        {
            Class = "flex flex-1 min-w-[140px] flex-col gap-0.5 border-r border-b border-border-subtle px-4 py-3",
            Children =
            [
                new Span { Class = "text-xs text-secondary", Children = [new UIText(label)] },
                new Span { Class = "text-xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(value)] },
                new Span { Class = BlockParts.Cn("text-[11.5px] truncate", metaClass ?? "text-muted"), Children = [new UIText(meta)] },
            ],
        };

        // ------------------------------------------------------------- TAB 4: Live Embedded Storefront PDP
        private static Div BuildStorefrontTab(ProductDetail owner)
        {
            bool mobile = owner._storefrontDevice == "mobile";
            string prodName = string.IsNullOrWhiteSpace(owner._draft.Name) ? owner.ProductName : owner._draft.Name;
            var finish = GetFinishSpec(owner._storefrontFinishId);
            var size = GetSizeSpec(owner._storefrontSizeId);
            string variantKey = finish.Id + ":" + size.Id;
            var variant = owner.GetVariant(variantKey);
            bool soldOut = owner.IsVariantSoldOut(variantKey);
            bool notified = owner.IsVariantNotified(variantKey);
            var imgs = owner.GetStorefrontImages(finish.Id);
            int slideIdx = Math.Clamp(owner._storefrontSlideIndex, 0, Math.Max(0, imgs.Count - 1));

            // 1. Storefront Preview Toolbar (fernhill.co/products/arch-lamp + Desktop/Mobile switcher)
            var storeBar = new Div
            {
                Class = "flex flex-wrap items-center gap-3 border-b border-border-subtle bg-surface px-4 py-2 shrink-0",
                Children =
                [
                    new Span { Class = "text-xs text-secondary tabular-nums truncate", Children = [new UIText("fernhill.co/products/" + ProductId)] },
                    owner.IsDirty
                        ? new Span { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] text-muted", Children = [new UIText("Showing unsaved changes")] }
                        : new Fragment(),
                    new Div
                    {
                        Class = "ml-auto",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Options = s_deviceOptions,
                                Value = owner._storefrontDevice,
                                ValueChanged = owner.SetStorefrontDevice,
                                Size = ControlSize.Small,
                            },
                        ],
                    },
                ],
            };

            // 2. Storefront Top Bar (Breadcrumb + Interactive Bag pill button)
            int bagCount = owner.BagItemCount;
            var bagBtn = new UIButton
            {
                Class = "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-pill border border-border bg-surface-muted px-3 text-xs font-medium text-foreground hover:border-border-strong cursor-pointer",
                OnClick = _ => owner.SetBagOpen(true),
                Children =
                [
                    BlockParts.Glyph(s_iconShoppingBag, "size-4"),
                    new Span { Class = "tabular-nums", Children = [new UIText(bagCount.ToString(CultureInfo.InvariantCulture))] },
                ],
            };
            bagBtn.Attributes["type"] = "button";
            bagBtn.Attributes["aria-label"] = bagCount.ToString(CultureInfo.InvariantCulture) + " items in bag";
            bagBtn.Attributes["data-slot"] = "arc-pd-bag-btn";

            var pdpTop = new Div
            {
                Class = "flex items-center justify-between gap-3 px-5 py-3.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 min-w-0 text-xs text-muted",
                        Children =
                        [
                            new Span { Class = "hidden @[520px]:inline!", Children = [new UIText(owner.Brand)] },
                            new Span { Class = "hidden @[520px]:inline!", Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5")] },
                            new Span { Class = "hidden @[520px]:inline!", Children = [new UIText(DefaultCollection)] },
                            new Span { Class = "hidden @[520px]:inline!", Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5")] },
                            new Span { Class = "truncate text-foreground font-medium", Children = [new UIText(prodName)] },
                        ],
                    },
                    bagBtn,
                ],
            };

            // 3. Storefront Gallery Carousel on retained 60fps DrawingSurface
            var sfSurface = new DrawingSurface(owner._paintStorefrontGalleryDelegate)
            {
                Ref = owner._storefrontSurfaceRef,
                Measure = owner._measureStorefrontGalleryDelegate,
                ClipToBounds = true,
                Class = "block w-full rounded-[14px] border border-border-subtle bg-surface-muted select-none cursor-grab",
                Style = mobile ? "width: 100%; height: 320px;" : "width: 100%; height: 380px;",
                Role = Role.Image,
                AriaLabel = prodName + " photos, " + finish.Name + " finish",
                OnPointerDown = owner._storefrontDownDelegate,
                OnPointerMove = owner._storefrontMoveDelegate,
                OnPointerUp = owner._storefrontUpDelegate,
                OnPointerLeave = owner._storefrontLeaveDelegate,
            };
            sfSurface.Attributes["data-slot"] = "arc-pd-storefront-canvas";

            var zoomBtn = new UIButton
            {
                Class = "absolute top-3 right-3 inline-flex size-8 items-center justify-center rounded-pill bg-surface/85 text-foreground shadow-resting hover:bg-surface cursor-pointer",
                OnClick = _ => owner.SetLightboxOpen(true, imgs[slideIdx].Id, finish.Id, size.Id),
                Children = [BlockParts.Glyph(ArcIcons.ZoomIn, "size-4")],
            };
            zoomBtn.Attributes["type"] = "button";
            zoomBtn.Attributes["aria-label"] = "Zoom photo";
            zoomBtn.Attributes["data-slot"] = "arc-pd-zoom-btn";

            var prevBtn = new UIButton
            {
                Disabled = slideIdx <= 0,
                Class = "inline-flex h-7 items-center gap-1 rounded-[7px] border border-border bg-surface px-2 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-40 disabled:cursor-default",
                OnClick = _ => owner.StepStorefrontSlide(-1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3.5"), new UIText("Prev")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["data-slot"] = "arc-pd-carousel-prev";

            var nextBtn = new UIButton
            {
                Disabled = slideIdx >= imgs.Count - 1,
                Class = "inline-flex h-7 items-center gap-1 rounded-[7px] border border-border bg-surface px-2 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-40 disabled:cursor-default",
                OnClick = _ => owner.StepStorefrontSlide(1),
                Children = [new UIText("Next"), BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["data-slot"] = "arc-pd-carousel-next";

            var sfThumbs = new NodeList();
            for (int i = 0; i < imgs.Count; i++)
            {
                int idx = i;
                bool active = i == slideIdx;
                var tb = new UIButton
                {
                    Class = BlockParts.Cn(
                        "relative flex-1 min-w-[54px] h-16 overflow-hidden rounded-[12px] p-0 cursor-pointer border-2 transition-opacity",
                        active ? "border-foreground opacity-100" : "border-transparent opacity-70 hover:opacity-100"),
                    OnClick = _ => owner.SelectStorefrontSlide(idx),
                    Children = [new Svg { Document = GetSceneThumbSvg(imgs[i].Id, finish.Id), Class = "w-full h-full" }],
                };
                tb.Attributes["type"] = "button";
                tb.Attributes["aria-label"] = "Show photo " + (i + 1).ToString(CultureInfo.InvariantCulture) + " of " + imgs.Count.ToString(CultureInfo.InvariantCulture);
                tb.Attributes["data-slot"] = "arc-pd-sf-thumb-" + i.ToString(CultureInfo.InvariantCulture);
                sfThumbs.Add(tb);
            }

            var mediaPane = new Div
            {
                Class = mobile ? "flex w-full flex-col gap-3 min-w-0" : "flex flex-1 min-w-0 @[620px]:min-w-[280px]! flex-col gap-3",
                Children =
                [
                    new Div { Class = "relative w-full", Children = [sfSurface, zoomBtn] },
                    new Div { Class = "flex items-center gap-2", Children = sfThumbs },
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs text-muted",
                        Children =
                        [
                            new Span { Children = [new UIText("Drag or click thumbnails · " + (slideIdx + 1).ToString(CultureInfo.InvariantCulture) + " of " + imgs.Count.ToString(CultureInfo.InvariantCulture))] },
                            new Div { Class = "flex items-center gap-1.5", Children = [prevBtn, nextBtn] },
                        ],
                    },
                ],
            };

            // 4. Storefront Right Info Column
            var wishBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex size-9 shrink-0 items-center justify-center rounded-pill border border-border bg-surface hover:border-border-strong cursor-pointer",
                    owner._wishlisted ? "text-danger" : "text-secondary"),
                OnClick = _ => owner.ToggleWishlist(),
                Children = [BlockParts.Glyph(owner._wishlisted ? s_iconHeartFilled : ArcIcons.Heart, "size-4")],
            };
            wishBtn.Attributes["type"] = "button";
            wishBtn.Attributes["aria-pressed"] = owner._wishlisted ? "true" : "false";
            wishBtn.Attributes["aria-label"] = owner._wishlisted ? "Remove from saved" : "Save for later";
            wishBtn.Attributes["data-slot"] = "arc-pd-wishlist-btn";

            var shareBtn = new UIButton
            {
                Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-pill border border-border bg-surface text-secondary hover:border-border-strong cursor-pointer",
                OnClick = _ => owner.CopyProductLink(),
                Children = [BlockParts.Glyph(ArcIcons.Share2, "size-4")],
            };
            shareBtn.Attributes["type"] = "button";
            shareBtn.Attributes["aria-label"] = "Share product link";
            shareBtn.Attributes["data-slot"] = "arc-pd-share-btn";

            // Finish swatches
            var swatches = new NodeList();
            for (int i = 0; i < DefaultFinishes.Count; i++)
            {
                var fin = DefaultFinishes[i];
                bool selected = string.Equals(fin.Id, finish.Id, StringComparison.Ordinal);
                string finId = fin.Id;
                var swBtn = new UIButton
                {
                    Role = Role.Radio,
                    Class = BlockParts.Cn(
                        "relative inline-flex size-9 items-center justify-center rounded-pill p-1 cursor-pointer transition-colors",
                        selected ? "ring-2 ring-foreground" : "ring-1 ring-border hover:ring-border-strong"),
                    OnClick = _ => owner.SelectStorefrontFinish(finId),
                    Children =
                    [
                        new Span
                        {
                            Class = "block size-full rounded-pill border border-foreground/15",
                            Style = "background-color: " + fin.SwatchHex + ";",
                        },
                    ],
                };
                swBtn.Attributes["type"] = "button";
                swBtn.Attributes["aria-checked"] = selected ? "true" : "false";
                swBtn.Attributes["aria-label"] = fin.Name;
                swBtn.Attributes["data-slot"] = "arc-pd-finish-" + fin.Id;
                swatches.Add(swBtn);
            }

            // Size cards
            var sizeCards = new NodeList();
            for (int i = 0; i < DefaultSizes.Count; i++)
            {
                var sz = DefaultSizes[i];
                string szKey = finish.Id + ":" + sz.Id;
                bool szOut = owner.IsVariantSoldOut(szKey);
                bool selected = string.Equals(sz.Id, size.Id, StringComparison.Ordinal);
                int szPrice = owner.GetVariant(szKey).Price;
                string szId = sz.Id;

                var szBtn = new UIButton
                {
                    Role = Role.Radio,
                    Class = BlockParts.Cn(
                        "flex flex-1 min-w-[116px] flex-col items-start gap-0.5 rounded-[10px] border px-3.5 py-2.5 text-left cursor-pointer transition-colors",
                        selected ? "border-foreground bg-surface-raised ring-1 ring-foreground" : "border-border bg-surface hover:border-border-strong"),
                    OnClick = _ => owner.SelectStorefrontSize(szId),
                    Children =
                    [
                        new Span
                        {
                            Class = BlockParts.Cn("text-[13px] font-medium", szOut ? "text-muted line-through" : "text-foreground"),
                            Children = [new UIText(sz.Name)],
                        },
                        new Span
                        {
                            Class = "text-xs text-muted tabular-nums",
                            Children = [new UIText(szOut ? "Sold out" : FormatMoney(szPrice))],
                        },
                    ],
                };
                szBtn.Attributes["type"] = "button";
                szBtn.Attributes["aria-checked"] = selected ? "true" : "false";
                szBtn.Attributes["data-slot"] = "arc-pd-size-" + sz.Id;
                sizeCards.Add(szBtn);
            }

            // Buy row: Quantity stepper + Add to bag (or Notify me when back)
            var decBtn = new UIButton
            {
                Disabled = owner._storefrontQuantity <= 1 || soldOut,
                Class = "inline-flex size-9 items-center justify-center rounded-pill text-foreground hover:bg-surface-muted cursor-pointer disabled:text-muted disabled:cursor-default",
                OnClick = _ => owner.SetStorefrontQuantity(owner._storefrontQuantity - 1),
                Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3.5")],
            };
            decBtn.Attributes["type"] = "button";
            decBtn.Attributes["aria-label"] = "Decrease quantity";
            decBtn.Attributes["data-slot"] = "arc-pd-qty-dec";

            var incBtn = new UIButton
            {
                Disabled = owner._storefrontQuantity >= owner.MaxQuantity || soldOut,
                Class = "inline-flex size-9 items-center justify-center rounded-pill text-foreground hover:bg-surface-muted cursor-pointer disabled:text-muted disabled:cursor-default",
                OnClick = _ => owner.SetStorefrontQuantity(owner._storefrontQuantity + 1),
                Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5")],
            };
            incBtn.Attributes["type"] = "button";
            incBtn.Attributes["aria-label"] = "Increase quantity";
            incBtn.Attributes["data-slot"] = "arc-pd-qty-inc";

            var stepper = new Div
            {
                Class = "inline-flex h-10 items-center rounded-pill border border-border bg-surface px-1 shrink-0",
                Children =
                [
                    decBtn,
                    new Span
                    {
                        Class = "min-w-[26px] text-center text-[13px] font-medium text-foreground tabular-nums",
                        Children = [new UIText(owner._storefrontQuantity.ToString(CultureInfo.InvariantCulture))],
                    },
                    incBtn,
                ],
            };

            UIButton ctaBtn;
            if (soldOut)
            {
                ctaBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "inline-flex h-10 flex-1 items-center justify-center gap-2 rounded-pill border px-4 text-[13px] font-medium cursor-pointer transition-colors",
                        notified ? "border-border bg-surface text-success" : "border-border-strong bg-surface text-foreground hover:bg-surface-muted"),
                    OnClick = _ => owner.RequestBackInStockNotify(),
                    Children =
                    [
                        BlockParts.Glyph(notified ? ArcIcons.Check : ArcIcons.Bell, "size-4"),
                        new UIText(notified ? "We will email you" : "Notify me when it is back"),
                    ],
                };
                ctaBtn.Attributes["type"] = "button";
                ctaBtn.Attributes["data-slot"] = "arc-pd-notify-btn";
            }
            else
            {
                bool justAdded = owner._addButtonState == "added";
                ctaBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "inline-flex h-10 flex-1 items-center justify-center gap-2 rounded-pill px-4 text-[13px] font-medium cursor-pointer transition-colors",
                        justAdded ? "bg-success text-background" : "bg-accent text-accent-foreground hover:opacity-95"),
                    OnClick = _ => owner.AddToBag(),
                    Children =
                    [
                        justAdded ? BlockParts.Glyph(ArcIcons.Check, "size-4") : new Fragment(),
                        new UIText(justAdded ? "Added to bag" : "Add to bag, " + FormatMoney(variant.Price * owner._storefrontQuantity)),
                    ],
                };
                ctaBtn.Attributes["type"] = "button";
                ctaBtn.Attributes["data-slot"] = "arc-pd-add-to-bag";
            }

            // Shipping & warranty perks
            var shippingItems = new NodeList();
            for (int i = 0; i < DefaultShipping.Count; i++)
            {
                var perk = DefaultShipping[i];
                shippingItems.Add(new Div
                {
                    Class = "flex items-start gap-2.5 text-[12.5px]",
                    Children =
                    [
                        BlockParts.Glyph(s_perkIcons[i % s_perkIcons.Length], "size-4 text-secondary mt-0.5 shrink-0"),
                        new Div
                        {
                            Class = "flex flex-wrap gap-x-2",
                            Children =
                            [
                                new Span { Class = "font-medium text-foreground", Children = [new UIText(perk.Title)] },
                                new Span { Class = "text-muted", Children = [new UIText(perk.Text)] },
                            ],
                        },
                    ],
                });
            }

            // Reviews summary + Interactive 5-to-1 Rating Distribution Histogram + Filtered Reviews
            int distSum = Math.Max(1, DefaultRatingDistribution.Sum());
            var barRows = new NodeList();
            for (int i = 0; i < DefaultRatingDistribution.Count; i++)
            {
                int starNum = 5 - i;
                int cnt = DefaultRatingDistribution[i];
                double pct = cnt / (double)distSum * 100.0;
                bool activeStar = owner._reviewStarFilter == starNum;
                int capturedStar = starNum;

                var barBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex w-full items-center gap-2.5 rounded-[6px] px-1.5 py-0.5 text-xs tabular-nums cursor-pointer transition-colors",
                        activeStar ? "bg-surface-muted text-foreground font-medium" : "text-muted hover:bg-surface-muted/60"),
                    OnClick = _ => owner.SetReviewStarFilter(capturedStar),
                    Children =
                    [
                        new Span { Class = "w-3 text-left", Children = [new UIText(starNum.ToString(CultureInfo.InvariantCulture))] },
                        new Div
                        {
                            Class = "h-1.5 flex-1 overflow-hidden rounded-pill bg-surface-muted",
                            Children =
                            [
                                new Div
                                {
                                    Class = "h-full rounded-pill bg-foreground",
                                    Style = "width: " + pct.ToString("0.0", CultureInfo.InvariantCulture) + "%;",
                                },
                            ],
                        },
                        new Span { Class = "w-7 text-right", Children = [new UIText(cnt.ToString(CultureInfo.InvariantCulture))] },
                    ],
                };
                barBtn.Attributes["type"] = "button";
                barBtn.Attributes["data-slot"] = "arc-pd-review-bar-" + starNum.ToString(CultureInfo.InvariantCulture);
                barRows.Add(barBtn);
            }

            var filteredReviews = DefaultStorefrontReviews
                .Where(r => !owner._reviewStarFilter.HasValue || r.Stars == owner._reviewStarFilter.Value)
                .ToList();
            if (owner._reviewSort == "highest") filteredReviews.Sort((a, b) => b.Stars.CompareTo(a.Stars));
            else if (owner._reviewSort == "helpful") filteredReviews.Sort((a, b) => b.HelpfulCount.CompareTo(a.HelpfulCount));

            var reviewCards = new NodeList();
            if (filteredReviews.Count == 0)
            {
                reviewCards.Add(new Div
                {
                    Class = "rounded-[10px] border border-border-subtle bg-surface-raised p-3 text-xs text-muted",
                    Children = [new UIText("No reviews match this star filter. Click the star bar again to clear.")],
                });
            }
            else
            {
                for (int i = 0; i < filteredReviews.Count; i++)
                {
                    var rev = filteredReviews[i];
                    reviewCards.Add(new Div
                    {
                        Class = "flex flex-col gap-1 rounded-[10px] border border-border-subtle bg-surface p-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new Span { Class = "text-[12.5px] font-medium text-foreground", Children = [new UIText(rev.Title)] },
                                    new Span { Class = "text-[11px] text-[#F59E0B]", Children = [new UIText(new string('★', rev.Stars))] },
                                ],
                            },
                            new Span { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(rev.Body)] },
                            new Span
                            {
                                Class = "text-[11px] text-muted",
                                Children = [new UIText(rev.Author + " · " + rev.FinishName + ", " + rev.SizeName + " · " + rev.Date)],
                            },
                        ],
                    });
                }
            }

            // Expandable Accordions (Details, Materials and dimensions, Care)
            var accordionNodes = new NodeList();
            for (int i = 0; i < DefaultSections.Count; i++)
            {
                var sec = DefaultSections[i];
                bool isOpen = owner.IsAccordionOpen(sec.Id);
                string secId = sec.Id;

                var secBtn = new UIButton
                {
                    Class = "flex h-12 w-full items-center justify-between text-[13px] font-medium text-foreground cursor-pointer",
                    OnClick = _ => owner.ToggleAccordion(secId),
                    Children =
                    [
                        new UIText(sec.Title),
                        BlockParts.Glyph(isOpen ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-4 text-muted"),
                    ],
                };
                secBtn.Attributes["type"] = "button";
                secBtn.Attributes["aria-expanded"] = isOpen ? "true" : "false";
                secBtn.Attributes["data-slot"] = "arc-pd-accordion-" + sec.Id;

                var bodyParas = new NodeList();
                if (isOpen)
                {
                    for (int p = 0; p < sec.Body.Count; p++)
                    {
                        bodyParas.Add(new Span { Class = "text-[12.5px] text-secondary leading-relaxed", Children = [new UIText(sec.Body[p])] });
                    }
                }

                accordionNodes.Add(new Div
                {
                    Class = "border-b border-border-subtle",
                    Children =
                    [
                        secBtn,
                        isOpen ? new Div { Class = "flex flex-col gap-2 pb-3.5", Children = bodyParas } : new Fragment(),
                    ],
                });
            }

            var infoPane = new Div
            {
                Class = mobile ? "flex w-full flex-col gap-5 min-w-0" : "flex flex-1 min-w-0 @[620px]:min-w-[280px]! flex-col gap-5",
                Children =
                [
                    // Title + Wishlist + Share + Price + Rating + Summary
                    new Div
                    {
                        Class = "flex flex-col gap-2.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-start justify-between gap-2",
                                Children =
                                [
                                    new Span { Class = "text-2xl font-medium tracking-tight text-foreground leading-tight", Children = [new UIText(prodName)] },
                                    new Div { Class = "flex items-center gap-1.5 shrink-0", Children = [shareBtn, wishBtn] },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-3.5",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-baseline gap-2 tabular-nums",
                                        Children =
                                        [
                                            new Span { Class = "text-xl font-medium text-foreground", Children = [new UIText(FormatMoney(variant.Price))] },
                                            variant.CompareAt.HasValue && variant.CompareAt.Value > variant.Price
                                                ? new Span { Class = "text-xs text-muted line-through", Children = [new UIText(FormatMoney(variant.CompareAt.Value))] }
                                                : new Fragment(),
                                        ],
                                    },
                                    new Div
                                    {
                                        Class = "flex items-center gap-1.5 text-xs text-foreground tabular-nums",
                                        Children =
                                        [
                                            BlockParts.Glyph(s_iconStarFilled, "size-3.5 text-foreground"),
                                            new UIText(DefaultRating.ToString("0.0", CultureInfo.InvariantCulture)),
                                            new Span { Class = "text-muted", Children = [new UIText("(" + DefaultReviewCount.ToString(CultureInfo.InvariantCulture) + ")")] },
                                        ],
                                    },
                                ],
                            },
                            new Span { Class = "text-[13px] text-secondary leading-relaxed", Children = [new UIText(owner._draft.Summary)] },
                        ],
                    },
                    // Finish picker
                    new Div
                    {
                        Class = "flex flex-col gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 text-[13px]",
                                Children =
                                [
                                    new Span { Class = "font-medium text-foreground", Children = [new UIText("Finish")] },
                                    new Span { Class = "text-muted", Children = [new UIText(finish.Name)] },
                                ],
                            },
                            new Div { Class = "flex items-center gap-2.5", Children = swatches },
                        ],
                    },
                    // Size picker
                    new Div
                    {
                        Class = "flex flex-col gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 text-[13px]",
                                Children =
                                [
                                    new Span { Class = "font-medium text-foreground", Children = [new UIText("Size")] },
                                    new Span { Class = "text-muted", Children = [new UIText(size.Note)] },
                                ],
                            },
                            new Div { Class = "flex flex-wrap gap-2", Children = sizeCards },
                        ],
                    },
                    // Buy Row
                    new Div { Class = "flex items-center gap-2.5", Children = [stepper, ctaBtn] },
                    // Shipping perks
                    new Div { Class = "flex flex-col gap-2.5 border-y border-border-subtle py-3.5", Children = shippingItems },
                    // Accordions
                    new Div { Class = "flex flex-col border-t border-border-subtle", Children = accordionNodes },
                    // Reviews histogram + verified reviews
                    new Div
                    {
                        Class = "flex flex-col gap-3 pt-1",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-5",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-col gap-0.5",
                                        Children =
                                        [
                                            new Span { Class = "text-3xl font-medium tracking-tight text-foreground tabular-nums leading-none", Children = [new UIText(DefaultRating.ToString("0.0", CultureInfo.InvariantCulture))] },
                                            new Span { Class = "text-xs text-muted", Children = [new UIText(DefaultReviewCount.ToString(CultureInfo.InvariantCulture) + " reviews")] },
                                        ],
                                    },
                                    new Div { Class = "flex flex-1 min-w-[160px] flex-col gap-1", Children = barRows },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new Span
                                    {
                                        Class = "text-xs font-medium text-secondary",
                                        Children = [new UIText(owner._reviewStarFilter.HasValue ? owner._reviewStarFilter.Value.ToString(CultureInfo.InvariantCulture) + "-star reviews" : "Customer reviews")],
                                    },
                                    new SegmentedControl
                                    {
                                        Options = s_reviewSortOptions,
                                        Value = owner._reviewSort,
                                        ValueChanged = owner.SetReviewSort,
                                        Size = ControlSize.Small,
                                    },
                                ],
                            },
                            new Div { Class = "flex flex-col gap-2", Children = reviewCards },
                        ],
                    },
                ],
            };

            var frameChildren = new NodeList();
            if (owner._draft.Status != "active")
            {
                frameChildren.Add(new Div
                {
                    Class = "mx-5 mt-3 rounded-[8px] bg-warning/15 px-3 py-2 text-xs text-foreground",
                    Children = [new UIText("This product is " + (owner._draft.Status == "draft" ? "a draft" : "archived") + ", so customers cannot see this page yet.")],
                });
            }
            frameChildren.Add(pdpTop);
            frameChildren.Add(new Div
            {
                Class = mobile
                    ? "flex flex-col gap-6 px-4 pb-8 min-w-0"
                    : "flex flex-col @[620px]:flex-row! items-start gap-6 @[620px]:gap-8! px-4 @[620px]:px-5! pb-10 min-w-0",
                Children = [mediaPane, infoPane],
            });

            var frame = new Div
            {
                Class = mobile
                    ? "mx-auto my-4 w-[390px] max-w-full overflow-hidden rounded-[22px] border border-border bg-surface shadow-resting"
                    : "mx-auto w-full max-w-[980px] bg-surface",
                Children = frameChildren,
            };
            frame.Attributes["data-slot"] = "arc-pd-storefront-frame";
            frame.Attributes["data-device"] = owner._storefrontDevice;

            return new Div
            {
                Class = "flex flex-col min-h-full bg-background",
                Children = [storeBar, frame],
            };
        }
    }

    // =================================================================================================
    // ISOLATED LEAF 4: Right Docked Variant Editor Panel (Desktop + Narrow Slide-Over Overlay)
    // =================================================================================================
    private sealed partial class VariantPanelLeaf : Component
    {
        public ProductDetail Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;
        public bool OverlayOnly { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            bool onProduct = owner._activeNav == "products";

            if (!onProduct) return new Fragment();
            if (OverlayOnly && !owner._narrowVariantOpen) return new Fragment();

            var inner = BuildVariantEditorInner(owner, OverlayOnly);
            if (!OverlayOnly)
            {
                var panel = new Div
                {
                    Class = "hidden @[1060px]:flex! w-[296px] shrink-0 flex-col border-l border-border-subtle bg-surface min-h-0 overflow-hidden",
                    Children = [inner],
                };
                panel.Attributes["data-slot"] = "arc-pd-variant-panel";
                return panel;
            }

            var sheet = new Div
            {
                Class = "absolute top-0 right-0 bottom-0 z-30 flex w-[324px] max-w-full flex-col border-l border-border bg-surface shadow-floating overflow-hidden",
                OnPointerDown = e => e.StopPropagation(),
                Children = [inner],
            };
            sheet.Attributes["data-slot"] = "arc-pd-variant-overlay";

            return new Div
            {
                Class = "@[1060px]:hidden! absolute inset-0 z-30 bg-scrim",
                OnPointerDown = _ => owner.SetNarrowVariantOpen(false),
                Children = [sheet],
            };
        }

        private static Div BuildVariantEditorInner(ProductDetail owner, bool showClose)
        {
            string key = owner._selectedVariantKey;
            var v = owner.GetVariant(key);
            var size = GetSizeSpec(v.SizeId);
            int idx = Math.Max(0, owner._variantKeys.IndexOf(key));
            int avail = owner.GetAvailable(key);
            string level = ComputeStockLevel(avail, v);
            int profit = v.Price - v.Cost;
            int marginPct = v.Price > 0 ? (int)Math.Round(profit / (double)v.Price * 100.0, MidpointRounding.AwayFromZero) : 0;

            int totalSold30 = 0;
            foreach (var kv in s_defaultSold30) totalSold30 += kv.Value;
            if (totalSold30 < 1) totalSold30 = 1;
            int vSold = s_defaultSold30.TryGetValue(key, out int s30) ? s30 : 0;
            double share = vSold / (double)totalSold30;

            var prevBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.StepVariant(-1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronUp, "size-4")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["aria-label"] = "Previous variant";
            prevBtn.Attributes["data-slot"] = "arc-pd-variant-prev";

            var nextBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.StepVariant(1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronDown, "size-4")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["aria-label"] = "Next variant";
            nextBtn.Attributes["data-slot"] = "arc-pd-variant-next";

            var headRight = new NodeList
            {
                new Span
                {
                    Class = "text-xs text-muted tabular-nums mr-1",
                    Children = [new UIText((idx + 1).ToString(CultureInfo.InvariantCulture) + " of " + owner._variantKeys.Count.ToString(CultureInfo.InvariantCulture))],
                },
                prevBtn,
                nextBtn,
            };
            if (showClose)
            {
                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer ml-1",
                    OnClick = _ => owner.SetNarrowVariantOpen(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["aria-label"] = "Close variant editor";
                closeBtn.Attributes["data-slot"] = "arc-pd-variant-close";
                headRight.Add(closeBtn);
            }

            var header = new Div
            {
                Class = "flex items-center gap-2.5 border-b border-border-subtle px-3.5 py-2.5 shrink-0",
                Children =
                [
                    BuildThumbVisual(owner.GetVariantImage(key).Id, v.FinishId, 30, 8),
                    new Div
                    {
                        Class = "flex flex-1 min-w-0 flex-col",
                        Children =
                        [
                            new Span { Class = "text-[13.5px] font-medium text-foreground truncate", Children = [new UIText(owner.GetVariantDisplayName(key))] },
                            new Span { Class = "text-[11.5px] text-muted truncate", Children = [new UIText(size.Note)] },
                        ],
                    },
                    new Div { Class = "flex items-center gap-0.5 shrink-0", Children = headRight },
                ],
            };

            // Variant studio preview card with floating status pill
            string statusText = FormatStockStatus(level, v, avail);
            var previewCard = new Div
            {
                Class = "relative h-[132px] w-full overflow-hidden rounded-[10px] border border-border-subtle bg-surface-muted",
                Children =
                [
                    new Svg { Document = GetSceneThumbSvg(owner.GetVariantImage(key).Id, v.FinishId), Class = "w-full h-full" },
                    new Span
                    {
                        Class = "absolute top-2.5 left-2.5 inline-flex items-center gap-1.5 rounded-pill bg-surface/90 px-2.5 py-0.5 text-[11.5px] font-medium text-foreground shadow-resting",
                        Children =
                        [
                            BlockParts.Glyph(StockLevelIcon(level, v.Track), BlockParts.Cn("size-3.5", StockLevelIconClass(level, v.Track))),
                            new UIText(statusText),
                        ],
                    },
                ],
            };

            // Pricing section
            var priceFields = new NodeList
            {
                BuildPriceField("Price", v.Price.ToString(CultureInfo.InvariantCulture), "arc-pd-price-input", val => owner.PatchVariantPrice(key, ParseWholeInt(val, v.Price))),
                BuildPriceField("Compare at", v.CompareAt.HasValue ? v.CompareAt.Value.ToString(CultureInfo.InvariantCulture) : "", "arc-pd-compare-input", val =>
                {
                    if (string.IsNullOrWhiteSpace(val)) owner.PatchVariantCompareAt(key, null);
                    else owner.PatchVariantCompareAt(key, ParseWholeInt(val, 0));
                }, placeholder: "None"),
            };
            if (owner._showCost)
            {
                priceFields.Add(BuildPriceField("Cost", v.Cost.ToString(CultureInfo.InvariantCulture), "arc-pd-cost-input", val => owner.PatchVariantCost(key, ParseWholeInt(val, v.Cost))));
            }

            var pricingChildren = new NodeList
            {
                new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText("Pricing")] },
                new Div { Class = "flex gap-2", Children = priceFields },
            };

            if (owner._showCost)
            {
                pricingChildren.Add(new Div
                {
                    Class = "flex items-center gap-4 text-xs text-muted tabular-nums",
                    Children =
                    [
                        new Span { Children = [new UIText("Profit "), new Span { Class = "font-medium text-foreground", Children = [new UIText(FormatMoney(profit))] }] },
                        new Span { Children = [new UIText("Margin "), new Span { Class = BlockParts.Cn("font-medium", marginPct < 40 ? "text-warning" : "text-foreground"), Children = [new UIText(marginPct.ToString(CultureInfo.InvariantCulture) + "%")] }] },
                    ],
                });
            }

            if (v.CompareAt.HasValue && v.CompareAt.Value <= v.Price)
            {
                pricingChildren.Add(new Span
                {
                    Class = "text-xs text-danger",
                    Children = [new UIText("Compare at should be higher than the price")],
                });
            }

            // Inventory location steppers
            var locSteppers = new NodeList();
            for (int i = 0; i < DefaultLocations.Count; i++)
            {
                var loc = DefaultLocations[i];
                int cur = owner.GetLocationStock(key, loc.Id);
                string locId = loc.Id;

                var dec = new UIButton
                {
                    Disabled = cur <= 0,
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] border border-border bg-surface text-foreground hover:bg-surface-muted cursor-pointer disabled:opacity-40 disabled:cursor-default",
                    OnClick = _ => owner.SetLocationStock(key, locId, cur - 1),
                    Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3.5")],
                };
                dec.Attributes["type"] = "button";
                dec.Attributes["aria-label"] = "Decrease " + loc.Name;
                dec.Attributes["data-slot"] = "arc-pd-stock-dec-" + loc.Id;

                var inc = new UIButton
                {
                    Disabled = cur >= 999,
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] border border-border bg-surface text-foreground hover:bg-surface-muted cursor-pointer disabled:opacity-40 disabled:cursor-default",
                    OnClick = _ => owner.SetLocationStock(key, locId, cur + 1),
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5")],
                };
                inc.Attributes["type"] = "button";
                inc.Attributes["aria-label"] = "Increase " + loc.Name;
                inc.Attributes["data-slot"] = "arc-pd-stock-inc-" + loc.Id;

                locSteppers.Add(new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Span { Class = "text-xs text-foreground truncate", Children = [new UIText(loc.Name)] },
                        new Div
                        {
                            Class = "flex items-center gap-1.5 shrink-0",
                            Children =
                            [
                                dec,
                                new Span { Class = "min-w-[30px] text-center text-xs font-medium text-foreground tabular-nums", Children = [new UIText(cur.ToString(CultureInfo.InvariantCulture))] },
                                inc,
                            ],
                        },
                    ],
                });
            }

            // Body stack
            var body = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto px-4 py-3.5 min-h-0",
                Children =
                [
                    previewCard,
                    new Div { Class = "flex flex-col gap-2", Children = pricingChildren },
                    new Div
                    {
                        Class = "flex flex-col gap-2.5 border-t border-border-subtle pt-3.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-baseline justify-between",
                                Children =
                                [
                                    new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText("Inventory")] },
                                    new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(owner.GetCommitted(key).ToString(CultureInfo.InvariantCulture) + " committed")] },
                                ],
                            },
                            new Div { Class = "flex flex-col gap-2", Children = locSteppers },
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2 pt-1",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-col min-w-0",
                                        Children =
                                        [
                                            new Span { Class = "text-xs text-foreground", Children = [new UIText("Track quantity")] },
                                            new Span { Class = "text-[11px] text-muted", Children = [new UIText("Shows sold out at zero")] },
                                        ],
                                    },
                                    BuildToggleSwitch(v.Track, false, "arc-pd-track-toggle", "Track quantity", on => owner.PatchVariantTrack(key, on)),
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-col min-w-0",
                                        Children =
                                        [
                                            new Span { Class = "text-xs text-foreground", Children = [new UIText("Sell when out of stock")] },
                                            new Span { Class = "text-[11px] text-muted", Children = [new UIText("Orders wait for the next batch")] },
                                        ],
                                    },
                                    BuildToggleSwitch(v.Oversell, !v.Track, "arc-pd-oversell-toggle", "Sell when out of stock", on => owner.PatchVariantOversell(key, on)),
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-2 border-t border-border-subtle pt-3.5",
                        Children =
                        [
                            new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText("Identifiers")] },
                            new Div
                            {
                                Class = "flex flex-col gap-1",
                                Children =
                                [
                                    new Span { Class = "text-[11.5px] text-muted", Children = [new UIText("SKU")] },
                                    new ArcInput
                                    {
                                        Value = v.Sku,
                                        Size = ControlSize.Small,
                                        ValueChanged = val => owner.PatchVariantSku(key, val),
                                        Rest = new AttributeDictionary { ["data-slot"] = "arc-pd-sku-input" },
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-1",
                                Children =
                                [
                                    new Span { Class = "text-[11.5px] text-muted", Children = [new UIText("Barcode")] },
                                    new ArcInput
                                    {
                                        Value = v.Barcode,
                                        Size = ControlSize.Small,
                                        ValueChanged = val => owner.PatchVariantBarcode(key, val),
                                        Rest = new AttributeDictionary { ["data-slot"] = "arc-pd-barcode-input" },
                                    },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-2 border-t border-border-subtle pt-3.5 pb-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-baseline justify-between",
                                Children =
                                [
                                    new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText("Sales, 30 days")] },
                                    new Span { Class = "text-xs text-foreground tabular-nums", Children = [new UIText(vSold.ToString(CultureInfo.InvariantCulture) + " sold")] },
                                ],
                            },
                            new Div
                            {
                                Class = "h-10 w-full",
                                Children = [new Svg { Document = GetCachedVariantSparklineSvg(key, share), Class = "w-full h-full" }],
                            },
                            new Span
                            {
                                Class = "text-xs text-muted",
                                Children = [new UIText(((int)Math.Round(share * 100.0)).ToString(CultureInfo.InvariantCulture) + "% of this product's units")],
                            },
                        ],
                    },
                ],
            };

            return new Div
            {
                Class = "flex flex-1 flex-col min-h-0",
                Children = [header, body],
            };
        }

        private static Div BuildPriceField(string label, string value, string slot, Action<string> onChange, string? placeholder = null) => new()
        {
            Class = "flex flex-1 min-w-0 flex-col gap-1",
            Children =
            [
                new Span { Class = "text-[11.5px] text-muted truncate", Children = [new UIText(label)] },
                new ArcInput
                {
                    Value = value,
                    Placeholder = placeholder,
                    Size = ControlSize.Small,
                    ValueChanged = onChange,
                    Rest = new AttributeDictionary { ["data-slot"] = slot },
                },
            ],
        };
    }

    // =================================================================================================
    // ISOLATED LEAF 5: Storefront Slide-Over Shopping Bag Drawer (AFTER Main Content in DOM Order)
    // =================================================================================================
    private sealed partial class BagDrawerLeaf : Component
    {
        public ProductDetail Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            if (!owner._bagOpen) return new Fragment();

            int count = owner.BagItemCount;
            int subtotal = owner.BagSubtotal;

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetBagOpen(false),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close bag";
            closeBtn.Attributes["data-slot"] = "arc-pd-bag-close";

            var itemRows = new NodeList();
            if (owner._bagItems.Count == 0)
            {
                itemRows.Add(new Div
                {
                    Class = "flex flex-1 flex-col items-center justify-center gap-2 py-12 text-center",
                    Children =
                    [
                        BlockParts.Glyph(s_iconShoppingBag, "size-8 text-muted"),
                        new Span { Class = "text-sm font-medium text-foreground", Children = [new UIText("Your bag is empty")] },
                        new Span { Class = "text-xs text-muted", Children = [new UIText("Choose a finish and size to add Arch ceramic lamp.")] },
                    ],
                });
            }
            else
            {
                for (int i = 0; i < owner._bagItems.Count; i++)
                {
                    var item = owner._bagItems[i];
                    string key = item.VariantKey;
                    string safeKey = key.Replace(":", "-");

                    var dec = new UIButton
                    {
                        Class = "inline-flex size-6 items-center justify-center rounded-pill border border-border text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => owner.UpdateBagItemQuantity(key, -1),
                        Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3")],
                    };
                    dec.Attributes["type"] = "button";
                    dec.Attributes["data-slot"] = "arc-pd-bag-dec-" + safeKey;

                    var inc = new UIButton
                    {
                        Class = "inline-flex size-6 items-center justify-center rounded-pill border border-border text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => owner.UpdateBagItemQuantity(key, 1),
                        Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3")],
                    };
                    inc.Attributes["type"] = "button";
                    inc.Attributes["data-slot"] = "arc-pd-bag-inc-" + safeKey;

                    var rm = new UIButton
                    {
                        Class = "text-[11.5px] text-muted hover:text-danger cursor-pointer",
                        OnClick = _ => owner.RemoveBagItem(key),
                        Children = [new UIText("Remove")],
                    };
                    rm.Attributes["type"] = "button";
                    rm.Attributes["data-slot"] = "arc-pd-bag-rm-" + safeKey;

                    itemRows.Add(new Div
                    {
                        Class = "flex items-start gap-3 border-b border-border-subtle py-3",
                        Children =
                        [
                            BuildThumbVisual(item.ImageId, key.Split(':')[0], 48, 10),
                            new Div
                            {
                                Class = "flex flex-1 min-w-0 flex-col gap-1",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-start justify-between gap-2",
                                        Children =
                                        [
                                            new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText(item.ProductName)] },
                                            new Span { Class = "text-[13px] font-medium text-foreground tabular-nums", Children = [new UIText(FormatMoney(item.UnitPrice * item.Quantity))] },
                                        ],
                                    },
                                    new Span { Class = "text-xs text-muted", Children = [new UIText(item.FinishName + " · " + item.SizeName)] },
                                    new Div
                                    {
                                        Class = "flex items-center justify-between pt-1",
                                        Children =
                                        [
                                            new Div
                                            {
                                                Class = "flex items-center gap-2",
                                                Children =
                                                [
                                                    dec,
                                                    new Span { Class = "text-xs font-medium text-foreground tabular-nums", Children = [new UIText(item.Quantity.ToString(CultureInfo.InvariantCulture))] },
                                                    inc,
                                                ],
                                            },
                                            rm,
                                        ],
                                    },
                                ],
                            },
                        ],
                    });
                }
            }

            var checkoutBtn = new UIButton
            {
                Disabled = count == 0,
                Class = "inline-flex h-10 w-full items-center justify-center rounded-pill bg-accent text-[13px] font-medium text-accent-foreground hover:opacity-95 cursor-pointer disabled:opacity-45 disabled:cursor-default",
                OnClick = _ => owner.CheckoutBag(),
                Children = [new UIText(count > 0 ? "Checkout · " + FormatMoney(subtotal) : "Checkout")],
            };
            checkoutBtn.Attributes["type"] = "button";
            checkoutBtn.Attributes["data-slot"] = "arc-pd-bag-checkout";

            var drawer = new Div
            {
                Class = "absolute top-0 right-0 bottom-0 z-30 flex w-[340px] max-w-full flex-col border-l border-border bg-surface shadow-floating overflow-hidden",
                OnPointerDown = e => e.StopPropagation(),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between border-b border-border-subtle px-4 py-3 shrink-0",
                        Children =
                        [
                            new Span { Class = "text-[14px] font-semibold text-foreground", Children = [new UIText("Shopping bag (" + count.ToString(CultureInfo.InvariantCulture) + ")")] },
                            closeBtn,
                        ],
                    },
                    new Div { Class = "flex flex-1 flex-col overflow-y-auto px-4 min-h-0", Children = itemRows },
                    new Div
                    {
                        Class = "flex flex-col gap-2.5 border-t border-border-subtle bg-surface-raised px-4 py-3.5 shrink-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between text-xs text-muted",
                                Children =
                                [
                                    new UIText("Delivery"),
                                    new Span { Class = "text-success font-medium", Children = [new UIText("Free · Nov 17–19")] },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center justify-between text-sm font-semibold text-foreground tabular-nums",
                                Children =
                                [
                                    new UIText("Subtotal"),
                                    new UIText(FormatMoney(subtotal)),
                                ],
                            },
                            checkoutBtn,
                        ],
                    },
                ],
            };
            drawer.Attributes["role"] = "dialog";
            drawer.Attributes["data-slot"] = "arc-pd-bag-drawer";

            return new Div
            {
                Class = "absolute inset-0 z-30 bg-scrim",
                OnPointerDown = _ => owner.SetBagOpen(false),
                Children = [drawer],
            };
        }
    }

    // =================================================================================================
    // ISOLATED LEAF 6: Studio Photo Zoom Lightbox Modal (AFTER Main Content in DOM Order)
    // =================================================================================================
    private sealed partial class LightboxLeaf : Component
    {
        public ProductDetail Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            if (!owner._lightboxOpen) return new Fragment();

            string caption = s_sceneTitles.TryGetValue(owner._lightboxPhotoId, out var title) ? title : owner._lightboxPhotoId;
            string alt = s_photoAlts.TryGetValue(owner._lightboxPhotoId, out var a) ? a : "";
            var finish = GetFinishSpec(owner._lightboxFinishId);
            var size = GetSizeSpec(owner._lightboxSizeId);

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => owner.SetLightboxOpen(false),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close lightbox";
            closeBtn.Attributes["data-slot"] = "arc-pd-lightbox-close";

            var modal = new Div
            {
                Class = "flex w-[520px] max-w-[calc(100%-16px)] flex-col overflow-hidden rounded-[16px] border border-border bg-surface shadow-floating",
                OnPointerDown = e => e.StopPropagation(),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between border-b border-border-subtle px-4 py-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-[13.5px] font-semibold text-foreground truncate", Children = [new UIText(caption)] },
                                    new Span { Class = "text-xs text-muted truncate", Children = [new UIText(finish.Name + " · " + size.Name + " (" + size.Note + ")")] },
                                ],
                            },
                            closeBtn,
                        ],
                    },
                    new Div
                    {
                        Class = "h-[360px] w-full bg-surface-muted flex items-center justify-center overflow-hidden",
                        Children = [new Svg { Document = GetSceneThumbSvg(owner._lightboxPhotoId, owner._lightboxFinishId), Class = "w-full h-full" }],
                    },
                    new Div
                    {
                        Class = "border-t border-border-subtle px-4 py-2.5 text-xs text-secondary",
                        Children = [new UIText(alt)],
                    },
                ],
            };
            modal.Attributes["role"] = "dialog";
            modal.Attributes["data-slot"] = "arc-pd-lightbox";

            return new Div
            {
                Class = "absolute inset-0 z-30 flex items-center justify-center bg-scrim p-4",
                OnPointerDown = _ => owner.SetLightboxOpen(false),
                Children = [modal],
            };
        }
    }

    // =================================================================================================
    // ISOLATED LEAF 7: Centered Floating Toast Pill (No -translate-x-1/2!)
    // =================================================================================================
    private sealed partial class ToastLeaf : Component
    {
        public ProductDetail Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var msg = Owner._toastMessage;
            if (string.IsNullOrEmpty(msg)) return new Fragment();

            bool isErr = string.Equals(Owner._toastTone, "error", StringComparison.Ordinal);

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-[7px] text-background/75 hover:bg-background/15 hover:text-background cursor-pointer",
                OnClick = _ => Owner.DismissToast(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Dismiss";
            closeBtn.Attributes["data-slot"] = "arc-pd-toast-close";

            var pill = new Div
            {
                Class = "pointer-events-auto flex max-w-[calc(100%-32px)] items-center gap-2 rounded-[10px] bg-foreground pl-3.5 pr-1.5 py-1.5 text-background shadow-floating",
                Children =
                [
                    BlockParts.Glyph(isErr ? ArcIcons.CircleAlert : ArcIcons.Check, BlockParts.Cn("size-3.5 shrink-0", isErr ? "text-danger" : "text-success")),
                    new Span { Class = "truncate text-xs font-medium", Children = [new UIText(msg)] },
                    closeBtn,
                ],
            };
            pill.Attributes["role"] = "status";
            pill.Attributes["data-slot"] = "arc-pd-toast";

            return new Div
            {
                Class = "pointer-events-none absolute inset-x-0 bottom-3 z-40 flex justify-start px-4",
                Children = [pill],
            };
        }
    }
}
