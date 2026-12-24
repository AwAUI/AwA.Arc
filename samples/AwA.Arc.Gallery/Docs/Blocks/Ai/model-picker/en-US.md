---
title: "Model picker"
summary: "Choose a model and its reasoning effort from one compact pill: featured models with a note each, an effort setting, every other model by provider, and a summary of what the choice costs."
---

<Demo name="Model picker" />

## When to use

`ModelPicker` — Choose a model and its reasoning effort from one compact pill: featured models with a note each, an effort setting, every other model by provider, and a summary of what the choice costs.

- Use when you need choose a model and its reasoning effort from one compact pill: featured models with a note each, an effort setting, every other model by provider, and a summary of what the choice costs.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ModelPicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | Model descriptors rendered or managed by the component. |
| `OnSelectionChanged` | `Action<AiModelDescriptor, AiModelEffort>?` | `null` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AiModelDescriptor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `ShortName` | `string` | `—` | Text data supplied by the consuming application. |
| `Provider` | `string` | `—` | Text data supplied by the consuming application. |
| `ProviderDotClass` | `string` | `—` | Text data supplied by the consuming application. |
| `Blurb` | `string` | `—` | Text data supplied by the consuming application. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `ContextTokens` | `long` | `—` | Numeric value supplied by the consuming application. |
| `MaxOutputTokens` | `long` | `—` | Numeric value supplied by the consuming application. |
| `InputPricePerMillion` | `decimal` | `—` | Numeric value supplied by the consuming application. |
| `OutputPricePerMillion` | `decimal` | `—` | Numeric value supplied by the consuming application. |
| `LatencyMs` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Featured` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Tag` | `string?` | `—` | Text data supplied by the consuming application. |
| `SupportsEffort` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `DefaultEffort` | `AiModelEffort` | `—` | Structured data supplied by the consuming application. |

### `AiModelEffort` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Low` | `0` |  |
| `Medium` | `1` |  |
| `High` | `2` |  |

## Related

- [AI chat](/arc/ai-chat): A chat with an assistant that fills its container: a title menu, a model button and a new chat button on top, a thread with streamed Markdown replies, collapsible reasoning, tool chips, numbered citations and message actions, and a message box at the bottom.
- [AI composer](/arc/ai-composer): The prompt box of an AI app: a text area that grows, slash commands and @ mentions that become tokens, attachments that upload in place, tool toggles, a model and effort menu, a character counter and a send button that becomes a stop button.
- [AI answer](/arc/ai-answer): A page that answers one question like an article: reasoning, source cards, a streamed answer with headings, lists, a table, code and numbered citations that light the sentence they support, then actions, related questions and a follow-up box.
- [Model arena](/arc/model-arena): A blind test of two models: one prompt goes to two anonymous models, both answers stream in at the same pace, and the models are revealed after the vote, with time to first token, speed and cost per answer and a standings list.
- [Prompt studio](/arc/prompt-studio): A card to edit a prompt template with colored variable chips, try it on saved test cases, and compare and ship versions: version and model menus, variable fields, a Run button and an output panel for the reply.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelPicker.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
