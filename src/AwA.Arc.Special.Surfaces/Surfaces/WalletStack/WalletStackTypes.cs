using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>Physical card finish rendered by <see cref="WalletStack"/>.</summary>
public enum WalletStackMaterial
{
    /// <summary>Brushed metal: turned radial grain, fine horizontal brushing, and a soft glint. The default.</summary>
    Metal,

    /// <summary>A dark card with fine grain and an engraved guilloche rosette.</summary>
    Black,

    /// <summary>Frosted glass: cards and background behind show through, blurred and saturated.</summary>
    Glass,

    /// <summary>A deep solid color picked by <see cref="WalletStackCard.Tint"/>.</summary>
    Color,
}

/// <summary>One recent transaction listed beneath an expanded <see cref="WalletStackCard"/>.</summary>
public sealed record WalletStackTransaction(
    string Id,
    string Merchant,
    string Detail,
    decimal Amount,
    SvgDocument? Icon = null,
    Bitmap? Avatar = null,
    string? AvatarInitials = null);

/// <summary>A single payment, transit, or membership card inside <see cref="WalletStack"/>.</summary>
public sealed record WalletStackCard(
    string Id,
    string Issuer,
    string Product,
    string LastFour,
    string Holder,
    string? Expires,
    WalletStackMaterial Material,
    decimal Balance,
    string BalanceLabel,
    IReadOnlyList<WalletStackTransaction> Transactions,
    Color? Tint = null,
    bool ShowNetwork = true,
    SvgDocument? NetworkMark = null,
    Bitmap? Artwork = null);

/// <summary>
/// Every text a <see cref="WalletStack"/> shows or speaks, with English defaults.
/// Replace properties to localize headers, card face labels, and announcements.
/// </summary>
public sealed class WalletStackLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static WalletStackLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static WalletStackLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static WalletStackLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new WalletStackLabels();
        string countBefore = ArcLocalization.Text(localization, "arc.WalletStack.CountBefore", "");
        return new WalletStackLabels
        {
            CountBefore = _ => countBefore,
            CountAfter = total => ArcLocalization.Text(localization, "arc.WalletStack.CountAfter", " of {0}", total),
            AllCards = ArcLocalization.Text(localization, "arc.WalletStack.AllCards", d.AllCards),
            ValidThru = ArcLocalization.Text(localization, "arc.WalletStack.ValidThru", d.ValidThru),
            NetworkName = ArcLocalization.Text(localization, "arc.WalletStack.NetworkName", d.NetworkName),
            KeyboardHint = ArcLocalization.Text(localization, "arc.WalletStack.KeyboardHint", d.KeyboardHint),
            CardName = (card, position, total, balance) => ArcLocalization.Text(
                localization,
                "arc.WalletStack.CardName",
                "{0} {1} ending in {2}, {3} of {4}, {5} {6}",
                card.Issuer, card.Product, card.LastFour, position, total, card.BalanceLabel.ToLowerInvariant(), balance),
            FrontAnnouncement = (card, position, total) => ArcLocalization.Text(
                localization,
                "arc.WalletStack.FrontAnnouncement",
                "{0} {1} in front, {2} of {3}",
                card.Issuer, card.Product, position, total),
            OpenAnnouncement = card => ArcLocalization.Text(
                localization,
                "arc.WalletStack.OpenAnnouncement",
                "{0} {1} open",
                card.Issuer, card.Product),
            ActivityName = card => ArcLocalization.Text(
                localization,
                "arc.WalletStack.ActivityName",
                "{0} activity",
                card.Issuer),
            TransactionsName = card => ArcLocalization.Text(
                localization,
                "arc.WalletStack.TransactionsName",
                "Recent activity on {0}",
                card.Issuer),
        };
    }

    /// <summary>Text before the front card's number in the header count ("" in English).</summary>
    public Func<int, string> CountBefore { get; set; } = static _ => string.Empty;

    /// <summary>Text after the front card's number in the header count, given total cards (" of 4").</summary>
    public Func<int, string> CountAfter { get; set; } = static total => $" of {total}";

    /// <summary>The header pill button that returns the open card to the stack.</summary>
    public string AllCards { get; set; } = "All cards";

    /// <summary>Small label printed above the expiry date on each card face.</summary>
    public string ValidThru { get; set; } = "Valid thru";

    /// <summary>Wordmark next to the built-in fictional network mark.</summary>
    public string NetworkName { get; set; } = "orbit";

    /// <summary>Keyboard hint describing the stack to screen readers.</summary>
    public string KeyboardHint { get; set; } =
        "Arrow keys bring another card to the front. Enter opens the front card and Escape puts it back.";

    /// <summary>Accessible name for one card given the card, its 1-based position, total count, and formatted balance.</summary>
    public Func<WalletStackCard, int, int, string, string> CardName { get; set; } = static (card, position, total, balance) =>
        $"{card.Issuer} {card.Product} ending in {card.LastFour}, {position} of {total}, " +
        $"{card.BalanceLabel.ToLowerInvariant()} {balance}";

    /// <summary>Announcement when another card comes to the front.</summary>
    public Func<WalletStackCard, int, int, string> FrontAnnouncement { get; set; } = static (card, position, total) =>
        $"{card.Issuer} {card.Product} in front, {position} of {total}";

    /// <summary>Announcement when a card opens.</summary>
    public Func<WalletStackCard, string> OpenAnnouncement { get; set; } = static card =>
        $"{card.Issuer} {card.Product} open";

    /// <summary>Accessible name of the open card's activity region.</summary>
    public Func<WalletStackCard, string> ActivityName { get; set; } = static card =>
        $"{card.Issuer} activity";

    /// <summary>Accessible name of the open card's transaction list.</summary>
    public Func<WalletStackCard, string> TransactionsName { get; set; } = static card =>
        $"Recent activity on {card.Issuer}";
}

/// <summary>
/// Lucide 24×24 stroke icons (1.75 stroke width, currentColor) for wallet activity rows.
/// </summary>
public static class WalletStackIcons
{
    private static readonly ConcurrentDictionary<string, SvgDocument> s_cache = new(StringComparer.Ordinal);

    private static SvgDocument Get(string name, string pathData)
        => s_cache.GetOrAdd(name, _ => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>"));

    /// <summary>Lucide <c>arrow-down-left</c>: money in (salary, top-ups, refunds).</summary>
    public static SvgDocument ArrowDownLeft => Get("arrow-down-left", "M17 7 7 17 M17 17H7V7");

    /// <summary>Lucide <c>shopping-cart</c>: groceries and shops.</summary>
    public static SvgDocument ShoppingCart => Get("shopping-cart",
        "m2.05 2.05 1.099-.028a1 1 0 0 1 1.008.815l2.69 14.347A1 1 0 0 0 7.83 18H18 " +
        "M4.563 5h16.435a1 1 0 0 1 .981 1.204l-1.026 6.226A2 2 0 0 1 18.962 14H6.25 " +
        "M16 20a2 2 0 1 0 4 0a2 2 0 1 0-4 0 M6 20a2 2 0 1 0 4 0a2 2 0 1 0-4 0");

    /// <summary>Lucide <c>utensils</c>: restaurants and dining.</summary>
    public static SvgDocument Utensils => Get("utensils",
        "M3 2v7c0 1.1.9 2 2 2h4a2 2 0 0 0 2-2V2 M7 2v20 M21 15V2a5 5 0 0 0-5 5v6c0 1.1.9 2 2 2h3Zm0 0v7");

    /// <summary>Lucide <c>train-front</c>: rail and tram travel.</summary>
    public static SvgDocument TrainFront => Get("train-front",
        "M8 3.1V7a4 4 0 0 0 8 0V3.1 M9 15l-1-1 M15 15l1-1 M9 19c-2.8 0-5-2.2-5-5v-4a8 8 0 0 1 16 0v4c0 2.8-2.2 5-5 5Z " +
        "M8 19l-2 3 M16 19l2 3");

    /// <summary>Lucide <c>ship</c>: ferries.</summary>
    public static SvgDocument Ship => Get("ship",
        "M12 2v2 M12 9.189V13 M19 12V6a2 2 0 00-2-2H7a2 2 0 00-2 2v6 " +
        "M19.38 19A11.6 11.6 0 0021 13l-8.188-3.639a2 2 0 00-1.624 0L3 13.001a11.6 11.6 0 002.81 7.76 " +
        "M2 20c.6.5 1.2 1 2.5 1 2.5 0 2.5-2 5-2 1.3 0 1.9.5 2.5 1s1.2 1 2.5 1c2.5 0 2.5-2 5-2 1.3 0 1.9.5 2.5 1");

    /// <summary>Lucide <c>bike</c>: bike and scooter hire.</summary>
    public static SvgDocument Bike => Get("bike",
        "M15 17.5a3.5 3.5 0 1 0 7 0a3.5 3.5 0 1 0-7 0 M2 17.5a3.5 3.5 0 1 0 7 0a3.5 3.5 0 1 0-7 0 " +
        "M14 5a1 1 0 1 0 2 0a1 1 0 1 0-2 0 M12 17.5V14l-3-3 4-3 2 3h2");

    /// <summary>Lucide <c>coffee</c>: cafes.</summary>
    public static SvgDocument Coffee => Get("coffee",
        "M10 2v2 M14 2v2 M16 8a1 1 0 0 1 1 1v8a4 4 0 0 1-4 4H7a4 4 0 0 1-4-4V9a1 1 0 0 1 1-1h14a4 4 0 1 1 0 8h-1 M6 2v2");

    /// <summary>Lucide <c>zap</c>: utilities and power.</summary>
    public static SvgDocument Zap => Get("zap",
        "M15.914 4a1.5 1.5 0 00-2.474-1.561l-9 9A1.5 1.5 0 005.5 14h4.002a.5.5 0 01.471.666L8.086 20a1.5 1.5 0 002.475 1.56l9-9A1.5 1.5 0 0018.5 10h-3.997a.5.5 0 01-.472-.667z");

    /// <summary>Lucide <c>book-open</c>: books and learning.</summary>
    public static SvgDocument BookOpen => Get("book-open",
        "M12 5v16 M20.001 19A2 2 0 0022 17V5a2 2 0 00-1.999-2L16 3.002A5 5 0 0012 5a5 5 0 00-4-2H4a2 2 0 00-2 2v12a2 2 0 001.999 2H8a5 5 0 014 2 5 5 0 014-2z");

    /// <summary>Lucide <c>gift</c>: gifts, bonuses and rewards.</summary>
    public static SvgDocument Gift => Get("gift",
        "M12 7v14 M20 11v8a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2v-8 M7.5 7a1 1 0 0 1 0-5A4.8 8 0 0 1 12 7a4.8 8 0 0 1 4.5-5 1 1 0 0 1 0 5 " +
        "M4 7h16a1 1 0 0 1 1 1v2a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V8a1 1 0 0 1 1-1z");

    /// <summary>Lucide <c>fuel</c>: fuel and charging.</summary>
    public static SvgDocument Fuel => Get("fuel",
        "M14 13h2a2 2 0 0 1 2 2v2a2 2 0 0 0 4 0v-6.998a2 2 0 0 0-.59-1.42L18 5 M14 21V5a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v16 M2 21h13 M3 9h11");

    /// <summary>Lucide <c>dumbbell</c>: gyms and classes.</summary>
    public static SvgDocument Dumbbell => Get("dumbbell",
        "M17.596 12.768a2 2 0 1 0 2.829-2.829l-1.768-1.767a2 2 0 0 0 2.828-2.829l-2.828-2.828a2 2 0 0 0-2.829 2.828l-1.767-1.768a2 2 0 1 0-2.829 2.829z " +
        "M2.5 21.5l1.4-1.4 M20.1 3.9l1.4-1.4 " +
        "M5.343 21.485a2 2 0 1 0 2.829-2.828l1.767 1.768a2 2 0 1 0 2.829-2.829l-6.364-6.364a2 2 0 1 0-2.829 2.829l1.768 1.767a2 2 0 0 0-2.828 2.829z " +
        "M9.6 14.4l4.8-4.8");

    /// <summary>Lucide <c>ticket</c>: events and passes.</summary>
    public static SvgDocument Ticket => Get("ticket",
        "M2 9a3 3 0 0 1 0 6v2a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-2a3 3 0 0 1 0-6V7a2 2 0 0 0-2-2H4a2 2 0 0 0-2 2Z M13 5v2 M13 17v2 M13 11v2");
}

/// <summary>
/// Invented sample wallets for the gallery and tests. Every issuer, product, person, and merchant is fictional.
/// </summary>
public static class WalletStackSamples
{
    /// <summary>The preview's heading.</summary>
    public const string Label = "Mira’s wallet";

    /// <summary>The preview's card holder.</summary>
    public const string Holder = "Mira Castell";

    /// <summary>The tint of the sample color card: a deep brick red, oklch(0.42 0.11 28).</summary>
    public static Color BrickTint => Oklch.ToColor(0.42, 0.11, 28);

    /// <summary>
    /// Four cards, one of each material: a metal current account, a black charge card, a glass ride card,
    /// and a gym membership in brick red.
    /// </summary>
    public static IReadOnlyList<WalletStackCard> Cards() =>
    [
        new(
            "larkspur",
            "Larkspur",
            "Current account",
            "5306",
            Holder,
            "08/29",
            WalletStackMaterial.Metal,
            2914.35m,
            "Available",
            [
                new("l1", "Pinecrest Power", "Electricity · This morning", -96.40m, Icon: WalletStackIcons.Zap),
                new("l2", "Odile Brandt", "Rent share · Monday", 640.00m, AvatarInitials: "OB"),
                new("l3", "Second Story Books", "Two paperbacks · Oct 20", -27.15m, Icon: WalletStackIcons.BookOpen),
            ]),
        new(
            "obsidian",
            "Obsidian",
            "Charge card",
            "1148",
            Holder,
            "02/28",
            WalletStackMaterial.Black,
            1472.18m,
            "Statement balance",
            [
                new("o1", "Ruth Okafor", "Paid you back · Oct 23", 75.00m, AvatarInitials: "RO"),
                new("o2", "Marlow & Finch", "Birthday present · Oct 21", -84.00m, Icon: WalletStackIcons.Gift),
                new("o3", "Kestrel Fuel", "Pump 6 · Oct 19", -58.30m, Icon: WalletStackIcons.Fuel),
            ]),
        new(
            "bayline",
            "Bayline",
            "Ride card",
            "6620",
            Holder,
            "10/27",
            WalletStackMaterial.Glass,
            37.80m,
            "Stored value",
            [
                new("b1", "Tram 12", "Quayside to Elm Park", -2.75m, Icon: WalletStackIcons.TrainFront),
                new("b2", "Weekly fare cap", "Rides 9–11 refunded", 4.50m, Icon: WalletStackIcons.ArrowDownLeft),
                new("b3", "Harbor Night Market", "Entry · Oct 14", -6.00m, Icon: WalletStackIcons.Ticket),
            ]),
        new(
            "pebble",
            "Pebble Gym",
            "Member",
            "2093",
            Holder,
            "05/28",
            WalletStackMaterial.Color,
            21.60m,
            "Class credit",
            [
                new("p1", "Rowing class", "Studio B · 6:30 AM", -12.00m, Icon: WalletStackIcons.Dumbbell),
                new("p2", "Friend referral", "Credit added", 15.00m, Icon: WalletStackIcons.Gift),
                new("p3", "Front desk", "Towel hire · Oct 9", -2.40m, Icon: WalletStackIcons.ShoppingCart),
            ],
            Tint: BrickTint),
    ];

    /// <summary>Three travel cards in euros for a de-DE example: a color card, a glass pass, and a metal card.</summary>
    public static IReadOnlyList<WalletStackCard> TravelCards() =>
    [
        new(
            "wanderlust",
            "Halde Bank",
            "Reisekarte",
            "7712",
            "Jonas Brenner",
            "11/28",
            WalletStackMaterial.Color,
            1284.50m,
            "Verfügbar",
            [
                new("w1", "Buchhandlung Ecke", "Zwei Romane · Heute", -18.90m, Icon: WalletStackIcons.BookOpen),
                new("w2", "Nordbahn", "Reise · Gestern", -89.00m, Icon: WalletStackIcons.TrainFront),
                new("w3", "Lena Vogt", "Abendessen · 20. Okt.", 31.25m, AvatarInitials: "LV"),
            ],
            Tint: Oklch.ToColor(0.38, 0.09, 250)),
        new(
            "tram",
            "Stadtlinie",
            "Monatskarte",
            "0458",
            "Jonas Brenner",
            "12/26",
            WalletStackMaterial.Glass,
            12.40m,
            "Guthaben",
            [
                new("t1", "Linie 7", "Fahrt · Heute", -2.60m, Icon: WalletStackIcons.TrainFront),
                new("t2", "Leihrad", "22 Min. · Gestern", -1.90m, Icon: WalletStackIcons.Bike),
                new("t3", "Fahrradstellplatz", "Oktober · 14. Okt.", -9.00m, Icon: WalletStackIcons.Ticket),
            ]),
        new(
            "halde",
            "Halde Bank",
            "Girokonto",
            "3391",
            "Jonas Brenner",
            "04/30",
            WalletStackMaterial.Metal,
            3410.07m,
            "Kontostand",
            [
                new("h1", "Marktplatz 3", "Lebensmittel · Heute", -27.45m, Icon: WalletStackIcons.ShoppingCart),
                new("h2", "Atelier Kranich", "Gehalt · 15. Okt.", 2640.00m, Icon: WalletStackIcons.ArrowDownLeft),
                new("h3", "Trattoria Sole", "Essen · 12. Okt.", -46.30m, Icon: WalletStackIcons.Utensils),
            ]),
    ];
}
