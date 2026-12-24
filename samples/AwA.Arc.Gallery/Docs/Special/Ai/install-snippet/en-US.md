---
title: "Install snippet"
summary: "Tabbed CLI / NuGet / SDK install snippet card."
---

<Demo name="Interactive 3-step SDK quickstart" />

## When to use

`InstallSnippet` — Tabbed CLI / NuGet / SDK install snippet card.

- Use when you need tabbed CLI / NuGet / SDK install snippet card.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Signed-in reader with pre-supplied & masked API key

When ApiKey is supplied, the Generate key button and status hint hide automatically while the Mask/Reveal button lets users inspect or mask their live key in place without affecting clipboard copy.

<Demo name="Signed-in reader with pre-supplied & masked API key" />

### Compact & Narrow responsive cards

Below 460 px (Narrow) card padding tightens and package-manager tabs switch to monograms; below 380 px (Compact) framework marks and the version pill hide cleanly.

<Demo name="Compact & Narrow responsive cards" />

## Anatomy and states

1:1 fidelity Arc InstallSnippet built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.

`InstallSnippet` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive SDK quickstart & API-key onboarding card rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Gliding framework tabs (Node.js, Python, Go, cURL, .NET, or custom) and JS package-manager tabs (npm, pnpm, yarn, bun) with a critically damped 0.24 s spring highlight pill and roving keyboard focus.
- Three numbered steps on a vertical rail (Install, Add your key, Ship) whose markers smoothly morph into accented checkmarks as each step is copied.
- Syntax-highlighted monospace code blocks (Arc Light/Dark OKLCH palette) reserving the tallest snippet's line count so switching frameworks never shifts layout, with live inline `{{key}}` wipe-in (340 ms) + tint fade (240 ms) and live API key Mask/Reveal toggle.
- One-click Copy → Check spring-morphing buttons on every step, Generate / New / Try again key workflow with sync or async AsyncKeyGenerator + simulated demo fallback, crossfading key status line, responsive Narrow (< 460 px) and Compact (< 380 px) breakpoints, and `Full`/`Reduced`/`Off` motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Interactive SDK quickstart & API-key onboarding card rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Gliding framework tabs (Node.js, Python, Go, cURL, .NET, or custom) and JS package-manager tabs (npm, pnpm, yarn, bun) with a critically damped 0.24 s spring highlight pill and roving keyboard focus.
- **Semantic roles**: `img`, `status`, `tab`, `tablist`.
- **ARIA attributes**: `aria-busy`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Syntax-highlighted monospace code blocks (Arc Light/Dark OKLCH palette) reserving the tallest snippet's line count so switching frameworks never shifts layout, with live inline `{{key}}` wipe-in (340 ms) + tint fade (240 ms) and live API key Mask/Reveal toggle.
- **Responsive**: One-click Copy → Check spring-morphing buttons on every step, Generate / New / Try again key workflow with sync or async AsyncKeyGenerator + simulated demo fallback, crossfading key status line, responsive Narrow (< 460 px) and Compact (< 380 px) breakpoints, and `Full`/`Reduced`/`Off` motion compliance.

## API reference

Public properties and callbacks on `InstallSnippet`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ApiKey` | `string?` | `null` | Optional pre-supplied API key (hides Generate key button when non-empty). |
| `CompactWidth` | `double` | `380` | Below this width framework tabs drop marks and version pill hides (default 380 px). |
| `ContainerWidthOverride` | `double?` | `null` | Optional container width override for responsive breakpoint testing. |
| `Description` | `string` | `"Three steps to your first event."` | Short subtitle under the title. |
| `KeyPlaceholder` | `string` | `"YOUR_API_KEY"` | Placeholder token shown before generating a key (default `"YOUR_API_KEY"`). |
| `Labels` | `InstallSnippetLabels` | `Default` | All visible UI strings and screen-reader announcements. |
| `MaskApiKey` | `bool` | `false` | Masks the active API key in displayed code while keeping clipboard copy unmasked. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance Full / Reduced / Off motion compliance override. |
| `NarrowWidth` | `double` | `460` | Below this width padding tightens and package manager tabs show monograms only (default 460 px). |
| `PackageManager` | `InstallSnippetPackageManager` | `Npm` | JS package manager for step 1 (Npm, Pnpm, Yarn, Bun). |
| `SelectedFramework` | `string?` | `"node"` | Active framework tab id. |
| `Simulation` | `InstallSnippetSimulation?` | `null` | Demo SDK frameworks and invented key prefix when Frameworks is not set. |
| `Title` | `string` | `"Get started in 30 seconds"` | Card heading. |
| `Version` | `string?` | `"v2.4.0"` | SDK version pill text; null or empty hides the pill. |
| `Frameworks` | `IReadOnlyList<InstallSnippetFramework>?` | `DefaultFrameworks` | SDK framework tabs (Node.js, Python, Go, cURL, .NET by default); supports 3-step InstallSnippetFile definitions. |
| `AsyncKeyGenerator` | `Func<CancellationToken, Task<string>>?` | `null` | Optional asynchronous custom key factory supporting cancellation & failure recovery (official AwA.Arc API). |
| `KeyGenerator` | `Func<string>?` | `null` | Optional synchronous custom key factory (existing API). |
| `OnCopied` | `Action<string, string>?` | `null` | Invoked when the user copies a command or snippet (`"install"` / `"key"` / `"code"`, text). |
| `OnFrameworkChanged` | `Action<string>?` | `null` | Invoked when the user switches frameworks. |
| `OnKeyGenerated` | `Action<string>?` | `null` | Invoked when a new API key is generated. |
| `OnKeyGeneratedDetail` | `Action<string, bool>?` | `null` | Invoked when a new API key is generated, including whether it was simulated. |
| `OnPackageManagerChanged` | `Action<InstallSnippetPackageManager>?` | `null` | Invoked when the user switches JS package managers. |
| `OnReady` | `Action<InstallSnippet>?` | `null` | Invoked once mounted (useful for imperative control and fidelity testing). |
| `OnStepCopied` | `Action<InstallSnippetStep, string>?` | `null` | Invoked when a step's snippet is copied (official step enum + exact clipboard text). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentKey` | `string?` | `not extracted` | Read-only current key state exposed by the component. |
| `IsKeyMasked` | `bool` | `not extracted` | Read-only is key masked state exposed by the component. |
| `KeyState` | `InstallSnippetKeyState` | `not extracted` | Read-only key state state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `InstallSnippetFile` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FileName` | `string?` | `—` | Text data supplied by the consuming application. |
| `Code` | `string?` | `—` | Optional explicit step 3 snippet (the code that sends the first request/event). |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Language` | `string?` | `—` | Optional explicit highlighting language for step 3 (inferred from FileName when null). |

### `InstallSnippetFramework` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `UsesJsPackageManager` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `PackageName` | `string` | `—` | Text data supplied by the consuming application. |
| `InstallCommand` | `string` | `—` | Text data supplied by the consuming application. |
| `FileName` | `string` | `—` | Text data supplied by the consuming application. |
| `CodeTemplate` | `string` | `—` | Text data supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `—` | Optional custom 24×24 stroked SVG mark; null uses the built-in mark for known ids. |
| `Install` | `InstallSnippetFile?` | `—` | Optional explicit step 1 snippet when UsesJsPackageManager is false. |
| `Key` | `InstallSnippetFile?` | `—` | Optional explicit step 2 snippet (where the API key goes, with `{{key}}`). |
| `Code` | `InstallSnippetFile?` | `—` | Optional explicit step 3 snippet (the code that sends the first request/event). |
| `PackagesDescription` | `string?` | `—` | Optional step 1 description when installing packages via npm/pnpm/yarn/bun. |
| `Language` | `string?` | `—` | Optional explicit highlighting language for step 3 (inferred from FileName when null). |

### `InstallSnippetKeyState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Placeholder` | `0` | No key has been provisioned yet (alias for Idle). |
| `Idle` | `0` | No key has been asked for yet (or the app passes its own key). |
| `Generating` | `1` | The key generator is running. |
| `Ready` | `2` | A key was generated and is in the snippets. |
| `Failed` | `3` | The key generator failed; the button reads Try again. |

### `InstallSnippetLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `InstallTitle` | `string` | `—` | The title of step 1. |
| `KeyTitle` | `string` | `—` | The title of step 2. |
| `CodeTitle` | `string` | `—` | The title of step 3. |
| `InstallDescription` | `string` | `—` | Step 1's line when the snippet has no description of its own. |
| `KeyDescription` | `string` | `—` | Step 2's line when the snippet has no description of its own. |
| `CodeDescription` | `string` | `—` | Step 3's line when the snippet has no description of its own. |
| `Terminal` | `string` | `—` | The file name of a package install command. |
| `GenerateKey` | `string` | `—` | The Generate key button before a key exists. |
| `NewKey` | `string` | `—` | The button once a key was generated (it asks for another). |
| `TryAgain` | `string` | `—` | The button after the key generator failed. |
| `MaskKey` | `string` | `—` | Label for the mask/reveal button when the key is currently visible. |
| `RevealKey` | `string` | `—` | Label for the mask/reveal button when the key is currently masked. |
| `KeyHint` | `string` | `—` | The line under the key snippet before a key exists, when the app creates real keys. |
| `SimulatedHint` | `string` | `—` | The line under the key snippet when no key generator is set: keys are invented on the spot. |
| `Creating` | `string` | `—` | The line while the key generator runs. |
| `Created` | `string` | `—` | The line once a real key is in the snippets. |
| `CreatedSimulated` | `string` | `—` | The line once an invented key is in the snippets. |
| `KeyError` | `string` | `—` | The line when the key generator failed without a message of its own. |
| `Frameworks` | `string` | `—` | The name of the framework tab list. |
| `PackageManagers` | `string` | `—` | The name of the package manager tab list. |

### `InstallSnippetPackageManager` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Npm` | `0` | `npm install`. |
| `Pnpm` | `1` | `pnpm add`. |
| `Yarn` | `2` | `yarn add`. |
| `Bun` | `3` | `bun add`. |

### `InstallSnippetSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Frameworks` | `IReadOnlyList<InstallSnippetFramework>` | `—` | The framework tabs, in order (write `{{key}}` where the key goes). |
| `KeyPrefix` | `string` | `—` | The prefix of an invented key, such as `"demo_"`: make it obvious that the key is not real. |

### `InstallSnippetStep` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Install` | `0` | Optional explicit step 1 snippet when UsesJsPackageManager is false. |
| `Key` | `1` | Optional explicit step 2 snippet (where the API key goes, with `{{key}}`). |
| `Code` | `2` | Optional explicit step 3 snippet (the code that sends the first request/event). |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Growth/Ai/InstallSnippet.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
