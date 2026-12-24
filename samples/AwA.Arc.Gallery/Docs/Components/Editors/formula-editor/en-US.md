---
title: "Formula editor"
summary: "Excel-style formula editor powered by CodeEditor with live preview, variable/function picker, diagnostics, autocomplete and signature help."
---

<Demo name="Excel-style formula editor" />

## When to use

`FormulaEditor` — Excel-style formula editor powered by CodeEditor with live preview, variable/function picker, diagnostics, autocomplete and signature help.

- Use when you need excel-style formula editor powered by CodeEditor with live preview, variable/function picker, diagnostics, autocomplete and signature help.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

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

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Excel-style formula editor powered by CodeEditor with live preview, variable/function picker, diagnostics, autocomplete and signature help.
- Provides Monarch syntax highlighting (`"formula"`), bracket matching, variable & function autocomplete, function signature help, real-time error diagnostic squiggles via SetDiagnostics, error message bar, filterable variable/function insertion picker panel, and live evaluation preview bar.
- **ARIA attributes**: `aria-invalid`, `aria-label`, `aria-live`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `FormulaEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowUnknownVariables` | `bool` | `false` | Suppresses errors for undeclared variable names. |
| `AriaLabel` | `string` | `"Formula editor"` | Optional accessible label for the formula editor region. |
| `DefaultValue` | `string` | `""` | Initial uncontrolled formula expression text. |
| `EditorHeight` | `string` | `"84px"` | Optional height (CSS length) for the embedded CodeEditor surface (default `"84px"`). |
| `ReadOnly` | `bool` | `false` | When true, prevents editing formula text or inserting from the picker. |
| `ShowErrorBar` | `bool` | `true` | Displays parser/semantic diagnostics below the editor. |
| `ShowPickerPanel` | `bool` | `true` | Shows the variable & function insertion panel. |
| `ShowPreviewBar` | `bool` | `true` | Displays live evaluated result and type. |
| `Value` | `string?` | `null` | Controlled formula expression text (when non-null). |
| `SampleValues` | `IReadOnlyDictionary<string, FormulaValue>?` | `null` | Sample values used for live preview evaluation. |
| `Variables` | `IReadOnlyList<FormulaVariable>?` | `null` | Declared identifiers exposed in picker and autocomplete. |
| `OnEvaluationChange` | `Action<FormulaEvaluationResult>?` | `null` | Invoked whenever the formula evaluation result updates. |
| `OnValueChange` | `Action<string>?` | `null` | Invoked whenever the formula text changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentText` | `string` | `not extracted` | Read-only current text state exposed by the component. |
| `Document` | `EditorDocument?` | `not extracted` | Read-only document state exposed by the component. |
| `LastEvaluation` | `FormulaEvaluationResult` | `not extracted` | Read-only last evaluation state exposed by the component. |

## Supporting types

### `EditorDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Resource` | `Uri` | `—` | Structured data supplied by the consuming application. |
| `LanguageId` | `string` | `—` | Text data supplied by the consuming application. |
| `IsDisposed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ViewCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Version` | `int` | `—` | Numeric value supplied by the consuming application. |
| `AlternativeVersion` | `int` | `—` | Numeric value supplied by the consuming application. |
| `LineCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `—` | Numeric value supplied by the consuming application. |
| `EndOfLine` | `string` | `—` | Text data supplied by the consuming application. |
| `EndOfLineSequence` | `EndOfLineSequence` | `—` | Structured data supplied by the consuming application. |
| `CanUndo` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `EndOfLineSequence` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `LF` | `0` | Line feed (`\n`). |
| `CRLF` | `1` |  |

### `FormulaDiagnostic` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Message` | `string` | `—` | Text data supplied by the consuming application. |
| `Severity` | `CodeEditorDiagnosticSeverity` | `—` | Structured data supplied by the consuming application. |
| `Code` | `string?` | `—` | Text data supplied by the consuming application. |

### `FormulaEvaluationResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Success` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Value` | `FormulaValue` | `—` | Primary value carried by the model. |
| `InferredType` | `FormulaValueKind` | `—` | Structured data supplied by the consuming application. |
| `Diagnostics` | `IReadOnlyList<FormulaDiagnostic>` | `—` | Collection data supplied by the consuming application. |
| `Tokens` | `IReadOnlyList<FormulaToken>` | `—` | Collection data supplied by the consuming application. |

### `FormulaToken` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `FormulaTokenKind` | `—` | Structured data supplied by the consuming application. |
| `Start` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `End` | `int` | `—` | Numeric value supplied by the consuming application. |

### `FormulaValue` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `FormulaValueKind` | `—` | Structured data supplied by the consuming application. |
| `NumberValue` | `double` | `—` | Numeric value supplied by the consuming application. |
| `TextValue` | `string` | `—` | Text data supplied by the consuming application. |
| `BoolValue` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsError` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `FormulaValueKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` |  |
| `Number` | `1` |  |
| `String` | `2` |  |
| `Boolean` | `3` |  |
| `Error` | `4` |  |

### `FormulaVariable` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Type` | `FormulaValueKind` | `—` | Structured data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `SampleValue` | `FormulaValue?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source

- `src/AwA.Arc.Editor.Controls/FormulaEditor/FormulaEditor.cs`
- NuGet package: `AwAUI.Arc.Editor.Controls`
