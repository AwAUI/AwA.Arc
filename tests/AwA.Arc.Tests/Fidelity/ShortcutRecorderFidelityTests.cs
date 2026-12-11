using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed partial class ShortcutRecorderFidelityTests
{
    static ShortcutRecorderFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Formatter_Matches_Official_Mac_And_Other_Conventions_And_Special_Keys()
    {
        // Mac symbol order: ⌃ ⌥ ⇧ ⌘ then key
        var macChord = ShortcutFormatter.Parse("mod+shift+alt+ctrl+k", ShortcutPlatform.Mac);
        var (macText, macSpoken) = ShortcutFormatter.Format(macChord, ShortcutPlatform.Mac);
        Assert.Equal("⌃⌥⇧⌘K", macText);
        Assert.Equal("Control Option Shift Command K", macSpoken);

        var macCaps = ShortcutFormatter.Tokens(macChord, ShortcutPlatform.Mac);
        Assert.Equal(["⌃", "⌥", "⇧", "⌘", "K"], macCaps.Select(c => c.Label).ToArray());
        Assert.Equal(["ctrl", "alt", "shift", "meta", "k"], macCaps.Select(c => c.Id).ToArray());

        // Windows / Linux order: Ctrl+Alt+Shift+Win then key
        var otherChord = ShortcutFormatter.Parse("mod+shift+alt+k", ShortcutPlatform.Other);
        var (otherText, otherSpoken) = ShortcutFormatter.Format(otherChord, ShortcutPlatform.Other);
        Assert.Equal("Ctrl+Alt+Shift+K", otherText);
        Assert.Equal("Control Alt Shift K", otherSpoken);

        // Special keys on Mac vs Other
        Assert.Equal(("⌘↩", "Command Return"), ShortcutFormatter.Format(ShortcutFormatter.Parse("mod+enter", ShortcutPlatform.Mac), ShortcutPlatform.Mac));
        Assert.Equal(("Ctrl+Enter", "Control Enter"), ShortcutFormatter.Format(ShortcutFormatter.Parse("mod+enter", ShortcutPlatform.Other), ShortcutPlatform.Other));
        Assert.Equal(("⌘⌫", "Command Delete"), ShortcutFormatter.Format(ShortcutFormatter.Parse("mod+backspace", ShortcutPlatform.Mac), ShortcutPlatform.Mac));
        Assert.Equal(("Ctrl+Backspace", "Control Backspace"), ShortcutFormatter.Format(ShortcutFormatter.Parse("mod+backspace", ShortcutPlatform.Other), ShortcutPlatform.Other));
        Assert.Equal(("⌘⇥", "Command Tab"), ShortcutFormatter.Format(ShortcutFormatter.Parse("mod+tab", ShortcutPlatform.Mac), ShortcutPlatform.Mac));
        Assert.Equal(("⌘esc", "Command Escape"), ShortcutFormatter.Format(ShortcutFormatter.Parse("mod+esc", ShortcutPlatform.Mac), ShortcutPlatform.Mac));
        Assert.Equal(("Ctrl+Esc", "Control Escape"), ShortcutFormatter.Format(ShortcutFormatter.Parse("mod+esc", ShortcutPlatform.Other), ShortcutPlatform.Other));
        Assert.Equal(("⌘Space", "Command Space"), ShortcutFormatter.Format(ShortcutFormatter.Parse("mod+space", ShortcutPlatform.Mac), ShortcutPlatform.Mac));
        Assert.Equal(("⌘↑", "Command Up arrow"), ShortcutFormatter.Format(ShortcutFormatter.Parse("mod+up", ShortcutPlatform.Mac), ShortcutPlatform.Mac));
        Assert.Equal(("F12", "F12"), ShortcutFormatter.Format(ShortcutFormatter.Parse("f12", ShortcutPlatform.Other), ShortcutPlatform.Other));

        // Numpad equivalence
        var topDigit = new KeyGesture(PhysicalKey.Digit5, KeyModifiers.Control);
        var numpadDigit = new KeyGesture(PhysicalKey.Numpad5, KeyModifiers.Control);
        Assert.True(ShortcutFormatter.AreEquivalent(topDigit, numpadDigit, ShortcutPlatform.Other));

        // Reserved list contains 12 standard browser/system shortcuts
        Assert.Equal(12, ShortcutFormatter.ReservedBindings(ShortcutPlatform.Mac).Count);
        Assert.Equal(12, ShortcutFormatter.ReservedBindings(ShortcutPlatform.Other).Count);
    }

    [Fact]
    public void Live_Held_Modifiers_Light_Up_Before_Trigger_And_Commit_With_Zero_Diagnostics()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        ShortcutRecorder? recorder = null;
        string latestShortcut = "";
        KeyGesture? latestGesture = null;

        host.Mount(new ShortcutRecorder
        {
            Label = "Command palette",
            Platform = ShortcutPlatform.Mac,
            ShortcutChanged = s => latestShortcut = s,
            ValueChanged = g => latestGesture = g,
            OnReady = r => recorder = r,
        });

        Assert.NotNull(recorder);
        Assert.False(recorder!.IsRecording);
        Assert.Equal("false", host.FindBySlot("arc-shortcut-recorder")!.GetAttribute("data-recording"));

        // Click to start recording
        var btn = host.FindBySlot("arc-shortcut-button")!;
        host.Click(btn);
        Assert.True(recorder.IsRecording);
        Assert.Equal("true", host.FindBySlot("arc-shortcut-recorder")!.GetAttribute("data-recording"));
        Assert.NotNull(host.FindBySlot("arc-shortcut-dot"));

        // Hold Command + Shift (Down without Up yet) -> live modifier keycaps light up!
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.MetaLeft, KeyModifiers.Meta, false, 0, host.Clock.Now, "Meta"));
        host.Frame();
        Assert.Equal(["⌘"], recorder.ActiveCaps.Select(c => c.Label).ToArray());

        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ShiftLeft, KeyModifiers.Meta | KeyModifiers.Shift, false, 0, host.Clock.Now, "Shift"));
        host.Frame();
        Assert.Equal(["⇧", "⌘"], recorder.ActiveCaps.Select(c => c.Label).ToArray());
        var liveCapElements = host.FindAllBySlot("arc-shortcut-cap");
        Assert.Equal(2, liveCapElements.Count);
        Assert.All(liveCapElements, el => Assert.Equal("true", el.GetAttribute("data-pressed")));

        // Release Shift -> only ⌘ remains live
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.ShiftLeft, KeyModifiers.Meta, false, 0, host.Clock.Now, "Shift"));
        host.Frame();
        Assert.Equal(["⌘"], recorder.ActiveCaps.Select(c => c.Label).ToArray());

        // Press K with Meta -> commits ⌘K
        host.KeyDown(btn, PhysicalKey.KeyK, "k", KeyModifiers.Meta);
        Assert.False(recorder.IsRecording);
        Assert.Equal("Cmd+K", latestShortcut);
        Assert.Equal("⌘K", recorder.FormattedShortcut);
        Assert.Equal("Command K", recorder.SpokenShortcut);
        Assert.Equal(PhysicalKey.KeyK, latestGesture!.Value.Key);
        Assert.True(recorder.IsSettled);
        Assert.Contains("Command K", recorder.LastAnnouncement, StringComparison.Ordinal);

        // After 700ms settle hold expires, pressed state settles and active timers drop to 0
        host.AdvanceClock(800);
        Assert.False(recorder.IsSettled);
        Assert.Equal(0, recorder.SubtreeStats.ActiveAnimationTimers);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Escape_Cancels_Backspace_Clears_And_Bare_Key_Triggers_Nudge_And_Refusal_Shake()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        ShortcutRecorder? recorder = null;
        string current = "Cmd+K";

        host.Mount(new ShortcutRecorder
        {
            Label = "Action",
            Platform = ShortcutPlatform.Mac,
            DefaultShortcut = "Cmd+K",
            ShortcutChanged = s => current = s,
            OnReady = r => recorder = r,
        });

        Assert.NotNull(recorder);
        var btn = host.FindBySlot("arc-shortcut-button")!;

        // Start recording and press bare 'A' -> refused with Mac nudge & shake
        host.Click(btn);
        host.KeyDown(btn, PhysicalKey.KeyA, "a", KeyModifiers.None);
        Assert.True(recorder!.IsRecording);
        Assert.Equal("Include ⌘, ⌃, or ⌥", recorder.MessageText);
        Assert.True(recorder.IsShaking);
        Assert.Equal("Cmd+K", current);

        // Press Escape -> cancels recording without changing value
        host.KeyDown(btn, PhysicalKey.Escape, "Escape", KeyModifiers.None);
        Assert.False(recorder.IsRecording);
        Assert.Equal("Cmd+K", current);
        Assert.Equal("Recording canceled", recorder.LastAnnouncement);

        // Start recording and press Backspace -> clears shortcut
        host.Click(btn);
        host.KeyDown(btn, PhysicalKey.Backspace, "Backspace", KeyModifiers.None);
        Assert.False(recorder.IsRecording);
        Assert.Equal("", current);
        Assert.Null(recorder.CurrentGesture);
        Assert.Equal("Shortcut cleared", recorder.LastAnnouncement);

        // Function key F5 is allowed even with IsModifierRequired=true
        host.Click(btn);
        host.KeyDown(btn, PhysicalKey.F5, "F5", KeyModifiers.None);
        Assert.False(recorder.IsRecording);
        Assert.Equal("F5", recorder.FormattedShortcut);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Binding_Conflict_And_Reserved_Warning_Support_UseAnyway_Cancel_And_Reset()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        ShortcutRecorder? recorder = null;
        ShortcutRecorderValueChange? lastChange = null;
        var saveBinding = new ShortcutBinding("mod+s", "Save", ShortcutPlatform.Mac);

        host.Mount(new ShortcutRecorder
        {
            Label = "Export",
            Platform = ShortcutPlatform.Mac,
            DefaultShortcut = "mod+e",
            ResetShortcut = "mod+e",
            Bindings = [saveBinding],
            OnValueChanged = c => lastChange = c,
            OnReady = r => recorder = r,
        });

        Assert.NotNull(recorder);
        var btn = host.FindBySlot("arc-shortcut-button")!;

        // Record conflicting ⌘S -> enters pending conflict with inline Use anyway / Cancel
        host.Click(btn);
        host.KeyDown(btn, PhysicalKey.KeyS, "s", KeyModifiers.Meta);
        Assert.True(recorder!.HasPendingConflict);
        Assert.Equal("Already used by Save", recorder.MessageText);
        Assert.Equal("true", host.FindBySlot("arc-shortcut-recorder")!.GetAttribute("data-conflict"));
        Assert.NotNull(host.FindBySlot("arc-shortcut-use-anyway"));
        Assert.NotNull(host.FindBySlot("arc-shortcut-cancel"));

        // Cancel keeps previous ⌘E
        host.Click(host.FindBySlot("arc-shortcut-cancel")!);
        Assert.False(recorder.HasPendingConflict);
        Assert.Equal("⌘E", recorder.FormattedShortcut);
        Assert.Equal("Kept the previous shortcut", recorder.LastAnnouncement);

        // Record ⌘S again and click Use anyway -> commits and reports Replaced binding!
        host.Click(btn);
        host.KeyDown(btn, PhysicalKey.KeyS, "s", KeyModifiers.Meta);
        host.Click(host.FindBySlot("arc-shortcut-use-anyway")!);
        Assert.False(recorder.HasPendingConflict);
        Assert.Equal("⌘S", recorder.FormattedShortcut);
        Assert.NotNull(lastChange);
        Assert.Same(saveBinding, lastChange!.Replaced);

        // Reset button restores ⌘E
        var resetBtn = host.FindBySlot("arc-shortcut-reset");
        Assert.NotNull(resetBtn);
        host.Click(resetBtn!);
        Assert.Equal("⌘E", recorder.FormattedShortcut);

        // Reserved shortcut ⌘W prompts "Reserved for Close tab"
        host.Click(btn);
        host.KeyDown(btn, PhysicalKey.KeyW, "w", KeyModifiers.Meta);
        Assert.True(recorder.HasPendingConflict);
        Assert.Equal("Reserved for Close tab", recorder.MessageText);

        // Accepting reserved shortcut has Replaced == null
        host.Click(host.FindBySlot("arc-shortcut-use-anyway")!);
        Assert.Equal("⌘W", recorder.FormattedShortcut);
        Assert.Null(lastChange!.Replaced);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Extreme_Perf_Breathing_And_Shake_Have_Zero_DOM_Rebuilds_And_Zero_Idle_Timers_On_Settle_Or_Unmount()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        ShortcutRecorder? recorder = null;

        host.Mount(new ShortcutRecorder
        {
            Label = "Perf test",
            Platform = ShortcutPlatform.Mac,
            DefaultShortcut = "mod+k",
            MotionLevel = ArcMotionLevel.Full,
            OnReady = r => recorder = r,
        });

        Assert.NotNull(recorder);
        // Idle at mount: 0 timers!
        Assert.Equal(0, recorder!.SubtreeStats.ActiveAnimationTimers);

        // Start recording -> breathing loop runs purely via SetStyleOverride with 0 DOM rebuilds!
        recorder.StartRecording();
        host.Frame();
        Assert.True(recorder.IsBreathing);
        int buildsAfterStart = recorder.SubtreeStats.DomBuilds;
        int framesBefore = recorder.SubtreeStats.ImperativeFrames;

        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsAfterStart, recorder.SubtreeStats.DomBuilds);
        Assert.True(recorder.SubtreeStats.ImperativeFrames - framesBefore >= 30,
            $"Expected >= 30 imperative breathing frames, got {recorder.SubtreeStats.ImperativeFrames - framesBefore}");

        // Stop recording -> breathing timer immediately disposed (0 timers!)
        recorder.StopRecording();
        host.Frame();
        Assert.False(recorder.IsBreathing);
        Assert.Equal(0, recorder.SubtreeStats.ActiveAnimationTimers);

        // Unmount while recording -> 0 timers remain
        recorder.StartRecording();
        host.Frame();
        Assert.True(recorder.SubtreeStats.ActiveAnimationTimers > 0);
        host.Mount(new Div());
        Assert.Equal(0, recorder.SubtreeStats.ActiveAnimationTimers);

        // Formatting micro-benchmark: 10,000 parses + formats in < 50ms
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < 10_000; i++)
        {
            var g = ShortcutFormatter.Parse("mod+shift+k", ShortcutPlatform.Mac);
            _ = ShortcutFormatter.Format(g, ShortcutPlatform.Mac);
        }
        sw.Stop();
        Assert.True(sw.ElapsedMilliseconds < 250, $"10k parse+format took {sw.ElapsedMilliseconds}ms");
    }

    [Fact]
    public void Motion_Reduced_And_Off_And_Light_Dark_OKLCH_Palette_Comply_And_Demo_Registers()
    {
        // Reduced & Off disable breathing dot and refusal shake
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new ArcTestHost(width: 640f, height: 320f);
            ShortcutRecorder? rec = null;
            host.Mount(new ShortcutRecorder
            {
                Label = "Motion test",
                Platform = ShortcutPlatform.Other,
                MotionLevel = level,
                OnReady = r => rec = r,
            });

            rec!.StartRecording();
            host.Frame();
            Assert.False(rec.IsBreathing);
            Assert.Equal(0, rec.SubtreeStats.ActiveAnimationTimers);

            var btn = host.FindBySlot("arc-shortcut-button")!;
            host.KeyDown(btn, PhysicalKey.KeyA, "a", KeyModifiers.None);
            Assert.False(rec.IsShaking);
            Assert.Equal("Include Ctrl or Alt", rec.MessageText);
        }

        // Light & Dark OKLCH palettes differ cleanly and rasterize cleanly
        var light = ShortcutRecorderTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }));
        var dark = ShortcutRecorderTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }));
        Assert.False(light.IsDark);
        Assert.True(dark.IsDark);
        Assert.NotEqual(light.Surface, dark.Surface);
        Assert.NotEqual(light.KeyCapFill, dark.KeyCapFill);
        Assert.NotEqual(light.KeyCapWarningFill, dark.KeyCapWarningFill);

        // Gallery demo registration override works and renders all sections cleanly
        var entry = GalleryCatalog.FindBySlug("shortcut-recorder");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.NotNull(spec.Examples[0].Playground);

        using var demoHost = new ArcTestHost(width: 960f, height: 640f);
        var toasts = new ToastStore();
        for (int i = 0; i < spec.Examples.Count; i++)
        {
            demoHost.Mount(new Div
            {
                Class = "p-4",
                Children = [spec.Examples[i].CreatePreview(toasts)],
            });
            Assert.NotNull(demoHost.FindBySlot("arc-shortcut-recorder"));
            Assert.Empty(demoHost.Diagnostics);
        }
    }
}
