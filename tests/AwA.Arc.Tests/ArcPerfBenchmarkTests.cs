using System.Diagnostics;
using System.Globalization;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Shell;
using AwA.Arc.Motion;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.UI;
using Xunit.Abstractions;

namespace AwA.Arc.Tests;

/// <summary>
/// Reproducible performance benchmark covering hot paths across Core, Motion, Controls, Pro, AdvancedCharts, and Gallery.
/// Reports wall-clock ms and managed allocations per scenario via xUnit test output.
/// </summary>
[Collection("ArcTheme")]
public sealed class ArcPerfBenchmarkTests(ITestOutputHelper output)
{
    static ArcPerfBenchmarkTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private (double Ms, long Bytes) Measure(Action action)
    {
        // Warmup JIT once outside timed window where appropriate; caller controls warmup.
        long beforeBytes = GC.GetAllocatedBytesForCurrentThread();
        var sw = Stopwatch.StartNew();
        action();
        sw.Stop();
        long afterBytes = GC.GetAllocatedBytesForCurrentThread();
        return (sw.Elapsed.TotalMilliseconds, afterBytes - beforeBytes);
    }

    [Fact]
    public void Benchmark_HotPaths_BaselineAndVerification()
    {
        // 1. Theme Tokens repeated reads (10,000x, non-neutral accent)
        ArcThemeManager.Apply(ArcThemeState.Default with { AccentPreset = ArcAccentPreset.Blue });
        _ = ArcThemeManager.Tokens;
        var tokensMetric = Measure(() =>
        {
            for (int i = 0; i < 10_000; i++)
            {
                _ = ArcThemeManager.Tokens;
            }
        });

        // 2. 50 Buttons mount + 10 layout triggers (e.g. toggling one disclosure)
        (double Ms, long Bytes) buttonsMetric;
        using (var host = new ArcTestHost(width: 1024f, height: 768f))
        {
            var loading = new State<bool>(false);
            host.Mount(() =>
            {
                var btns = new NodeList(50);
                bool ld = loading.Value;
                for (int i = 0; i < 50; i++)
                {
                    btns.Add(new Button
                    {
                        Key = i,
                        Variant = i % 2 == 0 ? ButtonVariant.Primary : ButtonVariant.Secondary,
                        IsLoading = i == 0 && ld,
                        Children = [new Text("Action " + i.ToString(CultureInfo.InvariantCulture))],
                    });
                }
                return new Div { Class = "flex flex-wrap gap-2 p-4", Children = btns };
            });

            buttonsMetric = Measure(() =>
            {
                for (int i = 0; i < 10; i++)
                {
                    loading.Value = !loading.Peek();
                    host.Frame();
                    host.AdvanceClock(200);
                }
            });
            Assert.Empty(host.Diagnostics);
        }

        // 3. GalleryShell mount + 4 theme toggles + search typing + Pro filter
        (double Ms, long Bytes) galleryMountMetric;
        (double Ms, long Bytes) galleryThemeMetric;
        (double Ms, long Bytes) gallerySidebarMetric;
        using (var host = new ArcTestHost(width: 1280f, height: 820f))
        {
            galleryMountMetric = Measure(() =>
            {
                host.Mount(new GalleryShell { InitialPage = "split-button" });
            });

            galleryThemeMetric = Measure(() =>
            {
                ArcTheme.Apply(t => t.Dark(true));
                host.Frame();
                ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Blue));
                host.Frame();
                ArcTheme.Apply(t => t.Dark(false));
                host.Frame();
                ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Neutral));
                host.Frame();
            });

            var searchInput = host.FindAll(e => e is InputElement).First();
            var proBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Pro").First();
            var allBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "All").First();
            gallerySidebarMetric = Measure(() =>
            {
                host.Click(proBtn);
                host.AdvanceClock(50);
                host.Click(allBtn);
                host.AdvanceClock(50);
                host.Click(searchInput);
                host.TypeText("b");
                host.TypeText("u");
                host.TypeText("t");
                host.AdvanceClock(50);
            });
            Assert.Empty(host.Diagnostics);
        }

        // 4. EmojiPicker 20 cell hovers
        (double Ms, long Bytes) emojiHoverMetric;
        using (var host = new ArcTestHost(width: 480f, height: 520f))
        {
            host.Mount(new EmojiPicker());
            var cells = host.FindAllBySlot("arc-emoji-cell");
            emojiHoverMetric = Measure(() =>
            {
                for (int i = 0; i < 20; i++)
                {
                    host.MoveTo(cells[i % cells.Count]);
                }
            });
            Assert.Empty(host.Diagnostics);
        }

        // 5. DataGrid (200 rows): sort + 6 checkbox/page/density toggles
        (double Ms, long Bytes) dataGridMetric;
        using (var host = new ArcTestHost(width: 900f, height: 600f))
        {
            var rows = new List<DataGridRow>(200);
            for (int i = 0; i < 200; i++)
            {
                rows.Add(new DataGridRow(
                    "r" + i.ToString(CultureInfo.InvariantCulture),
                    new Dictionary<string, string>
                    {
                        ["service"] = "svc-" + ((i * 37) % 200).ToString(CultureInfo.InvariantCulture),
                        ["region"] = (i % 3) switch { 0 => "us-east-1", 1 => "eu-west-1", _ => "ap-northeast-1" },
                        ["status"] = (i % 4) switch { 0 => "Active", 1 => "Pending", 2 => "Paused", _ => "Error" },
                        ["cost"] = "$" + (100 + (i * 53) % 4000).ToString("N0", CultureInfo.InvariantCulture),
                    }));
            }
            host.Mount(new DataGrid
            {
                PageSize = 10,
                Columns =
                [
                    new("service", "Service"),
                    new("region", "Region"),
                    new("status", "Status", IsBadge: true),
                    new("cost", "Monthly", DataGridAlign.Right, Numeric: true),
                ],
                Rows = rows,
            });
            var costSort = host.FindAllBySlot("arc-datagrid-sort").Last();
            var checkboxes = host.FindAllBySlot("arc-checkbox");
            var densityBtn = host.FindAll(e => e.Tag == "button" && (e.TextContent.Contains("Standard", StringComparison.Ordinal) || e.TextContent.Contains("Comfortable", StringComparison.Ordinal) || e.TextContent.Contains("Compact", StringComparison.Ordinal))).First();

            dataGridMetric = Measure(() =>
            {
                host.Click(costSort);
                host.Click(costSort);
                for (int i = 1; i <= 5; i++)
                {
                    host.Click(checkboxes[i]);
                }
                host.Click(densityBtn);
            });
            Assert.Empty(host.Diagnostics);
        }

        // 6. AdvancedCharts (Sunburst + Radar + Sankey + RealtimeStream) animation + hover + paint
        (double Ms, long Bytes) chartsMetric;
        using (var host = new ArcTestHost(width: 900f, height: 1400f))
        {
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children =
                [
                    new SunburstChart
                    {
                        Items =
                        [
                            new("compute", "Compute", 540, Children: [new("gpu", "GPU Nodes", 310), new("api", "API Pods", 230)]),
                            new("storage", "Storage", 290, Children: [new("db", "Postgres", 180), new("blob", "Object Store", 110)]),
                            new("edge", "Edge & CDN", 170),
                        ],
                    },
                    new RadarChart
                    {
                        Axes = ["Speed", "Memory", "AOT", "Motion", "A11y", "DX"],
                        Series =
                        [
                            new("arc", "AwA.Arc", [95, 92, 98, 96, 94, 91]),
                            new("legacy", "Legacy", [68, 62, 54, 58, 72, 65]),
                        ],
                    },
                    new SankeyFlow
                    {
                        Nodes =
                        [
                            new("organic", "Organic", 0),
                            new("social", "Social", 0),
                            new("signup", "Signed up", 1),
                            new("pro", "Pro plan", 2),
                            new("free", "Free tier", 2),
                        ],
                        Links =
                        [
                            new("organic", "signup", 4200),
                            new("social", "signup", 2100),
                            new("signup", "pro", 2600),
                            new("signup", "free", 3700),
                        ],
                    },
                    new RealtimeStream { IntervalMs = 100, AutoStart = true },
                ],
            });

            var sankeyNodes = host.FindAllBySlot("arc-sankey-node");
            var radarLegend = host.FindAllBySlot("arc-radar-legend-item");
            chartsMetric = Measure(() =>
            {
                for (int i = 0; i < 15; i++)
                {
                    host.AdvanceClock(32);
                    using var bmp = host.RenderBitmap();
                }
                for (int i = 0; i < 6; i++)
                {
                    host.MoveTo(sankeyNodes[i % sankeyNodes.Count]);
                    host.MoveTo(radarLegend[i % radarLegend.Count]);
                    using var bmp = host.RenderBitmap();
                }
            });
            Assert.Empty(host.Diagnostics);
        }

        // 7. SignaturePad 40-point stroke drag + paint
        (double Ms, long Bytes) sigMetric;
        using (var host = new ArcTestHost(width: 500f, height: 300f))
        {
            host.Mount(new SignaturePad());
            var surface = host.FindBySlot("arc-signature-pad")!;
            var rect = surface.GetBoundingClientRect();
            sigMetric = Measure(() =>
            {
                host.PointerDown(new Point(rect.Left + 20f, rect.Top + 40f));
                for (int i = 1; i <= 40; i++)
                {
                    host.PointerMove(new Point(rect.Left + 20f + i * 5f, rect.Top + 40f + MathF.Sin(i * 0.3f) * 30f));
                }
                host.PointerUp(new Point(rect.Left + 220f, rect.Top + 40f));
                using var bmp = host.RenderBitmap();
            });
            Assert.Empty(host.Diagnostics);
        }

        output.WriteLine($"[PERF] Tokens(10k)     : {tokensMetric.Ms,7:F2} ms | {tokensMetric.Bytes / 1024.0,9:F1} KB");
        output.WriteLine($"[PERF] Buttons50+Load  : {buttonsMetric.Ms,7:F2} ms | {buttonsMetric.Bytes / 1024.0,9:F1} KB");
        output.WriteLine($"[PERF] GalleryMount    : {galleryMountMetric.Ms,7:F2} ms | {galleryMountMetric.Bytes / 1024.0,9:F1} KB");
        output.WriteLine($"[PERF] GalleryTheme4x  : {galleryThemeMetric.Ms,7:F2} ms | {galleryThemeMetric.Bytes / 1024.0,9:F1} KB");
        output.WriteLine($"[PERF] GallerySidebar  : {gallerySidebarMetric.Ms,7:F2} ms | {gallerySidebarMetric.Bytes / 1024.0,9:F1} KB");
        output.WriteLine($"[PERF] EmojiHover20x   : {emojiHoverMetric.Ms,7:F2} ms | {emojiHoverMetric.Bytes / 1024.0,9:F1} KB");
        output.WriteLine($"[PERF] DataGrid200     : {dataGridMetric.Ms,7:F2} ms | {dataGridMetric.Bytes / 1024.0,9:F1} KB");
        output.WriteLine($"[PERF] AdvChartsAnim   : {chartsMetric.Ms,7:F2} ms | {chartsMetric.Bytes / 1024.0,9:F1} KB");
        output.WriteLine($"[PERF] SignaturePad40  : {sigMetric.Ms,7:F2} ms | {sigMetric.Bytes / 1024.0,9:F1} KB");
    }

    private static long ForceGcAndGetHeap()
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        return GC.GetTotalMemory(forceFullCollection: false);
    }

    [Fact]
    public void Benchmark_MemoryFootprint_AndComponentRelease()
    {
        // Warmup runtime & stylesheets
        using (var warmup = new ArcTestHost(width: 800f, height: 600f))
        {
            warmup.Mount(new Button { Children = [new Text("Warmup")] });
        }

        // 1. Live retained heap of 100 checked Checkboxes (simulating Table/DataGrid selection)
        long beforeCheckboxes = ForceGcAndGetHeap();
        long mountedCheckboxesHeap = RunCheckboxScenario(beforeCheckboxes);
        long afterUnmountCheckboxesHeap = ForceGcAndGetHeap() - beforeCheckboxes;

        // 2. Mount & unmount heavy Pro + AdvancedCharts + Core components, verify WeakReference GC release
        var tracked = new List<(string Name, WeakReference Ref)>();
        long beforeHeavy = ForceGcAndGetHeap();
        long mountedHeavyHeap = RunHeavyUnmountScenario(beforeHeavy, tracked);
        long afterUnmountHeavyHeap = ForceGcAndGetHeap() - beforeHeavy;

        int leakedHeavy = 0;
        var leakedNames = new List<string>();
        foreach (var (name, wr) in tracked)
        {
            if (wr.IsAlive)
            {
                leakedHeavy++;
                leakedNames.Add(name);
            }
        }

        // 3. Gallery Table page navigation leak check (verifies BatchCTableDemo static Badge leak is gone!)
        long beforeGallery = ForceGcAndGetHeap();
        var (galleryHeap, tablePageRef) = RunGalleryNavigationScenario(beforeGallery);
        long afterGalleryUnmount = ForceGcAndGetHeap() - beforeGallery;
        bool tablePageStillPinned = tablePageRef.IsAlive;

        output.WriteLine($"[MEM] 100 Checked Checkboxes : mounted={mountedCheckboxesHeap / 1024.0,7:F1} KB | after-unmount={afterUnmountCheckboxesHeap / 1024.0,7:F1} KB");
        output.WriteLine($"[MEM] Heavy Pro+Charts+Core  : mounted={mountedHeavyHeap / 1024.0,7:F1} KB | after-unmount={afterUnmountHeavyHeap / 1024.0,7:F1} KB | leaked={leakedHeavy} ({string.Join(", ", leakedNames)})");
        output.WriteLine($"[MEM] Gallery Table->Button  : active ={galleryHeap / 1024.0,7:F1} KB | after-unmount={afterGalleryUnmount / 1024.0,7:F1} KB | tablePagePinned={tablePageStillPinned}");

        Assert.Equal(0, leakedHeavy);
        Assert.False(tablePageStillPinned, "Unmounted Table page must be GC-collectable after navigating away.");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static long RunCheckboxScenario(long baseline)
    {
        using var host = new ArcTestHost(width: 800f, height: 1200f);
        var boxes = new NodeList(100);
        for (int i = 0; i < 100; i++)
        {
            boxes.Add(new Checkbox { Key = i, Checked = true, Label = "Row " + i.ToString(CultureInfo.InvariantCulture) });
        }
        host.Mount(new Div { Class = "flex flex-col gap-1", Children = boxes });
        return ForceGcAndGetHeap() - baseline;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static long RunHeavyUnmountScenario(long baseline, List<(string Name, WeakReference Ref)> tracked)
    {
        using var host = new ArcTestHost(width: 900f, height: 1200f);
        var show = new State<bool>(true);
        MountHeavyIntoHost(host, show, tracked);
        host.AdvanceClock(700);
        using (var _ = host.RenderBitmap()) { }
        long mounted = ForceGcAndGetHeap() - baseline;
        show.Value = false;
        host.Frame();
        host.AdvanceClock(500);
        return mounted;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (long ActiveHeap, WeakReference TableRef) RunGalleryNavigationScenario(long baseline)
    {
        using var host = new ArcTestHost(width: 1280f, height: 820f);
        var wr = MountGalleryAndNavigateAway(host);
        long active = ForceGcAndGetHeap() - baseline;
        return (active, wr);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void MountHeavyIntoHost(ArcTestHost host, State<bool> show, List<(string Name, WeakReference Ref)> tracked)
    {
        var sunburst = new SunburstChart
        {
            Items =
            [
                new("compute", "Compute", 540, Children: [new("gpu", "GPU", 310), new("api", "API", 230)]),
                new("storage", "Storage", 290, Children: [new("db", "DB", 180), new("blob", "Blob", 110)]),
            ],
        };
        var radar = new RadarChart
        {
            Axes = ["Speed", "Memory", "AOT", "Motion", "A11y", "DX"],
            Series = [new("arc", "Arc", [95, 92, 98, 96, 94, 91])],
        };
        var sankey = new SankeyFlow
        {
            Nodes = [new("a", "Organic", 0), new("b", "Signup", 1), new("c", "Pro", 2)],
            Links = [new("a", "b", 4000), new("b", "c", 1800)],
        };
        var stream = new RealtimeStream { IntervalMs = 100, AutoStart = true };
        var grid = new DataGrid
        {
            Columns = [new("k", "Key"), new("v", "Value", Numeric: true)],
            Rows = Enumerable.Range(0, 80).Select(i => new DataGridRow("r" + i, new Dictionary<string, string> { ["k"] = "item-" + i, ["v"] = "$" + (i * 10) })).ToArray(),
        };
        var emoji = new EmojiPicker();
        var json = new JsonViewer { Json = "{\"a\":1,\"b\":[1,2,3],\"nested\":{\"ok\":true}}" };
        var sig = new SignaturePad();
        var reactions = new Reactions { Items = [new("r1", "🔥", "Fire", 3), new("r2", "🚀", "Rocket", 7), new("r3", "✨", "Sparkles", 2)] };
        var countdown = new Countdown { Duration = TimeSpan.FromSeconds(30), AutoStart = true };

        tracked.Add(("SunburstChart", new WeakReference(sunburst)));
        tracked.Add(("RadarChart", new WeakReference(radar)));
        tracked.Add(("SankeyFlow", new WeakReference(sankey)));
        tracked.Add(("RealtimeStream", new WeakReference(stream)));
        tracked.Add(("DataGrid", new WeakReference(grid)));
        tracked.Add(("EmojiPicker", new WeakReference(emoji)));
        tracked.Add(("JsonViewer", new WeakReference(json)));
        tracked.Add(("SignaturePad", new WeakReference(sig)));
        tracked.Add(("Reactions", new WeakReference(reactions)));
        tracked.Add(("Countdown", new WeakReference(countdown)));

        host.Mount(() => show.Value
            ? new Div { Class = "flex flex-col gap-3", Children = [sunburst, radar, sankey, stream, grid, emoji, json, sig, reactions, countdown] }
            : new Div());
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference MountGalleryAndNavigateAway(ArcTestHost host)
    {
        var shell = new GalleryShell { InitialPage = "table" };
        host.Mount(shell);
        // Track a live Table element from the Table page before navigating away
        var tableEl = host.FindAllBySlot("arc-table").First();
        var wr = new WeakReference(tableEl);
        // Navigate away to Button page via sidebar click
        var btnLink = host.FindAll(e => e.Tag == "button" && e.TextContent == "Button").First();
        host.Click(btnLink);
        host.AdvanceClock(400);
        return wr;
    }
}
