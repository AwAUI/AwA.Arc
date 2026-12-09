using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
                    "Full IDE docking workspace with Explorer, Search, multi-tab Document Area, Terminal, Output, auto-hide Outline, floating panels, Ctrl+Tab MRU switcher and AOT JSON layout persistence.",
                    toasts => new DockLayoutGalleryDemo { Toasts = toasts },
                    """
                    var explorer = new DockPane("explorer", "Explorer", () => new Text("src/")) { Icon = ArcIcons.Folder, PreferredEdge = DockEdge.Left };
                    var mainDoc = new DockPane("doc-main", "Program.cs", () => new Text("Console.WriteLine();")) { Icon = ArcIcons.FileCode, IsDirty = true };
                    var terminal = new DockPane("terminal", "Terminal", () => new Text("$ dotnet build")) { Icon = ArcIcons.Terminal, PreferredEdge = DockEdge.Bottom };

                    var ws = new DockWorkspace
                    {
                        Root = new DockSplit(DockOrientation.Horizontal,
                            new DockGroup(DockGroupKind.Tool, explorer),
                            new DockSplit(DockOrientation.Vertical,
                                new DockDocumentArea(new DockGroup(DockGroupKind.Document, mainDoc)),
                                new DockGroup(DockGroupKind.Tool, terminal))),
                    };
                    new DockLayout { Workspace = ws, Class = "w-full h-[460px]" };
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
                    "Responsive Office Command Ribbon",
                    "Complete Office-style command ribbon with Home / Insert / View tabs, toggleable contextual Table Tools tab, Quick Access Toolbar and an interactive width slider demonstrating live progressive collapse.",
                    toasts => new RibbonGalleryDemo { Toasts = toasts },
                    """
                    new Ribbon
                    {
                        Tabs = tabs,
                        ApplicationButtonLabel = "File",
                        ShowQuickAccessToolBar = true,
                        DefaultPinnedCommandIds = ["paste", "copy", "run"],
                        AvailableWidth = 880,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Tabs", "IReadOnlyList<RibbonTab>", "[]", "Standard and contextual tabs rendered in the tab strip."),
                new("ApplicationButtonLabel", "string?", "null", "Optional leading application menu button label (e.g. File)."),
                new("ShowQuickAccessToolBar", "bool", "true", "Displays the Quick Access Toolbar above or below the ribbon."),
                new("DefaultPinnedCommandIds", "IReadOnlyList<string>?", "null", "Command IDs pinned into the Quick Access Toolbar."),
                new("AvailableWidth", "double?", "null", "Viewport width driving RibbonResponsiveLayout progressive collapse priorities."),
                new("IsMinimized", "bool?", "null", "Collapses the command band down to the tab strip header."),
            ]);

        // 3. AwA.Arc.Workflow — WorkflowCanvas
        map["workflow-canvas"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "AI Agent Orchestration Pipeline",
                    "Interactive node-graph workflow editor with typed ports, Bézier/orthogonal routing, layered auto-layout, zoom controls, minimap and live execution pulse simulation.",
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
                    "WYSIWYG Canvas Rich Text Editor",
                    "Direct-drawing Writing Surface with live inline formatting, floating selection toolbar, slash commands ('/'), left-gutter block handles, Monarch syntax-highlighted editable code blocks, resizable interactive tables, and live Markdown / HTML export.",
                    toasts => new RichTextEditorGalleryDemo { Toasts = toasts },
                    """
                    new RichTextEditor
                    {
                        Markdown = "# Release Notes\n\nBuilt with **AwAUI** and *Arc* tokens.",
                        ShowToolbar = true,
                        ShowFloatingToolbar = true,
                        ShowBlockHandles = true,
                        ShowStatusBar = true,
                        OnContentChanged = args => SyncExport(args.Markdown),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Docs-style minimal surface (floating toolbar + slash commands)",
                    "Hide the top toolbar for a clean Notion/Arc Docs surface: select text for the floating bubble bar, hover any block for the left-gutter handle, or type '/' and Markdown prefixes (# , - , [] , > , ```).",
                    _ => new ArcRichTextEditor
                    {
                        Class = "w-full max-w-[680px]",
                        ShowToolbar = false,
                        ShowStatusBar = false,
                        ShowFloatingToolbar = true,
                        ShowBlockHandles = true,
                        Placeholder = "Type '/' for commands, or start writing...",
                        Html =
                            "<h2>Launch checklist</h2>" +
                            "<p>Select text for <strong>bold</strong>, <u>underline</u>, <span style=\"color:#dc2626\">text color</span>, <mark>highlight</mark>, or x<sup>2</sup> and H<sub>2</sub>O.</p>" +
                            "<ul><li>Freeze the release branch</li><li>Write the announcement</li><li>Notify support</li></ul>" +
                            "<pre><code class=\"language-bash\">git tag v1.0.0 && git push --tags</code></pre>",
                    },
                    """
                    new RichTextEditor
                    {
                        ShowToolbar = false,
                        ShowStatusBar = false,
                        ShowFloatingToolbar = true,
                        ShowBlockHandles = true,
                        Html = "<h2>Launch checklist</h2><p>Select text for <strong>bold</strong> and <mark>highlight</mark>.</p>",
                    };
                    """),
                new ComponentDemoSection(
                    "Read-only rendered document",
                    "Set ReadOnly = true to display rich formatted documents, syntax-highlighted code blocks, and tables without editing chrome.",
                    _ => new ArcRichTextEditor
                    {
                        Class = "w-full max-w-[680px]",
                        ReadOnly = true,
                        ShowToolbar = false,
                        ShowStatusBar = true,
                        Markdown =
                            "### Architecture Summary\n\n" +
                            "All blocks render on a single `DrawingSurface` with **zero per-frame DOM rebuilds**, native IME, and immutable Undo/Redo.\n\n" +
                            "> Tip: Switch between light and dark themes in the top bar to see Arc semantic tokens adapt live.",
                    },
                    """
                    new RichTextEditor { ReadOnly = true, Markdown = sampleMarkdown };
                    """),
            ],
            [
                new("Document", "RichTextDocument?", "null", "Controlled or initial immutable structured document."),
                new("Markdown", "string?", "null", "Initial or synced Markdown document converted via RichTextMarkdownConverter."),
                new("Html", "string?", "null", "Initial or synced HTML document converted via RichTextHtmlConverter."),
                new("ReadOnly", "bool", "false", "Disables editing interactions and hides editing chrome."),
                new("ShowToolbar", "bool", "true", "Shows the top formatting, color, alignment, and block-type toolbar."),
                new("ShowFloatingToolbar", "bool", "true", "Shows the selection-anchored floating bubble formatting toolbar."),
                new("ShowBlockHandles", "bool", "true", "Shows the left-gutter hover handle for turning, reordering, or deleting blocks."),
                new("ShowStatusBar", "bool", "true", "Displays active block kind and tabular word/character/block counts."),
                new("OnContentChanged", "Action<RichTextContentChangedEventArgs>?", "null", "Raised on every document mutation for live Markdown/HTML preview sync."),
                new("Engine", "RichTextEditorEngine", "—", "Underlying headless editing engine with undo/redo, find/replace, clipboard, and table mutations."),
            ]);

        // 5. AwA.Arc.DataGrid — DataGrid (Spreadsheet edition)
        map["spreadsheet-grid"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Virtualized Spreadsheet DataGrid",
                    "High-density 8-column enterprise revenue ledger with pinned Account/Status columns, Region/Tier grouping, quick filters, formula recalculation (=Seats×Price×12), totals and CSV/TSV/JSON/XLSX export.",
                    toasts => new SpreadsheetGridGalleryDemo { Toasts = toasts },
                    """
                    var store = new DataGridStore(columns, rows);
                    new AwA.Arc.DataGrid.DataGrid
                    {
                        Store = store,
                        Title = "Enterprise ARR Ledger",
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
                new("ShowTotals", "bool", "true", "Displays bottom aggregation footer (Sum/Avg/Min/Max/Count)."),
                new("SetLayoutState", "void", "—", "Programmatically applies grouping, filtering, sorting, column order and density."),
                new("DataGridExporter", "static", "—", "AOT-safe CSV, TSV, JSON and OOXML .xlsx exporters."),
            ]);

        // 6. AwA.Arc.A2UI — A2UISurfaceView
        map["a2ui-surface"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Agent-Driven A2UI v1.0 Surface & Live JSONL",
                    "Switch between Dashboard, Approval Form, and Product Catalog A2UI v1.0 JSONL scenarios, edit the JSONL payload live, push streaming data updates and inspect outbound action envelopes.",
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
                    "Managed virtual terminal supporting TrueColor SGR, Unicode box drawing, curly underlines, OSC 8 hyperlinks, CJK wide glyphs, scrollback search and quick CLI command injection.",
                    toasts => new TerminalGalleryDemo { Toasts = toasts },
                    """
                    var vt = new ManagedVtBackend(columns: 78, rows: 16);
                    vt.Feed("\x1b]2;AwA Terminal\x07\x1b[32mPASS\x1b[0m Ready\r\n");
                    new TerminalView { Backend = vt, ShowHeader = true, Width = 760f, Height = 340f };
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
                    "Multi-page PDF viewer with thumbnails & outline sidebar, full-document search highlights, quick page jumps, zoom/rotation controls and safe external link policy.",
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
                    "Audio player preloaded with 3 procedural in-memory PCM WAV tracks, featuring interactive waveform scrubbing, play/pause, mute, loop and real-time state badges.",
                    toasts => new AudioPlayerGalleryDemo { Toasts = toasts },
                    """
                    byte[] wav = WavFile.Encode(samples, sampleRate: 16000, channels: 1);
                    new AudioPlayer
                    {
                        Source = AudioSource.FromBytes(wav),
                        Title = "Arc Ambient Pad (A4)",
                        Subtitle = "16 kHz · 16-bit PCM WAV",
                        Width = 560f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Source", "AudioSource?", "null", "Audio source loaded from memory bytes, stream or URI."),
                new("Title", "string?", "null", "Primary track title shown in the player header."),
                new("Subtitle", "string?", "null", "Secondary metadata line (codec, artist, sample rate)."),
                new("ShowWaveform", "bool", "true", "Renders the interactive waveform scrubber bar."),
                new("ActivePlayer", "IAudioPlayer", "—", "Underlying playback controller exposing Play, Pause, Seek and Volume."),
            ]);

        // 10. AwA.Arc.Video — VideoPlayer
        map["video-player"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Video Player with WebVTT Captions & SRT Chapters",
                    "Video player backed by DrawingSurface VideoSurface with multi-language WebVTT captions (English / 中文), SRT chapter markers, interactive chapter jump pills and aspect stretch controls.",
                    toasts => new VideoPlayerGalleryDemo { Toasts = toasts },
                    """
                    new VideoPlayer
                    {
                        Player = videoPlayer,
                        TextTracks = [captionEn, captionZh, chapterTrack],
                        Stretch = VideoStretchMode.Contain,
                        Width = 680f,
                        Height = 380f,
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

        // 11. AwA.Arc.Graphics3D — ModelViewer & Viewport3D
        map["graphics-3d"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive 3D PBR ModelViewer",
                    "Real-time software PBR 3D viewport backed by DrawingSurface.InvalidatePaint() with preset models, PBR materials, wireframe inspection, camera viewpoints, studio lighting and raycaster picking.",
                    toasts => new Graphics3DGalleryDemo { Toasts = toasts },
                    """
                    new ModelViewer
                    {
                        Model = sceneGroup,
                        DefaultPreset = ModelViewerEnvironmentPreset.Studio,
                        Width = 700f,
                        Height = 390f,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Direct Viewport3D & OrbitControls",
                    "Low-level Viewport3D mounted directly onto a custom Scene, PerspectiveCamera and OrbitControls for custom 3D tools and CAD viewports.",
                    _ => new RawViewport3DGalleryDemo(),
                    """
                    var scene = new Scene { Background = new ColorF(0.06f, 0.08f, 0.12f) };
                    var camera = new PerspectiveCamera(45f, 16f / 9f, 0.1f, 100f) { Position = new Vector3(0f, 1.4f, 3.6f) };
                    new Viewport3D { Scene = scene, Camera = camera, Orbit = new OrbitControls(camera), Width = 620f, Height = 300f };
                    """),
            ],
            [
                new("Model", "Object3D?", "null", "Procedural or loaded 3D object hierarchy to frame and render."),
                new("GltfBytes", "ReadOnlyMemory<byte>", "Empty", "Binary .glb / glTF 2.0 payload parsed via GltfLoader."),
                new("DefaultPreset", "ModelViewerEnvironmentPreset", "Studio", "Environment lighting preset: Studio, Sunset, Neutral or Night."),
                new("SetCameraView", "void", "—", "Positions the camera and orbit target to a preset angle."),
                new("OnPick", "Action<RayHit?>?", "null", "Invoked when clicking a mesh via Raycaster."),
            ]);
    }
}

internal sealed partial class DockLayoutGalleryDemo : Component
{
    private DockWorkspace _workspace = CreateWorkspace();
    private readonly State<int> _rev = new(0);
    private readonly State<string> _status = new("Ready — 8 IDE panes docked across Explorer, Editor, Terminal/Output, and Outline.");
    private DockLayout? _layout;

    public ToastStore? Toasts { get; set; }

    private static DockWorkspace CreateWorkspace()
    {
        var explorer = new DockPane("explorer", "Explorer", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 font-mono text-xs text-secondary",
            Children =
            [
                new UIText("AwA.Arc.App/") { Class = "font-semibold text-foreground" },
                new UIText("  src/"),
                new UIText("    Program.cs") { Class = "text-accent font-medium" },
                new UIText("    App.awaui"),
                new UIText("    Shell/WorkspaceView.cs"),
                new UIText("  tests/"),
                new UIText("    WorkspaceTests.cs"),
                new UIText("  README.md"),
            ],
        })
        {
            Icon = ArcIcons.Folder,
            PreferredEdge = DockEdge.Left,
        };

        var search = new DockPane("search", "Search", () => new Div
        {
            Class = "flex flex-col gap-1.5 p-3 text-xs text-secondary",
            Children =
            [
                new UIText("Query: \"DockWorkspace\"") { Class = "font-mono text-foreground" },
                new UIText("Program.cs:14  new DockWorkspace()"),
                new UIText("WorkspaceView.cs:42  ws.ActivatePane(...)"),
                new UIText("WorkspaceTests.cs:19  DockLayoutSerializer.Serialize(ws)"),
            ],
        })
        {
            Icon = ArcIcons.Search,
            PreferredEdge = DockEdge.Left,
        };

        var mainDoc = new DockPane("doc-main", "Program.cs", () => new Div
        {
            Class = "flex flex-col gap-1 p-4 font-mono text-xs leading-relaxed text-foreground",
            Children =
            [
                new UIText("using AwA.Arc;") { Class = "text-muted" },
                new UIText("using AwA.Arc.Dock;") { Class = "text-muted" },
                new UIText(""),
                new UIText("var app = new ArcGalleryApp(initialPage: \"dock-layout\");"),
                new UIText("app.UseArcFonts();"),
                new UIText("app.RunDesktop();"),
            ],
        })
        {
            Icon = ArcIcons.FileCode,
            IsDirty = true,
        };

        var markupDoc = new DockPane("doc-markup", "App.awaui", () => new Div
        {
            Class = "flex flex-col gap-1 p-4 font-mono text-xs leading-relaxed text-foreground",
            Children =
            [
                new UIText("<DockLayout Workspace=\"@_workspace\" class=\"h-full w-full\" />"),
                new UIText("<ToastStack Store=\"@_toasts\" Position=\"BottomRight\" />"),
            ],
        })
        {
            Icon = ArcIcons.Code,
        };

        var readmeDoc = new DockPane("doc-readme", "README.md", () => new Div
        {
            Class = "flex flex-col gap-2 p-4 text-xs leading-relaxed text-secondary",
            Children =
            [
                new UIText("# AwA.Arc.Dock") { Class = "text-sm font-semibold text-foreground" },
                new UIText("IDE-grade docking workspace with split weights, document tab groups, auto-hide strips, floating overlays, Ctrl+Tab MRU switcher and AOT JSON serialization."),
                new UIText("$ dotnet run --project samples/AwA.Arc.Gallery.Desktop") { Class = "font-mono text-foreground" },
            ],
        })
        {
            Icon = ArcIcons.FileText,
        };

        var terminal = new DockPane("terminal", "Terminal", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 font-mono text-xs text-secondary",
            Children =
            [
                new UIText("$ dotnet build AwA.Arc.slnx") { Class = "text-foreground" },
                new UIText("  AwA.Arc.Dock -> bin/Debug/net11.0/AwA.Arc.Dock.dll"),
                new UIText("Build succeeded. 0 Warning(s), 0 Error(s) in 1.8s") { Class = "text-success" },
            ],
        })
        {
            Icon = ArcIcons.Terminal,
            PreferredEdge = DockEdge.Bottom,
        };

        var output = new DockPane("output", "Output", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 font-mono text-xs text-secondary",
            Children =
            [
                new UIText("[build] Compiled 40 packages (net11.0)"),
                new UIText("[lsp]   AwAUI.Markup.Generator connected (0 diagnostics)"),
                new UIText("[test]  GallerySmokeTests passed"),
            ],
        })
        {
            Icon = ArcIcons.Activity,
            PreferredEdge = DockEdge.Bottom,
        };

        var outline = new DockPane("outline", "Outline", () => new Div
        {
            Class = "flex flex-col gap-1 p-3 font-mono text-xs text-secondary",
            Children =
            [
                new UIText("DockWorkspace") { Class = "font-semibold text-foreground" },
                new UIText("  + Root : DockNode"),
                new UIText("  + Floats : IReadOnlyList"),
                new UIText("  + AutoHidePane(...)"),
                new UIText("  + FloatPane(...)"),
                new UIText("  + MaximizePane(...)"),
            ],
        })
        {
            Icon = ArcIcons.List,
            PreferredEdge = DockEdge.Right,
            PreferredSize = 220,
        };

        var leftGroup = new DockGroup(DockGroupKind.Tool, explorer, search);
        var docGroup = new DockGroup(DockGroupKind.Document, mainDoc, markupDoc, readmeDoc);
        var docArea = new DockDocumentArea(docGroup);
        var bottomGroup = new DockGroup(DockGroupKind.Tool, terminal, output);
        var rightGroup = new DockGroup(DockGroupKind.Tool, outline);

        var centerSplit = new DockSplit(DockOrientation.Vertical, docArea, bottomGroup);
        centerSplit.SetWeight(0, 0.66);
        centerSplit.SetWeight(1, 0.34);

        var rootSplit = new DockSplit(DockOrientation.Horizontal, leftGroup, centerSplit, rightGroup);
        rootSplit.SetWeight(0, 0.23);
        rootSplit.SetWeight(1, 0.56);
        rootSplit.SetWeight(2, 0.21);

        var ws = new DockWorkspace { Root = rootSplit };
        ws.ActivatePane("doc-main");
        return ws;
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        var outlinePane = _workspace.FindPane("outline");
        bool outlineAutoHidden = outlinePane is { State: DockPaneState.AutoHidden };
        bool hasFloats = _workspace.Floats.Count > 0;

        _layout = new DockLayout
        {
            Workspace = _workspace,
            Class = "w-full h-[460px]",
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-1.5",
                            Children =
                            [
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        if (outlineAutoHidden)
                                        {
                                            _workspace.PinPane("outline");
                                            _status.Value = "Pinned Outline pane back to right dock group.";
                                        }
                                        else if (outlinePane is not null)
                                        {
                                            _workspace.AutoHidePane("outline", DockEdge.Right);
                                            _status.Value = "Auto-hid Outline pane onto right edge strip.";
                                        }
                                        _rev.Value++;
                                    },
                                    Children = [new UIText(outlineAutoHidden ? "Pin Outline" : "Auto-hide Outline")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        if (hasFloats)
                                        {
                                            _workspace.RedockFloat(_workspace.Floats[0].Id);
                                            _status.Value = "Re-docked floating Terminal pane.";
                                        }
                                        else
                                        {
                                            _workspace.FloatPane("terminal", 68, 76, 340, 190);
                                            _status.Value = "Floated Terminal pane as a draggable overlay card.";
                                        }
                                        _rev.Value++;
                                    },
                                    Children = [new UIText(hasFloats ? "Redock Terminal" : "Float Terminal")],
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
                                            _status.Value = "Restored full split IDE layout.";
                                        }
                                        else
                                        {
                                            _workspace.MaximizePane("doc-main");
                                            _status.Value = "Maximized Program.cs editor document.";
                                        }
                                        _rev.Value++;
                                    },
                                    Children = [new UIText(_workspace.IsMaximized ? "Restore split" : "Maximize editor")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    OnClick = _ =>
                                    {
                                        _layout?.OpenPaneSwitcher();
                                        _status.Value = "Opened Ctrl+Tab MRU pane switcher.";
                                    },
                                    Children = [new UIText("MRU Switcher")],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Ghost,
                                    OnClick = _ =>
                                    {
                                        string json = DockLayoutSerializer.Serialize(_workspace);
                                        _status.Value = $"Serialized layout JSON ({json.Length:N0} chars, schema v{DockLayoutSerializer.CurrentSchemaVersion}).";
                                        Toasts?.Show(new ToastOptions { Title = "Dock layout serialized", Description = $"{json.Length:N0} bytes AOT JSON", Tone = ToastTone.Success, DurationMs = 2000 });
                                    },
                                    Children = [new UIText("Serialize JSON")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Ghost,
                                    OnClick = _ =>
                                    {
                                        _workspace = CreateWorkspace();
                                        _status.Value = "Reset IDE workspace to default 8-pane layout.";
                                        _rev.Value++;
                                    },
                                    Children = [new UIText("Reset Layout")],
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
                    Children = [_layout],
                },
                new UIText(_status.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class RibbonGalleryDemo : Component
{
    private readonly State<double> _width = new(880);
    private readonly State<bool> _minimized = new(false);
    private readonly State<bool> _tableSelected = new(true);
    private readonly State<bool> _qatBelow = new(false);
    private readonly State<bool> _bold = new(true);
    private readonly State<bool> _italic = new(false);
    private readonly State<bool> _gridVisible = new(true);
    private readonly State<string> _lastCmd = new("Drag the width slider to watch Ribbon groups progressively collapse from Large → Medium → Small → Overflow.");

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        RibbonCommandItem Cmd(
            string id,
            string label,
            AwAUI.Svg.SvgDocument icon,
            RibbonItemSize size,
            RibbonCommandKind kind = RibbonCommandKind.Button,
            bool isChecked = false,
            Action? onClick = null) => new()
        {
            Id = id,
            Label = label,
            Icon = icon,
            Size = size,
            Kind = kind,
            IsChecked = isChecked,
            OnClick = () =>
            {
                onClick?.Invoke();
                _lastCmd.Value = $"Executed command: {label} ({id})";
                Toasts?.Show(new ToastOptions { Title = label, Description = $"Ribbon command '{id}' invoked.", DurationMs = 1600 });
            },
        };

        var qatStatic = new List<RibbonCommandItem>
        {
            Cmd("save", "Save", ArcIcons.Download, RibbonItemSize.Small),
            Cmd("undo", "Undo", ArcIcons.Undo2, RibbonItemSize.Small),
            Cmd("redo", "Redo", ArcIcons.Redo2, RibbonItemSize.Small),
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
                        Icon = ArcIcons.ClipboardPaste,
                        CollapsePriority = 1,
                        Items =
                        [
                            Cmd("paste", "Paste", ArcIcons.ClipboardPaste, RibbonItemSize.Large, RibbonCommandKind.Split),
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
                            Cmd("bold", "Bold", ArcIcons.Bold, RibbonItemSize.Medium, RibbonCommandKind.Toggle, _bold.Value, () => _bold.Value = !_bold.Value),
                            Cmd("italic", "Italic", ArcIcons.Italic, RibbonItemSize.Medium, RibbonCommandKind.Toggle, _italic.Value, () => _italic.Value = !_italic.Value),
                            Cmd("underline", "Underline", ArcIcons.Underline, RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                            RibbonCommandItem.Separator("sep-font"),
                            Cmd("color", "Color", ArcIcons.Palette, RibbonItemSize.Medium, RibbonCommandKind.DropDown),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "styles",
                        Header = "Styles",
                        Icon = ArcIcons.BookOpen,
                        CollapsePriority = 4,
                        Items =
                        [
                            Cmd("h1", "Heading 1", ArcIcons.Heading1, RibbonItemSize.Large),
                            Cmd("h2", "Heading 2", ArcIcons.Heading2, RibbonItemSize.Large),
                            Cmd("normal", "Normal", ArcIcons.Type, RibbonItemSize.Large),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "run",
                        Header = "Run",
                        Icon = ArcIcons.Play,
                        CollapsePriority = 3,
                        Items =
                        [
                            Cmd("run", "Run", ArcIcons.Play, RibbonItemSize.Large),
                            Cmd("debug", "Debug", ArcIcons.Bug, RibbonItemSize.Large),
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
                        Icon = ArcIcons.Table,
                        Items =
                        [
                            Cmd("table", "Table", ArcIcons.Table, RibbonItemSize.Large),
                            Cmd("spreadsheet", "Sheet", ArcIcons.FileSpreadsheet, RibbonItemSize.Medium),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "illustrations",
                        Header = "Illustrations",
                        Icon = ArcIcons.Image,
                        Items =
                        [
                            Cmd("picture", "Picture", ArcIcons.Image, RibbonItemSize.Large),
                            Cmd("chart", "Chart", ArcIcons.ChartBar, RibbonItemSize.Large),
                            Cmd("shapes", "Shapes", ArcIcons.Layers3, RibbonItemSize.Medium),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "links",
                        Header = "Links & Notes",
                        Icon = ArcIcons.Link,
                        Items =
                        [
                            Cmd("link", "Hyperlink", ArcIcons.Link, RibbonItemSize.Medium),
                            Cmd("comment", "Comment", ArcIcons.MessageSquare, RibbonItemSize.Medium),
                        ],
                    },
                ],
            },
            new()
            {
                Id = "view",
                Header = "View",
                Groups =
                [
                    new RibbonGroup
                    {
                        Id = "zoom",
                        Header = "Zoom",
                        Icon = ArcIcons.ZoomIn,
                        Items =
                        [
                            Cmd("zoom-in", "Zoom In", ArcIcons.ZoomIn, RibbonItemSize.Large),
                            Cmd("zoom-out", "Zoom Out", ArcIcons.ZoomOut, RibbonItemSize.Large),
                            Cmd("fit", "Fit Page", ArcIcons.Maximize2, RibbonItemSize.Medium),
                        ],
                    },
                    new RibbonGroup
                    {
                        Id = "show",
                        Header = "Show",
                        Icon = ArcIcons.Eye,
                        Items =
                        [
                            Cmd("grid", "Gridlines", ArcIcons.LayoutGrid, RibbonItemSize.Medium, RibbonCommandKind.Toggle, _gridVisible.Value, () => _gridVisible.Value = !_gridVisible.Value),
                            Cmd("minimap", "Minimap", ArcIcons.Monitor, RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                            Cmd("comments", "Comments", ArcIcons.MessageSquare, RibbonItemSize.Medium, RibbonCommandKind.Toggle, isChecked: true),
                        ],
                    },
                ],
            },
        };

        if (_tableSelected.Value)
        {
            tabs.Add(new RibbonTab
            {
                Id = "table-design",
                Header = "Table Design",
                ContextualGroup = "Table Tools",
                ContextualAccent = "#2563eb",
                Groups =
                [
                    new RibbonGroup
                    {
                        Id = "table-options",
                        Header = "Table Style Options",
                        Icon = ArcIcons.Box,
                        Items =
                        [
                            Cmd("header-row", "Header Row", ArcIcons.Check, RibbonItemSize.Medium, RibbonCommandKind.Toggle, isChecked: true),
                            Cmd("banded-rows", "Banded Rows", ArcIcons.Rows2, RibbonItemSize.Medium, RibbonCommandKind.Toggle, isChecked: true),
                            Cmd("total-row", "Total Row", ArcIcons.Columns2, RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                        ],
                    },
                ],
            });
        }

        double currentWidth = _width.Value;
        string collapseTier = currentWidth >= 760 ? "Expanded" : (currentWidth >= 520 ? "Medium collapse" : "Compact overflow");

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                // Responsive width slider + toggles bar
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3 rounded-control border border-border-subtle bg-surface px-3.5 py-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-[240px] flex-1 items-center gap-3",
                            Children =
                            [
                                new UIText($"Width: {(int)currentWidth}px") { Class = "w-24 shrink-0 font-mono text-xs font-medium text-foreground" },
                                new Slider
                                {
                                    Min = 320,
                                    Max = 940,
                                    Step = 10,
                                    Value = currentWidth,
                                    ValueChanged = v => _width.Value = v,
                                    Class = "max-w-[240px]",
                                },
                                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(collapseTier)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-3",
                            Children =
                            [
                                new SegmentedControl
                                {
                                    Size = ControlSize.Small,
                                    Options = [new("880", "Wide"), new("580", "Medium"), new("360", "Narrow")],
                                    Value = currentWidth >= 760 ? "880" : (currentWidth >= 480 ? "580" : "360"),
                                    ValueChanged = v => _width.Value = double.Parse(v, CultureInfo.InvariantCulture),
                                },
                                new Switch
                                {
                                    Checked = _tableSelected.Value,
                                    CheckedChanged = v => _tableSelected.Value = v,
                                    Label = "Table Tools",
                                },
                                new Switch
                                {
                                    Checked = _qatBelow.Value,
                                    CheckedChanged = v => _qatBelow.Value = v,
                                    Label = "QAT below",
                                },
                                new Switch
                                {
                                    Checked = _minimized.Value,
                                    CheckedChanged = v => _minimized.Value = v,
                                    Label = "Minimized",
                                },
                            ],
                        },
                    ],
                },
                // Simulated Office window frame resized to _width
                new Div
                {
                    Class = "w-full overflow-x-auto",
                    Children =
                    [
                        new Div
                        {
                            Class = "mx-auto flex flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting transition-all",
                            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px; max-width: 100%;", currentWidth),
                            Children =
                            [
                                new ArcRibbon
                                {
                                    Tabs = tabs,
                                    ApplicationButtonLabel = "File",
                                    ShowQuickAccessToolBar = true,
                                    QuickAccessPlacement = _qatBelow.Value ? RibbonQuickAccessPlacement.Below : RibbonQuickAccessPlacement.Above,
                                    QuickAccessStaticItems = qatStatic,
                                    DefaultPinnedCommandIds = ["paste", "copy", "run"],
                                    AvailableWidth = currentWidth,
                                    IsMinimized = _minimized.Value,
                                    OnIsMinimizedChange = v => _minimized.Value = v,
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-1.5 border-t border-border-subtle bg-background px-5 py-4",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex flex-wrap items-center justify-between gap-2",
                                            Children =
                                            [
                                                new UIText("Q4 Product Specification.docx") { Class = "text-xs font-semibold text-foreground" },
                                                new UIText($"Style: {(_bold.Value ? "Bold " : "")}{(_italic.Value ? "Italic " : "")}· Grid: {(_gridVisible.Value ? "On" : "Off")}")
                                                {
                                                    Class = "font-mono text-[11px] text-muted",
                                                },
                                            ],
                                        },
                                        new UIText(_lastCmd.Value) { Class = "text-xs text-secondary" },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class WorkflowGalleryDemo : Component
{
    private readonly WorkflowGraph _graph = CreateAgentPipeline();
    private readonly State<WorkflowEdgeStyle> _edgeStyle = new(WorkflowEdgeStyle.Bezier);
    private readonly State<WorkflowGridStyle> _gridStyle = new(WorkflowGridStyle.Dots);
    private readonly State<int> _runStage = new(2);
    private readonly State<int> _rev = new(0);
    private readonly State<string> _status = new("Stage 2/4 · Planner & Vector Retrieval running — click 'Step Run Pulse' to advance flow.");

    public ToastStore? Toasts { get; set; }

    public WorkflowGalleryDemo()
    {
        ApplyRunStage(2);
    }

    private static WorkflowGraph CreateAgentPipeline()
    {
        var graph = new WorkflowGraph();
        graph.AddNode(new WorkflowNode
        {
            Id = "trigger",
            Title = "User Prompt",
            Subtitle = "POST /v1/agent/run",
            Category = "Trigger",
            Icon = ArcIcons.Zap,
            X = 24,
            Y = 148,
            Width = 210,
            Ports = [new WorkflowPort { Id = "out", Label = "Prompt", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "prompt" }],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "planner",
            Title = "LLM Planner",
            Subtitle = "Decompose intent & tools",
            Category = "Agent",
            Icon = ArcIcons.Brain,
            X = 280,
            Y = 64,
            Width = 215,
            Ports =
            [
                new WorkflowPort { Id = "in", Label = "Prompt", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "prompt" },
                new WorkflowPort { Id = "out", Label = "Plan", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "plan" },
            ],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "rag",
            Title = "Vector Retrieval",
            Subtitle = "Top-5 docs · 42ms",
            Category = "Tool",
            Icon = ArcIcons.Database,
            X = 280,
            Y = 228,
            Width = 215,
            Ports =
            [
                new WorkflowPort { Id = "in", Label = "Query", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "prompt" },
                new WorkflowPort { Id = "out", Label = "Chunks", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "context" },
            ],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "gate",
            Title = "Confidence Gate",
            Subtitle = "score >= 0.85",
            Category = "Condition",
            Icon = ArcIcons.GitBranch,
            X = 548,
            Y = 140,
            Width = 215,
            Ports =
            [
                new WorkflowPort { Id = "plan", Label = "Plan", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "plan" },
                new WorkflowPort { Id = "ctx", Label = "Context", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "context" },
                new WorkflowPort { Id = "high", Label = "High", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "answer" },
                new WorkflowPort { Id = "low", Label = "Low", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "ticket" },
            ],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "synth",
            Title = "Synthesize Answer",
            Subtitle = "Stream tokens + citations",
            Category = "Agent",
            Icon = ArcIcons.MessageSquare,
            X = 816,
            Y = 64,
            Width = 215,
            Ports = [new WorkflowPort { Id = "in", Label = "Draft", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "answer" }],
        });
        graph.AddNode(new WorkflowNode
        {
            Id = "review",
            Title = "Human Escalation",
            Subtitle = "Route to #ops-review",
            Category = "Fallback",
            Icon = ArcIcons.TriangleAlert,
            X = 816,
            Y = 228,
            Width = 215,
            Ports = [new WorkflowPort { Id = "in", Label = "Ticket", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "ticket" }],
        });

        graph.AddEdge(new WorkflowEdge("trigger", "planner", "out", "in", "e-trig-plan", "prompt"));
        graph.AddEdge(new WorkflowEdge("trigger", "rag", "out", "in", "e-trig-rag", "query"));
        graph.AddEdge(new WorkflowEdge("planner", "gate", "out", "plan", "e-plan-gate", "plan"));
        graph.AddEdge(new WorkflowEdge("rag", "gate", "out", "ctx", "e-rag-gate", "chunks"));
        graph.AddEdge(new WorkflowEdge("gate", "synth", "high", "in", "e-gate-synth", ">= 0.85"));
        graph.AddEdge(new WorkflowEdge("gate", "review", "low", "in", "e-gate-rev", "< 0.85"));
        return graph;
    }

    private void ApplyRunStage(int stage)
    {
        void SetNode(string id, WorkflowNodeState st)
        {
            if (_graph.FindNode(id) is { } n) n.State = st;
        }
        void SetEdge(string id, WorkflowNodeState st, bool animated)
        {
            if (_graph.FindEdge(id) is { } e)
            {
                e.State = st;
                e.IsAnimated = animated;
            }
        }

        switch (stage)
        {
            case 0:
                SetNode("trigger", WorkflowNodeState.Idle);
                SetNode("planner", WorkflowNodeState.Idle);
                SetNode("rag", WorkflowNodeState.Idle);
                SetNode("gate", WorkflowNodeState.Idle);
                SetNode("synth", WorkflowNodeState.Idle);
                SetNode("review", WorkflowNodeState.Idle);
                SetEdge("e-trig-plan", WorkflowNodeState.Idle, false);
                SetEdge("e-trig-rag", WorkflowNodeState.Idle, false);
                SetEdge("e-plan-gate", WorkflowNodeState.Idle, false);
                SetEdge("e-rag-gate", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-synth", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-rev", WorkflowNodeState.Idle, false);
                _status.Value = "Stage 0/4 · Idle — click 'Step Run Pulse' to run the AI Agent pipeline.";
                break;
            case 1:
                SetNode("trigger", WorkflowNodeState.Running);
                SetNode("planner", WorkflowNodeState.Idle);
                SetNode("rag", WorkflowNodeState.Idle);
                SetNode("gate", WorkflowNodeState.Idle);
                SetNode("synth", WorkflowNodeState.Idle);
                SetNode("review", WorkflowNodeState.Idle);
                SetEdge("e-trig-plan", WorkflowNodeState.Running, true);
                SetEdge("e-trig-rag", WorkflowNodeState.Running, true);
                SetEdge("e-plan-gate", WorkflowNodeState.Idle, false);
                SetEdge("e-rag-gate", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-synth", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-rev", WorkflowNodeState.Idle, false);
                _status.Value = "Stage 1/4 · User Prompt received — fanning out to Planner and Vector Retrieval.";
                break;
            case 2:
                SetNode("trigger", WorkflowNodeState.Succeeded);
                SetNode("planner", WorkflowNodeState.Running);
                SetNode("rag", WorkflowNodeState.Running);
                SetNode("gate", WorkflowNodeState.Idle);
                SetNode("synth", WorkflowNodeState.Idle);
                SetNode("review", WorkflowNodeState.Idle);
                SetEdge("e-trig-plan", WorkflowNodeState.Succeeded, false);
                SetEdge("e-trig-rag", WorkflowNodeState.Succeeded, false);
                SetEdge("e-plan-gate", WorkflowNodeState.Running, true);
                SetEdge("e-rag-gate", WorkflowNodeState.Running, true);
                SetEdge("e-gate-synth", WorkflowNodeState.Idle, false);
                SetEdge("e-gate-rev", WorkflowNodeState.Idle, false);
                _status.Value = "Stage 2/4 · LLM Planner & Vector Retrieval streaming context pulses to Confidence Gate.";
                break;
            case 3:
                SetNode("trigger", WorkflowNodeState.Succeeded);
                SetNode("planner", WorkflowNodeState.Succeeded);
                SetNode("rag", WorkflowNodeState.Succeeded);
                SetNode("gate", WorkflowNodeState.Running);
                SetNode("synth", WorkflowNodeState.Running);
                SetNode("review", WorkflowNodeState.Skipped);
                SetEdge("e-trig-plan", WorkflowNodeState.Succeeded, false);
                SetEdge("e-trig-rag", WorkflowNodeState.Succeeded, false);
                SetEdge("e-plan-gate", WorkflowNodeState.Succeeded, false);
                SetEdge("e-rag-gate", WorkflowNodeState.Succeeded, false);
                SetEdge("e-gate-synth", WorkflowNodeState.Running, true);
                SetEdge("e-gate-rev", WorkflowNodeState.Skipped, false);
                _status.Value = "Stage 3/4 · Confidence 0.94 >= 0.85 — routing pulse to Synthesize Answer (Human Escalation skipped).";
                break;
            default:
                SetNode("trigger", WorkflowNodeState.Succeeded);
                SetNode("planner", WorkflowNodeState.Succeeded);
                SetNode("rag", WorkflowNodeState.Succeeded);
                SetNode("gate", WorkflowNodeState.Succeeded);
                SetNode("synth", WorkflowNodeState.Succeeded);
                SetNode("review", WorkflowNodeState.Skipped);
                SetEdge("e-trig-plan", WorkflowNodeState.Succeeded, false);
                SetEdge("e-trig-rag", WorkflowNodeState.Succeeded, false);
                SetEdge("e-plan-gate", WorkflowNodeState.Succeeded, false);
                SetEdge("e-rag-gate", WorkflowNodeState.Succeeded, false);
                SetEdge("e-gate-synth", WorkflowNodeState.Succeeded, false);
                SetEdge("e-gate-rev", WorkflowNodeState.Skipped, false);
                _status.Value = "Stage 4/4 · Run completed in 412 ms — 5 nodes succeeded, 1 fallback skipped.";
                break;
        }
        _graph.NotifyChanged();
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        int stage = _runStage.Value;

        var canvas = new WorkflowCanvas
        {
            Graph = _graph,
            GridStyle = _gridStyle.Value,
            EdgeStyle = _edgeStyle.Value,
            Class = "w-full h-full",
        };
        canvas.Overlay =
        [
            new Div
            {
                Class = "absolute top-3 right-3 rounded-full border border-border-subtle bg-surface/90 px-3 py-1 text-[11px] font-medium text-foreground shadow-resting",
                Children = [new UIText($"Run stage {stage} / 4")],
            },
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
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-1.5",
                            Children =
                            [
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Primary,
                                    OnClick = _ =>
                                    {
                                        int next = (stage + 1) % 5;
                                        _runStage.Value = next;
                                        ApplyRunStage(next);
                                        _rev.Value++;
                                    },
                                    Children = [new UIText(stage == 4 ? "Restart Run" : "Step Run Pulse")],
                                },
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
                                        _status.Value = $"Applied Left-to-Right DAG auto-layout ({res.RankCount} ranks).";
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
                                        _status.Value = $"Applied Top-to-Bottom DAG auto-layout ({res.RankCount} ranks).";
                                        _rev.Value++;
                                    },
                                    Children = [new UIText("Auto-layout T→B")],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-1.5",
                            Children =
                            [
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
                    ],
                },
                new Div
                {
                    Class = "relative h-[460px] w-full overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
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
        "# AwA.Arc v1.0 Release Notes\n\n" +
        "Build native cross-platform rich documents with **bold**, *italic*, ~~strikethrough~~, `inline code`, and [AwAUI docs](https://awaui.com). Select any text to reveal the floating toolbar, or type `/` on an empty line.\n\n" +
        "> All editing mutations are immutable, undoable, and serialize cleanly to Markdown or sanitized HTML.\n\n" +
        "## Release Checklist\n\n" +
        "- [x] Direct-drawing WYSIWYG canvas with multi-block selection & caret\n" +
        "- [x] Live Monarch syntax highlighting inside editable code blocks\n" +
        "- [x] Interactive tables with direct cell editing & column resize\n" +
        "- [ ] Publish desktop & web live playground\n\n" +
        "```csharp\npublic static decimal ComputeArr(int seats, decimal unitPrice)\n{\n    return seats * unitPrice * 12m;\n}\n```\n\n" +
        "| Package | Capability | Runtime |\n" +
        "| --- | --- | --- |\n" +
        "| AwA.Arc.RichTextEditor | WYSIWYG Canvas & Converters | NativeAOT |\n" +
        "| AwA.Arc.DataGrid | Virtualized Spreadsheet | NativeAOT |\n" +
        "| AwA.Arc.Workflow | DAG Node Graph Canvas | NativeAOT |\n";

    private readonly State<string> _exportMode = new("editor");
    private readonly State<int> _docVersion = new(0);
    private ArcRichTextEditor? _editor;

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        _ = _docVersion.Value;
        _editor ??= new ArcRichTextEditor
        {
            Markdown = SampleMarkdown,
            ShowToolbar = true,
            ShowStatusBar = true,
            OnContentChanged = _ => _docVersion.Value = _docVersion.Peek() + 1,
        };

        string mode = _exportMode.Value;
        string liveExport = mode switch
        {
            "markdown" => RichTextMarkdownConverter.ToMarkdown(_editor.Engine.Document),
            "html" => RichTextHtmlConverter.ToHtml(_editor.Engine.Document),
            _ => string.Empty,
        };

        var bodyNodes = new NodeList { _editor };
        if (mode != "editor")
        {
            bodyNodes.Add(new CodeBlock
            {
                FileName = mode == "html" ? "document.html" : "document.md",
                Language = mode,
                Code = liveExport,
                ShowLineNumbers = true,
                ShowCopyButton = true,
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("editor", "Editor only"),
                                new("markdown", "Live Markdown"),
                                new("html", "Live HTML"),
                            ],
                            Value = mode,
                            ValueChanged = v => _exportMode.Value = v,
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Badge
                                {
                                    Variant = BadgeVariant.Secondary,
                                    Children = [new UIText($"{_editor.Engine.Blocks.Length} blocks")],
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Ghost,
                                    OnClick = _ =>
                                    {
                                        _editor.Engine.LoadDocument(RichTextMarkdownConverter.FromMarkdown(SampleMarkdown));
                                        _docVersion.Value = _docVersion.Peek() + 1;
                                        Toasts?.Show(new ToastOptions { Title = "Document reset", Description = "Restored sample release notes.", DurationMs = 1600 });
                                    },
                                    Children = [new UIText("Reset Sample")],
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = mode == "editor"
                        ? "flex w-full flex-col gap-3"
                        : "grid w-full grid-cols-1 xl:grid-cols-2 gap-3 items-start",
                    Children = bodyNodes,
                },
            ],
        };
    }
}

internal sealed partial class SpreadsheetGridGalleryDemo : Component
{
    private readonly DataGridStore _store = CreateLedgerStore();
    private readonly State<string> _groupMode = new("none");
    private readonly State<string> _filterMode = new("all");
    private readonly State<string> _exportPreview = new(string.Empty);
    private readonly State<string> _exportLabel = new(string.Empty);
    private readonly State<string> _summary = new("160 virtualized rows · 8 columns · Pinned Account (left) & Status (right) · Formula ARR = Seats × UnitPrice × 12.");
    private ArcDataGrid? _grid;

    public ToastStore? Toasts { get; set; }

    private static DataGridStore CreateLedgerStore()
    {
        var cols = new List<DataGridColumn>
        {
            new("account", "Account", DataGridColumnType.Text) { PinSide = DataGridPinSide.Left, Width = 170 },
            new("region", "Region", DataGridColumnType.Select)
            {
                Width = 92,
                SelectOptions = ["NA", "EMEA", "APAC", "LATAM"],
            },
            new("tier", "Tier", DataGridColumnType.Select)
            {
                Width = 108,
                SelectOptions = ["Enterprise", "Growth", "Starter"],
            },
            new("seats", "Seats", DataGridColumnType.Number)
            {
                Width = 86,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Sum,
            },
            new("unitPrice", "Price/Seat", DataGridColumnType.Currency)
            {
                Width = 102,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Avg,
            },
            new("arr", "ARR (=S×P×12)", DataGridColumnType.Currency)
            {
                Width = 134,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Sum,
                Validator = v => v is decimal d && d < 0 ? DataGridValidationResult.Error("ARR must be >= 0") : DataGridValidationResult.Ok,
            },
            new("growth", "YoY Growth", DataGridColumnType.Percent)
            {
                Width = 104,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Avg,
            },
            new("status", "Status", DataGridColumnType.Badge) { PinSide = DataGridPinSide.Right, Width = 108 },
        };

        string[] companies =
        [
            "Brightline Labs", "Kestrel Health", "Northstar Cloud", "Fernwood Robotics",
            "Aether Systems", "Vanguard Bio", "Helios Logistics", "Meridian FinTech",
            "Solstice Media", "Cobalt Security", "Stratos Energy", "Harbor Analytics",
        ];
        string[] regions = ["NA", "EMEA", "APAC", "LATAM"];
        string[] tiers = ["Enterprise", "Growth", "Starter"];
        decimal[] prices = [48m, 29m, 15m];
        string[] statuses = ["Active", "Expansion", "Trial", "At Risk"];

        var rows = new List<DataGridRow>(160);
        for (int i = 0; i < 160; i++)
        {
            int tierIdx = i % tiers.Length;
            int seats = tierIdx == 0 ? 120 + (i % 9) * 35 : (tierIdx == 1 ? 30 + (i % 7) * 15 : 8 + (i % 5) * 6);
            decimal unitPrice = prices[tierIdx];
            decimal arr = seats * unitPrice * 12m;
            decimal growth = (decimal)(((i * 7) % 28 + 4) * 0.01);

            rows.Add(new DataGridRow($"acc-{i + 1:D3}", new Dictionary<string, object?>
            {
                ["account"] = $"{companies[i % companies.Length]} #{i + 1:D3}",
                ["region"] = regions[i % regions.Length],
                ["tier"] = tiers[tierIdx],
                ["seats"] = seats,
                ["unitPrice"] = unitPrice,
                ["arr"] = arr,
                ["growth"] = growth,
                ["status"] = statuses[i % statuses.Length],
            })
            {
                PinSide = i == 0 ? DataGridRowPinSide.Top : (i == 159 ? DataGridRowPinSide.Bottom : DataGridRowPinSide.None),
            });
        }
        return new DataGridStore(cols, rows);
    }

    private void ApplyViewControls(string groupMode, string filterMode)
    {
        if (_grid is null) return;
        var state = _grid.GetLayoutState();
        state.GroupBy = groupMode switch
        {
            "region" => ["region"],
            "tier" => ["tier"],
            _ => [],
        };
        state.Filters = new Dictionary<string, DataGridFilterState>(StringComparer.Ordinal);
        if (filterMode == "enterprise")
        {
            state.Filters["tier"] = new DataGridFilterState { Expression = "Enterprise" };
        }
        else if (filterMode == "high-arr")
        {
            state.Filters["arr"] = new DataGridFilterState { Expression = "> 50000" };
        }
        _grid.SetLayoutState(state);
    }

    private void RecalculateArrFormula()
    {
        var edits = new List<(string RowId, string ColumnKey, object? Value)>();
        decimal totalArr = 0m;
        for (int i = 0; i < _store.RowCount; i++)
        {
            var row = _store.Rows[i];
            int seats = Convert.ToInt32(_store.GetValue(i, 3) ?? 0, CultureInfo.InvariantCulture);
            decimal price = Convert.ToDecimal(_store.GetValue(i, 4) ?? 0m, CultureInfo.InvariantCulture);
            decimal computed = seats * price * 12m;
            totalArr += computed;
            edits.Add((row.Id, "arr", computed));
        }
        _store.ApplyCellChanges(edits, DataGridChangeReason.Edit, "Recalculate =Seats*Price*12");
        _summary.Value = $"Formula evaluated across {_store.RowCount} rows · =SUM(ARR) = ${totalArr:N0}.";
        Toasts?.Show(new ToastOptions { Title = "Formula recalculated", Description = $"SUM(ARR) = ${totalArr:N0}", Tone = ToastTone.Success, DurationMs = 1800 });
    }

    private static string TakePreviewLines(string text, int maxLines = 6)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        return string.Join('\n', lines.Take(maxLines));
    }

    protected override Node Build()
    {
        _grid ??= new ArcDataGrid
        {
            Store = _store,
            Title = "Enterprise ARR Ledger",
            ShowToolbar = true,
            ShowTotals = true,
            ShowStatusBar = true,
            Striped = true,
            Height = 450f,
        };

        decimal sumArr = 0m;
        for (int i = 0; i < _store.RowCount; i++)
        {
            sumArr += Convert.ToDecimal(_store.GetValue(i, 5) ?? 0m, CultureInfo.InvariantCulture);
        }

        var children = new NodeList
        {
            new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2",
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
                                Options = [new("none", "Flat"), new("region", "Group: Region"), new("tier", "Group: Tier")],
                                Value = _groupMode.Value,
                                ValueChanged = v =>
                                {
                                    _groupMode.Value = v;
                                    ApplyViewControls(v, _filterMode.Value);
                                    _summary.Value = v == "none" ? "Cleared row grouping." : $"Grouped ledger by {v.ToUpperInvariant()}.";
                                },
                            },
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Options = [new("all", "All rows"), new("enterprise", "Enterprise"), new("high-arr", "ARR > $50k")],
                                Value = _filterMode.Value,
                                ValueChanged = v =>
                                {
                                    _filterMode.Value = v;
                                    ApplyViewControls(_groupMode.Value, v);
                                    _summary.Value = v == "all" ? "Showing all 160 accounts." : $"Applied filter preset: {v}.";
                                },
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5",
                        Children =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => RecalculateArrFormula(),
                                Children = [new UIText("ƒx Recalc ARR")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ =>
                                {
                                    var view = DataGridView.Build(_store);
                                    string csv = DataGridExporter.ExportToCsv(_store, view);
                                    _exportLabel.Value = "ledger.csv";
                                    _exportPreview.Value = TakePreviewLines(csv);
                                    _summary.Value = $"Exported RFC-4180 CSV ({csv.Length:N0} chars, {view.FilteredRows.Count} rows).";
                                    Toasts?.Show(new ToastOptions { Title = "CSV exported", Description = _summary.Value, Tone = ToastTone.Success, DurationMs = 1800 });
                                },
                                Children = [new UIText("CSV")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ =>
                                {
                                    var view = DataGridView.Build(_store);
                                    string tsv = DataGridExporter.ExportToTsv(_store, view);
                                    _exportLabel.Value = "ledger.tsv";
                                    _exportPreview.Value = TakePreviewLines(tsv);
                                    _summary.Value = $"Exported clipboard TSV ({tsv.Length:N0} chars, {view.FilteredRows.Count} rows).";
                                    Toasts?.Show(new ToastOptions { Title = "TSV exported", Description = _summary.Value, Tone = ToastTone.Success, DurationMs = 1800 });
                                },
                                Children = [new UIText("TSV")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ =>
                                {
                                    var view = DataGridView.Build(_store);
                                    byte[] xlsx = DataGridExporter.ExportToXlsx(_store, view);
                                    _summary.Value = $"Exported OOXML .xlsx workbook ({xlsx.Length:N0} bytes).";
                                    Toasts?.Show(new ToastOptions { Title = "XLSX exported", Description = _summary.Value, Tone = ToastTone.Success, DurationMs = 1800 });
                                },
                                Children = [new UIText("XLSX")],
                            },
                        ],
                    },
                ],
            },
            // Formula bar strip
            new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-1.5 font-mono text-xs",
                Children =
                [
                    new UIText("ƒx  ARR = Seats * UnitPrice * 12") { Class = "text-foreground" },
                    new UIText($"SUM(ARR) = ${sumArr:N0} · ROWS = {_store.RowCount}") { Class = "text-secondary" },
                ],
            },
            _grid,
            new UIText(_summary.Value) { Class = "text-xs text-muted" },
        };

        if (!string.IsNullOrEmpty(_exportPreview.Value))
        {
            children.Add(new CodeBlock
            {
                FileName = _exportLabel.Value,
                Language = "text",
                Code = _exportPreview.Value,
                ShowCopyButton = true,
            });
        }

        return new Div { Class = "flex w-full flex-col gap-3", Children = children };
    }
}

internal sealed partial class A2UIGalleryDemo : Component
{
    private readonly State<string> _scenario = new("dashboard");
    private readonly State<bool> _showEditor = new(false);
    private readonly State<string> _jsonlDraft = new(string.Empty);
    private readonly State<int> _rev = new(0);
    private readonly State<string> _lastOutbound = new("Interact with the live A2UI v1.0 surface or switch JSONL scenarios above.");
    private A2UIRenderer _renderer;
    private string _activeSurfaceId = "dash";
    private int _tick;

    public ToastStore? Toasts { get; set; }

    public A2UIGalleryDemo()
    {
        _renderer = CreateRenderer();
        LoadScenario("dashboard");
    }

    private A2UIRenderer CreateRenderer()
    {
        var r = new A2UIRenderer(new A2UIRendererOptions
        {
            Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
            ValidationMode = A2UIValidationMode.Lenient,
        });
        r.Outbound += (_, e) =>
        {
            _lastOutbound.Value = $"Outbound action: {e.Envelope.ToJsonString()}";
            Toasts?.Show(new ToastOptions { Title = "A2UI Action Dispatched", Description = e.Envelope.ToJsonString(), Tone = ToastTone.Info, DurationMs = 2200 });
        };
        return r;
    }

    private static (string SurfaceId, string Jsonl) GetScenarioJsonl(string key)
    {
        string basic = A2UICatalogs.BasicCatalogId;
        string arc = A2UICatalogs.ArcCatalogId;

        return key switch
        {
            "form" => ("deploy_form", string.Join('\n',
            [
                """{"version":"1.0","createSurface":{"surfaceId":"deploy_form","catalogId":"__BASIC__"}}""".Replace("__BASIC__", basic, StringComparison.Ordinal),
                """{"version":"1.0","updateDataModel":{"surfaceId":"deploy_form","value":{"service":"checkout-api","owner":"ada@awaui.com","canary":true,"priority":4,"notes":"Rollout v2.14 with zero-downtime drain."}}}""",
                """{"version":"1.0","updateComponents":{"surfaceId":"deploy_form","components":[{"id":"root","component":"Column","children":["alert","form_card","submit_btn"]},{"id":"alert","@catalogId":"__ARC__","component":"Alert","tone":"warning","title":"Production Release Gate","text":"Agent prepared a canary deployment plan. Review fields and dispatch approval."},{"id":"form_card","component":"Card","child":"form_col"},{"id":"form_col","component":"Column","children":["svc","owner","notes","canary","prio"]},{"id":"svc","component":"TextField","label":"Target Service","value":{"@path":"/service"}},{"id":"owner","component":"TextField","label":"Release Owner","value":{"@path":"/owner"}},{"id":"notes","component":"TextField","label":"Change Summary","value":{"@path":"/notes"}},{"id":"canary","@catalogId":"__ARC__","component":"Switch","label":"Enable 10% canary traffic split","value":{"@path":"/canary"}},{"id":"prio","@catalogId":"__ARC__","component":"Rating","max":5,"value":{"@path":"/priority"}},{"id":"submit_lbl","component":"Text","text":"Approve & Trigger Rollout"},{"id":"submit_btn","component":"Button","variant":"primary","child":"submit_lbl","action":{"event":{"name":"approve_deploy","context":{"service":{"@path":"/service"},"owner":{"@path":"/owner"},"canary":{"@path":"/canary"}}}}}]}}""".Replace("__ARC__", arc, StringComparison.Ordinal),
            ])),
            "products" => ("catalog", string.Join('\n',
            [
                """{"version":"1.0","createSurface":{"surfaceId":"catalog","catalogId":"__BASIC__"}}""".Replace("__BASIC__", basic, StringComparison.Ordinal),
                """{"version":"1.0","updateDataModel":{"surfaceId":"catalog","value":{"selected":"Arc Pro","seats":25}}}""",
                """{"version":"1.0","updateComponents":{"surfaceId":"catalog","components":[{"id":"root","component":"Column","children":["hdr","cards_row","foot"]},{"id":"hdr","@catalogId":"__ARC__","component":"Markdown","text":"### Recommended Plans\nAgent compared your **team size** against active usage telemetry."},{"id":"cards_row","component":"Row","children":["card_a","card_b"]},{"id":"card_a","component":"Card","child":"col_a"},{"id":"col_a","component":"Column","children":["m_a","d_a","btn_a"]},{"id":"m_a","@catalogId":"__ARC__","component":"Metric","label":"Arc Team","value":29,"prefix":"$","change":"per seat / mo"},{"id":"d_a","component":"Text","text":"Core components, Charts, Markdown & Mobile controls."},{"id":"lbl_a","component":"Text","text":"Select Team"},{"id":"btn_a","component":"Button","variant":"secondary","child":"lbl_a","action":{"event":{"name":"select_plan","context":{"plan":"Arc Team"}}}},{"id":"card_b","component":"Card","child":"col_b"},{"id":"col_b","component":"Column","children":["m_b","d_b","btn_b"]},{"id":"m_b","@catalogId":"__ARC__","component":"Metric","label":"Arc Enterprise","value":79,"prefix":"$","change":"Full 40-package suite"},{"id":"d_b","component":"Text","text":"Includes Dock, Ribbon, Workflow, DataGrid, Terminal, PDF & 3D."},{"id":"lbl_b","component":"Text","text":"Select Enterprise"},{"id":"btn_b","component":"Button","variant":"primary","child":"lbl_b","action":{"event":{"name":"select_plan","context":{"plan":"Arc Enterprise"}}}},{"id":"foot","@catalogId":"__ARC__","component":"Alert","tone":"info","title":"A2UI Catalog Binding","text":"Clicking either plan button dispatches a typed outbound event with bound context."}]}}""".Replace("__ARC__", arc, StringComparison.Ordinal),
            ])),
            _ => ("dash", string.Join('\n',
            [
                """{"version":"1.0","createSurface":{"surfaceId":"dash","catalogId":"__BASIC__"}}""".Replace("__BASIC__", basic, StringComparison.Ordinal),
                """{"version":"1.0","updateDataModel":{"surfaceId":"dash","value":{"score":4,"enabled":true,"note":"Agent-synced Q4 forecast","months":["Jan","Feb","Mar","Apr","May"],"sales":[120,185,240,310,365]}}}""",
                """{"version":"1.0","updateComponents":{"surfaceId":"dash","components":[{"id":"root","component":"Column","children":["arc_alert","row_top","arc_bar","card_controls","btn"]},{"id":"arc_alert","@catalogId":"__ARC__","component":"Alert","tone":"success","title":"A2UI v1.0 Dashboard Live","text":"Bound to Basic + Arc catalogs with live JSON Pointer two-way updates."},{"id":"row_top","component":"Row","children":["arc_metric","arc_md"]},{"id":"arc_metric","@catalogId":"__ARC__","component":"Metric","label":"Monthly Revenue","value":36540,"prefix":"$","change":"+22.4%"},{"id":"arc_md","@catalogId":"__ARC__","component":"Markdown","text":"### Agent Summary\nAll **4 regions** are trending above Q4 forecast."},{"id":"arc_bar","@catalogId":"__ARC__","component":"BarChart","title":"Monthly Growth","labels":{"@path":"/months"},"values":{"@path":"/sales"}},{"id":"card_controls","component":"Card","child":"ctrl_col"},{"id":"ctrl_col","component":"Column","children":["input","arc_switch","arc_rating"]},{"id":"input","component":"TextField","label":"Release Note","value":{"@path":"/note"}},{"id":"arc_switch","@catalogId":"__ARC__","component":"Switch","label":"Auto-scale workers","value":{"@path":"/enabled"}},{"id":"arc_rating","@catalogId":"__ARC__","component":"Rating","max":5,"value":{"@path":"/score"}},{"id":"btn_lbl","component":"Text","text":"Dispatch Agent Action"},{"id":"btn","component":"Button","variant":"primary","child":"btn_lbl","action":{"event":{"name":"approve_plan","context":{"note":{"@path":"/note"},"score":{"@path":"/score"}}}}}]}}""".Replace("__ARC__", arc, StringComparison.Ordinal),
            ])),
        };
    }

    private void LoadScenario(string key)
    {
        var (surfaceId, jsonl) = GetScenarioJsonl(key);
        _activeSurfaceId = surfaceId;
        _jsonlDraft.Value = jsonl;
        ApplyJsonl(jsonl);
    }

    private void ApplyJsonl(string jsonl)
    {
        _renderer = CreateRenderer();
        _renderer.ProcessJsonl(jsonl);
        _rev.Value = _rev.Peek() + 1;
    }

    protected override Node Build()
    {
        _ = _rev.Value;
        bool editorOpen = _showEditor.Value;

        var surfaceCard = new Div
        {
            Class = "w-full rounded-panel border border-border bg-surface p-4 shadow-resting",
            Children =
            [
                new A2UISurfaceView
                {
                    Renderer = _renderer,
                    SurfaceId = _activeSurfaceId,
                    ShowErrorPlaceholders = true,
                },
            ],
        };

        var mainNodes = new NodeList { surfaceCard };
        if (editorOpen)
        {
            mainNodes.Add(new Div
            {
                Class = "flex w-full flex-col gap-2 rounded-panel border border-border bg-surface p-3 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Live A2UI v1.0 JSONL Stream") { Class = "text-xs font-semibold text-foreground" },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Primary,
                                OnClick = _ =>
                                {
                                    ApplyJsonl(_jsonlDraft.Peek());
                                    _lastOutbound.Value = "Applied edited JSONL stream to live A2UISurfaceView.";
                                },
                                Children = [new UIText("Apply JSONL")],
                            },
                        ],
                    },
                    new Textarea
                    {
                        Rows = 12,
                        Value = _jsonlDraft.Value,
                        ValueChanged = v => _jsonlDraft.Value = v,
                        Class = "font-mono text-xs leading-relaxed",
                    },
                ],
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("dashboard", "Dashboard"),
                                new("form", "Approval Form"),
                                new("products", "Product Catalog"),
                            ],
                            Value = _scenario.Value,
                            ValueChanged = v =>
                            {
                                _scenario.Value = v;
                                LoadScenario(v);
                                _lastOutbound.Value = $"Switched to A2UI scenario: {v}.";
                            },
                        },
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
                                        if (_activeSurfaceId != "dash")
                                        {
                                            _scenario.Value = "dashboard";
                                            LoadScenario("dashboard");
                                        }
                                        _tick++;
                                        int boost = _tick * 25;
                                        _renderer.Process(
                                            string.Create(
                                                CultureInfo.InvariantCulture,
                                                $"{{\"version\":\"1.0\",\"updateDataModel\":{{\"surfaceId\":\"dash\",\"value\":{{\"score\":5,\"enabled\":true,\"note\":\"Stream update #{_tick}\",\"months\":[\"Jan\",\"Feb\",\"Mar\",\"Apr\",\"May\"],\"sales\":[{120 + boost},{185 + boost},{240 + boost},{310 + boost},{365 + boost}]}}}}}}"));
                                        _rev.Value++;
                                        Toasts?.Show(new ToastOptions { Title = "Streamed JSONL patch", Description = $"Dashboard tick #{_tick}", Tone = ToastTone.Info, DurationMs = 1600 });
                                    },
                                    Children = [new UIText("Stream Data Patch")],
                                },
                                new Switch
                                {
                                    Checked = editorOpen,
                                    CheckedChanged = v => _showEditor.Value = v,
                                    Label = "Edit JSONL",
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = editorOpen
                        ? "grid w-full grid-cols-1 xl:grid-cols-2 gap-3 items-start"
                        : "flex w-full flex-col",
                    Children = mainNodes,
                },
                new UIText(_lastOutbound.Value) { Class = "font-mono text-xs text-muted break-all" },
            ],
        };
    }
}

internal sealed partial class TerminalGalleryDemo : Component
{
    private readonly ManagedVtBackend _vt = new(columns: 78, rows: 16, maxScrollback: 300);
    private readonly State<int> _rev = new(0);
    private readonly State<string> _lastInput = new("Click a command chip to inject TrueColor ANSI / box-drawing / OSC sequences, or type directly into the terminal.");

    public ToastStore? Toasts { get; set; }

    public TerminalGalleryDemo()
    {
        FeedWelcome();
    }

    private void FeedWelcome()
    {
        _vt.Feed("\x1b]2;AwA.Arc.Terminal — zsh (78×16)\x07");
        _vt.Feed("\x1b[1;38;2;99;102;241m╭────────────────────────────────────────────────────────╮\x1b[0m\r\n");
        _vt.Feed("\x1b[1;38;2;99;102;241m│\x1b[0m \x1b[1;38;2;56;189;248mAwA.Arc.Terminal\x1b[0m · TrueColor · OSC 8 · CJK Wide Glyphs \x1b[1;38;2;99;102;241m│\x1b[0m\r\n");
        _vt.Feed("\x1b[1;38;2;99;102;241m╰────────────────────────────────────────────────────────╯\x1b[0m\r\n");
        _vt.Feed("\x1b]133;A\x07\x1b[32m➜\x1b[0m \x1b[36m~/code/AwA.Arc\x1b[0m \x1b[90m(main)\x1b[0m dotnet test --filter GallerySmokeTests\r\n");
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
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children =
                    [
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Feed("\r\n\x1b[32m➜\x1b[0m \x1b[33mdotnet test AwA.Arc.slnx\x1b[0m\r\n");
                                _vt.Feed("  ┌──────────────────────────────┬────────┬────────┐\r\n");
                                _vt.Feed("  │ Suite                        │ Status │ Time   │\r\n");
                                _vt.Feed("  ├──────────────────────────────┼────────┼────────┤\r\n");
                                _vt.Feed("  │ AwA.Arc.Productivity.Tests   │ \x1b[1;32mPASS\x1b[0m   │ 1.24s  │\r\n");
                                _vt.Feed("  │ AwA.Arc.MediaAndProtocol     │ \x1b[1;32mPASS\x1b[0m   │ 0.98s  │\r\n");
                                _vt.Feed("  └──────────────────────────────┴────────┴────────┘\r\n");
                                _rev.Value++;
                            },
                            Children = [new UIText("$ dotnet test")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Feed("\r\n\x1b[32m➜\x1b[0m \x1b[33mgit log --oneline --graph -n 3\x1b[0m\r\n");
                                _vt.Feed("\x1b[31m*\x1b[0m \x1b[33m8f3a1c2\x1b[0m (\x1b[1;36mHEAD -> main\x1b[0m) feat(gallery): refine application stages\r\n");
                                _vt.Feed("\x1b[31m*\x1b[0m \x1b[33m4b9e20d\x1b[0m perf(3d): DrawingSurface.InvalidatePaint viewport\r\n");
                                _vt.Feed("\x1b[31m*\x1b[0m \x1b[33m1a7c88e\x1b[0m feat(theme): wire Pixel theme & Geist fonts\r\n");
                                _rev.Value++;
                            },
                            Children = [new UIText("$ git log --graph")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Feed("\r\n\x1b[32m➜\x1b[0m \x1b[33msys-metrics --rgb\x1b[0m\r\n");
                                _vt.Feed("  CPU \x1b[38;2;74;222;128m████████████\x1b[38;2;71;85;105m░░░░░░░░\x1b[0m 61%  MEM \x1b[38;2;56;189;248m█████████\x1b[38;2;71;85;105m░░░░░░░░░░░\x1b[0m 44%\r\n");
                                _vt.Feed("  GPU \x1b[38;2;192;132;252m███████████████\x1b[38;2;71;85;105m░░░░░\x1b[0m 75%  FPS \x1b[1;38;2;250;204;21m120.0\x1b[0m\r\n");
                                _rev.Value++;
                            },
                            Children = [new UIText("$ sys-metrics")],
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ =>
                            {
                                _vt.Search("PASS");
                                _lastInput.Value = "Highlighted all scrollback matches for 'PASS'.";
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
                                _lastInput.Value = "Reset terminal screen buffer.";
                                _rev.Value++;
                            },
                            Children = [new UIText("Clear & Reset")],
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-x-auto",
                    Children =
                    [
                        new TerminalView
                        {
                            Backend = _vt,
                            ShowHeader = true,
                            Width = 760f,
                            Height = 330f,
                            OnData = bytes => _lastInput.Value = $"Key input ({bytes.Length} bytes): {Encoding.UTF8.GetString(bytes)}",
                            OnLinkClick = url =>
                            {
                                _lastInput.Value = $"OSC 8 hyperlink clicked: {url}";
                                Toasts?.Show(new ToastOptions { Title = "Terminal Hyperlink", Description = url, DurationMs = 2000 });
                            },
                        },
                    ],
                },
                new UIText(_lastInput.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class PdfViewerGalleryDemo : Component
{
    private readonly SimulatedPdfDocument _document = new(pageCount: 6);
    private readonly State<bool> _showSidebar = new(true);
    private readonly State<string> _status = new("Loaded 6-page SimulatedPdfDocument with Thumbnails, Outline, Search and Safe Links.");
    private PdfViewer? _viewer;

    public ToastStore? Toasts { get; set; }

    protected override void OnUnmount()
    {
        _document.Dispose();
    }

    protected override Node Build()
    {
        _viewer = new PdfViewer
        {
            Document = _document,
            ShowToolbar = true,
            ShowSidebar = _showSidebar.Value,
            Width = 760f,
            Height = 510f,
            OnPageChanged = p => _status.Value = $"Navigated to page {p + 1} of {_document.PageCount}.",
            OnExternalLinkClick = uri =>
            {
                _status.Value = $"Safe external link clicked: {uri}";
                Toasts?.Show(new ToastOptions { Title = "PDF link", Description = uri.ToString(), DurationMs = 2000 });
            },
            OnSelectionChanged = sel =>
            {
                if (!string.IsNullOrEmpty(sel)) _status.Value = $"Selected text: \"{sel}\"";
            },
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText($"{_document.PageCount} pages")] },
                                new UIText("SimulatedPdfDocument · Safe link policy active") { Class = "text-xs text-secondary" },
                            ],
                        },
                        new Switch
                        {
                            Checked = _showSidebar.Value,
                            CheckedChanged = v => _showSidebar.Value = v,
                            Label = "Navigation Sidebar",
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-x-auto flex justify-center",
                    Children = [_viewer],
                },
                new UIText(_status.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class AudioPlayerGalleryDemo : Component
{
    private static readonly byte[] s_chordWav = BuildToneWav(440f, 554.37f, 659.25f, seconds: 4, pulseHz: 0f);
    private static readonly byte[] s_chimeWav = BuildToneWav(523.25f, 659.25f, 783.99f, seconds: 3, pulseHz: 2.5f);
    private static readonly byte[] s_bassWav = BuildToneWav(146.83f, 220f, 293.66f, seconds: 5, pulseHz: 4.0f);

    private readonly State<string> _track = new("a-major");
    private readonly State<bool> _showWaveform = new(true);
    private readonly State<string> _stateLabel = new("Stopped");

    public ToastStore? Toasts { get; set; }

    private static byte[] BuildToneWav(float f1, float f2, float f3, int seconds, float pulseHz)
    {
        const int sampleRate = 16000;
        var samples = new float[sampleRate * seconds];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / sampleRate;
            float env = MathF.Min(1f, t * 4f) * MathF.Min(1f, (seconds - t) * 4f);
            float pulse = pulseHz > 0f ? 0.65f + 0.35f * MathF.Sin(2f * MathF.PI * pulseHz * t) : 1f;
            samples[i] = env * pulse * 0.25f * (
                MathF.Sin(2f * MathF.PI * f1 * t) +
                MathF.Sin(2f * MathF.PI * f2 * t) * 0.7f +
                MathF.Sin(2f * MathF.PI * f3 * t) * 0.5f);
        }
        return WavFile.Encode(samples, sampleRate, channels: 1);
    }

    protected override Node Build()
    {
        string key = _track.Value;
        (byte[] wav, string title, string subtitle) = key switch
        {
            "c-chime" => (s_chimeWav, "Arc Harmonic Chime (C5)", "16 kHz · 16-bit PCM WAV · 00:03"),
            "d-pulse" => (s_bassWav, "Lo-Fi Pulse Synth (D3)", "16 kHz · 16-bit PCM WAV · 00:05"),
            _ => (s_chordWav, "Arc Ambient Pad (A4)", "16 kHz · 16-bit PCM WAV · 00:04"),
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("a-major", "Ambient Pad (4s)"),
                                new("c-chime", "Harmonic Chime (3s)"),
                                new("d-pulse", "Pulse Synth (5s)"),
                            ],
                            Value = key,
                            ValueChanged = v => _track.Value = v,
                        },
                        new Switch
                        {
                            Checked = _showWaveform.Value,
                            CheckedChanged = v => _showWaveform.Value = v,
                            Label = "Waveform",
                        },
                        new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(_stateLabel.Value)] },
                    ],
                },
                new AudioPlayer
                {
                    Key = key,
                    Source = AudioSource.FromBytes(wav),
                    Title = title,
                    Subtitle = subtitle,
                    ShowWaveform = _showWaveform.Value,
                    Width = 560f,
                    OnStateChanged = s => _stateLabel.Value = s.ToString(),
                },
            ],
        };
    }
}

internal sealed partial class VideoPlayerGalleryDemo : Component
{
    private static readonly VideoTextTrack s_captionEn = VideoTextTrack.FromText(
        "WEBVTT\n\n" +
        "00:00:00.000 --> 00:00:18.000\n<b>Welcome</b> to <i>AwA.Arc.Video</i> — DrawingSurface playback\n\n" +
        "00:00:18.000 --> 00:00:38.000\nWebVTT styling, multi-language captions and SRT chapters.\n\n" +
        "00:00:38.000 --> 00:00:52.000\nAdaptive timeline scrubbing with speed and stretch controls.\n\n" +
        "00:00:52.000 --> 00:01:00.000\nNativeAOT cross-platform video pipeline on AwAUI.",
        VideoTextTrackKind.Captions,
        label: "English",
        language: "en",
        isDefault: true);

    private static readonly VideoTextTrack s_captionZh = VideoTextTrack.FromText(
        "WEBVTT\n\n" +
        "00:00:00.000 --> 00:00:18.000\n<b>欢迎体验</b> <i>AwA.Arc.Video</i> — 高性能 DrawingSurface 渲染\n\n" +
        "00:00:18.000 --> 00:00:38.000\n支持 WebVTT 富文本字幕、多语言切换与 SRT 章节标记。\n\n" +
        "00:00:38.000 --> 00:00:52.000\n支持倍速播放、进度条章节吸附与画面缩放模式。\n\n" +
        "00:00:52.000 --> 00:01:00.000\n基于 AwAUI 跨平台媒体架构，零外部依赖。",
        VideoTextTrackKind.Subtitles,
        label: "中文",
        language: "zh-CN");

    private static readonly VideoTextTrack s_chapterTrack = VideoTextTrack.FromText(
        "1\n00:00:00,000 --> 00:00:18,000\nOpening Overview\n\n" +
        "2\n00:00:18,000 --> 00:00:38,000\nCaption Pipeline\n\n" +
        "3\n00:00:38,000 --> 00:00:52,000\nAdaptive Playback\n\n" +
        "4\n00:00:52,000 --> 00:01:00,000\nWrap-up",
        VideoTextTrackKind.Chapters,
        label: "Chapters");

    private readonly IVideoPlayer _player = ArcVideo.CreatePlayer();
    private readonly State<VideoStretchMode> _stretch = new(VideoStretchMode.Contain);
    private readonly State<int> _rev = new(0);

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
        _ = _rev.Value;
        var currentChapter = VideoChapters.At(s_chapterTrack.Cues, _player.Position);

        var chapterPills = new NodeList();
        for (int i = 0; i < s_chapterTrack.Cues.Count; i++)
        {
            var cue = s_chapterTrack.Cues[i];
            bool active = ReferenceEquals(cue, currentChapter);
            chapterPills.Add(new ArcButton
            {
                Size = ControlSize.Small,
                Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                OnClick = _ =>
                {
                    _player.Seek(cue.Start + TimeSpan.FromMilliseconds(250));
                    _rev.Value = _rev.Peek() + 1;
                    Toasts?.Show(new ToastOptions { Title = $"Chapter {i + 1}", Description = cue.Text, DurationMs = 1500 });
                },
                Children = [new UIText($"{cue.Start:mm\\:ss} · {cue.Text}")],
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[680px] flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new UIText("WebVTT (EN / 中文) + SRT Chapters") { Class = "text-xs font-medium text-secondary" },
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options = [new("Contain", "Contain"), new("Cover", "Cover"), new("Fill", "Fill")],
                            Value = _stretch.Value.ToString(),
                            ValueChanged = v => _stretch.Value = Enum.Parse<VideoStretchMode>(v),
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-x-auto flex justify-center",
                    Children =
                    [
                        new VideoPlayer
                        {
                            Player = _player,
                            TextTracks = [s_captionEn, s_captionZh, s_chapterTrack],
                            Stretch = _stretch.Value,
                            Width = 680f,
                            Height = 360f,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = chapterPills,
                },
            ],
        };
    }
}

internal sealed partial class Graphics3DGalleryDemo : Component
{
    private readonly State<string> _modelPreset = new("assembly");
    private readonly State<string> _materialPreset = new("pbr");
    private readonly State<string> _cameraPreset = new("hero");
    private readonly State<string> _picked = new("Orbit by dragging, scroll to zoom, or click any mesh to test Raycaster picking.");

    private Group _currentModel;
    private string _builtKey = string.Empty;
    private ModelViewer? _viewer;

    public ToastStore? Toasts { get; set; }

    public Graphics3DGalleryDemo()
    {
        _currentModel = BuildModel("assembly", "pbr");
        _builtKey = "assembly|pbr";
    }

    private static StandardMaterial CreateMaterial(ColorF baseColor, string materialPreset) => materialPreset switch
    {
        "chrome" => new StandardMaterial { Color = baseColor, Metalness = 0.88f, Roughness = 0.14f },
        "clay" => new StandardMaterial { Color = baseColor, Metalness = 0.04f, Roughness = 0.84f },
        _ => new StandardMaterial { Color = baseColor, Metalness = 0.35f, Roughness = 0.28f },
    };

    private static Group BuildModel(string modelPreset, string materialPreset)
    {
        var group = new Group { Name = $"Arc3D_{modelPreset}" };

        if (modelPreset == "knot")
        {
            group.Add(new Mesh(
                new TorusGeometry(0.95f, 0.26f, 16, 32),
                CreateMaterial(new ColorF(0.32f, 0.56f, 0.98f), materialPreset))
            {
                Name = "OuterTorus",
                Rotation = Quaternion.CreateFromYawPitchRoll(0.45f, 0.55f, 0.2f),
            });
            group.Add(new Mesh(
                new TorusGeometry(0.55f, 0.16f, 14, 24),
                CreateMaterial(new ColorF(0.95f, 0.52f, 0.22f), materialPreset))
            {
                Name = "InnerRing",
                Rotation = Quaternion.CreateFromYawPitchRoll(-0.6f, 1.15f, 0.3f),
            });
            group.Add(new Mesh(
                new SphereGeometry(0.32f, 20, 14),
                CreateMaterial(new ColorF(0.20f, 0.82f, 0.58f), materialPreset))
            {
                Name = "CoreOrb",
            });
            return group;
        }

        if (modelPreset == "pillars")
        {
            group.Add(new Mesh(
                new BoxGeometry(2.8f, 0.18f, 1.8f),
                CreateMaterial(new ColorF(0.42f, 0.46f, 0.54f), materialPreset))
            {
                Name = "BasePlinth",
                Position = new Vector3(0f, -0.78f, 0f),
            });
            group.Add(new Mesh(
                new BoxGeometry(0.52f, 1.55f, 0.52f),
                CreateMaterial(new ColorF(0.24f, 0.58f, 0.96f), materialPreset))
            {
                Name = "PillarLeft",
                Position = new Vector3(-0.85f, 0.08f, 0f),
            });
            group.Add(new Mesh(
                new BoxGeometry(0.56f, 1.95f, 0.56f),
                CreateMaterial(new ColorF(0.94f, 0.44f, 0.26f), materialPreset))
            {
                Name = "PillarCenter",
                Position = new Vector3(0f, 0.28f, -0.1f),
            });
            group.Add(new Mesh(
                new BoxGeometry(0.52f, 1.25f, 0.52f),
                CreateMaterial(new ColorF(0.18f, 0.78f, 0.54f), materialPreset))
            {
                Name = "PillarRight",
                Position = new Vector3(0.85f, -0.07f, 0.1f),
            });
            return group;
        }

        // Default: Solar Assembly
        group.Add(new Mesh(
            new SphereGeometry(0.85f, 24, 16),
            CreateMaterial(new ColorF(0.24f, 0.56f, 0.96f), materialPreset))
        {
            Name = "CobaltSphere",
            Position = new Vector3(-0.75f, 0.25f, 0f),
        });
        group.Add(new Mesh(
            new BoxGeometry(1.12f, 1.12f, 1.12f),
            CreateMaterial(new ColorF(0.95f, 0.42f, 0.24f), materialPreset))
        {
            Name = "CoralCube",
            Position = new Vector3(0.85f, 0.05f, 0.2f),
            Rotation = Quaternion.CreateFromYawPitchRoll(0.65f, 0.35f, 0.15f),
        });
        group.Add(new Mesh(
            new TorusGeometry(0.65f, 0.2f, 12, 24),
            CreateMaterial(new ColorF(0.18f, 0.80f, 0.55f), materialPreset))
        {
            Name = "EmeraldTorus",
            Position = new Vector3(0f, -0.75f, 0.4f),
            Rotation = Quaternion.CreateFromYawPitchRoll(0.2f, 1.1f, 0f),
        });
        return group;
    }

    private void ApplyCameraPreset(string preset)
    {
        _cameraPreset.Value = preset;
        if (_viewer is null) return;
        switch (preset)
        {
            case "front":
                _viewer.SetCameraView(new Vector3(0f, 0.15f, 4.4f), Vector3.Zero);
                break;
            case "top":
                _viewer.SetCameraView(new Vector3(0.01f, 4.8f, 0.45f), Vector3.Zero);
                break;
            case "iso":
                _viewer.SetCameraView(new Vector3(3.1f, 2.6f, 3.1f), Vector3.Zero);
                break;
            default:
                _viewer.ResetCamera();
                break;
        }
    }

    protected override Node Build()
    {
        string mPreset = _modelPreset.Value;
        string matPreset = _materialPreset.Value;
        string key = $"{mPreset}|{matPreset}";
        if (!string.Equals(_builtKey, key, StringComparison.Ordinal))
        {
            _builtKey = key;
            _currentModel = BuildModel(mPreset, matPreset);
        }

        _viewer ??= new ModelViewer
        {
            DefaultPreset = ModelViewerEnvironmentPreset.Studio,
            Width = 700f,
            Height = 390f,
            OnPick = hit =>
            {
                _picked.Value = hit is { } h && h.Object is { } obj
                    ? $"Raycaster hit: {obj.Name} (distance {h.Distance:F2})"
                    : "Raycaster: background clicked";
            },
        };
        _viewer.Model = _currentModel;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[700px] flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("assembly", "Assembly"),
                                new("knot", "Torus Cluster"),
                                new("pillars", "Pillars"),
                            ],
                            Value = mPreset,
                            ValueChanged = v => _modelPreset.Value = v,
                        },
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("pbr", "Studio PBR"),
                                new("chrome", "Chrome"),
                                new("clay", "Matte Clay"),
                            ],
                            Value = matPreset,
                            ValueChanged = v => _materialPreset.Value = v,
                        },
                        new SegmentedControl
                        {
                            Size = ControlSize.Small,
                            Options =
                            [
                                new("hero", "Hero"),
                                new("front", "Front"),
                                new("top", "Top"),
                                new("iso", "Isometric"),
                            ],
                            Value = _cameraPreset.Value,
                            ValueChanged = ApplyCameraPreset,
                        },
                    ],
                },
                new Div
                {
                    Class = "w-full overflow-x-auto flex justify-center",
                    Children = [_viewer],
                },
                new UIText(_picked.Value) { Class = "text-xs text-muted" },
            ],
        };
    }
}

internal sealed partial class RawViewport3DGalleryDemo : Component
{
    private readonly Scene _scene = new();
    private readonly PerspectiveCamera _camera = new(45f, 620f / 280f, 0.1f, 100f);
    private readonly OrbitControls _orbit;
    private readonly State<bool> _wireframe = new(false);

    public RawViewport3DGalleryDemo()
    {
        _scene.Background = new ColorF(0.06f, 0.08f, 0.13f);
        _scene.Add(new HemisphereLight(new ColorF(0.92f, 0.96f, 1f), new ColorF(0.14f, 0.16f, 0.24f), 0.85f));
        _scene.Add(new DirectionalLight(new ColorF(1f, 0.94f, 0.86f), 1.9f) { Position = new Vector3(3.5f, 5f, 4f) });
        _scene.Add(new Mesh(
            new TorusGeometry(0.85f, 0.28f, 16, 28),
            new StandardMaterial { Color = new ColorF(0.38f, 0.62f, 0.98f), Metalness = 0.55f, Roughness = 0.22f })
        {
            Name = "DirectTorus",
            Rotation = Quaternion.CreateFromYawPitchRoll(0.55f, 0.65f, 0f),
        });
        _camera.Position = new Vector3(0f, 1.2f, 3.4f);
        _orbit = new OrbitControls(_camera) { EnableDamping = false };
        _orbit.Update(1f / 60f);
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Switch
                {
                    Checked = _wireframe.Value,
                    CheckedChanged = v => _wireframe.Value = v,
                    Label = "Wireframe mode",
                },
                new Div
                {
                    Class = "overflow-hidden rounded-panel border border-border shadow-resting",
                    Children =
                    [
                        new Viewport3D
                        {
                            Scene = _scene,
                            Camera = _camera,
                            Orbit = _orbit,
                            Wireframe = _wireframe.Value,
                            Width = 620f,
                            Height = 280f,
                        },
                    ],
                },
            ],
        };
    }
}
