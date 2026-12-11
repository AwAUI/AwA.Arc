using System;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// Extreme performance &amp; zero-per-frame-DOM-rebuild verification for the core retained
/// <see cref="DrawingSurface"/> components: <see cref="SignaturePad"/>, <see cref="ThemeSwitcher"/>,
/// <see cref="IconMorph"/>, and <see cref="ArcStrokeDraw"/> / <see cref="ArcSpringWidth"/> /
/// <see cref="ArcSpringDisclosure"/> in <c>ArcMotionPrimitives.cs</c>.
/// </summary>
[Collection("ArcTheme")]
public sealed class CoreDrawingSurfacePerfTests
{
    [Fact]
    public void SignaturePad_SixtyPointDragStroke_CausesZeroDomRebuilds_AndRetainsDrawingSurface()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        int changeCount = 0;
        var pad = new SignaturePad
        {
            Width = 420,
            Height = 160,
            OnChanged = () => changeCount++,
        };

        host.Mount(new Div
        {
            Class = "p-6",
            Children = [pad],
        });

        var surfaceEl = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var rect = surfaceEl.GetBoundingClientRect();
        Assert.True(rect.Width >= 400f && rect.Height >= 150f);
        Assert.True(pad.IsEmpty);
        Assert.Equal(0, pad.StrokeCount);

        int buildsBeforeDrag = pad.BuildCount;
        int paintsBeforeDrag = pad.PaintCount;

        // PointerDown + 60 PointerMove samples across the canvas -> strictly 0 DOM rebuilds!
        host.PointerDown(new Point(rect.Left + 16f, rect.Top + 80f));
        Assert.False(pad.IsEmpty);
        Assert.Equal(buildsBeforeDrag, pad.BuildCount);

        for (int i = 1; i <= 60; i++)
        {
            float x = rect.Left + 16f + i * 6f;
            float y = rect.Top + 80f + MathF.Sin(i * 0.25f) * 42f;
            host.PointerMove(new Point(x, y));
        }

        // All 60 move samples painted directly on the retained DrawingSurface with ZERO Build() calls!
        Assert.Equal(buildsBeforeDrag, pad.BuildCount);
        Assert.True(pad.PaintCount > paintsBeforeDrag + 30,
            $"Expected retained DrawingSurface to repaint incrementally during 60-point drag, got {pad.PaintCount - paintsBeforeDrag} paints.");
        Assert.Same(surfaceEl, host.FindAll(static e => e is DrawingSurfaceElement).Single());

        // PointerUp commits the stroke (1 Build to update toolbar/buttons + fire OnChanged)
        host.PointerUp(new Point(rect.Left + 376f, rect.Top + 80f));
        Assert.Equal(1, changeCount);
        Assert.Equal(1, pad.StrokeCount);
        Assert.False(pad.IsEmpty);
        Assert.Equal(buildsBeforeDrag + 1, pad.BuildCount);
        Assert.Same(surfaceEl, host.FindAll(static e => e is DrawingSurfaceElement).Single());

        // Render pixels & verify Undo / Clear still work identically
        using (var bmp = host.RenderBitmap(Color.White))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 100);
        }

        // Second 60-point stroke should also cause 0 DOM rebuilds during drag
        int buildsBeforeSecondDrag = pad.BuildCount;
        host.PointerDown(new Point(rect.Left + 24f, rect.Top + 40f));
        for (int i = 1; i <= 60; i++)
        {
            host.PointerMove(new Point(rect.Left + 24f + i * 5f, rect.Top + 40f + MathF.Cos(i * 0.2f) * 28f));
        }
        Assert.Equal(buildsBeforeSecondDrag, pad.BuildCount);
        host.PointerUp(new Point(rect.Left + 324f, rect.Top + 40f));
        Assert.Equal(2, pad.StrokeCount);
        Assert.Equal(2, changeCount);

        pad.Undo();
        host.Frame();
        Assert.Equal(1, pad.StrokeCount);
        Assert.Equal(3, changeCount);

        pad.Clear();
        host.Frame();
        Assert.Equal(0, pad.StrokeCount);
        Assert.True(pad.IsEmpty);
        Assert.Equal(4, changeCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ThemeSwitcher_ToggleTransition_CausesZeroPerFrameDomRebuilds_AndStopsClockOnSettleAndUnmount()
    {
        using var host = new ArcTestHost(width: 640f, height: 400f);
        var switcher = new ThemeSwitcher
        {
            Transition = ThemeSwitcherVariant.Reveal,
            Text = "Switch theme",
        };

        host.Mount(new Div
        {
            Class = "p-8 flex items-center justify-center",
            Children = [switcher],
        });

        Assert.False(switcher.IsTransitionRunning);
        var trigger = host.FindAll(static e => e.GetAttribute("data-transition") is not null).Single();
        host.Click(trigger);

        Assert.Equal(ArcAppearance.Dark, ArcThemeManager.Current.Appearance);
        Assert.True(switcher.IsTransitionRunning);

        var overlaySurface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        int buildsAtStart = switcher.BuildCount;
        int paintsAtStart = switcher.PaintCount;

        // Advance through 24 intermediate animation frames (~384 ms < 480 ms Considered duration):
        // ZERO DOM rebuilds on ThemeSwitcher, retained DrawingSurfaceElement, active repaints!
        for (int frame = 0; frame < 24; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsAtStart, switcher.BuildCount);
        Assert.True(switcher.PaintCount > paintsAtStart + 10,
            $"Expected per-frame DrawingSurface repaints, got {switcher.PaintCount - paintsAtStart}.");
        Assert.Same(overlaySurface, host.FindAll(static e => e is DrawingSurfaceElement).Single());

        // Advance past 480 ms settle: overlay unmounts cleanly and UIClock stops immediately
        host.AdvanceClock(200);
        Assert.False(switcher.IsTransitionRunning);
        Assert.Null(host.FindBySlot("arc-theme-transition"));
        Assert.Equal(0, host.Clock.PendingCount);

        int paintsAfterSettle = switcher.PaintCount;
        int buildsAfterSettle = switcher.BuildCount;
        for (int i = 0; i < 15; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(paintsAfterSettle, switcher.PaintCount);
        Assert.Equal(buildsAfterSettle, switcher.BuildCount);

        // Start a second transition and unmount mid-flight -> clock stops immediately!
        var show = new State<bool>(true);
        ThemeSwitcher? secondSwitcher = null;
        host.Mount(() =>
        {
            if (!show.Value) return new Div();
            secondSwitcher ??= new ThemeSwitcher { Transition = ThemeSwitcherVariant.Eclipse };
            return new Div { Class = "p-8", Children = [secondSwitcher] };
        });

        var secondTrigger = host.FindAll(static e => e.GetAttribute("data-transition") is not null).Single();
        host.Click(secondTrigger);
        Assert.True(secondSwitcher!.IsTransitionRunning);
        host.AdvanceClock(64);
        Assert.True(secondSwitcher.IsTransitionRunning);

        show.Value = false;
        host.Frame();
        Assert.False(secondSwitcher.IsTransitionRunning);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void IconMorph_ToggleAnimation_CausesZeroPerFrameDomRebuilds_AndStopsClockOnSettleAndUnmount()
    {
        using var host = new ArcTestHost(width: 320f, height: 240f);
        var toggled = new State<bool>(false);
        var show = new State<bool>(true);
        IconMorph? morph = null;

        host.Mount(() =>
        {
            if (!show.Value) return new Div();
            var instance = new IconMorph
            {
                Icon = ArcIcons.Menu,
                SecondaryIcon = ArcIcons.X,
                IsToggled = toggled.Value,
                OnClick = _ => toggled.Value = !toggled.Value,
                Size = ControlSize.Large,
            };
            morph ??= instance;
            return new Div { Class = "p-8", Children = [instance] };
        });

        Assert.NotNull(morph);
        Assert.False(morph!.IsAnimating);
        Assert.Equal(0, host.Clock.PendingCount);

        var surfaceEl = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        using var beforeBmp = host.RenderBitmap();

        // Trigger toggle -> single prop-change Build(), then spring runs strictly via DrawingSurface.InvalidatePaint()
        var btn = host.FindBySlot("arc-icon-morph")!;
        host.Click(btn);
        Assert.True(toggled.Value);
        Assert.True(morph.IsAnimating);

        int buildsAfterToggle = morph.BuildCount;
        int paintsAfterToggle = morph.PaintCount;

        // Advance through mid-morph spring frames -> ZERO DOM rebuilds!
        for (int frame = 0; frame < 8; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsAfterToggle, morph.BuildCount);
        Assert.True(morph.PaintCount > paintsAfterToggle + 4,
            $"Expected mid-morph DrawingSurface paints, got {morph.PaintCount - paintsAfterToggle}.");
        Assert.Same(surfaceEl, host.FindAll(static e => e is DrawingSurfaceElement).Single());

        // Advance to spring settle -> still ZERO DOM rebuilds, clock stops immediately!
        for (int frame = 0; frame < 60; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsAfterToggle, morph.BuildCount);
        Assert.False(morph.IsAnimating);
        Assert.Equal(1.0, morph.MorphProgress, 3);
        Assert.Equal(0, host.Clock.PendingCount);

        using var afterBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountDifferentPixels(beforeBmp, afterBmp) > 5);

        // Advancing clock after settle causes ZERO extra paints & ZERO DOM rebuilds
        int paintsAtRest = morph.PaintCount;
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(paintsAtRest, morph.PaintCount);
        Assert.Equal(buildsAfterToggle, morph.BuildCount);

        // Toggle back and unmount mid-flight -> clock stops immediately in OnUnmount()
        toggled.Value = false;
        host.Frame();
        Assert.True(morph.IsAnimating);
        host.AdvanceClock(48);
        Assert.True(morph.IsAnimating);

        show.Value = false;
        host.Frame();
        Assert.False(morph.IsAnimating);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ArcMotionPrimitives_StrokeDraw_SpringWidth_And_SpringDisclosure_ZeroPerFrameDomRebuildsAndCleanUnmount()
    {
        // 1. ArcStrokeDraw uses retained DrawingSurface with ZERO per-frame DOM rebuilds and stops clock on settle & unmount
        using (var host = new ArcTestHost(width: 520f, height: 320f))
        {
            var showStroke = new State<bool>(true);
            ArcStrokeDraw? strokeDraw = null;

            host.Mount(() => new Div
            {
                Class = "p-6",
                Children =
                [
                    showStroke.Value
                        ? (strokeDraw ??= new ArcStrokeDraw
                        {
                            PathData = "M20 6 9 17l-5-5",
                            Size = 20f,
                            StrokeWidth = 2.0f,
                            Spring = ArcSpring.Snappy,
                        })
                        : new Fragment(),
                ],
            });

            Assert.NotNull(strokeDraw);
            var strokeSurface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
            Assert.True(strokeDraw!.IsAnimating);
            int strokeBuilds = strokeDraw.BuildCount;
            int strokePaints = strokeDraw.PaintCount;

            for (int i = 0; i < 6; i++) host.AdvanceClock(16);
            Assert.Equal(strokeBuilds, strokeDraw.BuildCount);
            Assert.True(strokeDraw.PaintCount > strokePaints);
            Assert.Same(strokeSurface, host.FindAll(static e => e is DrawingSurfaceElement).Single());

            for (int i = 0; i < 50; i++) host.AdvanceClock(16);
            Assert.Equal(strokeBuilds, strokeDraw.BuildCount);
            Assert.False(strokeDraw.IsAnimating);
            Assert.Equal(1.0, strokeDraw.Progress, 3);
            Assert.Equal(0, host.Clock.PendingCount);

            // Remount a fresh ArcStrokeDraw and unmount mid-animation -> clock stops immediately!
            showStroke.Value = false;
            host.Frame();
            strokeDraw = null;
            showStroke.Value = true;
            host.Frame();
            Assert.True(strokeDraw!.IsAnimating);
            host.AdvanceClock(32);
            Assert.True(strokeDraw.IsAnimating);

            showStroke.Value = false;
            host.Frame();
            Assert.False(strokeDraw.IsAnimating);
            Assert.Equal(0, host.Clock.PendingCount);
            Assert.Empty(host.Diagnostics);
        }

        // 2. ArcSpringWidth & ArcSpringDisclosure animate smoothly with ZERO per-frame DOM rebuilds and clean unmount
        using (var host = new ArcTestHost(width: 520f, height: 320f))
        {
            var widthKey = new State<string>("a");
            var open = new State<bool>(false);
            var show = new State<bool>(true);
            ArcSpringWidth? springWidth = null;
            ArcSpringDisclosure? disclosure = null;

            host.Mount(() =>
            {
                if (!show.Value) return new Div();
                var sw = new ArcSpringWidth
                {
                    ContentKey = widthKey.Value,
                    Children = [new Text(widthKey.Value == "a" ? "Save" : "Saved changes cleanly")],
                };
                springWidth ??= sw;
                var disc = new ArcSpringDisclosure
                {
                    IsOpen = open.Value,
                    Children = [new Div { Class = "h-20", Children = [new Text("Disclosure panel")] }],
                };
                disclosure ??= disc;
                return new Div { Class = "flex flex-col items-start gap-4 p-6", Children = [sw, disc] };
            });

            Assert.NotNull(springWidth);
            Assert.NotNull(disclosure);
            Assert.False(springWidth!.IsAnimating);
            Assert.False(disclosure!.IsAnimating);

            widthKey.Value = "b";
            open.Value = true;
            host.Frame();

            Assert.True(springWidth.IsAnimating);
            Assert.True(disclosure.IsAnimating);
            int swBuilds = springWidth.BuildCount;
            int discBuilds = disclosure.BuildCount;

            // Mid-flight frames: ZERO DOM rebuilds on either primitive!
            for (int i = 0; i < 12; i++) host.AdvanceClock(16);
            Assert.Equal(swBuilds, springWidth.BuildCount);
            Assert.Equal(discBuilds, disclosure.BuildCount);

            // Settle cleanly & stop all timers
            for (int i = 0; i < 80; i++) host.AdvanceClock(16);
            Assert.False(springWidth.IsAnimating);
            Assert.False(disclosure.IsAnimating);
            Assert.Equal(0, host.Clock.PendingCount);

            // Start collapse + shrink and unmount mid-flight -> clocks stop immediately!
            widthKey.Value = "a";
            open.Value = false;
            host.Frame();
            Assert.True(springWidth.IsAnimating);
            Assert.True(disclosure.IsAnimating);
            host.AdvanceClock(32);

            show.Value = false;
            host.Frame();
            Assert.False(springWidth.IsAnimating);
            Assert.False(disclosure.IsAnimating);
            Assert.Equal(0, host.Clock.PendingCount);
            Assert.Empty(host.Diagnostics);
        }
    }
}
