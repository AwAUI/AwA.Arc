---
title: "Code editor"
summary: "Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets, and LSP integration."
---

<Demo name="Preview" />

Click into the editor and start typing. Arrow keys, `Home`, `End`, and `PageUp`/`PageDown` move the cursor; holding `Shift` selects; `Tab` and `Shift+Tab` indent and outdent; and `Ctrl+Z` (`Cmd+Z` on macOS) undoes edits.

## When to use

`CodeEditor` brings a full Monaco-architecture editing engine to AwAUI backed by a piece-tree `TextModel` and a 5-layer self-drawn viewport with an ASCII `GlyphRun` fast path.

- **IDE panes, script consoles, and query editors**: edit C#, TypeScript, SQL, Python, JSON, YAML, or shell scripts with full Monarch syntax highlighting, auto-closing pairs, and bracket pair colorization.
- **Large source files**: the piece-tree buffer opens and edits multi-megabyte files with minimal memory churn while rendering only visible lines.
- **Language-server powered workflows**: attach code actions, symbol rename, hover documentation, inlay hints, CodeLens, semantic tokens, and cross-file navigation (`OnNavigateLocation`, `OnPeekLocations`, `OnShowReferences`).
- **Embedded config or template panels**: set `Borderless = true` to sit flush inside tab wells or split panes, or toggle `UseVsCodeDarkModernPalette = true` for the VS Code Dark Modern editor surface.

## When not to use

- **Comparing two versions of a file side by side or inline**: use [Diff editor](/arc/diff-editor).
- **Read-only syntax-highlighted snippets with a copy button**: use [Code block](/arc/code-block).
- **Plain single-line or multi-line form inputs**: use [Input](/arc/input) or [Textarea](/arc/textarea).
- **Rendering prose documents or streaming AI responses**: use [Markdown](/arc/markdown) or [Rich text viewer](/arc/rich-text-viewer).
- **Spreadsheet-style formula expressions with live evaluation**: use [Formula editor](/arc/formula-editor).

## Usage

Install `AwAUI.Arc.Editor.Controls` and register Arc theme tokens and editor controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Editor.Controls
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcEditorControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<div class="h-[320px] w-full">
    <CodeEditor Text="@_source.Value"
                LanguageId="typescript"
                TabSize="2"
                ShowMinimap="true"
                ShowIndentGuides="true"
                OnTextChanged="@(next => _source.Value = next)" />
</div>
```

### Imperative C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Editor;

CodeEditor? editorRef = null;

var editor = new CodeEditor
{
    Text = sourceCode,
    LanguageId = "csharp",
    ShowLineNumbers = true,
    ShowMinimap = true,
    ShowIndentGuides = true,
    OnReady = e => editorRef = e,
    OnTextChanged = next => SaveSource(next),
};
```

### Languages and syntax highlighting

`LanguageId` accepts any of the 89 built-in Monarch languages by ID or display name (such as `"csharp"`, `"typescript"`, `"javascript"`, `"python"`, `"json"`, `"html"`, `"css"`, `"sql"`, `"yaml"`, `"markdown"`, `"rust"`, `"go"`, `"cpp"`, or `"plaintext"`). Setting `LanguageId` configures tokenization, comment toggles, auto-closing pairs, and indentation rules. Visible lines tokenize immediately while the remaining document tokenizes during idle ticks. Nested brackets receive rainbow colorization (`BracketPairColorizationEnabled`) and unmatched closing brackets are flagged.

### Programmatic control, cursors, and snippets

Use `OnReady` (or keep a reference to the `CodeEditor` instance) to drive cursors, selections, scroll reveal, undo stops, find/replace, and VS Code-style snippets (`$1`, `${2:default}`, `${1|one,two|}`, `$0`):

```csharp
using AwA.Arc.Editor;

// 1-based line and column in UTF-16 code units
editor.SetPosition(new TextPosition(12, 5));
editor.SetSelection(new TextSelection(3, 1, 3, 20));
editor.RevealLineInCenterIfOutsideViewport(120);

// Undo / Redo and Find / Replace
editor.PushUndoStop();
editor.ShowFind();        // or ShowFindReplace()
editor.InsertSnippet("for (var ${1:i} = 0; $1 < ${2:count}; $1++)\n{\n\t$0\n}");
```

### Language features and host integration

`CodeEditor` exposes host hooks for multi-editor workbenches:

- `ExternalCommandHandler` and `ExternalWorkspaceEditHandler` delegate code-action commands and cross-file symbol renames to the host workspace.
- `OnNavigateLocation`, `OnPeekLocations`, and `OnShowReferences` intercept Go to Definition / Declaration / Type Definition / Implementation, Peek Definition, and Find References.
- `EditorDocument` lets multiple `CodeEditor` views share a single backing `TextModel` via `new CodeEditor(document)`.

### Anatomy and states

`CodeEditor` renders its viewport across five retained self-drawn layers (background, selection, text, decorations, and cursor) plus gutter, minimap, and overview ruler surfaces, adapting automatically when theme tokens or display DPI change.

- **Read-only** (`IsReadOnly`): blocks edits and `ShowFindReplace()` while preserving cursor movement, text selection, copy, search (`ShowFind()`), and code folding.
- **Borderless** (`Borderless`): removes outer panel border and surface chrome for flush embedding inside split panes and IDE tab wells.
- **VS Code Dark Modern palette** (`UseVsCodeDarkModernPalette`): switches the surface, gutter, selection, and indent-guide tokens to the VS Code Dark Modern palette (`#1F1F1F` background).

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The caret blinks according to `CursorBlinking` (`"blink"`, `"smooth"`, `"phase"`, `"expand"`, or `"solid"`) and pauses momentarily while typing so cursor position stays legible.
- Optional `CursorSmoothCaretAnimation` (`"off"`, `"explicit"`, `"on"`) and `SmoothScrolling` animate caret motion and wheel scrolling smoothly when enabled.

## Accessibility and keyboard

- **Semantic roles**: `textbox`.
- **ARIA attributes**: `aria-multiline`.
- `AccessibilityPageSize` (default `500`, clamped to `1..10000`) controls how many lines are exposed per screen-reader accessibility page.
- Pair the editor with a visible label or supply a descriptive `aria-label` via `Rest`.

### Keyboard interaction

| Keys | Action |
| --- | --- |
| Arrows, `Home`, `End`, `PageUp`, `PageDown` | Move cursor (`Shift` extends selection; `Ctrl`/`Cmd`+`Home`/`End` jumps to file start/end). |
| `Ctrl+A` (`Cmd+A`) | Select all text in the document. |
| `Tab` / `Shift+Tab` | Indent or outdent lines (or move focus when Tab focus mode is toggled with `Ctrl+M`). |
| `Ctrl+Z` / `Ctrl+Y` or `Ctrl+Shift+Z` | Undo / Redo edit steps. |
| `Ctrl+F` / `Ctrl+H` | Open Find / Find and Replace (`F3` / `Shift+F3` navigate matches). |
| `Ctrl+D` / `Ctrl+Shift+L` | Add next occurrence / select all occurrences of current selection. |
| `Ctrl+Alt+Up` / `Ctrl+Alt+Down` | Add cursor above or below. |
| `Alt+Up` / `Alt+Down` | Move selected lines up or down (`Shift+Alt+Up`/`Down` duplicates lines). |
| `Ctrl+/` / `Shift+Alt+A` | Toggle line comment / block comment. |
| `Ctrl+Shift+[` / `Ctrl+Shift+]` | Fold or unfold enclosing region. |
| `Ctrl+Space` / `Ctrl+Shift+Space` | Trigger completions / parameter hints. |
| `F12` / `Shift+F12` / `Alt+F12` | Go to Definition / Find References / Peek Definition. |
| `F2` / `Ctrl+.` | Rename symbol / open Code Actions. |
| `F8` / `Shift+F8` | Jump to next or previous diagnostic marker. |

## API reference

Public properties and callbacks on `CodeEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AcceptSuggestionOnEnter` | `string` | `"on"` | Controls whether pressing Enter accepts the active suggestion: `"on"`, `"smart"`, or `"off"`. |
| `AccessibilityPageSize` | `int` | `500` | Number of lines exposed per screen-reader accessibility page (`1..10000`). |
| `Borderless` | `bool` | `false` | Omits the outer rounded panel border and surface frame classes for flush embedding in IDE panes. |
| `BracketPairColorizationEnabled` | `bool` | `true` | Applies rainbow bracket pair colorization to matching brackets. |
| `ColorDecorators` | `bool` | `true` | Displays inline color swatches and color picker editing for color tokens. |
| `CursorBlinking` | `string` | `"blink"` | Caret blink mode: `"blink"`, `"smooth"`, `"phase"`, `"expand"`, or `"solid"`. |
| `CursorSmoothCaretAnimation` | `string` | `"off"` | Smooth caret animation mode: `"off"`, `"explicit"`, or `"on"`. |
| `CursorStyle` | `string` | `"line"` | Caret style: `"line"`, `"block"`, `"underline"`, `"line-thin"`, `"block-outline"`, or `"underline-thin"`. |
| `FindAutoFindInSelection` | `string` | `"never"` | Controls automatic Find-in-Selection scoping on open: `"never"`, `"always"`, or `"multiline"`. |
| `FindSeedSearchStringFromSelection` | `string` | `"always"` | Controls how Find seeds its search query on open: `"never"`, `"always"`, or `"selection"`. |
| `FontSize` | `double` | `13.5` | Editor monospace font size in logical pixels. |
| `FormatOnPaste` | `bool` | `false` | Automatically formats pasted content when a formatter is registered. |
| `FormatOnType` | `bool` | `false` | Automatically formats on trigger characters while typing. |
| `HoverDelayMs` | `int` | `300` | Delay in milliseconds before opening a mouse hover tooltip (`0..2000`). |
| `HoverEnabled` | `bool` | `true` | Enables automatic hover tooltips on mouse rest. |
| `InlineStyle` | `string?` | `null` | Optional inline CSS style string applied to the editor root. |
| `InsertSpaces` | `bool` | `true` | Inserts spaces instead of tab characters when pressing `Tab`. |
| `IsReadOnly` | `bool` | `false` | Prevents edits while preserving selection, search, and navigation. |
| `LanguageId` | `string` | `"plaintext"` | Monarch language ID or display name (89 built-in languages). |
| `LineHeightPx` | `double` | `0` | Explicit line height in pixels (`0` computes automatically from `FontSize`; positive clamped to `10..120`). |
| `LineNumbersMode` | `string` | `"on"` | Gutter line numbers mode: `"on"`, `"off"`, or `"relative"`. |
| `LinkedEditing` | `bool` | `false` | Synchronizes linked ranges (such as matching HTML/XML tags) while editing. |
| `MinimapMaxColumn` | `int` | `120` | Maximum number of columns rendered on the minimap (`40..240`). |
| `MinimapRenderCharacters` | `bool` | `true` | Renders token-colored character runs in the minimap when true, or solid blocks when false. |
| `MinimapScale` | `int` | `1` | Minimap scale factor (`1..3`). |
| `MinimapShowSlider` | `string` | `"always"` | Controls when the minimap viewport slider is displayed: `"always"` or `"mouseover"`. |
| `QuickSuggestions` | `bool` | `true` | Triggers auto-completions automatically while typing identifiers. |
| `RenderWhitespace` | `string` | `"selection"` | Whitespace indicator rendering: `"none"`, `"boundary"`, `"selection"`, `"trailing"`, or `"all"`. |
| `SemanticHighlighting` | `bool` | `true` | Enables semantic token coloring when provided by a language service. |
| `ShowCodeLens` | `bool` | `true` | Displays inline CodeLens annotations above declarations. |
| `ShowGlyphMargin` | `bool` | `false` | Shows the left breakpoint/diagnostic glyph margin column. |
| `ShowIndentGuides` | `bool` | `true` | Draws indentation guide lines with active scope emphasis. |
| `ShowLineNumbers` | `bool` | `true` | Displays line numbers in the gutter (synchronized with `LineNumbersMode`). |
| `ShowMinimap` | `bool` | `true` | Renders the interactive minimap gutter on the right edge. |
| `SmoothScrolling` | `bool` | `false` | Animates wheel scrolling and programmatic scroll reveals. |
| `StickyScroll` | `bool` | `true` | Pins enclosing scope headers at the top of the viewport while scrolling. |
| `StickyScrollMaxLineCount` | `int` | `5` | Maximum number of sticky-scroll scope lines pinned at once. |
| `SuggestOnTriggerCharacters` | `bool` | `true` | Triggers completion providers automatically on language trigger characters. |
| `TabSize` | `int` | `4` | Number of spaces per tab stop and indentation level. |
| `Text` | `string` | `""` | Document text synchronized with the piece-tree `TextModel`. |
| `UseVsCodeDarkModernPalette` | `bool` | `false` | Applies the VS Code Dark Modern editor surface palette (`#1F1F1F` background) and dark token theme. |
| `WordWrap` | `bool` | `false` | Wraps long lines at the viewport column boundary. |
| `FontFamily` | `IReadOnlyList<string>?` | `null` | Custom monospace font fallback list. |
| `ExternalCommandHandler` | `Func<CodeEditorCommand, CancellationToken, Task<bool>>?` | `null` | Host handler for commands attached to code actions. |
| `ExternalWorkspaceEditHandler` | `Func<CodeEditorWorkspaceEdit, string, CancellationToken, Task<bool>>?` | `null` | Host handler for multi-file workspace edits from code actions or symbol rename. |
| `OnCursorPositionChanged` | `Action<CodeEditorCursorPositionChangedEventArgs>?` | `null` | Invoked after the primary or secondary cursor positions change. |
| `OnCursorSelectionChanged` | `Action<CodeEditorCursorSelectionChangedEventArgs>?` | `null` | Invoked after cursor selections change. |
| `OnNavigateLocation` | `Func<CodeEditorLocationLink, Task<bool>>?` | `null` | Host navigation handler for Go to Definition / Declaration / Implementation; return false to fall back locally. |
| `OnPeekLocations` | `Func<string, TextPosition, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>?` | `null` | Host peek handler for Peek Definition / Find References; return false to use the built-in Peek overlay. |
| `OnReady` | `Action<CodeEditor>?` | `null` | Invoked when the editor finishes mounting and is ready for imperative calls. |
| `OnShowReferences` | `Func<string, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>?` | `null` | Notified when Find References gathers symbol locations for a workbench References panel. |
| `OnTextChanged` | `Action<string>?` | `null` | Invoked after document text changes. |
| `OnUndoRedoStateChanged` | `Action?` | `null` | Invoked when `CanUndo` or `CanRedo` availability changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `BreakpointMarkers` | `IReadOnlyList<CodeEditorBreakpointMarker>` | `read-only` | Currently registered gutter breakpoint markers. |
| `CanRedo` | `bool` | `read-only` | True when an edit step is available on the redo stack. |
| `CanUndo` | `bool` | `read-only` | True when an edit step is available on the undo stack. |
| `CodeLensCount` | `int` | `read-only` | Count of active CodeLens entries on the document. |
| `CursorCount` | `int` | `read-only` | Number of active cursors (primary + secondary). |
| `DebugFrameMarker` | `CodeEditorDebugFrameMarker?` | `read-only` | Active debugger execution frame marker, if set. |
| `Document` | `EditorDocument?` | `read-only` | Optional shared `EditorDocument` passed to the constructor. |
| `HasSemanticTokens` | `bool` | `read-only` | True when semantic tokens have been applied to the model. |
| `HasTextFocus` | `bool` | `read-only` | True when the editor viewport currently owns text input focus. |
| `HoverContentMarkdown` | `string` | `read-only` | Markdown content currently displayed in the hover tooltip. |
| `InlayHintCount` | `int` | `read-only` | Number of active inlay hints in the document. |
| `IsCodeActionOpen` | `bool` | `read-only` | True while the code action menu overlay is open. |
| `IsHoverOpen` | `bool` | `read-only` | True while the hover documentation overlay is open. |
| `IsImeComposing` | `bool` | `read-only` | True during active IME composition. |
| `IsInSnippetMode` | `bool` | `read-only` | True while navigating snippet tab stops. |
| `IsParameterHintsOpen` | `bool` | `read-only` | True while the signature/parameter hints overlay is open. |
| `IsRenameOpen` | `bool` | `read-only` | True while the inline symbol rename box is open. |
| `IsSuggestOpen` | `bool` | `read-only` | True while the completion suggestion popup is open. |
| `SelectedSuggestion` | `CodeEditorCompletionItem?` | `read-only` | Currently highlighted completion item when the suggest popup is open. |

## Supporting types

### `CodeEditorBreakpointMarker` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `LineNumber` | `int` | `—` | 1-based line number where the breakpoint marker is drawn. |
| `State` | `CodeEditorBreakpointVisualState` | `—` | Visual state controlling the gutter glyph icon and color. |
| `Tooltip` | `string?` | `null` | Optional hover tooltip text for the breakpoint marker. |

### `CodeEditorBreakpointVisualState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Verified` | `0` | Solid active breakpoint bound to executable code. |
| `Unverified` | `1` | Hollow breakpoint not yet bound by a debug adapter. |
| `Disabled` | `2` | Muted disabled breakpoint ignored during execution. |
| `Conditional` | `3` | Breakpoint with an attached hit-count or expression condition. |
| `Logpoint` | `4` | Diamond logpoint that logs a message without pausing execution. |

### `CodeEditorCommand` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Command identifier dispatched to `ExternalCommandHandler`. |
| `Title` | `string` | `—` | Human-readable command title shown in code actions or CodeLens. |
| `Arguments` | `IReadOnlyList<object>?` | `null` | Optional positional arguments passed to the command handler. |

### `CodeEditorCompletionItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display text shown in the completion list. |
| `InsertText` | `string?` | `null` | Text or snippet inserted when accepted (falls back to `Label`). |
| `Kind` | `CodeEditorCompletionKind` | `—` | Symbol kind icon rendered beside the completion item. |
| `Detail` | `string?` | `null` | Secondary type or signature summary shown next to `Label`. |
| `Documentation` | `string?` | `null` | Markdown or plain-text documentation shown in the details pane. |
| `SortText` | `string?` | `null` | Optional sort key overriding `Label` during completion ranking. |
| `FilterText` | `string?` | `null` | Optional filter string matched against typed prefix characters. |
| `Preselect` | `bool` | `false` | When true, highlights this item as the initial default selection. |
| `ReplaceRange` | `TextRange?` | `null` | Explicit document range replaced upon acceptance. |
| `IsSnippet` | `bool` | `false` | Parses `InsertText` as a VS Code snippet with tab stops when true. |
| `SourceTag` | `string` | `—` | Provider origin tag shown for diagnostic or source attribution. |

### `CodeEditorCompletionKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Method` | `0` | Instance or static method member. |
| `Function` | `1` | Standalone function or delegate. |
| `Constructor` | `2` | Type constructor. |
| `Field` | `3` | Class or struct field. |
| `Variable` | `4` | Local variable or parameter. |
| `Class` | `5` | Class type declaration. |
| `Struct` | `6` | Value-type struct declaration. |
| `Interface` | `7` | Interface contract declaration. |
| `Module` | `8` | Namespace or module container. |
| `Property` | `9` | Object property accessor. |
| `Event` | `10` | Event member. |
| `Operator` | `11` | Language operator symbol. |
| `Unit` | `12` | Unit or measurement constant. |
| `Value` | `13` | Literal or computed value suggestion. |
| `Constant` | `14` | Immutable constant value. |
| `Enum` | `15` | Enumeration type declaration. |
| `EnumMember` | `16` | Member value inside an enumeration. |
| `Keyword` | `17` | Reserved language keyword. |
| `Text` | `18` | Word or plain-text completion from buffer tokens. |
| `Color` | `19` | Color literal or token swatch completion. |
| `File` | `20` | File path completion. |
| `Reference` | `21` | Symbol or cross-file reference completion. |
| `Folder` | `22` | Directory path completion. |
| `TypeParameter` | `23` | Generic type parameter. |
| `Snippet` | `24` | Multi-line or parameterized code snippet. |

### `CodeEditorCursorChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `NotSet` | `0` | Unspecified change origin. |
| `ContentFlush` | `1` | Cursor reset because the full document text was replaced. |
| `RecoverFromMarkers` | `2` | Cursor recovered from tracked markers after an edit batch. |
| `Explicit` | `3` | Direct navigation by pointer, keyboard, or `SetPosition`/`SetSelection`. |
| `Paste` | `4` | Cursor moved after pasting clipboard content. |
| `Undo` | `5` | Cursor restored by an undo operation. |
| `Redo` | `6` | Cursor restored by a redo operation. |

### `CodeEditorCursorPositionChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Position` | `TextPosition` | `—` | New 1-based primary cursor position. |
| `SecondaryPositions` | `IReadOnlyList<TextPosition>` | `—` | Positions of any additional multi-cursors. |
| `Source` | `string` | `—` | Change initiator tag (such as `"keyboard"`, `"mouse"`, or `"api"`). |
| `Reason` | `CodeEditorCursorChangeReason` | `—` | Semantic reason explaining why the cursor moved. |

### `CodeEditorCursorSelectionChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Selection` | `TextSelection` | `—` | New primary selection span (anchor + active cursor). |
| `SecondarySelections` | `IReadOnlyList<TextSelection>` | `—` | Additional multi-cursor selections. |
| `OldSelections` | `IReadOnlyList<TextSelection>?` | `null` | Previous selections prior to this change. |
| `Source` | `string` | `—` | Change initiator tag (such as `"keyboard"`, `"mouse"`, or `"api"`). |
| `Reason` | `CodeEditorCursorChangeReason` | `—` | Semantic reason explaining why the selection changed. |

### `CodeEditorDebugFrameMarker` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `LineNumber` | `int` | `—` | 1-based line number of the active debugger stack frame. |
| `IsTopFrame` | `bool` | `—` | True for the top execution frame (yellow arrow), false for caller frames. |

### `CodeEditorDocumentTextEdits` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DocumentUri` | `Uri` | `—` | Target document URI receiving the edits. |
| `Version` | `int?` | `null` | Optional expected document version for optimistic concurrency. |
| `Edits` | `IReadOnlyList<CodeEditorTextEdit>` | `—` | Ordered text edits to apply to `DocumentUri`. |

### `CodeEditorLocationLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Uri` | `Uri` | `—` | Target document URI for navigation or peek. |
| `Range` | `TextRange` | `—` | Full target symbol range in the destination document. |
| `OriginSelectionRange` | `TextRange?` | `null` | Source symbol span that triggered navigation. |
| `TargetSelectionRange` | `TextRange?` | `null` | Narrower identifier range selected upon landing. |

### `CodeEditorResourceOperation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `CodeEditorResourceOperationKind` | `—` | File operation type (create, rename, or delete). |
| `Uri` | `Uri?` | `null` | Target URI for create or delete operations. |
| `OldUri` | `Uri?` | `null` | Original URI for rename operations. |
| `NewUri` | `Uri?` | `null` | Destination URI for rename operations. |

## Related

- [Diff editor](/arc/diff-editor): Side-by-side and inline diff viewer with hunk revert and `F7` navigation.
- [Formula editor](/arc/formula-editor): Excel-style formula editor powered by `CodeEditor` with live evaluation and picker.
- [Code block](/arc/code-block): Read-only syntax-highlighted code snippet with copy button.
- [Markdown](/arc/markdown): Streaming Markdown viewer with 89-language Monarch code coloring.
- [Textarea](/arc/textarea): Multi-line plain text form input.

## Source

- `src/AwA.Arc.Editor.Controls/CodeEditor/CodeEditor.cs`
- NuGet package: `AwAUI.Arc.Editor.Controls`
