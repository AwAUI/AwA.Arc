using System;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class AiAnalyticsBlockBehaviorTests
{
    [Fact]
    public void RevenueExplorer_TogglePreviousPeriod_RepaintsCanvasSurface()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        host.Mount(new RevenueExplorer());

        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var rect = BoundsOf(surface);
        Assert.True(rect.Width > 50f && rect.Height > 50f);

        using var before = host.RenderBitmap(Color.White);

        var priorSwitch = host.FindBySlot("arc-switch");
        Assert.NotNull(priorSwitch);
        host.Click(priorSwitch!);

        using var after = host.RenderBitmap(Color.White);
        int diff = CountDiffPixelsInRect(before, after, rect);
        Assert.True(diff > 10, $"Expected RevenueExplorer canvas to repaint when toggling Previous period, but diff pixels={diff}.");
    }

    [Fact]
    public void SmallMultiples_ChangeSortOrder_RepaintsFirstPanelCanvas()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        host.Mount(new SmallMultiples());

        var firstSurfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement).First();
        var rect = BoundsOf(firstSurfaceBefore);
        using var before = host.RenderBitmap(Color.White);

        var nameSortBtn = host.FindButtonByText("Name");
        Assert.NotNull(nameSortBtn);
        host.Click(nameSortBtn!);

        var firstSurfaceAfter = host.FindAll(static e => e is DrawingSurfaceElement).First();
        Assert.NotSame(firstSurfaceBefore, firstSurfaceAfter);

        using var after = host.RenderBitmap(Color.White);
        int diff = CountDiffPixelsInRect(before, after, rect);
        Assert.True(diff > 10, $"Expected first SmallMultiples panel canvas to repaint when sorting by Name, but diff pixels={diff}.");
    }

    [Fact]
    public void HorizonChart_ChangeSortOrder_RepaintsFirstRowCanvas()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        host.Mount(new HorizonChart());

        var firstSurfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement).First();
        var rect = BoundsOf(firstSurfaceBefore);
        using var before = host.RenderBitmap(Color.White);

        var nameSortBtn = host.FindButtonByText("Name");
        Assert.NotNull(nameSortBtn);
        host.Click(nameSortBtn!);

        var firstSurfaceAfter = host.FindAll(static e => e is DrawingSurfaceElement).First();
        Assert.NotSame(firstSurfaceBefore, firstSurfaceAfter);

        using var after = host.RenderBitmap(Color.White);
        int diff = CountDiffPixelsInRect(before, after, rect);
        Assert.True(diff > 10, $"Expected first HorizonChart row canvas to repaint when sorting by Name, but diff pixels={diff}.");
    }

    [Fact]
    public void MrrWaterfall_ClickCanvasBarSelectsStep_And_PeriodSwitchRepaintsCanvas()
    {
        using var host = new BlocksAndMobileHost(width: 1120f, height: 900f);
        host.Mount(new MrrWaterfall());

        // Initially Expansion is selected -> shows Apex Cloud in detail panel
        Assert.Contains("Apex Cloud", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var rect = BoundsOf(surface);

        // Click directly on the 6th bar ("Churn", index 5 of 7) inside the canvas
        float padX = 16f;
        float pw = MathF.Max(1f, rect.Width - padX * 2f);
        float churnX = rect.Left + padX + pw * (5.5f / 7f);
        float midY = rect.Top + rect.Height * 0.55f;
        host.ClickPoint(new Point(churnX, midY));

        Assert.Contains("Cobalt Systems", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        using var before = host.RenderBitmap(Color.White);
        var q1Btn = host.FindButtonByText("Q1 2026");
        Assert.NotNull(q1Btn);
        host.Click(q1Btn!);

        using var after = host.RenderBitmap(Color.White);
        int diff = CountDiffPixelsInRect(before, after, rect);
        Assert.True(diff > 10, $"Expected MrrWaterfall canvas to repaint with distinct Q1 bar proportions, but diff pixels={diff}.");
    }

    [Fact]
    public void MetricExplorer_KpiCardsAreAccessibleButtons_And_SelectMetric()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        host.Mount(new MetricExplorer());

        var revenueCardBtn = host.FindAll(static e =>
            string.Equals(e.Tag, "button", StringComparison.OrdinalIgnoreCase)
            && e.TextContent.Contains("Revenue", StringComparison.Ordinal)
            && e.TextContent.Contains("vs prior", StringComparison.Ordinal)).FirstOrDefault();

        Assert.NotNull(revenueCardBtn);
        Assert.Equal("false", revenueCardBtn!.GetAttribute("aria-pressed"));

        host.Click(revenueCardBtn);

        var revenueCardAfter = host.FindAll(static e =>
            string.Equals(e.Tag, "button", StringComparison.OrdinalIgnoreCase)
            && e.TextContent.Contains("Revenue", StringComparison.Ordinal)
            && e.TextContent.Contains("vs prior", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(revenueCardAfter);
        Assert.Equal("true", revenueCardAfter!.GetAttribute("aria-pressed"));
    }

    [Fact]
    public void KpiDrilldown_GrossChurnDrop_UsesSuccessPolarity()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        host.Mount(new KpiDrilldown());

        var churnCard = host.FindButtonByText("Gross Churn");
        Assert.NotNull(churnCard);

        var churnBadge = host.FindAll(e =>
            e.GetAttribute("data-variant") is not null
            && e.TextContent.Contains("-0.6%", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(churnBadge);
        Assert.Equal("success", churnBadge!.GetAttribute("data-variant"));
    }

    [Fact]
    public void AiComposer_ToolTogglesEnterPayload_StreamingFinishesViaClock_And_UploadFinishes()
    {
        string? sentPayload = null;
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        IReadOnlyList<string>? sentTools = null;
        host.Mount(new AiComposer { OnSend = p => sentPayload = p, OnSendWithTools = (_, tools) => sentTools = tools });

        // Initially att-2 is uploading; advancing Clock completes upload automatically
        Assert.Contains("Uploading 64%", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        AdvanceSeconds(host, 2.0);
        Assert.DoesNotContain("Uploading 64%", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Toggle Web off, toggle Files on (Code stays on)
        var webBtn = host.FindButtonByText("Web");
        var filesBtn = host.FindButtonByText("Files");
        Assert.NotNull(webBtn);
        Assert.NotNull(filesBtn);
        host.Click(webBtn!);
        host.Click(filesBtn!);

        var sendBtn = host.FindButtonByText("Send");
        Assert.NotNull(sendBtn);
        host.Click(sendBtn!);

        Assert.NotNull(sentPayload);
        Assert.DoesNotContain("tools:", sentPayload!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(["Code", "Files"], sentTools);

        // Should enter Streaming then finish automatically via Root.Clock
        Assert.Contains("Streaming", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        AdvanceSeconds(host, 3.0);
        Assert.DoesNotContain("Streaming", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("Ready", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.NotNull(host.FindButtonByText("Send"));

        // Reduced motion: Send still advances state to Ready immediately without streaming animation
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        host.Frame();
        var sendAgain = host.FindButtonByText("Send");
        Assert.NotNull(sendAgain);
        host.Click(sendAgain!);
        Assert.DoesNotContain("Streaming", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("Ready", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ModelArena_RunBattleUsesCustomPrompt_And_BlocksEloFarming()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 900f);
        host.Mount(new ModelArena());

        var input = host.FindAll(static e => e is InputElement).OfType<InputElement>().First();
        ClearAndTypeIntoInput(host, input, "Design an idempotent retry queue in PostgreSQL");

        var runBtn = host.FindButtonByText("Run battle");
        Assert.NotNull(runBtn);
        host.Click(runBtn!);

        string afterRun = host.Root.RootElement.TextContent;
        Assert.Contains("PostgreSQL", afterRun, StringComparison.OrdinalIgnoreCase);

        // Vote once
        var voteA = host.FindButtonByText("A is better");
        Assert.NotNull(voteA);
        host.Click(voteA!);

        string standingsAfterVote = ExtractEloSummary(host.Root.RootElement.TextContent);

        // Clicking Run battle again without changing prompt must NOT unlock voting or farm ELO
        var runAgain = host.FindButtonByText("Run battle");
        Assert.NotNull(runAgain);
        host.Click(runAgain!);

        var voteAAgain = host.FindButtonByText("A is better");
        Assert.NotNull(voteAAgain);
        host.Click(voteAAgain!);

        string standingsAfterRetry = ExtractEloSummary(host.Root.RootElement.TextContent);
        Assert.Equal(standingsAfterVote, standingsAfterRetry);
    }

    [Fact]
    public void EvalSuite_RepeatedRunsAdvanceProgress_And_EmptyFilterClearsDetailMismatch()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        host.Mount(new EvalSuite());

        // Filter to Regressed -> shows ev-3
        var regressedBtn = host.FindButtonByText("Regressed");
        Assert.NotNull(regressedBtn);
        host.Click(regressedBtn!);
        Assert.Contains("PII redaction in SQL summary", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // 1st click of Run eval fixes ev-3 -> Regressed filter is now empty; detail must NOT fall back to ev-1
        var runBtn1 = host.FindButtonByText("Run eval");
        Assert.NotNull(runBtn1);
        host.Click(runBtn1!);

        string afterRun1 = host.Root.RootElement.TextContent;
        Assert.DoesNotContain("Refund policy boundary ($250)", afterRun1, StringComparison.Ordinal);

        // Switch back to All -> candidate pass rate should be 80%, ev-5 still Failing
        var allBtn = host.FindButtonByText("All");
        Assert.NotNull(allBtn);
        host.Click(allBtn!);
        Assert.Contains("80%", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // 2nd click of Run eval must meaningfully advance results (fixes ev-5 -> 100%)
        var runBtn2 = host.FindButtonByText("Run eval");
        Assert.NotNull(runBtn2);
        host.Click(runBtn2!);
        Assert.Contains("100%", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void PromptStudio_ParsesVariablesFromTemplate_And_PreventsSelfComparison()
    {
        using var host = new BlocksAndMobileHost(width: 1120f, height: 840f);
        host.Mount(new PromptStudio());

        var textarea = host.FindBySlot("arc-textarea") as InputElement;
        Assert.NotNull(textarea);
        ClearAndTypeIntoInput(host, textarea!, "Alert {{customer}} about {{region}} failover.");

        string afterEdit = host.Root.RootElement.TextContent;
        Assert.Contains("{{region}}", afterEdit, StringComparison.Ordinal);
        Assert.DoesNotContain("{{tone}}", afterEdit, StringComparison.Ordinal);

        // Fill the newly parsed {{region}} variable input and Run
        var inputs = host.FindAll(static e => e is InputElement && e.GetAttribute("data-slot") != "arc-textarea")
            .OfType<InputElement>()
            .ToArray();
        Assert.Equal(2, inputs.Length);
        ClearAndTypeIntoInput(host, inputs[1], "EU-Central");

        var runBtn = host.FindButtonByText("Run");
        Assert.NotNull(runBtn);
        host.Click(runBtn!);
        Assert.Contains("EU-Central", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Switch version to v2.3 -> must NOT compare v2.3 against v2.3
        var versionTrigger = host.FindButtonByText("v2.4");
        Assert.NotNull(versionTrigger);
        host.Click(versionTrigger!);

        var v23Option = host.FindAllBySlot("arc-select-item")
            .FirstOrDefault(e => e.TextContent.Contains("v2.3", StringComparison.Ordinal));
        Assert.NotNull(v23Option);
        host.Click(v23Option!);

        Assert.DoesNotContain("v2.3 (Live) baseline", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void AiSearchBar_ClassicResultsClickable_And_SourcesAndFollowUpsRespondToQuery()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 1600f);
        host.Mount(new AiSearchBar());

        // Classic results must be clickable buttons
        var classicResultBtn = host.FindButtonByText("Dead-letter replay API endpoint");
        Assert.NotNull(classicResultBtn);
        host.Click(classicResultBtn!);
        var selectedBtn = host.FindButtonByText("Dead-letter replay API endpoint");
        Assert.NotNull(selectedBtn);
        Assert.Equal("true", selectedBtn!.GetAttribute("aria-pressed"));
        Assert.Contains("Viewing: Dead-letter replay API endpoint", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Clicking a follow-up must update BOTH AI overview answer AND cited sources (not stay stuck on 503 / Gateway Error Handling)
        var followUpBtn = host.FindButtonByText("Show signature verification code");
        Assert.NotNull(followUpBtn);
        host.Click(followUpBtn!);

        string textAfterFollowUp = host.Root.RootElement.TextContent;
        Assert.Contains("X-Arc-Signature-256", textAfterFollowUp, StringComparison.Ordinal);
        Assert.DoesNotContain("returns HTTP 503", textAfterFollowUp, StringComparison.Ordinal);
        Assert.DoesNotContain("Gateway Error Handling", textAfterFollowUp, StringComparison.Ordinal);
    }

    [Fact]
    public void AiAnswer_RelatedQuestionAndFollowUpUpdateBodyAndSources()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 1600f);
        host.Mount(new AiAnswer());

        Assert.Contains("NativeAOT & Trimming in .NET 11", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Click a related question -> body and sources must update, not just title
        var relatedBtn = host.FindButtonByText("How do I register custom Tailwind themes for AOT?");
        Assert.NotNull(relatedBtn);
        host.Click(relatedBtn!);

        string afterRelated = host.Root.RootElement.TextContent;
        Assert.DoesNotContain("NativeAOT & Trimming in .NET 11", afterRelated, StringComparison.Ordinal);
        Assert.Contains("Tailwind", afterRelated, StringComparison.OrdinalIgnoreCase);

        // Type custom follow-up and submit -> body and sources update to reflect the follow-up
        var followUpInput = host.FindAll(static e => e is InputElement).OfType<InputElement>().First();
        ClearAndTypeIntoInput(host, followUpInput, "How do I avoid layout shifts in dashboards?");
        var askBtn = host.FindButtonByText("Ask");
        Assert.NotNull(askBtn);
        host.Click(askBtn!);

        string afterFollowUp = host.Root.RootElement.TextContent;
        Assert.Contains("layout shifts", afterFollowUp, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Arc Design System Benchmarks", afterFollowUp, StringComparison.Ordinal);
    }

    [Fact]
    public void AiInlineEdit_NextRewriteStartsFromTheAcceptedPassage()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 900f);
        host.Mount(new AiInlineEdit());
        host.Click(host.FindButtonByText("Shorter")!);
        Assert.DoesNotContain("0 pending of 0", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        host.Click(host.FindButtonByText("Accept all")!);
        // The passage already is the short version, so asking for it again changes nothing.
        host.Click(host.FindButtonByText("Shorter")!);
        Assert.Contains("0 pending of 0", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void AiInlineEdit_AcceptAllPreservesRejectedHunks_And_RewriteUsesInstruction()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 1600f);
        host.Mount(new AiInlineEdit());

        // Reject the first individual hunk (not "Reject all")
        var rejectBtn = host.FindButtons().First(b => string.Equals(b.TextContent.Trim(), "Reject", StringComparison.Ordinal));
        host.Click(rejectBtn);
        Assert.Contains("Rejected", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Click Accept all -> must preserve the rejected hunk instead of overwriting it
        var acceptAllBtn = host.FindButtonByText("Accept all");
        Assert.NotNull(acceptAllBtn);
        host.Click(acceptAllBtn!);

        string afterAcceptAll = host.Root.RootElement.TextContent;
        Assert.Contains("Rejected", afterAcceptAll, StringComparison.Ordinal);
        Assert.Contains("0 pending", afterAcceptAll, StringComparison.Ordinal);

        // Type custom instruction and click Rewrite -> output must react to the instruction
        var input = host.FindAll(static e => e is InputElement).OfType<InputElement>().First();
        ClearAndTypeIntoInput(host, input, "Convert to concise bullet points");
        var rewriteBtn = host.FindButtonByText("Rewrite");
        Assert.NotNull(rewriteBtn);
        host.Click(rewriteBtn!);

        string afterRewrite = host.Root.RootElement.TextContent;
        Assert.Contains("•", afterRewrite, StringComparison.Ordinal);
    }

    [Fact]
    public void AgentOrchestrator_ClockDrivesPlayback_RespectsPauseAndReducedMotion()
    {
        using var host = new BlocksAndMobileHost(width: 1120f, height: 840f);
        host.Mount(new AgentOrchestrator());

        // Starts at Step 4/4; clicking Replay starts live clock progression from Step 0/4
        var replayBtn = host.FindButtonByText("Replay");
        Assert.NotNull(replayBtn);
        host.Click(replayBtn!);
        Assert.Contains("Step 0/4", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        AdvanceSeconds(host, 1.0);
        Assert.Contains("Step 1/4", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Pause freezes clock progression
        var pauseBtn = host.FindButtonByText("Pause");
        Assert.NotNull(pauseBtn);
        host.Click(pauseBtn!);
        AdvanceSeconds(host, 4.0);
        Assert.Contains("Step 1/4", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Resume continues advancing via clock to Step 4/4
        var resumeBtn = host.FindButtonByText("Resume");
        Assert.NotNull(resumeBtn);
        host.Click(resumeBtn!);
        AdvanceSeconds(host, 4.0);
        Assert.Contains("Step 4/4", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Reduced motion: state still advances without waiting on animated loop
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        host.Frame();
        var replayReduced = host.FindButtonByText("Replay");
        Assert.NotNull(replayReduced);
        host.Click(replayReduced!);
        Assert.Contains("Step 0/4", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        var stepReduced = host.FindButtonByText("Step");
        Assert.NotNull(stepReduced);
        host.Click(stepReduced!);
        Assert.Contains("Step 1/4", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void AiFeatureLaunch_ClockLoopsFrames_RespectsPauseAndReducedMotion()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        host.Mount(new AiFeatureLaunch());

        Assert.Contains("3 · Review inline diff", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Advances automatically via Root.Clock
        AdvanceSeconds(host, 2.2);
        Assert.Contains("1 · Select passage", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Pause stops auto-advancing
        var pauseBtn = host.FindButtonByText("Pause");
        Assert.NotNull(pauseBtn);
        host.Click(pauseBtn!);
        AdvanceSeconds(host, 5.0);
        Assert.Contains("1 · Select passage", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Resume restarts auto-advancing
        var resumeBtn = host.FindButtonByText("Resume");
        Assert.NotNull(resumeBtn);
        host.Click(resumeBtn!);
        AdvanceSeconds(host, 2.2);
        Assert.Contains("2 · Describe edit", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Reduced motion disables auto-loop animation while manual Next frame still advances state
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        host.Frame();
        AdvanceSeconds(host, 5.0);
        Assert.Contains("2 · Describe edit", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        var nextBtn = host.FindButtonByText("Next frame");
        Assert.NotNull(nextBtn);
        host.Click(nextBtn!);
        Assert.Contains("3 · Review inline diff", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void CallInsights_ClockAdvancesPlayhead_RespectsPauseAndReducedMotion()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 900f);
        host.Mount(new CallInsights());

        Assert.Contains("12:00 / 26:00", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Click Play -> must NOT jump +5m in one shot; should advance via Root.Clock
        var playBtn = host.FindButtonByText("Play");
        Assert.NotNull(playBtn);
        host.Click(playBtn!);
        Assert.Contains("12:00 / 26:00", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        AdvanceSeconds(host, 1.6);
        string afterTick = host.Root.RootElement.TextContent;
        Assert.DoesNotContain("12:00 / 26:00", afterTick, StringComparison.Ordinal);

        // Pause freezes playhead
        var pauseBtn = host.FindButtonByText("Pause");
        Assert.NotNull(pauseBtn);
        host.Click(pauseBtn!);
        string frozenTime = ExtractPlayhead(host.Root.RootElement.TextContent);
        AdvanceSeconds(host, 3.0);
        Assert.Equal(frozenTime, ExtractPlayhead(host.Root.RootElement.TextContent));

        // Reduced motion: Play advances playhead immediately without continuous animated loop
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        host.Frame();
        var playReduced = host.FindButtonByText("Play");
        Assert.NotNull(playReduced);
        host.Click(playReduced!);
        Assert.NotEqual(frozenTime, ExtractPlayhead(host.Root.RootElement.TextContent));
    }

    [Fact]
    public void TimerDrivenAiBlocks_DisposeTimersCleanlyOnUnmount()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);

        // Mount each timer-driven block in active state, unmount, and advance Clock with zero errors
        host.Mount(new AiComposer());
        var sendBtn = host.FindButtonByText("Send");
        Assert.NotNull(sendBtn);
        host.Click(sendBtn!);
        host.Root.Unmount();
        AdvanceSeconds(host, 5.0);

        host.Mount(new AgentOrchestrator());
        var replayBtn = host.FindButtonByText("Replay");
        Assert.NotNull(replayBtn);
        host.Click(replayBtn!);
        host.Root.Unmount();
        AdvanceSeconds(host, 5.0);

        host.Mount(new AiFeatureLaunch());
        host.Root.Unmount();
        AdvanceSeconds(host, 5.0);

        host.Mount(new CallInsights());
        var playBtn = host.FindButtonByText("Play");
        Assert.NotNull(playBtn);
        host.Click(playBtn!);
        host.Root.Unmount();
        AdvanceSeconds(host, 5.0);
    }

    private static Rect BoundsOf(Element el)
    {
        var r = el.BoundingRect;
        return r.IsFinite && r.Width > 0f ? r : el.GetBoundingClientRect();
    }

    private static int CountDiffPixelsInRect(Bitmap a, Bitmap b, Rect rect)
    {
        int x0 = Math.Clamp((int)MathF.Floor(rect.Left), 0, Math.Min(a.Width, b.Width) - 1);
        int y0 = Math.Clamp((int)MathF.Floor(rect.Top), 0, Math.Min(a.Height, b.Height) - 1);
        int x1 = Math.Clamp((int)MathF.Ceiling(rect.Right), 0, Math.Min(a.Width, b.Width));
        int y1 = Math.Clamp((int)MathF.Ceiling(rect.Bottom), 0, Math.Min(a.Height, b.Height));
        int diff = 0;
        for (int y = y0; y < y1; y++)
        {
            var rowA = a.GetRow(y);
            var rowB = b.GetRow(y);
            for (int x = x0; x < x1; x++)
            {
                int i = x * 4;
                if (Math.Abs(rowA[i] - rowB[i]) > 3
                    || Math.Abs(rowA[i + 1] - rowB[i + 1]) > 3
                    || Math.Abs(rowA[i + 2] - rowB[i + 2]) > 3)
                {
                    diff++;
                }
            }
        }
        return diff;
    }

    private static void AdvanceSeconds(BlocksAndMobileHost host, double seconds)
    {
        int steps = Math.Max(1, (int)Math.Ceiling(seconds / 0.1));
        var step = TimeSpan.FromSeconds(seconds / steps);
        for (int i = 0; i < steps; i++)
        {
            host.Clock.Advance(step);
            host.Frame();
        }
    }

    private static void ClearAndTypeIntoInput(BlocksAndMobileHost host, InputElement input, string text)
    {
        input.Focus();
        host.Frame();
        int len = input.Value?.Length ?? 0;
        if (len > 0)
        {
            input.SetSelectionRange(0, len);
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Root.Input.DispatchKey(new RawKeyEvent(
                RawKeyEventType.Down,
                PhysicalKey.Backspace,
                KeyModifiers.None,
                isRepeat: false,
                nativeCode: 0,
                host.Clock.Now,
                "Backspace"));
            host.Frame();
        }
        host.Root.Input.DispatchTextInput(text);
        host.Frame();
    }

    private static string ExtractEloSummary(string text)
    {
        var matches = System.Text.RegularExpressions.Regex.Matches(text, @"ELO \d+");
        return string.Join(",", matches.Select(m => m.Value));
    }

    private static string ExtractPlayhead(string text)
    {
        var match = System.Text.RegularExpressions.Regex.Match(text, @"\d{2}:00 / 26:00");
        return match.Success ? match.Value : "";
    }
}
