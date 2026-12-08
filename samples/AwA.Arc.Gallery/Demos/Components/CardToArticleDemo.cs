using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class CardToArticleDemoRegistration
{
#pragma warning disable CA2255 // Intentional module initializer for isolated Gallery demo registration
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-surfaces",
            "CardToArticle",
            new SpecialDemoItem(
                "CardToArticle",
                "Editorial story grid with proportional vector hero cards that morph via shared-element FLIP spring physics into a full reading sheet with frosted backdrop, staggered prose reveal, reading-progress bar, and pull-to-dismiss.",
                static () => new CardToArticleShowcase()));
    }
}

/// <summary>
/// Official 5-tab CardToArticle showcase matching ArcGallery:
/// Preview, Own stories (3:2 museum guide), Event log (controlled & programmatic), Narrow (360px single column), and Reduced motion.
/// </summary>
public sealed partial class CardToArticleShowcase : Component
{
    private static readonly (string Key, string Label)[] s_tabs =
    [
        ("preview", "Preview"),
        ("own-stories", "Own stories"),
        ("event-log", "Event log"),
        ("narrow", "Narrow"),
        ("reduced-motion", "Reduced motion"),
    ];

    private static readonly IReadOnlyList<CardToArticleItem> s_previewStories = CardToArticleSamples.Stories();
    private static readonly IReadOnlyList<CardToArticleItem> s_moreStories = CardToArticleSamples.MoreStories();
    private static readonly IReadOnlyList<CardToArticleItem> s_allStories = CardToArticleSamples.AllStories();

    private static readonly CardToArticleLabels s_museumLabels = new()
    {
        Close = "Back to the floor plan",
        CardName = static item => $"Exhibit: {item.Title}",
    };

    private static readonly IReadOnlyList<CardToArticleItem> s_museumNotes =
    [
        new(
            "room-2",
            "Room 2",
            "Paper lanterns of the river towns",
            "Ground floor",
            "Curator's note",
            "",
            """
            Each lantern in this room was folded from a single sheet and lit for one night only, at the end of the harvest.

            > Look for the small cut in every rim: it marks the family that made it.

            The oldest lantern, by the window, has been repaired with rice paste more than forty times.
            """,
            5)
        {
            ImageAlt = "Night sky with meteor streaks above a city skyline",
        },
        new(
            "room-5",
            "Room 5",
            "A loom you are allowed to touch",
            "First floor",
            "Curator's note",
            "",
            """
            This loom is a working copy. Sit down, press the left pedal and pass the shuttle through; a guide shows the next row.

            Visitors have woven more than nine metres of cloth since the room opened in spring.
            """,
            4)
        {
            ImageAlt = "Stacked planks of pale and dark wood under a warm lamp",
        },
    ];

    private readonly State<string?> _tab = new((string?)null);
    private readonly State<string?> _eventLogOpenId = new((string?)null);
    private readonly State<string> _eventLogText = new("Open a story to see its events here.");
    private readonly List<string> _logLines = new();

    /// <summary>Optional initial tab key for direct preview or visual verification tests.</summary>
    public string? InitialTab { get; set; }

    protected override Node Build()
    {
        string activeTab = _tab.Value ?? (string.IsNullOrEmpty(InitialTab) ? "preview" : InitialTab);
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
            btn.Attributes["data-slot"] = "card-to-article-demo-tab-" + key;
            tabButtons.Add(btn);
        }

        Node stage = activeTab switch
        {
            "own-stories" => BuildOwnStoriesDemo(),
            "event-log" => BuildEventLogDemo(),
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
            new CardToArticle
            {
                Key = "preview-stories",
                Items = s_previewStories,
            },
            "Press a card (or Tab to it and press Enter) to expand it; close with the button, Escape, or by pulling the hero picture down.");
    }

    private static Node BuildOwnStoriesDemo()
    {
        return BuildStage(
            new CardToArticle
            {
                Key = "museum-notes",
                Items = s_museumNotes,
                AspectRatio = 1.5,
                Labels = s_museumLabels,
            },
            "Custom 3:2 items with museum-guide labels. Prose is plain text: a blank line starts a paragraph and \"> \" formats a pull quote.");
    }

    private Node BuildEventLogDemo()
    {
        string? openId = _eventLogOpenId.Value;
        string logText = _eventLogText.Value;

        var content = new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => SetEventLogOpen("city-meteors", CardToArticleChangeReason.Programmatic),
                            Children = [new UIText("Open the meteor story")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => SetEventLogOpen(null, CardToArticleChangeReason.Programmatic),
                            Children = [new UIText("Close")],
                        },
                    ],
                },
                new CardToArticle
                {
                    Key = "event-log-stories",
                    Items = s_allStories,
                    OpenItemId = openId,
                    OpenItemChanged = OnEventLogChanged,
                },
                new UIText(logText)
                {
                    Class = "max-w-lg whitespace-pre-line text-center text-xs text-secondary",
                },
            ],
        };

        return BuildStage(
            content,
            "Six stories bound to OpenItemId. Open or close programmatically or via card interactions to inspect every change reason.");
    }

    private static Node BuildNarrowDemo()
    {
        return BuildStage(
            new CardToArticle
            {
                Key = "narrow-stories",
                Width = 360.0,
                Items = s_moreStories,
            },
            "At 360px wide the grid falls back to a single column with a 12px gap, while the expanded article still sizes itself to the viewport.");
    }

    private static Node BuildReducedMotionDemo()
    {
        return BuildStage(
            new CardToArticle
            {
                Key = "reduced-motion-stories",
                Items = s_previewStories,
                MotionLevel = ArcMotionLevel.Reduced,
            },
            "Reduced motion: no hover lift, the article sits in place at once and fades in cleanly; closing removes it immediately.");
    }

    private void SetEventLogOpen(string? nextId, CardToArticleChangeReason reason)
    {
        string? oldId = _eventLogOpenId.Peek();
        if (string.Equals(oldId, nextId, StringComparison.Ordinal))
        {
            return;
        }
        _eventLogOpenId.Value = nextId;
        AppendLog(oldId, nextId, reason);
    }

    private void OnEventLogChanged(CardToArticleOpenChangedEventArgs e)
    {
        _eventLogOpenId.Value = e.NewId;
        AppendLog(e.OldId, e.NewId, e.Reason);
    }

    private void AppendLog(string? oldId, string? newId, CardToArticleChangeReason reason)
    {
        string line = newId is { } id
            ? $"Opened {id} ({reason})"
            : $"Closed {oldId} ({reason})";
        _logLines.Insert(0, line);
        if (_logLines.Count > 4)
        {
            _logLines.RemoveAt(_logLines.Count - 1);
        }
        _eventLogText.Value = string.Join(Environment.NewLine, _logLines);
    }

    private static Node BuildStage(Node content, string caption)
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3 rounded-surface border border-border-subtle bg-surface p-5",
            Children =
            [
                content,
                new UIText(caption)
                {
                    Class = "max-w-xl text-center text-xs text-muted",
                },
            ],
        };
    }
}
