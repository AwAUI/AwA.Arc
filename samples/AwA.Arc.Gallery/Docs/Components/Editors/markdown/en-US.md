---
title: "Markdown"
summary: "Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math."
---

<Demo name="Streaming Reveal Playground" />

## When to use

`Markdown` — Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.

- Use to render streaming or static Markdown with GFM, code highlighting, diagrams, and math support.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

## When not to use

- Use rich-text-editor for editing rich documents and code-editor for editing source code.

## Usage

Install `AwAUI.Arc.Markdown` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Markdown
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Full Markdown Preview

Self-drawn streaming Markdown powered by StreamMark with GFM tables, alerts, unified diff blocks, Monarch syntax coloring, native SVG Mermaid diagrams, and KaTeX/RaTeX math rendering.

<Demo name="Full Markdown Preview" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Markdown`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BlockSpacing` | `double` | `12` | Controls the block spacing setting. |
| `FontSize` | `double` | `14` | Controls the font size setting. |
| `ImageBaseUri` | `string?` | `null` | Text value controlling the component's image base uri content. |
| `ImageMaxSize` | `Size?` | `null` | Controls the image max size setting. |
| `InlineStyle` | `string?` | `null` | Text value controlling the component's inline style content. |
| `IsPaced` | `bool` | `true` | Controls whether the component is in the paced state. |
| `IsTaskInteractionEnabled` | `bool` | `false` | Controls whether the component is in the task interaction enabled state. |
| `LineHeight` | `double` | `NaN` | Controls the line height setting. |
| `OpensLinks` | `bool` | `true` | Opens safe clicked URLs via the host launcher. |
| `RevealFadeDuration` | `TimeSpan?` | `null` | Controls the reveal fade duration setting. |
| `RevealFadeInReducedMotion` | `bool` | `true` | Controls the reveal fade in reduced motion behavior or state. |
| `Services` | `MarkdownServices?` | `null` | Optional plugins (MermaidPlugin, RaTeXPlugin, MarkdownHighlightPlugin) and link/image policies. |
| `ShowStreamCaret` | `bool` | `true` | Shows or hides the breathing stream caret at the active tail. |
| `Stream` | `MarkdownStream?` | `null` | Live incremental stream with pacing and reveal effects. |
| `StreamReveal` | `StreamRevealOptions?` | `null` | Configures reveal effect (Fade, SoftEdge, Decode, PixelTrail, BlurIn, Rise), pacing unit (Letter, Word, Phrase), and speed for Append() streams. |
| `StyleOverride` | `MarkdownStyle?` | `null` | Controls the style override setting. |
| `Text` | `string?` | `""` | Markdown content to render. |
| `UseMonarchHighlighting` | `bool` | `true` | Enables built-in 89-language Monarch syntax coloring for fenced code blocks. |
| `FontFamily` | `IReadOnlyList<string>?` | `null` | Collection or structured font family data consumed by the component. |
| `MonospaceFontFamily` | `IReadOnlyList<string>?` | `null` | Collection or structured monospace font family data consumed by the component. |
| `Leading` | `double` | `1.6` | Content slot for leading. |
| `OnDocumentReady` | `Action?` | `null` | Invoked when the document ready event occurs; inspect the delegate signature for its event payload. |
| `OnLinkClicked` | `Action<LinkClickedEventArgs>?` | `null` | Invoked when the link clicked event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<Markdown>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSearchChanged` | `Action?` | `null` | Invoked after search changes; inspect the delegate signature for the updated value or event payload. |
| `OnSelectionChanged` | `Action?` | `null` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `OnTaskToggleRequested` | `Action<TaskToggleRequestedEventArgs>?` | `null` | Invoked when the task toggle requested event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `CurrentMatchIndex` | `int` | `not extracted` | Read-only current match index state exposed by the component. |
| `HasSelection` | `bool` | `not extracted` | Read-only has selection state exposed by the component. |
| `IsDocumentReady` | `bool` | `not extracted` | Read-only is document ready state exposed by the component. |
| `IsStreaming` | `bool` | `not extracted` | Read-only is streaming state exposed by the component. |
| `MatchCount` | `int` | `not extracted` | Read-only match count state exposed by the component. |
| `View` | `MarkdownView?` | `not extracted` | Read-only view state exposed by the component. |

## Related

- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.
- [Attachment panel](/arc/attachment-panel): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source

- `src/AwA.Arc.Markdown/Markdown.cs`
- NuGet package: `AwAUI.Arc.Markdown`
