---
title: "Code editor"
summary: "Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP."
---

<Demo name="Preview" />

## When to use

`CodeEditor` — Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.

- Use for full source-code editing with syntax highlighting, folding, minimap, multi-cursor, IME, snippets, and language-service integration.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

## When not to use

- Use diff-editor for comparing versions, markdown for rendering Markdown, and simpler text inputs for plain text.

## Usage

Install `AwAUI.Arc.Editor.Controls` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Editor.Controls
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcEditorControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`CodeEditor` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `textbox`.
- **ARIA attributes**: `aria-multiline`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Full Monaco-architecture code editor control for AwAUI: piece tree buffer with undo/redo, 89 built-in Monarch languages, multi-cursor, auto-closing pairs & auto-indent, word wrap, 5-layer self-drawn viewport with ASCII `GlyphRun` fast path, Wave 0 IME composition, minimap, overview ruler, sticky scroll, folding, find/replace, snippets, language feature overlays, and LSP integration.

## API reference

Public properties and callbacks on `CodeEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AcceptSuggestionOnEnter` | `string` | `"on"` | Controls whether pressing Enter accepts the active suggestion: `"on"`, `"smart"`, or `"off"`. |
| `AccessibilityPageSize` | `int` | `500` | Number of lines exposed per screen-reader accessibility page, clamped to `1..10000`. |
| `Borderless` | `bool` | `false` | When , omits the outer rounded panel border and surface frame classes from the root container so the editor sits flush inside IDE tab wells and split panes. |
| `BracketPairColorizationEnabled` | `bool` | `true` | Controls whether rainbow bracket pair colorization is applied to matching brackets. |
| `ColorDecorators` | `bool` | `true` | Controls the color decorators behavior or state. |
| `CursorBlinking` | `string` | `"blink"` | Caret blink mode: `"blink"`, `"smooth"`, `"phase"`, `"expand"`, or `"solid"`. `"solid"` disables cursor blinking. |
| `CursorSmoothCaretAnimation` | `string` | `"off"` | Controls smooth caret position animation: `"off"`, `"explicit"` (navigation/clicks), or `"on"` (all cursor moves). |
| `CursorStyle` | `string` | `"line"` | Caret rendering style: `"line"`, `"block"`, `"underline"`, `"line-thin"`, `"block-outline"`, or `"underline-thin"`. |
| `FindAutoFindInSelection` | `string` | `"never"` | Controls automatic Find-in-Selection scoping on open: `"never"`, `"always"`, or `"multiline"`. |
| `FindSeedSearchStringFromSelection` | `string` | `"always"` | Controls how Find seeds its search query on open: `"never"`, `"always"`, or `"selection"`. |
| `FontSize` | `double` | `13.5` | Controls the font size setting. |
| `FormatOnPaste` | `bool` | `false` | Controls the format on paste behavior or state. |
| `FormatOnType` | `bool` | `false` | Controls the format on type behavior or state. |
| `HoverDelayMs` | `int` | `300` | Delay in milliseconds before opening a mouse hover tooltip, clamped to `0..2000`. |
| `HoverEnabled` | `bool` | `true` | Controls whether mouse hover tooltips open automatically on hover. |
| `InlineStyle` | `string?` | `null` | Text value controlling the component's inline style content. |
| `InsertSpaces` | `bool` | `true` | Controls the insert spaces behavior or state. |
| `IsReadOnly` | `bool` | `false` | Prevents edits while preserving selection, search, and navigation. |
| `LanguageId` | `string` | `"plaintext"` | Monarch language id or display name (89 built-in languages). |
| `LineHeightPx` | `double` | `0` | Explicit line height in pixels (`0` computes line height automatically from FontSize; positive values are clamped to `10..120`). |
| `LineNumbersMode` | `string` | `"on"` | Gutter line numbers display mode: `"on"`, `"off"`, or `"relative"` (active line shows its absolute line number while all other lines show distance from the active line). |
| `LinkedEditing` | `bool` | `false` | Controls the linked editing behavior or state. |
| `MinimapMaxColumn` | `int` | `120` | Maximum number of columns rendered on the minimap, clamped to `40..240`. |
| `MinimapRenderCharacters` | `bool` | `true` | When , renders token-separated character runs in the minimap; otherwise renders solid color blocks. |
| `MinimapScale` | `int` | `1` | Minimap character and line scale factor, clamped to `1..3`. |
| `MinimapShowSlider` | `string` | `"always"` | Controls when the minimap viewport slider is displayed: `"always"` or `"mouseover"`. |
| `QuickSuggestions` | `bool` | `true` | Controls whether auto-completions trigger while typing identifiers. |
| `RenderWhitespace` | `string` | `"selection"` | Controls whitespace indicator rendering: `"none"`, `"boundary"`, `"selection"`, `"trailing"`, or `"all"`. |
| `SemanticHighlighting` | `bool` | `true` | Controls the semantic highlighting behavior or state. |
| `ShowCodeLens` | `bool` | `true` | Controls whether inline CodeLens annotations above declarations are displayed. |
| `ShowGlyphMargin` | `bool` | `false` | Controls whether the glyph margin is visible. |
| `ShowIndentGuides` | `bool` | `true` | Controls whether the indent guides is visible. |
| `ShowLineNumbers` | `bool` | `true` | Controls whether line numbers are displayed in the gutter; synchronized with LineNumbersMode. |
| `ShowMinimap` | `bool` | `true` | Renders the interactive minimap gutter. |
| `SmoothScrolling` | `bool` | `false` | Controls the smooth scrolling behavior or state. |
| `StickyScroll` | `bool` | `true` | Controls the sticky scroll behavior or state. |
| `StickyScrollMaxLineCount` | `int` | `5` | Controls the sticky scroll max line count setting. |
| `SuggestOnTriggerCharacters` | `bool` | `true` | Controls whether completion providers trigger automatically on trigger characters. |
| `TabSize` | `int` | `4` | Controls the tab size setting. |
| `Text` | `string` | `""` | Document text synced with the piece-tree TextModel. |
| `UseVsCodeDarkModernPalette` | `bool` | `false` | Applies the VS Code Dark Modern editor surface palette (`#1F1F1F` background/gutter, transparent gutter divider, `#6E7681`/`#CCCCCC` line numbers, `#264F78` selection, `#404040`/`#707070` indent guides) and activates the dark token theme. |
| `WordWrap` | `bool` | `false` | Wraps long lines at the viewport column boundary. |
| `FontFamily` | `IReadOnlyList<string>?` | `null` | Collection or structured font family data consumed by the component. |
| `ExternalCommandHandler` | `Func<CodeEditorCommand, CancellationToken, Task<bool>>?` | `null` | Optional host handler for commands attached to code actions. When set, replaces the editor's local command dispatch for code action commands. |
| `ExternalWorkspaceEditHandler` | `Func<CodeEditorWorkspaceEdit, string, CancellationToken, Task<bool>>?` | `null` | Optional host handler for multi-file workspace edits produced by code actions or symbol rename. When set, replaces the editor's local single-document fallback applier. |
| `OnCursorPositionChanged` | `Action<CodeEditorCursorPositionChangedEventArgs>?` | `null` | Invoked after cursor position changes; inspect the delegate signature for the updated value or event payload. |
| `OnCursorSelectionChanged` | `Action<CodeEditorCursorSelectionChangedEventArgs>?` | `null` | Invoked after cursor selection changes; inspect the delegate signature for the updated value or event payload. |
| `OnNavigateLocation` | `Func<CodeEditorLocationLink, Task<bool>>?` | `null` | Optional host navigation handler invoked when Go to Definition / Declaration / Type Definition / Implementation or Peek jumps to a target location (enabling cross-file navigation, metadata decompilation, and Back/Forward history). Return when handled; return to fall back to local same-file navigation. |
| `OnPeekLocations` | `Func<string, TextPosition, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>?` | `null` | Optional host peek handler invoked when Peek Definition, Find References, or multi-target Go to Definition / Declaration / Type Definition / Implementation needs to present candidate locations. Return when handled by the host (suppressing the built-in Peek overlay); return to fall back to the built-in Peek overlay. |
| `OnReady` | `Action<CodeEditor>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnShowReferences` | `Func<string, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>?` | `null` | Optional host callback notified when Find References gathers symbol locations so the host workbench can populate its References panel alongside the inline Peek widget. |
| `OnTextChanged` | `Action<string>?` | `null` | Invoked after text changes; inspect the delegate signature for the updated value or event payload. |
| `OnUndoRedoStateChanged` | `Action?` | `null` | Invoked after undo redo state changes; inspect the delegate signature for the updated value or event payload. |
| `SuppressSuggestPredicate` | `Func<bool>?` | `null` | Invoked when the suppress suggest predicate event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `BreakpointMarkers` | `IReadOnlyList<CodeEditorBreakpointMarker>` | `not extracted` | Read-only breakpoint markers state exposed by the component. |
| `CanRedo` | `bool` | `not extracted` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | Read-only can undo state exposed by the component. |
| `CodeLensCount` | `int` | `not extracted` | Read-only code lens count state exposed by the component. |
| `CursorCount` | `int` | `not extracted` | Read-only cursor count state exposed by the component. |
| `DebugFrameMarker` | `CodeEditorDebugFrameMarker?` | `not extracted` | Read-only debug frame marker state exposed by the component. |
| `Document` | `EditorDocument?` | `not extracted` | Read-only document state exposed by the component. |
| `HasSemanticTokens` | `bool` | `not extracted` | Read-only has semantic tokens state exposed by the component. |
| `HasTextFocus` | `bool` | `not extracted` | Read-only has text focus state exposed by the component. |
| `HoverContentMarkdown` | `string` | `not extracted` | Read-only hover content markdown state exposed by the component. |
| `InlayHintCount` | `int` | `not extracted` | Read-only inlay hint count state exposed by the component. |
| `IsCodeActionOpen` | `bool` | `not extracted` | Read-only is code action open state exposed by the component. |
| `IsHoverOpen` | `bool` | `not extracted` | Read-only is hover open state exposed by the component. |
| `IsImeComposing` | `bool` | `not extracted` | Read-only is ime composing state exposed by the component. |
| `IsInSnippetMode` | `bool` | `not extracted` | Read-only is in snippet mode state exposed by the component. |
| `IsParameterHintsOpen` | `bool` | `not extracted` | Read-only is parameter hints open state exposed by the component. |
| `IsRenameOpen` | `bool` | `not extracted` | Read-only is rename open state exposed by the component. |
| `IsSuggestOpen` | `bool` | `not extracted` | Read-only is suggest open state exposed by the component. |
| `SelectedSuggestion` | `CodeEditorCompletionItem?` | `not extracted` | Read-only selected suggestion state exposed by the component. |

## Supporting types

### `CodeEditorBreakpointMarker` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `LineNumber` | `int` | `—` | Numeric value supplied by the consuming application. |
| `State` | `CodeEditorBreakpointVisualState` | `—` | Structured data supplied by the consuming application. |
| `Tooltip` | `string?` | `—` | Text data supplied by the consuming application. |

### `CodeEditorBreakpointVisualState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Verified` | `0` |  |
| `Unverified` | `1` |  |
| `Disabled` | `2` |  |
| `Conditional` | `3` |  |
| `Logpoint` | `4` |  |

### `CodeEditorCommand` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Arguments` | `IReadOnlyList<object>?` | `—` | Collection data supplied by the consuming application. |

### `CodeEditorCompletionItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `InsertText` | `string?` | `—` | Text data supplied by the consuming application. |
| `Kind` | `CodeEditorCompletionKind` | `—` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Documentation` | `string?` | `—` | Text data supplied by the consuming application. |
| `SortText` | `string?` | `—` | Text data supplied by the consuming application. |
| `FilterText` | `string?` | `—` | Text data supplied by the consuming application. |
| `Preselect` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ReplaceRange` | `TextRange?` | `—` | Structured data supplied by the consuming application. |
| `IsSnippet` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `SourceTag` | `string` | `—` | Text data supplied by the consuming application. |

### `CodeEditorCompletionKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Method` | `0` |  |
| `Function` | `1` |  |
| `Constructor` | `2` |  |
| `Field` | `3` |  |
| `Variable` | `4` |  |
| `Class` | `5` |  |
| `Struct` | `6` |  |
| `Interface` | `7` |  |
| `Module` | `8` |  |
| `Property` | `9` |  |
| `Event` | `10` |  |
| `Operator` | `11` |  |
| `Unit` | `12` |  |
| `Value` | `13` |  |
| `Constant` | `14` |  |
| `Enum` | `15` |  |
| `EnumMember` | `16` |  |
| `Keyword` | `17` |  |
| `Text` | `18` |  |
| `Color` | `19` |  |
| `File` | `20` |  |
| `Reference` | `21` |  |
| `Folder` | `22` |  |
| `TypeParameter` | `23` |  |
| `Snippet` | `24` |  |

### `CodeEditorCursorChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `NotSet` | `0` |  |
| `ContentFlush` | `1` |  |
| `RecoverFromMarkers` | `2` |  |
| `Explicit` | `3` |  |
| `Paste` | `4` |  |
| `Undo` | `5` |  |
| `Redo` | `6` |  |

### `CodeEditorCursorPositionChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Position` | `TextPosition` | `—` | Structured data supplied by the consuming application. |
| `SecondaryPositions` | `IReadOnlyList<TextPosition>` | `—` | Collection data supplied by the consuming application. |
| `Source` | `string` | `—` | Text data supplied by the consuming application. |
| `Reason` | `CodeEditorCursorChangeReason` | `—` | Structured data supplied by the consuming application. |

### `CodeEditorCursorSelectionChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Selection` | `TextSelection` | `—` | Structured data supplied by the consuming application. |
| `SecondarySelections` | `IReadOnlyList<TextSelection>` | `—` | Collection data supplied by the consuming application. |
| `OldSelections` | `IReadOnlyList<TextSelection>?` | `—` | Collection data supplied by the consuming application. |
| `Source` | `string` | `—` | Text data supplied by the consuming application. |
| `Reason` | `CodeEditorCursorChangeReason` | `—` | Structured data supplied by the consuming application. |

### `CodeEditorDebugFrameMarker` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `LineNumber` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsTopFrame` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `CodeEditorDocumentTextEdits` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DocumentUri` | `Uri` | `—` | Structured data supplied by the consuming application. |
| `Version` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Edits` | `IReadOnlyList<CodeEditorTextEdit>` | `—` | Collection data supplied by the consuming application. |

### `CodeEditorLocationLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Uri` | `Uri` | `—` | Structured data supplied by the consuming application. |
| `Range` | `TextRange` | `—` | Structured data supplied by the consuming application. |
| `OriginSelectionRange` | `TextRange?` | `—` | Structured data supplied by the consuming application. |
| `TargetSelectionRange` | `TextRange?` | `—` | Structured data supplied by the consuming application. |

### `CodeEditorResourceOperation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `CodeEditorResourceOperationKind` | `—` | Structured data supplied by the consuming application. |
| `Uri` | `Uri?` | `—` | Structured data supplied by the consuming application. |
| `OldUri` | `Uri?` | `—` | Structured data supplied by the consuming application. |
| `NewUri` | `Uri?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.
- [Attachment panel](/arc/attachment-panel): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source

- `src/AwA.Arc.Editor.Controls/CodeEditor/CodeEditor.cs`
- NuGet package: `AwAUI.Arc.Editor.Controls`
