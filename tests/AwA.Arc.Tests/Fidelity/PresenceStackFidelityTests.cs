using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity and extreme performance verification suite for <see cref="PresenceStack"/> against official
/// <c>TKCode.Arc/Avatars/PresenceStack</c>:
/// exact tokens &amp; FNV-1a series colors, zero-shift overlapping avatars (Small 32 / Medium 40 / Large 48),
/// inner-visual spring lift (-2 px) + z-index elevation, single gliding name + activity pill (spring X &amp; width
/// interpolation + preserved text on fade-out), ZERO per-frame DOM rebuilds (<see cref="PresenceStack.BuildCount"/>
/// constant during hover enter/glide/leave/settle), ZERO idle timers when at rest, newcomer join pop + 720 ms pulse
/// ring + polite <c>aria-live</c> announcements, rolling +N overflow chip &amp; grouped/sorted roster popover with
/// live status badges, <c>(you)</c> marker, outside-click &amp; Escape dismissal, full keyboard navigation,
/// Light/Dark theme tokens, Reduced/Off motion compliance, clean unmount teardown, and Gallery demo registration.
/// </summary>
[Collection("ArcTheme")]
public sealed class PresenceStackFidelityTests
{
    static PresenceStackFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private static IReadOnlyList<PresenceUser> SampleUsersNoTyping() =>
    [
        new("u1", "Avery Kim", "Editing Tokens", PresenceActivity.Editing),
        new("u2", "Sora Lin", "Viewing Charts", PresenceActivity.Viewing),
        new("u3", "Milo Reyes", "Idle \u00b7 3m ago", PresenceActivity.Idle),
        new("u4", "Elena Novak", "Reviewing PR", PresenceActivity.Viewing),
        new("u5", "Noah Park", "Editing DataGrid", PresenceActivity.Editing),
    ];

    private static IReadOnlyList<PresenceUser> SampleUsersWithTyping() =>
    [
        new("u1", "Mira Holt", "Editing Pricing", PresenceActivity.Editing),
        new("u2", "Tobias Brandt", "Typing in Summary\u2026", PresenceActivity.Typing),
        new("u3", "Chloe Nguyen", "Viewing Roadmap", PresenceActivity.Viewing),
        new("u4", "Daniel Kim", "Idle \u00b7 4m ago", PresenceActivity.Idle),
        new("u5", "Samira Patel", "Reviewing Copy", PresenceActivity.Viewing),
    ];

    [Fact]
    public void PresenceStackTokens_AndMath_MatchTkCodeArc1To1()
    {
        // Official TKCode.Arc PresenceStackToken & PresenceStackSlot constants
        Assert.Equal(10.0, PresenceStackTokens.Overlap);
        Assert.Equal(8.0, PresenceStackTokens.CountGap);
        Assert.Equal(0.45, PresenceStackTokens.IdleOpacity);
        Assert.Equal(11.0, PresenceStackTokens.ChipFontSize);
        Assert.Equal(2.0, PresenceStackTokens.RingWidth);
        Assert.Equal(1.0, PresenceStackTokens.EdgeWidth);
        Assert.Equal(-2.0, PresenceStackTokens.HoverLiftPx);
        Assert.Equal(1, PresenceStackTokens.MaxVisibleMin);
        Assert.Equal(12, PresenceStackTokens.MaxVisibleMax);
        Assert.Equal(4, PresenceStackTokens.DefaultMaxVisible);

        // Exact avatar diameters (Small 32, Medium 40, Large 48)
        Assert.Equal(32.0, PresenceStackTokens.AvatarDiameter(ControlSize.Small));
        Assert.Equal(40.0, PresenceStackTokens.AvatarDiameter(ControlSize.Medium));
        Assert.Equal(48.0, PresenceStackTokens.AvatarDiameter(ControlSize.Large));

        // Exact TKCode.Arc durations & springs
        Assert.Equal(ArcMotionPresets.Smooth, PresenceStackTokens.SlideSpring);
        Assert.Equal(ArcMotionPresets.Snappy, PresenceStackTokens.EnterSpring);
        Assert.Equal(TimeSpan.FromMilliseconds(180), PresenceStackTokens.ExitDuration);
        Assert.Equal(TimeSpan.FromMilliseconds(720), PresenceStackTokens.PulseDuration);
        Assert.Equal(TimeSpan.FromMilliseconds(80), PresenceStackTokens.PulseDelay);

        // ClampMaxVisible [1..12]
        Assert.Equal(1, PresenceStackMath.ClampMaxVisible(0));
        Assert.Equal(1, PresenceStackMath.ClampMaxVisible(-5));
        Assert.Equal(4, PresenceStackMath.ClampMaxVisible(4));
        Assert.Equal(12, PresenceStackMath.ClampMaxVisible(50));

        // Deterministic FNV-1a series color index (matches TKCode.Arc PresenceStackTests.A_Name_Keeps_Its_Color)
        Assert.Equal(PresenceStackMath.SeriesIndexOf("Ada"), PresenceStackMath.SeriesIndexOf("Ada"));
        Assert.Equal(0, PresenceStackMath.SeriesIndexOf(null));
        Assert.Equal(0, PresenceStackMath.SeriesIndexOf(""));
        int distinctSeries = Enumerable.Range(0, 40)
            .Select(i => PresenceStackMath.SeriesIndexOf("Name " + i))
            .Distinct()
            .Count();
        Assert.True(distinctSeries > 1, "Series index must distribute across series palette");

        // Describe & SelfId formatting
        var ida = new PresenceUser("ida", "Ida", "Reading", PresenceActivity.Idle);
        Assert.Equal("Ida, idle, Reading", PresenceStackMath.Describe(ida));
        Assert.Equal("Ida (you), idle, Reading", PresenceStackMath.Describe(ida, selfId: "ida"));

        // Entrance scale (0.55 + 0.45 * presence under Full, 1.0 under Reduced/Off)
        Assert.Equal(0.55, PresenceStackMath.EvaluateEntranceScale(0.0, fullMotion: true), 6);
        Assert.Equal(1.0, PresenceStackMath.EvaluateEntranceScale(1.0, fullMotion: true), 6);
        Assert.Equal(1.0, PresenceStackMath.EvaluateEntranceScale(0.2, fullMotion: false), 6);

        // Pulse ring curve (80ms delay, 720ms travel 1.0x -> 1.7x, opacity (1 - p) * 0.8)
        var beforePulse = PresenceStackMath.EvaluatePulseRing(0.05);
        Assert.True(beforePulse.Active);
        Assert.Equal(0.0, beforePulse.Opacity, 6);
        var midPulse = PresenceStackMath.EvaluatePulseRing(0.08 + 0.36);
        Assert.True(midPulse.Active);
        Assert.InRange(midPulse.RadiusScale, 1.2, 1.7);
        Assert.InRange(midPulse.Opacity, 0.01, 0.79);
        var afterPulse = PresenceStackMath.EvaluatePulseRing(0.85);
        Assert.False(afterPulse.Active);

        // Typing dot wave
        var dotPeak = PresenceStackMath.EvaluateTypingDot(0.33, 0, fullMotion: true);
        Assert.True(dotPeak.OffsetY < -1.5);
        var dotReduced = PresenceStackMath.EvaluateTypingDot(0.33, 0, fullMotion: false);
        Assert.Equal(0.0, dotReduced.OffsetY, 6);

        // Roster sorting: Typing -> Editing -> Viewing -> Idle
        var sorted = PresenceStackMath.SortRoster(SampleUsersWithTyping(), groupByActivity: true);
        Assert.Equal(PresenceActivity.Typing, sorted[0].Activity);
        Assert.Equal(PresenceActivity.Editing, sorted[1].Activity);
        Assert.Equal(PresenceActivity.Viewing, sorted[2].Activity);
        Assert.Equal(PresenceActivity.Viewing, sorted[3].Activity);
        Assert.Equal(PresenceActivity.Idle, sorted[4].Activity);

        // Light & Dark palettes resolve distinct colors
        var lightPal = PresenceStackTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }));
        var darkPal = PresenceStackTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }));
        Assert.False(lightPal.IsDark);
        Assert.True(darkPal.IsDark);
        Assert.NotEqual(lightPal.Surface, darkPal.Surface);
        Assert.NotEqual(lightPal.LabelBg, darkPal.LabelBg);
    }

    [Fact]
    public void PresenceStack_HoverGlide_NeverShiftsNeighbors_ZeroDomRebuilds_AndPreservesTextOnFadeOut()
    {
        using var host = new ArcTestHost(width: 680f, height: 360f);
        PresenceStack? stack = null;

        host.Mount(new Div
        {
            Class = "p-10 flex justify-center bg-background",
            Children =
            [
                new PresenceStack
                {
                    MaxVisible = 4,
                    SelfId = "u1",
                    Users = SampleUsersNoTyping(),
                    OnReady = s => stack = s,
                },
            ],
        });

        Assert.NotNull(stack);
        // Zero idle timers when no user is typing and no spring is running!
        Assert.False(stack!.HasActiveTimers);
        Assert.False(stack.IsAnimating);

        var avatars = host.FindAllBySlot("arc-presence-avatar");
        Assert.Equal(4, avatars.Count);

        // Snapshot all 4 outer button bounding rects BEFORE hover
        var beforeRects = avatars.Select(a => a.GetBoundingClientRect()).ToArray();
        int buildCountAtRest = stack.BuildCount;

        // 1. Hover avatar 0 ("Avery Kim (you) · Editing Tokens")
        host.MoveTo(avatars[0]);

        // Zero neighbor/self hit-box shift!
        for (int i = 0; i < avatars.Count; i++)
        {
            var after = avatars[i].GetBoundingClientRect();
            Assert.InRange(MathF.Abs(after.Left - beforeRects[i].Left), 0f, 0.25f);
            Assert.InRange(MathF.Abs(after.Top - beforeRects[i].Top), 0f, 0.25f);
        }

        // Gliding pill text updated with SelfId "(you)" and activity detail, ZERO PresenceStack rebuilds!
        var summary = host.FindBySlot("arc-presence-summary");
        Assert.NotNull(summary);
        Assert.Contains("Avery Kim (you)", summary!.TextContent, StringComparison.Ordinal);
        Assert.Contains("Editing Tokens", summary.TextContent, StringComparison.Ordinal);
        Assert.Equal(buildCountAtRest, stack.BuildCount);
        Assert.Equal("200", avatars[0].GetStyleOverride("z-index"));

        // Step spring frames: inner visual lifts toward -2px, label fades in, ZERO DOM rebuilds!
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        Assert.Equal(buildCountAtRest, stack.BuildCount);
        Assert.True(stack.GetAvatarLiftY(0) < -1.0, $"Expected avatar 0 lift < -1.0px, got {stack.GetAvatarLiftY(0)}");
        Assert.True(stack.CurrentLabelOpacity > 0.85, $"Expected label visible, got {stack.CurrentLabelOpacity}");
        double labelX0 = stack.CurrentLabelX;

        // 2. Glide directly to avatar 2 ("Milo Reyes · Idle · 3m ago") — X springs smoothly, NEVER teleports!
        host.MoveTo(avatars[2]);
        Assert.Equal(buildCountAtRest, stack.BuildCount);
        Assert.Contains("Milo Reyes", summary.TextContent, StringComparison.Ordinal);
        Assert.Equal("200", avatars[2].GetStyleOverride("z-index"));
        Assert.Equal("100", avatars[0].GetStyleOverride("z-index"));

        // Verify all outer button hit-boxes STILL did not budge a single pixel!
        for (int i = 0; i < avatars.Count; i++)
        {
            var after = avatars[i].GetBoundingClientRect();
            Assert.InRange(MathF.Abs(after.Left - beforeRects[i].Left), 0f, 0.25f);
            Assert.InRange(MathF.Abs(after.Top - beforeRects[i].Top), 0f, 0.25f);
        }

        // Mid-glide check: X is strictly between avatar 0 and avatar 2 (smooth spring interpolation)
        host.AdvanceClock(32);
        Assert.True(stack.CurrentLabelX > labelX0 + 2.0, $"Expected label X gliding right from {labelX0}, got {stack.CurrentLabelX}");
        Assert.True(stack.CurrentLabelX < stack.TargetLabelX, $"Expected mid-glide X < target {stack.TargetLabelX}, got {stack.CurrentLabelX}");

        // Settle glide completely -> ZERO DOM rebuilds across entire spring settle!
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(buildCountAtRest, stack.BuildCount);
        Assert.InRange(Math.Abs(stack.CurrentLabelX - stack.TargetLabelX), 0.0, 0.5);
        Assert.InRange(Math.Abs(stack.CurrentLabelWidth - stack.TargetLabelWidth), 0.0, 0.5);
        Assert.True(stack.GetAvatarLiftY(2) <= -1.8);
        Assert.InRange(Math.Abs(stack.GetAvatarLiftY(0)), 0.0, 0.25);
        Assert.False(stack.HasActiveTimers);

        // 3. Leave stack -> pill fades smoothly while PRESERVING last hovered user's text!
        host.MoveTo(new Point(8f, 8f));
        host.AdvanceClock(48);
        Assert.Contains("Milo Reyes", summary.TextContent, StringComparison.Ordinal);
        Assert.InRange(stack.CurrentLabelOpacity, 0.05, 0.95);

        for (int i = 0; i < 35; i++) host.AdvanceClock(16);
        Assert.Equal(buildCountAtRest, stack.BuildCount);
        Assert.Equal(0.0, stack.CurrentLabelOpacity, 3);
        Assert.Contains("Milo Reyes", summary.TextContent, StringComparison.Ordinal);
        Assert.False(stack.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PresenceStack_TypingIndicator_AnimatesWithZeroRebuilds_AndStopsWhenIdleOrUnmounted()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        var usersState = new State<IReadOnlyList<PresenceUser>>(SampleUsersWithTyping());
        PresenceStack? stack = null;

        host.Mount(() => new Div
        {
            Class = "p-8 flex justify-center",
            Children =
            [
                new PresenceStack
                {
                    MaxVisible = 4,
                    Users = usersState.Value,
                    OnReady = s => stack = s,
                },
            ],
        });

        Assert.NotNull(stack);
        Assert.True(stack!.HasTypingAnimation);
        Assert.True(stack.HasActiveTimers);
        Assert.NotNull(host.FindBySlot("arc-presence-typing-badge"));

        int buildsBefore = stack.BuildCount;
        // Advance 30 animation frames (~480ms) of live 3-dot typing animation -> ZERO DOM rebuilds!
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(buildsBefore, stack.BuildCount);

        // Switch everyone off Typing -> timer MUST stop cleanly (zero idle timers!)
        usersState.Value = SampleUsersNoTyping();
        host.Frame();
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.False(stack.HasTypingAnimation);
        Assert.False(stack.HasActiveTimers);

        // Re-enable typing and unmount -> timer & listeners cleanly disposed!
        usersState.Value = SampleUsersWithTyping();
        host.Frame();
        Assert.True(stack.HasActiveTimers);

        host.Mount(new Div { Children = [new AwAUI.UI.Text("Replaced")] });
        Assert.False(stack.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PresenceStack_ExpandableRoster_GroupsByActivity_ClickFollows_OutsideClickAndEscapeDismiss()
    {
        using var host = new ArcTestHost(width: 680f, height: 520f);
        PresenceStack? stack = null;
        PresenceUser? clickedUser = null;

        host.Mount(new Div
        {
            Class = "p-8 flex flex-col items-start gap-4 bg-background",
            Children =
            [
                new UIButton("Outside") { Id = "outside-btn", Class = "px-3 py-1" },
                new PresenceStack
                {
                    MaxVisible = 3,
                    SelfId = "u1",
                    Heading = "Collaborators",
                    Users = SampleUsersWithTyping(),
                    OnUserClick = u => clickedUser = u,
                    OnReady = s => stack = s,
                },
            ],
        });

        Assert.NotNull(stack);
        var overflow = host.FindBySlot("arc-presence-overflow");
        Assert.NotNull(overflow);
        Assert.Equal("false", overflow!.GetAttribute("aria-expanded"));
        Assert.Contains("2", overflow.TextContent, StringComparison.Ordinal);

        // Open roster via +N overflow chip
        host.Click(overflow);
        Assert.True(stack!.IsRosterOpen);
        var roster = host.FindBySlot("arc-presence-roster");
        Assert.NotNull(roster);
        Assert.Contains("Collaborators", roster!.TextContent, StringComparison.Ordinal);

        // Verify all 5 users are rendered, grouped/sorted (Typing first, Idle last), with "(you)" marker
        var items = host.FindAllBySlot("arc-presence-roster-item");
        Assert.Equal(5, items.Count);
        Assert.Equal("typing", items[0].GetAttribute("data-activity"));
        Assert.Equal("editing", items[1].GetAttribute("data-activity"));
        Assert.Equal("idle", items[4].GetAttribute("data-activity"));
        Assert.Contains("Mira Holt (you)", items[1].TextContent, StringComparison.Ordinal);

        // Verify group headers ("Active" and "Idle") appear when both active and idle users exist
        var groups = host.FindAllBySlot("arc-presence-roster-group");
        Assert.Equal(2, groups.Count);

        // Verify outside-click dismisses the roster
        var outside = host.FindById("outside-btn")!;
        host.Click(outside);
        Assert.False(stack.IsRosterOpen);
        Assert.Null(host.FindBySlot("arc-presence-roster"));

        // Re-open roster and dismiss via Escape
        host.Click(host.FindBySlot("arc-presence-overflow")!);
        Assert.True(stack.IsRosterOpen);
        var firstRosterItem = host.FindAllBySlot("arc-presence-roster-item")[0];
        firstRosterItem.Focus();
        host.Frame();
        host.KeyDown(firstRosterItem, PhysicalKey.Escape, "Escape");
        Assert.False(stack.IsRosterOpen);
        Assert.Null(host.FindBySlot("arc-presence-roster"));

        // Re-open roster and click a collaborator row -> invokes OnUserClick & closes roster
        host.Click(host.FindBySlot("arc-presence-overflow")!);
        var targetItem = host.FindAllBySlot("arc-presence-roster-item")[0];
        host.Click(targetItem);
        Assert.NotNull(clickedUser);
        Assert.Equal("u2", clickedUser!.Id);
        Assert.False(stack.IsRosterOpen);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PresenceStack_KeyboardNavigation_ArrowsHomeEnd_AcrossAvatarsOverflowAndRoster()
    {
        using var host = new ArcTestHost(width: 680f, height: 520f);
        PresenceStack? stack = null;

        host.Mount(new Div
        {
            Class = "p-8 flex justify-center",
            Children =
            [
                new PresenceStack
                {
                    MaxVisible = 3,
                    Users = SampleUsersNoTyping(),
                    OnReady = s => stack = s,
                },
            ],
        });

        Assert.NotNull(stack);
        var avatars = host.FindAllBySlot("arc-presence-avatar");
        var overflow = host.FindBySlot("arc-presence-overflow")!;

        // Focus avatar 0 -> activates gliding pill for avatar 0
        avatars[0].Focus();
        host.Frame();
        Assert.Equal(0, stack!.HoveredIndex);
        Assert.Contains("Avery Kim", host.FindBySlot("arc-presence-summary")!.TextContent, StringComparison.Ordinal);

        // ArrowRight -> avatar 1
        host.KeyDown(avatars[0], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(avatars[1], host.Focused);
        Assert.Equal(1, stack.HoveredIndex);

        // End -> overflow chip
        host.KeyDown(avatars[1], PhysicalKey.End, "End");
        Assert.Same(overflow, host.Focused);

        // ArrowLeft from overflow chip -> last visible avatar (avatars[2])
        host.KeyDown(overflow, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Same(avatars[2], host.Focused);

        // Home -> avatars[0]
        host.KeyDown(avatars[2], PhysicalKey.Home, "Home");
        Assert.Same(avatars[0], host.Focused);

        // Open roster and navigate with ArrowDown / ArrowUp / End / Home
        stack.OpenRoster();
        host.Frame();
        var rosterItems = host.FindAllBySlot("arc-presence-roster-item");
        Assert.Equal(5, rosterItems.Count);
        rosterItems[0].Focus();
        host.Frame();

        host.KeyDown(rosterItems[0], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Same(rosterItems[1], host.Focused);

        host.KeyDown(rosterItems[1], PhysicalKey.End, "End");
        Assert.Same(rosterItems[4], host.Focused);

        host.KeyDown(rosterItems[4], PhysicalKey.Home, "Home");
        Assert.Same(rosterItems[0], host.Focused);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PresenceStack_JoinsAndLeaves_AnnouncePolitely_TriggerNewcomerPulse_AndRespectIsNewestFirst()
    {
        using var host = new ArcTestHost(width: 680f, height: 360f);
        var usersState = new State<IReadOnlyList<PresenceUser>>(
        [
            new PresenceUser("p1", "Person A", "Viewing", PresenceActivity.Viewing),
            new PresenceUser("p2", "Person B", "Editing", PresenceActivity.Editing),
        ]);
        PresenceStack? stack = null;

        host.Mount(() => new Div
        {
            Class = "p-8 flex justify-center",
            Children =
            [
                new PresenceStack
                {
                    MaxVisible = 4,
                    IsNewestFirst = true,
                    CountLabel = "viewing",
                    Users = usersState.Value,
                    OnReady = s => stack = s,
                },
            ],
        });

        Assert.NotNull(stack);
        // Initial mount is NOT news (1:1 TKCode.Arc PresenceStackTests)
        Assert.Empty(stack!.AnnouncementHistory);
        Assert.Equal("Person B", stack.OrderedUsers[0].Name);

        // Add newcomer "Zoe" -> appears first (IsNewestFirst), announces "Zoe joined", starts entrance & pulse!
        usersState.Value =
        [
            new PresenceUser("p1", "Person A", "Viewing", PresenceActivity.Viewing),
            new PresenceUser("p2", "Person B", "Editing", PresenceActivity.Editing),
            new PresenceUser("p3", "Zoe", "Editing Intro", PresenceActivity.Editing),
        ];
        host.Frame();

        Assert.Equal("Zoe", stack.OrderedUsers[0].Name);
        Assert.Equal("Zoe joined", stack.LastAnnouncement);
        Assert.Contains("Zoe joined", host.FindBySlot("arc-presence-announcer")!.TextContent, StringComparison.Ordinal);
        Assert.True(stack.GetAvatarPresence(0) < 0.5, "Newcomer starts scaled down under Full motion");
        Assert.True(stack.HasActiveTimers);

        // Advance past 80ms pulse delay into active pulse travel
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        Assert.True(stack.GetAvatarPulseProgress("p3") > 0.05, "Expected active expanding join pulse ring");

        // Advance until pulse & entrance finish completely -> timers stop!
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.InRange(stack.GetAvatarPresence(0), 0.99, 1.01);
        Assert.Equal(0.0, stack.GetAvatarPulseProgress("p3"), 3);
        Assert.False(stack.HasActiveTimers);

        // Remove Person A -> announces "Person A left"
        usersState.Value =
        [
            new PresenceUser("p2", "Person B", "Editing", PresenceActivity.Editing),
            new PresenceUser("p3", "Zoe", "Editing Intro", PresenceActivity.Editing),
        ];
        host.Frame();
        Assert.Equal("Person A left", stack.LastAnnouncement);
        Assert.Equal(2, stack.ViewerCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PresenceStack_ReducedAndOffMotion_AndLightDarkSizes_RenderCleanly()
    {
        // 1. Off motion: zero timers even with Typing users and hover transitions
        using (var host = new ArcTestHost(width: 640f, height: 320f))
        {
            PresenceStack? stack = null;
            host.Mount(new Div
            {
                Class = "p-8 flex justify-center",
                Children =
                [
                    new PresenceStack
                    {
                        MotionLevel = ArcMotionLevel.Off,
                        Size = ControlSize.Small,
                        Users = SampleUsersWithTyping(),
                        OnReady = s => stack = s,
                    },
                ],
            });

            Assert.NotNull(stack);
            Assert.False(stack!.HasActiveTimers);
            Assert.False(stack.HasTypingAnimation);

            var avatars = host.FindAllBySlot("arc-presence-avatar");
            host.MoveTo(avatars[1]);
            Assert.Equal(1.0, stack.CurrentLabelOpacity, 6);
            Assert.Equal(0.0, stack.GetAvatarLiftY(1), 6);
            Assert.False(stack.HasActiveTimers);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Reduced motion: no hover lift, no typing wave timer, label fades cleanly without spatial travel
        using (var host = new ArcTestHost(width: 640f, height: 320f))
        {
            PresenceStack? stack = null;
            host.Mount(new Div
            {
                Class = "p-8 flex justify-center",
                Children =
                [
                    new PresenceStack
                    {
                        MotionLevel = ArcMotionLevel.Reduced,
                        Size = ControlSize.Large,
                        Users = SampleUsersWithTyping(),
                        OnReady = s => stack = s,
                    },
                ],
            });

            Assert.NotNull(stack);
            Assert.False(stack!.HasTypingAnimation);
            Assert.False(stack.HasActiveTimers);

            var avatars = host.FindAllBySlot("arc-presence-avatar");
            host.MoveTo(avatars[0]);
            Assert.Equal(0.0, stack.GetAvatarLiftY(0), 6);
            for (int i = 0; i < 12; i++) host.AdvanceClock(16);
            Assert.Equal(1.0, stack.CurrentLabelOpacity, 3);
            Assert.False(stack.HasActiveTimers);

            // Switch to Dark theme and rasterize both Light & Dark frames
            stack.OpenRoster();
            host.Frame();
            using var lightOpenBmp = host.RenderBitmap(ArcThemeManager.PeekTokens().Background);

            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Frame();
            using var darkOpenBmp = host.RenderBitmap(ArcThemeManager.PeekTokens().Background);
            int diffPx = ArcTestHost.CountDifferentPixels(lightOpenBmp, darkOpenBmp, tolerance: 10);
            Assert.True(diffPx > 500, $"Expected distinct Light/Dark theme rasterization, got {diffPx} px");
            Assert.Empty(host.Diagnostics);
        }

        // 3. Light theme Gallery demo registration & render
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "presence-stack");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3, $"Expected >= 3 dedicated PresenceStackDemo examples, got {spec.Examples.Count}");

        using (var host = new ArcTestHost(width: 820f, height: 640f))
        {
            var toasts = new ToastStore();
            foreach (var ex in spec.Examples)
            {
                host.Diagnostics.Clear();
                host.Mount(ex.CreatePreview(toasts));
                Assert.NotNull(host.FindBySlot("arc-presence-root"));
                using var bmp = host.RenderBitmap(ArcThemeManager.PeekTokens().Background);
                Assert.True(bmp.Width > 0 && bmp.Height > 0);
                Assert.Empty(host.Diagnostics);
            }
        }
    }
}
