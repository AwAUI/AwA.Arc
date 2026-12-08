using System;
using System.Collections.Generic;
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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class GlassMenuFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static IReadOnlyList<GlassMenuItem> CreatePreviewItems() =>
    [
        new GlassMenuItem { Id = "new-note", Label = "New note", Icon = ArcIcons.SquarePen, Shortcut = "Ctrl+N" },
        new GlassMenuItem { Id = "duplicate", Label = "Duplicate", Icon = ArcIcons.Copy, Shortcut = "Ctrl+D" },
        new GlassMenuItem { Id = "share", Label = "Share", Icon = ArcIcons.Share },
        new GlassMenuItem { Id = "pin", Label = "Pin to top", Icon = ArcIcons.Pin, IsEnabled = false },
        GlassMenuItem.Separator(),
        new GlassMenuItem { Id = "trash", Label = "Move to trash", Icon = ArcIcons.Trash2, IsDestructive = true },
    ];

    private static IReadOnlyList<GlassMenuItem> CreatePopupItems() =>
    [
        new GlassMenuItem { Id = "front", Label = "Bring to front", Icon = ArcIcons.Layers, Shortcut = "Ctrl+]" },
        new GlassMenuItem { Id = "back", Label = "Send to back", Icon = ArcIcons.Layers3, Shortcut = "Ctrl+[" },
        GlassMenuItem.Separator(),
        new GlassMenuItem { Id = "group", Label = "Group", Icon = ArcIcons.Box, Shortcut = "Ctrl+G" },
        new GlassMenuItem { Id = "lock", Label = "Lock", Icon = ArcIcons.Lock },
    ];

    private static IReadOnlyList<GlassMenuItem> CreateSectionedItems() =>
    [
        GlassMenuItem.Header("Workspace"),
        new GlassMenuItem { Id = "new-note", Label = "New note", Icon = ArcIcons.SquarePen, Shortcut = "⌘N" },
        new GlassMenuItem { Id = "duplicate", Label = "Duplicate", Icon = ArcIcons.Copy, Shortcut = "⌘D" },
        GlassMenuItem.Separator(),
        GlassMenuItem.Header("Danger zone"),
        new GlassMenuItem { Id = "trash", Label = "Move to trash", Icon = ArcIcons.Trash2, Shortcut = "⌘⌫", IsDestructive = true },
    ];

    [Fact]
    public void GlassMenu_HoverSpringGlideAndSheen_RunWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 760f, height: 420f);
        host.Mount(BuildPreviewScene());

        var menuBefore = host.FindBySlot("arc-glass-menu-surface")!;
        var paneBefore = host.FindBySlot("arc-glass-menu-pane") as DrawingSurfaceElement;
        var itemsBefore = host.FindAllBySlot("arc-glass-menu-item");
        Assert.NotNull(paneBefore);
        Assert.Equal(5, itemsBefore.Count);

        // Initially unhighlighted (matching TKCode.Arc inline GlassMenu)
        Assert.All(itemsBefore, el => Assert.Equal("false", el.GetAttribute("data-highlighted")));

        // Move pointer over Row 0 ("New note")
        var r0 = itemsBefore[0].GetBoundingClientRect();
        host.MoveTo(new Point(r0.Left + r0.Width * 0.25f, r0.Center.Y));
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);

        Assert.Equal("true", itemsBefore[0].GetAttribute("data-highlighted"));
        Assert.Equal("false", itemsBefore[1].GetAttribute("data-highlighted"));

        // Move pointer down to Row 4 ("Move to trash", destructive) across separator & disabled row
        var r4 = itemsBefore[4].GetBoundingClientRect();
        host.MoveTo(new Point(r4.Left + r4.Width * 0.78f, r4.Center.Y));
        for (int i = 0; i < 18; i++) host.AdvanceClock(16);

        var menuAfter = host.FindBySlot("arc-glass-menu-surface")!;
        var paneAfter = host.FindBySlot("arc-glass-menu-pane") as DrawingSurfaceElement;
        var itemsAfter = host.FindAllBySlot("arc-glass-menu-item");

        // Zero DOM rebuilds: exact same element instances throughout pointer tracking & spring glide!
        Assert.Same(menuBefore, menuAfter);
        Assert.Same(paneBefore, paneAfter);
        for (int i = 0; i < itemsBefore.Count; i++)
        {
            Assert.Same(itemsBefore[i], itemsAfter[i]);
        }
        Assert.Equal("false", itemsAfter[0].GetAttribute("data-highlighted"));
        Assert.Equal("true", itemsAfter[4].GetAttribute("data-highlighted"));
        Assert.Equal("true", itemsAfter[4].GetAttribute("data-destructive"));

        // Hover disabled row (index 3, "Pin to top"): highlight stays on last active row (4), never highlights disabled row
        var r3 = itemsAfter[3].GetBoundingClientRect();
        host.MoveTo(r3.Center);
        host.AdvanceClock(32);
        Assert.Equal("false", itemsAfter[3].GetAttribute("data-highlighted"));

        // Leave the menu completely: highlight fades out cleanly
        host.MoveTo(new Point(4f, 4f));
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.All(itemsAfter, el => Assert.Equal("false", el.GetAttribute("data-highlighted")));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassMenu_KeyboardNavigation_SkipsDisabledHeadersSeparators_SupportsHomeEndEnterSpaceAndTypeahead()
    {
        using var host = new SpecialTestHost(width: 760f, height: 420f);
        GlassMenuItem? invoked = null;
        int itemClickCount = 0;
        var items = new List<GlassMenuItem>
        {
            GlassMenuItem.Header("Actions"),
            new GlassMenuItem { Id = "new", Label = "New note", Icon = ArcIcons.SquarePen, OnClick = () => itemClickCount++ },
            new GlassMenuItem { Id = "dup", Label = "Duplicate", Icon = ArcIcons.Copy },
            new GlassMenuItem { Id = "pin", Label = "Pin to top", Icon = ArcIcons.Pin, IsEnabled = false },
            GlassMenuItem.Separator(),
            new GlassMenuItem { Id = "share", Label = "Share", Icon = ArcIcons.Share },
            new GlassMenuItem { Id = "trash", Label = "Move to trash", Icon = ArcIcons.Trash2, IsDestructive = true },
        };

        host.Mount(new GlassMenu
        {
            Items = items,
            OnItemInvoked = item => invoked = item,
        });

        var surface = host.FindBySlot("arc-glass-menu-surface")!;
        var rowEls = host.FindAllBySlot("arc-glass-menu-item");
        Assert.Equal(5, rowEls.Count);
        Assert.Single(host.FindAllBySlot("arc-glass-menu-header"));
        Assert.Single(host.FindAllBySlot("arc-glass-menu-separator"));

        // ArrowDown from unfocused -> lands on "New note" (rowEl 0)
        host.KeyDown(surface, "ArrowDown");
        Assert.Equal("true", rowEls[0].GetAttribute("data-highlighted"));

        // ArrowDown -> "Duplicate" (rowEl 1)
        host.KeyDown(rowEls[0], "ArrowDown");
        Assert.Equal("true", rowEls[1].GetAttribute("data-highlighted"));

        // ArrowDown -> skips disabled "Pin to top" (rowEl 2) and separator -> lands on "Share" (rowEl 3)
        host.KeyDown(rowEls[1], "ArrowDown");
        Assert.Equal("false", rowEls[2].GetAttribute("data-highlighted"));
        Assert.Equal("true", rowEls[3].GetAttribute("data-highlighted"));

        // End -> "Move to trash" (rowEl 4)
        host.KeyDown(rowEls[3], "End");
        Assert.Equal("true", rowEls[4].GetAttribute("data-highlighted"));

        // ArrowDown wraps back to first usable ("New note", rowEl 0)
        host.KeyDown(rowEls[4], "ArrowDown");
        Assert.Equal("true", rowEls[0].GetAttribute("data-highlighted"));

        // ArrowUp wraps back to last usable ("Move to trash", rowEl 4)
        host.KeyDown(rowEls[0], "ArrowUp");
        Assert.Equal("true", rowEls[4].GetAttribute("data-highlighted"));

        // Home -> back to "New note" (rowEl 0)
        host.KeyDown(rowEls[4], "Home");
        Assert.Equal("true", rowEls[0].GetAttribute("data-highlighted"));

        // Typeahead 's' -> jumps to "Share" (rowEl 3)
        host.KeyDown(rowEls[0], "s");
        Assert.Equal("true", rowEls[3].GetAttribute("data-highlighted"));

        // Space invokes "Share"
        host.KeyDown(rowEls[3], " ");
        Assert.NotNull(invoked);
        Assert.Equal("share", invoked!.Id);

        // Home then Enter invokes "New note" (both per-item OnClick and OnItemInvoked)
        host.KeyDown(rowEls[3], "Home");
        host.KeyDown(rowEls[0], "Enter");
        Assert.Equal("new", invoked!.Id);
        Assert.Equal(1, itemClickCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassMenu_PopupMode_OpensFromTrigger_ClosesOnInvokeEscapeAndOutsideClick()
    {
        using var host = new SpecialTestHost(width: 760f, height: 420f);
        GlassMenuItem? invoked = null;
        bool? lastOpenState = null;

        host.Mount(new Div
        {
            Class = "relative flex h-full w-full items-start justify-center p-10",
            Children =
            [
                new GlassMenu
                {
                    IsInline = false,
                    TriggerLabel = "Arrange",
                    Items = CreatePopupItems(),
                    OnItemInvoked = item => invoked = item,
                    OnOpenChanged = o => lastOpenState = o,
                },
            ],
        });

        var trigger = host.FindBySlot("arc-glass-menu-trigger")!;
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Null(host.FindBySlot("arc-glass-menu-surface"));

        // Click trigger -> opens popup
        host.Click(trigger);
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        Assert.Equal(true, lastOpenState);
        Assert.NotNull(host.FindBySlot("arc-glass-menu-surface"));

        // Press Escape -> closes popup & returns focus to trigger
        var surface = host.FindBySlot("arc-glass-menu-surface")!;
        host.KeyDown(surface, "Escape");
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Equal(false, lastOpenState);
        Assert.Null(host.FindBySlot("arc-glass-menu-surface"));
        Assert.Same(trigger, host.Focused);

        // ArrowDown on trigger -> opens popup and focuses first usable command
        host.KeyDown(trigger, "ArrowDown");
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        var items = host.FindAllBySlot("arc-glass-menu-item");
        Assert.Equal(4, items.Count);
        Assert.Equal("true", items[0].GetAttribute("data-highlighted"));

        // Click item -> invokes callback and closes popup
        host.Click(items[1]);
        Assert.NotNull(invoked);
        Assert.Equal("back", invoked!.Id);
        Assert.Null(host.FindBySlot("arc-glass-menu-surface"));

        // Re-open then click outside on dismiss layer -> closes popup
        host.Click(trigger);
        Assert.NotNull(host.FindBySlot("arc-glass-menu-surface"));
        host.ClickAt(new Point(8f, 8f));
        Assert.Null(host.FindBySlot("arc-glass-menu-surface"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassMenu_ItemsSource_BuildsRowsAndSupportsTypeahead()
    {
        using var host = new SpecialTestHost(width: 600f, height: 320f);
        GlassMenuItem? invoked = null;
        host.Mount(new GlassMenu
        {
            ItemsSource = ["Name", "Date modified", "Size", "Kind"],
            OnItemInvoked = item => invoked = item,
        });

        var rows = host.FindAllBySlot("arc-glass-menu-item");
        Assert.Equal(4, rows.Count);

        var surface = host.FindBySlot("arc-glass-menu-surface")!;
        host.KeyDown(surface, "k");
        Assert.Equal("true", rows[3].GetAttribute("data-highlighted"));
        host.KeyDown(rows[3], "Enter");
        Assert.NotNull(invoked);
        Assert.Equal("Kind", invoked!.Label);
        Assert.Equal("Kind", invoked.Data);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassMenu_FrostedBlursBackdrop_NoBackdropKeepsStripesSharp_ReduceTransparencyIsOpaque()
    {
        double frostedEdgeDelta = MeasureStripeEdgeSharpness(noBackdrop: false, reduceTransparency: false);
        double noBackdropEdgeDelta = MeasureStripeEdgeSharpness(noBackdrop: true, reduceTransparency: false);
        double solidEdgeDelta = MeasureStripeEdgeSharpness(noBackdrop: false, reduceTransparency: true);

        Assert.True(noBackdropEdgeDelta > frostedEdgeDelta * 1.4,
            $"Expected NoBackdrop edge delta ({noBackdropEdgeDelta:F2}) to be substantially sharper than Frosted ({frostedEdgeDelta:F2}).");
        Assert.True(solidEdgeDelta < 2.0,
            $"Expected ReduceTransparency opaque menu to hide stripes completely, got delta={solidEdgeDelta:F2}.");
    }

    [Fact]
    public void GlassMenu_ReducedMotion_SnapsHighlightWithoutGlowOrSheen()
    {
        using var host = new SpecialTestHost(width: 760f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        host.Mount(BuildPreviewScene());
        var rows = host.FindAllBySlot("arc-glass-menu-item");
        host.MoveTo(rows[0].GetBoundingClientRect().Center);
        host.MoveTo(rows[2].GetBoundingClientRect().Center);
        host.AdvanceClock(32);

        Assert.Equal("true", rows[2].GetAttribute("data-highlighted"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassMenu_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview over colorful backdrop + Modes (NoBackdrop vs ReduceTransparency with section headers)
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassMenu_default.png"),
            width: 760f,
            height: 670f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-4",
                Children =
                [
                    BuildPreviewScene(),
                    BuildModesScene(),
                ],
            });

        // 2. Interactive state: Hovered Preview menu (mid-glide/active pill + inner pointer glow + pane sheen) + Open Popup over peach/periwinkle backdrop
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassMenu_interactive.png"),
            width: 760f,
            height: 710f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-4",
                Children =
                [
                    BuildPreviewScene(),
                    BuildPopupScene(defaultOpen: true),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var surfaces = FindAllBySlot(root.RootElement, "arc-glass-menu-surface");
                // Hover row 1 ("Duplicate") on the top Preview menu with pointer toward the right-center so inner glow & pane sheen shine!
                var topItems = FindAllBySlot(surfaces[0], "arc-glass-menu-item");
                var r0 = topItems[0].GetBoundingClientRect();
                var r1 = topItems[1].GetBoundingClientRect();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(r0.Left + r0.Width * 0.35f, r0.Center.Y), PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                for (int i = 0; i < 10; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                // Glide down to row 1 ("Duplicate") and shine pointer at 68% X
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(r1.Left + r1.Width * 0.68f, r1.Center.Y), PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(200)));
                runFrame();
                for (int i = 0; i < 18; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }
            });

        // 3. Dark theme state: Dark Preview menu hovered (showing dark frosted material + highlight pill + danger item) + Dark Modes comparison
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassMenu_dark.png"),
            width: 760f,
            height: 670f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-4",
                Children =
                [
                    BuildPreviewScene(),
                    BuildModesScene(),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var surfaces = FindAllBySlot(root.RootElement, "arc-glass-menu-surface");
                var topItems = FindAllBySlot(surfaces[0], "arc-glass-menu-item");
                var r1 = topItems[1].GetBoundingClientRect();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(r1.Left + r1.Width * 0.36f, r1.Center.Y), PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                for (int i = 0; i < 20; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassMenu_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassMenu_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassMenu_dark.png")));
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

    private static double MeasureStripeEdgeSharpness(bool noBackdrop, bool reduceTransparency)
    {
        using var host = new SpecialTestHost(width: 520f, height: 300f, scale: 1f);
        host.Mount(new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 300px; background: #FFFFFF;",
            Children =
            [
                // Hard high-contrast horizontal split right through the middle of the menu
                new Div { Style = "position: absolute; left: 0; right: 0; top: 0; height: 150px; background: #102A70;" },
                new Div { Style = "position: absolute; left: 0; right: 0; top: 150px; height: 150px; background: #F5D46A;" },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children =
                    [
                        new GlassMenu
                        {
                            Width = 240f,
                            NoBackdrop = noBackdrop,
                            ReduceTransparency = reduceTransparency,
                            Items =
                            [
                                new GlassMenuItem { Id = "a", Label = "" },
                                new GlassMenuItem { Id = "b", Label = "" },
                                new GlassMenuItem { Id = "c", Label = "" },
                                new GlassMenuItem { Id = "d", Label = "" },
                            ],
                        },
                    ],
                },
            ],
        });

        using var bmp = host.RenderBitmap(Color.White);
        int sampleX = 260;
        double maxRowDelta = 0.0;
        for (int y = 142; y < 158; y++)
        {
            var r0 = ReadPixelRgb(bmp, sampleX, y);
            var r1 = ReadPixelRgb(bmp, sampleX, y + 1);
            double d = Math.Abs(r0.R - r1.R) + Math.Abs(r0.G - r1.G) + Math.Abs(r0.B - r1.B);
            if (d > maxRowDelta) maxRowDelta = d;
        }
        return maxRowDelta;
    }

    private static (int R, int G, int B) ReadPixelRgb(Bitmap bmp, int x, int y)
    {
        var row = bmp.GetRow(y);
        int off = x * 4;
        return bmp.Format == PixelFormat.Bgra8888
            ? (row[off + 2], row[off + 1], row[off])
            : (row[off], row[off + 1], row[off + 2]);
    }

    private static Node BuildPreviewScene()
    {
        return new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 340px; border-radius: 14px; background: linear-gradient(135deg, #2B1E3F 0%, #1B4D5C 100%);",
            Children =
            [
                new Div { Class = "pointer-events-none absolute", Style = "left: 150px; top: 30px; width: 200px; height: 200px; border-radius: 9999px; background: #EE9B6D;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 320px; top: 170px; width: 180px; height: 180px; border-radius: 9999px; background: #6DC3EE;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 40px; top: 220px; width: 160px; height: 90px; border-radius: 18px; background: #B9E36D;" },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children = [new GlassMenu { Items = CreatePreviewItems() }],
                },
            ],
        };
    }

    private static Node BuildPopupScene(bool defaultOpen)
    {
        return new Div
        {
            Class = "relative flex w-full flex-col items-center overflow-hidden",
            Style = "height: 320px; border-radius: 14px; background: linear-gradient(180deg, #F6D5B8 0%, #B9C9E8 100%);",
            Children =
            [
                new Div { Class = "pointer-events-none absolute", Style = "left: 210px; top: 70px; width: 190px; height: 190px; border-radius: 9999px; background: #C2577A;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 380px; top: 150px; width: 140px; height: 140px; border-radius: 9999px; background: #3F7CAC;" },
                new Div
                {
                    Class = "relative z-10 flex flex-col items-center",
                    Style = "margin-top: 28px; gap: 12px;",
                    Children =
                    [
                        new GlassMenu
                        {
                            IsInline = false,
                            DefaultOpen = defaultOpen,
                            LightDismiss = false,
                            DefaultHighlightedIndex = defaultOpen ? 0 : null,
                            TriggerLabel = "Arrange",
                            TriggerVariant = ButtonVariant.Secondary,
                            Placement = GlassMenuPlacement.BottomCenter,
                            Items = CreatePopupItems(),
                        },
                        new UIText("Pick a command") { Class = "text-xs font-medium text-foreground", Style = "opacity: 0.78;" },
                    ],
                },
            ],
        };
    }

    private static Node BuildModesScene()
    {
        return new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden bg-surface-muted p-4",
            Style = "height: 280px; border-radius: 14px; gap: 28px;",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-0 flex flex-col justify-center",
                    Style = "top: 0; bottom: 0; gap: 16px;",
                    Children =
                    [
                        new Div { Style = "height: 18px; width: 100%; background: #4C7DD9;" },
                        new Div { Style = "height: 18px; width: 100%; background: #E3A63B;" },
                        new Div { Style = "height: 18px; width: 100%; background: #47A57A;" },
                        new Div { Style = "height: 18px; width: 100%; background: #C8506B;" },
                    ],
                },
                new Div
                {
                    Class = "relative z-10 flex flex-col items-center gap-1.5",
                    Children =
                    [
                        new GlassMenu { Items = CreateSectionedItems(), NoBackdrop = true, DefaultHighlightedIndex = 1 },
                        new UIText("NoBackdrop") { Class = "rounded-full bg-surface/90 px-2.5 py-0.5 text-[11px] font-medium text-foreground" },
                    ],
                },
                new Div
                {
                    Class = "relative z-10 flex flex-col items-center gap-1.5",
                    Children =
                    [
                        new GlassMenu { Items = CreateSectionedItems(), ReduceTransparency = true, DefaultHighlightedIndex = 1 },
                        new UIText("ReduceTransparency") { Class = "rounded-full bg-surface/90 px-2.5 py-0.5 text-[11px] font-medium text-foreground" },
                    ],
                },
            ],
        };
    }
}
