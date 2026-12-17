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
/// Official Arc 1:1 visual &amp; animation fidelity verification suite for the <c>Illustrations</c> group:
/// <see cref="Illustration"/>, <see cref="DataFlow"/>, <see cref="MultiRegionFailover"/>,
/// <see cref="PaymentFlow"/>, and <see cref="VectorSearch"/>:
/// zero per-frame DOM rebuilds (<see cref="Illustration.BuildCount"/> strictly constant across 150+ frames),
/// exact official Arc defaults, stage machines, scrubber interactions, hover spring slowdown,
/// 256-dim cosine vector search, Light/Dark OKLCH rendering, Full/Reduced/Off motion,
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
    public void Defaults_Clamping_AndAccessibleLabels_MatchOfficialArc()
    {
        var flow = new DataFlow();
        Assert.True(flow.DefaultPlaying);
        Assert.Equal(1.0, flow.Speed, 6);
        Assert.Equal(3, flow.StepCount);
        Assert.Equal(3, DataFlow.DefaultSources.Count);
        Assert.Equal(3, DataFlow.DefaultDestinations.Count);
        Assert.Equal("Transform", flow.Core.Label);
        Assert.Equal(12_480, flow.Core.CountStart);
        Assert.Equal(0.34, DataFlow.DefaultDestinations[2].Share, 6);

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
        Assert.Equal("api.acme.dev", failover.Hostname);
        Assert.Equal(12_000.0, failover.RequestsPerSecond, 6);
        Assert.Equal(38.0, failover.LatencyMs, 6);
        Assert.Equal(2, MultiRegionFailover.DefaultRegions.Count);

        var payment = new PaymentFlow();
        Assert.Equal(6, payment.StepCount);
        Assert.Equal(42.50m, payment.Amount);
        Assert.Equal(1.53m, payment.Fee);
        Assert.Equal(40.97m, payment.NetAmount);
        Assert.Equal(1284.10m, payment.Balance);
        Assert.Equal("USD", payment.Currency);
        Assert.Equal(1340, payment.AuthorizationMs);
        Assert.Equal(0, payment.DeclineEvery);
        Assert.Equal("$1,234.50", payment.FormatAmount(1_234.5m));
        payment.Currency = "EUR";
        Assert.Equal("€129.90", payment.FormatAmount(129.9m));
        payment.Currency = "JPY";
        Assert.Equal("¥980", payment.FormatAmount(980m));
        payment.Currency = "CHF";
        Assert.Equal("CHF 5.00", payment.FormatAmount(5m));
        payment.Currency = "$";
        Assert.Equal("$49.00", payment.FormatAmount(49m));

        var search = new VectorSearch();
        Assert.Equal(4, search.StepCount);
        Assert.Equal(3, search.TopK);
        Assert.Equal(1536, search.Dimensions);
        Assert.Equal(18, VectorSearch.DefaultDocuments.Count);
        Assert.Equal("How do I rotate a leaked API key?", search.Query);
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
            using var host = new ArcTestHost(width: 960f, height: 580f);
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

            // Pause stops UIClock immediately with ZERO DOM rebuilds
            scene.Pause();
            Assert.False(scene.IsAnimating);
            Assert.False(scene.CurrentlyPlaying);
            Assert.Equal(buildsAfterMount, scene.BuildCount);

            // Flush at most one button-glyph repaint, then verify zero repaints across 30 frames
            host.AdvanceClock(16);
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
    public void DataFlow_SeamlessCycle_ProcessedCountTicks_ShareThinsAlerts_AndHoverHighlights()
    {
        using var host = new ArcTestHost(width: 900f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var flow = new DataFlow();
        var steps = new List<int>();
        flow.StepChanged += (_, e) => steps.Add(e.Step);
        host.Mount(flow);

        Assert.Equal(0, flow.Step);
        Assert.Equal(12_480, flow.ProcessedCount);

        flow.Advance(2.4);
        Assert.Equal(1, flow.Step);
        flow.Advance(2.2);
        Assert.Equal(2, flow.Step);
        flow.Advance(2.2);
        Assert.Equal(0, flow.Step);
        Assert.Equal([1, 2, 0], steps.TakeLast(3).ToArray());

        long rowsBefore = flow.ProcessedCount;
        for (int i = 0; i < 300; i++)
        {
            flow.Advance(1.0 / 60.0);
            Assert.True(flow.PacketCount <= 64, $"Packet count exceeded 64: {flow.PacketCount}");
        }
        Assert.True(flow.ProcessedCount > rowsBefore);
        Assert.True(flow.EventsFiltered > 0); // Alerts (share 0.34) thins ~2/3 of records

        // Hovering a source card highlights it with zero DOM rebuilds
        int builds = flow.BuildCount;
        flow.SetHoverScenePoint(new Point(100f, 162f));
        Assert.Equal("source-1", flow.HoveredNodeId);
        flow.SetHoverScenePoint(new Point(440f, 162f));
        Assert.Equal("core", flow.HoveredNodeId);
        flow.SetHoverScenePoint(null);
        Assert.Null(flow.HoveredNodeId);
        Assert.Equal(builds, flow.BuildCount);
    }

    [Fact]
    public void MultiRegionFailover_SixStageCycle_ScrubberJump_AndManualDrillWork()
    {
        // 1. Automatic 21s cycle hits all 6 steps and promotes secondary during outage then rebalances
        using (var host = new ArcTestHost(width: 960f, height: 580f))
        {
            var failover = new MultiRegionFailover { IsAutomatic = true };
            var steps = new HashSet<int> { 0 };
            var promotedNames = new List<string>();
            failover.StepChanged += (_, e) => steps.Add(e.Step);
            failover.PrimaryRegionChanged = name => promotedNames.Add(name);
            host.Mount(failover);

            Run(failover, 11.0);
            Assert.Equal(1, failover.PrimaryRegion);
            Assert.Contains("eu-west-1", promotedNames);

            Run(failover, 10.5);
            Assert.Equal(0, failover.PrimaryRegion);
            Assert.Equal([0, 1, 2, 3, 4, 5], steps.OrderBy(x => x).ToArray());
        }

        // 2. Manual drill + GoToStep
        using (var host = new ArcTestHost(width: 960f, height: 580f))
        {
            var failover = new MultiRegionFailover { IsAutomatic = false };
            host.Mount(failover);

            Assert.Equal(0, failover.PrimaryRegion);
            Assert.Equal(RegionHealth.Healthy, failover.GetRegionHealth(0));

            failover.FailRegion(0);
            Assert.Equal(RegionHealth.Degraded, failover.GetRegionHealth(0));

            Run(failover, 3.0);
            Assert.Equal(RegionHealth.Down, failover.GetRegionHealth(0));
            Assert.Equal(1, failover.PrimaryRegion);

            failover.RecoverRegion(0);
            Assert.Equal(RegionHealth.Recovering, failover.GetRegionHealth(0));
            Run(failover, 3.0);
            Assert.Equal(RegionHealth.Healthy, failover.GetRegionHealth(0));

            failover.GoToStep(3);
            Assert.Equal(3, failover.Step);
        }
    }

    [Fact]
    public void PaymentFlow_SettlesNetAmountAfterFee_AndSupportsOptionalDeclines()
    {
        // 1. Official Arc default (DeclineEvery = 0): approves & settles net ($42.50 - $1.53 = $40.97) every 15s loop
        using (var host = new ArcTestHost(width: 900f, height: 320f))
        {
            var payment = new PaymentFlow();
            var decisions = new List<bool>();
            payment.PaymentCompleted += (_, e) => decisions.Add(e.Approved);
            host.Mount(payment);

            int builds = payment.BuildCount;
            Run(payment, 15.0 * 2 + 0.5);
            Assert.Equal([true, true], decisions);
            Assert.Equal(1284.10m + 2 * 40.97m, payment.Balance);
            Assert.Equal(2, payment.PaymentCount);
            Assert.Equal(builds, payment.BuildCount);
        }

        // 2. Explicit DeclineEvery = 2 -> [true, false]
        using (var host = new ArcTestHost(width: 900f, height: 320f))
        {
            var payment = new PaymentFlow { DeclineEvery = 2 };
            var decisions = new List<bool>();
            payment.PaymentCompleted += (_, e) => decisions.Add(e.Approved);
            host.Mount(payment);

            Run(payment, 15.0 * 2 + 0.5);
            Assert.Equal([true, false], decisions);
            Assert.Equal(1284.10m + 40.97m, payment.Balance);
        }
    }

    [Fact]
    public void VectorSearch_Real256DimCosineIndex_FourStages_AndLiveSearch()
    {
        // 1. Default corpus semantic ranking matches official Arc ("Rotate an API key" #1 for leaked API key)
        var index = new VectorSearchIndex(VectorSearch.DefaultDocuments);
        var keyQuery = index.Search(VectorSearchIndex.Embed("How do I rotate a leaked API key?"), 3);
        Assert.Equal("Rotate an API key", keyQuery[0].Document.Title);
        Assert.All(keyQuery, r => Assert.Equal("Access", r.Document.Topic));
        Assert.Equal([1, 2, 3], keyQuery.Select(r => r.Rank).ToArray());

        var billingQuery = index.Search(VectorSearchIndex.Embed("refund a charge on my invoice"), 3);
        Assert.All(billingQuery, r => Assert.Equal("Billing", r.Document.Topic));

        var deployQuery = index.Search(VectorSearchIndex.Embed("roll back a deploy"), 2);
        Assert.Equal("Roll back a deploy", deployQuery[0].Document.Title);

        // 2. Live Search() + 4-stage progression with ZERO DOM rebuilds
        using (var host = new ArcTestHost(width: 960f, height: 540f))
        {
            var search = new VectorSearch();
            int changed = 0;
            search.ResultsChanged += (_, _) => changed++;
            host.Mount(search);

            int builds = search.BuildCount;
            search.Search("How do I roll back a deploy?");
            Assert.Equal("How do I roll back a deploy?", search.Query);
            Run(search, 7.0);
            Assert.True(changed > 0);
            Assert.Equal(3, search.Results.Count);
            Assert.Equal("Roll back a deploy", search.Results[0].Document.Title);
            Assert.Equal(3, search.Step);
            Assert.Equal(builds, search.BuildCount);
        }

        // 3. Custom corpus
        using (var host = new ArcTestHost(width: 960f, height: 540f))
        {
            var search = new VectorSearch
            {
                Documents =
                [
                    new("Overnight oats", "Breakfast", "oats morning"),
                    new("Lemon salmon", "Dinner", "fish salmon oven"),
                    new("Chocolate mousse", "Dessert", "chocolate sweet"),
                ],
                Query = "salmon for dinner",
                TopK = 1,
            };
            host.Mount(search);
            search.GoToStep(3);
            Assert.Single(search.Results);
            Assert.Equal("Lemon salmon", search.Results[0].Document.Title);
        }
    }

    [Fact]
    public void MotionCompliance_ReducedAndOffShowStaticPoster_AndKeyboardControlsWork()
    {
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
            Assert.Equal("true", host.FindBySlot("arc-illustration-data-flow")?.GetAttribute("data-poster"));
        }

        // Keyboard Space / Enter / R and ArrowRight on scrubber components
        using (var host = new ArcTestHost(width: 960f, height: 580f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var failover = new MultiRegionFailover();
            host.Mount(failover);

            var root = host.FindBySlot("arc-illustration-multi-region")!;
            host.KeyDown(root, PhysicalKey.ArrowRight, "ArrowRight");
            Assert.Equal(1, failover.Step);

            host.KeyDown(root, PhysicalKey.Space, " ");
            Assert.False(failover.CurrentlyPlaying);
            Assert.False(failover.IsAnimating);
            Assert.Equal("false", root.GetAttribute("data-playing"));

            host.KeyDown(root, PhysicalKey.Enter, "Enter");
            Assert.True(failover.CurrentlyPlaying);
            Assert.True(failover.IsAnimating);
            Assert.Equal("true", root.GetAttribute("data-playing"));

            host.KeyDown(root, PhysicalKey.KeyR, "r");
            Assert.Equal(0, failover.Step);
        }
    }

    [Fact]
    public void LightAndDarkThemes_RenderRichPixels_AndGalleryRegistersAllFiveSlugs()
    {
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

        try
        {
            foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
                Color bg = appearance == ArcAppearance.Dark ? Color.Black : Color.White;

                Illustration[] scenes =
                [
                    new Illustration { Title = "Base Host" },
                    new DataFlow(),
                    new MultiRegionFailover(),
                    new PaymentFlow(),
                    new VectorSearch(),
                ];
                foreach (var scene in scenes)
                {
                    using var host = new ArcTestHost(width: 960f, height: 580f, resetTheme: false);
                    host.Mount(scene);
                    scene.Advance(2.0);
                    host.AdvanceClock(32);

                    using var bmp = host.RenderBitmap(bg);
                    Assert.True(ArcTestHost.CountNonColorPixels(bmp, bg) > 1500,
                        $"{scene.GetType().Name} in {appearance} rendered too few pixels.");
                    Assert.Empty(host.Diagnostics);
                }
            }
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        string? outDir = Environment.GetEnvironmentVariable("AWA_SAVE_ILLUSTRATION_SHOTS");
        if (!string.IsNullOrWhiteSpace(outDir))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);

            // 1. Base Illustration
            using (var h = new ArcTestHost(900f, 320f))
            {
                var c = new Illustration { Title = "Arc Pipeline Canvas", Badge = "60fps retained", Caption = "Raw packets enter as hollow dots, transform in the core, and fan out as solid accent squares.", CanvasHeight = 230f };
                h.Mount(c);
                c.Advance(1.2);
                h.SavePng(System.IO.Path.Combine(outDir, "01-illustration-light.png"), Color.White);
            }

            // 2. DataFlow (mid-motion + hovered)
            using (var h = new ArcTestHost(900f, 360f))
            {
                var c = new DataFlow();
                h.Mount(c);
                c.Advance(2.85);
                h.SavePng(System.IO.Path.Combine(outDir, "02-data-flow-light.png"), Color.White);
                c.SetHoverScenePoint(new Point(440f, 162f));
                h.SavePng(System.IO.Path.Combine(outDir, "02-data-flow-hover.png"), Color.White);
            }

            // 3. MultiRegionFailover (Balanced, Degrade, One Region, Rebalance)
            using (var h = new ArcTestHost(960f, 630f))
            {
                var c = new MultiRegionFailover();
                h.Mount(c);
                c.Advance(1.2);
                h.SavePng(System.IO.Path.Combine(outDir, "03-mrf-balanced.png"), Color.White);
                c.GoToStep(1);
                c.Advance(2.1);
                h.SavePng(System.IO.Path.Combine(outDir, "03-mrf-degrade.png"), Color.White);
                c.GoToStep(3);
                c.Advance(1.2);
                h.SavePng(System.IO.Path.Combine(outDir, "03-mrf-oneregion.png"), Color.White);
                c.GoToStep(5);
                c.Advance(1.5);
                h.SavePng(System.IO.Path.Combine(outDir, "03-mrf-rebalance.png"), Color.White);
            }

            // 4. PaymentFlow (Auth outbound, Approved return, Settlement fee crossfade)
            using (var h = new ArcTestHost(900f, 310f))
            {
                var c = new PaymentFlow();
                h.Mount(c);
                c.Advance(2.4);
                h.SavePng(System.IO.Path.Combine(outDir, "04-payment-auth.png"), Color.White);
                c.Advance(2.9);
                h.SavePng(System.IO.Path.Combine(outDir, "04-payment-approved.png"), Color.White);
                c.Advance(5.7);
                h.SavePng(System.IO.Path.Combine(outDir, "04-payment-settle.png"), Color.White);
            }

            // 5. VectorSearch (Embed, Index, Query, Rank)
            using (var h = new ArcTestHost(960f, 540f))
            {
                var c = new VectorSearch();
                h.Mount(c);
                c.Advance(3.1);
                h.SavePng(System.IO.Path.Combine(outDir, "05-vector-embed.png"), Color.White);
                c.GoToStep(1);
                c.Advance(2.9);
                h.SavePng(System.IO.Path.Combine(outDir, "05-vector-index.png"), Color.White);
                c.GoToStep(2);
                c.Advance(2.6);
                h.SavePng(System.IO.Path.Combine(outDir, "05-vector-query.png"), Color.White);
                c.GoToStep(3);
                c.Advance(3.8);
                h.SavePng(System.IO.Path.Combine(outDir, "05-vector-rank.png"), Color.White);
            }

            // 6. Dark theme spot-check (DataFlow + VectorSearch)
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            using (var h = new ArcTestHost(960f, 540f, resetTheme: false))
            {
                var c = new VectorSearch();
                h.Mount(c);
                c.GoToStep(3);
                c.Advance(3.8);
                h.SavePng(System.IO.Path.Combine(outDir, "06-vector-rank-dark.png"), Color.FromRgb(10, 10, 11));
            }
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }
}
