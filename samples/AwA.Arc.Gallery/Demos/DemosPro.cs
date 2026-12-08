using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Pro;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterPro(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. EmojiPicker — Official chat composer demo
        map["emoji-picker"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "A full emoji picker inside a live message composer with gliding category tabs, instant search, skin tones, recents and scale-settling hover preview.",
                    toasts => new Pro_EmojiComposerDemo { Toasts = toasts },
                    """
                    using AwA.Arc.Pro;

                    new EmojiPicker
                    {
                        OnSelect = (glyph, entry) => InsertEmoji(glyph),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.Pro

                    <EmojiPicker OnSelect="(glyph, entry) => InsertEmoji(glyph)" />
                    """),
            ],
            [
                new("Entries", "IReadOnlyList<EmojiEntry>?", "Built-in catalog", "Custom emoji dataset; defaults to Arc's curated catalog."),
                new("SearchPlaceholder", "string", "\"Search emoji...\"", "Placeholder shown inside the search field."),
                new("OnSelect", "Action<string, EmojiEntry>?", "null", "Raised with the tone-adjusted glyph and descriptor when a cell is clicked."),
            ]);

        // 2. AvatarUpload — Official Profile demo with Sample photos + Failure simulation
        map["avatar-upload"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Click or replace the avatar to crop in place with rubber-band drag and zoom. Uploads inset the photo inside a 2px progress ring, pulse on settle, and support inline error/retry.",
                    toasts => new AvatarUpload
                    {
                        Name = "Profile photo",
                        Initials = "JB",
                        HelperText = "PNG, JPG or WebP, up to 5 MB",
                        ShowDemoControls = true,
                        OnSave = crop => toasts.Show("Photo updated", string.Format(CultureInfo.InvariantCulture, "{0} · {1:0.0}× zoom", crop.Label, crop.Zoom), ToastTone.Success, 2200),
                        OnRemove = () => toasts.Show("Photo removed", "Reverted to initials fallback.", ToastTone.Default, 2000),
                    },
                    """
                    using AwA.Arc.Pro;

                    new AvatarUpload
                    {
                        Name = "Profile photo",
                        Initials = "JB",
                        OnSave = crop => SaveAvatar(crop),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.Pro

                    <AvatarUpload Name="Profile photo"
                                  Initials="JB"
                                  OnSave="crop => SaveAvatar(crop)" />
                    """),
            ],
            [
                new("Name", "string", "\"Profile photo\"", "Heading shown beside the avatar."),
                new("Initials", "string", "\"JB\"", "Fallback initials when no photo is set."),
                new("ShowDemoControls", "bool", "false", "Displays sample photo and upload failure simulation controls."),
                new("OnSave", "Action<AvatarUploadCrop>?", "null", "Raised with final zoom and pan coordinates after the upload ring completes."),
                new("OnRemove", "Action?", "null", "Raised when the user removes the current photo."),
            ]);

        // 3. MegaMenuMorph — Official Tally site header demo
        map["mega-menu-morph"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Tally site header whose menus share one floating panel. Moving across sections morphs width, glides the caret, slides content 36px from the arrival side, and expands the footer status band.",
                    toasts => new Pro_MegaMenuTallyDemo { Toasts = toasts },
                    """
                    using AwA.Arc.Pro;

                    new MegaMenuMorph
                    {
                        BrandName = "Tally",
                        Sections = tallySections,
                        PlainLinks = ["Pricing"],
                        Actions = [new("Sign in"), new("Start now", Primary: true)],
                        OnLinkSelect = link => Navigate(link.Title),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.Pro

                    <MegaMenuMorph BrandName="Tally"
                                   Sections="@_sections"
                                   OnLinkSelect="link => Navigate(link.Title)" />
                    """),
            ],
            [
                new("BrandName", "string?", "null", "Optional brand mark and wordmark rendered at the start of the header."),
                new("Sections", "IReadOnlyList<MegaMenuSection>", "[]", "Sections with column count, panel width, featured card and optional muted footer band."),
                new("PlainLinks / Actions", "IReadOnlyList<...>", "null", "Plain header links (e.g. Pricing) and trailing header actions (Sign in, Start now)."),
                new("ShowSafeArea", "bool", "false", "Indicates active diagonal hover-intent safe triangle protection."),
            ]);

        // 4. ShareAccess — Official "Share “Q3 launch plan”" demo
        map["share-access"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Invite people as validated email chips with directory suggestions, morph role labels in place, remove with undo, switch Restricted/Link access with icon swap, and copy the link.",
                    toasts => new ShareAccess
                    {
                        Title = "Share “Q3 launch plan”",
                        SelfId = "m1",
                        ShareUrl = "https://uiarc.dev/files/q3-launch-plan",
                        DefaultScope = ShareLinkScope.Restricted,
                        DefaultMembers =
                        [
                            new ShareMember("m1", "Jasmine Brooks", "jasmine.brooks@fieldwork.example", ShareRole.Admin, IsOwner: true),
                            new ShareMember("m2", "Nathan Cole", "nathan.cole@fieldwork.example", ShareRole.Editor),
                            new ShareMember("m3", "Chloe Nguyen", "chloe.nguyen@fieldwork.example", ShareRole.Commenter),
                            new ShareMember("m4", "Daniel Kim", "daniel.kim@fieldwork.example", ShareRole.Viewer),
                        ],
                        Directory =
                        [
                            new ShareContact("Emma Collins", "emma.collins@fieldwork.example"),
                            new ShareContact("Marcus Johnson", "marcus.johnson@fieldwork.example"),
                            new ShareContact("Sofia Reyes", "sofia.reyes@fieldwork.example"),
                            new ShareContact("Owen Park", "owen.park@fieldwork.example"),
                        ],
                        OnInvite = m => toasts.Show("Invite sent", m.Email + " added", ToastTone.Success, 2200),
                        OnRoleChange = (m, role) => toasts.Show("Role updated", m.Name + " → " + role, ToastTone.Info, 1800),
                        OnRemoveMember = m => toasts.Show("Access removed", m.Name + " — click Undo to restore.", ToastTone.Warning, 2000),
                        OnDone = () => toasts.Show("Saved", "Sharing settings saved.", ToastTone.Success, 1800),
                    },
                    """
                    using AwA.Arc.Pro;

                    new ShareAccess
                    {
                        Title = "Share “Q3 launch plan”",
                        SelfId = "m1",
                        ShareUrl = "https://uiarc.dev/files/q3-launch-plan",
                        DefaultMembers = members,
                        Directory = workspaceDirectory,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.Pro

                    <ShareAccess Title="Share “Q3 launch plan”"
                                 SelfId="m1"
                                 ShareUrl="https://uiarc.dev/files/q3-launch-plan"
                                 DefaultMembers="@_members" />
                    """),
            ],
            [
                new("Title", "string", "\"Share “Q3 launch plan”\"", "Panel heading."),
                new("DefaultMembers / Directory", "IReadOnlyList<...>", "null", "Initial collaborators and workspace directory suggestions."),
                new("DefaultScope", "ShareLinkScope", "Restricted", "Initial general access: Restricted, AnyoneWithLink or Workspace."),
                new("SelfId", "string?", "null", "Marks the current user row with (you)."),
                new("OnInvite / OnRoleChange / OnRemoveMember / OnDone", "Action<...>", "null", "Collaborator mutation and completion callbacks."),
            ]);

        // 5. PresenceStack — Official "Q3 launch plan" live simulator demo
        map["presence-stack"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Live document header presence stack: joins pop in, the +N counter rolls, status dots morph into a 3-dot typing pill, and hover lifts each face 2px with a single gliding name label.",
                    toasts => new Pro_PresenceLiveDemo { Toasts = toasts },
                    """
                    using AwA.Arc.Pro;

                    new PresenceStack
                    {
                        MaxVisible = 4,
                        SelfId = "u1",
                        Users = onlineCollaborators,
                        OnUserClick = u => FollowCursor(u.Id),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.Pro

                    <PresenceStack MaxVisible="4" SelfId="u1" Users="@_users" />
                    """),
            ],
            [
                new("Users", "IReadOnlyList<PresenceUser>", "[]", "Online collaborators with activity state (Editing, Viewing, Typing, Idle) and detail."),
                new("MaxVisible", "int", "4", "Faces shown before collapsing into the rolling +N counter."),
                new("SelfId", "string?", "null", "Marks the current user with (you)."),
                new("Size", "ControlSize", "ControlSize.Medium", "Avatar diameter scale."),
            ]);

        // 6. SplitBar — Official "Traffic by source · Sessions on northwind.shop" with 7d/30d/90d
        map["split-bar"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Switch between 7 days, 30 days and 90 days to watch segments reflow continuously, narrow shares glide onto S-curve leader lines, and toggle any legend item to recalculate shares.",
                    toasts => new Pro_SplitBarTrafficDemo { Toasts = toasts },
                    """
                    using AwA.Arc.Pro;

                    new SplitBar
                    {
                        Title = "Traffic by source",
                        Description = "Sessions on northwind.shop",
                        Unit = "sessions",
                        Segments = trafficSegments,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.Pro

                    <SplitBar Title="Traffic by source"
                              Description="Sessions on northwind.shop"
                              Unit="sessions"
                              Segments="@_segments" />
                    """),
            ],
            [
                new("Title / Description", "string? / string?", "null", "Header title and subtitle paired with the crossfading odometer readout."),
                new("Unit", "string?", "null", "Unit suffix appended after values (e.g. sessions)."),
                new("Segments", "IReadOnlyList<SplitBarSegment>", "[]", "Proportional shares with stable Id for spring reflow across datasets."),
                new("ShowLegend", "bool", "true", "Interactive toggle legend that collapses hidden segments and reflows remaining shares."),
            ]);

        // 7. SunburstChart — Official "Cloud spend · September 2026" (Aug / Sep switcher + 3-ring tree)
        map["sunburst-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Click any segment to swing every arc smoothly around it as the new centre on one spring; switch between Aug and Sep to morph the 3-ring hierarchy while the centre total rolls.",
                    toasts => new Pro_SunburstCloudSpendDemo { Toasts = toasts },
                    """
                    using AwA.Arc.AdvancedCharts;

                    new SunburstChart
                    {
                        Title = "Cloud spend",
                        Description = "September 2026",
                        RootLabel = "All teams",
                        FormatValue = v => "$" + ArcFormatting.Compact(v),
                        Items = cloudSpendTree,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.AdvancedCharts

                    <SunburstChart Title="Cloud spend"
                                   RootLabel="All teams"
                                   Items="@_tree" />
                    """),
            ],
            [
                new("Items", "IReadOnlyList<SunburstNode>", "[]", "Multi-level hierarchical tree with stable Ids for smooth zoom & dataset morphing."),
                new("Depth", "int", "3", "Number of concentric rings rendered around the centre."),
                new("RootLabel", "string", "\"All teams\"", "Breadcrumb and centre label for the root level."),
                new("FormatValue", "Func<double, string>?", "Compact", "Custom formatter for centre rolling digits and legend values."),
            ]);

        // 8. SankeyFlow — Official "Signup journey · Jul to Sep 2026" (Q2 / Q3 switcher + particles)
        map["sankey-flow"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Flows between Source, Activation and Plan with drifting particles. Hover any node or ribbon to pour its proportional share end-to-end, or switch Q2/Q3 to morph the layout.",
                    toasts => new Pro_SankeySignupDemo { Toasts = toasts },
                    """
                    using AwA.Arc.AdvancedCharts;

                    new SankeyFlow
                    {
                        Title = "Signup journey",
                        Columns = ["Source", "Activation", "Plan"],
                        Unit = "people",
                        TotalLabel = "signups",
                        Nodes = nodes,
                        Links = links,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.AdvancedCharts

                    <SankeyFlow Title="Signup journey"
                                Columns="@_columns"
                                Nodes="@_nodes"
                                Links="@_links" />
                    """),
            ],
            [
                new("Nodes / Links", "IReadOnlyList<...>", "[]", "Column-assigned nodes and directed weighted flows."),
                new("Columns", "IReadOnlyList<string>?", "null", "Stage headers printed above each column."),
                new("Particles / ShowParticleToggle", "bool", "true / true", "Continuous drifting flow particles and built-in Flow toggle."),
                new("Height", "float", "280", "Plot height in logical pixels."),
            ]);

        // 9. FunnelChart — Official "Checkout funnel · Last 30 days" (All / Mobile / Desktop / Split + Flow)
        map["funnel-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "One smooth tapered band with drop-off at every boundary. Switch All / Mobile / Desktop / Split to morph the band on springs and watch streaming dots fall out at each drop-off.",
                    toasts => new FunnelChart
                    {
                        Title = "Checkout funnel",
                        Description = "Last 30 days",
                        Unit = "sessions",
                        Flow = true,
                        Segments =
                        [
                            new FunnelSegment("mobile", "Mobile"),
                            new FunnelSegment("desktop", "Desktop"),
                        ],
                        Stages =
                        [
                            new FunnelStage("visit", "Visited store", 100000, SegmentValues: new Dictionary<string, double> { ["mobile"] = 68420, ["desktop"] = 31580 }),
                            new FunnelStage("view", "Viewed product", 61170, SegmentValues: new Dictionary<string, double> { ["mobile"] = 39710, ["desktop"] = 21460 }),
                            new FunnelStage("cart", "Added to cart", 16420, SegmentValues: new Dictionary<string, double> { ["mobile"] = 9140, ["desktop"] = 7280 }),
                            new FunnelStage("checkout", "Started checkout", 8400, SegmentValues: new Dictionary<string, double> { ["mobile"] = 4310, ["desktop"] = 4090 }),
                            new FunnelStage("purchase", "Purchased", 3590, SegmentValues: new Dictionary<string, double> { ["mobile"] = 1540, ["desktop"] = 2050 }),
                        ],
                        OnStageClick = s => toasts.Show(s.Label, string.Format(CultureInfo.InvariantCulture, "{0:N0} sessions", s.Value), ToastTone.Info, 1800),
                    },
                    """
                    using AwA.Arc.AdvancedCharts;

                    new FunnelChart
                    {
                        Title = "Checkout funnel",
                        Unit = "sessions",
                        Segments = [new("mobile", "Mobile"), new("desktop", "Desktop")],
                        Stages = checkoutStages,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.AdvancedCharts

                    <FunnelChart Title="Checkout funnel"
                                 Unit="sessions"
                                 Segments="@_segments"
                                 Stages="@_stages" />
                    """),
            ],
            [
                new("Stages", "IReadOnlyList<FunnelStage>", "[]", "Ordered conversion steps with total Value and optional SegmentValues."),
                new("Segments", "IReadOnlyList<FunnelSegment>?", "null", "Optional segments (e.g. Mobile / Desktop) enabling All/Single/Split spring morphing."),
                new("Flow", "bool", "true", "Streams proportional particles through the tapered band with realistic drop-off exits."),
                new("Unit", "string?", "null", "Count noun shown in tooltips (e.g. sessions)."),
            ]);

        // 10. RadarChart — Official "Lisbon compared with · Berlin / Toronto / Austin"
        map["radar-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Swap between Berlin, Toronto and Austin to morph the rival polygon on a gently bouncing spring, and sweep across the web to compare scores axis by axis.",
                    _ => new Pro_RadarOfficeDemo(),
                    """
                    using AwA.Arc.AdvancedCharts;

                    new RadarChart
                    {
                        Title = "Lisbon compared with",
                        Axes = ["Talent pool", "Affordability", "Transit", "Time zone fit", "Quality of life", "Tax climate"],
                        Series = [lisbon, selectedRival],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.AdvancedCharts

                    <RadarChart Title="Lisbon compared with" Axes="@_axes" Series="@_series" />
                    """),
            ],
            [
                new("Axes", "IReadOnlyList<string>", "[]", "Measures around the web, clockwise from top."),
                new("Series", "IReadOnlyList<RadarSeries>", "[]", "Profiles plotted by slot position; swapping a series morphs its shape on a spring."),
                new("MaxValue / Rings", "double / int", "100 / 4", "Axis top scale and concentric guide ring count."),
            ]);

        // 11. RealtimeStream — Official "Checkout API · p95 latency" 60fps feed
        map["realtime-stream"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Live 60fps scrolling p95 latency line trailing one interval behind the newest reading, smoothly easing its Y-axis, popping Spike anomaly markers, and holding still on hover.",
                    _ => new RealtimeStream
                    {
                        Title = "Checkout API",
                        Description = "p95 latency, simulated feed",
                        Unit = "ms",
                        IntervalMs = 450,
                        WindowMs = 14000,
                        AutoStart = true,
                        PauseOnHover = true,
                    },
                    """
                    using AwA.Arc.AdvancedCharts;

                    new RealtimeStream
                    {
                        Title = "Checkout API",
                        Description = "p95 latency, simulated feed",
                        Unit = "ms",
                        IntervalMs = 450,
                        WindowMs = 14000,
                        AutoStart = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.AdvancedCharts

                    <RealtimeStream Title="Checkout API"
                                    Description="p95 latency, simulated feed"
                                    Unit="ms"
                                    IntervalMs="450"
                                    AutoStart="true" />
                    """),
            ],
            [
                new("IntervalMs / WindowMs", "int / int", "500 / 18000", "Sample cadence and visible rolling time window in milliseconds."),
                new("AutoStart", "bool", "true", "Starts 60fps scrolling immediately on mount."),
                new("PauseOnHover", "bool", "true", "Holds the view while hovering to inspect points and glides back live on leave."),
                new("SampleGenerator", "Func<int, double>?", "Built-in p95 wave", "Custom sampler invoked at each interval."),
            ]);

        // 12. RaceBarChart — Official "Revenue by product · Year to date, 2025" (10 products × 12 months)
        map["race-bar-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Continuous 60fps bar chart race across all 12 months of 2025: Oak lounge chair climbs from $14K to #1 at $992K on spring overtakes with dynamic axis ticks and a draggable timeline.",
                    _ => BuildOfficialRaceBarChart(),
                    """
                    using AwA.Arc.AdvancedCharts;

                    new RaceBarChart
                    {
                        Title = "Revenue by product",
                        Description = "Year to date, 2025",
                        HighlightId = "chair",
                        AutoPlay = true,
                        MaxBars = 8,
                        Groups = groups,
                        Frames = monthlyFrames,
                        FormatValue = v => "$" + ArcFormatting.Compact(v),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.AdvancedCharts

                    <RaceBarChart Title="Revenue by product"
                                  Description="Year to date, 2025"
                                  HighlightId="chair"
                                  AutoPlay="true"
                                  Groups="@_groups"
                                  Frames="@_frames" />
                    """),
            ],
            [
                new("Frames", "IReadOnlyList<RaceBarFrame>", "[]", "Ordered keyframes with PeriodLabel and contestant entries."),
                new("Groups", "IReadOnlyList<RaceBarGroup>?", "null", "Category groups mapping bars to series hues and rendering a legend."),
                new("HighlightId", "string?", "null", "Item Id emphasized in bold foreground typography."),
                new("MaxBars", "int", "8", "Top N bars visible; lower items slide smoothly out of view."),
                new("StepIntervalMs / AutoPlay / Loop", "int / bool / bool", "1400 / false / false", "Playback speed, autoplay and loop controls."),
            ]);

        // 13. DataGrid — Official "Renewals" 10,000-row virtualized spreadsheet grid
        map["data-grid"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "10,000-row virtualized Renewals spreadsheet grid with pinned Account column, range selection (drag or Shift-click), bottom-right fill handle, typed inline editing (Select/Number/Currency/Percent), Undo/Redo, per-column filter expressions, column grouping, resizing, and rolling totals.",
                    toasts => new AwA.Arc.AdvancedCharts.DataGrid
                    {
                        Title = "Renewals",
                        PageSize = 0,
                        MaxHeight = 420f,
                        ShowReset = true,
                        SearchPlaceholder = "Search",
                        Columns = OfficialRenewalColumns,
                        Rows = OfficialRenewalRows,
                        OnBulkExport = picked => toasts.Show("Exported rows", picked.Count.ToString("N0", CultureInfo.InvariantCulture) + " renewals queued for CSV export.", ToastTone.Success, 2200),
                    },
                    """
                    using AwA.Arc.AdvancedCharts;

                    new DataGrid
                    {
                        Title = "Renewals",
                        PageSize = 0, // Virtualized scrolling (10,000 rows)
                        MaxHeight = 420f,
                        ShowReset = true,
                        Columns = columns,
                        Rows = renewalRows,
                        OnBulkExport = picked => ExportCsv(picked),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc.AdvancedCharts

                    <DataGrid Title="Renewals"
                              PageSize="0"
                              MaxHeight="420"
                              ShowReset="true"
                              Columns="@_columns"
                              Rows="@_rows" />
                    """),
            ],
            [
                new("Columns / Rows", "IReadOnlyList<...>", "[]", "Typed columns (Text, Number, Currency, Percent, Select, Date), explicit Width/MinWidth, Pinned, Options, and up to 10,000+ virtualized rows."),
                new("MaxHeight / DefaultDensity", "float / DataGridDensity", "400 / Standard", "Virtualized scroll viewport height and row density preset (Compact 32px, Standard 40px, Comfortable 48px)."),
                new("ShowTotals / ShowSelectionStats", "bool", "true / true", "Sticky rolling totals footer (Sum/Avg) and active range status bar (A1:B3 · Count · Sum · Avg)."),
                new("ShowReset / Selectable / ShowRowNumbers", "bool", "false / true / true", "Reset button, sticky row gutter with row indices & checkboxes, and contextual bulk actions bar."),
                new("PageSize", "int", "0", "0 enables virtualized scrolling; > 0 enables classic pagination."),
            ]);
    }

    private static readonly IReadOnlyList<DataGridColumn> OfficialRenewalColumns =
    [
        new DataGridColumn("account", "Account", DataGridAlign.Left, Width: 192f, MinWidth: 120f, Pinned: true, Type: DataGridColumnType.Text),
        new DataGridColumn("owner", "Owner", DataGridAlign.Left, Width: 142f, MinWidth: 100f, Type: DataGridColumnType.Text),
        new DataGridColumn("region", "Region", DataGridAlign.Left, Width: 132f, MinWidth: 96f, Type: DataGridColumnType.Select, Options: ["North America", "Europe", "Asia Pacific", "Latin America"]),
        new DataGridColumn("stage", "Stage", DataGridAlign.Left, IsBadge: false, Width: 132f, MinWidth: 100f, Type: DataGridColumnType.Select, Options: ["Discovery", "Proposal", "Negotiation", "Committed", "Closed won"]),
        new DataGridColumn("seats", "Seats", DataGridAlign.Right, Numeric: true, Width: 92f, MinWidth: 72f, Type: DataGridColumnType.Number),
        new DataGridColumn("arr", "ARR", DataGridAlign.Right, Numeric: true, Width: 124f, MinWidth: 88f, Type: DataGridColumnType.Currency),
        new DataGridColumn("health", "Health", DataGridAlign.Right, Numeric: true, IsPercent: true, Width: 96f, MinWidth: 72f, Type: DataGridColumnType.Percent),
        new DataGridColumn("renews", "Renews", DataGridAlign.Right, Width: 124f, MinWidth: 96f, Type: DataGridColumnType.Date),
    ];

    private static readonly IReadOnlyList<DataGridRow> OfficialRenewalRows = BuildOfficialRenewalRows(10_000);

    private static IReadOnlyList<DataGridRow> BuildOfficialRenewalRows(int totalCount)
    {
        var list = new List<DataGridRow>(totalCount)
        {
            RenewalRow("r1", "Northwind Freight", "Owen Park", "Latin America", "Closed won", "40", "$9,600", "49%", "Sep 23, 2026"),
            RenewalRow("r2", "Lumen Freight", "Tyler Hayes", "Europe", "Closed won", "105", "$37,800", "90%", "Aug 28, 2027"),
            RenewalRow("r3", "Cedar Freight", "Tyler Hayes", "Latin America", "Proposal", "230", "$96,600", "64%", "Oct 21, 2026"),
            RenewalRow("r4", "Brightline Freight", "Marcus Johnson", "Asia Pacific", "Proposal", "115", "$41,400", "78%", "Sep 23, 2026"),
            RenewalRow("r5", "Harbor Freight", "Daniel Kim", "Latin America", "Committed", "10", "$4,200", "72%", "Apr 5, 2027"),
            RenewalRow("r6", "Pinecrest Freight", "Marcus Johnson", "Europe", "Closed won", "470", "$169,200", "72%", "Mar 25, 2027"),
            RenewalRow("r7", "Atlas Freight", "Noah Bennett", "Latin America", "Discovery", "45", "$16,200", "95%", "Sep 13, 2026"),
            RenewalRow("r8", "Summit Freight", "Owen Park", "Asia Pacific", "Negotiation", "255", "$107,100", "93%", "Oct 5, 2026"),
            RenewalRow("r9", "Fieldstone Freight", "Marcus Johnson", "Europe", "Discovery", "660", "$237,600", "82%", "Feb 4, 2027"),
            RenewalRow("r10", "Marigold Freight", "Noah Bennett", "Europe", "Negotiation", "175", "$73,500", "44%", "Mar 10, 2027"),
            RenewalRow("r11", "Keystone Freight", "Emma Collins", "Asia Pacific", "Discovery", "15", "$4,500", "76%", "Sep 19, 2026"),
            RenewalRow("r12", "Redwood Freight", "Priya Raman", "North America", "Discovery", "230", "$55,200", "89%", "Dec 21, 2026"),
            RenewalRow("r13", "Bluebird Freight", "Owen Park", "North America", "Negotiation", "730", "$219,000", "75%", "May 14, 2027"),
            RenewalRow("r14", "Copper Creek Freight", "Marcus Johnson", "North America", "Discovery", "140", "$42,000", "80%", "Oct 20, 2026"),
            RenewalRow("r15", "Silverline Freight", "Hannah Walsh", "Europe", "Closed won", "510", "$153,000", "78%", "Aug 10, 2027"),
            RenewalRow("r16", "Oakridge Freight", "Owen Park", "North America", "Committed", "125", "$52,500", "72%", "May 15, 2027"),
            RenewalRow("r17", "Beacon Freight", "Marcus Johnson", "Europe", "Discovery", "95", "$28,500", "42%", "Nov 18, 2026"),
        };

        string[] prefixes =
        [
            "Northwind", "Lumen", "Cedar", "Brightline", "Harbor", "Pinecrest", "Atlas", "Summit",
            "Fieldstone", "Marigold", "Keystone", "Redwood", "Bluebird", "Copper Creek", "Silverline",
            "Oakridge", "Beacon", "Meridian", "Granite", "Cascade", "Ironwood", "Solstice", "Cobalt", "Alder",
        ];
        string[] suffixes = ["Freight", "Logistics", "Cargo", "Supply", "Transit", "Maritime", "Distribution", "Systems", "Cloud", "Labs"];
        string[] owners = ["Owen Park", "Tyler Hayes", "Marcus Johnson", "Daniel Kim", "Noah Bennett", "Emma Collins", "Priya Raman", "Hannah Walsh", "Jasmine Brooks", "Chloe Nguyen"];
        string[] regions = ["North America", "Europe", "Asia Pacific", "Latin America"];
        string[] stages = ["Discovery", "Proposal", "Negotiation", "Committed", "Closed won"];
        string[] months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
        int[] pricePerSeat = [240, 300, 360, 420, 480];

        uint seed = 0x5EED1234u;
        for (int i = list.Count; i < totalCount; i++)
        {
            seed = seed * 1664525u + 1013904223u;
            int pIdx = (int)((seed >> 16) % (uint)prefixes.Length);
            seed = seed * 1664525u + 1013904223u;
            int sIdx = (int)((seed >> 16) % (uint)suffixes.Length);
            seed = seed * 1664525u + 1013904223u;
            int oIdx = (int)((seed >> 16) % (uint)owners.Length);
            seed = seed * 1664525u + 1013904223u;
            int rIdx = (int)((seed >> 16) % (uint)regions.Length);
            seed = seed * 1664525u + 1013904223u;
            int stIdx = (int)((seed >> 16) % (uint)stages.Length);
            seed = seed * 1664525u + 1013904223u;
            int seats = 10 + (int)((seed >> 16) % 96u) * 5; // 10..485 (~240 avg -> ~2.4M sum across 10k)
            seed = seed * 1664525u + 1013904223u;
            int arr = seats * pricePerSeat[(int)((seed >> 16) % (uint)pricePerSeat.Length)];
            seed = seed * 1664525u + 1013904223u;
            int health = 40 + (int)((seed >> 16) % 60u);
            seed = seed * 1664525u + 1013904223u;
            int monthIdx = (int)((seed >> 16) % 12u);
            int day = 1 + (int)((seed >> 8) % 28u);
            int year = (seed & 1u) == 0 ? 2026 : 2027;

            string acct = i < prefixes.Length * suffixes.Length
                ? prefixes[pIdx] + " " + suffixes[sIdx]
                : prefixes[pIdx] + " " + suffixes[sIdx] + " #" + ((i / 240) + 1).ToString(CultureInfo.InvariantCulture);

            list.Add(RenewalRow(
                "r" + (i + 1).ToString(CultureInfo.InvariantCulture),
                acct,
                owners[oIdx],
                regions[rIdx],
                stages[stIdx],
                seats.ToString(CultureInfo.InvariantCulture),
                "$" + arr.ToString("N0", CultureInfo.InvariantCulture),
                health.ToString(CultureInfo.InvariantCulture) + "%",
                months[monthIdx] + " " + day.ToString(CultureInfo.InvariantCulture) + ", " + year.ToString(CultureInfo.InvariantCulture)));
        }

        return list;
    }

    private static DataGridRow RenewalRow(string id, string account, string owner, string region, string stage, string seats, string arr, string health, string renews)
        => new(id, new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["account"] = account,
            ["owner"] = owner,
            ["region"] = region,
            ["stage"] = stage,
            ["seats"] = seats,
            ["arr"] = arr,
            ["health"] = health,
            ["renews"] = renews,
        });

    private static RaceBarChart BuildOfficialRaceBarChart()
    {
        string[] months = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
        (string Id, string Label, string Group, double[] Values)[] products =
        [
            ("chair", "Oak lounge chair", "furniture", [14000, 30000, 52000, 86000, 138000, 208000, 296000, 400000, 520000, 658000, 814000, 992000]),
            ("throw", "Linen throw", "textiles", [92000, 170000, 222000, 256000, 280000, 296000, 310000, 326000, 352000, 400000, 480000, 598000]),
            ("mushroom", "Mushroom lamp", "lighting", [66000, 128000, 186000, 240000, 291000, 339000, 385000, 435000, 492000, 560000, 638000, 728000]),
            ("carafe", "Glass carafe", "tableware", [10000, 22000, 40000, 70000, 122000, 206000, 304000, 394000, 448000, 474000, 492000, 522000]),
            ("cups", "Stoneware cups", "tableware", [44000, 86000, 130000, 171000, 213000, 253000, 291000, 331000, 373000, 418000, 470000, 540000]),
            ("bowls", "Stacked bowls", "tableware", [27000, 53000, 81000, 110000, 137000, 165000, 191000, 218000, 247000, 277000, 313000, 360000]),
            ("ceramic", "Ceramic lamp", "lighting", [18000, 38000, 59000, 79000, 101000, 122000, 144000, 168000, 194000, 222000, 253000, 287000]),
            ("sideboard", "Walnut sideboard", "furniture", [75000, 138000, 195000, 246000, 291000, 330000, 366000, 399000, 438000, 483000, 534000, 588000]),
            ("pillow", "Striped pillow", "textiles", [10000, 21000, 34000, 50000, 67000, 85000, 104000, 121000, 137000, 153000, 171000, 194000]),
            ("rug", "Wool rug", "textiles", [40000, 74000, 102000, 122000, 137000, 148000, 157000, 168000, 186000, 216000, 256000, 306000]),
        ];

        var frames = new RaceBarFrame[months.Length];
        for (int m = 0; m < months.Length; m++)
        {
            var entries = new RaceBarEntry[products.Length];
            for (int p = 0; p < products.Length; p++)
            {
                entries[p] = new RaceBarEntry(products[p].Id, products[p].Label, products[p].Values[m], Group: products[p].Group);
            }
            frames[m] = new RaceBarFrame(months[m], entries);
        }

        return new RaceBarChart
        {
            Title = "Revenue by product",
            Description = "Year to date, 2025",
            HighlightId = "chair",
            MaxBars = 8,
            StepIntervalMs = 1200,
            AutoPlay = true,
            Groups =
            [
                new RaceBarGroup("furniture", "Furniture"),
                new RaceBarGroup("lighting", "Lighting"),
                new RaceBarGroup("textiles", "Textiles"),
                new RaceBarGroup("tableware", "Tableware"),
            ],
            Frames = frames,
            FormatValue = v => "$" + ArcFormatting.Compact(v),
            FormatTick = v => v <= 0 ? "$0" : "$" + ArcFormatting.Compact(v),
        };
    }
}

// =============================================================================
// Interactive Official Pro Demo Wrappers (matching uiarc.dev live previews 1:1)
// =============================================================================

internal sealed partial class Pro_EmojiComposerDemo : Component
{
    private readonly State<string> _message = new("Looks great, ship it ");
    private readonly State<bool> _open = new(true);

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        string msg = _message.Value;
        bool open = _open.Value;

        var pickerToggle = new UIButton(open ? "Hide picker" : "Add emoji")
        {
            Class = "h-8 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted cursor-pointer",
            OnClick = _ => _open.Value = !_open.Peek(),
        };
        pickerToggle.Attributes["type"] = "button";

        var children = new NodeList
        {
            new Div
            {
                Class = "flex flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting",
                Children =
                [
                    BuildMsg("Jordan Reyes", "Launch checklist is green. Shipping the pricing page at 3pm unless anyone objects."),
                    BuildMsg("Chloe Nguyen", "Copy is final and the screenshots are swapped in."),
                    new Div
                    {
                        Class = "flex items-center gap-2 border-t border-border-subtle pt-3",
                        Children =
                        [
                            new UIInput
                            {
                                Value = msg,
                                Placeholder = "Message",
                                Class = "h-9 flex-1 min-w-0 rounded-control border border-border bg-surface-muted/50 px-3 text-sm text-foreground outline-none focus-visible:border-border-strong",
                                OnInput = e => _message.Value = e.Value,
                            },
                            pickerToggle,
                        ],
                    },
                ],
            },
        };

        if (open)
        {
            children.Add(new Div
            {
                Class = "flex justify-center",
                Children =
                [
                    new EmojiPicker
                    {
                        OnSelect = (glyph, entry) =>
                        {
                            _message.Value = _message.Peek() + glyph;
                            Toasts?.Show(glyph + " " + entry.Name, "Inserted into composer.", ToastTone.Success, 1600);
                        },
                    },
                ],
            });
        }

        return new Div { Class = "flex w-full max-w-[460px] flex-col gap-3", Children = children };
    }

    private static Node BuildMsg(string name, string body)
        => new Div
        {
            Class = "flex items-start gap-2.5",
            Children =
            [
                new Avatar { Name = name, Size = ControlSize.Small },
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(name) { Class = "text-xs font-semibold text-foreground" },
                        new UIText(body) { Class = "text-xs leading-relaxed text-secondary" },
                    ],
                },
            ],
        };
}

internal sealed partial class Pro_MegaMenuTallyDemo : Component
{
    private readonly State<bool> _safeArea = new(false);
    private readonly State<string> _lastNav = new("Choose any destination in the header");

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        bool safeArea = _safeArea.Value;
        string lastNav = _lastNav.Value;

        var safeToggle = new UIButton(safeArea ? "Show safe area: On" : "Show safe area")
        {
            Class = safeArea
                ? "h-7 rounded-pill border border-accent/40 bg-accent-subtle px-2.5 text-xs font-medium text-accent cursor-pointer"
                : "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _safeArea.Value = !_safeArea.Peek(),
        };
        safeToggle.Attributes["type"] = "button";

        return new Div
        {
            Class = "relative flex w-full max-w-[740px] min-h-[340px] flex-col gap-5",
            Children =
            [
                new MegaMenuMorph
                {
                    BrandName = "Tally",
                    CurrentSectionId = "products",
                    ShowSafeArea = safeArea,
                    PlainLinks = ["Pricing"],
                    Actions = [new MegaMenuAction("Sign in"), new MegaMenuAction("Start now", Primary: true)],
                    Sections =
                    [
                        new MegaMenuSection(
                            "products",
                            "Products",
                            [
                                new MegaMenuLink("Checkout", "Hosted pages in 46 currencies", ArcIcons.CreditCard),
                                new MegaMenuLink("Billing", "Subscriptions, usage and invoices", ArcIcons.RefreshCw),
                                new MegaMenuLink("Payouts", "Instant settlement to local banks", ArcIcons.Zap, "New"),
                                new MegaMenuLink("Radar", "Real-time fraud scoring built in", ArcIcons.ShieldCheck),
                            ],
                            Columns: 2,
                            PanelWidth: 660,
                            GroupHeading: "Payments",
                            FeaturedTitle: "Instant payouts in the EU",
                            FeaturedDescription: "Sellers now get paid in seconds.",
                            FeaturedCta: "Read the announcement →"),
                        new MegaMenuSection(
                            "solutions",
                            "Solutions",
                            [
                                new MegaMenuLink("SaaS platforms", "Metered billing and seat tiers", ArcIcons.Layers),
                                new MegaMenuLink("Marketplaces", "Multi-party splits and KYC", ArcIcons.Globe),
                                new MegaMenuLink("Global retail", "Local methods and FX hedging", ArcIcons.Package),
                            ],
                            Columns: 1,
                            PanelWidth: 380,
                            GroupHeading: "By business model"),
                        new MegaMenuSection(
                            "developers",
                            "Developers",
                            [
                                new MegaMenuLink("Quickstart", "Accept a payment in 5 minutes", ArcIcons.Zap),
                                new MegaMenuLink("API reference", "Typed SDKs and webhook schemas", ArcIcons.BookOpen),
                            ],
                            Columns: 2,
                            PanelWidth: 480,
                            GroupHeading: "Documentation",
                            FooterText: "All systems normal · 99.99% uptime"),
                        new MegaMenuSection(
                            "company",
                            "Company",
                            [
                                new MegaMenuLink("About Tally", "Building financial infrastructure", ArcIcons.Sparkles),
                                new MegaMenuLink("Changelog", "Monthly product updates", ArcIcons.Clock),
                            ],
                            Columns: 1,
                            PanelWidth: 340),
                    ],
                    OnNavigate = dest =>
                    {
                        _lastNav.Value = "Navigated to " + dest;
                        Toasts?.Show("Tally", "Opened " + dest, ToastTone.Info, 1800);
                    },
                },
                new Div
                {
                    Class = "flex flex-col gap-2 rounded-panel border border-border-subtle bg-surface p-5 text-center",
                    Children =
                    [
                        new UIText("Get paid in 46 currencies, settle in yours") { Class = "text-base font-semibold tracking-tight text-foreground" },
                        new UIText("One integration for checkout, subscriptions and payouts, with fraud scoring and reconciliation built in.") { Class = "text-xs text-secondary max-w-[480px] mx-auto" },
                        new Div
                        {
                            Class = "mt-2 flex flex-wrap items-center justify-center gap-3",
                            Children =
                            [
                                new UIText(lastNav) { Class = "text-xs font-medium text-muted" },
                                safeToggle,
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class Pro_PresenceLiveDemo : Component
{
    private static readonly PresenceUser[] Pool =
    [
        new("u7", "Owen Park", "Editing Timeline", PresenceActivity.Typing),
        new("u8", "Tyler Hayes", "Viewing Budget", PresenceActivity.Viewing),
        new("u9", "Noah Bennett", "Reviewing Copy", PresenceActivity.Editing),
    ];

    private readonly State<List<PresenceUser>> _users = new(() =>
    [
        new("u1", "Jasmine Brooks", "Editing Launch plan", PresenceActivity.Editing),
        new("u2", "Emma Collins", "Typing in Pricing…", PresenceActivity.Typing),
        new("u3", "Marcus Johnson", "Viewing Metrics", PresenceActivity.Viewing),
        new("u4", "Sofia Reyes", "Idle · 3m ago", PresenceActivity.Idle),
        new("u5", "Chloe Nguyen", "Viewing Assets", PresenceActivity.Viewing),
        new("u6", "Daniel Kim", "Editing Rollout", PresenceActivity.Editing),
    ]);

    private int _poolIdx;
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        var users = _users.Value;

        var joinBtn = new UIButton("Someone joins")
        {
            Class = "h-7 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                var list = new List<PresenceUser>(_users.Peek());
                var template = Pool[_poolIdx++ % Pool.Length];
                list.Insert(1, template with { Id = template.Id + "-" + _poolIdx });
                _users.Value = list;
            },
        };
        joinBtn.Attributes["type"] = "button";

        var leaveBtn = new UIButton("Someone leaves")
        {
            Disabled = users.Count <= 2,
            Class = "h-7 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
            OnClick = _ =>
            {
                var list = new List<PresenceUser>(_users.Peek());
                if (list.Count > 2) list.RemoveAt(1);
                _users.Value = list;
            },
        };
        leaveBtn.Attributes["type"] = "button";

        var statusBtn = new UIButton("Change a status")
        {
            Class = "h-7 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                var list = new List<PresenceUser>(_users.Peek());
                if (list.Count > 1)
                {
                    var cur = list[1];
                    var nextAct = cur.Activity switch
                    {
                        PresenceActivity.Typing => PresenceActivity.Idle,
                        PresenceActivity.Idle => PresenceActivity.Editing,
                        _ => PresenceActivity.Typing,
                    };
                    string detail = nextAct switch
                    {
                        PresenceActivity.Typing => "Typing in Pricing…",
                        PresenceActivity.Idle => "Idle · 2m ago",
                        _ => "Active now",
                    };
                    list[1] = cur with { Activity = nextAct, ActivityDetail = detail };
                    _users.Value = list;
                }
            },
        };
        statusBtn.Attributes["type"] = "button";

        return new Div
        {
            Class = "flex w-full max-w-[560px] flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText("Q3 launch plan") { Class = "text-sm font-semibold text-foreground" },
                                new UIText($"You and {Math.Max(0, users.Count - 1)} others") { Class = "text-xs text-secondary" },
                            ],
                        },
                        new PresenceStack
                        {
                            MaxVisible = 4,
                            SelfId = "u1",
                            ShowCount = false,
                            Users = users,
                            OnUserClick = u => Toasts?.Show(u.Name, u.ActivityDetail ?? u.Activity.ToString(), ToastTone.Info, 1800),
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2 border-t border-border-subtle pt-3",
                    Children = [joinBtn, leaveBtn, statusBtn],
                },
            ],
        };
    }
}

internal sealed partial class Pro_SplitBarTrafficDemo : Component
{
    private readonly State<string> _range = new("30d");
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        string range = _range.Value;
        SplitBarSegment[] segments = range switch
        {
            "7d" =>
            [
                new("organic", "Organic search", 9840),
                new("direct", "Direct", 6420),
                new("paid", "Paid search", 4910),
                new("social", "Social", 3120),
                new("referral", "Referral", 890),
                new("other", "Other", 410),
            ],
            "90d" =>
            [
                new("organic", "Organic search", 138200),
                new("direct", "Direct", 74500),
                new("paid", "Paid search", 58900),
                new("social", "Social", 27400),
                new("referral", "Referral", 11200),
                new("other", "Other", 5800),
            ],
            _ =>
            [
                new("organic", "Organic search", 41600),
                new("direct", "Direct", 24800),
                new("paid", "Paid search", 19100),
                new("social", "Social", 9900),
                new("referral", "Referral", 3100),
                new("other", "Other", 1500),
            ],
        };

        var switcher = new Div
        {
            Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted/60 p-0.5 self-start",
            Children =
            [
                RangeBtn("7d", "7 days", range),
                RangeBtn("30d", "30 days", range),
                RangeBtn("90d", "90 days", range),
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                switcher,
                new SplitBar
                {
                    Title = "Traffic by source",
                    Description = "Sessions on northwind.shop",
                    Unit = "sessions",
                    Segments = segments,
                },
            ],
        };
    }

    private UIButton RangeBtn(string key, string label, string active)
    {
        bool on = string.Equals(key, active, StringComparison.Ordinal);
        var btn = new UIButton(label)
        {
            Class = on
                ? "h-6 rounded-pill border-0 bg-surface px-2.5 text-xs font-medium text-foreground shadow-resting cursor-pointer"
                : "h-6 rounded-pill border-0 bg-transparent px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _range.Value = key,
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}

internal sealed partial class Pro_SunburstCloudSpendDemo : Component
{
    private readonly State<string> _month = new("sep");
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        string month = _month.Value;
        bool isSep = month == "sep";
        double mult = isSep ? 1.0 : 0.88;

        SunburstNode[] tree =
        [
            new("platform", "Platform", 0, Children:
            [
                new("platform/compute", "Compute", 0, Children:
                [
                    new("api-cluster", "api-cluster", Math.Round(18910 * mult)),
                    new("batch-workers", "batch-workers", Math.Round(8160 * (isSep ? 1.0 : 1.12))),
                    new("edge-cache", "edge-cache", Math.Round(4310 * mult)),
                ]),
                new("platform/storage", "Storage", 0, Children:
                [
                    new("object-store", "object-store", Math.Round(6480 * mult)),
                    new("backups", "backups", Math.Round(2190 * mult)),
                ]),
                new("platform/network", "Network", 0, Children:
                [
                    new("load-balancers", "load-balancers", Math.Round(3340 * mult)),
                    new("egress", "egress", Math.Round(6420 * (isSep ? 1.0 : 0.78))),
                ]),
            ]),
            new("data", "Data", 0, Children:
            [
                new("data/warehouse", "Warehouse", 0, Children:
                [
                    new("analytics-wh", "analytics-wh", Math.Round(23890 * mult)),
                    new("etl-jobs", "etl-jobs", Math.Round(7130 * mult)),
                ]),
                new("data/streaming", "Streaming", 0, Children:
                [
                    new("event-bus", "event-bus", Math.Round(6870 * mult)),
                    new("connectors", "connectors", Math.Round(3040 * mult)),
                ]),
                new("data/lake", "Lake", 0, Children:
                [
                    new("raw-zone", "raw-zone", Math.Round(5380 * mult)),
                    new("curated-zone", "curated-zone", Math.Round(3750 * mult)),
                ]),
            ]),
            new("ml", "ML", 0, Children:
            [
                new("ml/training", "Training", 0, Children:
                [
                    new("gpu-train", "gpu-train", Math.Round(38920 * (isSep ? 1.0 : 0.72))),
                    new("experiments", "experiments", Math.Round(6870 * mult)),
                ]),
                new("ml/inference", "Inference", 0, Children:
                [
                    new("model-serving", "model-serving", Math.Round(12050 * mult)),
                    new("embeddings", "embeddings", Math.Round(3980 * mult)),
                ]),
            ]),
            new("product", "Product", 0, Children:
            [
                new("product/web", "Web", 0, Children:
                [
                    new("web-app", "web-app", Math.Round(6260 * mult)),
                    new("previews", "previews", Math.Round(1180 * mult)),
                ]),
                new("product/mobile", "Mobile", 0, Children:
                [
                    new("push-service", "push-service", Math.Round(1260 * mult)),
                    new("api-gateway", "api-gateway", Math.Round(4010 * mult)),
                ]),
                new("product/search", "Search", 0, Children:
                [
                    new("search-index", "search-index", Math.Round(4890 * mult)),
                ]),
            ]),
            new("security", "Security", 0, Children:
            [
                new("security/logging", "Logging", 0, Children:
                [
                    new("siem-logs", "siem-logs", Math.Round(5620 * mult)),
                    new("audit", "audit", Math.Round(1140 * mult)),
                ]),
                new("security/scanning", "Scanning", 0, Children:
                [
                    new("code-scan", "code-scan", Math.Round(1720 * mult)),
                    new("secrets", "secrets", Math.Round(430 * mult)),
                ]),
            ]),
        ];

        var switcher = new Div
        {
            Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted/60 p-0.5 self-start",
            Children =
            [
                MonthBtn("aug", "Aug", month),
                MonthBtn("sep", "Sep", month),
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                switcher,
                new SunburstChart
                {
                    Title = "Cloud spend",
                    Description = isSep ? "September 2026" : "August 2026",
                    RootLabel = "All teams",
                    Depth = 3,
                    FormatValue = v => "$" + ArcFormatting.Compact(v),
                    Items = tree,
                    OnNodeClick = n => Toasts?.Show(n.Label, "Focused hierarchy branch.", ToastTone.Info, 1600),
                },
            ],
        };
    }

    private UIButton MonthBtn(string key, string label, string active)
    {
        bool on = key == active;
        var btn = new UIButton(label)
        {
            Class = on
                ? "h-6 rounded-pill border-0 bg-surface px-2.5 text-xs font-medium text-foreground shadow-resting cursor-pointer"
                : "h-6 rounded-pill border-0 bg-transparent px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _month.Value = key,
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}

internal sealed partial class Pro_SankeySignupDemo : Component
{
    private readonly State<string> _quarter = new("q3");
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        string q = _quarter.Value;
        bool isQ3 = q == "q3";

        SankeyNode[] nodes =
        [
            new("organic", "Organic", 0),
            new("paid", "Paid", 0),
            new("referral", "Referral", 0),
            new("activated", "Activated", 1),
            new("inactive", "Not activated", 1),
            new("free", "Free", 2),
            new("pro", "Pro", 2),
        ];

        SankeyLink[] links = isQ3
            ?
            [
                new("organic", "activated", 3380),
                new("organic", "inactive", 1820),
                new("paid", "activated", 1990),
                new("paid", "inactive", 1910),
                new("referral", "activated", 1560),
                new("referral", "inactive", 540),
                new("activated", "free", 4720),
                new("activated", "pro", 2210),
            ]
            :
            [
                new("organic", "activated", 2640),
                new("organic", "inactive", 1960),
                new("paid", "activated", 2480),
                new("paid", "inactive", 2120),
                new("referral", "activated", 980),
                new("referral", "inactive", 420),
                new("activated", "free", 4490),
                new("activated", "pro", 1610),
            ];

        var switcher = new Div
        {
            Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted/60 p-0.5 self-start",
            Children =
            [
                QBtn("q2", "Q2", q),
                QBtn("q3", "Q3", q),
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                switcher,
                new SankeyFlow
                {
                    Title = "Signup journey",
                    Description = isQ3 ? "11,200 signups, Jul to Sep 2026" : "10,600 signups, Apr to Jun 2026",
                    Columns = ["Source", "Activation", "Plan"],
                    Unit = "people",
                    TotalLabel = "signups",
                    Nodes = nodes,
                    Links = links,
                    OnNodeClick = n => Toasts?.Show(n.Label, "Column " + n.Column, ToastTone.Info, 1600),
                },
            ],
        };
    }

    private UIButton QBtn(string key, string label, string active)
    {
        bool on = key == active;
        var btn = new UIButton(label)
        {
            Class = on
                ? "h-6 rounded-pill border-0 bg-surface px-2.5 text-xs font-medium text-foreground shadow-resting cursor-pointer"
                : "h-6 rounded-pill border-0 bg-transparent px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _quarter.Value = key,
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}

internal sealed partial class Pro_RadarOfficeDemo : Component
{
    private readonly State<string> _rival = new("berlin");

    protected override Node Build()
    {
        string rival = _rival.Value;
        var lisbon = new RadarSeries("lisbon", "Lisbon", [64, 78, 71, 88, 86, 66]);
        var rivalSeries = rival switch
        {
            "toronto" => new RadarSeries("rival", "Toronto", [91, 52, 74, 62, 82, 70]),
            "austin" => new RadarSeries("rival", "Austin", [88, 66, 44, 58, 79, 92]),
            _ => new RadarSeries("rival", "Berlin", [86, 58, 92, 80, 78, 46]),
        };

        var switcher = new Div
        {
            Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted/60 p-0.5 self-start",
            Children =
            [
                CityBtn("berlin", "Berlin", rival),
                CityBtn("toronto", "Toronto", rival),
                CityBtn("austin", "Austin", rival),
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                switcher,
                new RadarChart
                {
                    Title = "Lisbon compared with " + rivalSeries.Label,
                    Description = "Second office shortlist, scored out of 100",
                    Axes = ["Talent pool", "Affordability", "Transit", "Time zone fit", "Quality of life", "Tax climate"],
                    MaxValue = 100,
                    Series = [lisbon, rivalSeries],
                },
            ],
        };
    }

    private UIButton CityBtn(string key, string label, string active)
    {
        bool on = key == active;
        var btn = new UIButton(label)
        {
            Class = on
                ? "h-6 rounded-pill border-0 bg-surface px-2.5 text-xs font-medium text-foreground shadow-resting cursor-pointer"
                : "h-6 rounded-pill border-0 bg-transparent px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _rival.Value = key,
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}
