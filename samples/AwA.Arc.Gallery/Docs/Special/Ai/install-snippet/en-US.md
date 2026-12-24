---
title: "Install snippet"
summary: "A three-step SDK quickstart card with gliding framework and package-manager tabs, height-reserved syntax-highlighted snippets, live API key wipe-in, and mask/reveal support."
---

<Demo name="Interactive 3-step SDK quickstart" />

## When to use

`InstallSnippet` turns SDK onboarding into a structured "get started in 30 seconds" card. Gliding framework tabs (`Node.js`, `Python`, `Go`, `cURL`, `.NET`, or custom stacks) select the developer's stack, and three numbered steps on a vertical rail (**Install**, **Add your key**, **Ship**) guide them from package installation to their first request. Step 1 adapts between `npm`, `pnpm`, `yarn`, and `bun` when a framework uses JavaScript packages; **Generate key** provisions a key and wipes it smoothly into every `{{key}}` placeholder in place, reserving line height for the tallest snippet so switching frameworks never shifts surrounding layout.

- **Multi-framework SDK quickstarts**: let developers switch stacks in one card instead of duplicating separate onboarding pages.
- **Post-signup onboarding & empty dashboards**: pair API key creation directly with runnable copy-paste snippets before the first event arrives.
- **Developer tool landing pages**: demonstrate minimal setup friction with built-in `InstallSnippetSimulation` demo keys.

## When not to use

- **A single code sample with no onboarding steps**: use [Code block](/arc/code-block) or [Copy button](/arc/copy-button).
- **Interactive API request builders with live parameters and responses**: build a dedicated API playground instead.
- **Managing, rotating, and revoking existing secret keys**: use [Provider keys](/arc/provider-keys) for full key management.
- **General tabbed content outside SDK onboarding**: use [Tabs](/arc/tabs).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<InstallSnippet Title="Get started in 30 seconds"
                Description="Three steps to your first event."
                Version="v2.4.0"
                KeyPlaceholder="YOUR_API_KEY"
                SelectedFramework="node"
                AsyncKeyGenerator="@CreateApiKeyAsync"
                OnStepCopied="@HandleStepCopied" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var snippet = new InstallSnippet
{
    KeyPlaceholder = "YOUR_CONTOSO_KEY",
    Frameworks =
    [
        new InstallSnippetFramework("ruby", "Ruby", false, "", "", "", "")
        {
            Install = new InstallSnippetFile("Terminal", "gem install contoso-labs"),
            Key = new InstallSnippetFile(".env", "CONTOSO_KEY={{key}}"),
            Code = new InstallSnippetFile("app.rb", "client = Contoso::Client.new(api_key: ENV['CONTOSO_KEY'])\nclient.track('hello_world')"),
        },
        new InstallSnippetFramework("node", "Node.js", true, "contoso-sdk", "", "index.ts",
            "import { Contoso } from 'contoso-sdk';\nconst client = new Contoso('{{key}}');"),
    ],
    AsyncKeyGenerator = async cancellationToken =>
    {
        var key = await apiKeyService.CreateDemoKeyAsync(cancellationToken);
        return key.Secret;
    },
    OnStepCopied = (step, text) => Analytics.Track("onboarding_copy", step.ToString()),
};
```

Returning a key from `AsyncKeyGenerator` (or synchronous `KeyGenerator`) wipes the token smoothly into step 2 and step 3; throwing surfaces the exception message in step 2 with an alert icon and switches the button to **Try again**. With no key generator configured, clicking **Generate key** creates a clearly labeled simulated key (`Simulation?.KeyPrefix` or default demo prefix) and announces that nothing was sent over the network.

### Anatomy

1. **Header**: `Title`, `Description`, and an optional muted `Version` pill at top right (`null` or empty hides it).
2. **Framework & package-manager tabs**: `Node.js`, `Python`, `Go`, `cURL`, `.NET` (or custom `Frameworks`) with a critically damped `0.24 s` gliding highlight pill, plus `npm`, `pnpm`, `yarn`, `bun` tabs aligned beside step 1 when `UsesJsPackageManager` is `true`.
3. **Numbered step rail**: three vertical steps (`Install`, `Add your key`, `Ship`) whose numbered badges morph into accented checkmarks once copied.
4. **Code blocks & key bar**: OKLCH syntax-highlighted code surface sized to the tallest snippet across frameworks, Copy → Check morphing buttons on every step, and step 2's **Generate key** / **Mask** / **Reveal** controls and crossfading key status line.

## Examples

### Signed-in reader with pre-supplied & masked API key

When `ApiKey` is supplied for a signed-in user, the **Generate key** button and creation hint hide automatically while the **Mask** / **Reveal** toggle (`MaskApiKey` / `ToggleKeyMask()`) lets users obscure or inspect their active key on screen without altering the unmasked value copied to the clipboard.

<Demo name="Signed-in reader with pre-supplied & masked API key" />

### Compact & Narrow responsive cards

`InstallSnippet` adapts to its own width (or `ContainerWidthOverride`): below `460 px` (`NarrowWidth`), card padding tightens and JS package-manager tabs condense to monograms (preserving tooltips and screen-reader names); below `380 px` (`CompactWidth`), framework tabs drop their marks and the `Version` pill hides cleanly. Long code lines scroll horizontally inside each snippet block without overflowing the page.

<Demo name="Compact & Narrow responsive cards" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnCopied`, `OnFrameworkChanged`, `OnKeyGenerated`, `OnKeyGeneratedDetail`, `OnPackageManagerChanged`, `OnReady`, `OnStepCopied`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers update via a single `UIClock` loop with zero per-frame DOM rebuilds and zero idle timers when settled:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Tab highlight pill | Glides across tabs on a bounce-free `0.24 s` critically damped spring | Moves immediately | Immediate |
| Snippets, filenames & descriptions | Crossfade (`100 ms` out, `160 ms` in with `2 px` rise) inside fixed-height cells | `120 ms` crossfade, no rise | Immediate |
| Generated key wipe-in | Placeholder slot eases to key width while key wipes in over `340 ms` and tint fades over `240 ms` | Key appears immediately; tint fades | Immediate |
| Copied step marker | Step number fades into an accent-filled checkmark | Check fades in over `120 ms` | Immediate |

## Accessibility and keyboard

- Framework and package-manager strips use `tablist` and `tab` roles with roving `Tab` focus and `aria-selected` states.
- Steps expose an ordered list where completed steps announce completion and pair color with check icons; errors display an alert glyph and switch the button to **Try again**.
- A polite live region (`aria-live="polite"`) announces framework switches, key generation (noting simulated keys), errors, and copy confirmations; decorative framework marks set `aria-hidden="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the active framework tab, active package-manager tab, step copy buttons, **Mask**/**Reveal**, and **Generate key**. |
| `ArrowLeft` / `ArrowRight` | Moves selection to the previous or next tab inside the focused tab list (with wrap-around). |
| `Home` / `End` | Jumps to the first or last tab inside the focused tab list. |
| `Enter` / `Space` | Copies the focused snippet, toggles key masking, or triggers key generation. |

## API reference

Public properties and callbacks on `InstallSnippet`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ApiKey` | `string?` | `null` | Optional pre-supplied API key (hides Generate key button when non-empty). |
| `CompactWidth` | `double` | `380` | Width below which framework tabs drop marks and the version pill hides. |
| `ContainerWidthOverride` | `double?` | `null` | Optional container width override for deterministic responsive testing. |
| `Description` | `string` | `"Three steps to your first event."` | Short subtitle displayed beneath `Title`. |
| `KeyPlaceholder` | `string` | `"YOUR_API_KEY"` | Placeholder token replacing `{{key}}` before a key is provisioned. |
| `Labels` | `InstallSnippetLabels` | `Default` | All visible UI strings and screen-reader announcements. |
| `MaskApiKey` | `bool` | `false` | Masks the active API key in displayed snippets while keeping clipboard copies unmasked. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `NarrowWidth` | `double` | `460` | Width below which padding tightens and package-manager tabs show monograms only. |
| `PackageManager` | `InstallSnippetPackageManager` | `Npm` | JavaScript package manager for step 1 (`Npm`, `Pnpm`, `Yarn`, `Bun`). |
| `SelectedFramework` | `string?` | `"node"` | Active framework tab id. |
| `Simulation` | `InstallSnippetSimulation?` | `null` | Demo SDK frameworks and simulated key prefix when `Frameworks` is `null`. |
| `Title` | `string` | `"Get started in 30 seconds"` | Card heading text. |
| `Version` | `string?` | `"v2.4.0"` | SDK version pill text; `null` or empty hides the pill. |
| `Frameworks` | `IReadOnlyList<InstallSnippetFramework>?` | `DefaultFrameworks` | SDK framework tabs (`Node.js`, `Python`, `Go`, `cURL`, `.NET` by default). |
| `AsyncKeyGenerator` | `Func<CancellationToken, Task<string>>?` | `null` | Optional async key factory supporting cancellation and failure recovery. |
| `KeyGenerator` | `Func<string>?` | `null` | Optional synchronous custom key factory. |
| `OnCopied` | `Action<string, string>?` | `null` | Invoked when a step snippet is copied with step id (`"install"` / `"key"` / `"code"`) and text. |
| `OnFrameworkChanged` | `Action<string>?` | `null` | Invoked when the user switches framework tabs. |
| `OnKeyGenerated` | `Action<string>?` | `null` | Invoked when a new API key is generated. |
| `OnKeyGeneratedDetail` | `Action<string, bool>?` | `null` | Invoked when a key is generated with `(key, isSimulated)`. |
| `OnPackageManagerChanged` | `Action<InstallSnippetPackageManager>?` | `null` | Invoked when the user switches JS package managers. |
| `OnReady` | `Action<InstallSnippet>?` | `null` | Invoked once mounted for imperative control (`SelectFramework`, `CopyStep`, `ToggleKeyMask`). |
| `OnStepCopied` | `Action<InstallSnippetStep, string>?` | `null` | Invoked when a step's snippet is copied with `InstallSnippetStep` and clipboard text. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentKey` | `string?` | `Read-only` | Read-only active API key (`ApiKey` or generated key), or `null` before provisioning. |
| `IsKeyMasked` | `bool` | `Read-only` | Read-only effective masked display state of the active key. |
| `KeyState` | `InstallSnippetKeyState` | `Read-only` | Read-only provisioning state (`Idle`, `Generating`, `Ready`, `Failed`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring tab glide, crossfades, key wipe-in, and step checkmark morphing. |
| `Reduced` | `1` | Reduced motion: short crossfades and key tint fade without spring travel. |
| `Off` | `2` | Motion disabled: tab selections, snippets, keys, and step checks snap immediately. |

### `InstallSnippetFile` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FileName` | `string?` | `—` | Header label shown above the snippet (e.g. `"Terminal"`, `".env"`, `"Program.cs"`). |
| `Code` | `string?` | `—` | Snippet source code (supports `{{key}}` placeholder substitution). |
| `Description` | `string?` | `—` | Optional step subtitle overriding the default description for this step. |
| `Language` | `string?` | `—` | Explicit syntax-highlighting language; inferred from `FileName` when `null`. |

### `InstallSnippetFramework` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable framework identifier (`"node"`, `"python"`, `"go"`, `"curl"`, `"dotnet"`, etc.). |
| `Name` | `string` | `—` | Display label rendered in the framework tab strip. |
| `UsesJsPackageManager` | `bool` | `—` | Shows `npm` / `pnpm` / `yarn` / `bun` switcher beside step 1 when `true`. |
| `PackageName` | `string` | `—` | Package name(s) installed by the JS package manager in step 1. |
| `InstallCommand` | `string` | `—` | Explicit install command used when `Install` file is not supplied. |
| `FileName` | `string` | `—` | Step 3 filename when `Code` file is not supplied. |
| `CodeTemplate` | `string` | `—` | Step 3 code template (with `{{key}}`) when `Code` file is not supplied. |
| `Mark` | `SvgDocument?` | `—` | Optional `24 × 24` stroked SVG mark; `null` uses built-in marks for known ids. |
| `Install` | `InstallSnippetFile?` | `—` | Explicit step 1 file definition when `UsesJsPackageManager` is `false`. |
| `Key` | `InstallSnippetFile?` | `—` | Explicit step 2 file definition containing `{{key}}`. |
| `Code` | `InstallSnippetFile?` | `—` | Explicit step 3 file definition sending the first request/event. |
| `PackagesDescription` | `string?` | `—` | Optional step 1 description used when `UsesJsPackageManager` is `true`. |
| `Language` | `string?` | `—` | Explicit step 3 highlighting language; inferred from `FileName` when `null`. |

### `InstallSnippetKeyState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Placeholder` | `0` | No key provisioned yet (alias of `Idle`). |
| `Idle` | `0` | No key requested yet, or host supplies its own `ApiKey`. |
| `Generating` | `1` | Key generator delegate is currently executing. |
| `Ready` | `2` | A generated or supplied key is active in the snippets. |
| `Failed` | `3` | Key generation threw an exception; button reads `"Try again"`. |

### `InstallSnippetLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `InstallTitle` | `string` | `—` | Heading of step 1 (`"Install"`). |
| `KeyTitle` | `string` | `—` | Heading of step 2 (`"Add your key"`). |
| `CodeTitle` | `string` | `—` | Heading of step 3 (`"Ship"`). |
| `InstallDescription` | `string` | `—` | Default description for step 1 when snippet `Description` is unset. |
| `KeyDescription` | `string` | `—` | Default description for step 2 when snippet `Description` is unset. |
| `CodeDescription` | `string` | `—` | Default description for step 3 when snippet `Description` is unset. |
| `Terminal` | `string` | `—` | Default filename label for shell install commands (`"Terminal"`). |
| `GenerateKey` | `string` | `—` | Button label before a key exists. |
| `NewKey` | `string` | `—` | Button label to rotate/generate another key after one exists. |
| `TryAgain` | `string` | `—` | Button label after key generation fails. |
| `MaskKey` | `string` | `—` | Toggle label when the active key is currently visible. |
| `RevealKey` | `string` | `—` | Toggle label when the active key is currently masked. |
| `KeyHint` | `string` | `—` | Status line under step 2 before generating a real key. |
| `SimulatedHint` | `string` | `—` | Status line under step 2 explaining keys are simulated when no generator is set. |
| `Creating` | `string` | `—` | Status line while key generation is in flight. |
| `Created` | `string` | `—` | Status line after a real key is injected into snippets. |
| `CreatedSimulated` | `string` | `—` | Status line after a simulated key is injected into snippets. |
| `KeyError` | `string` | `—` | Fallback error message when key generation fails without an exception message. |
| `Frameworks` | `string` | `—` | Accessible name of the framework tab list. |
| `PackageManagers` | `string` | `—` | Accessible name of the package-manager tab list. |

### `InstallSnippetPackageManager` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Npm` | `0` | Generates `npm install <packages>` commands. |
| `Pnpm` | `1` | Generates `pnpm add <packages>` commands. |
| `Yarn` | `2` | Generates `yarn add <packages>` commands. |
| `Bun` | `3` | Generates `bun add <packages>` commands. |

### `InstallSnippetSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Frameworks` | `IReadOnlyList<InstallSnippetFramework>` | `—` | Ordered simulated framework tabs using `{{key}}` placeholders. |
| `KeyPrefix` | `string` | `—` | Prefix applied to generated demo keys (e.g. `"demo_"`). |

### `InstallSnippetStep` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Install` | `0` | Step 1: package or CLI installation snippet. |
| `Key` | `1` | Step 2: environment or key configuration snippet with `{{key}}`. |
| `Code` | `2` | Step 3: minimal code snippet sending the first API call or event. |

## Related

- [Code block](/arc/code-block): Standalone syntax-highlighted code snippet with copy.
- [Copy button](/arc/copy-button): Compact copy-to-clipboard button for single values.
- [Provider keys](/arc/provider-keys): Secret API key management, masking, and rotation view.
- [Tabs](/arc/tabs): General tabbed navigation control.

## Source

- `src/AwA.Arc.Special.Growth/Ai/InstallSnippet.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
