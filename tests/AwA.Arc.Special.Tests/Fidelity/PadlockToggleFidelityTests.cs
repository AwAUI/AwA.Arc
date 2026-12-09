using System;
using System.Collections.Generic;
using System.IO;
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
public sealed class PadlockToggleFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void PadlockTogglePhysics_TwoPhaseLocking_ImpactIgnition_AndUnlockCollar()
    {
        var physics = new PadlockTogglePhysics();
        physics.SnapToState(locked: false, isFocusVisible: false);

        Assert.Equal(1.0, physics.ShackleTravel, 4);
        Assert.Equal(PadlockTogglePhysics.OpenSwivelAngle, physics.SwivelAngle, 4);
        Assert.Equal(0.0, physics.GlowLevel, 4);
        Assert.Equal(1.0, physics.LabelRollProgress, 4);

        // Trigger lock under full motion.
        physics.OnLockedStateChanged(locked: true, isFullMotion: true, isFocusVisible: false, out bool immediateSnap);
        Assert.False(immediateSnap);

        bool sawAlignmentHover = false;
        bool sawLockImpact = false;
        double maxGlow = 0;
        double maxBodyDip = 0;
        double maxSquash = 0;
        double maxRing = 0;
        double maxGlint = 0;
        bool sawLabelRolling = false;
        int snapCount = 0;

        for (int i = 0; i < 120; i++)
        {
            var outcome = physics.StepFrame(1.0 / 60.0, locked: true, isFullMotion: true, isFocusVisible: false, isVisibleAndMounted: true);
            if (Math.Abs(physics.SwivelAngle) > PadlockTogglePhysics.AlignmentAngle)
            {
                Assert.True(physics.ShackleTravel >= PadlockTogglePhysics.RestOnBodyTravel - 0.001,
                    $"Misaligned shackle must hover >= {PadlockTogglePhysics.RestOnBodyTravel}, got {physics.ShackleTravel}");
                sawAlignmentHover = true;
            }
            if (outcome.SnappedLocked == true)
            {
                snapCount++;
                sawLockImpact = true;
            }
            maxGlow = Math.Max(maxGlow, physics.GlowLevel);
            maxBodyDip = Math.Max(maxBodyDip, physics.BodyBounceOffset);
            maxSquash = Math.Max(maxSquash, physics.BodySquash);
            maxRing = Math.Max(maxRing, physics.RingProgress);
            maxGlint = Math.Max(maxGlint, physics.GlintProgress);
            if (physics.LabelRollProgress > 0.05 && physics.LabelRollProgress < 0.95)
            {
                sawLabelRolling = true;
            }
        }

        Assert.True(sawAlignmentHover, "Expected Phase 1 swivel alignment hover before dropping into socket.");
        Assert.True(sawLockImpact, "Expected physical lock impact snap.");
        Assert.Equal(1, snapCount);
        Assert.True(maxGlow > 1.05, $"Expected keyhole glow to overshoot past 1.0 on impact, got {maxGlow}");
        Assert.True(maxBodyDip > 0.015, $"Expected downward body dip on impact, got {maxBodyDip}");
        Assert.True(maxSquash > 0.04, $"Expected body squash impulse on impact, got {maxSquash}");
        Assert.True(maxRing > 0.5, $"Expected expanding shockwave ring, maxRing={maxRing}");
        Assert.True(maxGlint > 0.5, $"Expected sweeping specular glint, maxGlint={maxGlint}");
        Assert.True(sawLabelRolling, "Expected label roll animation on lock impact.");

        // Settled locked pose.
        Assert.Equal(0.0, physics.ShackleTravel, 2);
        Assert.Equal(0.0, physics.SwivelAngle, 1);
        Assert.InRange(physics.GlowLevel, 0.96, 1.04);
        Assert.Equal(1.0, physics.LabelRollProgress, 4);

        // Trigger unlock: shackle pops to collar (1.0), fires Snapped(false), then swivels open to 148 deg.
        physics.OnLockedStateChanged(locked: false, isFullMotion: true, isFocusVisible: false, out immediateSnap);
        Assert.False(immediateSnap);

        int unlockSnapCount = 0;
        for (int i = 0; i < 120; i++)
        {
            var outcome = physics.StepFrame(1.0 / 60.0, locked: false, isFullMotion: true, isFocusVisible: false, isVisibleAndMounted: true);
            if (outcome.SnappedLocked == false)
            {
                unlockSnapCount++;
            }
        }

        Assert.Equal(1, unlockSnapCount);
        Assert.Equal(1.0, physics.ShackleTravel, 2);
        Assert.InRange(physics.SwivelAngle, 146.0, 150.0);
        Assert.InRange(physics.GlowLevel, 0.0, 0.05);
    }

    [Fact]
    public void PadlockTogglePalette_ResolvesNeutralThemeAccentToSapphireBlue()
    {
        var neutralLight = (ArcThemeState.Default with { Appearance = ArcAppearance.Light, AccentPreset = ArcAccentPreset.Neutral }).ResolveTokens();
        var lightPal = PadlockTogglePalette.Create(isDarkMode: false, neutralLight, explicitAccent: null);
        Assert.Equal(lightPal.DefaultKeyholeAccent, lightPal.ResolvedAccent);

        var neutralDark = (ArcThemeState.Default with { Appearance = ArcAppearance.Dark, AccentPreset = ArcAccentPreset.Neutral }).ResolveTokens();
        var darkPal = PadlockTogglePalette.Create(isDarkMode: true, neutralDark, explicitAccent: null);
        Assert.Equal(darkPal.DefaultKeyholeAccent, darkPal.ResolvedAccent);

        var blueTokens = (ArcThemeState.Default with { Appearance = ArcAppearance.Light, AccentPreset = ArcAccentPreset.Blue }).ResolveTokens();
        var bluePal = PadlockTogglePalette.Create(isDarkMode: false, blueTokens, explicitAccent: null);
        Assert.Equal(blueTokens.Accent, bluePal.ResolvedAccent);

        var explicitGreen = Oklch.ToColor(0.64, 0.19, 152);
        var overridePal = PadlockTogglePalette.Create(isDarkMode: false, blueTokens, explicitAccent: explicitGreen);
        Assert.Equal(explicitGreen, overridePal.ResolvedAccent);
    }

    [Fact]
    public void PadlockToggle_Click_Drag_Keyboard_ReadOnlyRattle_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 600f, height: 480f);
        var changes = new List<bool>();
        var snaps = new List<bool>();

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-8",
            Children =
            [
                new PadlockToggle
                {
                    OnLockedChanged = v => changes.Add(v),
                    OnSnapped = v => snaps.Add(v),
                },
            ],
        });

        var surface = host.FindBySlot("arc-padlock-toggle")!;
        Assert.IsType<DrawingSurfaceElement>(surface);
        Assert.Equal("unlocked", surface.GetAttribute("data-state"));
        Assert.Equal("false", surface.GetAttribute("aria-checked"));

        // 1. Click locks the padlock and fires Snapped(true) when impact lands.
        host.Click(surface);
        Assert.Equal([true], changes);
        Assert.Equal("locked", surface.GetAttribute("data-state"));
        Assert.Equal("true", surface.GetAttribute("aria-checked"));
        Assert.Empty(snaps); // Impact hasn't landed yet under Full motion!

        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal([true], snaps);
        Assert.Same(surface, host.FindBySlot("arc-padlock-toggle"));

        // 2. Vertical drag UP pulls the locked shackle past release threshold -> unlocks!
        var rect = surface.GetBoundingClientRect();
        var start = new Point(rect.Center.X, rect.Center.Y);
        host.PointerDown(start);
        host.AdvanceClock(16);
        host.PointerMove(new Point(start.X, start.Y - 12f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(start.X, start.Y - 60f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(start.X, start.Y - 60f));
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal([true, false], changes);
        Assert.Equal([true, false], snaps);
        Assert.Equal("unlocked", surface.GetAttribute("data-state"));
        Assert.Same(surface, host.FindBySlot("arc-padlock-toggle"));

        // 3. Keyboard: ArrowDown locks, ArrowUp unlocks, Enter toggles, Space press+release toggles.
        surface.Focus();
        host.KeyDown(surface, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("locked", surface.GetAttribute("data-state"));

        host.KeyDown(surface, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal("unlocked", surface.GetAttribute("data-state"));

        host.KeyDown(surface, PhysicalKey.Enter, "Enter");
        Assert.Equal("locked", surface.GetAttribute("data-state"));

        // Hold Space down -> pressed=true, release Space -> toggles!
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Space, KeyModifiers.None, false, 0, host.Clock.Now, " "));
        host.Frame();
        Assert.Equal("true", surface.GetAttribute("data-pressed"));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Space, KeyModifiers.None, false, 0, host.Clock.Now + TimeSpan.FromMilliseconds(16), " "));
        host.Frame();
        Assert.Equal("unlocked", surface.GetAttribute("data-state"));

        // Hover across padlock without DOM rebuilds.
        host.MoveTo(new Point(rect.Left + rect.Width * 0.8f, rect.Top + rect.Height * 0.3f));
        for (int i = 0; i < 12; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Same(surface, host.FindBySlot("arc-padlock-toggle"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PadlockToggle_ReadOnlyRattlesWithoutToggling_AndDisabledIgnoresInput()
    {
        using var host = new SpecialTestHost(width: 600f, height: 480f);
        bool changed = false;

        host.Mount(new Div
        {
            Class = "flex items-center justify-center gap-8 p-8",
            Children =
            [
                new PadlockToggle
                {
                    DefaultLocked = true,
                    IsReadOnly = true,
                    Size = 104f,
                    OnLockedChanged = _ => changed = true,
                },
                new PadlockToggle
                {
                    DefaultLocked = false,
                    Disabled = true,
                    Size = 104f,
                    OnLockedChanged = _ => changed = true,
                },
            ],
        });

        var locks = host.FindAllBySlot("arc-padlock-toggle");
        Assert.Equal(2, locks.Count);

        var readOnlyEl = locks[0];
        var disabledEl = locks[1];

        host.Click(readOnlyEl);
        host.KeyDown(readOnlyEl, PhysicalKey.Space, " ");
        host.AdvanceClock(64);
        Assert.False(changed);
        Assert.Equal("locked", readOnlyEl.GetAttribute("data-state"));
        Assert.Equal("true", readOnlyEl.GetAttribute("aria-readonly"));

        host.Click(disabledEl);
        host.AdvanceClock(32);
        Assert.False(changed);
        Assert.Equal("unlocked", disabledEl.GetAttribute("data-state"));
        Assert.Equal("true", disabledEl.GetAttribute("aria-disabled"));
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void PadlockToggle_ReducedAndOffMotion_SnapsImmediately(ArcMotionLevel level)
    {
        using var host = new SpecialTestHost(width: 480f, height: 400f);
        var snaps = new List<bool>();

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-6",
            Children =
            [
                new PadlockToggle
                {
                    MotionLevel = level,
                    OnSnapped = v => snaps.Add(v),
                },
            ],
        });

        var surface = host.FindBySlot("arc-padlock-toggle")!;
        host.Click(surface);

        // Under Reduced/Off motion, OnSnapped fires immediately with zero clock advancement!
        Assert.Equal([true], snaps);
        Assert.Equal("locked", surface.GetAttribute("data-state"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PadlockToggle_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Unlocked ("Public") + Locked ("Private") + Read-only & Compact ShowLabel=False
        RenderVisualShot(
            Path.Combine(ShotDir, "PadlockToggle_default.png"),
            width: 1040f,
            height: 480f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 32px;",
                Children =
                [
                    WrapCard(new PadlockToggle
                    {
                        DefaultLocked = false,
                        Size = 132f,
                    }),
                    WrapCard(new PadlockToggle
                    {
                        DefaultLocked = true,
                        Size = 132f,
                    }),
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap: 16px;",
                        Children =
                        [
                            WrapCard(new PadlockToggle
                            {
                                IsLocked = true,
                                IsReadOnly = true,
                                Size = 88f,
                                LockedLabel = "Org enforced",
                                LockedDescription = "Locked by security policy",
                            }),
                            WrapCard(new Div
                            {
                                Class = "flex flex-col items-center",
                                Style = "gap: 8px;",
                                Children =
                                [
                                    new PadlockToggle
                                    {
                                        DefaultLocked = true,
                                        ShowLabel = false,
                                        Size = 72f,
                                        Label = "Vault privacy",
                                    },
                                    new UIText("Compact (ShowLabel=False)") { Class = "text-xs text-secondary" },
                                ],
                            }),
                        ],
                    },
                ],
            });

        // 2. Interactive Light state: Mid-impact lock ignition (shockwave ring + specular glint + hot keyhole + rolling caption)
        //    on the left, AND mid-swivel closing (~60 deg 3D projection + visible beveled short leg & socket) on the right!
        RenderVisualShot(
            Path.Combine(ShotDir, "PadlockToggle_interactive.png"),
            width: 780f,
            height: 420f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 44px;",
                Children =
                [
                    WrapCard(new PadlockToggle
                    {
                        DefaultLocked = false,
                        Size = 132f,
                    }),
                    WrapCard(new PadlockToggle
                    {
                        DefaultLocked = false,
                        Size = 132f,
                        LockedLabel = "Swiveling",
                        UnlockedLabel = "Closing",
                        LockedDescription = "3D-projected shackle aligning",
                        UnlockedDescription = "3D-projected shackle aligning",
                    }),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var locks = FindAllBySlot(root.RootElement, "arc-padlock-toggle");

                // Click left padlock to start locking; advance ~310ms so it hits floor stop and is mid-shockwave + mid-glint + rolling caption!
                ClickElement(root, locks[0], TimeSpan.FromMilliseconds(16));
                runFrame();
                for (int i = 0; i < 16; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Now click right padlock and advance ~75ms so it's caught right mid-swivel (3D-projected ~65° arch with exposed tip & socket well)!
                ClickElement(root, locks[1], TimeSpan.FromMilliseconds(280));
                runFrame();
                for (int i = 0; i < 5; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Dark brushed-steel unlocked ("Public"), dark locked ("Private") with glowing sapphire keyhole,
        //    and dark emerald-accent locked padlock!
        RenderVisualShot(
            Path.Combine(ShotDir, "PadlockToggle_dark.png"),
            width: 980f,
            height: 440f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 32px;",
                Children =
                [
                    WrapCard(new PadlockToggle
                    {
                        DefaultLocked = false,
                        Size = 132f,
                    }),
                    WrapCard(new PadlockToggle
                    {
                        DefaultLocked = true,
                        Size = 132f,
                    }),
                    WrapCard(new PadlockToggle
                    {
                        DefaultLocked = true,
                        Size = 108f,
                        AccentColor = Oklch.ToColor(0.72, 0.19, 152),
                        LockedLabel = "Encrypted",
                        LockedDescription = "End-to-end vault active",
                    }),
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "PadlockToggle_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "PadlockToggle_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "PadlockToggle_dark.png")));
    }

    private static Node WrapCard(Node content) => new Div
    {
        Class = "flex items-center justify-center rounded-panel border border-border-subtle bg-surface-muted",
        Style = "padding: 20px 24px;",
        Children = [content],
    };

    private static void ClickElement(UIRoot root, Element element, TimeSpan time)
    {
        var center = element.GetBoundingClientRect().Center;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, center, PointerButtons.None, PointerButtons.None, KeyModifiers.None, time));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, center, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, time + TimeSpan.FromMilliseconds(2)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, center, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, time + TimeSpan.FromMilliseconds(4)));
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
