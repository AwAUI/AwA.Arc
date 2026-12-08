using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using AwA.Arc.A2UI;
using AwA.Arc.Audio;
using AwA.Arc.DataGrid;
using AwA.Arc.Dock;
using AwA.Arc.Graphics3D;
using AwA.Arc.Pdf;
using AwA.Arc.Ribbon;
using AwA.Arc.RichTextEditor;
using AwA.Arc.Terminal;
using AwA.Arc.Video;
using AwA.Arc.Workflow;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcDataGrid = AwA.Arc.DataGrid.DataGrid;
using ArcRibbon = AwA.Arc.Ribbon.Ribbon;
using ArcRichTextEditor = AwA.Arc.RichTextEditor.RichTextEditor;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterApplications(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. AwA.Arc.Dock — DockLayout
        map["dock-layout"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive IDE Workspace",
                    "Full docking workspace with split containers, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout serialization.",
                    toasts => new DockLayoutGalleryDemo { Toasts = toasts },
                    """
                    var explorer = new DockPane("explorer", "Explorer", () => new Text("Project tree")) { PreferredEdge = DockEdge.Left };
                    var mainDoc = new DockPane("doc-main", "Program.cs", () => new Text("Console.WriteLine();")) { IsDirty = true };
                    var output = new DockPane("output", "Output", () => new Text("Build succeeded.")) { PreferredEdge = DockEdge.Bottom };

                    var ws = new DockWorkspace
                    {
                        Root = new DockSplit(DockOrientation.Horizontal,
                            new DockGroup(DockGroupKind.Tool, explorer),
                            new DockSplit(DockOrientation.Vertical,
                                new DockDocumentArea(new DockGroup(DockGroupKind.Document, mainDoc)),
                                new DockGroup(DockGroupKind.Tool, output))),
                    };
                    new DockLayout { Workspace = ws, Class = "w-full h-[480px]" };
                    """,
                    IsHero: true),
            ],
            [
                new("Workspace", "DockWorkspace?", "null", "Root docking model owning splits, groups, floats, auto-hide strips and MRU stack."),
                new("OpenPaneSwitcher()", "void", "—", "Opens the Ctrl+Tab MRU pane switcher overlay."),
                new("DockLayoutSerializer.Serialize", "string", "—", "AOT-safe JSON snapshot of splits, weights, floats and auto-hide entries."),
                new("DockLayoutLoader.TryLoad", "bool", "—", "Restores a serialized workspace using a pane factory callback."),
            ]);

        // 2. AwA.Arc.Ribbon — Ribbon
        map["ribbon"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Responsive Command Ribbon",
                    "Office-style command ribbon with Quick Access Toolbar, contextual Table Tools tab, progressive collapse priorities and minimized mode.",
                    toasts => new RibbonGalleryDemo { Toasts = toasts },
                    """
                    new Ribbon
                    {
                        Tabs = tabs,
                        ApplicationButtonLabel = "File",
                        DefaultPinnedCommandIds = ["paste", "copy"],
                        AvailableWidth = 820,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Tabs", "IReadOnlyList<RibbonTab>", "[]", "Standard and contextual tabs rendered in the tab strip."),
                new("ApplicationButtonLabel", "string?", "null", "Optional leading application menu button label (e.g. File)."),
                new("DefaultPinnedCommandIds", "IReadOnlyList<string>?", "null", "Command IDs pinned into the Quick Access Toolbar."),
                new("AvailableWidth", "double", "1024", "Viewport width driving RibbonResponsiveLayout collapse priorities."),
                new("IsMinimized", "bool", "false", "Collapses the command band down to the tab strip header."),
            ]);

        // 3. AwA.Arc.Workflow — WorkflowCanvas
        map["workflow-canvas"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Node-Graph Pipeline Editor",
                    "Interactive workflow canvas with typed input/output ports, Bézier/orthogonal edges, minimap, zoom controls, layered auto-layout and undo/redo history.",
                    toasts => new WorkflowGalleryDemo { Toasts = toasts },
                    """
                    var canvas = new WorkflowCanvas
                    {
                        Graph = graph,
                        GridStyle = WorkflowGridStyle.Dots,
                        EdgeStyle = WorkflowEdgeStyle.Bezier,
                    };
                    canvas.Overlay =
                    [
                        new WorkflowZoomControls { Target = canvas },
                        new WorkflowMinimap { Target = canvas },
                    ];
                    """,
                    IsHero: true),
            ],
            [
                new("Graph", "WorkflowGraph?", "null", "Mutable graph model with typed ports, cycle checks, clipboard and transaction history."),
                new("GridStyle", "WorkflowGridStyle", "Dots", "Background grid pattern: Dots, Lines or None."),
                new("EdgeStyle", "WorkflowEdgeStyle", "Bezier", "Edge path routing style: Bezier, Orthogonal or Straight."),
                new("WorkflowAutoLayout.Apply", "WorkflowAutoLayoutResult", "—", "Layered DAG layout supporting LeftToRight and TopToBottom."),
            ]);

        // 4. AwA.Arc.RichTextEditor — RichTextEditor
        map["rich-text-editor"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Block Rich Text Editor",
                    "Structured rich text editor with formatting toolbar, syntax-highlighted code blocks, task checklists, tables and live Markdown/HTML export.",
                    toasts => new RichTextEditorGalleryDemo { Toasts = toasts },
                    """
                    new RichTextEditor
                    {
                        Markdown = "# Release Notes\n\nBuilt with **AwAUI** and *Arc* tokens.",
                        ShowToolbar = true,
                        ShowStatusBar = true,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Markdown", "string?", "null", "Initial or synced Markdown document converted via RichTextMarkdownConverter."),
                new("ShowToolbar", "bool", "true", "Shows the inline formatting and block-type toolbar."),
                new("ShowStatusBar", "bool", "true", "Displays word/character counts and active block status."),
                new("Engine", "RichTextEditorEngine", "—", "Underlying editing engine with undo/redo, find/replace, clipboard and table mutations."),
            ]);

        // 5. AwA.Arc.DataGrid — DataGrid (Spreadsheet edition)
        map["spreadsheet-grid"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Virtualized Spreadsheet DataGrid",
                    "High-density virtualized ledger with left/right pinned columns, top/bottom pinned summary rows, sorting, filtering, region grouping, totals and CSV/JSON/XLSX export.",
                    toasts => new SpreadsheetGridGalleryDemo { Toasts = toasts },
                    """
                    var store = new DataGridStore(columns, rows);
                    new AwA.Arc.DataGrid.DataGrid
                    {
                        Store = store,
                        Title = "Q4 Revenue Ledger",
                        ShowToolbar = true,
                        ShowTotals = true,
                        ShowStatusBar = true,
                        Height = 460f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Store", "DataGridStore?", "null", "Column/row data store with validation, undo/redo, TSV paste and fill-series."),
                new("ShowToolbar", "bool", "true", "Shows search, filter, grouping, density and export toolbar."),
                new("ShowTotals", "bool", "false", "Displays bottom aggregation footer (Sum/Avg/Min/Max/Count)."),
                new("Height", "float", "480", "Fixed viewport height enabling O(1) vertical row virtualization."),
            ]);

        // 6. AwA.Arc.A2UI — A2UISurfaceView
        map["a2ui-surface"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Agent-Driven Declarative Surface",
                    "Live A2UI v1.0 renderer evaluating JSONL surface updates, JSON Pointer two-way data bindings, Basic + Arc catalog components and outbound user actions.",
                    toasts => new A2UIGalleryDemo { Toasts = toasts },
                    """
                    var renderer = new A2UIRenderer(new A2UIRendererOptions
                    {
                        Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
                    });
                    renderer.ProcessJsonl(stream);
                    new A2UISurfaceView { Renderer = renderer, SurfaceId = "dash" };
                    """,
                    IsHero: true),
            ],
            [
                new("Renderer", "A2UIRenderer?", "null", "Protocol state machine processing createSurface, updateDataModel and updateComponents."),
                new("SurfaceId", "string?", "null", "Target surface identifier to mount."),
                new("ShowErrorPlaceholders", "bool", "false", "Renders diagnostic error strips for unknown or invalid components."),
            ]);

        // 7. AwA.Arc.Terminal — TerminalView
        map["terminal-view"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "VT100 / xterm Terminal Emulator",
                    "Managed virtual terminal supporting TrueColor SGR, curly underlines, OSC 8 hyperlinks, CJK wide glyphs, alternate screen, scrollback search and row-cache painting.",
                    toasts => new TerminalGalleryDemo { Toasts = toasts },
                    """
                    var vt = new ManagedVtBackend(columns: 72, rows: 16);
                    vt.Feed("\x1b]2;AwA Terminal\x07\x1b[32mPASS\x1b[0m Ready\r\n");
                    new TerminalView { Backend = vt, ShowHeader = true, Width = 720f, Height = 320f };
                    """,
                    IsHero: true),
            ],
            [
                new("Backend", "ITerminalBackend?", "null", "Terminal engine (e.g. ManagedVtBackend or PTY bridge)."),
                new("ShowHeader", "bool", "false", "Displays the OSC 2 terminal title bar and status chrome."),
                new("OnData", "Action<byte[]>?", "null", "Callback receiving encoded VT keystrokes and committed IME text."),
                new("RowCache", "TerminalRowCache", "—", "Per-row dirty-check cache minimizing software/GPU repaints."),
            ]);

        // 8. AwA.Arc.Pdf — PdfViewer
        map["pdf-viewer"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive PDF Document Viewer",
                    "Multi-page PDF viewer with thumbnails & outline sidebar, full-document search highlights, zoom/rotation controls and safe link policy.",
                    toasts => new PdfViewerGalleryDemo { Toasts = toasts },
                    """
                    var doc = new SimulatedPdfDocument(pageCount: 6);
                    new PdfViewer
                    {
                        Document = doc,
                        ShowToolbar = true,
                        ShowSidebar = true,
                        Width = 760f,
                        Height = 520f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Document", "PdfDocument?", "null", "Opened PDF document instance (SimulatedPdfDocument or native PDFium backend)."),
                new("ShowToolbar", "bool", "true", "Displays page navigation, zoom, rotation and search toolbar."),
                new("ShowSidebar", "bool", "true", "Displays collapsible Thumbnails / Outline navigation pane."),
                new("OnExternalLinkClick", "Action<Uri>?", "null", "Invoked when a safe-scheme external URI link is activated."),
            ]);

        // 9. AwA.Arc.Audio — AudioPlayer
        map["audio-player"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Synthesized PCM / WAV Audio Player",
                    "Audio player control preloaded with in-memory synthesized WAV tones, featuring play/pause, timeline scrubbing, mute/volume control and track switching.",
                    toasts => new AudioPlayerGalleryDemo { Toasts = toasts },
                    """
                    byte[] wav = WavFile.Encode(samples, sampleRate: 16000, channels: 1);
                    new AudioPlayer
                    {
                        Source = AudioSource.FromBytes(wav),
                        Title = "Arc Synth Pad",
                        Subtitle = "440 Hz PCM WAV",
                        Width = 520f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Source", "AudioSource?", "null", "Audio source loaded from memory bytes, stream or URI."),
                new("Title", "string?", "null", "Primary track title shown in the player header."),
                new("Subtitle", "string?", "null", "Secondary metadata line (codec, artist, sample rate)."),
                new("ActivePlayer", "IAudioPlayer", "—", "Underlying playback controller exposing Play, Pause, Seek and Volume."),
            ]);

        // 10. AwA.Arc.Video — VideoPlayer
        map["video-player"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Video Player with Captions & Chapters",
                    "Video surface and transport bar backed by SimulatedVideoBackend with live WebVTT captions, SRT chapter tracks, speed selector and chapter jumping.",
                    toasts => new VideoPlayerGalleryDemo { Toasts = toasts },
                    """
                    new VideoPlayer
                    {
                        Player = videoPlayer,
                        TextTracks = [captionTrack, chapterTrack],
                        Width = 640f,
                        Height = 360f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Player", "IVideoPlayer?", "null", "External video playback backend; auto-creates one when omitted."),
                new("Source", "VideoSource?", "null", "Video media source loaded automatically when set."),
                new("TextTracks", "IReadOnlyList<VideoTextTrack>?", "null", "WebVTT/SRT captions, subtitles and chapter tracks."),
                new("Stretch", "VideoStretchMode", "Contain", "Aspect ratio fitting mode inside the video surface."),
            ]);

        // 11. AwA.Arc.Graphics3D — ModelViewer & SoftwareRenderer3D
        map["graphics-3d"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive 3D PBR ModelViewer",
                    "Real-time software PBR 3D viewport with OrbitControls, studio lighting presets, wireframe inspection, raycaster mesh picking and glTF/GLB support.",
                    toasts => new Graphics3DGalleryDemo { Toasts = toasts },
                    """
                    new ModelViewer
                    {
                        Model = sceneGroup,
                        DefaultPreset = ModelViewerEnvironmentPreset.Studio,
                        Width = 680f,
                        Height = 380f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Model", "Object3D?", "null", "Procedural or loaded 3D object hierarchy to frame and render."),
                new("GltfBytes", "ReadOnlyMemory<byte>", "Empty", "Binary .glb / glTF 2.0 payload parsed via GltfLoader."),
                new("DefaultPreset", "ModelViewerEnvironmentPreset", "Studio", "Environment lighting preset: Studio, Sunset, Neutral or Night."),
                new("OnPick", "Action<RayHit?>?", "null", "Invoked when clicking a mesh via Raycaster."),
            ]);
    }
}

internal sealed partial class DockLayoutGalleryDemo : Component
{
    private readonly DockWorkspace _workspace = CreateWorkspace();
    private readonly State<int> _rev = new(0);
    private readonly State<string> _status = new("Ready — 6 panes docked across 4 groups.");
    private DockLayout? _layout;

    public ToastStore? Toasts { get; set; }

    private static DockWorkspace CreateWorkspace()
    {
        var explorer = new DockPane("explorer", "Explorer", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 text-xs text-secondary",
            Children =
            [
                new UIText("src/AwA.Arc.Dock/") { Class = "font-medium text-foreground" },
                new UIText("  DockLayout.cs"),
                new UIText("  DockWorkspace.cs"),
                new UIText("  DockLayoutSerializer.cs"),
            ],
        }) { PreferredEdge = DockEdge.Left };

        var outline = new DockPane("outline", "Outline", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 text-xs text-secondary",
            Children = [new UIText("DockWorkspace (18 members)"), new UIText("DockSplit (6 members)")],
        }) { PreferredEdge = DockEdge.Left };

        var mainDoc = new DockPane("doc-main", "Program.cs", () => new Div
        {
            Class = "p-4 font-mono text-xs text-foreground leading-relaxed",
            Children = [new UIText("var app = new ArcGalleryApp();\napp.RunDesktop();")],
        }) { IsDirty = true };

        var readmeDoc = new DockPane("doc-readme", "README.md", () => new Div
        {
            Class = "p-4 text-xs text-secondary leading-relaxed",
            Children = [new UIText("AwA.Arc.Dock provides split panes, document areas, auto-hide strips and floating panels.")],
        });

        var output = new DockPane("output", "Output", () => new Div
        {
            Class = "p-3 font-mono text-xs text-secondary",
            Children = [new UIText("[build] 0 warnings, 0 errors — AwA.Arc.Dock ready.")],
        }) { PreferredEdge = DockEdge.Bottom };

        var props = new DockPane("props", "Properties", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 text-xs text-secondary",
            Children = [new UIText("Theme: Arc"), new UIText("DockMode: IDE"), new UIText("Schema: v1")],
        }) { PreferredEdge = DockEdge.Right };

        var leftGroup = new DockGroup(DockGroupKind.Tool, explorer, outline);
        var docGroup = new DockGroup(DockGroupKind.Document, mainDoc, readmeDoc);
        var docArea = new DockDocumentArea(docGroup);
        var bottomGroup = new DockGroup(DockGroupKind.Tool, output);
        var rightGroup = new DockGroup(DockGroupKind.Tool, props);

        var centerSplit = new DockSplit(DockOrientation.Vertical, docArea, bottomGroup);
        centerSplit.SetWeight(0, 0.70);
        centerSplit.SetWeight(1, 0.30);
        var rootSplit = new DockSplit(DockOrientation.Horizontal, leftGroup, centerSplit, rightGroup);
        rootSplit.SetWeight(0, 0.24);
        rootSplit.SetWeight(1, 0.54);
        rootSplit.SetWeight(2, 0.22);

        var ws = new DockWorkspace { Root = rootSplit };
        ws.ActivatePane("doc-main");
        return ws;
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        _layout = new DockLayout
        {
            Workspace = _workspace,
            Class = "w-full h-[420px]",
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                var p = _workspace.FindPane("props");
                                if (p is { State: DockPaneState.AutoHidden })
                                {
                                    _workspace.PinPane("props");
                                    _status.Value = "Pinned Properties pane back into layout.";
                                }
                                else if (p is not null)
                                {
                                    _workspace.AutoHidePane("props", DockEdge.Right);
                                    _status.Value = "Auto-hid Properties pane to right edge strip.";
                                }
                                _rev.Value++;
                            },
                            Children = [new UIText("Toggle auto-hide Properties")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                if (_workspace.Floats.Count > 0)
                                {
                                    _workspace.RedockFloat(_workspace.Floats[0].Id);
                                    _status.Value = "Re-docked floating pane.";
                                }
                                else
                                {
                                    _workspace.FloatPane("output", 60, 70, 320, 180);
                                    _status.Value = "Floated Output pane as draggable overlay.";
                                }
                                _rev.Value++;
                            },
                            Children = [new UIText("Toggle float Output")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                if (_workspace.IsMaximized)
                                {
                                    _workspace.RestoreMaximized();
                                    _status.Value = "Restored split workspace.";
                                }
                                else
                                {
                                    _workspace.MaximizePane("doc-main");
                                    _status.Value = "Maximized Program.cs document pane.";
                                }
                                _rev.Value++;
                            },
                            Children = [new UIText(_workspace.IsMaximized ? "Restore split" : "Maximize editor")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Ghost,
                            OnClick = _ =>
                            {
                                string json = DockLayoutSerializer.Serialize(_workspace);
                                _status.Value = $"Serialized layout JSON ({json.Length} chars, schema v{DockLayoutSerializer.CurrentSchemaVersion}).";
                                Toasts?.Show(new ToastOptions { Title = "Dock layout serialized", Description = $"{json.Length} bytes AOT JSON", Tone = ToastTone.Success });
                            },
                            Children = [new UIText("Serialize JSON")],
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-hidden rounded-[14px] border border-border bg-surface",
                    Children = [_layout],
                },
                new UIText(_status.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class RibbonGalleryDemo : Component
{
    private readonly State<double> _width = new(780);
    private readonly State<bool> _minimized = new(false);
    private readonly State<string> _lastCmd = new("Click any ribbon command or switch viewport width.");

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        RibbonCommandItem Cmd(string id, string label, AwAUI.Svg.SvgDocument icon, RibbonItemSize size, RibbonCommandKind kind = RibbonCommandKind.Button) => new()
        {
            Id = id,
            Label = label,
            Icon = icon,
            Size = size,
            Kind = kind,
            OnClick = () =>
            {
                _lastCmd.Value = $"Invoked command: {label} ({id})";
                Toasts?.Show(new ToastOptions { Title = label, Description = $"Ribbon command '{id}' executed.", DurationMs = 1800 });
            },
        };

        var tabs = new List<RibbonTab>
        {
            new()
            {
                Id = "home",
                Header = "Home",
                Groups =
                [
                    new RibbonGroup
                    {
                        Id = "clipboard",
                        Header = "Clipboard",
                        Icon = ArcIcons.Copy,
                        CollapsePriority = 1,
                        Items =
                        [
                            Cmd("paste", "Paste", ArcIcons.File, RibbonItemSize.Large, RibbonCommandKind.Split),
                            Cmd("cut", "Cut", ArcIcons.Trash2, RibbonItemSize.Medium),
                            Cmd("copy", "Copy", ArcIcons.Copy, RibbonItemSize.Medium),
                            Cmd("format", "Format", ArcIcons.Sparkles, RibbonItemSize.Medium),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "font",
                        Header = "Font",
                        Icon = ArcIcons.Bold,
                        CollapsePriority = 2,
                        Items =
                        [
                            Cmd("bold", "Bold", ArcIcons.Bold, RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                            Cmd("italic", "Italic", ArcIcons.Italic, RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                            RibbonCommandItem.Separator("sep-font"),
                            Cmd("color", "Color", ArcIcons.Palette, RibbonItemSize.Medium, RibbonCommandKind.DropDown),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "styles",
                        Header = "Styles",
                        Icon = ArcIcons.BookOpen,
                        CollapsePriority = 5,
                        Items =
                        [
                            Cmd("h1", "Heading 1", ArcIcons.FileText, RibbonItemSize.Large),
                            Cmd("h2", "Heading 2", ArcIcons.FileText, RibbonItemSize.Large),
                            Cmd("normal", "Normal", ArcIcons.File, RibbonItemSize.Large),
                        ],
                    },
                ],
            },
            new()
            {
                Id = "insert",
                Header = "Insert",
                Groups =
                [
                    new RibbonGroup
                    {
                        Id = "tables",
                        Header = "Tables",
                        Icon = ArcIcons.Database,
                        Items = [Cmd("table", "Insert Table", ArcIcons.Table, RibbonItemSize.Large)],
                    },
                    new RibbonGroup
                    {
                        Id = "media",
                        Header = "Media",
                        Icon = ArcIcons.Image,
                        Items = [Cmd("image", "Picture", ArcIcons.Image, RibbonItemSize.Large)],
                    },
                ],
            },
            new()
            {
                Id = "design",
                Header = "Table Design",
                ContextualGroup = "Table Tools",
                ContextualAccent = "#2563eb",
                Groups =
                [
                    new RibbonGroup
                    {
                        Id = "table-style",
                        Header = "Table Options",
                        Icon = ArcIcons.Box,
                        Items = [Cmd("header-row", "Header Row", ArcIcons.Check, RibbonItemSize.Medium, RibbonCommandKind.Toggle)],
                    },
                ],
            },
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options = [new("780", "Wide (780px)"), new("520", "Compact (520px)"), new("340", "Collapsed (340px)")],
                            Value = ((int)_width.Value).ToString(CultureInfo.InvariantCulture),
                            ValueChanged = v => _width.Value = double.Parse(v, CultureInfo.InvariantCulture),
                        },
                        new Switch
                        {
                            Checked = _minimized.Value,
                            CheckedChanged = v => _minimized.Value = v,
                            Label = "Minimized",
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-x-auto rounded-[14px] border border-border bg-surface p-2",
                    Children =
                    [
                        new ArcRibbon
                        {
                            Tabs = tabs,
                            ApplicationButtonLabel = "File",
                            DefaultPinnedCommandIds = ["paste", "copy"],
                            AvailableWidth = _width.Value,
                            IsMinimized = _minimized.Value,
                        },
                    ],
                },
                new UIText(_lastCmd.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class WorkflowGalleryDemo : Component
{
    private readonly WorkflowGraph _graph = CreatePipeline();
    private readonly State<WorkflowEdgeStyle> _edgeStyle = new(WorkflowEdgeStyle.Bezier);
    private readonly State<WorkflowGridStyle> _gridStyle = new(WorkflowGridStyle.Dots);
    private readonly State<int> _rev = new(0);
    private readonly State<string> _status = new("4 nodes, 3 typed connections — drag nodes or run Auto-Layout.");

    public ToastStore? Toasts { get; set; }

    private static WorkflowGraph CreatePipeline()
    {
        var graph = new WorkflowGraph();
        graph.AddNode(new WorkflowNode
        {
            Id = "trigger",
            Title = "Webhook Trigger",
            Category = "Input",
            X = 30,
            Y = 120,
            State = WorkflowNodeState.Succeeded,
            Ports = [new WorkflowPort { Id = "out", Label = "Payload", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "json" }],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "parse",
            Title = "Parse & Validate",
            Category = "Transform",
            X = 280,
            Y = 90,
            State = WorkflowNodeState.Running,
            Ports =
            [
                new WorkflowPort { Id = "in", Label = "In", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "json" },
                new WorkflowPort { Id = "ok", Label = "Valid", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "record" },
                new WorkflowPort { Id = "err", Label = "Error", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "error" },
            ],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "notify",
            Title = "Send Slack Alert",
            Category = "Action",
            X = 540,
            Y = 40,
            State = WorkflowNodeState.Idle,
            Ports = [new WorkflowPort { Id = "in", Label = "In", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "record" }],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "dlq",
            Title = "Dead-Letter Queue",
            Category = "Fallback",
            X = 540,
            Y = 200,
            State = WorkflowNodeState.Idle,
            Ports = [new WorkflowPort { Id = "in", Label = "Error", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "error" }],
        });
        graph.Connect("trigger", "parse", "out", "in");
        graph.Connect("parse", "notify", "ok", "in");
        graph.Connect("parse", "dlq", "err", "in");
        return graph;
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        var canvas = new WorkflowCanvas
        {
            Graph = _graph,
            GridStyle = _gridStyle.Value,
            EdgeStyle = _edgeStyle.Value,
            Class = "w-full h-full",
        };
        canvas.Overlay =
        [
            new Div { Class = "absolute bottom-3 left-3", Children = [new WorkflowZoomControls { Target = canvas }] },
            new Div { Class = "absolute bottom-3 right-3", Children = [new WorkflowMinimap { Target = canvas }] },
        ];

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                var res = WorkflowAutoLayout.Apply(_graph, new WorkflowAutoLayoutOptions
                                {
                                    Direction = WorkflowLayoutDirection.LeftToRight,
                                    SnapToGrid = true,
                                });
                                _status.Value = $"Applied Left-to-Right layout ({res.RankCount} ranks).";
                                _rev.Value++;
                            },
                            Children = [new UIText("Auto-layout L→R")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                var res = WorkflowAutoLayout.Apply(_graph, new WorkflowAutoLayoutOptions
                                {
                                    Direction = WorkflowLayoutDirection.TopToBottom,
                                    SnapToGrid = true,
                                });
                                _status.Value = $"Applied Top-to-Bottom layout ({res.RankCount} ranks).";
                                _rev.Value++;
                            },
                            Children = [new UIText("Auto-layout T→B")],
                        },
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options = [new("Bezier", "Bezier"), new("Orthogonal", "Orthogonal"), new("Straight", "Straight")],
                            Value = _edgeStyle.Value.ToString(),
                            ValueChanged = v => _edgeStyle.Value = Enum.Parse<WorkflowEdgeStyle>(v),
                        },
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options = [new("Dots", "Dots"), new("Lines", "Grid"), new("None", "Plain")],
                            Value = _gridStyle.Value.ToString(),
                            ValueChanged = v => _gridStyle.Value = Enum.Parse<WorkflowGridStyle>(v),
                        },
                    ],
                },
                new Div
                {
                    Class = "relative h-[400px] w-full overflow-hidden rounded-[14px] border border-border bg-surface",
                    Children = [canvas],
                },
                new UIText(_status.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class RichTextEditorGalleryDemo : Component
{
    private const string SampleMarkdown =
        "# AwA.Arc Architecture Notes\n\n" +
        "Build rich documents with **bold**, *italic*, `inline code`, and [AwAUI docs](https://awaui.com).\n\n" +
        "- [x] Block-based immutable document model\n" +
        "- [x] Monarch syntax highlighting for code blocks\n" +
        "- [ ] Export to HTML & Markdown\n\n" +
        "```csharp\npublic static int Fibonacci(int n) => n <= 1 ? n : Fibonacci(n - 1) + Fibonacci(n - 2);\n```\n\n" +
        "| Package | Role | Status |\n" +
        "| --- | --- | --- |\n" +
        "| AwA.Arc.RichTextEditor | Block Editor | Ready |\n" +
        "| AwA.Arc.DataGrid | Virtual Grid | Ready |\n";

    private readonly State<string> _exportMode = new("none");
    private readonly State<string> _exported = new("");
    private ArcRichTextEditor? _editor;

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        _editor ??= new ArcRichTextEditor
        {
            Markdown = SampleMarkdown,
            ShowToolbar = true,
            ShowStatusBar = true,
        };

        var children = new NodeList
        {
            new Div
            {
                Class = "flex flex-wrap items-center gap-2",
                Children =
                [
                    new ArcButton
                    {
                        Size = ControlSize.Small,
                        Variant = ButtonVariant.Secondary,
                        OnClick = _ =>
                        {
                            _exported.Value = RichTextMarkdownConverter.ToMarkdown(_editor.Engine.Document);
                            _exportMode.Value = "markdown";
                            Toasts?.Show(new ToastOptions { Title = "Exported Markdown", Tone = ToastTone.Success, DurationMs = 1800 });
                        },
                        Children = [new UIText("Preview Markdown export")],
                    },
                    new ArcButton
                    {
                        Size = ControlSize.Small,
                        Variant = ButtonVariant.Secondary,
                        OnClick = _ =>
                        {
                            _exported.Value = RichTextHtmlConverter.ToHtml(_editor.Engine.Document);
                            _exportMode.Value = "html";
                            Toasts?.Show(new ToastOptions { Title = "Exported HTML", Tone = ToastTone.Success, DurationMs = 1800 });
                        },
                        Children = [new UIText("Preview HTML export")],
                    },
                ],
            },
            _editor,
        };

        if (_exportMode.Value != "none" && !string.IsNullOrEmpty(_exported.Value))
        {
            children.Add(new CodeBlock
            {
                FileName = _exportMode.Value == "html" ? "export.html" : "export.md",
                Language = _exportMode.Value,
                Code = _exported.Value,
            });
        }

        return new Div { Class = "flex w-full flex-col gap-3", Children = children };
    }
}

internal sealed partial class SpreadsheetGridGalleryDemo : Component
{
    private readonly DataGridStore _store = CreateLedgerStore();
    private readonly State<string> _exportSummary = new("150 virtualized rows · Pinned Name (left) & Status (right) · Pinned Top/Bottom summary rows.");

    public ToastStore? Toasts { get; set; }

    private static DataGridStore CreateLedgerStore()
    {
        var cols = new List<DataGridColumn>
        {
            new("name", "Account", DataGridColumnType.Text) { PinSide = DataGridPinSide.Left, Width = 150 },
            new("region", "Region", DataGridColumnType.Select)
            {
                Width = 100,
                SelectOptions = ["NA", "EMEA", "APAC"],
            },
            new("revenue", "Revenue", DataGridColumnType.Currency)
            {
                Width = 120,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Sum,
                Validator = v => v is decimal d && d < 0 ? DataGridValidationResult.Error("Must be >= 0") : DataGridValidationResult.Ok,
            },
            new("growth", "Growth", DataGridColumnType.Percent)
            {
                Width = 100,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Avg,
            },
            new("status", "Status", DataGridColumnType.Badge) { PinSide = DataGridPinSide.Right, Width = 100 },
        };

        string[] regions = ["NA", "EMEA", "APAC"];
        string[] statuses = ["Active", "Pending", "Closed"];
        var rows = new List<DataGridRow>(150);
        for (int i = 0; i < 150; i++)
        {
            rows.Add(new DataGridRow($"r-{i}", new Dictionary<string, object?>
            {
                ["name"] = $"Account {i + 1:D3}",
                ["region"] = regions[i % regions.Length],
                ["revenue"] = (decimal)((i + 1) * 250),
                ["growth"] = (decimal)((i % 18 + 2) * 0.01),
                ["status"] = statuses[i % statuses.Length],
            })
            {
                PinSide = i == 0 ? DataGridRowPinSide.Top : (i == 149 ? DataGridRowPinSide.Bottom : DataGridRowPinSide.None),
            });
        }
        return new DataGridStore(cols, rows);
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                var view = DataGridView.Build(_store);
                                string csv = DataGridExporter.ExportToCsv(_store, view);
                                _exportSummary.Value = $"Exported CSV: {csv.Length:N0} chars across {view.FilteredRows.Count} rows.";
                                Toasts?.Show(new ToastOptions { Title = "CSV exported", Description = _exportSummary.Value, Tone = ToastTone.Success });
                            },
                            Children = [new UIText("Export CSV")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                var view = DataGridView.Build(_store);
                                byte[] xlsx = DataGridExporter.ExportToXlsx(_store, view);
                                _exportSummary.Value = $"Exported OOXML .xlsx workbook: {xlsx.Length:N0} bytes.";
                                Toasts?.Show(new ToastOptions { Title = "XLSX exported", Description = _exportSummary.Value, Tone = ToastTone.Success });
                            },
                            Children = [new UIText("Export XLSX")],
                        },
                    ],
                },
                new ArcDataGrid
                {
                    Store = _store,
                    Title = "Q4 Revenue Ledger",
                    ShowToolbar = true,
                    ShowTotals = true,
                    ShowStatusBar = true,
                    Height = 440f,
                },
                new UIText(_exportSummary.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class A2UIGalleryDemo : Component
{
    private readonly A2UIRenderer _renderer;
    private readonly State<int> _rev = new(0);
    private readonly State<string> _lastOutbound = new("Interact with the agent surface controls to dispatch A2UI outbound events.");
    private int _tick;

    public ToastStore? Toasts { get; set; }

    public A2UIGalleryDemo()
    {
        _renderer = new A2UIRenderer(new A2UIRendererOptions
        {
            Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
            ValidationMode = A2UIValidationMode.Lenient,
        });
        _renderer.Outbound += (_, e) =>
        {
            _lastOutbound.Value = $"Outbound: {e.Envelope.ToJsonString()}";
        };
        SeedSurface();
    }

    private void SeedSurface()
    {
        _renderer.Process($$$"""{"version":"1.0","createSurface":{"surfaceId":"dash","catalogId":"{{{A2UICatalogs.BasicCatalogId}}}"}}""");
        _renderer.Process("""
        {"version":"1.0","updateDataModel":{"surfaceId":"dash","value":{
          "score": 4,
          "enabled": true,
          "note": "Agent-synced forecast",
          "months": ["Jan","Feb","Mar","Apr"],
          "sales": [120, 185, 240, 310]
        }}}
        """);
        _renderer.Process(
            """
            {"version":"1.0","updateComponents":{"surfaceId":"dash","components":[
              {"id":"root","component":"Column","children":["arc_alert","row_top","arc_bar","card_controls","btn"]},
              {"id":"arc_alert","@catalogId":"__ARC__","component":"Alert","tone":"success","title":"A2UI v1.0 Surface Live","text":"Bound to Basic + Arc catalogs with JSON Pointer updates."},
              {"id":"row_top","component":"Row","children":["arc_metric","arc_md"]},
              {"id":"arc_metric","@catalogId":"__ARC__","component":"Metric","label":"Monthly Revenue","value":31240,"prefix":"$","change":"+18.4%"},
              {"id":"arc_md","@catalogId":"__ARC__","component":"Markdown","text":"### Agent Summary\nAll **4 regions** are ahead of target."},
              {"id":"arc_bar","@catalogId":"__ARC__","component":"BarChart","title":"Quarterly Growth","labels":{"@path":"/months"},"values":{"@path":"/sales"}},
              {"id":"card_controls","component":"Card","child":"ctrl_col"},
              {"id":"ctrl_col","component":"Column","children":["input","arc_switch","arc_rating"]},
              {"id":"input","component":"TextField","label":"Release Note","value":{"@path":"/note"}},
              {"id":"arc_switch","@catalogId":"__ARC__","component":"Switch","label":"Auto-scale workers","value":{"@path":"/enabled"}},
              {"id":"arc_rating","@catalogId":"__ARC__","component":"Rating","max":5,"value":{"@path":"/score"}},
              {"id":"btn_lbl","component":"Text","text":"Dispatch Agent Action"},
              {"id":"btn","component":"Button","variant":"primary","child":"btn_lbl","action":{"event":{"name":"approve_plan","context":{"note":{"@path":"/note"}}}}}
            ]}}
            """.Replace("__ARC__", A2UICatalogs.ArcCatalogId, StringComparison.Ordinal));
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _tick++;
                                int boost = _tick * 25;
                                _renderer.Process(
                                    string.Create(
                                        CultureInfo.InvariantCulture,
                                        $"{{\"version\":\"1.0\",\"updateDataModel\":{{\"surfaceId\":\"dash\",\"value\":{{\"score\":5,\"enabled\":true,\"note\":\"Stream update #{_tick}\",\"months\":[\"Jan\",\"Feb\",\"Mar\",\"Apr\"],\"sales\":[{120 + boost},{185 + boost},{240 + boost},{310 + boost}]}}}}}}"));
                                _rev.Value++;
                                Toasts?.Show(new ToastOptions { Title = "Pushed JSONL update", Description = $"Data model tick #{_tick}", Tone = ToastTone.Info, DurationMs = 1800 });
                            },
                            Children = [new UIText("Stream JSONL data update")],
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full rounded-[14px] border border-border bg-surface p-4",
                    Children =
                    [
                        new A2UISurfaceView
                        {
                            Renderer = _renderer,
                            SurfaceId = "dash",
                            ShowErrorPlaceholders = true,
                        },
                    ],
                },
                new UIText(_lastOutbound.Value) { Class = "font-mono text-xs text-muted break-all" },
            ],
        };
    }
}

internal sealed partial class TerminalGalleryDemo : Component
{
    private readonly ManagedVtBackend _vt = new(columns: 74, rows: 14, maxScrollback: 200);
    private readonly State<int> _rev = new(0);
    private readonly State<string> _lastInput = new("Use buttons below to feed ANSI/OSC/CJK sequences into the live VT backend.");

    public ToastStore? Toasts { get; set; }

    public TerminalGalleryDemo()
    {
        FeedWelcome();
    }

    private void FeedWelcome()
    {
        _vt.Feed("\x1b]2;AwA.Arc.Terminal — zsh\x07");
        _vt.Feed("\x1b[1;38;2;99;102;241m┌──────────────────────────────────────────────┐\x1b[0m\r\n");
        _vt.Feed("\x1b[1;38;2;99;102;241m│\x1b[0m \x1b[1mAwA.Arc.Terminal\x1b[0m · TrueColor + Box Drawing   \x1b[1;38;2;99;102;241m│\x1b[0m\r\n");
        _vt.Feed("\x1b[1;38;2;99;102;241m└──────────────────────────────────────────────┘\x1b[0m\r\n");
        _vt.Feed("\x1b]133;A\x07\x1b[32m➜\x1b[0m \x1b[36m~/AwA.Arc\x1b[0m dotnet test --filter GallerySmokeTests\r\n");
        _vt.Feed("  \x1b[1;32mPASS\x1b[0m  40 packages · 0 warnings · 0 errors · 中文宽字符对齐 OK\r\n");
        _vt.Feed("  Docs: \x1b]8;;https://awaui.com\x1b\\\x1b[4:3;38;2;56;189;248mhttps://awaui.com\x1b[0m\x1b]8;;\x1b\\\r\n");
    }

    protected override void OnUnmount()
    {
        _vt.Dispose();
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Feed("\x1b[33m$ git status -s\x1b[0m\r\n \x1b[32mM\x1b[0m samples/AwA.Arc.Gallery/Catalog/GalleryCatalog.cs\r\n");
                                _rev.Value++;
                            },
                            Children = [new UIText("Run git status")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Search("PASS");
                                _lastInput.Value = "Highlighted search matches for 'PASS'.";
                                _rev.Value++;
                            },
                            Children = [new UIText("Search 'PASS'")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Ghost,
                            OnClick = _ =>
                            {
                                _vt.Feed("\x1b[2J\x1b[H");
                                FeedWelcome();
                                _rev.Value++;
                            },
                            Children = [new UIText("Reset screen")],
                        },
                    ],
                },
                new TerminalView
                {
                    Backend = _vt,
                    ShowHeader = true,
                    Width = 720f,
                    Height = 310f,
                    OnData = bytes => _lastInput.Value = $"Key input ({bytes.Length} bytes): {Encoding.UTF8.GetString(bytes)}",
                },
                new UIText(_lastInput.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class PdfViewerGalleryDemo : Component
{
    private readonly SimulatedPdfDocument _document = new(pageCount: 6);
    private readonly State<string> _status = new("Loaded 6-page SimulatedPdfDocument with outline and links.");

    public ToastStore? Toasts { get; set; }

    protected override void OnUnmount()
    {
        _document.Dispose();
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-2.5",
            Children =
            [
                new PdfViewer
                {
                    Document = _document,
                    ShowToolbar = true,
                    ShowSidebar = true,
                    Width = 740f,
                    Height = 500f,
                    OnPageChanged = p => _status.Value = $"Navigated to page {p + 1} of {_document.PageCount}.",
                    OnExternalLinkClick = uri =>
                    {
                        _status.Value = $"Safe external link clicked: {uri}";
                        Toasts?.Show(new ToastOptions { Title = "PDF link", Description = uri.ToString(), DurationMs = 2000 });
                    },
                    OnSelectionChanged = sel =>
                    {
                        if (!string.IsNullOrEmpty(sel)) _status.Value = $"Selected: \"{sel}\"";
                    },
                },
                new UIText(_status.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class AudioPlayerGalleryDemo : Component
{
    private static readonly byte[] s_chordWav = BuildToneWav(440f, 554.37f, 659.25f, seconds: 4);
    private static readonly byte[] s_chimeWav = BuildToneWav(523.25f, 659.25f, 783.99f, seconds: 3);

    private readonly State<string> _track = new("a-major");

    public ToastStore? Toasts { get; set; }

    private static byte[] BuildToneWav(float f1, float f2, float f3, int seconds)
    {
        const int sampleRate = 16000;
        var samples = new float[sampleRate * seconds];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / sampleRate;
            float env = MathF.Min(1f, t * 4f) * MathF.Min(1f, (seconds - t) * 4f);
            samples[i] = env * 0.25f * (
                MathF.Sin(2f * MathF.PI * f1 * t) +
                MathF.Sin(2f * MathF.PI * f2 * t) * 0.7f +
                MathF.Sin(2f * MathF.PI * f3 * t) * 0.5f);
        }
        return WavFile.Encode(samples, sampleRate, channels: 1);
    }

    protected override Node Build()
    {
        bool isFirst = _track.Value == "a-major";
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children =
            [
                new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Options = [new("a-major", "A Major Pad (4s)"), new("c-chime", "C Major Chime (3s)")],
                    Value = _track.Value,
                    ValueChanged = v => _track.Value = v,
                },
                new AudioPlayer
                {
                    Key = _track.Value,
                    Source = AudioSource.FromBytes(isFirst ? s_chordWav : s_chimeWav),
                    Title = isFirst ? "Arc Ambient Pad (A4)" : "Arc Harmonic Chime (C5)",
                    Subtitle = isFirst ? "16 kHz · 16-bit PCM WAV · 00:04" : "16 kHz · 16-bit PCM WAV · 00:03",
                    Width = 520f,
                },
            ],
        };
    }
}

internal sealed partial class VideoPlayerGalleryDemo : Component
{
    private static readonly VideoTextTrack s_captionTrack = VideoTextTrack.FromText(
        "WEBVTT\n\n" +
        "00:00:00.000 --> 00:00:15.000\n<b>Welcome</b> to <i>AwA.Arc.Video</i>\n\n" +
        "00:00:15.000 --> 00:00:35.000\nWebVTT styling, chapters and playback speed.\n\n" +
        "00:00:35.000 --> 00:01:00.000\nCross-platform surface rendering on AwAUI.",
        VideoTextTrackKind.Captions,
        label: "English",
        language: "en",
        isDefault: true);

    private static readonly VideoTextTrack s_chapterTrack = VideoTextTrack.FromText(
        "1\n00:00:00,000 --> 00:00:20,000\nOpening Overview\n\n" +
        "2\n00:00:20,000 --> 00:00:42,000\nCaption Pipeline\n\n" +
        "3\n00:00:42,000 --> 00:01:00,000\nWrap-up",
        VideoTextTrackKind.Chapters,
        label: "Chapters");

    private readonly IVideoPlayer _player = ArcVideo.CreatePlayer();

    public ToastStore? Toasts { get; set; }

    public VideoPlayerGalleryDemo()
    {
        _ = _player.LoadAsync(VideoSource.FromBytes(new byte[] { 0, 1, 2, 3 }, "video/mp4", "awa-arc-reel.mp4"));
        _player.Seek(TimeSpan.FromSeconds(4));
    }

    protected override void OnUnmount()
    {
        _player.Dispose();
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new VideoPlayer
                {
                    Player = _player,
                    TextTracks = [s_captionTrack, s_chapterTrack],
                    Width = 640f,
                    Height = 360f,
                },
            ],
        };
    }
}

internal sealed partial class Graphics3DGalleryDemo : Component
{
    private readonly Group _model = BuildShowcaseModel();
    private readonly State<string> _picked = new("Click or orbit the 3D PBR scene — switch studio lighting presets or wireframe in the viewer bar.");

    public ToastStore? Toasts { get; set; }

    private static Group BuildShowcaseModel()
    {
        var group = new Group { Name = "ArcShowcaseAssembly" };

        var sphere = new Mesh(
            new SphereGeometry(0.85f, 24, 16),
            new StandardMaterial
            {
                Color = new ColorF(0.24f, 0.56f, 0.96f),
                Metalness = 0.35f,
                Roughness = 0.25f,
            })
        {
            Name = "CobaltSphere",
            Position = new Vector3(-0.75f, 0.25f, 0f),
        };

        var cube = new Mesh(
            new BoxGeometry(1.15f, 1.15f, 1.15f),
            new StandardMaterial
            {
                Color = new ColorF(0.95f, 0.42f, 0.24f),
                Metalness = 0.2f,
                Roughness = 0.35f,
            })
        {
            Name = "CoralCube",
            Position = new Vector3(0.85f, 0.05f, 0.2f),
            Rotation = Quaternion.CreateFromYawPitchRoll(0.65f, 0.35f, 0.15f),
        };

        var torus = new Mesh(
            new TorusGeometry(0.65f, 0.2f, 12, 24),
            new StandardMaterial
            {
                Color = new ColorF(0.18f, 0.80f, 0.55f),
                Metalness = 0.5f,
                Roughness = 0.22f,
            })
        {
            Name = "EmeraldTorus",
            Position = new Vector3(0f, -0.75f, 0.4f),
            Rotation = Quaternion.CreateFromYawPitchRoll(0.2f, 1.1f, 0f),
        };

        group.Add(sphere);
        group.Add(cube);
        group.Add(torus);
        return group;
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new ModelViewer
                {
                    Model = _model,
                    DefaultPreset = ModelViewerEnvironmentPreset.Studio,
                    Width = 680f,
                    Height = 380f,
                    OnPick = hit =>
                    {
                        _picked.Value = hit is { } h && h.Object is { } obj
                            ? $"Raycaster hit: {obj.Name} (distance {h.Distance:F2})"
                            : "Raycaster: background clicked";
                    },
                },
                new UIText(_picked.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}
