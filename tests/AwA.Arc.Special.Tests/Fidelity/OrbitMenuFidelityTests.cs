using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Input;
using AwA.Arc;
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
public sealed class OrbitMenuFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static IReadOnlyList<OrbitMenuAction> CreatePhotoActions() =>
    [
        new OrbitMenuAction { Id = "like", Label = "Like", DoneText = "Liked", Glyph = ArcIcons.Heart },
        new OrbitMenuAction { Id = "album", Label = "Add to album", DoneText = "Added to Weekend hikes", Glyph = ArcIcons.Folder },
        new OrbitMenuAction { Id = "send", Label = "Send to Theo", DoneText = "Sent", Glyph = ArcIcons.Send },
        new OrbitMenuAction { Id = "save", Label = "Download", DoneText = "Saved", Glyph = ArcIcons.Download },
        new OrbitMenuAction { Id = "delete", Label = "Delete", DoneText = "Deleted", Glyph = ArcIcons.Trash2, Tone = OrbitMenuActionTone.Danger },
    ];

    private static IReadOnlyList<OrbitMenuAction> CreateNoteActions() =>
    [
        new OrbitMenuAction { Id = "pin", Label = "Pin", DoneText = "Pinned", Glyph = ArcIcons.Pin },
        new OrbitMenuAction { Id = "duplicate", Label = "Duplicate", DoneText = "Duplicated", Glyph = ArcIcons.Copy },
        new OrbitMenuAction { Id = "delete", Label = "Delete", DoneText = "Deleted", Glyph = ArcIcons.Trash2, Tone = OrbitMenuActionTone.Danger },
    ];

    private static IReadOnlyList<OrbitMenuAction> CreateCornerActions() =>
    [
        new OrbitMenuAction { Id = "photo", Label = "Photo", DoneText = "Camera ready", Glyph = ArcIcons.Camera },
        new OrbitMenuAction { Id = "voice", Label = "Voice note", DoneText = "Recording", Glyph = ArcIcons.Mic },
        new OrbitMenuAction { Id = "note", Label = "Text note", DoneText = "New note", Glyph = ArcIcons.PenLine },
    ];

    [Fact]
    public void OrbitMenuGeometry_ArcAngles_TargetingZones_MagnetWeight_AndPillAnchor_MatchOfficialSpec()
    {
        // Default 5 actions: direction -90, spread 150 -> -165, -127.5, -90, -52.5, -15
        double[] expected = [-165.0, -127.5, -90.0, -52.5, -15.0];
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], OrbitMenuGeometry.AngleOf(i, 5, -90.0, 150.0), precision: 6);
        }

        // Single action sits on Direction
        Assert.Equal(-90.0, OrbitMenuGeometry.AngleOf(0, 1, -90.0, 150.0), precision: 6);

        // Full ring (360°): even distribution starting at Direction
        Assert.Equal(-90.0, OrbitMenuGeometry.AngleOf(0, 4, -90.0, 360.0), precision: 6);
        Assert.Equal(0.0, OrbitMenuGeometry.AngleOf(1, 4, -90.0, 360.0), precision: 6);
        Assert.Equal(90.0, OrbitMenuGeometry.AngleOf(2, 4, -90.0, 360.0), precision: 6);
        Assert.Equal(180.0, OrbitMenuGeometry.AngleOf(3, 4, -90.0, 360.0), precision: 6);

        // Dead zone (< 34px) and beyond reach (> 104 + 76 = 180px) return -1
        Assert.Equal(-1, OrbitMenuGeometry.TargetAt(new Point(0f, -33.5f), 5, 104, -90, 150, _ => true));
        Assert.Equal(2, OrbitMenuGeometry.TargetAt(new Point(0f, -34.5f), 5, 104, -90, 150, _ => true));
        Assert.Equal(2, OrbitMenuGeometry.TargetAt(new Point(0f, -179.5f), 5, 104, -90, 150, _ => true));
        Assert.Equal(-1, OrbitMenuGeometry.TargetAt(new Point(0f, -180.5f), 5, 104, -90, 150, _ => true));

        // End tolerance (30° past -15° -> +15° hits index 4, +16° returns -1)
        Point atPlus15 = Polar(100.0, 15.0);
        Point atPlus16 = Polar(100.0, 16.0);
        Assert.Equal(4, OrbitMenuGeometry.TargetAt(atPlus15, 5, 104, -90, 150, _ => true));
        Assert.Equal(-1, OrbitMenuGeometry.TargetAt(atPlus16, 5, 104, -90, 150, _ => true));

        // End tolerance (30° past -165° -> -195° hits index 0, -196° returns -1)
        Point atMinus195 = Polar(100.0, -195.0);
        Point atMinus196 = Polar(100.0, -196.0);
        Assert.Equal(0, OrbitMenuGeometry.TargetAt(atMinus195, 5, 104, -90, 150, _ => true));
        Assert.Equal(-1, OrbitMenuGeometry.TargetAt(atMinus196, 5, 104, -90, 150, _ => true));

        // Magnet quartic bell: 1 at 0, 0 at >= 88, (1 - 0.25)^2 = 0.5625 at 44
        Assert.Equal(1.0, OrbitMenuGeometry.Weight(0.0), precision: 6);
        Assert.Equal(0.5625, OrbitMenuGeometry.Weight(44.0), precision: 6);
        Assert.Equal(0.0, OrbitMenuGeometry.Weight(88.0), precision: 6);
        Assert.Equal(0.0, OrbitMenuGeometry.Weight(140.0), precision: 6);

        // Pill anchor for upward arc (-90°): sits between trigger (28 + 8 = 36) and arc inner (104 - 23 - 8 = 73) -> center at -52
        Point upAnchor = OrbitMenuGeometry.ComputePillAnchor(-Math.PI / 2.0, 100.0, 32.0, 36.0, 73.0, 135.0);
        Assert.Equal(0.0, upAnchor.X, precision: 2);
        Assert.Equal(-52.0, upAnchor.Y, precision: 2);

        // Pill anchor for rightward arc (0°): nominal width 120 does not fit in 36..73, so goes outside arc at 135 + 50 = 185
        Point rightAnchor = OrbitMenuGeometry.ComputePillAnchor(0.0, 100.0, 32.0, 36.0, 73.0, 135.0);
        Assert.Equal(185.0, rightAnchor.X, precision: 2);
        Assert.Equal(0.0, rightAnchor.Y, precision: 2);
    }

    [Fact]
    public void OrbitMenu_PressDragRelease_FiresTargetedAction_ConfirmsAndExpires_WithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        OrbitMenuAction? invoked = null;
        int invokedIdx = -1;
        bool commandRan = false;
        var actions = CreatePhotoActions();
        actions[1].Command = new DelegateCommand(() => commandRan = true);

        var menu = new OrbitMenu
        {
            Label = "Photo actions",
            Actions = actions,
            OnActionInvoked = (a, idx) =>
            {
                invoked = a;
                invokedIdx = idx;
            },
        };

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Style = "height: 480px; padding-top: 80px;",
            Children = [menu],
        });

        var triggerEl = host.FindBySlot("arc-orbit-menu-trigger")!;
        var surfaceBefore = host.FindBySlot("arc-orbit-menu-surface") as DrawingSurfaceElement;
        Assert.NotNull(surfaceBefore);
        Assert.False(menu.CurrentIsOpen);
        Assert.Equal(OrbitMenuGlyphState.Dots, menu.TriggerGlyphState);

        var triggerCenter = triggerEl.GetBoundingClientRect().Center;

        // 1. Press on trigger -> opens immediately
        host.PointerDown(triggerCenter);
        Assert.True(menu.CurrentIsOpen);
        Assert.Equal(OrbitMenuGlyphState.Close, menu.TriggerGlyphState);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-orbit-menu-surface"));

        // 2. Drag slightly (> 8px, inside dead zone < 34px) -> pill switches to CancelText
        host.PointerMove(new Point(triggerCenter.X, triggerCenter.Y - 14f));
        Assert.True(menu.IsDraggingSession);
        Assert.Equal(-1, menu.TargetIndex);
        Assert.Equal("Release to cancel", menu.PillText);

        // 3. Drag outward toward action 1 (-127.5°, "Add to album") -> targets action 1 with magnetic pull & gliding lens
        Point rest1 = menu.ActionRest(1);
        Point targetPt = new Point(triggerCenter.X + rest1.X, triggerCenter.Y + rest1.Y);
        host.PointerMove(targetPt);
        for (int i = 0; i < 42; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(1, menu.TargetIndex);
        Assert.Equal("Add to album", menu.PillText);
        Assert.True(menu.ActionVisualScale(1) > 1.35, $"Expected magnified targeted scale > 1.35, got {menu.ActionVisualScale(1):F3}");
        Assert.True(menu.LensScale > 1.35, $"Expected lens scale > 1.35 under pointer, got {menu.LensScale:F3}");
        Assert.Same(surfaceBefore, host.FindBySlot("arc-orbit-menu-surface"));

        // 4. Release over action 1 -> invokes action + command, folds menu, shows confirmation & check mark
        host.PointerUp(targetPt);
        Assert.NotNull(invoked);
        Assert.Equal("album", invoked!.Id);
        Assert.Equal(1, invokedIdx);
        Assert.True(commandRan);
        Assert.False(menu.CurrentIsOpen);
        Assert.Equal("Added to Weekend hikes", menu.DoneText);
        Assert.Equal("Added to Weekend hikes", menu.Announcement);
        Assert.Equal("Added to Weekend hikes", menu.PillText);
        Assert.True(menu.PillIsDone);
        Assert.Equal(OrbitMenuGlyphState.Check, menu.TriggerGlyphState);

        // 5. After 1400ms DoneDuration -> confirmation expires, pill hides, trigger morphs back to Dots
        for (int i = 0; i < 95; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Null(menu.DoneText);
        Assert.False(menu.PillIsShown);
        Assert.Equal(OrbitMenuGlyphState.Dots, menu.TriggerGlyphState);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-orbit-menu-surface"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OrbitMenu_TapKeepsOpen_HoldCancels_AndHoverTargetsWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        int invokedCount = 0;
        var menu = new OrbitMenu
        {
            Label = "Photo actions",
            Actions = CreatePhotoActions(),
            OnActionInvoked = (_, _) => invokedCount++,
        };

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Style = "height: 480px; padding-top: 80px;",
            Children = [menu],
        });

        var triggerEl = host.FindBySlot("arc-orbit-menu-trigger")!;
        var surfaceBefore = host.FindBySlot("arc-orbit-menu-surface")!;
        Point center = triggerEl.GetBoundingClientRect().Center;

        // Short tap (< 350ms, no drag) -> opens and stays open
        host.Click(triggerEl);
        Assert.True(menu.CurrentIsOpen);
        Assert.Equal("Photo actions", menu.PillText);

        // Advance mid-swirl to verify staggered deployment (action 0 ahead of action 4)
        host.AdvanceClock(96);
        Assert.True(menu.ActionTravel(0) > menu.ActionTravel(4),
            $"Expected staggered opening: action[0]={menu.ActionTravel(0):F3} > action[4]={menu.ActionTravel(4):F3}");

        // Settle open
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.True(menu.TrackProgress > 0.95);

        // Hover over action 2 (-90°) and action 4 (-15° Danger) with zero DOM rebuilds
        var actionButtonsBefore = host.FindAllBySlot("arc-orbit-menu-action");
        Assert.Equal(5, actionButtonsBefore.Count);

        Point rest2 = menu.ActionRest(2);
        host.MoveTo(new Point(center.X + rest2.X, center.Y + rest2.Y));
        Assert.Equal(2, menu.TargetIndex);
        Assert.Equal("Send to Theo", menu.PillText);

        Point rest4 = menu.ActionRest(4);
        host.MoveTo(new Point(center.X + rest4.X, center.Y + rest4.Y));
        Assert.Equal(4, menu.TargetIndex);
        Assert.Equal("Delete", menu.PillText);

        Assert.Same(surfaceBefore, host.FindBySlot("arc-orbit-menu-surface"));
        Assert.Same(actionButtonsBefore[0], host.FindAllBySlot("arc-orbit-menu-action")[0]);

        // Second tap on trigger closes it
        host.Click(triggerEl);
        Assert.False(menu.CurrentIsOpen);
        Assert.Equal(0, invokedCount);

        // Press and hold >= 350ms without dragging -> releasing closes without firing
        host.PointerDown(center);
        Assert.True(menu.CurrentIsOpen);
        host.AdvanceClock(380);
        host.PointerUp(center);
        Assert.False(menu.CurrentIsOpen);
        Assert.Equal(0, invokedCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OrbitMenu_KeyboardNavigation_ArrowsHomeEndEnterEscape_AndSkipsDisabled()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        OrbitMenuAction? invoked = null;
        var actions = CreatePhotoActions();
        actions[1].IsEnabled = false; // Disabled action should be skipped by keyboard

        var menu = new OrbitMenu
        {
            Label = "Photo actions",
            Actions = actions,
            OnActionInvoked = (a, _) => invoked = a,
        };

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Style = "height: 480px; padding-top: 80px;",
            Children = [menu],
        });

        var triggerEl = host.FindBySlot("arc-orbit-menu-trigger")!;
        triggerEl.Focus();
        host.Frame();

        // ArrowRight from trigger opens and focuses action 0
        host.KeyDown(null, "ArrowRight");
        Assert.True(menu.CurrentIsOpen);
        Assert.Equal(0, menu.TargetIndex);
        Assert.Equal("Like", menu.PillText);

        // ArrowRight skips disabled index 1 -> moves to index 2
        host.KeyDown(null, "ArrowRight");
        Assert.Equal(2, menu.TargetIndex);
        Assert.Equal("Send to Theo", menu.PillText);

        // End jumps to last enabled action (index 4)
        host.KeyDown(null, "End");
        Assert.Equal(4, menu.TargetIndex);
        Assert.Equal("Delete", menu.PillText);

        // Home jumps to first enabled action (index 0)
        host.KeyDown(null, "Home");
        Assert.Equal(0, menu.TargetIndex);

        // ArrowLeft wraps to last enabled action (index 4)
        host.KeyDown(null, "ArrowLeft");
        Assert.Equal(4, menu.TargetIndex);

        // Escape closes and returns focus to trigger
        host.KeyDown(null, "Escape");
        Assert.False(menu.CurrentIsOpen);
        Assert.Same(triggerEl, host.Focused);

        // ArrowUp from trigger opens onto last enabled action (index 4), then Enter invokes it
        host.KeyDown(null, "ArrowUp");
        Assert.True(menu.CurrentIsOpen);
        Assert.Equal(4, menu.TargetIndex);
        host.KeyDown(null, "Enter");
        Assert.NotNull(invoked);
        Assert.Equal("delete", invoked!.Id);
        Assert.False(menu.CurrentIsOpen);
        Assert.Same(triggerEl, host.Focused);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OrbitMenu_ReducedAndOffMotion_RespectMotionLevel()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        var menu = new OrbitMenu
        {
            Label = "Photo actions",
            Actions = CreatePhotoActions(),
        };

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Style = "height: 480px; padding-top: 80px;",
            Children = [menu],
        });

        menu.Open();
        host.Frame();
        // Reduced motion: fades in place with zero swirl and zero launch blur
        Assert.Equal(menu.ActionRest(0), menu.ActionVisualOffset(0));
        Assert.Equal(0.0, menu.ActionLaunchBlur(0), precision: 4);

        // Off motion: settles instantaneously with no active motion timer
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        menu.Close();
        host.Frame();
        Assert.False(menu.CurrentIsOpen);
        Assert.False(menu.IsMotionRunning);
        Assert.Equal(0.0, menu.TrackProgress, precision: 4);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OrbitMenu_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview Photo Card (closed resting trigger + open deployed arc)
        //    plus Official Placement cards (rightward Note actions + up-left Create)
        RenderVisualShot(
            Path.Combine(ShotDir, "OrbitMenu_default.png"),
            width: 780f,
            height: 760f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-5 bg-background p-5",
                Children =
                [
                    BuildPreviewStage(open: false, liked: false, inAlbum: false, saved: false),
                    BuildPlacementRow(openBoth: true),
                ],
            });

        // 2. Interactive Light state:
        //    Top: Preview card dimmed (0.55 opacity, 0.97 scale) while OrbitMenu is open and targeting "Add to album"
        //         (gliding dark lens, inverted glyph, frosted glass trigger & "Add to album" pill)
        //    Bottom left: Danger target ("Delete") with danger-tinted lens, magnetic pull (~1.42x) & "Delete" pill
        //    Bottom right: Post-action Confirmation state (trigger morphed to Check + frosted green-check "Liked" pill)
        RenderVisualShot(
            Path.Combine(ShotDir, "OrbitMenu_interactive.png"),
            width: 780f,
            height: 780f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-5 bg-background p-5",
                Children =
                [
                    BuildPreviewStage(open: true, liked: true, inAlbum: false, saved: true),
                    new Div
                    {
                        Class = "flex w-full items-center justify-center gap-4",
                        Style = "max-width: 640px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "relative flex flex-col items-center justify-end rounded-panel border border-border bg-surface-muted",
                                Style = "width: 312px; height: 260px; padding-bottom: 28px; overflow: visible;",
                                Children =
                                [
                                    new UIText("Danger lens & magnetic pull")
                                    {
                                        Class = "absolute left-4 top-3 text-xs font-medium text-secondary",
                                    },
                                    new OrbitMenu
                                    {
                                        Label = "Photo actions",
                                        Actions = CreatePhotoActions(),
                                        DefaultOpen = true,
                                        CloseOnOutsideClick = false,
                                        Radius = 104f,
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "relative flex flex-col items-center justify-end rounded-panel border border-border bg-surface-muted",
                                Style = "width: 312px; height: 260px; padding-bottom: 28px; overflow: visible;",
                                Children =
                                [
                                    new UIText("Confirmation pill & check morph")
                                    {
                                        Class = "absolute left-4 top-3 text-xs font-medium text-secondary",
                                    },
                                    new OrbitMenu
                                    {
                                        Label = "Photo actions",
                                        Actions = CreatePhotoActions(),
                                        Radius = 104f,
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var triggers = FindAllBySlot(root.RootElement, "arc-orbit-menu-trigger");

                // 1. Trigger 2 (bottom-right): Press-drag to "Like" (-165°) and release -> Confirmation pill & Check morph!
                Point c2 = triggers[2].GetBoundingClientRect().Center;
                Point pLike = Polar(104.0, -165.0);
                Point pt2 = new Point(c2.X + pLike.X, c2.Y + pLike.Y);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, c2, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt2, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                runFrame();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt2, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();

                // 2. Trigger 0 (top Preview): Keyboard-focus "Add to album" (index 1) so its dark inverted lens stays active!
                triggers[0].Focus();
                runFrame();
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(64), "ArrowRight"));
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(64), "ArrowRight"));
                runFrame();
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(80), "ArrowRight"));
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(80), "ArrowRight"));
                runFrame();

                // 3. Trigger 1 (bottom-left): Pointer-hover "Delete" (-15°) for danger-tinted lens + ~1.42x magnetic magnification!
                Point c1 = triggers[1].GetBoundingClientRect().Center;
                Point pDel = Polar(104.0, -15.0);
                Point pt1 = new Point(c1.X + pDel.X, c1.Y + pDel.Y);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt1, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(96)));
                runFrame();

                // Advance clock ~450ms so all lenses, magnet, check morph, and confirmation pill settle cleanly (before 1400ms expire)
                for (int i = 0; i < 28; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Dimmed Preview card + open OrbitMenu targeting "Send to Theo" + Placement cards in Dark Mode
        RenderVisualShot(
            Path.Combine(ShotDir, "OrbitMenu_dark.png"),
            width: 780f,
            height: 760f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-5 bg-background p-5",
                Children =
                [
                    BuildPreviewStage(open: true, liked: true, inAlbum: true, saved: false),
                    BuildPlacementRow(openBoth: true),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var triggers = FindAllBySlot(root.RootElement, "arc-orbit-menu-trigger");

                // 1. Keyboard-focus "Send to Theo" (index 2) on top Preview card so its bright inverted dark-mode lens stays active!
                triggers[0].Focus();
                runFrame();
                for (int k = 0; k < 3; k++)
                {
                    var ts = TimeSpan.FromMilliseconds(16 + k * 16);
                    root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, ts, "ArrowRight"));
                    root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, ts, "ArrowRight"));
                    runFrame();
                }

                // 2. Pointer-hover "Delete" on left placement card (direction 0, spread 120 -> index 2 at +60°, radius 88)
                Point c1 = triggers[1].GetBoundingClientRect().Center;
                Point pDel = Polar(88.0, 60.0);
                Point pt1 = new Point(c1.X + pDel.X, c1.Y + pDel.Y);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt1, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(80)));
                runFrame();

                for (int i = 0; i < 28; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "OrbitMenu_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "OrbitMenu_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "OrbitMenu_dark.png")));
    }

    // ---- Visual scene builders (matching official ArcGallery OrbitMenu Preview & Placement 1:1) ----

    private static Node BuildPreviewStage(bool open, bool liked, bool inAlbum, bool saved)
    {
        var chips = new NodeList(3);
        if (liked) chips.Add(BuildChip(ArcIcons.Heart, "Liked by you and 212"));
        if (inAlbum) chips.Add(BuildChip(ArcIcons.Folder, "Weekend hikes"));
        if (saved) chips.Add(BuildChip(ArcIcons.Download, "Saved"));

        var photoSurface = new DrawingSurface(PaintPineValleyScene)
        {
            Width = 360f,
            Height = 200f,
            Class = "block w-full",
            Style = "width: 360px; height: 200px;",
        };

        var card = new Div
        {
            Class = "flex flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-raised",
            Style = "width: 360px;",
            Children =
            [
                photoSurface,
                new Div
                {
                    Class = "flex flex-col",
                    Style = "padding: 14px 16px 16px 16px; gap: 12px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center",
                            Style = "gap: 10px;",
                            Children =
                            [
                                new DrawingSurface(PaintWarmAvatar)
                                {
                                    Width = 28f,
                                    Height = 28f,
                                    Class = "block shrink-0",
                                    Style = "width: 28px; height: 28px;",
                                },
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap: 1px;",
                                    Children =
                                    [
                                        new UIText("Fire lookout above Alder Lake")
                                        {
                                            Class = "font-medium text-foreground",
                                            Style = "font-size: 16px; line-height: 1.25;",
                                        },
                                        new UIText("Mira Okafor, Cedar Range")
                                        {
                                            Class = "text-xs text-secondary",
                                        },
                                    ],
                                },
                            ],
                        },
                        chips.Count > 0
                            ? new Div { Class = "flex flex-wrap items-center", Style = "gap: 8px;", Children = chips }
                            : new UIText("Shot at first light · nothing done with it yet") { Class = "text-xs text-muted" },
                    ],
                },
            ],
        };

        var cardHost = new Div
        {
            Style = open ? "opacity: 0.55; transform: scale(0.97);" : "opacity: 1; transform: scale(1);",
            Children = [card],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center rounded-surface border border-border bg-surface-muted",
            Style = "height: 440px; max-width: 640px; padding: 24px 16px 0 16px; gap: 22px; overflow: visible;",
            Children =
            [
                cardHost,
                new OrbitMenu
                {
                    Label = "Photo actions",
                    Actions = CreatePhotoActions(),
                    DefaultOpen = open,
                    CloseOnOutsideClick = false,
                },
            ],
        };
    }

    private static Node BuildPlacementRow(bool openBoth)
    {
        return new Div
        {
            Class = "flex w-full items-center justify-center",
            Style = "gap: 16px; max-width: 640px;",
            Children =
            [
                new Div
                {
                    Class = "relative flex items-center rounded-panel border border-border bg-surface-muted",
                    Style = "width: 312px; height: 240px; padding-left: 32px; overflow: visible;",
                    Children =
                    [
                        new OrbitMenu
                        {
                            Label = "Note actions",
                            DirectionDegrees = 0.0,
                            SpreadDegrees = 120.0,
                            Radius = 88f,
                            DefaultOpen = openBoth,
                            CloseOnOutsideClick = false,
                            Actions = CreateNoteActions(),
                        },
                    ],
                },
                new Div
                {
                    Class = "relative flex items-end justify-end rounded-panel border border-border bg-surface-muted",
                    Style = "width: 312px; height: 240px; padding-right: 28px; padding-bottom: 28px; overflow: visible;",
                    Children =
                    [
                        new OrbitMenu
                        {
                            Label = "Create",
                            DirectionDegrees = -135.0,
                            SpreadDegrees = 90.0,
                            Radius = 96f,
                            DefaultOpen = openBoth,
                            CloseOnOutsideClick = false,
                            Actions = CreateCornerActions(),
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildChip(AwAUI.Svg.SvgDocument glyph, string text)
    {
        var svg = new AwAUI.UI.Svg(glyph)
        {
            Class = "shrink-0 text-secondary pointer-events-none",
            Style = "width: 13px; height: 13px;",
        };
        svg.Attributes["aria-hidden"] = "true";
        return new Div
        {
            Class = "inline-flex items-center rounded-pill border border-border-subtle bg-surface-muted text-xs font-medium text-secondary",
            Style = "height: 26px; padding: 0 10px; gap: 5px;",
            Children = [svg, new UIText(text)],
        };
    }

    private static void PaintPineValleyScene(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w < 2f || h < 2f) return;

        const int seed = 2;
        float horizon = h * 0.62f;
        Color skyTop = Color.FromRgb(0xBF, 0xE0, 0xE4);
        Color skyBottom = Color.FromRgb(0xEE, 0xF6, 0xEC);
        const int skyBands = 32;
        float skyH = horizon + 2f;
        for (int b = 0; b < skyBands; b++)
        {
            float t = b / (float)(skyBands - 1);
            float y0 = skyH * b / skyBands;
            float y1 = skyH * (b + 1) / skyBands + 0.6f;
            dc.FillRect(new Rect(0f, y0, w, y1 - y0), LerpColor(skyTop, skyBottom, t));
        }

        float sunRadius = MathF.Min(w, h) * 0.075f;
        var sunCenter = new Point((float)(w * (0.28 + Noise(seed, 7) * 0.44)), h * 0.32f);
        dc.FillCircle(sunCenter, sunRadius * 1.9f, new Color(1f, 1f, 1f, 0.28f));
        dc.FillCircle(sunCenter, sunRadius, Color.White);

        PaintRidge(dc, w, horizon, h * 0.26f, Color.FromRgb(0x9C, 0xC3, 0xB6), seed, 0, 9);
        PaintRidge(dc, w, horizon + h * 0.04f, h * 0.20f, Color.FromRgb(0x5E, 0x94, 0x81), seed, 1, 7);
        PaintRidge(dc, w, horizon + h * 0.12f, h * 0.16f, Color.FromRgb(0x2F, 0x61, 0x52), seed, 2, 5);
        Color ground = Color.FromRgb(0x1F, 0x42, 0x37);
        dc.FillRect(new Rect(0f, horizon + h * 0.24f, w, h), ground);

        for (int i = 0; i < 16; i++)
        {
            float tx = (float)(Noise(seed, i + 40) * w);
            float baseY = (float)(horizon + h * (0.20 + Noise(seed, i + 80) * 0.18));
            float tall = (float)(h * (0.08 + Noise(seed, i + 120) * 0.10));
            var pb = new PathBuilder();
            pb.MoveTo(tx, baseY - tall);
            pb.LineTo(tx + tall * 0.32f, baseY);
            pb.LineTo(tx - tall * 0.32f, baseY);
            pb.Close();
            dc.FillPath(pb.ToPath(), ground);
        }
    }

    private static void PaintRidge(DrawingContext dc, float w, float baseY, float amplitude, Color color, int seed, int layer, int peaks)
    {
        var pb = new PathBuilder();
        pb.MoveTo(0f, baseY + amplitude);
        for (int i = 0; i <= peaks; i++)
        {
            float x = w * i / peaks;
            float y = (float)(baseY - amplitude * (0.25 + Noise(seed * 7 + layer, i) * 0.75) * (i % 2 == 0 ? 1.0 : 0.55));
            pb.LineTo(x, y);
        }
        pb.LineTo(w, baseY + amplitude * 3f);
        pb.LineTo(0f, baseY + amplitude * 3f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static void PaintWarmAvatar(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        float size = MathF.Min(bounds.Width, bounds.Height);
        if (size <= 1f) return;
        float r = size * 0.5f;
        Color start = Color.FromRgb(0xF6, 0xB2, 0x6B);
        Color end = Color.FromRgb(0xE0, 0x56, 0x7A);
        dc.Save();
        dc.ClipRoundRect(new RoundRect(new Rect(0f, 0f, size, size), r));
        const int strips = 16;
        for (int i = 0; i < strips; i++)
        {
            float t = i / (float)(strips - 1);
            float y0 = size * i / strips;
            float y1 = size * (i + 1) / strips + 0.6f;
            dc.FillRect(new Rect(0f, y0, size, y1 - y0), LerpColor(start, end, t));
        }
        dc.Restore();
    }

    private static Color LerpColor(Color a, Color b, float t) =>
        new(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);

    private static double Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }

    private static Point Polar(double radius, double degrees)
    {
        double rad = degrees * (Math.PI / 180.0);
        return new Point((float)(Math.Cos(rad) * radius), (float)(Math.Sin(rad) * radius));
    }

    // ---- Real-font 2x Retina SoftwareRenderBackend screenshot harness (from GlassCardFidelityTests) ----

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
                // Fall back to next candidate or TestTextEngine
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

    private sealed class DelegateCommand(Action run) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => run();
    }
}
