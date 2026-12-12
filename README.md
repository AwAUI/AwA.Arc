# AwA.Arc

English | [简体中文](README.zh-CN.md)

[![CI](https://github.com/AwAUI/AwA.Arc/actions/workflows/ci.yml/badge.svg)](https://github.com/AwAUI/AwA.Arc/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)](global.json)

**The visual language and spring motion of [Arc](https://uiarc.dev), built as native [AwAUI](https://github.com/AwAUI/AwAUI) components on Tailwind v4 and CVA.**

Inspired by the architecture and design of [AtomUI.Arc (TKCode.Arc)](https://github.com/AIDotNet/TKCode.Arc), AwA.Arc brings Arc's complete design system to AwAUI across **41 modular packages** — from 120+ core components across 22+ categories and Pro/Special/AI controls to 153 page-level blocks and whole screens, mobile touch components, bundled OFL font families, a Monaco-derived code editor with LSP, StreamMark streaming Markdown (Mermaid, RaTeX math, TextMate), productivity workspaces (Dock, Ribbon, Workflow, RichTextEditor, DataGrid), and protocol/media/3D engines (A2UI 1.0, Terminal, PDF, Audio, Video, Graphics3D).

## Why AwA.Arc

- **Native AwAUI + Tailwind v4 + CVA.** Every control is a native AwAUI component styled with compiled Tailwind v4 utilities (`bg-surface`, `text-foreground`, `border-border`, `rounded-control`, `shadow-floating`) backed by `--arc-*` CSS custom properties and CVA variants.
- **Perceptual OKLCH color system.** Full OKLCH / OKLab gamut mapping (`Oklch`, `ArcColor`, `ArcPaletteGenerator`, `ArcPalette`) with 8 built-in accent presets (`Neutral`, `Violet`, `Blue`, `Green`, `Amber`, `Orange`, `Coral`, `Rose`) and dynamic 10-step derivation from any custom seed color.
- **Physics spring motion.** Built-in spring solver (`Springs`, `SpringSpec`, `MotionValue`) with CSS Easing 2 `linear(...)` baking, velocity-preserving `UIClock` animation, gesture physics (`RubberBand`, `MomentumProjector`), and app-wide `Full` / `Reduced` / `Off` motion levels.
- **Modular & NativeAOT ready.** All 41 library packages target `net10.0;net11.0` with `IsAotCompatible=true` and `IsTrimmable=true`, and zero runtime reflection.
- **Full-product breadth.** Go from individual buttons and inputs to entire AI chat surfaces, analytics dashboards, IDE docking workspaces, workflow canvases, spreadsheets, code editors, terminals, PDF/media viewers, and 3D viewports under one token system.

## Quick Start

Register the Arc stylesheets and controls in your AwAUI `Application.Initialize()`, then attach `ArcTheme` to your `UIRoot`:

```csharp
using AwA.Arc;
using AwAUI;
using AwAUI.UI;

public sealed class MyApp : Application
{
    public override void Initialize()
    {
        ArcControls.Register();
        ArcTheme.Register();
    }
}
```

Compose declarative UI using flat `AwA.Arc` component types:

```csharp
using AwA.Arc;
using AwAUI.UI;

public sealed class WelcomeView : Component
{
    protected override Node Build() =>
        new Card(
            new CardHeader(
                new CardTitle("Deploy release"),
                new CardDescription("Ship build v0.1.0 with zero downtime.")),
            new CardContent(
                new Badge("NativeAOT Ready"),
                new Button("Publish") { Variant = ButtonVariant.Primary }));
}
```

Additional packages register their Tailwind stylesheets in `Initialize()` via their companion registrar (`ArcProControls.Register()`, `ArcAdvancedChartsControls.Register()`, `ArcSpecialControls.Register()`, `ArcSpecialAiControls.Register()`, `ArcBlocksControls.Register()`, `ArcMobileControls.Register()`, `ArcDockControls.Register()`, `ArcRibbonControls.Register()`, `ArcWorkflowControls.Register()`, `ArcRichTextEditorControls.Register()`, `ArcDataGridControls.Register()`, `ArcHighlighting.Enable()`, etc.).

## Theme Switching

Attach `ArcTheme` to a `UIRoot` (or scoped `Element`) and update appearance, accent, density, corner style, pixel theme, or motion level live at runtime:

```csharp
using AwA.Arc;
using AwA.Arc.Themes.Corners;
using AwA.Arc.Themes.Pixel;
using AwAUI.UI;

// Bind the root element once after mount
ArcTheme.Attach(root);

// Switch Light/Dark, accent preset (or hex seed), density, corners, and motion
ArcTheme.Apply(t => t
    .Dark()
    .Accent(ArcAccentPreset.Violet)   // or .Accent("#6366F1")
    .Compact()
    .HalfCorners()                    // or .SquareCorners() / .Corners(ArcCornerStyle.Scale(0.75))
    .Motion(ArcMotionLevel.Full));    // Full | Reduced | Off

// Switch to the Sweetie-16 inspired Pixel theme (token overrides + crisp pixel rendering)
ArcTheme.Apply(t => t.Pixel(ArcAppearance.Dark));
ArcPixelRendering.Apply(root, on: true);

// Restore default Arc styling
ArcPixelRendering.Apply(root, on: false);
ArcTheme.Apply(t => t.ClearPixel().Light().Accent(ArcAccentPreset.Neutral));
```

## Packages (62 Total)

All 62 library packages under `src/` share one version and target `net10.0;net11.0` with NativeAOT and trimming enabled.

### Core, Theming & Fonts (5)

| Package | Contents |
|---|---|
| `AwA.Arc.Core` | OKLCH / OKLab color math & 10-step palette generator, 8 accent presets, `ArcDesignTokens`, reactive `ArcThemeManager` / `ArcTheme`, physics spring engine (`Springs`, `MotionValue`), gesture physics (`RubberBand`, `MomentumProjector`), text/number primitives (`ArcFormatting`, `WordDiff`, `WordPacer`), `ArcMarkdownRenderer` bridge, and 222 built-in Lucide SVG icons (`ArcIcons`). |
| `AwA.Arc.Fonts` | Embedded SIL OFL 1.1 open-source typography (`Geist`, `Geist Mono`) with AwAUI font collection registration helpers (`ArcFontCollections`). |
| `AwA.Arc.Fonts.Pixel` | Optional embedded pixel fonts (`Silkscreen`, `VT323`, SIL OFL 1.1) for the Arc Pixel theme (`ArcPixelFonts`, `UseArcPixelFonts()`). |
| `AwA.Arc.Themes.Corners` | Global corner style overrides (`ArcCornerStyle.Default`, `Half`, `Square`, `Scale(factor)`) and fluent `ArcThemeBuilder` extensions (`HalfCorners()`, `SquareCorners()`, `Corners(...)`). |
| `AwA.Arc.Themes.Pixel` | Retro pixel-art theme via token overrides only: Sweetie-16 inspired Light/Dark 16-color palettes, square corners, hard zero-blur offset shadows, pixel font stacks, and `ArcPixelRendering` (`image-rendering: pixelated`). |

### Core Components, Pro, Charts & Visuals (9)

| Package | Contents |
|---|---|
| `AwA.Arc` | Umbrella package referencing `AwA.Arc.Primitives`, `AwA.Arc.Charts`, `AwA.Arc.Tables`, and `AwA.Arc.Extras` (all sharing `namespace AwA.Arc`). |
| `AwA.Arc.Primitives` | Core UI primitives used as the lightweight base across Arc packages: Buttons, Gestures, Menus, TextFields, SpecialInputs, Selects, Toggles, Sliders, Pickers, Navigation, Expand, Overlays, Messages, Progress, Avatars, Cards, TextEffects, Forms, Window/Content, Layout, `AnimatedCounter`, and `CodeBlock`. |
| `AwA.Arc.Charts` | Core data visualization charts: `ActivityHeatmap`, `BarChart`, `BrushChart`, `DonutChart`, `Gauge`, `LineChart`, `Ridgeline`, `SlopeChart`, `Sparkline`, `Streamgraph`, `Treemap`, and `WaffleChart`. |
| `AwA.Arc.Tables` | Structured data views: `Table`, `TreeTable`, `TreeView`, `ReorderableList`, `JsonViewer`, `FilterToolbar`, `TextFilterBox`, and `NumberFilterBox`. |
| `AwA.Arc.Extras` | Composite UI kits: Activity (`Timeline`, `CommentThread`), Media (`Carousel`, `CardStack`, `ImageCompare`, `PageViewer`), Editors (`FileDropzone`, `PropertyGrid`, `SignaturePad`), and Illustrations (`DataFlow`, `MultiRegionFailover`, `PaymentFlow`, `VectorSearch`). |
| `AwA.Arc.Pro` | Extended interactive components: `PresenceStack`, `SplitBar`, `AvatarUpload` (with crop), `MegaMenuMorph`, `ShareAccess`, and `EmojiPicker`. |
| `AwA.Arc.AdvancedCharts` | **10 advanced data visualizations & grid**: `Beeswarm`, `ChordDiagram`, `DataGrid`, `FunnelChart`, `RaceBarChart`, `RadarChart`, `RealtimeStream`, `SankeyFlow`, `SunburstChart`, and `WindRoseChart`. |
| `AwA.Arc.QrCode` | Zero-dependency ISO/IEC 18004 QR encoder (`QrEncoder`, versions 1–40, payload helpers, SVG export) and `QrCode` component with styled modules, center logo safe cutout, and status overlays. |
| `AwA.Arc.GradientMesh` | Interactive multi-point `GradientMesh` canvas, mesh interpolation math, swatch presets, and CSS/SVG exporter. |

### Markdown, Chat & StreamMark Engine (7)

| Package | Contents |
|---|---|
| `AwA.Arc.Markdown` | Streaming `Markdown` component built on StreamMark with Arc typography tokens and pluggable code syntax highlighting. |
| `AwA.Arc.Chat` | Conversational UI kit: `ChatThread`, `ChatComposer`, file attachments, drafts, participants, and message reactions. |
| `AwA.Arc.StreamMark` | Standalone incremental streaming Markdown engine (`MarkdownView`, `MarkdownStream`, virtualized `TranscriptView`) with C# port of `remend` incomplete-token repair and zero Markdig dependency. |
| `AwA.Arc.StreamMark.Mermaid` | Pure-managed Mermaid diagram plugin powered by `Mermaider` → CSS color resolution → native AwAUI `SvgDocument` vector rendering (zero Skia, zero browser). |
| `AwA.Arc.StreamMark.RaTeX` | Managed LaTeX math plugin over `libratex_ffi` (RaTeX) with embedded KaTeX OpenType math fonts rendered directly via AwAUI glyph runs and vector paths. Pair with a platform native package. |
| `AwA.Arc.StreamMark.RaTeX.Native.osx-arm64` | Native macOS arm64 RaTeX FFI binary (`libratex_ffi.dylib`) for `AwA.Arc.StreamMark.RaTeX`. |
| `AwA.Arc.StreamMark.TextMate` | Incremental TextMate syntax highlighting plugin for StreamMark using `TextMateSharp` and `TextMateSharp.Grammars`. |

### Code Editor, LSP & Syntax Highlighting (7)

| Package | Contents |
|---|---|
| `AwA.Arc.Editor` | Pure .NET code editor engine modeled on Monaco / VS Code: piece-tree text buffer, undo/redo stack, multi-cursor, folding, bracket pair colorization, decorations, diff algorithms, fuzzy filters, find/replace, and language feature registries. |
| `AwA.Arc.Editor.Controls` | Native AwAUI code editor UI controls (decoupled from LSP and Markdown): viewport rendering, minimap, gutter, inline widgets, hover/suggest popups, peek view, and diff view. |
| `AwA.Arc.Editor.Controls.Lsp` | Optional bridge package connecting `CodeEditor` to `LanguageClient` (`AttachLanguageClient`). |
| `AwA.Arc.Editor.Lsp` | Language Server Protocol (LSP) client integration bridging diagnostics, completion, hover, signature help, definitions, references, code actions, rename, formatting, and semantic tokens to `AwA.Arc.Editor`. |
| `AwA.Arc.Monarch` | Pure .NET Monarch tokenizer engine plus 21 mainstream core language grammars (C#, JS, TS, HTML, CSS, SCSS, XML, YAML, Markdown, Python, SQL, Shell, Rust, Go, C/C++, Java, Dockerfile, GraphQL, Razor, INI). |
| `AwA.Arc.Monarch.Languages.Extra` | Optional extended grammar pack adding 68 additional Monaco Monarch languages (`MonarchExtraLanguages.Register()`). |
| `AwA.Arc.Highlighting` | Pure .NET syntax highlighting integration (`ArcHighlighting.Enable()`) wiring `AwA.Arc.Monarch` tokenizers into `CodeBlock`, `RichTextEditor`, and `Markdown` without native dependencies. |

### Special Effects & AI Components (12)

| Package | Contents |
|---|---|
| `AwA.Arc.Special.Core` | Shared styling, color, spring, and canvas drawing helpers for `AwA.Arc.Special.*` and `AwA.Arc.Special.Ai.*`. |
| `AwA.Arc.Special` | Umbrella package referencing `AwA.Arc.Special.Motion`, `AwA.Arc.Special.Surfaces`, and `AwA.Arc.Special.Visuals` (**70 rich interactive & motion components**). |
| `AwA.Arc.Special.Motion` | Loaders, cursor effects (`DotGrid`, `GravityWell`, `InkFluid`), kinetic typography, and playful physics components. |
| `AwA.Arc.Special.Surfaces` | Docks & tabs (`ToolDock`, `LiquidTabBar`, `MorphNav`, `OrbitMenu`, `ShareSheet`), surfaces (`ControlCenter`, `SheetStack`, `WalletStack`), glass cards, navigation, overlays, and messages. |
| `AwA.Arc.Special.Visuals` | Interactive illustrations, galleries (`CoverFlow`, `LightboxGallery`), audio/video widgets (`NowPlaying`, `VoiceOrb`, `VoiceRecorder`), data visualizers, and specialty sliders. |
| `AwA.Arc.Special.Growth` | 7 SaaS growth & conversion widgets (`LiveVisitors`, `ReferralCard`, `TeamSwitcher`, `UpgradePrompt`, `TrialBanner`, `SocialProofToast`, `InstallSnippet`). |
| `AwA.Arc.Special.Ai` | Umbrella package referencing all `AwA.Arc.Special.Ai.*` AI interactive packages (plus `AwA.Arc.Special.Growth`). |
| `AwA.Arc.Special.Ai.Agents` | Agent orchestration & execution explainers (`ToolCall`, `AgentPlan`, `AgentTimeline`, `AiWorkflow`, `AgentStatus`, `AgentHandoff`, `AgentCursor`, `ReasoningBlock`). |
| `AwA.Arc.Special.Ai.Writing` | Prompt, writing, and inline assistance widgets (`GhostText`, `CodeSuggestion`, `AiCommandPalette`, `StarterPrompts`, `ToneTuner`, `AiTranslate`, `TldrToggle`, `ReplyDraft`, `MeetingSummary`, `SmartFormFill`, `ResponseFeedback`, `SourceCards`). |
| `AwA.Arc.Special.Ai.Ops` | Model ops, telemetry, and data workflows (`ProviderStatus`, `ProviderKeys`, `TrainingRun`, `ContextWindow`, `GenerationStats`, `ModelCard`, `LlmCostCalculator`, `ConnectorSetup`, `AskYourData`, `EnrichColumn`, `PiiRedaction`, `TicketRouter`). |
| `AwA.Arc.Special.Ai.Multimodal` | Voice, vision, and multimodal widgets (`DictationButton`, `SpeechPlayer`, `ImageGeneration`, `ImageReveal`, `SketchToImage`, `DesignToCode`). |
| `AwA.Arc.Special.Ai.Mascots` | Animated AI mascots & ambient spark widgets (`AiMascot`, `CubeMascot`, `GhostMascot`, `PixelMascot`, `AiSpark`, `BuildingBlocks`). |

### Blocks, Whole Screens & Mobile (11)

| Package | Contents |
|---|---|
| `AwA.Arc.Blocks` | Umbrella package registering all `AwA.Arc.Blocks.*` stylesheets and providing the AOT-safe `BlockRegistry` factory across all **153 blocks and whole screens** (145 primary + 8 companions). |
| `AwA.Arc.Blocks.Core` | Shared block catalog metadata (`BlockCatalog`, `BlockGroup`, `BlockInfo`), accessibility announcers, and shared models/styles. |
| `AwA.Arc.Blocks.Ai` | 31 AI & Agent blocks: `AiChat`, `AiComposer`, `AiAnswer`, `ModelPicker` (+ companions), `ModelArena`, `PromptStudio`, `DocumentExtraction`, `AgentRun`, `AgentOrchestrator`, `McpServers`, `KnowledgeBase`, `EvalSuite`, `AgentBuilder`, `AgentGallery`, and more. |
| `AwA.Arc.Blocks.Analytics` | 22 analytics, finance, line-chart & showpiece blocks: `KpiDrilldown`, `MetricExplorer`, `RevenueExplorer`, `MrrWaterfall`, `CohortRetention`, `PivotBuilder`, `ChoroplethExplorer`, `HorizonChart`, `BudgetVariance`, `ActivityTerrain`, `RevenueGlobe`, `CustomerGalaxy`, `ExplodedView`, and more. |
| `AwA.Arc.Blocks.App` | App shell, authentication, settings, billing/pricing, onboarding, notifications, command palette, search, and workspace blocks (`Sidebar`, `CommandPalette`, `InboxSidebar`, `DocsSidebar`, `EmptyStates`, and more). |
| `AwA.Arc.Blocks.Marketing` | Marketing, landing, commerce & content blocks: heroes (`HeroSignup`, `AuroraHero`), feature bento/comparison/scroll story, social proof (`LogoMarquee`, `StatsBand`), pricing, checkout/wallet/seat map/delivery tracker, FAQ, changelog, blog grid, headers, and footers. |
| `AwA.Arc.Blocks.Screens` | Umbrella package referencing `AwA.Arc.Blocks.Screens.Commerce`, `AwA.Arc.Blocks.Screens.Support`, and `AwA.Arc.Blocks.Screens.Workspace` (14 whole-screen compositions). |
| `AwA.Arc.Blocks.Screens.Commerce` | Commerce & People whole-screen compositions: `ProductListing`, `ProductDetail`, `InvoiceStudio`, and `TeamDirectory`. |
| `AwA.Arc.Blocks.Screens.Support` | Support & Calendar whole-screen compositions: `InboxTriage`, `SupportConversation`, `HelpCenter`, `MonthCalendar`, and `WeekCalendar`. |
| `AwA.Arc.Blocks.Screens.Workspace` | Projects & Dashboards whole-screen compositions: `MetricsDashboard`, `MarketTerminal`, `KanbanBoard`, `ProjectBoard`, and `GanttTimeline`. |
| `AwA.Arc.Mobile` | **36 touch-first mobile components** with 44px touch targets: mobile buttons, sheets, tab bars, navigation bars, `PullToRefresh`, `InfiniteScroll`, `CarouselPager`, `ListGroup` / `ListCell` / `ListItem`, swipeable rows, and mobile pickers. |

### Productivity & Workspace Controls (5)

| Package | Contents |
|---|---|
| `AwA.Arc.Dock` | IDE-style docking system: tab groups, resizable splits, auto-hide strips/flyouts, floating windows/cards, keyboard pane switcher, and JSON layout serialization. |
| `AwA.Arc.Ribbon` | Office-style responsive Ribbon with tabs, adaptive command groups that collapse gracefully as width shrinks, and a Quick Access Toolbar. |
| `AwA.Arc.Workflow` | Visual node-graph & workflow canvas with ports, edges, pan/zoom, auto-layout (`WorkflowAutoLayout`), undo/redo, and JSON DTO serialization. |
| `AwA.Arc.RichTextEditor` | Block-based rich text editor with document engine, formatting toolbar, clipboard fragment support, and syntax-highlighted code blocks. |
| `AwA.Arc.DataGrid` | Spreadsheet-grade `DataGrid` with range selection, inline edit sessions, fill series handle, find controller, undo/redo command stack, and TSV/CSV clipboard integration. |

### Protocols, Media & 3D (6)

| Package | Contents |
|---|---|
| `AwA.Arc.A2UI` | Full **A2UI 1.0** agent-driven UI protocol renderer: JSON Pointer (`RFC 6901`) data model, message validator, basic & Arc component catalogs, reactive data bindings, and accessibility mapping. |
| `AwA.Arc.Terminal` | `TerminalView` with pluggable `ITerminalBackend` contract (supporting native backends such as `libghostty-vt` / PTY hosts) plus a built-in pure-managed VT100/ANSI emulator (`ManagedVtBackend`), search highlights, and input encoder. |
| `AwA.Arc.Pdf` | `PdfViewer` with thumbnails, outline, search, links, and pluggable `IPdfBackend` abstraction (PDFium / pdf.js / simulated backend for headless testing). |
| `AwA.Arc.Audio` | `IAudioPlayer` / `AudioPlayer` playback controls and pluggable audio backend contract (miniaudio / platform / deterministic `SimulatedAudioBackend`). |
| `AwA.Arc.Video` | `VideoPlayer`, `VideoSurface`, chapter markers (`VideoChapters`), and WebVTT/SRT caption parser & overlay layer (`VideoCaptionLayer`) with pluggable playback backends. |
| `AwA.Arc.Graphics3D` | Standalone .NET 3D engine & AwAUI viewport controls: scene graph, PBR materials, lights, shadows, animations, raycasting, `OrbitControls`, glTF loader with pure-managed `DracoDecoder`, `MeshoptDecoder`, `Ktx2Decoder` (Basis Universal ETC1S/UASTC + Zstandard), and earcut polygon triangulation. |

## Test Suites (7 Projects, 557+ Tests)

| Test Project | Coverage |
|---|---|
| `tests/AwA.Arc.Core.Tests` | Core algorithms: OKLCH/OKLab gamut math, 8 accent presets & 10-step palette derivation, spring solver & `MotionValue`, corner styles, pixel presets, gesture physics, formatting, `WordDiff`/`WordPacer`, and `ArcIcons`. |
| `tests/AwA.Arc.Tests` | Headless UI component tests, interaction flows, and `SoftwareRenderBackend` pixel-rendering verification across `AwA.Arc`, `AwA.Arc.Pro`, and `AwA.Arc.AdvancedCharts`. |
| `tests/AwA.Arc.Track3.Tests` | `AwA.Arc.QrCode`, `AwA.Arc.GradientMesh`, `AwA.Arc.Monarch`, `AwA.Arc.Highlighting`, `AwA.Arc.StreamMark` (+ Mermaid/RaTeX/TextMate), `AwA.Arc.Markdown`, `AwA.Arc.Chat`, and `AwA.Arc.Editor` (+ Controls/Lsp). |
| `tests/AwA.Arc.Productivity.Tests` | `AwA.Arc.Dock`, `AwA.Arc.Ribbon`, `AwA.Arc.Workflow`, `AwA.Arc.RichTextEditor`, and `AwA.Arc.DataGrid`. |
| `tests/AwA.Arc.Special.Tests` | All 70 `AwA.Arc.Special` and 51 `AwA.Arc.Special.Ai` interactive components & AI explainers. |
| `tests/AwA.Arc.BlocksAndMobile.Tests` | `BlockRegistry` instantiation & rendering across all 153 `AwA.Arc.Blocks.*` blocks/screens and all 36 `AwA.Arc.Mobile` components. |
| `tests/AwA.Arc.MediaAndProtocol.Tests` | `AwA.Arc.A2UI` 1.0 conformance, `AwA.Arc.Terminal`, `AwA.Arc.Pdf`, `AwA.Arc.Audio`, `AwA.Arc.Video`, and `AwA.Arc.Graphics3D` (scene, raycasting, Draco/Meshopt/KTX2/Zstd decoders). |

## Build, Test & Run the Gallery

Building requires the **.NET 11 SDK** (pinned in [`global.json`](global.json)) and a sibling checkout of [AwAUI](https://github.com/AwAUI/AwAUI) at `../AwAUI` (overrideable via `-p:AwAUIRoot=/path/to/AwAUI/`):

```bash
# Clone AwAUI alongside AwA.Arc (if not already present)
git clone --depth 1 https://github.com/AwAUI/AwAUI.git ../AwAUI

# Build the entire 71-project solution (62 libraries + 2 gallery projects + 7 test suites)
dotnet build AwA.Arc.slnx

# Or specify a custom AwAUI checkout path
dotnet build AwA.Arc.slnx -p:AwAUIRoot=/path/to/AwAUI/

# Run all 7 test suites (557+ tests)
dotnet test AwA.Arc.slnx

# Run a single test suite
dotnet test tests/AwA.Arc.Core.Tests
```

### Interactive Desktop Gallery

Launch `samples/AwA.Arc.Gallery.Desktop` (macOS / Windows / Linux) with the live top bar for toggling Light/Dark appearance, accent presets, density, corner presets, and motion levels:

```bash
# Default GPU renderer
dotnet run --project samples/AwA.Arc.Gallery.Desktop

# Start in Dark mode with DevTools panel open (also toggleable via F12)
dotnet run --project samples/AwA.Arc.Gallery.Desktop -- --dark --devtools

# Force software renderer or jump directly to a specific page
dotnet run --project samples/AwA.Arc.Gallery.Desktop -- --software --page buttons
```

## Repository Layout

| Path | Description |
|---|---|
| `src/` | All 62 modular `AwA.Arc.*` library packages (`net10.0;net11.0`, NativeAOT & trimming ready). |
| `samples/AwA.Arc.Gallery` | Cross-platform interactive component gallery application. |
| `samples/AwA.Arc.Gallery.Desktop` | Desktop host for macOS, Windows, and Linux (`--dark`, `--devtools`, `--software`, `--page`). |
| `tests/` | 7 xUnit test suites covering core math, headless UI rendering, productivity, special/AI, blocks/mobile, and media/protocol packages. |
| `.github/workflows/ci.yml` | Cross-platform GitHub Actions CI (`ubuntu-latest` & `macos-latest`). |

## License

MIT License — see [LICENSE](LICENSE).

For open-source attributions, font licenses, and third-party notices (Arc, TKCode.Arc, Lucide, `@ant-design/colors`, AwAUI, StreamMark, `remend`, RaTeX & KaTeX fonts, Mermaider, TextMateSharp & Oniguruma, Visual Studio Code / Monaco / Monarch, Sweetie-16 palette, A2UI 1.0, three.js, earcut, meshoptimizer, Draco, Basis Universal, and Zstandard), see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
