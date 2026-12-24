---
title: "Markdown"
summary: "Streaming Markdown viewer backed by StreamMark with GFM, unified diff, 89-language Monarch syntax highlighting, native SVG Mermaid diagrams, and RaTeX math."
---

<Demo name="Streaming Reveal Playground" />

## When to use

`Markdown` renders formatted Markdown prose, tables, alerts, unified diffs, fenced code, Mermaid diagrams, and LaTeX math directly onto AwAUI's native drawing and text surfaces through `StreamMark`. It supports both static documents (`Text`) and incremental token-by-token AI replies (`Stream` or `Append` / `Complete`) with configurable reveal animations and pacing.

- **Streaming AI assistant replies**: call `Append(chunk)` as tokens arrive and `Complete()` when done, pairing `StreamReveal` (`Fade`, `SoftEdge`, `Decode`, `PixelTrail`, `BlurIn`, or `Rise`) and `ShowStreamCaret` without re-parsing completed blocks.
- **Release notes, changelogs, and in-app help**: pass static `Text` with headings, task lists (`IsTaskInteractionEnabled`), tables, GitHub-style alerts, and syntax-colored code blocks that automatically fold long listings.
- **Technical documentation with diagrams and math**: supply `MermaidPlugin` and `RaTeXPlugin` inside `Services` to render native SVG flowcharts and mathematical equations with zero SkiaSharp dependency.
- **Host-integrated document readers**: use `GetOutline()`, `ScrollToAnchor(...)`, `Find(...)`, and `CopySelectionAsync(...)` to wire a table of contents, search bar, or copy button around the viewer.

## When not to use

- **Full WYSIWYG rich-text editing**: use [Rich text editor](/arc/rich-text-editor).
- **Lightweight read-only display of `RichTextDocument`, HTML, or JSON with zero streaming/diagram plugins**: use [Rich text viewer](/arc/rich-text-viewer).
- **A single syntax-highlighted code snippet with a copy header**: use [Code block](/arc/code-block), or [Code editor](/arc/code-editor) when the user edits source code.
- **Interactive sortable/filterable tabular records**: use [Table](/arc/table) or [Data grid](/arc/data-grid) instead of a Markdown table.

## Usage

Install `AwAUI.Arc.Markdown` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Markdown
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc
@using StreamMark.AwAUI.Extensions
@using StreamMark.Mermaid
@using StreamMark.RaTeX

<Markdown Text="@_releaseNotes"
          FontSize="14"
          BlockSpacing="12"
          UseMonarchHighlighting="true"
          OpensLinks="true"
          Services="@_markdownServices"
          OnLinkClicked="@HandleLinkClick" />
```

### Imperative C# usage with streaming reveal

```csharp
using AwA.Arc;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;

var stream = new MarkdownStream(
    reveal: StreamRevealOptions.SoftEdge(
        edgeChars: 18,
        tint: 0.85,
        hueDegrees: 140,
        unit: StreamRevealUnit.Letter,
        charsPerSecond: 110));

var viewer = new Markdown
{
    Stream = stream,
    ShowStreamCaret = true,
};

stream.Push("# Streaming Reply\n\n");
stream.Push("Each token reveals smoothly on AwAUI's native `DrawingContext`.");
stream.Complete();
```

### Full Markdown Preview

Enable `MermaidPlugin` and `RaTeXPlugin` via `Services` alongside `Markdown.DefaultServices` (or `UseMonarchHighlighting = true`) to render GFM tables, alerts, unified diffs, 89-language Monarch syntax coloring, native SVG Mermaid diagrams, and RaTeX math formulas in one surface.

<Demo name="Full Markdown Preview" />

### Streaming (`Append` / `Complete` vs. `Stream`)

For convenience on the UI thread, call `markdown.Append(chunk)` as chunks arrive and `markdown.Complete()` at the end. `Markdown` creates and paces an internal `MarkdownStream` automatically, setting `IsStreaming` to `true` until the paced reveal finishes. For background worker feeds, construct your own `MarkdownStream`, bind it to `Stream`, and push chunks from the worker with `stream.Push(...)`.

- `StreamReveal`: configures reveal effect (`Fade`, `SoftEdge`, `Decode`, `PixelTrail`, `BlurIn`, `Rise`), pacing unit (`Letter`, `Word`, `Phrase`), and `CharsPerSecond`.
- `IsPaced`: when `false`, renders appended chunks immediately in one batch without token pacing.
- `RevealFadeDuration` and `RevealFadeInReducedMotion`: customize fade timing or disable reveal fades under reduced motion.
- `RefreshMarkdown(string?)`: updates static `Text` while preserving reading scroll anchor when possible.

### Host navigation, search, and selection

Once `IsDocumentReady` is `true` (notified via `OnDocumentReady` / `DocumentReady`), the host can drive reading chrome through public methods:

- **Outline & anchors**: `GetOutline()`, `ScrollToPoint(TextPoint)`, `ScrollToBlock(int)`, `ScrollToAnchor(string?)`, `CaptureAnchor()`, and `RestoreAnchor(ReadingAnchor)`.
- **Search**: `Find(query, matchCase)`, `FindNext()`, `FindPrevious()`, `FindAt(index)`, and `ClearSearch()` alongside `MatchCount`, `CurrentMatchIndex`, and `OnSearchChanged`.
- **Selection**: `SelectAll()`, `GetSelectedText()`, `GetSelectedMarkdown()`, `CopySelectionAsync(asMarkdown)`, `HasSelection`, and `OnSelectionChanged`.

### Links and interactive tasks

- `OpensLinks` (default `true`): opens safe external URLs via the host launcher; handle `OnLinkClicked` / `LinkClicked` and mark handled to route links inside your app.
- `IsTaskInteractionEnabled`: makes `- [ ]` / `- [x]` task list checkboxes interactive and raises `OnTaskToggleRequested` / `TaskToggleRequested`.

### Design tokens

`Markdown` maps StreamMark theme styles (`MarkdownArcStyle`) directly to active `ArcThemeManager.Tokens` so headings, quotes, inline code, fenced blocks, alerts, and selections follow Light and Dark modes automatically.

## Motion

- Streaming text pacing and reveal effects (`Fade`, `SoftEdge`, `Decode`, `PixelTrail`, `BlurIn`, `Rise`) honor `ArcThemeManager.MotionLevel`: **Full** plays the configured reveal duration (`260 ms` default fade), **Reduced** shortens fades (`140 ms` or disabled when `RevealFadeInReducedMotion = false`), and **Off** renders new text immediately.

## Accessibility and keyboard

- **Text selection and copy**: rendered text remains selectable and copyable via `SelectAll()` and `CopySelectionAsync()`, preserving underlying characters for assistive technologies even inside syntax-highlighted code blocks.
- **Links and focus**: links are underlined and styled with accent tokens rather than relying on color alone.
- **Streaming status**: expose `IsStreaming` as a live status indicator outside the viewer so screen-reader users know when an assistant reply finishes.

## API reference

Public properties and callbacks on `Markdown`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BlockSpacing` | `double` | `12` | Vertical spacing in pixels between sibling Markdown blocks. |
| `FontSize` | `double` | `14` | Base body font size in logical pixels. |
| `ImageBaseUri` | `string?` | `null` | Base URI used to resolve relative image paths. |
| `ImageMaxSize` | `Size?` | `null` | Maximum display size constraint for embedded images. |
| `InlineStyle` | `string?` | `null` | Optional inline CSS style string applied to the viewer root. |
| `IsPaced` | `bool` | `true` | Enables token pacing for `Append()` streams. |
| `IsTaskInteractionEnabled` | `bool` | `false` | Allows toggling GFM task list checkboxes interactively. |
| `LineHeight` | `double` | `NaN` | Explicit line height override (`NaN` computes automatically from `Leading` and `FontSize`). |
| `OpensLinks` | `bool` | `true` | Opens safe clicked URLs via the host launcher when unhandled. |
| `RevealFadeDuration` | `TimeSpan?` | `null` | Optional fade duration override for incremental `Append()` chunks. |
| `RevealFadeInReducedMotion` | `bool` | `true` | Controls whether reveal fades remain active under reduced motion. |
| `Services` | `MarkdownServices?` | `null` | StreamMark plugins (`MermaidPlugin`, `RaTeXPlugin`, `MarkdownHighlightPlugin`) and link/image policies. |
| `ShowStreamCaret` | `bool` | `true` | Shows or hides the breathing stream caret at the active streaming tail. |
| `Stream` | `MarkdownStream?` | `null` | Live incremental stream with pacing and reveal effects. |
| `StreamReveal` | `StreamRevealOptions?` | `null` | Configures reveal effect, pacing unit (`Letter`, `Word`, `Phrase`), and speed for `Append()` streams. |
| `StyleOverride` | `MarkdownStyle?` | `null` | Optional custom StreamMark style override. |
| `Text` | `string?` | `""` | Static Markdown source content to render. |
| `UseMonarchHighlighting` | `bool` | `true` | Enables built-in 89-language Monarch syntax coloring for fenced code blocks. |
| `FontFamily` | `IReadOnlyList<string>?` | `null` | Custom body font family fallback list. |
| `MonospaceFontFamily` | `IReadOnlyList<string>?` | `null` | Custom monospace font family fallback list for code spans and blocks. |
| `Leading` | `double` | `1.6` | Line-height multiplier used when `LineHeight` is `NaN`. |
| `OnDocumentReady` | `Action?` | `null` | Invoked when the parsed document snapshot is ready for outline/search/scroll queries. |
| `OnLinkClicked` | `Action<LinkClickedEventArgs>?` | `null` | Invoked when a link inside the document is clicked. |
| `OnReady` | `Action<Markdown>?` | `null` | Invoked once after mounting with the `Markdown` component instance. |
| `OnSearchChanged` | `Action?` | `null` | Invoked when `Find` match counts or active match index change. |
| `OnSelectionChanged` | `Action?` | `null` | Invoked when text selection changes inside the document. |
| `OnTaskToggleRequested` | `Action<TaskToggleRequestedEventArgs>?` | `null` | Invoked when a user toggles a task-list checkbox while `IsTaskInteractionEnabled` is true. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `CurrentMatchIndex` | `int` | `read-only` | Zero-based index of the active search match (`-1` when none). |
| `HasSelection` | `bool` | `read-only` | True when text is currently selected inside the viewer. |
| `IsDocumentReady` | `bool` | `read-only` | True once the current `Text` or `Stream` snapshot has finished parsing and layout. |
| `IsStreaming` | `bool` | `read-only` | True while an active stream or paced reveal backlog is still running. |
| `MatchCount` | `int` | `read-only` | Total number of matches for the current search query. |
| `View` | `MarkdownView?` | `read-only` | Underlying StreamMark `MarkdownView` instance. |

## Related

- [Chat thread](/arc/chat-thread): Conversational feed embedding streaming `Markdown` bubbles with reactions and composer.
- [Rich text viewer](/arc/rich-text-viewer): Lightweight read-only viewer for `RichTextDocument`, Markdown, HTML, and JSON.
- [Code block](/arc/code-block): Standalone syntax-highlighted code block with copy button.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages.
- [Scroll area](/arc/scroll-area): Scroll container for hosting long rendered Markdown documents.

## Source

- `src/AwA.Arc.Markdown/Markdown.cs`
- NuGet package: `AwAUI.Arc.Markdown`
