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

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class KeycapKeyboardFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void KeycapKeyboardLayout_MatchesOfficialBoardsAndShortcutParser()
    {
        // Compact 60% Mac: 5 rows, 60 keys (14 + 14 + 13 + 12 + 7), 15u wide, accent = Enter
        var compactMac = KeycapKeyboardLayout.Board(KeycapLayout.Compact, mac: true, functionRow: false);
        Assert.Equal(5, compactMac.Rows);
        Assert.Equal(60, compactMac.Keys.Length);
        Assert.Equal(15.0, compactMac.Units, 4);
        Assert.Equal(PhysicalKey.Enter, compactMac.Keys[compactMac.AccentIndex].Physical);
        Assert.Contains(compactMac.Keys, static k => k.Label == "cmd" && k.Physical == PhysicalKey.MetaLeft);
        Assert.Contains(compactMac.Keys, static k => k.Label == "opt" && k.Physical == PhysicalKey.AltLeft);

        // Compact 60% Windows + Function row: 6 rows, 73 keys (13 fn + 60), 15u wide
        var compactWinFn = KeycapKeyboardLayout.Board(KeycapLayout.Compact, mac: false, functionRow: true);
        Assert.Equal(6, compactWinFn.Rows);
        Assert.Equal(73, compactWinFn.Keys.Length);
        Assert.Equal(15.0, compactWinFn.Units, 4);
        Assert.Equal(PhysicalKey.Escape, compactWinFn.Keys[0].Physical);
        Assert.Equal(PhysicalKey.F12, compactWinFn.Keys[12].Physical);
        Assert.Contains(compactWinFn.Keys, static k => k.Label == "win" && k.Physical == PhysicalKey.MetaLeft);
        Assert.Contains(compactWinFn.Keys, static k => k.Label == "alt" && k.Physical == PhysicalKey.AltLeft);

        // Letters board: 4 rows, 29 keys (10 + 9 + 9 + 1), 10u wide, accent = Space
        var letters = KeycapKeyboardLayout.Board(KeycapLayout.Letters, mac: true, functionRow: true);
        Assert.Equal(4, letters.Rows);
        Assert.Equal(29, letters.Keys.Length);
        Assert.Equal(10.0, letters.Units, 4);
        Assert.Equal(PhysicalKey.Space, letters.Keys[letters.AccentIndex].Physical);

        // Custom MacroPad row
        var macro = KeycapKeyboardLayout.Custom([KeycapKeyboardLayout.Tokens("g o ! backspace")]);
        Assert.Equal(1, macro.Rows);
        Assert.Equal(4, macro.Keys.Length);
        Assert.Equal(4.5, macro.Units, 4);
        Assert.Equal(-1, macro.AccentIndex);

        // Shortcut parser: text, Mac symbols, Ctrl++, F-keys, punctuation
        Assert.True(KeycapKeyboardLayout.TryParse("Ctrl+Shift+P", out var mods, out var key));
        Assert.Equal(KeyModifiers.Control | KeyModifiers.Shift, mods);
        Assert.Equal(PhysicalKey.KeyP, key);

        Assert.True(KeycapKeyboardLayout.TryParse("⇧⌘P", out mods, out key));
        Assert.Equal(KeyModifiers.Shift | KeyModifiers.Meta, mods);
        Assert.Equal(PhysicalKey.KeyP, key);

        Assert.True(KeycapKeyboardLayout.TryParse("⌘K", out mods, out key));
        Assert.Equal(KeyModifiers.Meta, mods);
        Assert.Equal(PhysicalKey.KeyK, key);

        Assert.True(KeycapKeyboardLayout.TryParse("Ctrl++", out mods, out key));
        Assert.Equal(KeyModifiers.Control, mods);
        Assert.Equal(PhysicalKey.Equal, key);

        Assert.True(KeycapKeyboardLayout.TryParse("Alt+F4", out mods, out key));
        Assert.Equal(KeyModifiers.Alt, mods);
        Assert.Equal(PhysicalKey.F4, key);

        Assert.True(KeycapKeyboardLayout.TryParse("F1", out mods, out key));
        Assert.Equal(KeyModifiers.None, mods);
        Assert.Equal(PhysicalKey.F1, key);

        Assert.Equal("Control+Command+K", KeycapKeyboardLayout.Describe(KeyModifiers.Control | KeyModifiers.Meta, PhysicalKey.KeyK, mac: true, compactMac.Keys));
        Assert.Equal("Ctrl+Win+K", KeycapKeyboardLayout.Describe(KeyModifiers.Control | KeyModifiers.Meta, PhysicalKey.KeyK, mac: false, compactWinFn.Keys));
    }

    [Fact]
    public void KeycapKeyboardSkin_MatchesOfficialGeometryAndOklchTokens()
    {
        var board = KeycapKeyboardLayout.Board(KeycapLayout.Compact, mac: true, functionRow: false);
        var m = KeycapKeyboardPainter.ComputeMetrics(board, 760.0, explicitKeySize: null, showsText: true);

        // At 760px: padding = Clamp(760*0.022 = 16.72, 6, 16) = 16, unit = (760 - 34) / (15*1.14 - 0.14) = 726 / 16.96 = 42.8066
        Assert.Equal(16.0, m.Padding, 4);
        Assert.InRange(m.Unit, 42.75, 42.85);
        Assert.Equal(32.0, m.FontSize, 4);
        Assert.Equal(2.0 * 32.0 * 1.3 + 4.0, m.TextHeight, 4);
        Assert.Equal(20.0, m.TextGap, 4);

        var lightTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        var darkTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        var lightColors = KeycapKeyboardSkin.ResolveColors(lightTokens, null);
        var darkColors = KeycapKeyboardSkin.ResolveColors(darkTokens, null);

        // Light mode: CapTop lighter than Housing skirt; Dark mode: CapTop lighter than Housing skirt too
        Assert.True(Oklch.FromColor(lightColors.CapTop).L > Oklch.FromColor(lightColors.Housing).L);
        Assert.True(Oklch.FromColor(darkColors.CapTop).L > Oklch.FromColor(darkColors.Housing).L);
        Assert.True(Oklch.FromColor(lightColors.Plate).L > Oklch.FromColor(darkColors.Plate).L);

        // Easings monotonic & anchored at 0..1 (cubic-bezier(0.22, 1, 0.36, 1) reaches ~0.961 at x = 0.5)
        Assert.Equal(0.0, KeycapKeyboardSkin.Ease(KeycapEaseKind.Down, 0.0), 6);
        Assert.Equal(1.0, KeycapKeyboardSkin.Ease(KeycapEaseKind.Down, 1.0), 6);
        Assert.InRange(KeycapKeyboardSkin.Ease(KeycapEaseKind.Down, 0.5), 0.75, 0.95);
        Assert.InRange(KeycapKeyboardSkin.Ease(KeycapEaseKind.Fade, 0.5), 0.94, 0.98);
    }

    [Fact]
    public void KeycapKeyboard_Interactions_ShiftLatch_Bindings_Mirroring_AndZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 860f, height: 600f);
        KeycapKeyboard? kb = null;
        string lastValue = string.Empty;
        string? lastInvoked = null;
        KeycapBinding? lastBinding = null;

        var bindings = new KeycapBinding[]
        {
            new("Ctrl+C", "Copy"),
            new("Ctrl+S", "Save"),
            new("F1", "Help"),
        };

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new KeycapKeyboard
                {
                    Platform = KeycapPlatform.Windows,
                    ShowsFunctionRow = true,
                    Shortcut = "Ctrl+Shift+P",
                    Bindings = bindings,
                    OnValueChanged = v => lastValue = v,
                    OnKeyInvoked = k => lastInvoked = k,
                    OnKeyInvokedDetail = e => lastBinding = e.Binding,
                    ControllerRef = c => kb = c,
                },
            ],
        });

        Assert.NotNull(kb);
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        var keysBefore = host.FindAllBySlot("arc-keycap-keyboard-key");
        Assert.Single(surfacesBefore);
        Assert.Equal(73, keysBefore.Count);

        // Shortcut lights Ctrl, Shift, P
        Assert.True(kb!.IsLit(PhysicalKey.ControlLeft));
        Assert.True(kb.IsLit(PhysicalKey.ShiftLeft));
        Assert.True(kb.IsLit(PhysicalKey.KeyP));
        Assert.False(kb.IsLit(PhysicalKey.KeyA));

        // Unmodified F1 binding shows "Help"
        Assert.Equal("Help", kb.BindingLabelOf(PhysicalKey.F1));
        Assert.Null(kb.BindingLabelOf(PhysicalKey.KeyC));

        // Hover over key 'A' lights its legend smoothly
        var keyABtn = FindKeyByData(keysBefore, "KeyA");
        host.MoveTo(keyABtn);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(kb.LegendOf(PhysicalKey.KeyA) > 0.5);

        // Click Shift (latches at LatchDepth = 0.5), then click 'A' -> types 'A' (uppercase) and releases Shift
        var shiftBtn = FindKeyByData(keysBefore, "ShiftLeft");
        host.Click(shiftBtn);
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.True(kb.IsDown(PhysicalKey.ShiftLeft));
        Assert.InRange(kb.PressOf(PhysicalKey.ShiftLeft), 0.45, 0.55);

        host.Click(keyABtn);
        Assert.Equal("A", lastValue);
        Assert.Equal("A", lastInvoked);
        Assert.False(kb.IsDown(PhysicalKey.ShiftLeft));

        // Pointer down holds key depressed at PressDepth = 0.92 with glow & tint active
        var keyRBtn = FindKeyByData(keysBefore, "KeyR");
        var rCenter = keyRBtn.GetBoundingClientRect().Center;
        host.PointerDown(rCenter);
        for (int i = 0; i < 6; i++) host.AdvanceClock(16);
        Assert.Equal("Ar", lastValue);
        Assert.InRange(kb.PressOf(PhysicalKey.KeyR), 0.88, 0.94);
        Assert.True(kb.GlowOf(PhysicalKey.KeyR) > 0.8);
        Assert.True(kb.TintOf(PhysicalKey.KeyR) > 0.8);
        host.PointerUp(rCenter);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.InRange(kb.PressOf(PhysicalKey.KeyR), 0.0, 0.05);

        // Click Ctrl -> latches Ctrl, reveals Ctrl+C ("Copy") & Ctrl+S ("Save"), hides unmodified F1 ("Help")
        var ctrlBtn = FindKeyByData(keysBefore, "ControlLeft");
        host.Click(ctrlBtn);
        Assert.Equal("Copy", kb.BindingLabelOf(PhysicalKey.KeyC));
        Assert.Equal("Save", kb.BindingLabelOf(PhysicalKey.KeyS));
        Assert.Null(kb.BindingLabelOf(PhysicalKey.F1));

        // Clicking C while Ctrl latched invokes Copy binding without typing 'c'
        var keyCBtn = FindKeyByData(keysBefore, "KeyC");
        host.Click(keyCBtn);
        Assert.Equal("Ar", lastValue);
        Assert.Equal("Copy", lastBinding?.Label);

        // Real keyboard mirroring while focused
        var rootEl = host.FindBySlot("arc-keycap-keyboard")!;
        host.KeyDown(keyABtn, PhysicalKey.KeyC, "c");
        Assert.Equal("Arc", lastValue);
        host.KeyDown(keyABtn, PhysicalKey.Backspace, "Backspace");
        Assert.Equal("Ar", lastValue);

        // Zero DOM rebuilds across all hover, press, latch, binding, typing, and animation frames!
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        AssertSameElements(keysBefore, host.FindAllBySlot("arc-keycap-keyboard-key"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void KeycapKeyboard_ReducedAndOffMotion_ComplyWithMotionPolicy()
    {
        using var host = new SpecialTestHost(width: 800f, height: 860f);
        KeycapKeyboard? reducedKb = null;
        KeycapKeyboard? offKb = null;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-6 p-4",
            Children =
            [
                new KeycapKeyboard { Layout = KeycapLayout.Letters, ShowsText = false, MotionLevel = ArcMotionLevel.Reduced, ControllerRef = c => reducedKb = c },
                new KeycapKeyboard { Layout = KeycapLayout.Letters, ShowsText = false, MotionLevel = ArcMotionLevel.Off, ControllerRef = c => offKb = c },
            ],
        });

        Assert.NotNull(reducedKb);
        Assert.NotNull(offKb);

        var keyboards = host.FindAllBySlot("arc-keycap-keyboard");
        var reducedKeyQ = FindKeyByData(FindAllBySlot(keyboards[0], "arc-keycap-keyboard-key"), "KeyQ");
        var offKeyQ = FindKeyByData(FindAllBySlot(keyboards[1], "arc-keycap-keyboard-key"), "KeyQ");

        // Reduced motion: travel stays 0, but tint/glow/legend snap to 1 immediately, no blur arrivals, caret stays steady
        host.PointerDown(reducedKeyQ.GetBoundingClientRect().Center);
        Assert.Equal(0.0, reducedKb!.PressOf(PhysicalKey.KeyQ), 6);
        Assert.Equal(1.0, reducedKb.TintOf(PhysicalKey.KeyQ), 6);
        Assert.Equal(1.0, reducedKb.GlowOf(PhysicalKey.KeyQ), 6);
        Assert.Equal(0, reducedKb.ArrivingCount);
        Assert.True(reducedKb.IsCaretVisible);
        host.PointerUp(reducedKeyQ.GetBoundingClientRect().Center);

        // Off motion: travel snaps immediately to PressDepth (0.92), no arrivals, caret stays steady
        host.PointerDown(offKeyQ.GetBoundingClientRect().Center);
        Assert.Equal(KeycapKeyboardSkin.PressDepth, offKb!.PressOf(PhysicalKey.KeyQ), 6);
        Assert.Equal(0, offKb.ArrivingCount);
        Assert.True(offKb.IsCaretVisible);
        host.PointerUp(offKeyQ.GetBoundingClientRect().Center);

        for (int i = 0; i < 50; i++) host.AdvanceClock(24);
        Assert.True(reducedKb.IsCaretVisible);
        Assert.True(offKb.IsCaretVisible);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void KeycapKeyboard_WindowTracking_AndBoardSwitchMorph()
    {
        using var host = new SpecialTestHost(width: 840f, height: 520f);
        KeycapKeyboard? kb = null;
        var layoutState = new State<KeycapLayout>(KeycapLayout.Compact);

        host.Mount(() => new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new AwAUI.UI.Input { Class = "h-8 w-40 border" },
                new KeycapKeyboard
                {
                    Layout = layoutState.Value,
                    Tracking = KeycapTracking.Window,
                    ControllerRef = c => kb = c,
                },
            ],
        });

        Assert.NotNull(kb);
        // Window tracking hears keys even when focus is elsewhere (root/body)
        host.KeyDown(null, PhysicalKey.KeyH, "h");
        Assert.Equal("h", kb!.CurrentValue);

        // When an InputElement has focus, Window tracking still lights the keycap but does NOT type into KeycapKeyboard
        var inputEl = host.FindAll(static e => e is InputElement)[0];
        host.KeyDown(inputEl, PhysicalKey.KeyX, "x");
        Assert.Equal("h", kb.CurrentValue);

        // Switching Compact -> Letters triggers smooth critically-damped plate morph and row fade
        layoutState.Value = KeycapLayout.Letters;
        host.Frame();
        Assert.Equal(29, kb.Board.Keys.Length);
        Assert.True(kb.IsMorphing);
        for (int i = 0; i < 35; i++) host.AdvanceClock(16);
        Assert.False(kb.IsMorphing);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void KeycapKeyboard_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        var shortcutBindings = new KeycapBinding[]
        {
            new("Ctrl+C", "Copy"),
            new("Ctrl+V", "Paste"),
            new("Ctrl+Z", "Undo"),
            new("Ctrl+S", "Save"),
            new("Ctrl+F", "Find"),
            new("F1", "Help"),
        };

        var macroRows = new KeycapRow[] { new("g o ! backspace") };

        // 1. Default Light state: Compact 60% Mac board (top) + Letters board (bottom)
        RenderVisualShot(
            Path.Combine(ShotDir, "KeycapKeyboard_default.png"),
            width: 840f,
            height: 760f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center gap-8 bg-background p-6",
                Children =
                [
                    new KeycapKeyboard
                    {
                        Placeholder = "Press any key to try it",
                        MaxBoardWidth = 760,
                    },
                    new KeycapKeyboard
                    {
                        Layout = KeycapLayout.Letters,
                        Placeholder = "Click a key or focus and type",
                        MaxBoardWidth = 600,
                    },
                ],
            });

        // 2. Interactive Light state:
        //    Top: Compact 60% Mac with typed text + mid-press depressed key with glowing under-key halo + blur-fade arrival!
        //    Bottom: Windows Function-row Shortcut board with Ctrl+Shift+P accent + Ctrl latched revealing Copy/Paste/Undo/Save/Find bindings!
        KeycapKeyboard? topKb = null;
        KeycapKeyboard? shortcutKb = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "KeycapKeyboard_interactive.png"),
            width: 840f,
            height: 760f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center gap-8 bg-background p-6",
                Children =
                [
                    new KeycapKeyboard
                    {
                        Placeholder = "Press any key to try it",
                        MaxBoardWidth = 760,
                        ControllerRef = c => topKb = c,
                    },
                    new KeycapKeyboard
                    {
                        Shortcut = "Ctrl+Shift+P",
                        Platform = KeycapPlatform.Windows,
                        ShowsFunctionRow = true,
                        ShowsText = false,
                        Label = "Editor shortcuts",
                        MaxBoardWidth = 760,
                        Bindings = shortcutBindings,
                        ControllerRef = c => shortcutKb = c,
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                var boards = FindAllBySlot(root.RootElement, "arc-keycap-keyboard");
                var topKeys = FindAllBySlot(boards[0], "arc-keycap-keyboard-key");
                var shortcutKeys = FindAllBySlot(boards[1], "arc-keycap-keyboard-key");

                // Type "Arc keyca" on the top board, then press & hold 'p' so it reads "Arc keycap" with 'p' depressed + glowing!
                string phrase = "Arc keyca";
                for (int c = 0; c < phrase.Length; c++)
                {
                    char ch = phrase[c];
                    if (ch == ' ')
                    {
                        topKb!.Invoke(PhysicalKey.Space);
                    }
                    else
                    {
                        if (char.IsUpper(ch)) topKb!.Invoke(PhysicalKey.ShiftLeft);
                        var (pk, _) = KeycapKeyboardLayout.CharacterKey(ch);
                        topKb!.Invoke(pk);
                    }
                    clock.Advance(TimeSpan.FromMilliseconds(32));
                    runFrames();
                }

                // Hold 'P' down with pointer so it sits depressed with full radial glow & press tint
                var keyP = FindKeyByData(topKeys, "KeyP");
                var pPt = keyP.GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(500)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pPt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(516)));
                runFrames();

                // Latch Ctrl on the bottom Shortcut board so Copy/Paste/Undo/Save/Find labels glow on their faces!
                shortcutKb!.Invoke(PhysicalKey.ControlLeft);

                for (int i = 0; i < 3; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark theme state: Dark charcoal 60% Mac board with typed text + glowing pressed key + 4-key Macro pad below!
        KeycapKeyboard? darkKb = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "KeycapKeyboard_dark.png"),
            width: 840f,
            height: 620f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center gap-8 bg-background p-6",
                Children =
                [
                    new KeycapKeyboard
                    {
                        Placeholder = "Press any key to try it",
                        MaxBoardWidth = 760,
                        ControllerRef = c => darkKb = c,
                    },
                    new KeycapKeyboard
                    {
                        ShowsText = false,
                        Label = "Macro pad",
                        MaxBoardWidth = 420,
                        Rows = macroRows,
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                var boards = FindAllBySlot(root.RootElement, "arc-keycap-keyboard");
                var darkKeys = FindAllBySlot(boards[0], "arc-keycap-keyboard-key");

                foreach (char ch in "Dark mod")
                {
                    if (ch == ' ')
                    {
                        darkKb!.Invoke(PhysicalKey.Space);
                    }
                    else
                    {
                        if (char.IsUpper(ch)) darkKb!.Invoke(PhysicalKey.ShiftLeft);
                        var (pk, _) = KeycapKeyboardLayout.CharacterKey(ch);
                        darkKb!.Invoke(pk);
                    }
                    clock.Advance(TimeSpan.FromMilliseconds(40));
                    runFrames();
                }

                // Depress 'E' key so it reads "Dark mode" while under-key glow shines vividly on the dark charcoal plate
                var keyE = FindKeyByData(darkKeys, "KeyE");
                var ePt = keyE.GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, ePt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(600)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, ePt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(616)));
                runFrames();

                for (int i = 0; i < 3; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "KeycapKeyboard_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "KeycapKeyboard_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "KeycapKeyboard_dark.png")));
    }

    private static Element FindKeyByData(IReadOnlyList<Element> keys, string dataKey)
    {
        for (int i = 0; i < keys.Count; i++)
        {
            if (string.Equals(keys[i].GetAttribute("data-key"), dataKey, StringComparison.Ordinal))
            {
                return keys[i];
            }
        }
        throw new InvalidOperationException($"Key with data-key='{dataKey}' not found.");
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
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, AccentPreset = ArcAccentPreset.Blue });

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
            ArcThemeManager.Apply(ArcThemeState.Default);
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
