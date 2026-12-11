using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class TeamDirectoryFidelityTests
{
    [Fact]
    public void OfficialDataset_MatchesSaltmarshReference()
    {
        Assert.Equal(16, TeamDirectory.DefaultPeople.Count);
        Assert.Equal(4, TeamDirectory.AllTeams.Count);
        Assert.Equal(4, TeamDirectory.AllOffices.Count);
        Assert.Equal(7, TeamDirectory.DefaultTimeOff.Count);

        var diane = TeamDirectory.DefaultPeople.Single(p => p.Id == "diane-foster");
        var nathan = TeamDirectory.DefaultPeople.Single(p => p.Id == "nathan-cole");
        var olivia = TeamDirectory.DefaultPeople.Single(p => p.Id == "olivia-bennett");
        var marcus = TeamDirectory.DefaultPeople.Single(p => p.Id == "marcus-johnson");
        var tyler = TeamDirectory.DefaultPeople.Single(p => p.Id == "tyler-hayes");
        var ryan = TeamDirectory.DefaultPeople.Single(p => p.Id == "ryan-sullivan");
        var jordan = TeamDirectory.DefaultPeople.Single(p => p.Id == "jordan-reyes");

        Assert.Equal("available", TeamDirectory.ResolveStatus(diane).Kind);
        Assert.Equal("offline", TeamDirectory.ResolveStatus(diane, viewerAway: true, viewerId: "diane-foster").Kind);
        Assert.Equal("meeting", TeamDirectory.ResolveStatus(nathan).Kind);
        Assert.Equal("Busy until 15:00", TeamDirectory.ResolveStatus(nathan).ShortLabel);
        Assert.Equal("out", TeamDirectory.ResolveStatus(olivia).Kind);
        Assert.Equal("Out until Nov 16", TeamDirectory.ResolveStatus(olivia).Label);
        Assert.Equal("available", TeamDirectory.ResolveStatus(tyler).Kind);
        Assert.Equal("offline", TeamDirectory.ResolveStatus(ryan).Kind);
        Assert.Equal("Online at 09:00", TeamDirectory.ResolveStatus(ryan).Label);
        Assert.Equal("joining", TeamDirectory.ResolveStatus(jordan).Kind);
        Assert.Equal("Starts Nov 17", TeamDirectory.ResolveStatus(jordan).Label);

        Assert.Equal("14:32", TeamDirectory.FormatClockTime(TeamDirectory.LocalMinutesForOffset(1)));
        Assert.Equal("13:32", TeamDirectory.FormatClockTime(TeamDirectory.LocalMinutesForOffset(0)));
        Assert.Equal("08:32", TeamDirectory.FormatClockTime(TeamDirectory.LocalMinutesForOffset(-5)));

        Assert.Equal(7, TeamDirectory.ComputeOverlapHours(marcus, diane));
        Assert.Equal(3, TeamDirectory.ComputeOverlapHours(tyler, diane));
        Assert.Equal("Nov 30 to Dec 4", TeamDirectory.FormatDateRange("2026-11-30", "2026-12-04"));
        Assert.Equal("Nov 13", TeamDirectory.FormatDateRange("2026-11-13", "2026-11-13"));
        Assert.Equal("Not started yet", TeamDirectory.FormatTenure("2026-11-17"));
    }

    [Fact]
    public void GridListFilters_ProfileDrawer_And_ZeroRootRebuilds_WithZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        TeamDirectory? dir = null;
        var selected = new List<(string Id, string Name, string Team)>();

        host.Mount(new TeamDirectory
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = d => dir = d,
            OnPersonSelect = (id, name, team) => selected.Add((id, name, team)),
        });

        Assert.NotNull(dir);
        Assert.Equal("people", dir!.ActivePage);
        Assert.Equal("grid", dir.ActiveView);
        Assert.Equal("marcus-johnson", dir.SelectedPersonId);
        Assert.False(dir.ProfileOpen);
        Assert.False(dir.IsAnimationLoopActive);

        Assert.NotNull(host.FindBySlot("arc-screen-team-directory"));
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);
        var surfEl = surfaces[0];

        int buildsBaseline = dir.BuildCount;

        // 1. Idle check: zero animation ticks when at rest
        int idleTicks = dir.FrameTickCount;
        AdvanceFrames(host, 12);
        Assert.Equal(idleTicks, dir.FrameTickCount);
        Assert.False(dir.IsAnimationLoopActive);

        // 2. Click Marcus Johnson card directly on the DrawingSurface -> opens Profile drawer with 60Hz spring & 0 rebuilds
        Assert.True(dir.TryGetPersonCardRect("marcus-johnson", out var marcusLocal));
        var surfRect = GetBounds(surfEl);
        int paintsBefore = dir.PaintCount;
        host.ClickPoint(new Point(
            surfRect.X + marcusLocal.X + marcusLocal.Width * 0.5f,
            surfRect.Y + marcusLocal.Y + marcusLocal.Height * 0.5f));

        Assert.True(dir.ProfileOpen);
        Assert.Equal("marcus-johnson", dir.SelectedPersonId);
        Assert.Contains(("marcus-johnson", "Marcus Johnson", "Engineering"), selected);
        Assert.NotNull(host.FindBySlot("arc-team-profile-drawer"));
        Assert.NotNull(host.FindBySlot("arc-team-hours"));
        Assert.Equal(buildsBaseline, dir.BuildCount);

        AdvanceFrames(host, 70);
        Assert.True(dir.PaintCount > paintsBefore);
        Assert.False(dir.IsAnimationLoopActive); // Zero idle timers after settle!
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // 3. Toggle favorite star in Profile drawer
        var starBtn = host.FindBySlot("arc-team-profile-star");
        Assert.NotNull(starBtn);
        host.Click(starBtn!);
        Assert.Contains("marcus-johnson", dir.Favorites);
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // 4. Open inline Slack message composer & send message
        var msgBtn = host.FindBySlot("arc-team-profile-message");
        Assert.NotNull(msgBtn);
        host.Click(msgBtn!);
        Assert.NotNull(host.FindBySlot("arc-team-compose"));
        dir.SendDirectMessage("marcus-johnson", "Quick question about the button tokens");
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-team-compose-sent"));
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // 5. Navigate up to manager (Nathan Cole), then down to direct report (Daniel Kim)
        var mgrLink = host.FindBySlot("arc-team-manager-link");
        Assert.NotNull(mgrLink);
        host.Click(mgrLink!);
        Assert.Equal("nathan-cole", dir.SelectedPersonId);
        Assert.Equal(buildsBaseline, dir.BuildCount);

        var danielReport = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-team-direct-report", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-person"), "daniel-kim", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(danielReport);
        host.Click(danielReport!);
        Assert.Equal("daniel-kim", dir.SelectedPersonId);
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // Close profile drawer
        var closeBtn = host.FindBySlot("arc-team-profile-close");
        Assert.NotNull(closeBtn);
        host.Click(closeBtn!);
        Assert.False(dir.ProfileOpen);
        AdvanceFrames(host, 60);
        Assert.False(dir.IsAnimationLoopActive);
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // 6. Sidebar office clock filter & viewer Appear away toggle
        var londonClock = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-team-office-clock", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-office"), "London", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(londonClock);
        host.Click(londonClock!);
        Assert.Equal("London", dir.OfficeFilter);
        Assert.NotNull(host.FindBySlot("arc-team-office-chip"));
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // Clear office chip
        host.Click(host.FindBySlot("arc-team-office-chip")!);
        Assert.Equal("all", dir.OfficeFilter);

        // Toggle viewer away mode
        var awayToggle = host.FindBySlot("arc-team-away-toggle");
        Assert.NotNull(awayToggle);
        host.Click(awayToggle!);
        Assert.True(dir.ViewerAway);
        host.Click(host.FindBySlot("arc-team-away-toggle")!);
        Assert.False(dir.ViewerAway);
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // 7. Team, Status, Search & Empty-State Clear Filters directly on canvas
        dir.SetTeamFilter("Engineering");
        dir.SetStatusFilter("out");
        host.Frame();
        Assert.True(dir.TryGetPersonCardRect("olivia-bennett", out _));
        Assert.False(dir.TryGetPersonCardRect("marcus-johnson", out _));

        dir.SetSearchQuery("no-such-person-xyz");
        host.Frame();
        Assert.True(dir.TryGetClearFiltersRect(out var clearLocal));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(
            surfRect.X + clearLocal.X + clearLocal.Width * 0.5f,
            surfRect.Y + clearLocal.Y + clearLocal.Height * 0.5f));
        Assert.Equal("", dir.SearchQuery);
        Assert.Equal("all", dir.TeamFilter);
        Assert.Equal("any", dir.StatusFilter);
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // 8. Switch to List view and click sortable Team column header directly on DrawingSurface
        var listBtn = host.FindBySlot("arc-team-view-list");
        Assert.NotNull(listBtn);
        host.Click(listBtn!);
        Assert.Equal("list", dir.ActiveView);
        Assert.True(dir.TryGetSortHeaderRect("team", out var sortLocal));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(
            surfRect.X + sortLocal.X + sortLocal.Width * 0.5f,
            surfRect.Y + sortLocal.Y + sortLocal.Height * 0.5f));
        Assert.Equal("team", dir.SortKey);
        Assert.Equal(1, dir.SortDir);

        // Click again -> descending
        host.ClickPoint(new Point(
            surfRect.X + sortLocal.X + sortLocal.Width * 0.5f,
            surfRect.Y + sortLocal.Y + sortLocal.Height * 0.5f));
        Assert.Equal(-1, dir.SortDir);
        Assert.Equal(buildsBaseline, dir.BuildCount);
    }

    [Fact]
    public void OrgChartDragReParent_TimeOffApprovals_InviteFlow_And_KeyboardShortcuts_WorkWithZeroRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        TeamDirectory? dir = null;
        var managerChanges = new List<(string PersonId, string ManagerId)>();
        var timeOffDecisions = new List<(string RequestId, string Decision)>();
        var invites = new List<(string Email, string Team)>();

        host.Mount(new TeamDirectory
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = d => dir = d,
            OnManagerChange = (p, m) => managerChanges.Add((p, m)),
            OnTimeOffDecision = (r, dec) => timeOffDecisions.Add((r, dec)),
            OnInvite = (email, team) => invites.Add((email, team)),
        });

        Assert.NotNull(dir);
        int buildsBaseline = dir!.BuildCount;
        var surfEl = host.FindAll(static e => e is DrawingSurfaceElement)[0];

        // 1. Navigate to Org chart via sidebar nav
        var orgNav = host.FindAll(e => string.Equals(e.GetAttribute("data-nav"), "org", StringComparison.Ordinal)).First();
        host.Click(orgNav);
        Assert.Equal("org", dir.ActivePage);
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // Drag Marcus Johnson onto Jasmine Brooks directly on the DrawingSurface
        Assert.True(dir.TryGetOrgNodeRect("marcus-johnson", out var marcusNode));
        Assert.True(dir.TryGetOrgNodeRect("jasmine-brooks", out var jasmineNode));
        var surfRect = GetBounds(surfEl);

        DragPoints(
            host,
            new Point(surfRect.X + marcusNode.X + marcusNode.Width * 0.5f, surfRect.Y + marcusNode.Y + marcusNode.Height * 0.5f),
            new Point(surfRect.X + jasmineNode.X + jasmineNode.Width * 0.5f, surfRect.Y + jasmineNode.Y + jasmineNode.Height * 0.5f));

        var marcusAfter = dir.People.Single(p => p.Id == "marcus-johnson");
        Assert.Equal("jasmine-brooks", marcusAfter.ManagerId);
        Assert.Equal("Design", marcusAfter.Team);
        Assert.Contains(("marcus-johnson", "jasmine-brooks"), managerChanges);
        Assert.Contains("Marcus now reports to Jasmine", dir.NoticeText ?? "", StringComparison.Ordinal);

        // Undo via header notice button
        var undoBtn = host.FindBySlot("arc-team-notice-undo");
        Assert.NotNull(undoBtn);
        host.Click(undoBtn!);
        var marcusUndone = dir.People.Single(p => p.Id == "marcus-johnson");
        Assert.Equal("nathan-cole", marcusUndone.ManagerId);
        Assert.Equal("Engineering", marcusUndone.Team);
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // 2. Navigate to Time off via sidebar nav & approve / decline requests directly on canvas
        var toNav = host.FindAll(e => string.Equals(e.GetAttribute("data-nav"), "timeoff", StringComparison.Ordinal)).First();
        host.Click(toNav);
        Assert.Equal("timeoff", dir.ActivePage);
        Assert.True(dir.TryGetTimeOffActionRect("t1", "approve", out var approveRect));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(
            surfRect.X + approveRect.X + approveRect.Width * 0.5f,
            surfRect.Y + approveRect.Y + approveRect.Height * 0.5f));

        Assert.Equal("approved", dir.TimeOffRequests.Single(r => r.Id == "t1").Status);
        Assert.Contains(("t1", "approve"), timeOffDecisions);
        AdvanceFrames(host, 65);
        Assert.False(dir.IsAnimationLoopActive);

        // Undo approval
        host.Click(host.FindBySlot("arc-team-notice-undo")!);
        Assert.Equal("pending", dir.TimeOffRequests.Single(r => r.Id == "t1").Status);

        // Decline t2 directly on canvas
        Assert.True(dir.TryGetTimeOffActionRect("t2", "decline", out var declineRect));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(
            surfRect.X + declineRect.X + declineRect.Width * 0.5f,
            surfRect.Y + declineRect.Y + declineRect.Height * 0.5f));
        Assert.DoesNotContain(dir.TimeOffRequests, r => r.Id == "t2");
        Assert.Contains(("t2", "decline"), timeOffDecisions);
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // 3. Invite popover flow + validation + revoke
        var peopleNav = host.FindAll(e => string.Equals(e.GetAttribute("data-nav"), "people", StringComparison.Ordinal)).First();
        host.Click(peopleNav);
        host.Click(host.FindBySlot("arc-team-invite-trigger")!);
        Assert.True(dir.InviteOpen);
        Assert.NotNull(host.FindBySlot("arc-team-invite-popover"));

        // Invalid email shows error
        Assert.False(dir.SendInvite("not-an-email", "Design", out string? err));
        Assert.NotNull(err);

        // Valid invite appends pending invite
        Assert.True(dir.SendInvite("alex@saltmarsh.co", "Design", out err));
        Assert.Null(err);
        Assert.False(dir.InviteOpen);
        Assert.Single(dir.PendingInvites);
        Assert.Contains(("alex@saltmarsh.co", "Design"), invites);
        host.Frame();

        // Filter to Design so the Pending invites section is within the un-scrolled viewport, then click Revoke on canvas
        dir.SetTeamFilter("Design");
        host.Frame();
        string invId = dir.PendingInvites[0].Id;
        Assert.True(dir.TryGetRevokeInviteRect(invId, out var revokeRect));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(
            surfRect.X + revokeRect.X + revokeRect.Width * 0.5f,
            surfRect.Y + revokeRect.Y + revokeRect.Height * 0.5f));
        Assert.Empty(dir.PendingInvites);
        dir.ClearFilters();
        host.Frame();
        Assert.Equal(buildsBaseline, dir.BuildCount);

        // 4. Keyboard navigation on DrawingSurface (ArrowDown + Enter opens profile, Escape closes)
        surfEl.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.ArrowDown, "ArrowDown");
        DispatchKey(host, PhysicalKey.Enter, "Enter");
        Assert.True(dir.ProfileOpen);
        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.False(dir.ProfileOpen);
        Assert.Equal(buildsBaseline, dir.BuildCount);
    }

    [Fact]
    public void ReducedMotion_DarkTheme_NarrowViewport_And_OptionalSnapshots_RenderCleanly()
    {
        // Reduced motion never starts an animation loop
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            TeamDirectory? dir = null;
            host.Mount(new TeamDirectory
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = d => dir = d,
            });
            Assert.NotNull(dir);
            dir!.SelectPerson("marcus-johnson", openProfile: true);
            dir.SetPage("timeoff");
            dir.DecideTimeOff("t1", "approve");
            AdvanceFrames(host, 10);
            Assert.False(dir.IsAnimationLoopActive);
            Assert.Equal(0, dir.FrameTickCount);
        }

        // Narrow light layout (420x840)
        using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
        {
            TeamDirectory? dir = null;
            host.Mount(new TeamDirectory
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = d => dir = d,
            });
            Assert.NotNull(dir);
            Assert.NotNull(host.FindBySlot("arc-screen-team-directory"));
            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(narrowBmp, Color.White) > 5000);
        }

        // Wide dark layout (1280x820)
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new TeamDirectory { MotionLevel = ArcMotionLevel.Reduced, DefaultProfileOpen = true });
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkBmp, Color.Black) > 10000);
        }

        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            System.IO.Directory.CreateDirectory(snapDir);

            // 1. Wide Light (1280x820 — People Grid with Sidebar Office Clocks + Favorites)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new TeamDirectory { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                System.IO.File.WriteAllBytes(
                    System.IO.Path.Combine(snapDir, "team_wide_light.png"),
                    AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (1280x820 — Org Chart + Member Profile Drawer open on Marcus Johnson)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new TeamDirectory { MotionLevel = ArcMotionLevel.Reduced, DefaultProfileOpen = true }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                System.IO.File.WriteAllBytes(
                    System.IO.Path.Combine(snapDir, "team_wide_dark.png"),
                    AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (420x840 — Compact mobile layout)
            using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new TeamDirectory { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                System.IO.File.WriteAllBytes(
                    System.IO.Path.Combine(snapDir, "team_narrow_light.png"),
                    AwAUI.Imaging.PngCodec.Encode(bmp));
            }
        }
    }

    private static Rect GetBounds(Element el)
    {
        var r = el.BoundingRect;
        return r.IsFinite && r.Width > 0f ? r : el.GetBoundingClientRect();
    }

    private static void AdvanceFrames(BlocksAndMobileHost host, int count)
    {
        for (int i = 0; i < count; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    private static void DispatchKey(BlocksAndMobileHost host, PhysicalKey physical, string logical)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down,
            physical,
            KeyModifiers.None,
            isRepeat: false,
            nativeCode: 0,
            host.Clock.Now,
            logical));
        host.Frame();
    }

    private static void DragPoints(BlocksAndMobileHost host, Point from, Point to)
    {
        var t = host.Clock.Now + TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, from, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, from, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        for (int step = 1; step <= 4; step++)
        {
            float frac = step / 4f;
            var mid = new Point(from.X + (to.X - from.X) * frac, from.Y + (to.Y - from.Y) * frac);
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, mid, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        }
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, to, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();
    }
}
