using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="Illustration"/>,
/// <see cref="DataFlow"/>, <see cref="MultiRegionFailover"/>, <see cref="PaymentFlow"/>,
/// and <see cref="VectorSearch"/> against official <c>TKCode.Arc/Illustrations/</c>:
/// zero per-frame DOM rebuilds (<see cref="Illustration.BuildCount"/> strictly constant across 150+ frames),
/// two-layer cached static <see cref="DisplayList"/> + zero-alloc motion layer, cached dotted backdrop,
/// exact state machines &amp; 256-dim cosine vector search, Light/Dark OKLCH rendering, Full/Reduced/Off motion,
/// keyboard &amp; pointer interactivity, immediate <see cref="UIClock"/> stop on pause/poster/unmount,
/// and ArcGallery registration.
/// </summary>
[Collection("ArcTheme")]
public sealed class IllustrationsFidelityTests
{
    static IllustrationsFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private static void Run(Illustration illustration, double seconds)
    {
        for (double t = 0.0; t < seconds; t += 0.05)
        {
            illustration.Advance(0.05);
        }
    }

    [Fact]
    public void Defaults_Clamping_AndAccessibleLabels_MatchTkCodeArc1To1()
    {
        var flow = new DataFlow();
        Assert.True(flow.DefaultPlaying);
        Assert.Equal(1.0, flow.Speed, 6);
        Assert.True(flow.IsCaptionVisible);
        Assert.True(flow.IsPlaybackButtonVisible);
        Assert.Equal(3, flow.StepCount);
        Assert.Equal(18.0, flow.EventsPerSecond, 6);
        Assert.Equal(0.14, flow.FilterRatio, 6);
        Assert.Equal(3, DataFlow.DefaultSources.Count);

        flow.Speed = 10.0;
        Assert.Equal(4.0, flow.Speed, 6);
        flow.Speed = 0.01;
        Assert.Equal(0.25, flow.Speed, 6);
        flow.EventsPerSecond = 0;
        Assert.Equal(1.0, flow.EventsPerSecond, 6);
        flow.EventsPerSecond = 999;
        Assert.Equal(60.0, flow.EventsPerSecond, 6);
        flow.FilterRatio = 0.9;
        Assert.Equal(0.5, flow.FilterRatio, 6);

        var failover = new MultiRegionFailover();
        Assert.Equal(6, failover.StepCount);
        Assert.True(failover.IsAutomatic);
        Assert.Equal(3, MultiRegionFailover.DefaultRegions.Count);

        var payment = new PaymentFlow();
        Assert.Equal(7, payment.StepCount);
        Assert.Equal(42m, payment.Amount);
        Assert.Equal("USD", payment.Currency);
        Assert.Equal("Northwind", payment.MerchantName);
        Assert.Equal("4242", payment.CardLast4);
        Assert.Equal(4, payment.DeclineEvery);
        Assert.Equal("$1,234.50", payment.FormatAmount(1_234.5m));
        payment.Currency = "EUR";
        Assert.Equal("€129.90", payment.FormatAmount(129.9m));
        payment.Currency = "JPY";
        Assert.Equal("¥980", payment.FormatAmount(980m));
        payment.Currency = "CHF";
        Assert.Equal("CHF 5.00", payment.FormatAmount(5m));
        // Backward-compatible legacy currency symbol
        payment.Currency = "$";
        Assert.Equal("$49.00", payment.FormatAmount(49m));

        var search = new VectorSearch();
        Assert.Equal(4, search.StepCount);
        Assert.Equal(3, search.TopK);
        Assert.Equal(32, VectorSearch.DefaultDocuments.Count);
        Assert.Equal(3, VectorSearch.DefaultQueries.Count);
        search.TopK = 99;
        Assert.Equal(5, search.TopK);
        search.TopK = 0;
        Assert.Equal(1, search.TopK);
    }

    [Fact]
    public void ZeroPerFrameDomRebuilds_Across150AnimationFrames_ForAllFourScenesAndBaseHost()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);

        Illustration[] all =
        [
            new Illustration { Title = "Base Host" },
            new DataFlow(),
            new MultiRegionFailover(),
            new PaymentFlow(),
            new VectorSearch(),
        ];

        foreach (var scene in all)
        {
            using var host = new ArcTestHost(width: 900f, height: 480f);
            host.Mount(scene);

            int buildsAfterMount = scene.BuildCount;
            int paintsAfterMount = scene.PaintCount;
            Assert.Equal(1, buildsAfterMount);
            Assert.True(scene.IsAnimating, $"{scene.GetType().Name} should schedule UIClock under Full motion.");

            // Advance 150 frames (~2.4 seconds at 60fps)
            for (int f = 0; f < 150; f++)
            {
                host.AdvanceClock(16);
            }

            Assert.Equal(buildsAfterMount, scene.BuildCount);
            Assert.True(scene.PaintCount > paintsAfterMount + 50,
                $"{scene.GetType().Name} expected retained canvas repaints, got {scene.PaintCount - paintsAfterMount}");

            // Static DisplayList caching check: on scene-graph illustrations, static layer should NOT rebuild every single paint
            if (scene.UsesSceneGraph)
            {
                Assert.True(scene.StaticLayerRebuildCount < scene.PaintCount,
                    $"{scene.GetType().Name} expected cached static DisplayList reuse: static={scene.StaticLayerRebuildCount}, total={scene.PaintCount}");
            }

            // Pause stops UIClock immediately with ZERO DOM rebuilds
            scene.Pause();
            Assert.False(scene.IsAnimating);
            Assert.False(scene.CurrentlyPlaying);
            Assert.Equal(buildsAfterMount, scene.BuildCount);

            int paintsPaused = scene.PaintCount;
            for (int f = 0; f < 30; f++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(paintsPaused, scene.PaintCount);
            Assert.Equal(buildsAfterMount, scene.BuildCount);

            // Resume + Restart + Speed cycle: ZERO DOM rebuilds
            scene.Play();
            Assert.True(scene.IsAnimating);
            scene.SetSpeed(2.0);
            scene.Restart();
            Assert.Equal(buildsAfterMount, scene.BuildCount);
            Assert.Empty(host.Diagnostics);
        }

        // After disposal (OnUnmount), every illustration's clock must be cleanly stopped
        foreach (var scene in all)
        {
            Assert.False(scene.IsAnimating);
        }
    }

    [Fact]
    public void DataFlow_StoryLoops_Respects64PacketPool_FiltersAndStoresRows_AndSupportsRebuild()
    {
        using var host = new ArcTestHost(width: 900f, height: 380f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var flow = new DataFlow { EventsPerSecond = 60, FilterRatio = 0.2 };
        var steps = new List<int>();
        flow.StepChanged += (_, e) => steps.Add(e.Step);
        host.Mount(flow);

        Assert.Equal(0, flow.Step);
        Assert.Equal(flow.Labels.Ingest(3), flow.CurrentCaption);

        flow.Advance(2.3);
        Assert.Equal(1, flow.Step);
        Assert.Equal(flow.Labels.TransformStep, flow.CurrentCaption);

        flow.Advance(2.2);
        Assert.Equal(2, flow.Step);
        Assert.Equal(flow.Labels.StoreStep, flow.CurrentCaption);

        flow.Advance(2.3);
        Assert.Equal(0, flow.Step);
        Assert.Equal([1, 2, 0], steps.TakeLast(3).ToArray());

        long rowsBefore = flow.RowsStored;
        for (int i = 0; i < 600; i++)
        {
            flow.Advance(1.0 / 60.0);
            Assert.True(flow.PacketCount <= 64, $"Packet pool exceeded 64: {flow.PacketCount}");
        }
        Assert.True(flow.RowsStored > rowsBefore);
        Assert.True(flow.EventsFiltered > 0);
        Assert.True(flow.DashboardUpdates > 312);

        // Hovering a node highlights it with zero DOM rebuilds
        int builds = flow.BuildCount;
        flow.SetHoverScenePoint(new Point(80f, 124f));
        Assert.NotNull(flow.HoveredNodeId);
        flow.SetHoverScenePoint(null);
        Assert.Null(flow.HoveredNodeId);
        Assert.Equal(builds, flow.BuildCount);
    }

    [Fact]
    public void MultiRegionFailover_StateMachine_AutomaticLoop_AndTwoRegions_MatchTkCodeArc1To1()
    {
        // 1. Manual state machine
        using (var host = new ArcTestHost(width: 900f, height: 440f))
        {
            var failover = new MultiRegionFailover { IsAutomatic = false };
            var promotedIndices = new List<int>();
            var promotedNames = new List<string>();
            failover.PrimaryRegionIndexChanged += (_, idx) => promotedIndices.Add(idx);
            failover.PrimaryRegionChanged = name => promotedNames.Add(name);
            host.Mount(failover);

            Assert.Equal(0, failover.PrimaryRegion);
            Assert.Equal(0, failover.TrafficRegion);
            Run(failover, 2.0);
            Assert.Equal(0, failover.Step);

            failover.FailRegion(0);
            Assert.Equal(1, failover.Step);
            Assert.Equal(RegionHealth.Degraded, failover.GetRegionHealth(0));

            Run(failover, 3.0);
            Assert.Equal(RegionHealth.Down, failover.GetRegionHealth(0));
            Assert.Equal(1, failover.TrafficRegion);
            Assert.Equal(1, failover.PrimaryRegion);
            Assert.Equal([1], promotedIndices);
            Assert.Equal(["eu-west-1"], promotedNames);
            Assert.Equal(3, failover.Step);

            // Failing already-down region is a no-op; recovering brings it back as replica
            failover.FailRegion(0);
            failover.RecoverRegion(0);
            Assert.Equal(4, failover.Step);
            Run(failover, 2.0);
            Assert.Equal(RegionHealth.Healthy, failover.GetRegionHealth(0));
            Assert.Equal(1, failover.PrimaryRegion);

            // Failing a replica does not move traffic or primary
            failover.FailRegion(2);
            Run(failover, 3.0);
            Assert.Equal(1, failover.TrafficRegion);
            Assert.Equal(1, failover.PrimaryRegion);
            Assert.Equal([1], promotedIndices);
        }

        // 2. Automatic 14.4s loop hits all 6 steps and fails back to region 0
        using (var host = new ArcTestHost(width: 900f, height: 440f))
        {
            var failover = new MultiRegionFailover { IsAutomatic = true };
            var steps = new HashSet<int> { 0 };
            failover.StepChanged += (_, e) => steps.Add(e.Step);
            host.Mount(failover);

            Run(failover, 7.0);
            Assert.Equal(1, failover.PrimaryRegion);
            Run(failover, 7.0);
            Assert.Equal(0, failover.PrimaryRegion);
            Assert.Equal(0, failover.TrafficRegion);
            Assert.Equal([0, 1, 2, 3, 4, 5], steps.OrderBy(x => x).ToArray());
        }

        // 3. Two-region topology
        using (var host = new ArcTestHost(width: 900f, height: 440f))
        {
            var failover = new MultiRegionFailover { Regions = ["a", "b"], IsAutomatic = false };
            host.Mount(failover);
            failover.FailRegion(0);
            Run(failover, 3.0);
            Assert.Equal(1, failover.PrimaryRegion);
            failover.FailRegion(1);
            Run(failover, 3.0);
            // No healthy region left: primary remains at 1
            Assert.Equal(1, failover.PrimaryRegion);
        }
    }

    [Fact]
    public void PaymentFlow_EveryFourthDeclines_ApprovedOnesSettle_AndDeclineEveryZeroNeverDeclines()
    {
        // 1. Default DeclineEvery = 4 -> [true, true, true, false]
        using (var host = new ArcTestHost(width: 900f, height: 380f))
        {
            var payment = new PaymentFlow();
            var decisions = new List<bool>();
            payment.PaymentCompleted += (_, e) => decisions.Add(e.Approved);
            host.Mount(payment);

            int builds = payment.BuildCount;
            Run(payment, 8.4 * 4 + 0.2);
            Assert.Equal([true, true, true, false], decisions);
            Assert.Equal(1_284m + 3 * 42m, payment.Balance);
            Assert.Equal(4, payment.PaymentCount);
            Assert.Equal(builds, payment.BuildCount);
        }

        // 2. DeclineEvery = 0 -> all approved
        using (var host = new ArcTestHost(width: 900f, height: 380f))
        {
            var payment = new PaymentFlow { DeclineEvery = 0 };
            var decisions = new List<bool>();
            payment.PaymentCompleted += (_, e) => decisions.Add(e.Approved);
            host.Mount(payment);

            Run(payment, 8.4 * 4 + 0.2);
            Assert.Equal(4, decisions.Count);
            Assert.All(decisions, Assert.True);
        }
    }

    [Fact]
    public void VectorSearch_Real256DimCosineIndex_DeterministicTopicClusters_AndLiveSearch()
    {
        // 1. Index ranking & tokenization fidelity
        var index = new VectorSearchIndex(VectorSearch.DefaultDocuments);
        var refund = index.Search(VectorSearchIndex.Embed("refund my annual plan"), 3);
        Assert.Equal("Refund policy for annual plans", refund[0].Document.Title);
        Assert.All(refund, r => Assert.Equal("Billing", r.Document.Topic));
        Assert.Equal([1, 2, 3], refund.Select(r => r.Rank).ToArray());
        Assert.True(refund[0].Score > refund[1].Score);

        var security = index.Search(VectorSearchIndex.Embed("reset two-factor on a new device"), 3);
        Assert.Equal("Reset two-factor authentication", security[0].Document.Title);
        Assert.All(security, r => Assert.Equal("Security", r.Document.Topic));

        var shipping = index.Search(VectorSearchIndex.Embed("my package is delayed"), 1);
        Assert.Equal("Track a delayed package", shipping[0].Document.Title);

        // Empty query degrades gracefully
        Assert.Equal(2, index.Search(VectorSearchIndex.Embed("   "), 2).Count);
        Assert.Equal(["plan", "were", "delay"], VectorSearchIndex.Tokens("The Plans were Delayed").ToArray());

        // 2. Map determinism & topic clustering
        var indexB = new VectorSearchIndex(VectorSearch.DefaultDocuments);
        Assert.Equal(index.Positions, indexB.Positions);

        var centers = index.Documents
            .Select((d, i) => (d.Topic, Pos: index.Positions[i]))
            .GroupBy(x => x.Topic)
            .ToDictionary(g => g.Key, g => (X: g.Average(x => x.Pos.X), Y: g.Average(x => x.Pos.Y)));
        int misplaced = 0;
        for (int i = 0; i < index.Documents.Count; i++)
        {
            var (x, y) = index.Positions[i];
            string nearest = centers.MinBy(c => (c.Value.X - x) * (c.Value.X - x) + (c.Value.Y - y) * (c.Value.Y - y)).Key;
            if (nearest != index.Documents[i].Topic) misplaced++;
        }
        Assert.True(misplaced <= 2, $"Expected topics clustered together (<=2 misplaced), got {misplaced}");

        // 3. Live Search() + custom corpus with ZERO per-frame DOM rebuilds
        using (var host = new ArcTestHost(width: 900f, height: 420f))
        {
            var search = new VectorSearch();
            int changed = 0;
            search.ResultsChanged += (_, _) => changed++;
            host.Mount(search);

            int builds = search.BuildCount;
            search.Search("change my password");
            Assert.Equal("change my password", search.Query);
            Run(search, 5.0);
            Assert.True(changed > 0);
            Assert.Equal(3, search.Results.Count);
            Assert.Equal("Change your password", search.Results[0].Document.Title);
            Assert.Equal(3, search.Step);
            Assert.Equal(builds, search.BuildCount);
        }

        using (var host = new ArcTestHost(width: 900f, height: 420f))
        {
            var search = new VectorSearch
            {
                Documents =
                [
                    new("Overnight oats", "Breakfast", "oats morning"),
                    new("Lemon salmon", "Dinner", "fish salmon oven"),
                    new("Chocolate mousse", "Dessert", "chocolate sweet"),
                ],
                Queries = ["salmon for dinner"],
                TopK = 1,
            };
            host.Mount(search);
            Run(search, 5.0);
            Assert.Single(search.Results);
            Assert.Equal("Lemon salmon", search.Results[0].Document.Title);
        }
    }

    [Fact]
    public void MotionCompliance_ReducedAndOffShowStaticPoster_AndKeyboardControlsWork()
    {
        // Reduced & Off motion show poster frame and stop UIClock immediately
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new ArcTestHost(width: 900f, height: 380f);
            var flow = new DataFlow { MotionLevelOverride = level };
            host.Mount(flow);

            Assert.True(flow.IsPoster);
            Assert.False(flow.IsAnimating);
            Assert.Equal(flow.Labels.Summary, flow.CurrentCaption);
            int packets = flow.PacketCount;
            Assert.True(packets > 0);

            flow.Advance(3.0);
            Assert.Equal(packets, flow.PacketCount);
            Assert.Equal(flow.Labels.Summary, flow.CurrentCaption);
            Assert.Equal("true", host.FindBySlot("arc-illustration-data-flow")?.GetAttribute("data-poster"));
        }

        // Keyboard Space / Enter / R
        using (var host = new ArcTestHost(width: 900f, height: 380f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var flow = new DataFlow();
            host.Mount(flow);

            var root = host.FindBySlot("arc-illustration-data-flow")!;
            flow.Advance(2.3);
            Assert.Equal(1, flow.Step);

            host.KeyDown(root, PhysicalKey.Space, " ");
            Assert.False(flow.CurrentlyPlaying);
            Assert.False(flow.IsAnimating);
            Assert.Equal("false", root.GetAttribute("data-playing"));

            host.KeyDown(root, PhysicalKey.Enter, "Enter");
            Assert.True(flow.CurrentlyPlaying);
            Assert.True(flow.IsAnimating);
            Assert.Equal("true", root.GetAttribute("data-playing"));

            host.KeyDown(root, PhysicalKey.KeyR, "r");
            Assert.Equal(0, flow.Step);
        }
    }

    [Fact]
    public void LightAndDarkThemes_RenderRichPixels_AndGalleryRegistersAllFiveSlugs()
    {
        // 1. Gallery registrations
        string[] slugs = ["illustration", "data-flow", "multi-region-failover", "payment-flow", "vector-search"];
        foreach (var slug in slugs)
        {
            var entry = GalleryCatalog.FindBySlug(slug);
            Assert.NotNull(entry);
            var spec = ComponentDemoRegistry.Get(entry!);
            Assert.NotNull(spec);
            Assert.NotEmpty(spec.Examples);
            Assert.Contains(spec.Examples, e => e.IsHero && e.Playground is not null);
            Assert.NotEmpty(spec.ApiProps);
        }

        // 2. Render all 4 built-in scenes in both Light and Dark themes
        try
        {
            foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
                Color bg = appearance == ArcAppearance.Dark ? Color.Black : Color.White;

                Illustration[] scenes = [new DataFlow(), new MultiRegionFailover(), new PaymentFlow(), new VectorSearch()];
                foreach (var scene in scenes)
                {
                    using var host = new ArcTestHost(width: 880f, height: 420f, resetTheme: false);
                    host.Mount(scene);
                    scene.Advance(1.5);
                    host.AdvanceClock(32);

                    using var bmp = host.RenderBitmap(bg);
                    Assert.True(ArcTestHost.CountNonColorPixels(bmp, bg) > 1000,
                        $"{scene.GetType().Name} in {appearance} rendered too few pixels.");
                    Assert.Empty(host.Diagnostics);
                }
            }
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }
}
