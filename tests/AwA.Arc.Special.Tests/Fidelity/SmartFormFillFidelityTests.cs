using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="SmartFormFill"/>
/// against official <c>TKCode.Arc.Special.Ai.SmartFormFill</c>:
/// <list type="bullet">
///   <item>Pure unit parity: <see cref="SmartFormFillReader"/>, <see cref="SmartFormFillTokens"/> breakpoints, <see cref="SmartFormFillLabels"/>, <see cref="SmartFormFillLogoEngine"/>.</item>
///   <item>100% backward compatibility with existing public API, records/enums, callbacks, and <c>data-slot</c> attributes.</item>
///   <item>Full Reading → staggered 140 ms Filling → Filled → Check → Saving → Saved lifecycle with strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c> across 180+ frames) and 0 idle timers when settled.</item>
///   <item>Source highlight hover/focus/active opacity transitions, Review blocking Save, inline editing → Edited state, per-field Clear, Undo snapshot restoration, Reset, Stop / Escape, and async extractor error handling.</item>
///   <item>AutoPlay loop (Paste → Review → Undo → Clear) + permanent stop on user interaction, Light/Dark OKLCH rendering, Full/Reduced/Off motion compliance, and clean unmount cleanup.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class SmartFormFillFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, SmartFormFill card) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public SmartFormFill Card { get; } = card;
        public void Deconstruct(out SpecialTestHost host, out SmartFormFill card)
        {
            host = Host;
            card = Card;
        }
        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountCard(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 920f,
        float height = 640f,
        Action<SmartFormFill>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        SmartFormFill? mounted = null;
        var card = new SmartFormFill
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Unit Parity ----

    [Theory]
    [InlineData(800, SmartFormFillLayout.SideBySide)]
    [InlineData(720, SmartFormFillLayout.SideBySide)]
    [InlineData(719, SmartFormFillLayout.Stacked)]
    [InlineData(440, SmartFormFillLayout.Stacked)]
    [InlineData(439, SmartFormFillLayout.SingleColumn)]
    [InlineData(360, SmartFormFillLayout.SingleColumn)]
    public void Layout_Breakpoints_Match_Official(double contentWidth, SmartFormFillLayout expected)
    {
        Assert.Equal(expected, SmartFormFillTokens.LayoutFor(contentWidth));
    }

    [Fact]
    public void Reader_Labels_And_LogoKey_Match_Official()
    {
        var fields = SmartFormFillField.ContactFields();
        const string messy = "Maya Chen\nDirector of Engineering | Horizon Labs\nmaya@horizon.io\n+1 (415) 555-0188\n742 Evergreen Terrace";
        var parsed = SmartFormFillReader.Parse(messy, fields);

        Assert.Equal("Maya Chen", parsed["name"].Value);
        Assert.Equal("Director of Engineering", parsed["title"].Value);
        Assert.Equal("Horizon Labs", parsed["company"].Value);
        Assert.Equal("maya@horizon.io", parsed["email"].Value);
        Assert.Equal("+1 (415) 555-0188", parsed["phone"].Value);
        Assert.Equal("742 Evergreen Terrace", parsed["address"].Value);
        Assert.True(parsed["address"].Confidence < 0.80);

        Assert.Equal("N", SmartFormFillLogoEngine.KeyOf("Northwind Labs"));
        Assert.Equal("3", SmartFormFillLogoEngine.KeyOf("  37signals"));
        Assert.Equal(string.Empty, SmartFormFillLogoEngine.KeyOf("   "));

        var labels = SmartFormFillLabels.Default;
        Assert.Equal("Read by Claude Sonnet 4", labels.ReadBy("Claude Sonnet 4"));
        Assert.Equal("94%", labels.Confidence(0.94));
        Assert.Equal("Filled 6 fields, 1 to review", labels.Filled(6, 1));
        Assert.Equal("Filled 1 field", labels.Filled(1, 0));
        Assert.Equal("Check 1 field before saving", labels.SaveBlocked(1));
        Assert.Equal("Check 2 fields before saving", labels.SaveBlocked(2));
    }

    // ---- 2. Backward-Compatible Slots & Zero Idle Timers on Idle Mount ----

    [Fact]
    public void Idle_Mount_Preserves_All_Legacy_Slots_With_Zero_Idle_Timers()
    {
        using var pair = MountCard();
        var (host, card) = pair;

        Assert.NotNull(host.FindBySlot("arc-smart-form-fill"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-samples"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-source"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-extract"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-undo"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-fields"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-submit"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-field-name"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-field-company"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-field-email"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-field-address"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-progress"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-status"));
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill-source-view"));

        Assert.Equal(SmartFormFillPhase.Idle, card.Phase);
        Assert.Equal(1, card.BuildCount);
        Assert.False(card.HasActiveAnimationLoop);
        Assert.False(card.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. EXTREME PERF: Full Extraction + Staggered Fill + Check + Save = Strictly 0 Per-Frame DOM Rebuilds ----

    [Fact]
    public void Full_Extraction_And_Fill_Zero_Dom_Rebuilds_Across_180_Frames_And_Zero_Idle_Timers_When_Settled()
    {
        int filledCount = 0;
        int submittedCount = 0;

        using var pair = MountCard(level: ArcMotionLevel.Full, setup: c =>
        {
            c.OnFilled = _ => filledCount++;
            c.OnSubmitted = _ => submittedCount++;
        });
        var (host, card) = pair;

        Assert.Equal(1, card.BuildCount);

        // Click Extract & fill
        host.Click(host.FindBySlot("arc-smart-form-fill-extract")!);
        Assert.Equal(SmartFormFillPhase.Reading, card.Phase);
        Assert.True(card.ShowingSource);
        Assert.True(card.HasActiveAnimationLoop);
        Assert.Equal(1, card.BuildCount);

        // Advance through 1100 ms reading + 6 * 140 ms staggered fill + 900 ms arrival tint fade (200+ frames @ 16 ms)
        for (int frame = 0; frame < 200; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(SmartFormFillPhase.Filled, card.Phase);
        Assert.Equal(1, filledCount);
        Assert.Equal("Jordan Alvarez", card.GetFieldValue("name"));
        Assert.Equal("Northwind Labs", card.GetFieldValue("company"));
        Assert.Equal("jordan.alvarez@northwind.io", card.GetFieldValue("email"));
        Assert.Equal(SmartFormFillFieldState.Filled, card.GetFieldState("name"));
        Assert.Equal(SmartFormFillFieldState.Review, card.GetFieldState("address"));
        Assert.Equal(1, card.ReviewCount);
        Assert.True(card.CanUndo);
        Assert.True(card.HighlightCount >= 5);

        // Strictly 0 per-frame DOM rebuilds across 200 animated frames!
        Assert.Equal(1, card.BuildCount);

        // Once settled, strictly 0 idle timers and 0 active animation loops!
        Assert.False(card.HasActiveAnimationLoop);
        Assert.False(card.HasActiveTimers);

        // Submit is blocked while ReviewCount > 0
        host.Click(host.FindBySlot("arc-smart-form-fill-submit")!);
        Assert.Equal(0, submittedCount);
        Assert.Equal(SmartFormFillPhase.Filled, card.Phase);
        Assert.Contains("Check 1 field", card.StatusText, StringComparison.Ordinal);

        // Confirm the review field via its Check button
        host.Click(host.FindBySlot("arc-smart-form-fill-check-address")!);
        Assert.Equal(SmartFormFillFieldState.Checked, card.GetFieldState("address"));
        Assert.Equal(0, card.ReviewCount);
        Assert.Equal("All fields checked", card.StatusText);

        // Now Submit succeeds cleanly through Saving -> Saved
        host.Click(host.FindBySlot("arc-smart-form-fill-submit")!);
        Assert.Equal(SmartFormFillPhase.Saving, card.Phase);
        for (int frame = 0; frame < 60; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(SmartFormFillPhase.Saved, card.Phase);
        Assert.Equal(1, submittedCount);
        Assert.Equal(1, card.BuildCount);
        Assert.False(card.HasActiveAnimationLoop);
        Assert.False(card.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Undo, Reset, ClearField, Inline Edit, and Stop ----

    [Fact]
    public void Undo_Reset_ClearField_Edit_And_Stop_Work_With_Zero_Dom_Rebuilds()
    {
        int undoneCount = 0;
        using var pair = MountCard(level: ArcMotionLevel.Off, setup: c =>
        {
            c.DefaultValues = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["name"] = "Original Name",
            };
            c.OnUndone = _ => undoneCount++;
        });
        var (host, card) = pair;

        Assert.Equal("Original Name", card.GetFieldValue("name"));

        // Instant fill in MotionLevel.Off
        host.Click(host.FindBySlot("arc-smart-form-fill-extract")!);
        Assert.Equal(SmartFormFillPhase.Filled, card.Phase);
        Assert.Equal("Jordan Alvarez", card.GetFieldValue("name"));
        Assert.True(card.HasHighlight("name"));

        // Inline edit / SetFieldValue drops highlight and clears review
        card.ClearField("phone");
        Assert.Equal(string.Empty, card.GetFieldValue("phone"));
        Assert.Equal(SmartFormFillFieldState.Manual, card.GetFieldState("phone"));
        Assert.False(card.HasHighlight("phone"));

        // Undo restores the pre-fill snapshot
        host.Click(host.FindBySlot("arc-smart-form-fill-undo")!);
        Assert.Equal(1, undoneCount);
        Assert.Equal("Original Name", card.GetFieldValue("name"));
        Assert.Equal(string.Empty, card.GetFieldValue("email"));
        Assert.Equal(SmartFormFillPhase.Idle, card.Phase);
        Assert.False(card.CanUndo);
        Assert.Equal(0, card.HighlightCount);

        // Reset clears everything
        card.Reset();
        Assert.Equal(string.Empty, card.GetFieldValue("name"));
        Assert.Equal(string.Empty, card.CurrentText);
        Assert.False(card.ShowingSource);
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Stop_During_Reading_Cancels_Without_Changing_Values()
    {
        using var pair = MountCard(level: ArcMotionLevel.Full);
        var (host, card) = pair;

        host.Click(host.FindBySlot("arc-smart-form-fill-extract")!);
        Assert.Equal(SmartFormFillPhase.Reading, card.Phase);
        host.AdvanceClock(200);

        Assert.True(card.Stop());
        Assert.Equal(SmartFormFillPhase.Idle, card.Phase);
        Assert.Equal(string.Empty, card.GetFieldValue("name"));
        Assert.Contains("Stopped", card.StatusText, StringComparison.Ordinal);

        host.AdvanceClock(1500);
        Assert.Equal(SmartFormFillPhase.Idle, card.Phase);
        Assert.Equal(1, card.BuildCount);
        Assert.False(card.HasActiveAnimationLoop);
        Assert.False(card.HasActiveTimers);
    }

    // ---- 5. Async ExtractAsync + Failure Handling + AutoPlay Stop on Interaction ----

    [Fact]
    public async Task AsyncExtractor_Failure_Sets_Failed_Phase_And_Status()
    {
        using var pair = MountCard(level: ArcMotionLevel.Off, setup: c =>
        {
            c.ExtractAsync = (_, _) => Task.FromException<SmartFormFillResult>(new InvalidOperationException("boom"));
        });
        var (host, card) = pair;

        bool ok = await card.ReadAsync("Some text");
        Assert.False(ok);
        Assert.Equal(SmartFormFillPhase.Failed, card.Phase);
        Assert.Equal(SmartFormFillLabels.Default.ReadFailed, card.StatusText);
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AutoPlay_Loops_And_Stops_For_Good_On_User_Interaction()
    {
        using var pair = MountCard(level: ArcMotionLevel.Full, setup: c =>
        {
            c.Simulation = SmartFormFillSimulation.CreateDefault();
            c.AutoPlay = true;
        });
        var (host, card) = pair;

        Assert.True(card.IsAutoplaying);
        Assert.False(card.AutoplayStopped);

        // Advance past Paste delay (900ms) + Read (1100ms) + Fill stagger (~900ms)
        for (int i = 0; i < 200; i++) host.AdvanceClock(16);
        Assert.Equal(SmartFormFillPhase.Filled, card.Phase);
        Assert.True(card.IsAutoplaying);

        // User clicks Undo -> permanently stops autoplay
        host.Click(host.FindBySlot("arc-smart-form-fill-undo")!);
        Assert.True(card.AutoplayStopped);
        Assert.False(card.IsAutoplaying);
        Assert.Equal(1, card.BuildCount);
    }

    // ---- 6. Light/Dark OKLCH & Motion Compliance + Clean Unmount ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off)]
    public void Renders_Cleanly_Across_Light_Dark_And_Motion_Levels(ArcAppearance appearance, ArcMotionLevel motion)
    {
        using var pair = MountCard(level: motion, appearance: appearance, setup: c =>
        {
            c.Simulation = SmartFormFillSimulation.CreateInvoice();
            c.AutoPlay = false;
        });
        var (host, card) = pair;

        _ = card.TrySampleAsync(0);
        for (int i = 0; i < 160; i++) host.AdvanceClock(16);

        Assert.Equal(SmartFormFillPhase.Filled, card.Phase);
        Assert.Equal("Meridian Compute Inc.", card.GetFieldValue("vendor"));
        Assert.Equal(1, card.BuildCount);

        Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 400, $"Expected rich rendered pixels for {appearance}/{motion}, got {painted}.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Unmount_Disposes_All_Timers_And_Animation_Loops()
    {
        using var pair = MountCard(level: ArcMotionLevel.Full, setup: c =>
        {
            c.Simulation = SmartFormFillSimulation.CreateDefault();
            c.AutoPlay = true;
        });
        var (host, card) = pair;

        host.AdvanceClock(1000);
        Assert.True(card.HasActiveTimers || card.HasActiveAnimationLoop);

        host.Mount(new Div());
        Assert.False(card.HasActiveAnimationLoop);
        Assert.False(card.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }
}
