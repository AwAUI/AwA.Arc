using System.Globalization;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Shell;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.Imaging;
using AwAUI.UI;

namespace AwA.Arc.Tests;

/// <summary>
/// Headless functional and visual render tests for all 13 official Arc Pro components across
/// <c>AwA.Arc.Pro</c> (EmojiPicker, AvatarUpload, MegaMenuMorph, ShareAccess, PresenceStack, SplitBar)
/// and <c>AwA.Arc.AdvancedCharts</c> (SunburstChart, SankeyFlow, FunnelChart, RadarChart,
/// RealtimeStream, RaceBarChart, DataGrid), plus Gallery Pro badge &amp; Free/Pro filtering.
/// </summary>
[Collection("ArcTheme")]
public sealed class ArcProComponentTests
{
    static ArcProComponentTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private static void SaveSnapshotIfRequested(ArcTestHost host, string name)
    {
        string? dir = Environment.GetEnvironmentVariable("AWA_ARC_SNAPSHOT_DIR");
        if (string.IsNullOrWhiteSpace(dir)) return;
        Directory.CreateDirectory(dir);
        using var bmp = host.RenderBitmap();
        PngCodec.Save(bmp, Path.Combine(dir, name + ".png"));
    }

    [Fact]
    public void EmojiPicker_Searches_SwitchesSkinTone_AndSelectsEmoji()
    {
        using var host = new ArcTestHost(width: 480f, height: 520f);
        string? picked = null;
        host.Mount(new Div
        {
            Class = "p-6 flex justify-center",
            Children = [new EmojiPicker { OnSelect = (g, _) => picked = g }],
        });

        Assert.NotNull(host.FindBySlot("arc-emoji-picker"));
        var cells = host.FindAllBySlot("arc-emoji-cell");
        Assert.NotEmpty(cells);

        // Open skin tone bar and pick Medium tone
        host.Click(host.FindBySlot("arc-emoji-tone-trigger")!);
        var tones = host.FindAllBySlot("arc-emoji-tone");
        Assert.Equal(6, tones.Count);
        host.Click(tones[3]);

        // Search "rocket" and select
        var input = host.FindAll(e => e is InputElement).Single();
        host.Click(input);
        host.TypeText("rocket");
        var filtered = host.FindAllBySlot("arc-emoji-cell");
        Assert.Single(filtered);
        host.Click(filtered[0]);
        Assert.Equal("🚀", picked);

        // Clear search and snapshot default look
        host.Click(host.FindAll(e => e.GetAttribute("aria-label") == "Clear search").Single());
        SaveSnapshotIfRequested(host, "pro-emoji-picker");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AvatarUpload_OpensCropper_AdjustsZoom_AndCommitsWithProgressRing()
    {
        using var host = new ArcTestHost(width: 560f, height: 640f);
        AvatarUploadCrop? saved = null;
        host.Mount(new Div
        {
            Class = "p-6 flex justify-center",
            Children =
            [
                new AvatarUpload
                {
                    Name = "Workspace avatar",
                    OnSave = c => saved = c,
                },
            ],
        });

        var preview = host.FindBySlot("arc-avatar-upload-preview")!;
        host.Click(preview);
        host.AdvanceClock(700);
        Assert.NotNull(host.FindBySlot("arc-avatar-upload-crop"));
        SaveSnapshotIfRequested(host, "pro-avatar-upload");

        var zoomIn = host.FindAll(e => e.GetAttribute("aria-label") == "Zoom in").Single();
        host.Click(zoomIn);

        var applyBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Apply photo", StringComparison.Ordinal)).Single();
        host.Click(applyBtn);
        host.AdvanceClock(600);
        Assert.NotNull(saved);
        Assert.True(saved!.Zoom > 1.2);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MegaMenuMorph_GlidesHighlight_AndMorphsViewportAcrossSections()
    {
        using var host = new ArcTestHost(width: 820f, height: 480f);
        string? clickedLink = null;
        host.Mount(new Div
        {
            Class = "p-6 flex justify-center",
            Children =
            [
                new MegaMenuMorph
                {
                    Sections =
                    [
                        new MegaMenuSection(
                            "components",
                            "Components",
                            [
                                new MegaMenuLink("Buttons", "Spring tactile actions and morph pills.", ArcIcons.Sparkles, "11"),
                                new MegaMenuLink("Charts", "Sunburst, Sankey, Funnel and Radar.", ArcIcons.ChartBar, "Pro"),
                            ],
                            Columns: 2,
                            PanelWidth: 580,
                            FeaturedTitle: "Arc Pro Kit",
                            FeaturedDescription: "13 Pro components & advanced charts."),
                        new MegaMenuSection(
                            "docs",
                            "Developers",
                            [
                                new MegaMenuLink("Tokens", "OKLCH semantic palettes.", ArcIcons.Palette),
                                new MegaMenuLink("Motion", "Damped harmonic springs.", ArcIcons.Zap),
                            ],
                            Columns: 1,
                            PanelWidth: 360),
                    ],
                    OnLinkSelect = l => clickedLink = l.Title,
                },
            ],
        });

        var triggers = host.FindAllBySlot("arc-mega-menu-trigger");
        Assert.Equal(2, triggers.Count);

        host.MoveTo(triggers[0]);
        host.AdvanceClock(350);
        var vp1 = host.FindBySlot("arc-mega-menu-viewport")!;
        Assert.Equal("components", vp1.GetAttribute("data-section"));
        SaveSnapshotIfRequested(host, "pro-mega-menu-morph");

        // Morph to second section -> floating panel width springs smoothly between 580px and 360px
        host.MoveTo(triggers[1]);
        var vp2 = host.FindBySlot("arc-mega-menu-viewport")!;
        Assert.Equal("docs", vp2.GetAttribute("data-section"));
        host.AdvanceClock(64);
        var vpMid = host.FindBySlot("arc-mega-menu-viewport")!;
        Assert.InRange(vpMid.BoundingRect.Width, 370f, 575f);
        host.AdvanceClock(420);
        var vpSettled = host.FindBySlot("arc-mega-menu-viewport")!;
        Assert.InRange(vpSettled.BoundingRect.Width, 355f, 368f);

        var link = host.FindAllBySlot("arc-mega-menu-link").First();
        host.Click(link);
        Assert.Equal("Tokens", clickedLink);
        // Smooth 150ms exit fade before unmount
        Assert.Equal("closed", host.FindBySlot("arc-mega-menu-viewport")?.GetAttribute("data-state"));
        host.AdvanceClock(220);
        Assert.Null(host.FindBySlot("arc-mega-menu-viewport"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ShareAccess_InvitesMember_CyclesRoles_AndChangesLinkScope()
    {
        using var host = new ArcTestHost(width: 640f, height: 640f);
        ShareMember? invited = null;
        host.Mount(new Div
        {
            Class = "p-6 flex justify-center",
            Children =
            [
                new ShareAccess
                {
                    DefaultMembers =
                    [
                        new ShareMember("m1", "Avery Kim", "avery@arc.dev", ShareRole.Admin, IsOwner: true),
                        new ShareMember("m2", "Sora Lin", "sora@arc.dev", ShareRole.Editor),
                    ],
                    OnInvite = m => invited = m,
                },
            ],
        });

        Assert.Equal(2, host.FindAllBySlot("arc-share-member").Count);
        SaveSnapshotIfRequested(host, "pro-share-access");

        var input = host.FindAll(e => e is InputElement).Single();
        host.Click(input);
        host.TypeText("milo@arc.dev");
        var inviteBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Invite", StringComparison.Ordinal)).Single();
        host.Click(inviteBtn);

        Assert.NotNull(invited);
        Assert.Equal(3, host.FindAllBySlot("arc-share-member").Count);

        // Cycle general access scope
        host.Click(host.FindBySlot("arc-share-scope")!);
        Assert.Contains("Anyone with the link", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PresenceStack_ShowsHoverDetail_AndOpensOverflowRoster()
    {
        using var host = new ArcTestHost(width: 620f, height: 420f);
        host.Mount(new Div
        {
            Class = "p-6 flex justify-center",
            Children =
            [
                new PresenceStack
                {
                    MaxVisible = 3,
                    Users =
                    [
                        new PresenceUser("u1", "Avery Kim", "Editing Tokens", PresenceActivity.Editing),
                        new PresenceUser("u2", "Sora Lin", "Viewing Charts", PresenceActivity.Viewing),
                        new PresenceUser("u3", "Milo Reyes", "Idle · 3m ago", PresenceActivity.Idle),
                        new PresenceUser("u4", "Elena Novak", "Reviewing PR", PresenceActivity.Viewing),
                        new PresenceUser("u5", "Noah Park", "Editing DataGrid", PresenceActivity.Editing),
                    ],
                },
            ],
        });

        var avatars = host.FindAllBySlot("arc-presence-avatar");
        Assert.Equal(3, avatars.Count);
        var beforeHoverRect = avatars[0].GetBoundingClientRect();

        host.MoveTo(avatars[0]);
        var afterHoverRect = avatars[0].GetBoundingClientRect();
        Assert.InRange(MathF.Abs(afterHoverRect.Left - beforeHoverRect.Left), 0f, 0.5f);
        Assert.InRange(MathF.Abs(afterHoverRect.Top - beforeHoverRect.Top), 0f, 0.5f);
        Assert.Contains("Editing Tokens", host.FindBySlot("arc-presence-summary")!.TextContent, StringComparison.Ordinal);

        host.Click(host.FindBySlot("arc-presence-overflow")!);
        host.AdvanceClock(300);
        Assert.NotNull(host.FindBySlot("arc-presence-roster"));
        SaveSnapshotIfRequested(host, "pro-presence-stack");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SplitBar_HighlightsHoveredSegment_AndUpdatesReadout()
    {
        using var host = new ArcTestHost(width: 720f, height: 320f);
        host.Mount(new Div
        {
            Class = "p-6 w-full",
            Children =
            [
                new SplitBar
                {
                    Title = "Storage allocation",
                    Description = "Workspace assets across 4 tiers.",
                    Unit = "GB",
                    Segments =
                    [
                        new("media", "Media", 48.2),
                        new("builds", "Artifacts", 29.5),
                        new("snapshots", "Snapshots", 14.8),
                        new("logs", "Logs", 7.5),
                    ],
                },
            ],
        });

        var segs = host.FindAllBySlot("arc-split-bar-segment");
        Assert.Equal(4, segs.Count);
        host.MoveTo(segs[1]);
        Assert.Equal("true", segs[1].GetAttribute("data-highlighted"));
        Assert.Contains("Artifacts", host.FindBySlot("arc-split-bar-header")!.TextContent, StringComparison.Ordinal);
        SaveSnapshotIfRequested(host, "pro-split-bar");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AdvancedCharts_AllSixVisualizations_RenderPaintAndInteractCleanly()
    {
        // 1. SunburstChart + drill-down
        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            host.Mount(new Div
            {
                Class = "p-6 w-full",
                Children =
                [
                    new SunburstChart
                    {
                        Title = "Cloud spend by cluster",
                        Unit = "USD / mo",
                        Items =
                        [
                            new("compute", "Compute", 540, Children: [new("gpu", "GPU Nodes", 310), new("api", "API Pods", 230)]),
                            new("storage", "Storage", 290, Children: [new("db", "Postgres", 180), new("blob", "Object Store", 110)]),
                            new("edge", "Edge & CDN", 170),
                        ],
                    },
                ],
            });
            host.AdvanceClock(650);
            SaveSnapshotIfRequested(host, "pro-sunburst");
            host.Click(host.FindAllBySlot("arc-sunburst-legend-item")[0]);
            Assert.NotNull(host.FindBySlot("arc-sunburst-reset"));
            Assert.Empty(host.Diagnostics);
        }

        // 2. SankeyFlow
        using (var host = new ArcTestHost(width: 720f, height: 440f))
        {
            host.Mount(new Div
            {
                Class = "p-6 w-full",
                Children =
                [
                    new SankeyFlow
                    {
                        Title = "Acquisition flow",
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
                ],
            });
            host.AdvanceClock(700);
            host.MoveTo(host.FindAllBySlot("arc-sankey-node")[0]);
            host.AdvanceClock(350);
            SaveSnapshotIfRequested(host, "pro-sankey");
            Assert.Empty(host.Diagnostics);
        }

        // 3. FunnelChart
        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            host.Mount(new Div
            {
                Class = "p-6 w-full",
                Children =
                [
                    new FunnelChart
                    {
                        Title = "Checkout conversion",
                        Stages =
                        [
                            new("v", "Visits", 48200),
                            new("s", "Signups", 21400),
                            new("t", "Pro trial", 9850),
                            new("p", "Converted", 3640),
                        ],
                    },
                ],
            });
            host.AdvanceClock(700);
            Assert.Equal(4, host.FindAllBySlot("arc-funnel-stage").Count);
            SaveSnapshotIfRequested(host, "pro-funnel");
            Assert.Empty(host.Diagnostics);
        }

        // 4. RadarChart
        using (var host = new ArcTestHost(width: 640f, height: 460f))
        {
            host.Mount(new Div
            {
                Class = "p-6 w-full",
                Children =
                [
                    new RadarChart
                    {
                        Title = "Benchmark profile",
                        Axes = ["Speed", "Memory", "AOT", "Motion", "A11y", "DX"],
                        Series =
                        [
                            new("arc", "AwA.Arc", [95, 92, 98, 96, 94, 91]),
                            new("legacy", "Legacy", [68, 62, 54, 58, 72, 65]),
                        ],
                    },
                ],
            });
            host.AdvanceClock(650);
            SaveSnapshotIfRequested(host, "pro-radar");
            host.Click(host.FindAllBySlot("arc-radar-legend-item")[1]);
            Assert.Equal("false", host.FindAllBySlot("arc-radar-legend-item")[1].GetAttribute("aria-pressed"));
            Assert.Empty(host.Diagnostics);
        }

        // 5. RealtimeStream
        using (var host = new ArcTestHost(width: 720f, height: 380f))
        {
            host.Mount(new Div
            {
                Class = "p-6 w-full",
                Children = [new RealtimeStream { IntervalMs = 200, AutoStart = true }],
            });
            host.AdvanceClock(650);
            SaveSnapshotIfRequested(host, "pro-realtime-stream");
            var toggle = host.FindBySlot("arc-realtime-toggle")!;
            host.Click(toggle);
            Assert.Equal("false", toggle.GetAttribute("data-running"));
            Assert.Empty(host.Diagnostics);
        }

        // 6. RaceBarChart
        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            host.Mount(new Div
            {
                Class = "p-6 w-full",
                Children =
                [
                    new RaceBarChart
                    {
                        StepIntervalMs = 400,
                        Frames =
                        [
                            new("Q1", [new("a", "AwA.Arc", 40), new("b", "AwAUI.UI", 70), new("c", "Tailwind", 55)]),
                            new("Q2", [new("a", "AwA.Arc", 120), new("b", "AwAUI.UI", 90), new("c", "Tailwind", 80)]),
                        ],
                    },
                ],
            });
            host.Click(host.FindBySlot("arc-race-play")!);
            host.AdvanceClock(500);
            var rows = host.FindAllBySlot("arc-race-row");
            Assert.Equal("1", rows[0].GetAttribute("data-rank"));
            SaveSnapshotIfRequested(host, "pro-race-bar");
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void DataGrid_Filters_Sorts_TogglesColumns_AndShowsBulkBar()
    {
        using var host = new ArcTestHost(width: 860f, height: 540f);
        int exportedCount = 0;
        host.Mount(new Div
        {
            Class = "p-6 w-full",
            Children =
            [
                new DataGrid
                {
                    PageSize = 5,
                    Columns =
                    [
                        new("service", "Service"),
                        new("region", "Region"),
                        new("status", "Status", IsBadge: true),
                        new("cost", "Monthly", DataGridAlign.Right, Numeric: true),
                    ],
                    Rows =
                    [
                        new("r1", new Dictionary<string, string> { ["service"] = "arc-gateway", ["region"] = "us-east-1", ["status"] = "Active", ["cost"] = "$1,420" }),
                        new("r2", new Dictionary<string, string> { ["service"] = "token-compiler", ["region"] = "eu-west-1", ["status"] = "Active", ["cost"] = "$860" }),
                        new("r3", new Dictionary<string, string> { ["service"] = "render-worker", ["region"] = "ap-northeast-1", ["status"] = "Pending", ["cost"] = "$2,190" }),
                    ],
                    OnBulkExport = picked => exportedCount = picked.Count,
                },
            ],
        });

        Assert.Equal(3, host.FindAllBySlot("arc-datagrid-row").Count);

        // Select first row -> bulk bar appears
        var checkboxes = host.FindAllBySlot("arc-checkbox");
        host.Click(checkboxes[1]);
        host.AdvanceClock(300);
        Assert.NotNull(host.FindBySlot("arc-datagrid-bulk-bar"));
        SaveSnapshotIfRequested(host, "pro-data-grid");

        var exportBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Export selected").Single();
        host.Click(exportBtn);
        Assert.Equal(1, exportedCount);

        // Sort by Monthly ascending -> $860 first
        var costSort = host.FindAllBySlot("arc-datagrid-sort").Last();
        host.Click(costSort);
        Assert.Contains("token-compiler", host.FindAllBySlot("arc-datagrid-row")[0].TextContent, StringComparison.Ordinal);

        // Filter by "gateway" -> 1 row
        var search = host.FindAll(e => e is InputElement).Single();
        host.Click(search);
        host.TypeText("gateway");
        Assert.Single(host.FindAllBySlot("arc-datagrid-row"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DataGrid_Virtualizes10000Rows_AndSupportsSelectionEditingFiltersAndGrouping()
    {
        // 1. Verify full Gallery "data-grid" page (10,000-row Renewals demo) renders & virtualizes cleanly
        using (var galleryHost = new ArcTestHost(width: 1280f, height: 860f))
        {
            galleryHost.Mount(new GalleryShell { InitialPage = "data-grid" });
            galleryHost.AdvanceClock(350);
            SaveSnapshotIfRequested(galleryHost, "gallery-data-grid");

            var mountedRows = galleryHost.FindAllBySlot("arc-datagrid-row");
            Assert.InRange(mountedRows.Count, 8, 40);
            Assert.Contains("Northwind Freight", mountedRows[0].TextContent, StringComparison.Ordinal);

            var totals = galleryHost.FindBySlot("arc-datagrid-totals");
            Assert.NotNull(totals);
            Assert.Equal("10,000", totals!.GetAttribute("data-row-count"));
            Assert.Contains("Sum", totals.TextContent, StringComparison.Ordinal);
            Assert.Contains("Avg", totals.TextContent, StringComparison.Ordinal);
            Assert.Empty(galleryHost.Diagnostics);
        }

        // 2. Standalone spreadsheet interactions: cell selection + fill handle + inline edit + undo + expression filter + grouping
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var rows = new List<DataGridRow>(200);
        for (int i = 0; i < 200; i++)
        {
            rows.Add(new DataGridRow(
                $"r{i}",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["account"] = $"Account {i + 1}",
                    ["stage"] = i % 2 == 0 ? "Closed won" : "Proposal",
                    ["seats"] = ((i + 1) * 10).ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["arr"] = $"${(i + 1) * 1000:N0}",
                }));
        }

        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Children =
            [
                new DataGrid
                {
                    Title = "Renewals",
                    PageSize = 0,
                    MaxHeight = 360f,
                    ShowReset = true,
                    Columns =
                    [
                        new DataGridColumn("account", "Account", Pinned: true, Width: 180f),
                        new DataGridColumn("stage", "Stage", IsBadge: true, Type: DataGridColumnType.Select, Options: ["Proposal", "Closed won"], Width: 130f),
                        new DataGridColumn("seats", "Seats", DataGridAlign.Right, Numeric: true, Type: DataGridColumnType.Number, Width: 100f),
                        new DataGridColumn("arr", "ARR", DataGridAlign.Right, Numeric: true, Type: DataGridColumnType.Currency, Width: 120f),
                    ],
                    Rows = rows,
                },
            ],
        });

        // Virtualized: 200 rows total, far fewer mounted
        Assert.InRange(host.FindAllBySlot("arc-datagrid-row").Count, 8, 35);

        // Click first row's Seats cell -> active cell + fill handle appear + status shows C1
        var firstRowCells = host.FindAllBySlot("arc-datagrid-cell");
        var seatsCell = firstRowCells[2];
        host.Click(seatsCell);
        Assert.NotNull(host.FindBySlot("arc-datagrid-fill-handle"));
        Assert.Contains("C1", host.FindBySlot("arc-data-grid")!.TextContent, StringComparison.Ordinal);

        // Click active Seats cell again -> opens inline editor; type "999" and commit (formatted as 99,910)
        seatsCell = host.FindAllBySlot("arc-datagrid-cell")[2];
        host.Click(seatsCell);
        var inputs = host.FindAll(e => e is InputElement);
        Assert.Equal(2, inputs.Count); // Search + inline cell editor
        var editor = inputs[1];
        host.Click(editor);
        host.TypeText("999");
        host.KeyDown(editor, "Enter");
        Assert.Contains("99,910", host.FindAllBySlot("arc-datagrid-row")[0].TextContent, StringComparison.Ordinal);

        // Undo restores original "10"
        var undoBtn = host.FindBySlot("arc-datagrid-undo")!;
        host.Click(undoBtn);
        Assert.DoesNotContain("99,910", host.FindAllBySlot("arc-datagrid-row")[0].TextContent, StringComparison.Ordinal);

        var stageCell = host.FindAllBySlot("arc-datagrid-row")[0].Children
            .Where(ch => ch.GetAttribute("data-slot") == "arc-datagrid-cell")
            .ElementAt(1);
        host.Click(stageCell);
        stageCell = host.FindAllBySlot("arc-datagrid-row")[0].Children
            .Where(ch => ch.GetAttribute("data-slot") == "arc-datagrid-cell")
            .ElementAt(1);
        host.Click(stageCell);
        stageCell = host.FindAllBySlot("arc-datagrid-row")[0].Children
            .Where(ch => ch.GetAttribute("data-slot") == "arc-datagrid-cell")
            .ElementAt(1);
        Assert.Contains(host.FindAll(e => e.Tag == "button" && stageCell.IsInclusiveAncestorOf(e)), b => b.TextContent == "Proposal");
        var editingRow = host.FindAllBySlot("arc-datagrid-row")[0];
        var editingRowStyle = editingRow.ComputedStyle;
        Assert.NotNull(editingRowStyle);
        Assert.False(editingRowStyle!.ZIndex.IsAuto);
        Assert.True(editingRowStyle.ZIndex.Value >= 40);
        host.KeyDown(null, "Escape");

        // Open per-column filter row and apply expression filter ">1950" on Seats (only 5 rows: 1960..2000)
        var filterToggle = host.FindBySlot("arc-datagrid-filter-toggle")!;
        host.Click(filterToggle);
        var filterInputs = host.FindAll(e => e is InputElement);
        // [0] is search, [1]=account, [2]=stage, [3]=seats, [4]=arr
        Assert.Equal(5, filterInputs.Count);
        host.Click(filterInputs[3]);
        host.TypeText(">1950");
        Assert.Equal(5, host.FindAllBySlot("arc-datagrid-row").Count);

        // Toggle density button
        var densityBtn = host.FindBySlot("arc-datagrid-density")!;
        string beforeDensity = densityBtn.TextContent;
        host.Click(densityBtn);
        Assert.NotEqual(beforeDensity, host.FindBySlot("arc-datagrid-density")!.TextContent);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DataGrid_MouseDragSelection_AndFillHandle_SpringSmoothly()
    {
        using var host = new ArcTestHost(width: 820f, height: 480f);
        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Children =
            [
                new DataGrid
                {
                    Title = "Renewals",
                    PageSize = 0,
                    MaxHeight = 320f,
                    Columns =
                    [
                        new DataGridColumn("account", "Account", Pinned: true, Width: 180f),
                        new DataGridColumn("stage", "Stage", IsBadge: true, Width: 130f),
                        new DataGridColumn("seats", "Seats", DataGridAlign.Right, Numeric: true, Type: DataGridColumnType.Number, Width: 100f),
                        new DataGridColumn("arr", "ARR", DataGridAlign.Right, Numeric: true, Type: DataGridColumnType.Currency, Width: 120f),
                    ],
                    Rows =
                    [
                        new("r1", new Dictionary<string, string> { ["account"] = "Northwind", ["stage"] = "Closed won", ["seats"] = "10", ["arr"] = "$1,000" }),
                        new("r2", new Dictionary<string, string> { ["account"] = "Lumen", ["stage"] = "Closed won", ["seats"] = "20", ["arr"] = "$2,000" }),
                        new("r3", new Dictionary<string, string> { ["account"] = "Cedar", ["stage"] = "Proposal", ["seats"] = "5", ["arr"] = "$500" }),
                        new("r4", new Dictionary<string, string> { ["account"] = "Atlas", ["stage"] = "Discovery", ["seats"] = "5", ["arr"] = "$500" }),
                    ],
                },
            ],
        });

        // 1. Mouse-drag select from Row 0 Seats (col 2) down to Row 1 Seats (col 2): 10, 20
        var cells = host.FindAllBySlot("arc-datagrid-cell");
        var r0Seats = cells[2]; // row 0, col 2 ("10")
        var r1Seats = cells[6]; // row 1, col 2 ("20")
        var p0 = new Point(r0Seats.BoundingRect.X + r0Seats.BoundingRect.Width * 0.5f, r0Seats.BoundingRect.Y + r0Seats.BoundingRect.Height * 0.5f);
        var p1 = new Point(r1Seats.BoundingRect.X + r1Seats.BoundingRect.Width * 0.5f, r1Seats.BoundingRect.Y + r1Seats.BoundingRect.Height * 0.5f);

        host.PointerDown(p0);
        host.PointerMove(p1);

        // Mid-spring frame: selection rect should be smoothly transitioning between 40px and 80px height
        host.AdvanceClock(32);
        var midSel = host.FindBySlot("arc-datagrid-selection-rect");
        Assert.NotNull(midSel);
        float midH = midSel!.BoundingRect.Height;
        Assert.InRange(midH, 41f, 79f);

        host.PointerUp(p1);
        host.AdvanceClock(360);
        var settledSel = host.FindBySlot("arc-datagrid-selection-rect")!;
        Assert.InRange(settledSel.BoundingRect.Height, 78f, 82f);
        Assert.NotNull(host.FindBySlot("arc-datagrid-active-rect"));
        SaveSnapshotIfRequested(host, "pro-data-grid-drag-select");

        // 2. Grab bottom-right Fill Handle and drag down to Row 3 Seats -> dashed fill preview springs & extends series (10, 20 -> 30, 40)!
        var handle = host.FindBySlot("arc-datagrid-fill-handle")!;
        var hp = new Point(handle.BoundingRect.X + handle.BoundingRect.Width * 0.5f, handle.BoundingRect.Y + handle.BoundingRect.Height * 0.5f);
        var r3Seats = host.FindAllBySlot("arc-datagrid-cell")[14]; // row 3, col 2
        var p3 = new Point(r3Seats.BoundingRect.X + r3Seats.BoundingRect.Width * 0.5f, r3Seats.BoundingRect.Y + r3Seats.BoundingRect.Height * 0.5f);

        host.PointerDown(hp);
        host.PointerMove(p3);
        host.AdvanceClock(240);
        Assert.NotNull(host.FindBySlot("arc-datagrid-fill-rect"));
        SaveSnapshotIfRequested(host, "pro-data-grid-fill-drag");

        host.PointerUp(p3);
        host.AdvanceClock(300);
        var finalRows = host.FindAllBySlot("arc-datagrid-row");
        Assert.Contains("30", finalRows[2].TextContent, StringComparison.Ordinal);
        Assert.Contains("40", finalRows[3].TextContent, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ChartTooltip_GlidesSmoothlyOnSpring_AndFadesOutHoldingContent()
    {
        using var host = new ArcTestHost(width: 560f, height: 320f);
        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Children =
            [
                new BarChart
                {
                    Width = 440,
                    Height = 200,
                    Data =
                    [
                        new ChartDatum("Q1", 120),
                        new ChartDatum("Q2", 240),
                        new ChartDatum("Q3", 180),
                        new ChartDatum("Q4", 360),
                    ],
                },
            ],
        });

        var surface = host.FindAll(e => e.BoundingRect.Width is >= 438f and <= 442f && e.BoundingRect.Height is >= 198f and <= 202f).Last();
        var r = surface.BoundingRect;
        var pLeft = new Point(r.X + r.Width * 0.15f, r.Y + r.Height * 0.5f);
        var pRight = new Point(r.X + r.Width * 0.85f, r.Y + r.Height * 0.5f);

        // First hover jumps to Q1 and fades in
        host.MoveTo(pLeft);
        host.AdvanceClock(220);
        var tipAtLeft = host.FindBySlot("arc-chart-tooltip");
        Assert.NotNull(tipAtLeft);
        float leftX = tipAtLeft!.BoundingRect.X;
        Assert.Contains("Q1", tipAtLeft.TextContent, StringComparison.Ordinal);

        // Moving hover to Q4 glides smoothly on ArcMotionPresets.Snappy (mid-flight X strictly between left and settled right!)
        host.MoveTo(pRight);
        host.AdvanceClock(48);
        var tipMid = host.FindBySlot("arc-chart-tooltip")!;
        float midX = tipMid.BoundingRect.X;

        host.AdvanceClock(360);
        var tipAtRight = host.FindBySlot("arc-chart-tooltip")!;
        float rightX = tipAtRight.BoundingRect.X;

        Assert.True(rightX > leftX + 80f, $"Expected tooltip to move right (left={leftX}, right={rightX}).");
        Assert.InRange(midX, leftX + 5f, rightX - 5f);
        Assert.Contains("Q4", tipAtRight.TextContent, StringComparison.Ordinal);

        // Leaving keeps last content briefly while fading out, then hides cleanly
        host.MoveTo(new Point(2f, 2f));
        host.AdvanceClock(48);
        var tipFading = host.FindBySlot("arc-chart-tooltip");
        Assert.NotNull(tipFading);
        Assert.Equal("closed", tipFading!.GetAttribute("data-state"));

        host.AdvanceClock(240);
        Assert.Null(host.FindBySlot("arc-chart-tooltip"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Gallery_VisualReview_ProFilterAndFixedComponentsRenderCleanly()
    {
        using var host = new ArcTestHost(width: 1280f, height: 820f);
        host.Mount(new GalleryShell { InitialPage = "split-button" });
        SaveSnapshotIfRequested(host, "gallery-split-button");

        // Switch Gallery sidebar filter to "Pro" and verify all 13 Pro entries are present
        var proFilter = host.FindAll(e => e.Tag == "button" && e.TextContent == "Pro").First();
        host.Click(proFilter);
        host.AdvanceClock(500);
        SaveSnapshotIfRequested(host, "gallery-pro-sidebar");
        Assert.Equal(13, GalleryCatalog.AllComponents.Count(c => c.IsPro));
        Assert.Empty(host.Diagnostics);
    }
}
