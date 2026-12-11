using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Pro;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class EmojiPickerFidelityTests
{
    static EmojiPickerFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Panel_Geometry_Matches_Official_Arc_Tokens_And_Virtualizes_1800Plus_Emoji()
    {
        using var host = new ArcTestHost(width: 480f, height: 560f);
        var picker = new EmojiPicker();
        host.Mount(new Div
        {
            Class = "p-6 flex justify-center",
            Children = [picker],
        });

        var panel = host.FindBySlot("arc-emoji-picker");
        var gridHost = host.FindBySlot("arc-emoji-grid-host");
        var preview = host.FindBySlot("arc-emoji-preview");
        var tabs = host.FindAllBySlot("arc-emoji-tab");
        var cells = host.FindAllBySlot("arc-emoji-cell");
        var rows = host.FindAllBySlot("arc-emoji-row");

        Assert.NotNull(panel);
        Assert.NotNull(gridHost);
        Assert.NotNull(preview);

        // Exact official geometry: 352px panel, 288px grid viewport, 40px preview footer, 36px cells, 9 columns
        Assert.InRange(panel!.BoundingRect.Width, 350f, 354f);
        Assert.InRange(gridHost!.BoundingRect.Height, 286f, 290f);
        Assert.InRange(preview!.BoundingRect.Height, 38f, 42f);
        Assert.Equal(9, tabs.Count); // 9 official Unicode CLDR groups when Recent is empty

        // Full official dataset loaded (1,869 at default MaxEmojiVersion=15.0)
        Assert.True(picker.TotalEmojiCount > 1800, $"Expected > 1800 emojis at v15.0, got {picker.TotalEmojiCount}");
        Assert.True(picker.TotalRowCount > 200, $"Expected > 200 virtual rows, got {picker.TotalRowCount}");

        // Extreme virtualization: only visible viewport rows + overscan materialized!
        Assert.InRange(picker.RenderedRowCount, 6, 18);
        Assert.InRange(cells.Count, 40, 140);
        Assert.True(rows.Count <= 16, $"Expected <= 16 materialized emoji rows, got {rows.Count}");

        // Verify 9-column × 36px cell geometry on the first full row
        Assert.InRange(cells[0].BoundingRect.Width, 35f, 37f);
        Assert.InRange(cells[0].BoundingRect.Height, 35f, 37f);
        Assert.Equal(9, rows[0].Children.Count);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MaxEmojiVersion_Gates_Both_New_Emoji_And_New_SkinTone_Forms()
    {
        using var host16 = new ArcTestHost(width: 480f, height: 560f);
        var picker16 = new EmojiPicker { MaxEmojiVersion = 16.0 };
        host16.Mount(picker16);
        Assert.Equal(1905, picker16.TotalEmojiCount);

        using var host13 = new ArcTestHost(width: 480f, height: 560f);
        EmojiSelectedInfo? picked13 = null;
        var picker13 = new EmojiPicker
        {
            MaxEmojiVersion = 13.0,
            SkinTone = EmojiSkinTone.Light,
            OnEmojiSelected = info => picked13 = info,
        };
        host13.Mount(picker13);
        Assert.True(picker13.TotalEmojiCount < picker16.TotalEmojiCount);

        // "melting face" was introduced in Emoji 14.0 -> excluded at 13.0
        var input13 = host13.FindBySlot("arc-emoji-search")!;
        host13.Click(input13);
        host13.TypeText("melting");
        Assert.NotNull(host13.FindBySlot("arc-emoji-empty"));
        Assert.Empty(host13.FindAllBySlot("arc-emoji-cell"));

        // Clear search and test "handshake" (v3.0, tones v14.0 -> untoned at v13.0)
        host13.Click(host13.FindBySlot("arc-emoji-search-clear")!);
        host13.Click(host13.FindBySlot("arc-emoji-search")!);
        host13.TypeText("handshake");
        var hsCells13 = host13.FindAllBySlot("arc-emoji-cell");
        Assert.NotEmpty(hsCells13);
        host13.Click(hsCells13[0]);
        Assert.NotNull(picked13);
        Assert.Equal("🤝", picked13!.Emoji);

        // Same handshake at v15.0 with Light tone yields the toned form 🤝🏻
        EmojiSelectedInfo? picked15 = null;
        using var host15 = new ArcTestHost(width: 480f, height: 560f);
        host15.Mount(new EmojiPicker
        {
            MaxEmojiVersion = 15.0,
            SkinTone = EmojiSkinTone.Light,
            OnEmojiSelected = info => picked15 = info,
        });
        host15.Click(host15.FindBySlot("arc-emoji-search")!);
        host15.TypeText("handshake");
        host15.Click(host15.FindAllBySlot("arc-emoji-cell")[0]);
        Assert.NotNull(picked15);
        Assert.Equal("🤝🏻", picked15!.Emoji);
        Assert.Equal("🤝", picked15.BaseEmoji);
    }

    [Fact]
    public void SkinTone_Applies_Properly_To_Zwj_And_Vs16_Sequences_And_Keyboard_Controls_Strip()
    {
        using var host = new ArcTestHost(width: 480f, height: 560f);
        EmojiSkinTone? changedTone = null;
        EmojiSelectedInfo? picked = null;
        var picker = new EmojiPicker
        {
            OnSkinToneChanged = t => changedTone = t,
            OnEmojiSelected = info => picked = info,
        };
        host.Mount(picker);

        var trigger = host.FindBySlot("arc-emoji-tone-trigger")!;
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));

        // Open via keyboard Enter, move right twice (Default -> Light -> MediumLight), choose with Enter
        host.KeyDown(trigger, "Enter");
        Assert.NotNull(host.FindBySlot("arc-emoji-tone-strip"));
        Assert.Equal(6, host.FindAllBySlot("arc-emoji-tone").Count);

        host.KeyDown(host.FindBySlot("arc-emoji-tone-strip"), "ArrowRight");
        host.KeyDown(host.FindBySlot("arc-emoji-tone-strip"), "ArrowRight");
        host.KeyDown(host.FindBySlot("arc-emoji-tone-strip"), "Enter");

        Assert.Equal(EmojiSkinTone.MediumLight, picker.CurrentSkinTone);
        Assert.Equal(EmojiSkinTone.MediumLight, changedTone);
        Assert.Null(host.FindBySlot("arc-emoji-tone-strip"));

        // Open and Escape cancels without changing tone
        host.KeyDown(host.FindBySlot("arc-emoji-tone-trigger"), "Enter");
        Assert.NotNull(host.FindBySlot("arc-emoji-tone-strip"));
        host.KeyDown(host.FindBySlot("arc-emoji-tone-strip"), "Escape");
        Assert.Null(host.FindBySlot("arc-emoji-tone-strip"));
        Assert.Equal(EmojiSkinTone.MediumLight, picker.CurrentSkinTone);

        // Verify ZWJ sequence skin-tone composition: astronaut 🧑‍🚀 -> 🧑🏼‍🚀
        var search = host.FindBySlot("arc-emoji-search")!;
        host.Click(search);
        host.TypeText("astronaut");
        var cells = host.FindAllBySlot("arc-emoji-cell");
        Assert.Equal(3, cells.Count);
        host.Click(cells[0]);
        Assert.NotNull(picked);
        Assert.Equal("🧑🏼‍🚀", picked!.Emoji);
        Assert.Equal("🧑‍🚀", picked.BaseEmoji);

        // Verify VS16 sequence skin-tone composition: victory hand ✌️ -> ✌🏼
        host.Click(host.FindBySlot("arc-emoji-search-clear")!);
        host.Click(host.FindBySlot("arc-emoji-search")!);
        host.TypeText("victory hand");
        host.Click(host.FindAllBySlot("arc-emoji-cell")[0]);
        Assert.Equal("✌🏼", picked!.Emoji);
        Assert.Equal("✌️", picked.BaseEmoji);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Search_Ranking_Matches_Official_CLDR_And_EmptyState_Works()
    {
        using var host = new ArcTestHost(width: 480f, height: 560f);
        host.Mount(new EmojiPicker());

        var search = host.FindBySlot("arc-emoji-search")!;
        host.Click(search);

        // "red hea" ranks "Red heart" first
        host.TypeText("red hea");
        var redHearts = host.FindAllBySlot("arc-emoji-cell");
        Assert.NotEmpty(redHearts);
        Assert.Equal("Red heart", redHearts[0].GetAttribute("aria-label"));

        // "lol" matches CLDR keywords (not just names)
        host.Click(host.FindBySlot("arc-emoji-search-clear")!);
        host.Click(host.FindBySlot("arc-emoji-search")!);
        host.TypeText("lol");
        var lolCells = host.FindAllBySlot("arc-emoji-cell");
        Assert.True(lolCells.Count >= 5, $"Expected CLDR keyword matches for 'lol', got {lolCells.Count}");

        // "cat" ranks name-starting matches first
        host.Click(host.FindBySlot("arc-emoji-search-clear")!);
        host.Click(host.FindBySlot("arc-emoji-search")!);
        host.TypeText("cat");
        var catCells = host.FindAllBySlot("arc-emoji-cell");
        Assert.True(catCells.Count >= 10);
        Assert.StartsWith("Cat", catCells[0].GetAttribute("aria-label")!, StringComparison.OrdinalIgnoreCase);

        // Nonsense query shows empty state
        host.Click(host.FindBySlot("arc-emoji-search-clear")!);
        host.Click(host.FindBySlot("arc-emoji-search")!);
        host.TypeText("qqzzxx");
        Assert.Empty(host.FindAllBySlot("arc-emoji-cell"));
        var empty = host.FindBySlot("arc-emoji-empty");
        Assert.NotNull(empty);
        Assert.Contains("No emoji found", empty!.TextContent, StringComparison.Ordinal);

        // Escape clears search
        host.KeyDown(host.FindBySlot("arc-emoji-search"), "Escape");
        Assert.Null(host.FindBySlot("arc-emoji-empty"));
        Assert.NotEmpty(host.FindAllBySlot("arc-emoji-cell"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Category_Tabs_Scroll_Grid_Sync_StickyHeader_And_ClearSearch()
    {
        using var host = new ArcTestHost(width: 480f, height: 560f);
        var picker = new EmojiPicker();
        host.Mount(picker);

        // Click Food tab -> smoothly scrolls to Food and activates Food
        var foodTab = host.FindAllBySlot("arc-emoji-tab").Single(t => t.GetAttribute("data-category") == "food");
        host.Click(foodTab);
        host.AdvanceClock(900);

        Assert.Equal(EmojiCategory.Food, picker.ActiveCategory);
        Assert.Equal("true", host.FindAllBySlot("arc-emoji-tab").Single(t => t.GetAttribute("data-category") == "food").GetAttribute("aria-pressed"));

        // Sticky header is visible when scrolled past top and reflects Food
        var sticky = host.FindBySlot("arc-emoji-sticky-header");
        Assert.NotNull(sticky);
        Assert.Equal("Food and drink", sticky!.TextContent);

        // Virtual window switched to Food emoji (e.g. grapes 🍇 visible, 😀 grinning face not materialized)
        var visibleGlyphs = host.FindAllBySlot("arc-emoji-cell").Select(c => c.GetAttribute("data-emoji")).ToHashSet();
        Assert.Contains("🍇", visibleGlyphs);
        Assert.DoesNotContain("😀", visibleGlyphs);

        // Programmatic ScrollToCategory while searching clears search and jumps to Flags
        host.Click(host.FindBySlot("arc-emoji-search")!);
        host.TypeText("rocket");
        Assert.Single(host.FindAllBySlot("arc-emoji-cell"));

        picker.ScrollToCategory(EmojiCategory.Flags);
        host.AdvanceClock(900);
        Assert.Equal(EmojiCategory.Flags, picker.ActiveCategory);
        Assert.Null(host.FindBySlot("arc-emoji-search-clear"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Keyboard_Grid_Navigation_Moves_And_Picks_Active_Emoji()
    {
        using var host = new ArcTestHost(width: 480f, height: 560f);
        EmojiSelectedInfo? picked = null;
        var picker = new EmojiPicker { OnEmojiSelected = info => picked = info };
        host.Mount(picker);

        // Search ArrowDown moves focus into grid
        var search = host.FindBySlot("arc-emoji-search")!;
        host.KeyDown(search, "ArrowDown");

        var grid = host.FindBySlot("arc-emoji-grid")!;
        Assert.Equal("Grinning face", host.FindBySlot("arc-emoji-preview-name")!.TextContent);

        // ArrowRight -> second emoji (😃 Grinning face with big eyes)
        host.KeyDown(grid, "ArrowRight");
        Assert.Equal("Grinning face with big eyes", host.FindBySlot("arc-emoji-preview-name")!.TextContent);

        // ArrowDown -> moves 1 row down (9 columns)
        host.KeyDown(grid, "ArrowDown");
        string afterDown = host.FindBySlot("arc-emoji-preview-name")!.TextContent;
        Assert.NotEqual("Grinning face with big eyes", afterDown);

        // Ctrl+Home returns to very first emoji (😀) and Enter picks it
        host.KeyDown(grid, "Home", KeyModifiers.Control);
        Assert.Equal("Grinning face", host.FindBySlot("arc-emoji-preview-name")!.TextContent);

        host.KeyDown(grid, "Enter");
        Assert.NotNull(picked);
        Assert.Equal("😀", picked!.Emoji);
        Assert.Equal(EmojiCategory.Smileys, picked.Category);

        // Ctrl+End jumps to the very last emoji in Flags
        host.KeyDown(grid, "End", KeyModifiers.Control);
        host.AdvanceClock(100);
        host.KeyDown(grid, "Enter");
        Assert.Equal(EmojiCategory.Flags, picked!.Category);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Recent_Picks_Maintain_Lru_Order_And_Cap()
    {
        using var host = new ArcTestHost(width: 480f, height: 560f);
        var picker = new EmojiPicker { MaxRecent = 3 };
        host.Mount(picker);

        // Starts with 9 tabs (no Recent)
        Assert.Equal(9, host.FindAllBySlot("arc-emoji-tab").Count);

        string[] queries = ["grinning face", "red heart", "thumbs up", "fire", "red heart"];
        foreach (var q in queries)
        {
            var clear = host.FindBySlot("arc-emoji-search-clear");
            if (clear is not null) host.Click(clear);
            host.Click(host.FindBySlot("arc-emoji-search")!);
            host.TypeText(q);
            host.KeyDown(host.FindBySlot("arc-emoji-search"), "Enter");
        }

        // Capped at 3, repeat "red heart" moved to front
        Assert.Equal(3, picker.Recent.Count);
        Assert.Equal("❤️", picker.Recent[0]);
        Assert.Equal("🔥", picker.Recent[1]);
        Assert.Equal("👍", picker.Recent[2]);

        // Clearing search reveals Recent tab first (10 tabs total)
        host.Click(host.FindBySlot("arc-emoji-search-clear")!);
        var tabs = host.FindAllBySlot("arc-emoji-tab");
        Assert.Equal(10, tabs.Count);
        Assert.Equal("recent", tabs[0].GetAttribute("data-category"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Hover_Preview_Footer_Updates_Without_Layout_Jump()
    {
        using var host = new ArcTestHost(width: 480f, height: 560f);
        host.Mount(new EmojiPicker());

        var preview = host.FindBySlot("arc-emoji-preview")!;
        float initialHeight = preview.BoundingRect.Height;
        var cells = host.FindAllBySlot("arc-emoji-cell");
        Assert.True(cells.Count >= 10);

        host.MoveTo(cells[5]);
        string name5 = host.FindBySlot("arc-emoji-preview-name")!.TextContent;
        string meta5 = host.FindBySlot("arc-emoji-preview-meta")!.TextContent;
        Assert.Equal(cells[5].GetAttribute("aria-label"), name5);
        Assert.StartsWith(":", meta5, StringComparison.Ordinal);
        Assert.Equal(initialHeight, host.FindBySlot("arc-emoji-preview")!.BoundingRect.Height);

        host.MoveTo(cells[9]);
        Assert.Equal(cells[9].GetAttribute("aria-label"), host.FindBySlot("arc-emoji-preview-name")!.TextContent);
        Assert.Equal(initialHeight, host.FindBySlot("arc-emoji-preview")!.BoundingRect.Height);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Themes_And_Motion_Levels_Render_Cleanly()
    {
        // Light vs Dark theme visual verification
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        using var lightHost = new ArcTestHost(width: 420f, height: 500f, resetTheme: false);
        lightHost.Mount(new EmojiPicker());
        using var lightBmp = lightHost.RenderBitmap();
        Assert.Empty(lightHost.Diagnostics);

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        using var darkHost = new ArcTestHost(width: 420f, height: 500f, resetTheme: false);
        darkHost.Mount(new EmojiPicker());
        using var darkBmp = darkHost.RenderBitmap();
        Assert.Empty(darkHost.Diagnostics);

        int diff = ArcTestHost.CountDifferentPixels(lightBmp, darkBmp);
        Assert.True(diff > 10_000, $"Expected clear visual difference between Light and Dark themes, got {diff} pixels.");

        // Reduced & Off motion: category jumps snap immediately without needing clock ticks
        foreach (var motion in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = motion });
            using var host = new ArcTestHost(width: 420f, height: 500f, resetTheme: false);
            var picker = new EmojiPicker();
            host.Mount(picker);
            picker.ScrollToCategory(EmojiCategory.Objects);
            host.Frame();
            Assert.Equal(EmojiCategory.Objects, picker.ActiveCategory);
            Assert.Empty(host.Diagnostics);
        }

        ArcThemeManager.Apply(ArcThemeState.Default);
    }

    [Fact]
    public void Custom_Entries_Backward_Compatibility_And_GalleryDemo_Work()
    {
        string? pickedGlyph = null;
        EmojiEntry? pickedEntry = null;
        using var host = new ArcTestHost(width: 480f, height: 560f);
        host.Mount(new EmojiPicker
        {
            Entries =
            [
                new EmojiEntry("👋", "Wave", EmojiCategory.Gestures, "hello hi", SupportsSkinTone: true),
                new EmojiEntry("🚀", "Launch", EmojiCategory.Objects, "ship fast"),
            ],
            SkinTone = EmojiSkinTone.Dark,
            OnSelect = (g, e) =>
            {
                pickedGlyph = g;
                pickedEntry = e;
            },
        });

        var cells = host.FindAllBySlot("arc-emoji-cell");
        Assert.Equal(2, cells.Count);
        host.Click(cells[0]);
        Assert.Equal("👋🏿", pickedGlyph);
        Assert.Equal(EmojiCategory.Gestures, pickedEntry?.Category);

        // Verify Gallery demo override is registered and mounts cleanly
        var entry = GalleryCatalog.FindBySlug("emoji-picker");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        using var demoHost = new ArcTestHost(width: 640f, height: 720f);
        demoHost.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
        Assert.NotNull(demoHost.FindBySlot("arc-emoji-picker"));
        Assert.Empty(demoHost.Diagnostics);
    }

    [Fact]
    public void SubMillisecond_Search_Performance_Across_Full_1905_Emoji_Dataset()
    {
        // Warm lazy dataset load
        Assert.Equal(1905, EmojiPicker.DefaultEmojiCount);
        Assert.Equal("🧑🏽‍🚀", EmojiPicker.ApplySkinTone("🧑‍🚀", EmojiSkinTone.Medium, 16.0));
        Assert.Equal("🤝", EmojiPicker.ApplySkinTone("🤝", EmojiSkinTone.Light, 13.0));
        Assert.Equal("🤝🏻", EmojiPicker.ApplySkinTone("🤝", EmojiSkinTone.Light, 15.0));

        string[] queries = ["smile", "heart", "rocket", "cat", "hand", "star", "fire", "flag", "food", "face"];
        // Warm JIT
        foreach (var q in queries)
        {
            _ = EmojiPicker.SearchCatalog(q, 16.0);
        }

        const int rounds = 10; // 100 searches total
        var sw = Stopwatch.StartNew();
        int totalHits = 0;
        for (int r = 0; r < rounds; r++)
        {
            for (int i = 0; i < queries.Length; i++)
            {
                totalHits += EmojiPicker.SearchCatalog(queries[i], 16.0).Count;
            }
        }
        sw.Stop();

        double avgMs = sw.Elapsed.TotalMilliseconds / (rounds * queries.Length);
        Assert.True(totalHits > 0);
        Assert.True(avgMs < 1.0, $"Expected sub-millisecond search (< 1.0 ms avg), got {avgMs:0.000} ms");
    }
}
