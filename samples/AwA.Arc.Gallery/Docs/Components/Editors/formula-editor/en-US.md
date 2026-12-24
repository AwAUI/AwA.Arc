---
title: "Formula editor"
summary: "Excel-style formula editor built on CodeEditor and FormulaEngine with live evaluation preview, variable and function picker, diagnostics squiggles, autocomplete, and signature help."
---

<Demo name="Excel-style formula editor" />

## When to use

`FormulaEditor` combines an embedded `CodeEditor` configured for the `"formula"` Monarch grammar with the pure-C#, reflection-free `FormulaEngine` evaluator. It gives users syntax-highlighted expressions, bracket matching, variable and function autocomplete, active-call signature help, real-time diagnostic squiggles via `EditorDocument.SetDiagnostics`, a live evaluation preview bar, and an optional variable/function insertion panel.

- **Pricing, discount, and tax rules**: let admins author expressions such as `ROUND((subtotal - discount) * (1 + taxRate), 2)` against typed `Variables` and preview the result immediately with `SampleValues`.
- **Calculated columns and workflow conditions**: validate syntax, function arity, and declared variable names while typing before saving expressions to a workflow or report definition.
- **No-code rule builders with discoverable functions**: keep `ShowPickerPanel = true` so users can filter and click to insert functions or variables directly at the cursor via `InsertToken`.
- **Read-only audit views**: set `ReadOnly = true` to inspect an existing formula, its active diagnostics, and its evaluated preview without allowing edits.

## When not to use

- **General-purpose source code in C#, TypeScript, SQL, or JSON**: use [Code editor](/arc/code-editor).
- **Comparing two formula or script versions**: use [Diff editor](/arc/diff-editor).
- **Structured inline `@` mentions or `/` command pills in prose**: use [Token text editor](/arc/token-text-editor).
- **Simple single-number or numeric scrub inputs**: use [Number field](/arc/number-field) or [Scrub input](/arc/scrub-input).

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

<FormulaEditor DefaultValue="ROUND((subtotal - discount) * (1 + taxRate), 2)"
               Variables="@_variables"
               SampleValues="@_samples"
               ShowPickerPanel="true"
               ShowPreviewBar="true"
               ShowErrorBar="true"
               OnValueChange="@(expr => _formula.Value = expr)"
               OnEvaluationChange="@(eval => HandleResult(eval))" />
```

### Imperative C# usage

```csharp
using AwA.Arc;

var variables = new FormulaVariable[]
{
    new("subtotal", FormulaValueKind.Number, "Order subtotal before tax", FormulaValue.FromNumber(1200)),
    new("discount", FormulaValueKind.Number, "Flat discount amount", FormulaValue.FromNumber(150)),
    new("taxRate", FormulaValueKind.Number, "Tax percentage as decimal", FormulaValue.FromNumber(0.08)),
};

var samples = new Dictionary<string, FormulaValue>(StringComparer.OrdinalIgnoreCase)
{
    ["subtotal"] = FormulaValue.FromNumber(1200),
    ["discount"] = FormulaValue.FromNumber(150),
    ["taxRate"] = FormulaValue.FromNumber(0.08),
};

var formulaEditor = new FormulaEditor
{
    DefaultValue = "ROUND((subtotal - discount) * (1 + taxRate), 2)",
    Variables = variables,
    SampleValues = samples,
    ShowPickerPanel = true,
    ShowPreviewBar = true,
    ShowErrorBar = true,
    OnEvaluationChange = result =>
    {
        if (result.Success)
        {
            Console.WriteLine($"Evaluated ({result.InferredType}): {result.Value.ToDisplayString()}");
        }
    },
};
```

### Anatomy and features

1. **Header bar**: shows an `fx` badge, active function signature hint (`FormulaEngine.GetActiveCall`), and matching parenthesis indicator (`GetMatchingBracketAt`).
2. **Embedded `CodeEditor` surface** (`EditorHeight`, default `"84px"`): runs Monarch `"formula"` tokenization, bracket matching, autocomplete (`GetCompletionsAt`), signature help (`GetSignatureHelpAt`), and real-time squiggle diagnostics.
3. **Diagnostic error bar** (`ShowErrorBar`): lists parser and type-checking `FormulaDiagnostic` messages beneath the editor when `eval.Diagnostics.Count > 0`.
4. **Live preview bar** (`ShowPreviewBar`): evaluates the expression safely within bounded depth/node/step limits (`FormulaEngine.DefaultMaxDepth`, `DefaultMaxNodes`, `DefaultMaxSteps`) using `SampleValues` and renders the resulting `FormulaValue` and `InferredType`.
5. **Variable and function picker** (`ShowPickerPanel`): filterable tabbed drawer (`functions` / `variables`) that inserts tokens at the active cursor via `InsertToken(text)`.

### Interaction states

- **Controlled vs. uncontrolled**: set `Value` + `OnValueChange` for parent-owned formula state, or `DefaultValue` for uncontrolled editing (`CurrentText` always reflects the live document text).
- **Unknown variables**: by default (`AllowUnknownVariables = false`), referencing an undeclared identifier emits a diagnostic error; set `AllowUnknownVariables = true` for dynamic contexts.
- **Read-only (`ReadOnly`)**: sets `IsReadOnly` on the backing `EditorDocument` and `CodeEditor` and disables picker insertions.

### Design tokens

Tokens referenced by `FormulaEditor` and its embedded `CodeEditor`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Caret blinking and completion/signature popups inherit the motion behavior of the embedded `CodeEditor` and `ArcThemeManager.MotionLevel`.
- Picker tab switches and diagnostic updates apply immediately without layout jitter.

## Accessibility and keyboard

- **Semantic roles**: `group` (with `AriaLabel`, default `"Formula editor"`), plus `textbox` on the embedded `CodeEditor`.
- **ARIA attributes**: `aria-invalid`, `aria-label`, `aria-live`, `aria-selected`.
- Provide a descriptive `AriaLabel` when multiple formula fields appear in the same rule builder.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Ctrl+Space` (`Cmd+Space`) | Opens function and variable autocomplete suggestions. |
| `Ctrl+Shift+Space` | Triggers function signature help for the enclosing call. |
| `Tab` / `Enter` (in suggest) | Accepts the highlighted function or variable completion. |
| `Escape` | Dismisses open completion or signature overlays. |

## API reference

Public properties, methods, and callbacks on `FormulaEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowUnknownVariables` | `bool` | `false` | Suppresses errors for identifiers missing from `Variables` / `SampleValues`. |
| `AriaLabel` | `string` | `"Formula editor"` | Accessible label for the formula editor group region. |
| `DefaultValue` | `string` | `""` | Initial uncontrolled formula expression text. |
| `EditorHeight` | `string` | `"84px"` | CSS height for the embedded `CodeEditor` surface (`min-height: 56px`). |
| `ReadOnly` | `bool` | `false` | Prevents editing formula text or inserting tokens from the picker. |
| `ShowErrorBar` | `bool` | `true` | Displays parser and semantic diagnostics below the editor. |
| `ShowPickerPanel` | `bool` | `true` | Shows the filterable variable and function insertion panel. |
| `ShowPreviewBar` | `bool` | `true` | Displays the live evaluated result and inferred type. |
| `Value` | `string?` | `null` | Controlled formula expression text when non-null. |
| `SampleValues` | `IReadOnlyDictionary<string, FormulaValue>?` | `null` | Sample variable values used for live preview evaluation. |
| `Variables` | `IReadOnlyList<FormulaVariable>?` | `null` | Declared variables exposed in the picker, autocomplete, and type-checking. |
| `OnEvaluationChange` | `Action<FormulaEvaluationResult>?` | `null` | Invoked whenever the formula evaluation result updates. |
| `OnValueChange` | `Action<string>?` | `null` | Invoked whenever the formula text changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentText` | `string` | `read-only` | Current formula expression text in the backing document. |
| `Document` | `EditorDocument?` | `read-only` | Underlying `EditorDocument` backing the embedded `CodeEditor`. |
| `LastEvaluation` | `FormulaEvaluationResult` | `read-only` | Most recent parse, type-check, and evaluation result. |

## Supporting types

### `EditorDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Resource` | `Uri` | `—` | Unique resource URI identifying the formula document. |
| `LanguageId` | `string` | `"formula"` | Language ID bound to the document. |
| `IsDisposed` | `bool` | `—` | True after the document has been disposed. |
| `IsReadOnly` | `bool` | `false` | True when edits are blocked on the document. |
| `ViewCount` | `int` | `—` | Number of attached editor views observing this document. |
| `Version` | `int` | `—` | Monotonic document edit version counter. |
| `AlternativeVersion` | `int` | `—` | Alternative version ID updated across undo/redo steps. |
| `LineCount` | `int` | `—` | Number of lines in the document. |
| `Length` | `int` | `—` | Total UTF-16 character length of the document. |
| `EndOfLine` | `string` | `—` | Line ending string (`"\n"` or `"\r\n"`). |
| `EndOfLineSequence` | `EndOfLineSequence` | `LF` | Active line ending sequence enum value. |
| `CanUndo` | `bool` | `—` | True when an edit can be undone. |
| `CanRedo` | `bool` | `—` | True when an undone edit can be redone. |

### `EndOfLineSequence` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `LF` | `0` | Unix-style line feed (`\n`). |
| `CRLF` | `1` | Windows-style carriage return plus line feed (`\r\n`). |

### `FormulaDiagnostic` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `int` | `—` | Zero-based UTF-16 start offset of the diagnostic span. |
| `Length` | `int` | `—` | Character length of the diagnostic span. |
| `Message` | `string` | `—` | Human-readable syntax, type, or evaluation error message. |
| `Severity` | `CodeEditorDiagnosticSeverity` | `Error` | Diagnostic severity mapped to editor squiggles and error bar badges. |
| `Code` | `string?` | `null` | Optional diagnostic rule or error code. |

### `FormulaEvaluationResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Success` | `bool` | `—` | True when parsing, type-checking, and evaluation succeeded without errors. |
| `Value` | `FormulaValue` | `—` | Evaluated runtime result (or error value when `Success` is false). |
| `InferredType` | `FormulaValueKind` | `—` | Statically inferred or evaluated `FormulaValueKind` of the expression. |
| `Diagnostics` | `IReadOnlyList<FormulaDiagnostic>` | `—` | List of diagnostics emitted during lexing, parsing, or evaluation. |
| `Tokens` | `IReadOnlyList<FormulaToken>` | `—` | Lexical token stream produced by `FormulaEngine.Tokenize`. |

### `FormulaToken` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `FormulaTokenKind` | `—` | Token category (number, string, boolean, identifier, function, operator, paren, comma, whitespace, error). |
| `Start` | `int` | `—` | Zero-based UTF-16 start offset inside the formula text. |
| `Length` | `int` | `—` | Token length in UTF-16 code units. |
| `Text` | `string` | `—` | Raw token substring. |
| `End` | `int` | `—` | Exclusive end offset (`Start + Length`). |

### `FormulaValue` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `FormulaValueKind` | `—` | Discriminator indicating whether the value is empty, number, string, boolean, or error. |
| `NumberValue` | `double` | `0.0` | Numeric payload when `Kind` is `FormulaValueKind.Number`. |
| `TextValue` | `string` | `""` | String or error message payload, or display text for other kinds. |
| `BoolValue` | `bool` | `false` | Boolean payload when `Kind` is `FormulaValueKind.Boolean`. |
| `IsError` | `bool` | `—` | True when `Kind` is `FormulaValueKind.Error`. |
| `IsEmpty` | `bool` | `—` | True when `Kind` is `FormulaValueKind.Empty`. |

### `FormulaValueKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` | Uninitialized or empty formula result. |
| `Number` | `1` | Finite double-precision floating-point number. |
| `String` | `2` | UTF-16 string value. |
| `Boolean` | `3` | Logical `TRUE` or `FALSE` boolean value. |
| `Error` | `4` | Evaluation or type-check error message. |

### `FormulaVariable` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Identifier name used inside formula expressions. |
| `Type` | `FormulaValueKind` | `—` | Declared value type used for static type-checking and picker badges. |
| `Description` | `string?` | `null` | Optional helper description shown in autocomplete and the variable picker. |
| `SampleValue` | `FormulaValue?` | `null` | Optional default sample value for preview evaluation. |

## Related

- [Code editor](/arc/code-editor): Full Monaco-architecture source code editor with 89 languages and LSP integration.
- [Diff editor](/arc/diff-editor): Side-by-side and inline diff viewer with `F7` navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured `TokenSpan` pills with trigger queries.
- [Number field](/arc/number-field): Direct numeric input with steppers and formatting.

## Source

- `src/AwA.Arc.Editor.Controls/FormulaEditor/FormulaEditor.cs`
- `src/AwA.Arc.Editor.Controls/FormulaEditor/FormulaEngine.cs`
- NuGet package: `AwAUI.Arc.Editor.Controls`
