using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity verification suite for <see cref="SwipeActions"/> and <see cref="SwipeActionsRow"/> covering:
/// TKCode.Arc layer geometry &amp; reveal math, 0.55 rubber-band stretch, 8 px directional drag locking with
/// vertical scroll pass-through, full-swipe threshold + 20 px hysteresis + Morph cover stretch,
/// velocity-preserving spring settle &amp; collapse/fade/restore lifecycle, SwipeActionsGroup single-open coordination,
/// accessible More actions menu &amp; Escape/outside dismissal, zero per-frame DOM rebuilds,
/// official ArcGallery demo registration, and 2x Retina real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class SwipeActionsFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static SwipeActionsFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void LayerMath_RubberBand_Hysteresis_AndReleasePhysics_MatchTkCodeArc1To1()
    {
        // 1. Proportional trailing layers at resting open width (2 actions × 76px = 152px) on 400px row
        var inner = SwipeActionsMath.ComputeLayer(SwipeActionSide.Trailing, rank: 0, count: 2, offset: -152, coverRank: null, cover: 0, width: 400, height: 64);
        var outer = SwipeActionsMath.ComputeLayer(SwipeActionSide.Trailing, rank: 1, count: 2, offset: -152, coverRank: null, cover: 0, width: 400, height: 64);
        Assert.Equal(152f, inner.Fill.Width, 3);
        Assert.Equal(248f, inner.Fill.X, 3);
        Assert.Equal(76f, outer.Fill.Width, 3);
        Assert.Equal(324f, outer.Fill.X, 3);
        Assert.Equal(286.0, inner.GlyphCenter, 3); // 248 + 38
        Assert.Equal(362.0, outer.GlyphCenter, 3); // 324 + 38
        Assert.Equal(1.0, inner.IconReveal, 6);
        Assert.Equal(1.0, inner.LabelReveal, 6);

        // 2. Partial reveal: at share = 38px (50% of 76px), icon is partially revealed while label is still hidden
        var partial = SwipeActionsMath.ComputeLayer(SwipeActionSide.Trailing, rank: 0, count: 2, offset: -76, coverRank: null, cover: 0, width: 400, height: 64);
        Assert.InRange(partial.IconReveal, 0.40, 0.50);
        Assert.Equal(0.0, partial.LabelReveal, 6);

        // 3. Full-swipe cover stretch (cover = 1 on outer rank 1): outer layer fills entire revealed width (240px), inner fades out
        var coveredOuter = SwipeActionsMath.ComputeLayer(SwipeActionSide.Trailing, rank: 1, count: 2, offset: -240, coverRank: 1, cover: 1.0, width: 400, height: 64);
        var coveredInner = SwipeActionsMath.ComputeLayer(SwipeActionSide.Trailing, rank: 0, count: 2, offset: -240, coverRank: 1, cover: 1.0, width: 400, height: 64);
        Assert.Equal(240f, coveredOuter.Fill.Width, 3);
        Assert.Equal(160f, coveredOuter.Fill.X, 3);
        Assert.Equal(198.0, coveredOuter.GlyphCenter, 3); // hugs content edge: 160 + 76/2
        Assert.Equal(1.0, coveredOuter.IconReveal, 6);
        Assert.Equal(0.0, coveredInner.IconReveal, 6);
        Assert.Equal(0.0, coveredInner.LabelReveal, 6);

        // 4. Full-swipe threshold: max(152 + 48 = 200, 400 * 0.56 = 224) = 224
        double threshold = SwipeActionsMath.FullSwipeThreshold(152, 400);
        Assert.Equal(224.0, threshold, 6);

        // 5. Arming hysteresis (20px): arms past 224, stays armed at 210 (> 204), disarms at 200 (< 204)
        Assert.False(SwipeActionsMath.EvaluateArm(-220, false, 1, 2, 400, fullSwipeEnabled: true));
        Assert.True(SwipeActionsMath.EvaluateArm(-225, false, 1, 2, 400, fullSwipeEnabled: true));
        Assert.True(SwipeActionsMath.EvaluateArm(-210, true, 1, 2, 400, fullSwipeEnabled: true));
        Assert.False(SwipeActionsMath.EvaluateArm(-200, true, 1, 2, 400, fullSwipeEnabled: true));

        // 6. Rubber-band resistance when fullSwipe is disabled: raw -252 past -152 compresses below -252
        double clampedNoFull = SwipeActionsMath.ConstrainOffset(-252, 1, 2, 400, fullSwipeEnabled: false);
        Assert.True(clampedNoFull < -152.0 && clampedNoFull > -210.0, $"Expected rubber-band stretch between -210 and -152, got {clampedNoFull:F2}");

        // 7. Release decision: armed + gentle release commits outermost trailing action (index 1); fast flick back cancels commit
        var commitDecision = SwipeActionsMath.ResolveRelease(-230, -50, armed: true, 1, 2, 400, fullSwipeEnabled: true);
        Assert.True(commitDecision.Commit);
        Assert.Equal(SwipeActionSide.Trailing, commitDecision.Side);
        Assert.Equal(1, commitDecision.ActionIndex);

        var cancelDecision = SwipeActionsMath.ResolveRelease(-230, +1200, armed: true, 1, 2, 400, fullSwipeEnabled: true);
        Assert.False(cancelDecision.Commit);

        // 8. Home launch velocity cap (12x distance): heading home from -100 with +5000px/s clamps to +1200px/s
        Assert.Equal(1200.0, SwipeActionsMath.ClampLaunchVelocity(-100.0, 0.0, 5000.0), 6);
    }

    [Fact]
    public void DirectionalDragLock_RejectsVerticalScroll_AndTracksHorizontalWithoutSlopJump()
    {
        using var host = new ArcTestHost(width: 440f, height: 240f);
        var row = new SwipeActionsRow
        {
            Label = "Release notes",
            LeadingActions = [new("unread", "Unread", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true }],
            TrailingActions =
            [
                new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
                new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
            ],
            Content = new UIText("Write the release notes"),
        };
        host.Mount(row);

        var hostEl = host.FindBySlot("arc-swipe-row-content")!;
        var box = hostEl.GetBoundingClientRect();
        float cx = box.X + box.Width * 0.6f;
        float cy = box.Y + box.Height * 0.5f;

        // 1. Vertical drag (dy = 22, dx = 3) crosses 8px slop vertically -> rejected! Row stays closed at 0.
        host.PointerDown(new Point(cx, cy));
        host.PointerMove(new Point(cx + 3f, cy + 22f));
        host.PointerUp(new Point(cx + 3f, cy + 22f));
        Assert.False(row.IsDragging);
        Assert.Equal(0.0, row.CurrentOffset, 3);
        Assert.Equal(SwipeActionSide.None, row.CurrentOpenSide);

        // 2. Horizontal drag left past slop (8px) to -140px -> zero per-frame DOM rebuilds!
        int buildsBeforeDrag = row.BuildCount;
        host.PointerDown(new Point(cx, cy));
        host.PointerMove(new Point(cx - 4f, cy)); // still inside 8px slop
        Assert.Equal(0.0, row.CurrentOffset, 3);

        host.PointerMove(new Point(cx - 12f, cy)); // crosses 8px slop: base captured so offset starts cleanly at 0 (no jump)
        Assert.True(row.IsDragging);
        Assert.Equal(0.0, row.CurrentOffset, 3);

        host.PointerMove(new Point(cx - 120f, cy)); // moved 108px past lock point -> offset = -108
        Assert.Equal(-108.0, row.CurrentOffset, 1);

        host.PointerUp(new Point(cx - 120f, cy));
        Assert.Equal(SwipeActionSide.Trailing, row.CurrentOpenSide);

        // Advance spring settle frames -> settles smoothly to -152px with ZERO DOM rebuilds!
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(-152.0, row.CurrentOffset, 1);
        Assert.Equal(buildsBeforeDrag, row.BuildCount);
    }

    [Fact]
    public void FullSwipeCommit_CollapseFadeDeferredCallback_And1400msAutoRestore_WorkWithZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 400f, height: 220f);
        SwipeAction? invoked = null;
        var row = new SwipeActionsRow
        {
            Label = "Contract draft",
            DeferInvokeUntilCollapsed = true,
            TrailingActions =
            [
                new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
                new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
            ],
            Content = new UIText("Contract draft for Fernhill"),
            OnActionInvoked = act => invoked = act,
        };
        host.Mount(row);

        var hostEl = host.FindBySlot("arc-swipe-row-content")!;
        var box = hostEl.GetBoundingClientRect();
        float startX = box.X + box.Width - 36f;
        float cy = box.Y + box.Height * 0.5f;
        int buildsBefore = row.BuildCount;

        // Drag left past full-swipe threshold (224px on 400px row)
        host.PointerDown(new Point(startX, cy));
        host.PointerMove(new Point(startX - 10f, cy));   // lock horizontal
        host.PointerMove(new Point(startX - 260f, cy));  // offset = -250 -> armed!
        Assert.True(row.IsFullSwipeArmed);

        // Step a few frames so Morph cover spring expands toward 1.0
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.True(row.CoverProgress > 0.7, $"Expected cover stretch > 0.7, got {row.CoverProgress:F3}");

        // Release -> commits outermost trailing action ("delete"), starts slide + 120ms collapse + 340ms fade
        host.PointerUp(new Point(startX - 260f, cy));
        Assert.True(row.IsLeaving);
        Assert.Null(invoked); // Deferred until collapse + fade finish!

        // Mid-collapse (~240ms): presence is actively collapsing, callback still pending
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.True(row.Presence < 0.95, $"Expected presence collapsing, got {row.Presence:F3}");

        // Finish collapse & fade (~600ms more) -> deferred callback fires with "delete"!
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.NotNull(invoked);
        Assert.Equal("delete", invoked!.Id);
        Assert.True(row.Presence < 0.05);
        Assert.True(row.FadeOpacity < 0.05);

        // Because this standalone row was NOT removed from the tree, after 1400ms RestoreDelay it auto-restores!
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);
        Assert.False(row.IsLeaving);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, row.Presence, 2);
        Assert.Equal(1.0, row.FadeOpacity, 2);
        Assert.Equal(0.0, row.CurrentOffset, 1);

        // Entire drag -> arm -> cover stretch -> commit -> collapse -> fade -> auto-restore ran with ZERO DOM rebuilds!
        Assert.Equal(buildsBefore, row.BuildCount);
    }

    [Fact]
    public void SwipeActionsGroup_CoordinatesSiblings_OutsideClick_Escape_AndMoreMenu()
    {
        using var host = new ArcTestHost(width: 480f, height: 360f);
        var invoked = new List<(string RowId, string ActionId)>();

        var list = new SwipeActions
        {
            Label = "Inbox",
            MoreButtonOpensMenu = true,
            LeadingActions = [new("unread", "Unread", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true }],
            TrailingActions =
            [
                new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
                new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
            ],
            Items =
            [
                new("m1", "First message", new UIText("First message")),
                new("m2", "Second message", new UIText("Second message")),
            ],
            OnActionInvoked = (id, act) => invoked.Add((id, act.Id)),
        };

        var outsideBtn = new Button { Children = [new UIText("Outside")] };
        host.Mount(new Div
        {
            Class = "flex flex-col gap-6 p-4",
            Children = [list, outsideBtn],
        });

        var contents = host.FindAllBySlot("arc-swipe-row-content");
        Assert.Equal(2, contents.Count);

        // Swipe row 1 open to trailing
        var b0 = contents[0].GetBoundingClientRect();
        host.PointerDown(new Point(b0.X + b0.Width - 40f, b0.Y + b0.Height * 0.5f));
        host.PointerMove(new Point(b0.X + b0.Width - 52f, b0.Y + b0.Height * 0.5f));
        host.PointerMove(new Point(b0.X + b0.Width - 190f, b0.Y + b0.Height * 0.5f));
        host.PointerUp(new Point(b0.X + b0.Width - 190f, b0.Y + b0.Height * 0.5f));
        Assert.Equal("m1", host.FindBySlot("arc-swipe-actions")?.GetAttribute("data-open-row"));

        // Swipe row 2 open -> automatically closes sibling row 1!
        var b1 = contents[1].GetBoundingClientRect();
        host.PointerDown(new Point(b1.X + b1.Width - 40f, b1.Y + b1.Height * 0.5f));
        host.PointerMove(new Point(b1.X + b1.Width - 52f, b1.Y + b1.Height * 0.5f));
        host.PointerMove(new Point(b1.X + b1.Width - 190f, b1.Y + b1.Height * 0.5f));
        host.PointerUp(new Point(b1.X + b1.Width - 190f, b1.Y + b1.Height * 0.5f));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal("m2", host.FindBySlot("arc-swipe-actions")?.GetAttribute("data-open-row"));
        var rows = host.FindAllBySlot("arc-swipe-actions-row");
        Assert.Equal("none", rows[0].GetAttribute("data-open-side"));
        Assert.Equal("trailing", rows[1].GetAttribute("data-open-side"));

        // Escape closes open row 2
        host.KeyDown(contents[1], PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal("", host.FindBySlot("arc-swipe-actions")?.GetAttribute("data-open-row"));
        Assert.Equal("none", rows[1].GetAttribute("data-open-side"));

        // Clicking More button opens accessible More actions dropdown menu, clicking "Unread" invokes action!
        var moreBtns = host.FindAllBySlot("arc-swipe-more");
        Assert.Equal(2, moreBtns.Count);
        host.Click(moreBtns[0]);
        var menuItems = host.FindAllBySlot("arc-menu-item");
        Assert.Equal(3, menuItems.Count); // Unread, Archive, Delete
        host.Click(menuItems[0]);
        Assert.Single(invoked);
        Assert.Equal(("m1", "unread"), invoked[0]);
    }

    [Fact]
    public void GalleryDemoRegistration_ExposesAllThreeOfficialSections_AndPlayground()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "swipe-actions");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.Equal(3, spec.Examples.Count);
        Assert.Equal("Inbox", spec.Examples[0].Title);
        Assert.Equal("Rows with their own actions", spec.Examples[1].Title);
        Assert.Equal("Resting open", spec.Examples[2].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 10);

        using var host = new ArcTestHost(width: 520f, height: 480f);
        host.Mount(new SwipeActionsDemo.InboxDemo());
        Assert.Contains("4 left to triage", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("Maya Chen", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_Interactive_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: official Inbox + RestingOpen demos stacked cleanly
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 540f,
            height: 680f,
            clear: ArcThemeManager.Tokens.Background,
            node: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
                Children =
                [
                    new SwipeActionsDemo.InboxDemo(),
                    new SwipeActionsDemo.RestingOpenDemo(),
                ],
            },
            outPath: Path.Combine(ShotDir, "SwipeActions_default.png"));

        // 2. Interactive state: mid-swipe leading reveal + full-swipe armed/stretched danger + resting trailing + open More menu
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "SwipeActions_interactive.png"));

        // 3. Dark theme state: Inbox with row swiped open + RestingOpen in Dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderDarkSnapshot(Path.Combine(ShotDir, "SwipeActions_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "SwipeActions_default.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "SwipeActions_interactive.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "SwipeActions_dark.png")).Length > 2_000);
    }

    private static void RenderInteractiveSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(540f, 520f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        SwipeAction[] leading = [new("unread", "Unread", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true }];
        SwipeAction[] trailing =
        [
            new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
            new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
        ];

        var leadingRow = new SwipeActionsRow
        {
            RowId = "r1",
            Label = "Design review moved to Thursday",
            LeadingActions = leading,
            TrailingActions = trailing,
            Content = BuildCompactMail("Maya Chen", "Design review moved to Thursday", "9:41", unread: true),
        };
        var fullSwipeRow = new SwipeActionsRow
        {
            RowId = "r2",
            Label = "Contract draft for Fernhill",
            LeadingActions = leading,
            TrailingActions = trailing,
            Content = BuildCompactMail("Daniel Ortiz", "Contract draft for Fernhill", "8:15", unread: true),
        };
        var restingTrailingRow = new SwipeActionsRow
        {
            RowId = "r3",
            Label = "Survey results are in",
            DefaultOpenSide = SwipeActionSide.Trailing,
            LeadingActions = leading,
            TrailingActions = trailing,
            Content = BuildCompactMail("Priya Nair", "Survey results are in", "Yesterday", unread: false),
        };
        var menuRow = new SwipeActionsRow
        {
            RowId = "r4",
            Label = "Invoice #2041",
            MoreButtonOpensMenu = true,
            LeadingActions = leading,
            TrailingActions = trailing,
            Content = BuildCompactMail("Jonas Weber", "Invoice #2041", "Mon", unread: false),
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col items-center gap-5 bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[440px] flex-col gap-2",
                    Children =
                    [
                        new UIText("Interactive swipe physics & states") { Class = "text-[14px] font-semibold text-foreground px-1" },
                        new Div
                        {
                            Class = "relative flex w-full flex-col rounded-panel",
                            Children =
                            [
                                new Div
                                {
                                    Class = "w-full overflow-hidden rounded-panel bg-surface p-px",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex w-full flex-col mb-[-1px]",
                                            Children = [leadingRow, fullSwipeRow, restingTrailingRow, menuRow],
                                        },
                                    ],
                                },
                                new Div
                                {
                                    Class = "pointer-events-none absolute inset-0 z-30 rounded-panel border border-border",
                                },
                            ],
                        },
                    ],
                },
            ],
        });
        RunFrames(root);

        var hosts = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-swipe-row-content");
        Assert.Equal(4, hosts.Count);

        // Row 2: drag left past full-swipe threshold (-256px) and hold armed so Danger "Delete" stretches across the entire tray!
        var b1 = hosts[1].GetBoundingClientRect();
        float startX = b1.X + b1.Width - 36f;
        float cy1 = b1.Y + b1.Height * 0.5f;
        TimeSpan t = TimeSpan.FromMilliseconds(16);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, new Point(startX, cy1), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(startX - 10f, cy1), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(startX - 270f, cy1), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));

        // Row 1 & Row 3: open Leading ("Unread" accent) and Trailing ("Archive" + "Delete") after pointer down so outside-dismiss doesn't close them
        leadingRow.Open(SwipeActionSide.Leading);
        restingTrailingRow.Open(SwipeActionSide.Trailing);

        // Row 4: open More actions dropdown menu
        menuRow.OpenMenu();

        for (int i = 0; i < 36; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.True(leadingRow.CurrentOffset > 65.0, $"Expected leading row open near 76px, got {leadingRow.CurrentOffset:F1}");
        Assert.True(fullSwipeRow.IsFullSwipeArmed, "Row 2 should be armed in full-swipe stretch.");
        Assert.True(fullSwipeRow.CoverProgress > 0.9, $"Expected full cover stretch, got {fullSwipeRow.CoverProgress:F2}");
        Assert.True(menuRow.IsMoreMenuOpen, "Row 4 More menu should be open.");

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.Tokens.Background));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RenderDarkSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(540f, 760f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(new Div
        {
            Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
            Children =
            [
                new SwipeActionsDemo.InboxDemo(),
                new SwipeActionsDemo.OwnActionsDemo(),
            ],
        });
        RunFrames(root);

        // Swipe the first inbox row open to trailing so dark theme neutral/danger action fills are showcased
        var hosts = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-swipe-row-content");
        var b0 = hosts[0].GetBoundingClientRect();
        float startX = b0.X + b0.Width - 40f;
        float cy0 = b0.Y + b0.Height * 0.5f;
        TimeSpan t = TimeSpan.FromMilliseconds(16);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 3, new Point(startX, cy0), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 3, new Point(startX - 10f, cy0), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 3, new Point(startX - 165f, cy0), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 3, new Point(startX - 165f, cy0), PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 40; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.Tokens.Background));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static Node BuildCompactMail(string sender, string subject, string time, bool unread) => new Div
    {
        Class = "flex w-full items-center gap-3",
        Children =
        [
            new Avatar { Name = sender, Size = ControlSize.Medium },
            new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(sender) { Class = ArcParts.Cn("truncate text-[13px] text-foreground", unread ? "font-semibold" : "font-normal") },
                            new UIText(time) { Class = "shrink-0 text-[12px] text-muted" },
                        ],
                    },
                    new UIText(subject) { Class = "truncate text-[13px] text-secondary" },
                ],
            },
        ],
    };

    private static void RenderWithRealFonts(float width, float height, Color clear, Node node, string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(node);
        RunFrames(root);

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(clear));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RunFrames(UIRoot root)
    {
        for (int i = 0; i < 20; i++)
        {
            root.RunFrame();
            if (!root.NeedsFrame) return;
        }
    }

    private static List<Element> FindAll(Element root, Func<Element, bool> predicate)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (predicate(e)) result.Add(e);
            for (int i = e.Children.Count - 1; i >= 0; i--) stack.Push(e.Children[i]);
        }
        return result;
    }
}
