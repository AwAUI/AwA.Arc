using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class TimelineFidelityTests
{
    private static readonly DateTimeOffset s_now = new(2026, 12, 11, 14, 30, 0, TimeSpan.Zero);

    private static IReadOnlyList<TimelineEvent> CreateSampleEvents(bool includeLive = true) =>
    [
        new TimelineEvent("e-old", s_now.AddDays(-3), "rotated signing key", "Mina Park")
        {
            Meta = "Key ID whsec_9f3c",
            Category = "Security",
            Tone = TimelineTone.Success,
            MarkerKind = TimelineMarkerKind.Ring,
        },
        new TimelineEvent("e-yest", s_now.AddHours(-26), "smoke test failed on shard 2", "CI Runner")
        {
            Meta = "Build #804",
            Category = "Incident",
            Tone = TimelineTone.Danger,
            Icon = ArcIcons.TriangleAlert,
            Detail = "Snapshot diff detected a 1px drift; fixed in commit 9f3c2a1.",
        },
        new TimelineEvent("e-merge", s_now.AddMinutes(-9), "merged Checkout redesign into main", "Ana Ruiz")
        {
            Meta = "PR #212 · 6 checks passed",
            Category = "Review",
            Tone = TimelineTone.Success,
            Icon = ArcIcons.CircleCheck,
            Detail = "Zero-downtime rollout complete across all edge regions.",
        },
        new TimelineEvent("e-live", s_now.AddSeconds(-20), "deploying edge-v2.18.4 to eu-west-1", "Deploy Bot")
        {
            Meta = "Canary 42%",
            Category = "Deploy",
            Tone = TimelineTone.Accent,
            IsLive = includeLive,
            RailStyle = TimelineRailStyle.Dashed,
        },
    ];

    [Fact]
    public void Tokens_Palette_And_Formatting_MatchOfficialSpecification()
    {
        // Official TKCode.Arc TimelineToken geometry constants
        Assert.Equal(28.0, TimelineTokens.MarkerSize);
        Assert.Equal(22.0, TimelineTokens.CompactMarkerSize);
        Assert.Equal(8.0, TimelineTokens.MarkerTop);
        Assert.Equal(14.0, TimelineTokens.MarkerGlyphSize);
        Assert.Equal(2.0, TimelineTokens.MarkerGlyphStroke);
        Assert.Equal(13.5, TimelineTokens.SegmentOffsetX);
        Assert.Equal(36.0, TimelineTokens.ContentInset);
        Assert.Equal(12.0, TimelineTokens.TriggerPadding);
        Assert.Equal(8.0, TimelineTokens.TriggerPaddingNarrow);
        Assert.Equal(19.6, TimelineTokens.DayLineHeight);
        Assert.Equal(16.8, TimelineTokens.MetaLineHeight);
        Assert.Equal(20.0, TimelineTokens.TitleLineHeight);
        Assert.Equal(44.0, TimelineTokens.TimeMinWidth);
        Assert.Equal(16.0, TimelineTokens.ChevronSize);
        Assert.Equal(12.0, TimelineTokens.DayGap);
        Assert.Equal(0.12, TimelineTokens.ToneTintOpacity);
        Assert.Equal(36.0, TimelineTokens.FeatherHeight);
        Assert.Equal(420.0, TimelineTokens.NarrowWidth);

        // TimelineTone.Neutral alias equals TimelineTone.Default
        Assert.Equal(TimelineTone.Default, TimelineTone.Neutral);

        // Light & Dark OKLCH palettes resolve distinct tones
        var lightPal = TimelineTokens.ResolvePalette(
            ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }));
        var darkPal = TimelineTokens.ResolvePalette(
            ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }));
        Assert.False(lightPal.IsDark);
        Assert.True(darkPal.IsDark);
        Assert.NotEqual(lightPal.MarkerRingColor, darkPal.MarkerRingColor);
        Assert.NotEqual(lightPal.RailSolidColor, darkPal.RailSolidColor);
        Assert.NotEqual(lightPal.SuccessTint, darkPal.SuccessTint);

        // Official TKCode.Arc ActivityTime relative formatting
        Assert.Equal(new TimelineRelativeTime("Now", "just now"), TimelineFormatting.Relative(s_now.AddSeconds(-20), s_now));
        Assert.Equal(new TimelineRelativeTime("Now", "just now"), TimelineFormatting.Relative(s_now.AddMinutes(5), s_now));
        Assert.Equal(new TimelineRelativeTime("1m", "1 minute ago"), TimelineFormatting.Relative(s_now.AddMinutes(-1), s_now));
        Assert.Equal(new TimelineRelativeTime("9m", "9 minutes ago"), TimelineFormatting.Relative(s_now.AddMinutes(-9), s_now));
        Assert.Equal(new TimelineRelativeTime("2h", "2 hours ago"), TimelineFormatting.Relative(s_now.AddHours(-2), s_now));

        // Day headings: Today, Yesterday, Weekday + Month + Day
        var today = TimelineFormatting.DayOf(s_now, TimeZoneInfo.Utc);
        var yesterday = TimelineFormatting.DayOf(s_now.AddHours(-24), TimeZoneInfo.Utc);
        Assert.Equal("Today", TimelineFormatting.FormatDayLabel(today, s_now, today, yesterday, TimeZoneInfo.Utc));
        Assert.Equal("Yesterday", TimelineFormatting.FormatDayLabel(yesterday, s_now.AddHours(-24), today, yesterday, TimeZoneInfo.Utc));
        var older = s_now.AddDays(-3); // Tuesday, December 8, 2026
        string olderLabel = TimelineFormatting.FormatDayLabel(
            TimelineFormatting.DayOf(older, TimeZoneInfo.Utc),
            older,
            today,
            yesterday,
            TimeZoneInfo.Utc,
            CultureInfo.GetCultureInfo("en-US"));
        Assert.Contains("December", olderLabel);
        Assert.Contains("8", olderLabel);

        // Time labels: Relative vs Absolute vs Both
        var (relLabel, relFull) = TimelineFormatting.FormatTimeLabels(
            s_now.AddMinutes(-9), today, today, s_now, TimeZoneInfo.Utc, TimelineFormatting.DefaultCulture, TimelineTimestampFormat.Relative);
        Assert.Equal("9m", relLabel);
        Assert.Contains("9 minutes ago", relFull);

        var (absLabel, _) = TimelineFormatting.FormatTimeLabels(
            s_now.AddMinutes(-9), today, today, s_now, TimeZoneInfo.Utc, TimelineFormatting.DefaultCulture, TimelineTimestampFormat.Absolute);
        Assert.Contains("2:21", absLabel);

        var (bothLabel, _) = TimelineFormatting.FormatTimeLabels(
            s_now.AddMinutes(-9), today, today, s_now, TimeZoneInfo.Utc, TimelineFormatting.DefaultCulture, TimelineTimestampFormat.Both);
        Assert.Contains("9m", bothLabel);
        Assert.Contains("2:21", bothLabel);

        // Category extraction preserves distinct order
        var cats = TimelineFormatting.ExtractCategories(CreateSampleEvents());
        Assert.Equal(["Security", "Incident", "Review", "Deploy"], cats);
    }

    [Fact]
    public void LazyCollapsedDetails_DayGrouping_CategoryFilter_AndKeyboardRovingNavigation()
    {
        using var host = new ArcTestHost(width: 600f, height: 800f);
        Timeline? timeline = null;
        var expandedEvents = new List<TimelineExpandedChangedEventArgs>();

        host.Mount(new Div
        {
            Class = "p-4 w-[540px]",
            Children =
            [
                new Timeline
                {
                    Label = "Engineering feed",
                    Now = s_now,
                    Events = CreateSampleEvents(includeLive: false),
                    ShowDayHeaders = true,
                    ShowCategoryFilter = true,
                    MotionLevel = ArcMotionLevel.Off,
                    OnExpandedChanged = args => expandedEvents.Add(args),
                    OnReady = t => timeline = t,
                },
            ],
        });

        Assert.NotNull(timeline);

        // Sorted newest-first across 3 days: Today (2), Yesterday (1), Dec 8 (1)
        var dayHeaders = host.FindAllBySlot("arc-timeline-day");
        Assert.Equal(3, dayHeaders.Count);
        Assert.Contains("Today", dayHeaders[0].TextContent);
        Assert.Contains("2 updates", dayHeaders[0].TextContent);
        Assert.Contains("Yesterday", dayHeaders[1].TextContent);
        Assert.Contains("1 update", dayHeaders[1].TextContent);

        var items = host.FindAllBySlot("arc-timeline-item");
        Assert.Equal(4, items.Count);
        Assert.Equal("e-live", items[0].GetAttribute("data-event-id"));
        Assert.Equal("e-merge", items[1].GetAttribute("data-event-id"));
        Assert.Equal("e-yest", items[2].GetAttribute("data-event-id"));
        Assert.Equal("e-old", items[3].GetAttribute("data-event-id"));

        // Lazy collapsed detail subtrees: ZERO detail nodes mounted initially!
        Assert.Equal(0, timeline!.SubtreeStats.MountedDetails);
        Assert.Equal(2, timeline.SubtreeStats.CollapsedDetails);
        Assert.Empty(host.FindAllBySlot("arc-timeline-detail"));

        // Only rows with details have interactive trigger buttons
        var triggers = host.FindAllBySlot("arc-timeline-trigger");
        Assert.Equal(2, triggers.Count);
        Assert.Equal("false", triggers[0].GetAttribute("aria-expanded"));

        // Attempting to expand a row without detail stays closed
        timeline.Expand("e-old");
        host.Frame();
        Assert.False(timeline.IsExpanded("e-old"));
        Assert.Empty(host.FindAllBySlot("arc-timeline-detail"));

        // Click first expandable trigger (e-merge) -> mounts its detail subtree on demand!
        host.Click(triggers[0]);
        Assert.True(timeline.IsExpanded("e-merge"));
        Assert.Equal(1, timeline.SubtreeStats.MountedDetails);
        Assert.Equal(1, timeline.SubtreeStats.CollapsedDetails);
        var details = host.FindAllBySlot("arc-timeline-detail");
        Assert.Single(details);
        Assert.Contains("Zero-downtime rollout", details[0].TextContent);
        Assert.Single(expandedEvents);
        Assert.True(expandedEvents[0].IsExpanded);

        // Keyboard roving focus: ArrowDown moves from first trigger to second trigger, Home returns to first
        triggers = host.FindAllBySlot("arc-timeline-trigger");
        triggers[0].Focus();
        host.KeyDown(triggers[0], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Same(triggers[1], host.Focused);
        host.KeyDown(triggers[1], PhysicalKey.Home, "Home");
        Assert.Same(triggers[0], host.Focused);

        // Category filter pills filter the feed cleanly
        var filterPills = host.FindAllBySlot("arc-timeline-filter-pill");
        Assert.Equal(5, filterPills.Count); // All + 4 categories
        var reviewPill = filterPills.Single(p => p.GetAttribute("data-category") == "Review");
        host.Click(reviewPill);
        Assert.Equal("Review", timeline.ActiveCategory);
        Assert.Equal(1, timeline.SubtreeStats.TotalFilteredEvents);
        Assert.Single(host.FindAllBySlot("arc-timeline-item"));

        // Click "All" pill restores all 4 events
        var allPill = host.FindAllBySlot("arc-timeline-filter-pill").Single(p => p.GetAttribute("data-category") == "all");
        host.Click(allPill);
        Assert.Null(timeline.ActiveCategory);
        Assert.Equal(4, host.FindAllBySlot("arc-timeline-item").Count);
    }

    [Fact]
    public void LivePulseMarker_ZeroPerFrameDomRebuilds_AndZeroIdleTimers()
    {
        using var host = new ArcTestHost(width: 600f, height: 700f);
        Timeline? timeline = null;

        host.Mount(new Div
        {
            Class = "p-4 w-[540px]",
            Children =
            [
                new Timeline
                {
                    Now = s_now,
                    Events = CreateSampleEvents(includeLive: true),
                    ShowCategoryFilter = true,
                    MotionLevel = ArcMotionLevel.Full,
                    OnReady = t => timeline = t,
                },
            ],
        });

        Assert.NotNull(timeline);
        Assert.Equal(1, timeline!.SubtreeStats.LiveMarkers);
        Assert.True(timeline.HasActivePulseTimer);

        // Advance clock by 60 frames (~960ms): ZERO Timeline.Build() calls!
        int buildsBefore = timeline.BuildCount;
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsBefore, timeline.BuildCount);
        Assert.True(timeline.HasActivePulseTimer);

        // Filter out the live event's category ("Deploy") -> live marker unmounts -> ZERO idle timers!
        timeline.SetCategory("Review");
        host.Frame();
        Assert.Equal(0, timeline.SubtreeStats.LiveMarkers);
        Assert.False(timeline.HasActivePulseTimer);

        // Restore all categories -> live pulse timer resumes cleanly
        timeline.SetCategory(null);
        host.Frame();
        Assert.Equal(1, timeline.SubtreeStats.LiveMarkers);
        Assert.True(timeline.HasActivePulseTimer);

        // Reduced and Off motion NEVER start a continuous pulse timer
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var motionHost = new ArcTestHost(width: 600f, height: 600f);
            Timeline? motionTimeline = null;
            motionHost.Mount(new Timeline
            {
                Now = s_now,
                Events = CreateSampleEvents(includeLive: true),
                MotionLevel = level,
                OnReady = t => motionTimeline = t,
            });
            Assert.NotNull(motionTimeline);
            Assert.False(motionTimeline!.HasActivePulseTimer);
        }

        // Feed with no live events has zero idle timers even under Full motion
        using var staticHost = new ArcTestHost(width: 600f, height: 600f);
        Timeline? staticTimeline = null;
        staticHost.Mount(new Timeline
        {
            Now = s_now,
            Events = CreateSampleEvents(includeLive: false),
            MotionLevel = ArcMotionLevel.Full,
            OnReady = t => staticTimeline = t,
        });
        Assert.False(staticTimeline!.HasActivePulseTimer);
        Assert.False(staticTimeline.HasActiveAnimationTimer);
    }

    [Fact]
    public void DetailRevealMicroMotion_ZeroDomRebuilds_AndSettlesToZeroIdleTimers()
    {
        using var host = new ArcTestHost(width: 600f, height: 700f);
        Timeline? timeline = null;

        host.Mount(new Timeline
        {
            Now = s_now,
            Events = CreateSampleEvents(includeLive: false),
            MotionLevel = ArcMotionLevel.Full,
            OnReady = t => timeline = t,
        });

        Assert.NotNull(timeline);
        Assert.False(timeline!.HasActiveAnimationTimer);

        timeline.Expand("e-merge");
        host.Frame();
        Assert.True(timeline.HasActiveAnimationTimer);

        int buildsAfterExpand = timeline.BuildCount;
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterExpand, timeline.BuildCount);
        Assert.False(timeline.HasActiveAnimationTimer);

        // Off motion never starts a detail animation timer
        using var hostOff = new ArcTestHost(width: 600f, height: 700f);
        Timeline? offTimeline = null;
        hostOff.Mount(new Timeline
        {
            Now = s_now,
            Events = CreateSampleEvents(includeLive: false),
            MotionLevel = ArcMotionLevel.Off,
            OnReady = t => offTimeline = t,
        });
        offTimeline!.Expand("e-merge");
        hostOff.Frame();
        Assert.False(offTimeline.HasActiveAnimationTimer);
    }

    [Fact]
    public void LegacyItemsBackwardCompatibility_CompactDensity_AndRailStyles()
    {
        using var host = new ArcTestHost(width: 600f, height: 600f);
        Timeline? timeline = null;

        var legacyItems = new TimelineItem[]
        {
            new("Queued", "Build queued on eu-west-1", "10:00", TimelineTone.Default),
            new("Compiled", "0 warnings", "10:02", TimelineTone.Accent, ArcIcons.Sparkles),
            new("Shipped", "Promoted to 100%", "10:05", TimelineTone.Success, ArcIcons.CircleCheck),
        };

        host.Mount(new Timeline
        {
            Items = legacyItems,
            Density = TimelineDensity.Compact,
            OnReady = t => timeline = t,
        });

        Assert.NotNull(timeline);
        var root = Assert.Single(host.FindAllBySlot("arc-timeline"));
        Assert.Equal("compact", root.GetAttribute("data-density"));
        Assert.Empty(host.FindAllBySlot("arc-timeline-day")); // no day headers in legacy Items mode by default

        var rows = host.FindAllBySlot("arc-timeline-item");
        Assert.Equal(3, rows.Count);
        Assert.Contains("Queued", rows[0].TextContent);
        Assert.Contains("Compiled", rows[1].TextContent);
        Assert.Contains("Shipped", rows[2].TextContent);

        // 3 items -> 2 retained DrawingSurface connector rails
        var rails = host.FindAllBySlot("arc-timeline-rail");
        Assert.Equal(2, rails.Count);
        Assert.Equal("solid", rails[0].GetAttribute("data-rail-style"));

        // Verify Dashed & Pending rail styles + Pulse & Ring markers
        using var railHost = new ArcTestHost(width: 600f, height: 600f);
        railHost.Mount(new Timeline
        {
            Now = s_now,
            ShowDayHeaders = false,
            MotionLevel = ArcMotionLevel.Off,
            Events =
            [
                new TimelineEvent("r1", s_now, "Live step") { IsLive = true, RailStyle = TimelineRailStyle.Dashed },
                new TimelineEvent("r2", s_now.AddMinutes(-5), "Ring step") { MarkerKind = TimelineMarkerKind.Ring, RailStyle = TimelineRailStyle.Pending },
                new TimelineEvent("r3", s_now.AddMinutes(-10), "Final dot step") { MarkerKind = TimelineMarkerKind.Dot },
            ],
        });

        var styledRails = railHost.FindAllBySlot("arc-timeline-rail");
        Assert.Equal(2, styledRails.Count);
        Assert.Equal("dashed", styledRails[0].GetAttribute("data-rail-style"));
        Assert.Equal("pending", styledRails[1].GetAttribute("data-rail-style"));

        var markers = railHost.FindAllBySlot("arc-timeline-marker");
        Assert.Equal(3, markers.Count);
        Assert.Equal("pulse", markers[0].GetAttribute("data-marker-kind"));
        Assert.Equal("ring", markers[1].GetAttribute("data-marker-kind"));
        Assert.Equal("dot", markers[2].GetAttribute("data-marker-kind"));
    }

    [Fact]
    public void GalleryDemo_RegistersAndRendersTimelinePageAndPlayground()
    {
        using var host = new ArcTestHost(width: 960f, height: 900f);
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "timeline");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.NotNull(spec.Examples[0].Playground);

        var playground = spec.Examples[0].Playground!;
        var defaults = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var knob in playground.Knobs)
        {
            defaults[knob.Name] = knob.DefaultValue;
        }

        var toasts = new ToastStore();
        host.Mount(new Div
        {
            Class = "p-6 flex flex-col gap-6",
            Children =
            [
                spec.Examples[0].CreatePreview(toasts),
                playground.CreatePreview(defaults, toasts),
            ],
        });

        Assert.True(host.FindAllBySlot("arc-timeline").Count >= 2);
        Assert.NotEmpty(host.FindAllBySlot("arc-timeline-item"));
    }
}
