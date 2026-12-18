using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class ShareSheetFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static readonly IReadOnlyList<ShareSheetAccess> s_officialAccess =
    [
        new ShareSheetAccess { Value = "private", Label = "Private", Description = "Only the people you add", Glyph = ArcIcons.Lock },
        new ShareSheetAccess { Value = "workspace", Label = "Harbor Studio", Description = "Everyone in the workspace can comment", Glyph = ArcIcons.Users },
        new ShareSheetAccess { Value = "public", Label = "Public link", Description = "Anyone with the link can view", Glyph = ArcIcons.Globe },
    ];

    private static readonly IReadOnlyList<ShareSheetChannel> s_officialChannels =
    [
        new ShareSheetChannel { Id = "email", Label = "Email", DoneLabel = "Sent", Glyph = ArcIcons.Mail },
        new ShareSheetChannel { Id = "chat", Label = "Chat", DoneLabel = "Posted", Glyph = ArcIcons.MessageCircle },
        new ShareSheetChannel { Id = "feed", Label = "Feed", DoneLabel = "Shared", Glyph = ArcIcons.Send },
    ];

    private static readonly IReadOnlyList<ShareSheetPerson> s_officialPeople =
    [
        new ShareSheetPerson { Id = "lena", Name = "Lena Okoro" },
        new ShareSheetPerson { Id = "tobias", Name = "Tobias Hahn" },
        new ShareSheetPerson { Id = "priya", Name = "Priya Raman" },
        new ShareSheetPerson { Id = "mateo", Name = "Mateo Silva" },
        new ShareSheetPerson { Id = "yuki", Name = "Yuki Tanaka" },
    ];

    [Fact]
    public void ShareSheetTokens_Springs_Labels_AndAvatarSeed_MatchOfficialSpecification()
    {
        // Geometry tokens from ShareSheetToken.CalculateTokenValues
        Assert.Equal(36.0, ShareSheetTokens.TriggerHeight);
        Assert.Equal(384.0, ShareSheetTokens.PanelWidth);
        Assert.Equal(304.0, ShareSheetTokens.SentWidth);
        Assert.Equal(28.0, ShareSheetTokens.PanelRadius);
        Assert.Equal(26.0, ShareSheetTokens.SentRadius);
        Assert.Equal(40.0, ShareSheetTokens.PersonAvatarSize);
        Assert.Equal(24.0, ShareSheetTokens.ChipAvatarSize);
        Assert.Equal(44.0, ShareSheetTokens.SentAvatarSize);
        Assert.Equal(12.0, ShareSheetTokens.SentAvatarOverlap);
        Assert.Equal(520.0, ShareSheetTokens.SheetBreakpoint);
        Assert.Equal(120.0, ShareSheetTokens.SheetDismissDistance);
        Assert.Equal(600.0, ShareSheetTokens.SheetDismissVelocity);

        // Springs from ShareSheetMotion
        Assert.Equal(SpringSpec.FromVisual(0.48, 0.0), ShareSheetTokens.GrowSpring);
        Assert.Equal(SpringSpec.FromVisual(0.38, 0.0), ShareSheetTokens.FoldSpring);
        Assert.Equal(SpringSpec.FromVisual(0.48, 0.0), ShareSheetTokens.FaceScaleSpring);
        Assert.Equal(SpringSpec.FromVisual(0.42, 0.0), ShareSheetTokens.FaceSlideSpring);
        Assert.Equal(SpringSpec.FromVisual(0.28, 0.0), ShareSheetTokens.RollSpring);
        Assert.Equal(SpringSpec.FromVisual(0.50, 0.0), ShareSheetTokens.FlightSpring);
        Assert.Equal(SpringSpec.FromVisual(0.38, 0.0), ShareSheetTokens.ReflowSpring);
        Assert.Equal(SpringSpec.FromPhysical(961.0, 62.0), ShareSheetTokens.ShakeSpring);
        Assert.Equal(SpringSpec.FromPhysical(180.0, 36.0), ShareSheetTokens.SheetSettleSpring);
        Assert.Equal(SpringSpec.FromPhysical(300.0, 36.0), ShareSheetTokens.SheetLeaveSpring);

        // DisplayLink, SplitFormat, Labels
        Assert.Equal("harbor.example/doc/spring-offsite", ShareSheet.DisplayLink("https://harbor.example/doc/spring-offsite"));
        ShareSheet.SplitFormat("Send to {0} people", out string before, out string after);
        Assert.Equal("Send to ", before);
        Assert.Equal(" people", after);

        var labels = new ShareSheetLabels();
        Assert.Equal("Share \u201CPlan\u201D", labels.Title("Plan"));
        Assert.Equal("Team \u00B7 can comment", labels.SentDetail(new ShareSheetAccess { Label = "Team", Description = "Can comment" }));
        Assert.Equal("Shared with Ada Moreno", labels.SentTitle([new ShareSheetPerson { Id = "ada", Name = "Ada Moreno" }]));
        Assert.Equal("Shared with Ada and Ravi", labels.SentTitle([
            new ShareSheetPerson { Id = "ada", Name = "Ada Moreno" },
            new ShareSheetPerson { Id = "ravi", Name = "Ravi Kapoor" },
        ]));
        Assert.Equal("Shared with Ada and 2 others", labels.SentTitle([
            new ShareSheetPerson { Id = "ada", Name = "Ada Moreno" },
            new ShareSheetPerson { Id = "ravi", Name = "Ravi Kapoor" },
            new ShareSheetPerson { Id = "june", Name = "June Park" },
        ]));

        // Deterministic FNV-1a OKLCH avatar seed
        Assert.Equal(ShareSheetPainter.Seed("ada"), ShareSheetPainter.Seed("ada"));
        Assert.NotEqual(ShareSheetPainter.Seed("ada"), ShareSheetPainter.Seed("ravi"));

        var artA = ShareSheetPainter.ComputeAvatarArt(s_officialPeople[0]);
        var artB = ShareSheetPainter.ComputeAvatarArt(s_officialPeople[1]);
        Assert.NotEqual(artA.BaseStart, artB.BaseStart);
        Assert.InRange(artA.GlowCx, 0.25f, 0.75f);
        Assert.InRange(artA.GlowCy, 0.25f, 0.75f);

        // Derived palette in Light & Dark
        var light = ShareSheetTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }));
        var dark = ShareSheetTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }));
        Assert.InRange(light.CardColor.A, 0.69f, 0.71f);
        Assert.InRange(light.SendEmptyColor.A, 0.075f, 0.085f);
        Assert.InRange(dark.ChipColor.A, 0.065f, 0.075f);
    }

    [Fact]
    public void ShareSheetAnimator_SpringsMorph_SlideSwap_Shake_Flight_Accordion_AndSheetDrag()
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
        var anim = new ShareSheetAnimator();

        // Jump to resting Button
        anim.SyncSurfaceTarget(96, 36, 18, ShareSheetTokens.GrowSpring, ArcMotionLevel.Full, jump: true);
        anim.SyncSurfaceLook(tokens.Foreground, isPanelLook: false, ArcMotionLevel.Full, jump: true);
        anim.ButtonFace.JumpRest(visible: true);
        anim.PanelFace.JumpRest(visible: false);
        anim.SentFace.JumpRest(visible: false);

        // Grow Button -> Panel (Scale swap + 4 px blur + OKLab fill mix)
        anim.SyncSurfaceTarget(384, 460, 28, ShareSheetTokens.GrowSpring, ArcMotionLevel.Full, jump: false);
        anim.SyncSurfaceLook(tokens.SurfaceRaised, isPanelLook: true, ArcMotionLevel.Full, jump: false);
        anim.TransitionFace(ShareSheetFaceKind.Button, ShareSheetFaceKind.Panel, ShareSheetFaceSwap.Scale, +1, ArcMotionLevel.Full);

        for (int i = 0; i < 6; i++) anim.Step(0.016);
        Assert.InRange(anim.Width, 140.0, 370.0);
        Assert.InRange(anim.Height, 100.0, 440.0);
        Assert.InRange(anim.Radius, 19.0, 27.9);
        Assert.InRange(anim.ShadowElevation, 0.1, 0.96);
        Assert.True(anim.PanelFace.Blur > 0.2 && anim.PanelFace.Blur < 4.0);
        Assert.True(anim.IsMorphClipActive);

        for (int i = 0; i < 80; i++) anim.Step(0.016);
        Assert.Equal(384.0, anim.Width, 1);
        Assert.Equal(460.0, anim.Height, 1);
        Assert.Equal(28.0, anim.Radius, 1);
        Assert.Equal(1.0, anim.PanelFace.Opacity, 2);
        Assert.Equal(0.0, anim.PanelFace.Blur, 2);

        // Slide swap Panel -> Sent (+32 px slide)
        anim.TransitionFace(ShareSheetFaceKind.Panel, ShareSheetFaceKind.Sent, ShareSheetFaceSwap.Slide, +1, ArcMotionLevel.Full);
        Assert.Equal(32.0, anim.SentFace.ShiftX, 2);
        anim.Step(0.064);
        Assert.InRange(anim.SentFace.ShiftX, 0.5, 31.5);
        Assert.True(anim.PanelFace.ShiftX < 0.0);

        // Access list accordion & chevron 180° rotation
        anim.SetAccessListOpen(true, 168.0, ArcMotionLevel.Full, animate: true);
        for (int i = 0; i < 4; i++) anim.Step(0.016);
        Assert.InRange(anim.AccessListHeight, 20.0, 165.0);
        Assert.InRange(anim.ChevronDegrees, 20.0, 179.0);
        for (int i = 0; i < 50; i++) anim.Step(0.016);
        Assert.Equal(168.0, anim.AccessListHeight, 1);
        Assert.Equal(180.0, anim.ChevronDegrees, 1);

        // Stiff-spring shake on empty Send (-280 px/s)
        anim.TriggerShake(ArcMotionLevel.Full);
        anim.Step(0.032);
        Assert.InRange(anim.ShakeX, -4.5, -2.0);

        // Avatar flight from person tile to chip
        anim.StartFlight(s_officialPeople[0], new Point(50, 300), 40, new Point(30, 240), 24);
        Assert.Single(anim.Flights);
        for (int i = 0; i < 6; i++) anim.Step(0.016);
        var f = anim.Flights[s_officialPeople[0].Id];
        Assert.InRange(f.CurrentSize, 24.5f, 39.5f);
        for (int i = 0; i < 60; i++) anim.Step(0.016);
        Assert.Empty(anim.Flights);

        // Rolling send count
        anim.RollSendCount(1, ArcMotionLevel.Full, animate: false);
        anim.RollSendCount(2, ArcMotionLevel.Full, animate: true);
        Assert.True(anim.RollActive);
        anim.Step(0.032);
        Assert.InRange(anim.RollProgress, 0.05, 0.98);

        // Bottom sheet rubber-band upward drag resistance
        Assert.Equal(60.0, ShareSheetAnimator.ApplySheetDragResistance(60.0), 4);
        Assert.InRange(ShareSheetAnimator.ApplySheetDragResistance(-25.0), -4.0, -1.5);
        Assert.Equal(-4.0, ShareSheetAnimator.ApplySheetDragResistance(-500.0), 4);
    }

    // The headless host has no desktop dispatcher. Keep channel and send continuations on the
    // thread that advances the clock, so callbacks cannot race each other or host disposal.
    private sealed class TestUiContext : SynchronizationContext, IDisposable
    {
        private readonly SynchronizationContext? _previous = Current;
        private readonly BlockingCollection<Action> _work = new();

        public TestUiContext() => SetSynchronizationContext(this);

        public override void Post(SendOrPostCallback callback, object? state)
            => _work.Add(() => callback(state));

        public void RunUntil(Func<bool> completed)
        {
            while (!completed())
            {
                Assert.True(_work.TryTake(out var next, TimeSpan.FromSeconds(5)), "Timed out waiting for ShareSheet.");
                next();
            }
        }

        public void Dispose()
        {
            SetSynchronizationContext(_previous);
            _work.Dispose();
        }
    }

    [Fact]
    public void ShareSheet_FullInteractiveLifecycle_ZeroDomRebuilds_AsyncHandlers_Undo_OutsideClick()
    {
        using var ui = new TestUiContext();
        using var host = new SpecialTestHost(width: 960f, height: 760f);

        ShareSheet? sheet = null;
        string? copiedLink = null;
        ShareSheetAccess? copiedAccess = null;
        var sharedChannels = new List<string>();
        var sentSubmissions = new List<ShareSheetSubmission>();
        var undoneSubmissions = new List<ShareSheetSubmission>();
        bool failClipboard = false;
        bool failSend = true;
        TaskCompletionSource? sendGate = null;
        TaskCompletionSource? channelGate = null;

        var outside = new Div
        {
            Style = "position:absolute;left:16px;top:16px;width:80px;height:40px;",
            Children = [new UIText("Outside")],
        };
        outside.Attributes["data-slot"] = "outside-click-target";

        host.Mount(new Div
        {
            Class = "relative flex h-full w-full items-center justify-center bg-background",
            Children =
            [
                outside,
                new ShareSheet
                {
                    Title = "Spring offsite plan",
                    Link = "https://harbor.example/doc/spring-offsite",
                    Access = "workspace",
                    Align = ShareSheetAlign.Center,
                    AccessLevels = s_officialAccess,
                    Channels = s_officialChannels,
                    People = s_officialPeople,
                    ClipboardCopyHandler = _ => Task.FromResult(!failClipboard),
                    ChannelHandler = async (ch, ct) =>
                    {
                        var g = channelGate;
                        if (g is not null) await g.Task;
                        if (ch.Id == "chat") throw new InvalidOperationException("Chat offline");
                    },
                    SendHandler = async (sub, ct) =>
                    {
                        var g = sendGate;
                        if (g is not null) await g.Task;
                        if (failSend) throw new InvalidOperationException("Server down");
                    },
                    OnLinkCopied = (link, acc) => { copiedLink = link; copiedAccess = acc; },
                    OnChannelShared = ch => sharedChannels.Add(ch.Id),
                    OnSent = sentSubmissions.Add,
                    OnSendUndone = undoneSubmissions.Add,
                    OnReady = s => sheet = s,
                },
            ],
        });

        Assert.NotNull(sheet);
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 6, $"Expected persistent surface + avatar DrawingSurfaces, got {surfacesBefore.Count}");
        Assert.Equal(ShareSheetFaceKind.Button, sheet!.CurrentFace);
        Assert.Equal("workspace", sheet.ChosenAccess?.Value);

        // 1. Open panel and verify morph runs with ZERO DOM rebuilds across animation frames
        host.Click(host.FindBySlot("arc-share-sheet-trigger")!);
        Assert.Equal(ShareSheetFaceKind.Panel, sheet.CurrentFace);

        var surfacesOpenStart = host.FindAll(static e => e is DrawingSurfaceElement);
        host.AdvanceClock(64);
        var midSize = sheet.CurrentSurfaceSize;
        Assert.True(midSize.Width > 120f && midSize.Width < 384f, $"Expected mid-morph width, got {midSize.Width}");
        AssertSameElements(surfacesOpenStart, host.FindAll(static e => e is DrawingSurfaceElement));

        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.InRange(sheet.CurrentSurfaceSize.Width, 383f, 385f);
        Assert.InRange(sheet.CurrentSurfaceRadius, 27.5, 28.5);
        AssertSameElements(surfacesOpenStart, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Copy link -> green Copied state, raises OnLinkCopied, resets after 1800 ms
        host.Click(host.FindBySlot("arc-share-sheet-copy")!);
        Assert.Equal("https://harbor.example/doc/spring-offsite", copiedLink);
        Assert.Equal("workspace", copiedAccess?.Value);
        Assert.Equal(ShareSheetCopyState.Copied, sheet.CurrentCopyState);
        Assert.Equal("Link copied to the clipboard", sheet.LastAnnouncement);
        host.AdvanceClock(1900);
        Assert.Equal(ShareSheetCopyState.Idle, sheet.CurrentCopyState);

        // Clipboard failure -> Retry state
        failClipboard = true;
        host.Click(host.FindBySlot("arc-share-sheet-copy")!);
        Assert.Equal(ShareSheetCopyState.Failed, sheet.CurrentCopyState);
        Assert.Equal("The link could not be copied", sheet.LastAnnouncement);
        host.AdvanceClock(1900);
        failClipboard = false;

        // 3. Access accordion: open -> chevron rotates to 180°, Escape closes list first, then select "public"
        host.Click(host.FindBySlot("arc-share-sheet-access-row")!);
        for (int i = 0; i < 35; i++) host.AdvanceClock(16);
        Assert.True(sheet.CurrentAccessListHeight > 100.0);
        Assert.InRange(sheet.CurrentChevronDegrees, 175.0, 185.0);

        // Escape closes access list, keeping panel open!
        host.KeyDown(host.FindAllBySlot("arc-share-sheet-access")[0], PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 35; i++) host.AdvanceClock(16);
        Assert.Equal(ShareSheetFaceKind.Panel, sheet.CurrentFace);
        Assert.InRange(sheet.CurrentAccessListHeight, 0.0, 1.0);

        // Re-open access list and choose Public link
        host.Click(host.FindBySlot("arc-share-sheet-access-row")!);
        for (int i = 0; i < 35; i++) host.AdvanceClock(16);
        var accessOptions = host.FindAllBySlot("arc-share-sheet-access");
        Assert.Equal(3, accessOptions.Count);
        host.Click(accessOptions[2]);
        for (int i = 0; i < 35; i++) host.AdvanceClock(16);
        Assert.Equal("public", sheet.ChosenAccess?.Value);

        // 4. Channels: concurrent async pending -> Done (Email) & Failed (Chat), auto-reset after 2000 ms
        channelGate = new TaskCompletionSource();
        var channelBtns = host.FindAllBySlot("arc-share-sheet-channel");
        Assert.Equal(3, channelBtns.Count);
        host.Click(channelBtns[0]); // Email
        host.Click(channelBtns[1]); // Chat
        Assert.Equal(ShareSheetChannelState.Pending, sheet.GetChannelState("email"));
        Assert.Equal(ShareSheetChannelState.Pending, sheet.GetChannelState("chat"));
        host.AdvanceClock(64); // Spinner rotates
        channelGate.SetResult();
        ui.RunUntil(() => sheet.GetChannelState("email") != ShareSheetChannelState.Pending
            && sheet.GetChannelState("chat") != ShareSheetChannelState.Pending);
        host.Frame();
        Assert.Equal(ShareSheetChannelState.Done, sheet.GetChannelState("email"));
        Assert.Equal(ShareSheetChannelState.Failed, sheet.GetChannelState("chat"));
        Assert.Single(sharedChannels, "email");
        host.AdvanceClock(2100);
        Assert.Equal(ShareSheetChannelState.Idle, sheet.GetChannelState("email"));
        Assert.Equal(ShareSheetChannelState.Idle, sheet.GetChannelState("chat"));

        // 5. Send with nobody picked -> stiff-spring shake + announcement, stays on Panel
        host.Click(host.FindBySlot("arc-share-sheet-send")!);
        host.AdvanceClock(32);
        Assert.True(Math.Abs(sheet.CurrentShakeX) > 1.0, $"Expected recipients shake, got {sheet.CurrentShakeX}");
        Assert.Equal("Add at least one person first", sheet.LastAnnouncement);
        Assert.Equal(ShareSheetFaceKind.Panel, sheet.CurrentFace);

        // 6. Pick two people -> avatar flight + chips + remove chip
        var personBtns = host.FindAllBySlot("arc-share-sheet-person");
        Assert.Equal(5, personBtns.Count);
        host.Click(personBtns[0]); // Lena
        Assert.Single(sheet.SelectedPeople);
        Assert.Equal("Added Lena Okoro", sheet.LastAnnouncement);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(0, sheet.ActiveFlightCount);

        host.Click(personBtns[2]); // Priya
        Assert.Equal(2, sheet.SelectedPeople.Count);
        Assert.Equal(2, host.FindAllBySlot("arc-share-sheet-chip").Count);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);

        // Remove first chip via Remove button
        host.Click(host.FindAllBySlot("arc-share-sheet-chip-remove")[0]);
        Assert.Single(sheet.SelectedPeople);
        Assert.Equal("priya", sheet.SelectedPeople[0].Id);
        Assert.Equal("Removed Lena Okoro", sheet.LastAnnouncement);

        // Pick Tobias so we have 2 people (Priya & Tobias)
        host.Click(host.FindAllBySlot("arc-share-sheet-person")[1]);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(2, sheet.SelectedPeople.Count);

        // 7. Async Send fails first -> stays open, keeps people, displays error line
        sendGate = new TaskCompletionSource();
        failSend = true;
        host.Click(host.FindBySlot("arc-share-sheet-send")!);
        Assert.True(sheet.IsSending);
        host.AdvanceClock(64);
        sendGate.SetResult();
        ui.RunUntil(() => !sheet.IsSending);
        host.Frame();
        Assert.False(sheet.IsSending);
        Assert.Equal(ShareSheetFaceKind.Panel, sheet.CurrentFace);
        Assert.NotNull(host.FindBySlot("arc-share-sheet-error"));
        Assert.Empty(sentSubmissions);

        // 8. Retry Send succeeds -> slides to 304 px Sent confirmation face -> Undo -> Send again -> Done folds & clears picks
        sendGate = new TaskCompletionSource();
        failSend = false;
        host.Click(host.FindBySlot("arc-share-sheet-send")!);
        Assert.True(sheet.IsSending);
        sendGate.SetResult();
        ui.RunUntil(() => !sheet.IsSending);
        host.Frame();
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);

        Assert.Equal(ShareSheetFaceKind.Sent, sheet.CurrentFace);
        Assert.Single(sentSubmissions);
        Assert.InRange(sheet.CurrentSurfaceSize.Width, 303f, 305f);
        Assert.InRange(sheet.CurrentSurfaceRadius, 25.5, 26.5);
        Assert.Equal("Shared with Priya and Tobias", sheet.LastAnnouncement);

        // Undo returns to Panel keeping both people
        host.Click(host.FindBySlot("arc-share-sheet-undo")!);
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(ShareSheetFaceKind.Panel, sheet.CurrentFace);
        Assert.Single(undoneSubmissions);
        Assert.Equal(2, sheet.SelectedPeople.Count);

        // Send again & click Done -> folds back to Button and clears picks
        sendGate = null;
        host.Click(host.FindBySlot("arc-share-sheet-send")!);
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(ShareSheetFaceKind.Sent, sheet.CurrentFace);
        host.Click(host.FindBySlot("arc-share-sheet-done")!);
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(ShareSheetFaceKind.Button, sheet.CurrentFace);
        Assert.Empty(sheet.SelectedPeople);

        // 9. Outside click dismisses floating panel
        host.Click(host.FindBySlot("arc-share-sheet-trigger")!);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(ShareSheetFaceKind.Panel, sheet.CurrentFace);
        host.Click(host.FindBySlot("outside-click-target")!);
        Assert.Equal(ShareSheetFaceKind.Button, sheet.CurrentFace);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ShareSheet_BottomSheetOnNarrowViewport_SupportsGrabberDragAndDismiss()
    {
        // Phone viewport (420 px <= 520 px breakpoint) -> opens as bottom sheet with scrim & grabber
        using (var host = new SpecialTestHost(width: 420f, height: 740f))
        {
            ShareSheet? sheet = null;
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background",
                Children = [new ShareSheet { SheetOnPhones = true, OnReady = s => sheet = s }],
            });

            sheet!.Open();
            host.Frame();
            Assert.True(sheet.IsBottomSheetMode);
            for (int i = 0; i < 70; i++) host.AdvanceClock(16);
            Assert.InRange(sheet.CurrentSheetOffsetY, -1.0, 1.0);

            // Short drag down (40 px < 120 px) settles back to 0
            var grabber = host.FindBySlot("arc-share-sheet-grabber")!;
            var gr = grabber.GetBoundingClientRect();
            host.PointerDown(gr.Center);
            host.AdvanceClock(100);
            host.PointerMove(new Point(gr.Center.X, gr.Center.Y + 40f));
            Assert.InRange(sheet.CurrentSheetOffsetY, 38.0, 42.0);
            host.PointerUp(new Point(gr.Center.X, gr.Center.Y + 40f));
            for (int i = 0; i < 65; i++) host.AdvanceClock(16);
            Assert.True(sheet.IsCurrentlyOpen);
            Assert.InRange(sheet.CurrentSheetOffsetY, -1.0, 1.0);

            // Long drag down (150 px > 120 px) dismisses bottom sheet
            host.PointerDown(gr.Center);
            host.AdvanceClock(100);
            host.PointerMove(new Point(gr.Center.X, gr.Center.Y + 150f));
            host.PointerUp(new Point(gr.Center.X, gr.Center.Y + 150f));
            for (int i = 0; i < 40; i++) host.AdvanceClock(16);
            Assert.False(sheet.IsCurrentlyOpen);
            Assert.Empty(host.Diagnostics);
        }

        // SheetOnPhones = false stays floating even at 420 px
        using (var host = new SpecialTestHost(width: 420f, height: 740f))
        {
            ShareSheet? sheet = null;
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background",
                Children = [new ShareSheet { SheetOnPhones = false, OnReady = s => sheet = s }],
            });

            sheet!.Open();
            host.Frame();
            Assert.False(sheet.IsBottomSheetMode);
            Assert.Equal(ShareSheetFaceKind.Panel, sheet.CurrentFace);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ShareSheet_ReducedAndOffMotion_ComplyWithMotionPolicy()
    {
        // Reduced motion: no blur, no scale, no slide, no shake, no avatar flight
        using (var host = new SpecialTestHost(width: 720f, height: 640f))
        {
            ShareSheet? sheet = null;
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center",
                Children = [new ShareSheet { MotionLevel = ArcMotionLevel.Reduced, OnReady = s => sheet = s }],
            });

            sheet!.Open();
            host.Frame();
            host.AdvanceClock(48);
            var panelFace = sheet.FaceSnapshot(ShareSheetFaceKind.Panel);
            Assert.Equal(0.0, panelFace.Blur, 3);
            Assert.Equal(1.0, panelFace.Scale, 3);
            Assert.Equal(0.0, panelFace.ShiftX, 3);

            // Empty send does not shake under Reduced motion
            host.Click(host.FindBySlot("arc-share-sheet-send")!);
            host.AdvanceClock(32);
            Assert.Equal(0.0, sheet.CurrentShakeX, 3);

            // Picking does not launch an avatar flight under Reduced motion
            host.Click(host.FindAllBySlot("arc-share-sheet-person")[0]);
            Assert.Equal(0, sheet.ActiveFlightCount);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion: jumps immediately to final panel size, radius, and full opacity
        using (var host = new SpecialTestHost(width: 720f, height: 640f))
        {
            ShareSheet? sheet = null;
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center",
                Children = [new ShareSheet { MotionLevel = ArcMotionLevel.Off, OnReady = s => sheet = s }],
            });

            sheet!.Open();
            host.Frame();
            Assert.Equal(384.0, sheet.CurrentSurfaceSize.Width, 1);
            Assert.Equal(28.0, sheet.CurrentSurfaceRadius, 1);
            Assert.Equal(1.0, sheet.FaceSnapshot(ShareSheetFaceKind.Panel).Opacity, 3);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ShareSheet_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: closed Share trigger pill (left) + open ShareSheet panel (right)
        ShareSheet? openSheet = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "ShareSheet_default.png"),
            width: 820f,
            height: 540f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background",
                Style = "padding: 40px 32px; gap: 64px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "padding-top: 180px; gap: 10px; width: 180px;",
                        Children =
                        [
                            new ShareSheet
                            {
                                Title = "Spring offsite plan",
                                Link = "https://harbor.example/doc/spring-offsite",
                                Access = "workspace",
                                Align = ShareSheetAlign.Center,
                                AccessLevels = s_officialAccess,
                                Channels = s_officialChannels,
                                People = s_officialPeople,
                                CloseOnOutsideClick = false,
                            },
                            new UIText("Resting Share pill") { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-start justify-start",
                        Style = "width: 400px;",
                        Children =
                        [
                            new ShareSheet
                            {
                                Title = "Spring offsite plan",
                                Link = "https://harbor.example/doc/spring-offsite",
                                Access = "workspace",
                                Align = ShareSheetAlign.Start,
                                AccessLevels = s_officialAccess,
                                Channels = s_officialChannels,
                                People = s_officialPeople,
                                CloseOnOutsideClick = false,
                                OnReady = s => openSheet = s,
                            },
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                openSheet!.Open();
                runFrame();
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 2. Interactive Light state: Left panel with green "Copied" pill, expanded access list, 2 picked people (accent rings, check badges, chips) & active "Send to 2 people"; Right panel showing Sent confirmation card!
        ShareSheet? activeSheet = null;
        ShareSheet? sentSheet = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "ShareSheet_interactive.png"),
            width: 880f,
            height: 680f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background",
                Style = "padding: 36px 28px; gap: 48px;",
                Children =
                [
                    new Div
                    {
                        Style = "width: 396px;",
                        Children =
                        [
                            new ShareSheet
                            {
                                Title = "Spring offsite plan",
                                Link = "https://harbor.example/doc/spring-offsite",
                                Access = "workspace",
                                Align = ShareSheetAlign.Start,
                                AccessLevels = s_officialAccess,
                                Channels = s_officialChannels,
                                People = s_officialPeople,
                                CloseOnOutsideClick = false,
                                OnReady = s => activeSheet = s,
                            },
                        ],
                    },
                    new Div
                    {
                        Style = "width: 320px; padding-top: 120px;",
                        Children =
                        [
                            new ShareSheet
                            {
                                Title = "Spring offsite plan",
                                Link = "https://harbor.example/doc/spring-offsite",
                                Access = "workspace",
                                Align = ShareSheetAlign.Start,
                                AccessLevels = s_officialAccess,
                                Channels = s_officialChannels,
                                People = s_officialPeople,
                                CloseOnOutsideClick = false,
                                OnReady = s => sentSheet = s,
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                activeSheet!.Open();
                sentSheet!.Open();
                runFrame();
                for (int i = 0; i < 40; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                // Left sheet: expand access list, pick Lena & Priya, click Copy for green "Copied" pill!
                activeSheet.SetAccessListOpen(true);
                activeSheet.Pick(s_officialPeople[0]);
                activeSheet.Pick(s_officialPeople[2]);
                runFrame();
                for (int i = 0; i < 45; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                var allSheets = FindAllBySlot(root.RootElement, "arc-share-sheet");
                var leftCopy = FindAllBySlot(allSheets[0], "arc-share-sheet-copy")[0];
                DispatchClick(root, leftCopy.GetBoundingClientRect().Center, 1600);
                runFrame();

                // Right sheet: pick 3 people and send -> Sent confirmation face with 3 overlapping OKLCH avatars + green check badge!
                sentSheet.Pick(s_officialPeople[0]);
                sentSheet.Pick(s_officialPeople[1]);
                sentSheet.Pick(s_officialPeople[3]);
                runFrame();
                for (int i = 0; i < 35; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                var rightSend = FindAllBySlot(allSheets[1], "arc-share-sheet-send")[0];
                DispatchClick(root, rightSend.GetBoundingClientRect().Center, 2200);
                runFrame();
                for (int i = 0; i < 45; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }
            });

        // 3. Dark theme state: Open dark ShareSheet with picked people & green "Copied" pill (left) + dark Sent confirmation (right)
        ShareSheet? darkOpen = null;
        ShareSheet? darkSent = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "ShareSheet_dark.png"),
            width: 880f,
            height: 560f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background",
                Style = "padding: 36px 28px; gap: 48px;",
                Children =
                [
                    new Div
                    {
                        Style = "width: 396px;",
                        Children =
                        [
                            new ShareSheet
                            {
                                Title = "Spring offsite plan",
                                Link = "https://harbor.example/doc/spring-offsite",
                                Access = "workspace",
                                Align = ShareSheetAlign.Start,
                                AccessLevels = s_officialAccess,
                                Channels = s_officialChannels,
                                People = s_officialPeople,
                                CloseOnOutsideClick = false,
                                OnReady = s => darkOpen = s,
                            },
                        ],
                    },
                    new Div
                    {
                        Style = "width: 320px; padding-top: 100px;",
                        Children =
                        [
                            new ShareSheet
                            {
                                Title = "Spring offsite plan",
                                Link = "https://harbor.example/doc/spring-offsite",
                                Access = "public",
                                Align = ShareSheetAlign.Start,
                                AccessLevels = s_officialAccess,
                                Channels = s_officialChannels,
                                People = s_officialPeople,
                                CloseOnOutsideClick = false,
                                OnReady = s => darkSent = s,
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                darkOpen!.Open();
                darkSent!.Open();
                runFrame();
                for (int i = 0; i < 40; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                darkOpen.Pick(s_officialPeople[1]);
                darkOpen.Pick(s_officialPeople[4]);
                darkSent.Pick(s_officialPeople[0]);
                darkSent.Pick(s_officialPeople[2]);
                runFrame();
                for (int i = 0; i < 45; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                var allSheets = FindAllBySlot(root.RootElement, "arc-share-sheet");
                var leftCopy = FindAllBySlot(allSheets[0], "arc-share-sheet-copy")[0];
                DispatchClick(root, leftCopy.GetBoundingClientRect().Center, 1600);
                runFrame();

                var rightSend = FindAllBySlot(allSheets[1], "arc-share-sheet-send")[0];
                DispatchClick(root, rightSend.GetBoundingClientRect().Center, 1800);
                runFrame();
                for (int i = 0; i < 45; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ShareSheet_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ShareSheet_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ShareSheet_dark.png")));
    }

    private static void DispatchClick(UIRoot root, Point pt, double timeMs)
    {
        var t = TimeSpan.FromMilliseconds(timeMs);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
    }

    private static void AssertSameElements(IReadOnlyList<Element> expected, IReadOnlyList<Element> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (int i = 0; i < expected.Count; i++)
        {
            Assert.Same(expected[i], actual[i]);
        }
    }

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

        const float scale = 2f;
        var textEngine = CreateShotTextEngine();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), scale);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        var diagnostics = new List<UIDiagnostic>();
        root.Diagnostic += diagnostics.Add;
        ArcTheme.Attach(root);

        void RunFrames()
        {
            for (int i = 0; i < 20; i++)
            {
                root.RunFrame();
                if (!root.NeedsFrame) return;
            }
        }

        try
        {
            root.Mount(rootNode);
            RunFrames();
            interact?.Invoke(root, clock, RunFrames);
            RunFrames();

            var px = PixelSize.FromSize(pipeline.Viewport, scale);
            using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale);
            target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background));
            File.WriteAllBytes(outputPath, AwAUI.Imaging.PngCodec.Encode(target.Bitmap));
            Assert.Empty(diagnostics);
        }
        finally
        {
            root.Unmount();
        }
    }

    private static TextEngine CreateShotTextEngine()
    {
        string[] candidates =
        [
            "/System/Library/Fonts/SFNS.ttf",
            "/System/Library/Fonts/Helvetica.ttc",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        foreach (string path in candidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                var fc = new FontCollection();
                fc.Register(File.ReadAllBytes(path));
                if (fc.FamilyNames.Count > 0)
                {
                    string[] families = [.. fc.FamilyNames];
                    fc.SetGenericFamily("sans-serif", families);
                    fc.SetGenericFamily("system-ui", families);
                    fc.SetGenericFamily("ui-sans-serif", families);
                    fc.SetGenericFamily("monospace", families);
                    return new DefaultTextEngine(fc, defaultFontFamilies: families);
                }
            }
            catch
            {
                // Fall back to next candidate
            }
        }
        return new TestTextEngine();
    }

    private static List<Element> FindAllBySlot(Element root, string slot)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                result.Add(e);
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return result;
    }
}
