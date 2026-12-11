using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class WalletStackDemoRegistration
{
#pragma warning disable CA2255 // Intentional module initializer for isolated Gallery demo registration
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-surfaces",
            "WalletStack",
            new SpecialDemoItem(
                "WalletStack",
                "Interactive payment, transit, and membership card deck with brushed metal, guilloche black, frosted glass, and OKLCH finishes; hover-fan, 1:1 vertical drag cycling, tilt light, and activity inspection.",
                static () => new WalletStackShowcase()));
    }
}

/// <summary>
/// Official 5-tab WalletStack showcase matching ArcGallery:
/// Preview, Events, Localized (de-DE / EUR), Narrow (240px), and Reduced motion.
/// </summary>
public sealed partial class WalletStackShowcase : Component
{
    private static readonly (string Key, string Label)[] s_tabs =
    [
        ("preview", "Preview"),
        ("events", "Events"),
        ("localized", "Localized"),
        ("narrow", "Narrow"),
        ("reduced-motion", "Reduced motion"),
    ];

    private static readonly IReadOnlyList<WalletStackCard> s_walletCards = WalletStackSamples.Cards();
    private static readonly IReadOnlyList<WalletStackCard> s_travelCards = WalletStackSamples.TravelCards();
    private static readonly CultureInfo s_deCulture = global::AwA.Arc.ArcCulture.Get("de-DE");
    private static readonly WalletStackLabels s_deLabels = new()
    {
        CountAfter = static total => $" von {total}",
        AllCards = "Alle Karten",
        ValidThru = "Gültig bis",
        KeyboardHint = "Pfeiltasten wechseln die Karte, Eingabe öffnet sie, Escape legt sie zurück.",
        CardName = static (card, position, total, balance) =>
            $"{card.Issuer} {card.Product}, endet auf {card.LastFour}, {position} von {total}, {card.BalanceLabel} {balance}",
        FrontAnnouncement = static (card, position, total) => $"{card.Issuer} {card.Product} vorne, {position} von {total}",
        OpenAnnouncement = static card => $"{card.Issuer} {card.Product} geöffnet",
        ActivityName = static card => $"Umsätze {card.Issuer}",
        TransactionsName = static card => $"Letzte Umsätze mit {card.Issuer}",
    };

    private readonly State<string> _tab = new("preview");
    private readonly State<int> _eventsPosition = new(0);
    private readonly State<string?> _eventsSelectedId = new((string?)null);
    private readonly State<string> _eventsLog = new("Events appear here.");
    private readonly List<string> _logEntries = new();

    /// <summary>Optional initial tab key for direct preview or visual verification tests.</summary>
    public string? InitialTab { get; set; }

    private bool _tabInitialized;

    protected override Node Build()
    {
        if (!_tabInitialized)
        {
            _tabInitialized = true;
            if (!string.IsNullOrEmpty(InitialTab))
            {
                _tab.Value = InitialTab;
            }
        }

        string activeTab = _tab.Value;
        var tabButtons = new NodeList(s_tabs.Length);
        for (int i = 0; i < s_tabs.Length; i++)
        {
            var (key, label) = s_tabs[i];
            bool active = string.Equals(activeTab, key, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = active
                    ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background cursor-pointer outline-none"
                    : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => _tab.Value = key,
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "wallet-demo-tab-" + key;
            tabButtons.Add(btn);
        }

        Node stage = activeTab switch
        {
            "events" => BuildEventsDemo(),
            "localized" => BuildLocalizedDemo(),
            "narrow" => BuildNarrowDemo(),
            "reduced-motion" => BuildReducedMotionDemo(),
            _ => BuildPreviewDemo(),
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                stage,
            ],
        };
    }

    private static Node BuildPreviewDemo()
    {
        return BuildStage(
            new WalletStack
            {
                Key = "preview-wallet",
                Label = WalletStackSamples.Label,
                Cards = s_walletCards,
            },
            "Hover to fan the cards, drag up or down (or use the arrow keys) to cycle, and click any card to inspect its balance and recent activity.",
            minHeightPx: 540);
    }

    private Node BuildEventsDemo()
    {
        int pos = _eventsPosition.Value;
        string? selectedId = _eventsSelectedId.Value;

        var wallet = new WalletStack
        {
            Key = "events-wallet",
            Label = "Shared household cards",
            Cards = s_walletCards,
            Position = pos,
            SelectedCardId = selectedId,
            OnPositionChanged = (oldPos, newPos, card) =>
            {
                _eventsPosition.Value = newPos;
                WriteLog($"Front: {card?.Issuer} ({oldPos + 1} → {newPos + 1})");
            },
            OnCardSelectionChanged = (oldCard, newCard) =>
            {
                _eventsSelectedId.Value = newCard?.Id;
                WriteLog(newCard is not null ? $"Opened {newCard.Issuer}" : $"Closed {oldCard?.Issuer}");
            },
        };

        var controls = new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-2",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _eventsPosition.Value = Math.Max(0, _eventsPosition.Peek() - 1),
                    Children = [new UIText("Previous")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _eventsPosition.Value = Math.Min(s_walletCards.Count - 1, _eventsPosition.Peek() + 1),
                    Children = [new UIText("Next")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        int frontIdx = Math.Clamp(_eventsPosition.Peek(), 0, s_walletCards.Count - 1);
                        _eventsSelectedId.Value = s_walletCards[frontIdx].Id;
                    },
                    Children = [new UIText("Open front card")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _eventsSelectedId.Value = null,
                    Children = [new UIText("Close")],
                },
            ],
        };

        var log = new UIText(_eventsLog.Value)
        {
            Class = "text-center text-xs text-muted",
            Style = "max-width: 420px; min-height: 18px;",
        };

        return BuildStage(
            new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children = [wallet, controls, log],
            },
            "Drive the stack programmatically with Previous, Next, Open front card, and Close; events stream live below.",
            minHeightPx: 580);
    }

    private static Node BuildLocalizedDemo()
    {
        return BuildStage(
            new WalletStack
            {
                Key = "localized-wallet",
                Label = "Reisekarten",
                Cards = s_travelCards,
                Currency = "EUR",
                Culture = s_deCulture,
                Labels = s_deLabels,
            },
            "Currency and Culture format every balance and transaction in German euros (1.284,50 €), with localized card labels and header copy.",
            minHeightPx: 540);
    }

    private static Node BuildNarrowDemo()
    {
        return BuildStage(
            new Div
            {
                Class = "flex items-center justify-center",
                Style = "width: 240px;",
                Children =
                [
                    new WalletStack
                    {
                        Key = "narrow-wallet",
                        Width = 240,
                        Position = 2,
                        Label = WalletStackSamples.Label,
                        Cards = s_walletCards,
                    },
                ],
            },
            "In a 240px column every cqw card detail scales proportionally while the stage remains 220px taller than a card.",
            minHeightPx: 480);
    }

    private static Node BuildReducedMotionDemo()
    {
        return BuildStage(
            new WalletStack
            {
                Key = "reduced-motion-wallet",
                MotionLevel = ArcMotionLevel.Reduced,
                Label = WalletStackSamples.Label,
                Cards = s_walletCards,
            },
            "Under reduced motion cards switch places immediately without tilt or moving light, while activity rows still fade in cleanly.",
            minHeightPx: 540);
    }

    private void WriteLog(string entry)
    {
        _logEntries.Add(entry);
        if (_logEntries.Count > 3)
        {
            _logEntries.RemoveAt(0);
        }
        _eventsLog.Value = string.Join("  ·  ", _logEntries);
    }

    private static Node BuildStage(Node content, string caption, int minHeightPx)
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center gap-3 rounded-surface border border-border-subtle bg-background p-6",
            Style = FormattableString.Invariant($"min-height: {minHeightPx}px;"),
            Children =
            [
                content,
                new UIText(caption)
                {
                    Class = "text-center text-xs text-muted",
                    Style = "max-width: 460px;",
                },
            ],
        };
    }
}
