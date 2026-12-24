using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class MagnifyDockFidelityTests
{
    private static readonly string ShotDir = Path.Combine(Path.GetTempPath(), "awa-arc-fidelity-shots");

    private static MagnifyDockModel CreateModel(int count = 7)
    {
        var model = new MagnifyDockModel { ItemSize = 48.0, Gap = 8.0, Magnification = 2.0, Reach = 150.0 };
        model.Resize(count);
        return model;
    }

    private static void AdvanceModel(MagnifyDockModel model, double seconds)
    {
        for (double t = 0.0; t < seconds; t += 1.0 / 60.0)
        {
            model.Step(1.0 / 60.0);
        }
    }

    // --- MagnifyDockModel physics & layout solver ---

    [Fact]
    public void MagnifyDockModel_CosineBellCurve_PeaksUnderLensAndFadesSmoothly()
    {
        var model = CreateModel();
        model.Lens = model.RestCenter(3);

        Assert.Equal(2.0, model.TargetScale(3), 9);
        Assert.True(model.TargetScale(2) < 2.0);
        Assert.Equal(model.TargetScale(2), model.TargetScale(4), 9);
        Assert.True(model.TargetScale(1) < model.TargetScale(2));
        Assert.InRange(model.TargetScale(0), 0.99, 1.01);

        model.Lens = double.NaN;
        Assert.Equal(1.0, model.TargetScale(3), 9);
    }

    [Fact]
    public void MagnifyDockModel_SpringReflow_KeepsRowCenteredWithoutOverlap()
    {
        var model = CreateModel();
        model.Lens = model.RestCenter(3);
        AdvanceModel(model, 1.0);

        Assert.InRange(model.Scale(3), 1.99, 2.01);
        double left = model.Layout();
        Assert.Equal(model.RestWidth * 0.5, left + model.Width * 0.5, 9);

        for (int i = 1; i < model.Count; i++)
        {
            double gap = (model.Center(i) - model.ItemSize * model.Scale(i) * 0.5)
                       - (model.Center(i - 1) + model.ItemSize * model.Scale(i - 1) * 0.5);
            Assert.Equal(8.0, gap, 9);
        }

        Assert.Equal(model.RestCenter(3), model.Center(3), 9);
    }

    [Fact]
    public void MagnifyDockModel_MaxWidth_ReservesRoomForEveryLensPosition()
    {
        var model = CreateModel();
        double reserved = model.MaxWidth();

        for (double lens = 0.0; lens <= model.RestWidth; lens += 3.0)
        {
            model.Lens = lens;
            model.Settle();
            Assert.True(model.Width <= reserved + 0.5, $"Width {model.Width:F2} exceeded reserved {reserved:F2} at lens={lens:F1}");
        }
    }

    [Fact]
    public void MagnifyDockModel_LaunchBounce_HopsThreeTimesWithDampedPeaksAndLands()
    {
        var model = CreateModel();
        model.Launch(2);
        Assert.True(model.IsBouncing(2));

        var peaks = new List<double>();
        double last = 0.0;
        bool rising = true;

        for (double t = 0.0; t < MagnifyDockModel.HopSeconds * 3.0 + 0.1; t += 1.0 / 240.0)
        {
            model.Step(1.0 / 240.0);
            double lift = model.Lift(2);
            if (rising && lift < last)
            {
                peaks.Add(last);
                rising = false;
            }
            else if (!rising && lift > last)
            {
                rising = true;
            }
            last = lift;
        }

        Assert.Equal(3, peaks.Count);
        Assert.True(peaks[0] > peaks[1], $"Expected peak0 ({peaks[0]:F2}) > peak1 ({peaks[1]:F2})");
        Assert.True(peaks[1] > peaks[2], $"Expected peak1 ({peaks[1]:F2}) > peak2 ({peaks[2]:F2})");
        Assert.False(model.IsBouncing(2));
        Assert.Equal(0.0, model.Lift(2), 9);
    }

    [Fact]
    public void MagnifyDockModel_SeparatorSlot_StaysFixedWidthAndReflowsNeighbours()
    {
        var model = new MagnifyDockModel { ItemSize = 48.0, Gap = 8.0, Magnification = 1.8, Reach = 150.0 };
        model.Configure(5, i => i == 2);

        model.Lens = model.RestCenter(1);
        model.Settle();
        double left = model.Layout();

        Assert.Equal(1.0, model.Scale(2), 9);
        Assert.True(model.Scale(1) > 1.79);
        Assert.Equal(model.RestWidth * 0.5, left + model.Width * 0.5, 9);

        // Separator never overlaps either neighbor
        double gapLeft = (model.Center(2) - model.BaseSlotWidth(2) * 0.5)
                       - (model.Center(1) + model.BaseSlotWidth(1) * model.Scale(1) * 0.5);
        double gapRight = (model.Center(3) - model.BaseSlotWidth(3) * model.Scale(3) * 0.5)
                        - (model.Center(2) + model.BaseSlotWidth(2) * 0.5);
        Assert.Equal(8.0, gapLeft, 9);
        Assert.Equal(8.0, gapRight, 9);
    }

    [Fact]
    public void MagnifyDockModel_WithoutSprings_JumpsDirectlyToTargets()
    {
        var model = CreateModel();
        model.Springs = false;
        model.Lens = model.RestCenter(0);

        Assert.False(model.Step(1.0 / 60.0));
        Assert.Equal(2.0, model.Scale(0), 9);
    }

    // --- Component & Zero-DOM-Rebuild Integration ---

    [Fact]
    public void MagnifyDock_PointerHoverAndLeave_AnimatesWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 900f, height: 320f);
        host.Mount(new Div
        {
            Class = "flex w-full items-end justify-center p-8",
            Children = [new MagnifyDock()],
        });

        var dockBefore = host.FindBySlot("arc-magnify-dock")!;
        var shelfBefore = host.FindBySlot("arc-magnify-dock-shelf") as DrawingSurfaceElement;
        var itemsBefore = host.FindAllBySlot("arc-magnify-dock-item");
        var tooltipsBefore = host.FindAllBySlot("arc-magnify-dock-tooltip");

        Assert.NotNull(shelfBefore);
        Assert.Equal(8, itemsBefore.Count);
        Assert.Equal(8, tooltipsBefore.Count);

        // Reserves room for widest magnified row + labels so layout never shifts
        var dockRect = dockBefore.BoundingRect;
        double restWidth = 8 * 48 + 7 * 8;
        Assert.True(dockRect.Width > restWidth + 16.0, $"Expected reserved width > {restWidth + 16}, got {dockRect.Width}");
        Assert.True(dockRect.Height >= 48 * 1.8 + 16 + 40 - 0.5, $"Expected reserved height >= 142, got {dockRect.Height}");

        // Move pointer onto item 3 ("Notes")
        var item3Rect = itemsBefore[3].GetBoundingClientRect();
        host.MoveTo(item3Rect.Center);
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        // Exact same DOM element instances — ZERO per-frame DOM rebuilds!
        Assert.Same(dockBefore, host.FindBySlot("arc-magnify-dock"));
        Assert.Same(shelfBefore, host.FindBySlot("arc-magnify-dock-shelf"));
        var itemsMid = host.FindAllBySlot("arc-magnify-dock-item");
        for (int i = 0; i < itemsBefore.Count; i++)
        {
            Assert.Same(itemsBefore[i], itemsMid[i]);
        }

        Assert.Equal(1.8f, itemsBefore[3].VisualOverride.ScaleX, 0.005f);
        Assert.Equal(1.8f, itemsBefore[3].VisualOverride.ScaleY, 0.005f);
        Assert.Null(itemsBefore[3].GetStyleOverride("transform"));
        var grown = itemsBefore[3].GetBoundingClientRect();
        Assert.Equal(48f * 1.8f, grown.Width, 0.5f);
        Assert.Equal(item3Rect.Bottom, grown.Bottom, 0.1f);

        // Tooltip for item 3 is visible and centred above the grown icon
        Assert.Equal("true", tooltipsBefore[3].GetAttribute("data-visible"));
        Assert.Equal("visible", tooltipsBefore[3].GetStyleOverride("visibility"));
        Assert.Equal("1", tooltipsBefore[3].GetStyleOverride("opacity"));
        var tip = tooltipsBefore[3].GetBoundingClientRect();
        Assert.Equal(grown.Center.X, tip.Center.X, 0.5f);
        Assert.True(tip.Bottom < grown.Top, $"Expected tooltip above icon, got {tip.Bottom} vs {grown.Top}");
        Assert.Equal("false", tooltipsBefore[0].GetAttribute("data-visible"));

        // Move pointer away -> smoothly settles back to rest with zero DOM rebuilds
        host.MoveTo(new Point(4f, 4f));
        for (int i = 0; i < 70; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Same(shelfBefore, host.FindBySlot("arc-magnify-dock-shelf"));
        Assert.False(itemsBefore[3].HasVisualOverride);
        Assert.Equal("false", tooltipsBefore[3].GetAttribute("data-visible"));
        Assert.Equal("hidden", tooltipsBefore[3].GetStyleOverride("visibility"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MagnifyDock_ClickLaunch_BouncesMarksRunningAndInvokesCallback()
    {
        using var host = new SpecialTestHost(width: 900f, height: 320f);
        MagnifyDockItem? launchedItem = null;
        int launchedIndex = -1;

        host.Mount(new Div
        {
            Class = "flex w-full items-end justify-center p-8",
            Children =
            [
                new MagnifyDock
                {
                    OnItemLaunched = (item, idx) =>
                    {
                        launchedItem = item;
                        launchedIndex = idx;
                    },
                },
            ],
        });

        var items = host.FindAllBySlot("arc-magnify-dock-item");
        Assert.Equal("false", items[1].GetAttribute("data-running"));

        host.Click(items[1]);
        Assert.NotNull(launchedItem);
        Assert.Equal("Mail", launchedItem!.Label);
        Assert.Equal(1, launchedIndex);
        Assert.Equal("true", items[1].GetAttribute("data-running"));

        // Move pointer away so only bounce transform remains, then inspect hop peak around 0.2s
        host.MoveTo(new Point(2f, 2f));
        for (int i = 0; i < 12; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.True(items[1].VisualOverride.TranslateY < -1f, $"Expected icon lifted mid-hop, got {items[1].VisualOverride.TranslateY}");

        // After all 3 hops complete (~1.3s), icon lands back at rest
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.False(items[1].HasVisualOverride);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MagnifyDock_LaunchBounceUnderStillPointer_RunsOnCompositeOnlyFrames()
    {
        using var host = new SpecialTestHost(width: 900f, height: 320f);
        host.Mount(new Div
        {
            Class = "flex w-full items-end justify-center p-8",
            Children = [new MagnifyDock()],
        });

        var item = host.FindAllBySlot("arc-magnify-dock-item")[3];
        var center = item.GetBoundingClientRect().Center;
        host.MoveTo(center);
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(16);
        }
        host.ClickAt(center);
        host.AdvanceClock(16);
        host.AdvanceClock(16);

        long before = host.Pipeline.PureCompositeFrameCount;
        float highest = 0f;
        int moved = 0;
        for (int i = 0; i < 30; i++)
        {
            float last = item.VisualOverride.TranslateY;
            host.AdvanceClock(16);
            // The two steps either side of a hop's apex are equally high, so that frame has nothing to draw
            if (item.VisualOverride.TranslateY != last) moved++;
            highest = MathF.Min(highest, item.VisualOverride.TranslateY);
        }

        Assert.True(highest < -20f, $"Expected a visible hop, got {highest}");
        Assert.True(moved >= 28, $"Expected the icon to move nearly every frame, moved {moved}");
        Assert.Equal(moved, host.Pipeline.PureCompositeFrameCount - before);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MagnifyDock_TooltipKeepsItsShadowWhileFadingIn()
    {
        using var host = new SpecialTestHost(width: 900f, height: 320f);
        host.Mount(new Div
        {
            Class = "flex w-full items-end justify-center p-8",
            Children = [new MagnifyDock()],
        });

        host.MoveTo(host.FindAllBySlot("arc-magnify-dock-item")[3].GetBoundingClientRect().Center);
        for (int i = 0; i < 5; i++)
        {
            host.AdvanceClock(16);
        }

        var tip = host.FindAllBySlot("arc-magnify-dock-tooltip")[3];
        Assert.InRange(float.Parse(tip.GetStyleOverride("opacity")!, CultureInfo.InvariantCulture), 0.3f, 0.95f);

        // Beside the pill there is only page background, so any darkening is the pill's own shadow
        var rect = tip.GetBoundingClientRect();
        using var bmp = host.RenderBitmap();
        byte beside = bmp.GetRow((int)rect.Center.Y)[((int)rect.Left - 4) * 4];
        Assert.True(beside < 255, "Expected the tooltip shadow outside the pill mid-fade.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MagnifyDock_RebuildWhileHovered_KeepsPosesAndResetsReusedElements()
    {
        using var host = new SpecialTestHost(width: 900f, height: 320f);
        static MagnifyDockItem[] Make(bool separatorFirst) =>
        [
            separatorFirst ? MagnifyDockItem.Separator("s") : new MagnifyDockItem { Id = "a", Label = "A" },
            new MagnifyDockItem { Id = "b", Label = "B" },
            new MagnifyDockItem { Id = "c", Label = "C" },
            separatorFirst ? new MagnifyDockItem { Id = "d", Label = "D" } : MagnifyDockItem.Separator("s"),
        ];
        var items = new State<MagnifyDockItem[]>(Make(false));
        var label = new State<string>("One");
        host.Mount(() => new Div
        {
            Class = "flex w-full items-end justify-center p-8",
            Children = [new MagnifyDock { Items = items.Value, Label = label.Value }],
        });

        var icons = host.FindAllBySlot("arc-magnify-dock-item");
        host.MoveTo(icons[1].GetBoundingClientRect().Center);
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(16);
        }
        var hovered = icons[1].GetBoundingClientRect();

        // A rebuild that changes nothing about the row keeps the grown icon and its tooltip exactly in place
        label.Value = "Two";
        host.Frame();
        Assert.Equal("Two", host.FindBySlot("arc-magnify-dock")!.GetAttribute("aria-label"));
        Assert.Equal(hovered, host.FindAllBySlot("arc-magnify-dock-item")[1].GetBoundingClientRect());
        Assert.Single(host.FindAllBySlot("arc-magnify-dock-tooltip"), static t => t.GetAttribute("data-visible") == "true");

        // Same slot count, but elements now stand for other slots: after settling, nothing keeps an old pose
        items.Value = Make(true);
        host.Frame();
        host.MoveTo(new Point(4f, 4f));
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.All(host.FindAllBySlot("arc-magnify-dock-item"), static e => Assert.False(e.HasVisualOverride));
        Assert.All(host.FindAllBySlot("arc-magnify-dock-tooltip"), static e =>
        {
            Assert.Equal("false", e.GetAttribute("data-visible"));
            Assert.NotEqual("visible", e.GetStyleOverride("visibility"));
        });
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MagnifyDock_KeyboardNavigation_ArrowsHomeEndSkipSeparatorsAndLaunch()
    {
        using var host = new SpecialTestHost(width: 900f, height: 320f);
        string? launchedLabel = null;

        var grouped = new MagnifyDockItem[]
        {
            new() { Id = "files", Label = "Files", Glyph = ArcIcons.Folder, IsRunning = true },
            new() { Id = "mail", Label = "Mail", Glyph = ArcIcons.Mail },
            MagnifyDockItem.Separator("sep"),
            new() { Id = "terminal", Label = "Terminal", Glyph = ArcIcons.Terminal },
            new() { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings },
        };

        host.Mount(new Div
        {
            Class = "flex w-full items-end justify-center p-8",
            Children =
            [
                new MagnifyDock
                {
                    Label = "Keyboard dock",
                    Items = grouped,
                    OnItemLaunched = (item, _) => launchedLabel = item.Label,
                },
            ],
        });

        var items = host.FindAllBySlot("arc-magnify-dock-item");
        var tooltips = host.FindAllBySlot("arc-magnify-dock-tooltip");
        Assert.Equal(4, items.Count); // separator does not emit a button
        Assert.Equal("0", items[0].GetAttribute("tabindex"));
        Assert.Equal("-1", items[1].GetAttribute("tabindex"));

        // ArrowRight from 0 -> 1, then ArrowRight across separator -> 2 ("Terminal")
        host.KeyDown(items[0], PhysicalKey.ArrowRight);
        Assert.Same(items[1], host.Focused);
        host.KeyDown(items[1], PhysicalKey.ArrowRight);
        Assert.Same(items[2], host.Focused);

        // End -> last item ("Settings"), ArrowRight wraps to 0 ("Files"), ArrowLeft wraps to last ("Settings")
        host.KeyDown(items[2], PhysicalKey.End);
        Assert.Same(items[3], host.Focused);
        host.KeyDown(items[3], PhysicalKey.ArrowRight);
        Assert.Same(items[0], host.Focused);
        host.KeyDown(items[0], PhysicalKey.ArrowLeft);
        Assert.Same(items[3], host.Focused);

        // Focused icon magnifies and shows its tooltip pill
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(1.8f, items[3].VisualOverride.ScaleX, 0.005f);
        Assert.Equal("true", tooltips[3].GetAttribute("data-visible"));

        // Enter launches focused icon
        host.KeyDown(items[3], PhysicalKey.Enter);
        Assert.Equal("Settings", launchedLabel);
        Assert.Equal("true", items[3].GetAttribute("data-running"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MagnifyDock_ReducedMotion_DisablesMagnificationAndBounce_WhileKeepingTooltip()
    {
        using var host = new SpecialTestHost(width: 900f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        host.Mount(new Div
        {
            Class = "flex w-full items-end justify-center p-8",
            Children = [new MagnifyDock()],
        });

        var items = host.FindAllBySlot("arc-magnify-dock-item");
        var tooltips = host.FindAllBySlot("arc-magnify-dock-tooltip");

        host.MoveTo(items[2].GetBoundingClientRect().Center);
        host.Click(items[2]);
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.False(items[2].HasVisualOverride);
        Assert.Equal("true", tooltips[2].GetAttribute("data-visible"));
        Assert.Equal("1", tooltips[2].GetStyleOverride("opacity"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MagnifyDock_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview (8 vibrant apps) + Launch (5 neutral tools with readout & Quit all)
        RenderVisualShot(
            Path.Combine(ShotDir, "MagnifyDock_default.png"),
            width: 820f,
            height: 560f,
            appearance: ArcAppearance.Light,
            buildRoot: static () => new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-5",
                Children =
                [
                    BuildPreviewStage(isDark: false),
                    BuildLaunchStage(readout: "Nothing open yet", runningIndex: -1),
                ],
            });

        // 2. Interactive state: Mid-magnification cosine-bell hover + tooltip pill + launch hop + grouped dividers over Tidewater wallpaper
        RenderVisualShot(
            Path.Combine(ShotDir, "MagnifyDock_interactive.png"),
            width: 820f,
            height: 580f,
            appearance: ArcAppearance.Light,
            buildRoot: static () => new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-5",
                Children =
                [
                    BuildPreviewStage(isDark: false),
                    BuildDividersWallpaperStage(),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var docks = FindAllBySlot(root.RootElement, "arc-magnify-dock");
                var topItems = FindAllBySlot(docks[0], "arc-magnify-dock-item");
                var botItems = FindAllBySlot(docks[1], "arc-magnify-dock-item");

                // Click Calendar (index 2) to trigger 3-hop bounce, then hover Notes (index 3) for peak lens + tooltip
                var calPt = topItems[2].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, calPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, calPt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, calPt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();

                var notesPt = topItems[3].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, notesPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(64)));
                runFrame();

                // Focus Messages (index 2) on bottom grouped dock via keyboard so BOTH docks show live magnification + tooltip + focus ring!
                botItems[2].Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, FocusVisible = true });
                runFrame();

                // Advance ~192ms so Calendar is right near hop-1 peak while Notes & Messages swell smoothly!
                for (int i = 0; i < 12; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Dark frosted wallpaper dock (hovered on Music) + Dark Launch tools dock (Charts running)
        RenderVisualShot(
            Path.Combine(ShotDir, "MagnifyDock_dark.png"),
            width: 820f,
            height: 560f,
            appearance: ArcAppearance.Dark,
            buildRoot: static () => new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-5",
                Children =
                [
                    BuildPreviewStage(isDark: true),
                    BuildLaunchStage(readout: "Opened Charts", runningIndex: 2),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var docks = FindAllBySlot(root.RootElement, "arc-magnify-dock");
                var topItems = FindAllBySlot(docks[0], "arc-magnify-dock-item");
                var musicPt = topItems[4].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, musicPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();

                for (int i = 0; i < 36; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "MagnifyDock_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "MagnifyDock_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "MagnifyDock_dark.png")));
    }

    private static Node BuildPreviewStage(bool isDark)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var items = new MagnifyDockItem[]
        {
            new() { Id = "files", Label = "Files", Glyph = ArcIcons.Folder, IsRunning = true, AccentColor = tokens.Series1 },
            new() { Id = "mail", Label = "Mail", Glyph = ArcIcons.Mail, AccentColor = tokens.Series2 },
            new() { Id = "calendar", Label = "Calendar", Glyph = ArcIcons.Calendar, AccentColor = tokens.Series3 },
            new() { Id = "notes", Label = "Notes", Glyph = ArcIcons.PenLine, AccentColor = tokens.Series4 },
            new() { Id = "music", Label = "Music", Glyph = ArcIcons.Music, AccentColor = tokens.Accent },
            new() { Id = "photos", Label = "Photos", Glyph = ArcIcons.Image, AccentColor = tokens.Series1 },
            new() { Id = "terminal", Label = "Terminal", Glyph = ArcIcons.Terminal, IsRunning = true, AccentColor = tokens.Series2 },
            new() { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings, AccentColor = tokens.Series3 },
        };

        string stageBg = isDark
            ? "linear-gradient(135deg, #111827 0%, #1E293B 54%, #1A233A 100%)"
            : "linear-gradient(135deg, #E8EEF9 0%, #F2ECF8 54%, #E6F2F4 100%)";

        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-end overflow-hidden border border-border-subtle px-4 pb-6 pt-6",
            Style = $"height: 256px; border-radius: 14px; background: {stageBg};",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = isDark
                        ? "left: 70px; bottom: -50px; width: 220px; height: 220px; border-radius: 9999px; background: rgba(74, 134, 247, 0.28);"
                        : "left: 70px; bottom: -50px; width: 220px; height: 220px; border-radius: 9999px; background: rgba(74, 134, 247, 0.26);",
                },
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = isDark
                        ? "right: 80px; bottom: -60px; width: 240px; height: 240px; border-radius: 9999px; background: rgba(232, 121, 160, 0.24);"
                        : "right: 80px; bottom: -60px; width: 240px; height: 240px; border-radius: 9999px; background: rgba(242, 140, 107, 0.28);",
                },
                new UIText("Apps Dock · Preview")
                {
                    Class = "pointer-events-none absolute left-5 top-4 text-xs font-medium text-secondary",
                },
                new Div
                {
                    Class = "relative z-10 flex items-end justify-center",
                    Children = [new MagnifyDock { Label = "Apps", Items = items }],
                },
            ],
        };
    }

    private static Node BuildLaunchStage(string readout, int runningIndex)
    {
        var items = new MagnifyDockItem[]
        {
            new() { Id = "search", Label = "Search", Glyph = ArcIcons.Search, IsRunning = runningIndex == 0 },
            new() { Id = "inbox", Label = "Inbox", Glyph = ArcIcons.Inbox, IsRunning = runningIndex == 1 },
            new() { Id = "charts", Label = "Charts", Glyph = ArcIcons.ChartBar, IsRunning = runningIndex == 2 },
            new() { Id = "database", Label = "Database", Glyph = ArcIcons.Database, IsRunning = runningIndex == 3 },
            new() { Id = "archive", Label = "Archive", Glyph = ArcIcons.Archive, IsRunning = runningIndex == 4 },
        };

        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-end gap-4 border border-border-subtle bg-surface px-4 pb-5 pt-6",
            Style = "height: 244px; border-radius: 14px;",
            Children =
            [
                new UIText("Tools Dock · Launch & Running")
                {
                    Class = "pointer-events-none absolute left-5 top-4 text-xs font-medium text-secondary",
                },
                new MagnifyDock
                {
                    Label = "Tools",
                    ItemSize = 40f,
                    Magnification = 1.5,
                    Reach = 190.0,
                    Items = items,
                },
                new Div
                {
                    Class = "flex items-center justify-center gap-3",
                    Children =
                    [
                        new UIText(readout) { Class = "text-xs text-secondary" },
                        new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new UIText("Quit all")] },
                    ],
                },
            ],
        };
    }

    private static Node BuildDividersWallpaperStage()
    {
        var tokens = ArcThemeManager.PeekTokens();
        var grouped = new MagnifyDockItem[]
        {
            new() { Id = "files", Label = "Files", Glyph = ArcIcons.Folder, IsRunning = true, AccentColor = tokens.Series1 },
            new() { Id = "browser", Label = "Browser", Glyph = ArcIcons.Globe, IsRunning = true, AccentColor = tokens.Series2 },
            new() { Id = "messages", Label = "Messages", Glyph = ArcIcons.MessageCircle, AccentColor = tokens.Success },
            new() { Id = "music", Label = "Music", Glyph = ArcIcons.Music, AccentColor = tokens.Series4 },
            MagnifyDockItem.Separator("sep-1"),
            new() { Id = "terminal", Label = "Terminal", Glyph = ArcIcons.Terminal, IsRunning = true, AccentColor = tokens.Accent },
            new() { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings, AccentColor = tokens.Series3 },
        };

        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-end overflow-hidden px-4 pb-6 pt-6",
            Style = "height: 264px; border-radius: 14px; background: linear-gradient(135deg, #1E2A4A 0%, #3B2F5C 52%, #0F3B45 100%);",
            Children =
            [
                new Div { Class = "pointer-events-none absolute", Style = "left: 80px; bottom: -25px; width: 200px; height: 200px; border-radius: 9999px; background: #F28C6B;" },
                new Div { Class = "pointer-events-none absolute", Style = "right: 90px; bottom: -30px; width: 220px; height: 220px; border-radius: 9999px; background: #5DC8C0;" },
                new Div { Class = "pointer-events-none absolute", Style = "right: 40px; top: -55px; width: 150px; height: 150px; border-radius: 9999px; background: #F5D46A;" },
                new UIText("Grouped Dividers · Frosted DrawBackdrop + Keyboard Focus")
                {
                    Class = "pointer-events-none absolute top-4 text-xs font-medium",
                    Style = "color: rgba(244, 239, 230, 0.92);",
                },
                new Div
                {
                    Class = "relative z-10 flex items-end justify-center",
                    Children = [new MagnifyDock { Label = "Grouped apps", Items = grouped }],
                },
            ],
        };
    }

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        Func<Node> buildRoot,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
        Node rootNode = buildRoot();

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
            target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background, visualSlots: pipeline.VisualSlots));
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
}
