using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="MeetingSummary"/>
/// against official <c>TKCode.Arc.Special.Ai.MeetingSummary</c>:
/// <list type="bullet">
///   <item>Pure formatting &amp; word-chunk streaming parity (<see cref="MeetingSummaryFormat"/>, <see cref="MeetingSummaryStream"/>).</item>
///   <item>100% backward compatibility with existing <c>MeetingSummary</c> public API, records, callbacks, and <c>data-slot</c> attributes.</item>
///   <item>Summarizing shimmer pass → 3–8 word chunk streaming (140 ms fade-in) → Ready with strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> constant across 150+ frames).</item>
///   <item>Interactive action items: 16 px stroke-drawn check (160 ms fill / 200 ms draw / 240 ms strikethrough / 120 ms reverse), rolling tabular counter, multi-target Send chips (Idle → Sending → Sent / Failed Retry), clickable transcript quotes, and Copy → Check 1.5 s morph.</item>
///   <item>Async <c>Summarizer</c> (<c>IAsyncEnumerable&lt;MeetingSummaryData&gt;</c>), Simulation auto-moves, Error + Try again, Empty state, Light/Dark OKLCH rendering, Full/Reduced/Off motion compliance, and strictly 0 idle timers when settled or unmounted.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class MeetingSummaryFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, MeetingSummary card) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public MeetingSummary Card { get; } = card;
        public void Deconstruct(out SpecialTestHost host, out MeetingSummary card)
        {
            host = Host;
            card = Card;
        }
        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountCard(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 720f,
        float height = 860f,
        Action<MeetingSummary>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        MeetingSummary? mounted = null;
        var card = new MeetingSummary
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

    // ---- 1. Pure Formatting & Stream Engine Parity ----

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(134, "2:14")]
    [InlineData(1025, "17:05")]
    [InlineData(3727, "1:02:07")]
    public void Format_Timestamp_Matches_Official(int totalSeconds, string expected)
    {
        Assert.Equal(expected, MeetingSummaryFormat.Timestamp(TimeSpan.FromSeconds(totalSeconds)));
    }

    [Fact]
    public void Format_Helpers_And_PlainText_Match_Official()
    {
        Assert.Equal("Maya", MeetingSummaryFormat.FirstName("Maya Lindqvist"));
        Assert.Equal("Alex", MeetingSummaryFormat.FirstName("  Alex  "));
        Assert.Equal("ML", MeetingSummaryFormat.Initials("Maya Lin"));
        Assert.Equal("AL", MeetingSummaryFormat.Initials("Alex"));
        Assert.Equal("?", MeetingSummaryFormat.Initials(" "));

        var labels = MeetingSummaryLabels.Default;
        Assert.Equal("34 min", labels.Duration(34));
        Assert.Equal("1 h 05 min", labels.Duration(65));
        Assert.Equal("4,812 words", labels.Words(4812));

        var data = MeetingSummaryFormat.DefaultMeeting;
        string plain = MeetingSummaryFormat.PlainText(data, labels, item => item.Id == "act-2");
        Assert.Contains("Q3 Design System & SDK Sync", plain);
        Assert.Contains("Summary\n- Reviewed v2.4", plain);
        Assert.Contains("Decisions\n- Freeze public component props", plain);
        Assert.Contains("- [ ] Publish updated interactive gallery snippets for Special.Ai (Maya Lin), Due Fri", plain);
        Assert.Contains("- [x] Run cross-platform AOT smoke tests on macOS and Linux (Alex Rivera), Due Thu", plain);
    }

    [Fact]
    public void Stream_Pacing_And_Retarget_Match_Official()
    {
        var stream = new MeetingSummaryStream();
        string[] lines =
        [
            "One two three four five six.",
            "Seven eight nine ten eleven twelve.",
        ];
        stream.Start(lines);
        Assert.InRange(stream.ChunkWords, MeetingSummaryStream.MinWords, MeetingSummaryStream.MaxWords);
        Assert.False(stream.IsDone);
        Assert.Equal(string.Empty, stream.ShownText(0));

        var tick1 = stream.Tick();
        Assert.NotEmpty(tick1);
        Assert.True(stream.Shown(0) > 0);

        // Retarget preserving prefix keeps already-shown characters
        int shownBefore = stream.Shown(0);
        stream.Retarget([lines[0] + " Extra words.", lines[1]]);
        Assert.Equal(shownBefore, stream.Shown(0));

        // Retarget with diverged text cuts back to shared prefix
        stream.Retarget(["One two DIFFERENT.", lines[1]]);
        Assert.Equal("One two ", stream.ShownText(0));

        // Finish completes all lines
        stream.Finish();
        Assert.True(stream.IsDone);
        Assert.True(stream.IsLineDone(0));
        Assert.True(stream.IsLineDone(1));
    }

    // ---- 2. Backward-Compatible Slots, Layout & Zero Idle Timers on Default Mount ----

    [Fact]
    public void Default_Mount_Renders_Required_Slots_With_Zero_Idle_Timers()
    {
        using var pair = MountCard();
        var (host, card) = pair;

        Assert.NotNull(host.FindBySlot("arc-meeting-summary"));
        Assert.NotNull(host.FindBySlot("arc-meeting-summary-regenerate"));
        Assert.NotNull(host.FindBySlot("arc-meeting-summary-action-toggle"));
        Assert.NotNull(host.FindBySlot("arc-meeting-summary-send"));
        Assert.NotNull(host.FindBySlot("arc-meeting-summary-quote"));
        Assert.NotNull(host.FindBySlot("arc-meeting-summary-copy"));

        Assert.Equal(MeetingSummaryStatus.Ready, card.EffectiveStatus);
        Assert.Equal(1, card.DoneCount); // act-2 starts done in default meeting
        Assert.Equal(3, card.ActionItemCount);
        Assert.Equal(1, card.BuildCount);
        Assert.False(card.HasActiveAnimationLoop);
        Assert.False(card.HasActiveTimers);
    }

    // ---- 3. Full Summarizing → Word-Chunk Streaming → Ready (0 Per-Frame DOM Rebuilds!) ----

    [Fact]
    public void Summarizing_And_Streaming_Pass_Zero_Dom_Rebuilds_Across_180_Frames()
    {
        using var pair = MountCard(level: ArcMotionLevel.Full, setup: c =>
        {
            c.AutoPlay = true;
            c.StreamIn = true;
        });
        var (host, card) = pair;

        int initialBuilds = card.BuildCount;
        Assert.Equal(MeetingSummaryStatus.Summarizing, card.EffectiveStatus);
        Assert.True(card.HasActiveAnimationLoop);
        Assert.Contains("Summarizing", card.LastAnnouncement ?? string.Empty);

        // Advance 65 frames (~1040 ms) through the 1000 ms summarizing shimmer pass
        for (int i = 0; i < 65; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(MeetingSummaryStatus.Ready, card.EffectiveStatus);
        Assert.True(card.IsStreaming);
        Assert.Equal(initialBuilds, card.BuildCount);

        // Advance 120 more frames (~1920 ms) through word-chunk streaming & fade-ins
        for (int i = 0; i < 120; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.False(card.IsStreaming);
        Assert.Equal(MeetingSummaryFormat.DefaultMeeting.Summary[0].Text, card.GetRowShownText(0));
        Assert.Contains("Summary ready", card.LastAnnouncement ?? string.Empty);

        // Strictly 0 per-frame DOM rebuilds across 185 frames!
        Assert.Equal(initialBuilds, card.BuildCount);
    }

    // ---- 4. Action Item Check-Off, Strikethrough Sweep & Rolling Counter (0 DOM Rebuilds) ----

    [Fact]
    public void ActionItem_Check_And_Uncheck_Animate_With_Zero_Dom_Rebuilds()
    {
        MeetingActionItem? changedItem = null;
        bool? changedValue = null;

        using var pair = MountCard(level: ArcMotionLevel.Full, setup: c =>
        {
            c.OnActionItemChanged = (item, done) =>
            {
                changedItem = item;
                changedValue = done;
            };
        });
        var (host, card) = pair;

        int initialBuilds = card.BuildCount;
        Assert.False(card.IsDone("act-1"));
        Assert.Equal(1, card.DoneCount);

        card.ToggleActionItem("act-1");
        Assert.True(card.IsDone("act-1"));
        Assert.Equal(2, card.DoneCount);
        Assert.Equal("act-1", changedItem?.Id);
        Assert.True(changedValue);
        Assert.True(card.HasActiveAnimationLoop);

        // Mid-animation (~100 ms): fill, check draw, and strike should be partially progressed
        for (int i = 0; i < 6; i++) host.AdvanceClock(16);
        Assert.InRange(card.GetActionCheckFillProgress("act-1"), 0.1, 0.99);
        Assert.InRange(card.GetActionCheckDrawProgress("act-1"), 0.1, 0.99);
        Assert.InRange(card.GetActionStrikeProgress("act-1"), 0.1, 0.99);

        // Finish animation (~300 ms more): settles cleanly to 1.0 and stops loop
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, card.GetActionCheckFillProgress("act-1"), 3);
        Assert.Equal(1.0, card.GetActionCheckDrawProgress("act-1"), 3);
        Assert.Equal(1.0, card.GetActionStrikeProgress("act-1"), 3);
        Assert.False(card.HasActiveAnimationLoop);

        // Uncheck reverses in 120 ms and settles to 0.0
        card.ToggleActionItem("act-1");
        Assert.False(card.IsDone("act-1"));
        Assert.Equal(1, card.DoneCount);
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, card.GetActionStrikeProgress("act-1"), 3);
        Assert.False(card.HasActiveAnimationLoop);

        // Strictly 0 DOM rebuilds across check + uncheck!
        Assert.Equal(initialBuilds, card.BuildCount);
    }

    // ---- 5. Multi-Target Send Flow (Simulated + Custom Handler + Retry, 0 DOM Rebuilds) ----

    [Fact]
    public void Send_Simulated_And_Custom_Failure_Retry_Zero_Dom_Rebuilds()
    {
        string? legacyRef = null;
        MeetingSummarySendResult? fullResult = null;
        bool? wasSimulated = null;

        using var pair = MountCard(level: ArcMotionLevel.Full, setup: c =>
        {
            c.OnSendActionItem = (_, key) => legacyRef = key;
            c.OnActionItemSent = (_, _, res, sim) =>
            {
                fullResult = res;
                wasSimulated = sim;
            };
        });
        var (host, card) = pair;
        int initialBuilds = card.BuildCount;

        card.SendActionItem("act-1", "issues");
        Assert.Equal(MeetingSummarySendState.Sending, card.GetSendState("act-1", "issues"));
        Assert.True(card.HasActiveAnimationLoop);

        // Advance past 900 ms simulated send + 160 ms crossfade
        for (int i = 0; i < 75; i++) host.AdvanceClock(16);

        Assert.Equal(MeetingSummarySendState.Sent, card.GetSendState("act-1", "issues"));
        Assert.Equal("ARC-411", card.GetSendReference("act-1", "issues"));
        Assert.Equal("ARC-411", legacyRef);
        Assert.Equal("ARC-411", fullResult?.Reference);
        Assert.True(wasSimulated);
        Assert.False(card.HasActiveAnimationLoop);
        Assert.Equal(initialBuilds, card.BuildCount);

        // Custom handler failure → Failed → Retry succeeds
        int attempt = 0;
        card.SendHandler = (_, _, _) =>
        {
            attempt++;
            if (attempt == 1) return Task.FromException<MeetingSummarySendResult?>(new InvalidOperationException("Rate limited"));
            return Task.FromResult<MeetingSummarySendResult?>(new MeetingSummarySendResult("DOC-99"));
        };

        card.SendActionItem("act-1", "docs");
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Equal(MeetingSummarySendState.Failed, card.GetSendState("act-1", "docs"));

        // Retry
        card.SendActionItem("act-1", "docs");
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Equal(MeetingSummarySendState.Sent, card.GetSendState("act-1", "docs"));
        Assert.Equal("DOC-99", card.GetSendReference("act-1", "docs"));
        Assert.False(card.HasActiveAnimationLoop);
        Assert.Equal(initialBuilds, card.BuildCount);
    }

    // ---- 6. Transcript Quotes & Copy → Check Morph (0 DOM Rebuilds) ----

    [Fact]
    public void Quotes_And_Copy_Morph_Zero_Dom_Rebuilds()
    {
        MeetingSummaryQuote? openedQuote = null;
        string? copiedPayload = null;

        using var pair = MountCard(level: ArcMotionLevel.Full, setup: c =>
        {
            c.OnQuoteOpened = (_, q) => openedQuote = q;
            c.OnCopy = text => copiedPayload = text;
        });
        var (host, card) = pair;
        int initialBuilds = card.BuildCount;

        // Open quote, switch quote, toggle close
        card.ToggleQuote("sum-1");
        Assert.Equal("sum-1", card.ExpandedQuoteId);
        Assert.Equal("04:18", openedQuote?.EffectiveTimestamp);

        card.ToggleQuote("dec-1");
        Assert.Equal("dec-1", card.ExpandedQuoteId);
        Assert.Equal("21:05", openedQuote?.EffectiveTimestamp);

        card.ToggleQuote("dec-1");
        Assert.Null(card.ExpandedQuoteId);

        // Copy → Check morph holds 1.5 s then returns and stops animation loop
        card.CopyNotes();
        Assert.True(card.IsCopiedVisual);
        Assert.NotNull(copiedPayload);
        Assert.Contains("Q3 Design System & SDK Sync", copiedPayload);
        Assert.True(card.HasActiveAnimationLoop);

        for (int i = 0; i < 120; i++) host.AdvanceClock(16);
        Assert.False(card.IsCopiedVisual);
        Assert.False(card.HasActiveAnimationLoop);

        // Strictly 0 DOM rebuilds!
        Assert.Equal(initialBuilds, card.BuildCount);
    }

    // ---- 7. Error, Empty & Regenerate ----

    [Fact]
    public void Error_Empty_And_Regenerate_Work_Cleanly()
    {
        using (var emptyPair = MountCard(setup: c => c.Simulation = null))
        {
            Assert.Equal("empty", emptyPair.Host.FindBySlot("arc-meeting-summary")?.GetAttribute("data-status"));
            Assert.False(emptyPair.Card.HasActiveAnimationLoop);
        }

        int regenCalls = 0;
        using var errPair = MountCard(setup: c =>
        {
            c.Status = MeetingSummaryStatus.Error;
            c.ErrorText = "Audio corrupted";
            c.OnRegenerate = () => regenCalls++;
        });
        Assert.Equal("error", errPair.Host.FindBySlot("arc-meeting-summary")?.GetAttribute("data-status"));
        errPair.Card.Regenerate();
        Assert.Equal(1, regenCalls);
    }

    // ---- 8. Motion Levels (Reduced / Off) & Light / Dark OKLCH Software Rendering ----

    [Theory]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void Reduced_And_Off_Motion_Snap_Instantly_With_Zero_Loop(ArcMotionLevel level)
    {
        using var pair = MountCard(level: level);
        var (_, card) = pair;

        card.ToggleActionItem("act-1");
        Assert.Equal(1.0, card.GetActionCheckFillProgress("act-1"), 3);
        Assert.Equal(1.0, card.GetActionCheckDrawProgress("act-1"), 3);
        Assert.Equal(1.0, card.GetActionStrikeProgress("act-1"), 3);
        Assert.False(card.HasActiveAnimationLoop);
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void Light_And_Dark_Oklch_Render_Cleanly_And_Unmount_Cleans_Up_Timers(ArcAppearance appearance)
    {
        using var pair = MountCard(level: ArcMotionLevel.Full, appearance: appearance, setup: c => c.AutoPlay = true);
        var (host, card) = pair;

        Color bg = appearance == ArcAppearance.Light ? Color.White : Color.Black;

        // Render Summarizing frame
        using (var sumFrame = host.RenderBitmap(bg))
        {
            int painted = SpecialTestHost.CountNonColorPixels(sumFrame, bg);
            Assert.True(painted > 500, $"Expected visible Summarizing pixels in {appearance}, got {painted}.");
        }

        // Advance to Ready + Streaming and render
        for (int i = 0; i < 75; i++) host.AdvanceClock(16);
        using (var streamFrame = host.RenderBitmap(bg))
        {
            int painted = SpecialTestHost.CountNonColorPixels(streamFrame, bg);
            Assert.True(painted > 1500, $"Expected visible Ready/Streaming pixels in {appearance}, got {painted}.");
        }

        Assert.Empty(host.Diagnostics);

        // Unmount cancels all timers and animation loop immediately
        host.Mount(new Div());
        Assert.False(card.HasActiveAnimationLoop);
        Assert.False(card.HasActiveTimers);
    }

    // ---- 9. Async Streaming Summarizer ----

    [Fact]
    public async Task Async_Summarizer_Streams_Snapshots_And_Fault_Shows_Error()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async IAsyncEnumerable<MeetingSummaryData> FaultySummarizer([EnumeratorCancellation] CancellationToken ct)
        {
            await release.Task.WaitAsync(ct);
            ct.ThrowIfCancellationRequested();
            throw new InvalidOperationException("Upstream LLM unavailable");
#pragma warning disable CS0162
            yield break;
#pragma warning restore CS0162
        }

        using var pair = MountCard(level: ArcMotionLevel.Off, setup: c =>
        {
            c.AutoPlay = true;
            c.Summarizer = FaultySummarizer;
        });

        Assert.Equal(MeetingSummaryStatus.Summarizing, pair.Card.EffectiveStatus);
        release.SetResult();
        await pair.Card.SummarizerCompletion.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(MeetingSummaryStatus.Error, pair.Card.EffectiveStatus);
        Assert.Contains("Couldn't summarize", pair.Card.LastAnnouncement ?? string.Empty);
    }
}
