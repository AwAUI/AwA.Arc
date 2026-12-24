---
title: "A2UI surface"
summary: "Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch."
---

<Demo name="Agent-Driven A2UI v1.0 Surface & Live JSONL" />

## When to use

`A2UISurfaceView` — Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

- Use when you need agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.
- **IDE and desktop workbenches**: compose dockable panes, command ribbons, node-graph editors, or spreadsheet-grade grids.
- **Agent-driven UI surfaces**: render declarative protocol payloads with two-way data bindings and typed action dispatch.
- **Long-form block authoring**: edit rich documents with code blocks, tables, and live Markdown/HTML round-tripping.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.A2UI` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.A2UI
```

```csharp
ArcTheme.Register();
AwA.Arc.A2UI.ArcA2UIControls.Register();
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

## Responsive and performance notes

- **Responsive**: Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.
- **Performance**: Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.
- **Performance**: Give it a Renderer and a SurfaceId (it waits for the surface to be created and clears when deleted), or a Surface directly.

## API reference

Public properties and callbacks on `A2UISurfaceView`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Registry` | `A2UIComponentRegistry?` | `null` | Component registry; null uses Default. |
| `Renderer` | `A2UIRenderer?` | `null` | Protocol state machine processing createSurface, updateDataModel and updateComponents. |
| `ShowErrorPlaceholders` | `bool` | `false` | Renders diagnostic error strips for unknown or invalid components. |
| `Surface` | `A2UISurface?` | `null` | The surface to show directly; takes precedence over SurfaceId. |
| `SurfaceId` | `string?` | `null` | Target surface identifier to mount. |
| `PendingContent` | `Node?` | `null` | Shown while the surface or its root component has not arrived; null shows a skeleton. |
| `ErrorTemplate` | `Func<A2UIFallbackInfo, Node>?` | `null` | Builds a placeholder for an unknown or cyclic node. |
| `PendingTemplate` | `Func<A2UIFallbackInfo, Node>?` | `null` | Builds a placeholder for a pending child node. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ShownSurface` | `A2UISurface?` | `not extracted` | Read-only shown surface state exposed by the component. |

## Supporting types

### `A2UIAccessibility` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Live` | `string` | `—` | Text data supplied by the consuming application. |
| `Hidden` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `A2UICatalog` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | The catalog id (`catalogId`), usually URI-shaped. |
| `ProtocolVersion` | `string` | `—` | The protocol version the catalog is written for (`1.0`). |
| `Instructions` | `string?` | `—` | Text data supplied by the consuming application. |
| `Title` | `string?` | `—` | Display title shown in the UI. |
| `Document` | `JsonObject` | `—` | The catalog's JSON Schema document. Do not change it. |
| `Components` | `IReadOnlyDictionary<string, A2UIComponentDefinition>` | `—` | Collection data supplied by the consuming application. |
| `Functions` | `IReadOnlyDictionary<string, A2UIFunctionDefinition>` | `—` | Collection data supplied by the consuming application. |

### `A2UIComponentDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Catalog` | `A2UICatalog` | `—` | The catalog that defines the component. |
| `Name` | `string` | `—` | The component type name (`Text`, `Button`, ...). |
| `Schema` | `JsonObject` | `—` | The component's JSON Schema in the catalog document. |
| `Properties` | `IReadOnlyDictionary<string, A2UIPropertyShape>` | `—` | The component's properties and how each is read. |
| `Required` | `IReadOnlyCollection<string>` | `—` | The properties the schema requires. |
| `AllowedParents` | `IReadOnlyList<string>?` | `—` | Component types this one may be placed in (null: any). `Surface` means the surface root. |
| `AllowedChildren` | `IReadOnlyList<string>?` | `—` | Component types this one may contain (null: any). |
| `IsCheckable` | `bool` | `—` | True when the component accepts `@checks`. |
| `Description` | `string?` | `—` | The schema's description, if any. |

### `A2UIComponentModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | The component id. |
| `Type` | `string` | `—` | The component type (`Text`, `Button`, ...). |
| `Catalog` | `A2UICatalog?` | `—` | The catalog the component resolved to (null in lenient mode when it could not be resolved). |
| `Definition` | `A2UIComponentDefinition?` | `—` | The type's definition in Catalog, or null when the type is unknown. |
| `Properties` | `JsonObject` | `—` | The component's properties: everything except `id`, `component` and the `@` envelope keys. |
| `Accessibility` | `JsonObject?` | `—` | The `@accessibility` object, if any. |
| `Metadata` | `JsonObject?` | `—` | The `@metadata` object, if any. |
| `Checks` | `JsonArray?` | `—` | The `@checks` rules, if any. |
| `Raw` | `JsonObject` | `—` | The component object as received. |

### `A2UIComponentRegistry` (class)

### `A2UIDataModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `—` | Numeric value supplied by the consuming application. |
| `SubscriptionCount` | `int` | `—` | Numeric value supplied by the consuming application. |

### `A2UIFallbackInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ComponentId` | `string` | `—` | Text data supplied by the consuming application. |
| `ComponentType` | `string` | `—` | Text data supplied by the consuming application. |
| `CatalogId` | `string?` | `—` | Text data supplied by the consuming application. |
| `State` | `A2UINodeState` | `—` | Structured data supplied by the consuming application. |

### `A2UIFunctionDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Catalog` | `A2UICatalog` | `—` | The catalog that defines the component. |
| `Name` | `string` | `—` | The component type name (`Text`, `Button`, ...). |
| `Schema` | `JsonObject` | `—` | The component's JSON Schema in the catalog document. |
| `ReturnType` | `string` | `—` | The declared return type (`string`, `number`, `boolean`, `array`, `object`, `validationResult`, `any`, `void`). |
| `AllowedCallers` | `A2UIAllowedCallers` | `—` | Who may call the function. |
| `RequiresUserActivation` | `bool` | `—` | True when the function may only run inside a user gesture (for example `openUrl`). |
| `Args` | `IReadOnlyDictionary<string, A2UIPropertyShape>` | `—` | The arguments and how each is read. |
| `Implementation` | `A2UIFunction?` | `—` | The renderer-side implementation, or null when the function runs on the agent. |
| `Description` | `string?` | `—` | The schema's description, if any. |

### `A2UINode` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Surface` | `A2UISurface` | `—` | The surface the node belongs to. |
| `Parent` | `A2UINode?` | `—` | The parent node, or null for the root. |
| `InstanceId` | `string` | `—` | A key unique among the node's siblings and stable across updates (use it to reuse views). |
| `ComponentId` | `string` | `—` | The id of the component the node shows. |
| `Type` | `string` | `—` | Text data supplied by the consuming application. |
| `State` | `A2UINodeState` | `—` | The node state. |
| `DataPath` | `string` | `—` | The data scope: `/`, or the list item path inside a template. |
| `Index` | `int?` | `—` | The index of the list item inside a template, or null. |
| `Component` | `A2UIComponentModel?` | `—` | The component, or null while pending. |
| `Definition` | `A2UIComponentDefinition?` | `—` | Structured data supplied by the consuming application. |
| `Props` | `JsonObject` | `—` | The resolved property values (child and action properties keep their written form). |
| `Validation` | `IReadOnlyList<A2UIValidationResult>` | `—` | The results of the component's `@checks`. |
| `IsValid` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Accessibility` | `A2UIAccessibility` | `—` | The resolved `@accessibility` attributes. |
| `IsDisposed` | `bool` | `—` | True after the node left the tree. |

### `A2UINodeState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Resolved` | `0` | The component exists and its type is known. |
| `Pending` | `1` | The component is referenced but has not arrived yet. |
| `UnknownType` | `2` | The component's type is not in its catalog. |
| `Cyclic` | `3` |  |

### `A2UISurface` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Renderer` | `A2UIRenderer` | `—` | The renderer that owns the surface. |
| `Id` | `string` | `—` | The surface id. |
| `ProtocolVersion` | `string` | `—` | Text data supplied by the consuming application. |
| `DefaultCatalog` | `A2UICatalog?` | `—` | The surface's default catalog (null when `createSurface` named none). |
| `AvailableCatalogs` | `IReadOnlyList<A2UICatalog>` | `—` | The catalogs components and calls on this surface may use. |
| `SendDataModel` | `bool` | `—` | True when the agent asked for the data model with every outbound message. |
| `Metadata` | `JsonObject?` | `—` | The `metadata` of `createSurface`, if any. |
| `DataModel` | `A2UIDataModel` | `—` | The surface's data. |
| `Components` | `IReadOnlyDictionary<string, A2UIComponentModel>` | `—` | Collection data supplied by the consuming application. |
| `Root` | `A2UINode?` | `—` | Structured data supplied by the consuming application. |
| `IsDeleted` | `bool` | `—` | True after `deleteSurface`. |

### `A2UIValidationResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Valid` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Message` | `string?` | `—` | Text data supplied by the consuming application. |
| `Severity` | `string` | `—` | Text data supplied by the consuming application. |
| `Code` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsBlocking` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Dock layout](/arc/dock-layout): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Ribbon](/arc/ribbon): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Workflow canvas](/arc/workflow-canvas): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [Rich text editor](/arc/rich-text-editor): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [DataGrid (Spreadsheet)](/arc/spreadsheet-grid): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.

## Source

- `src/AwA.Arc.A2UI/Rendering/A2UISurfaceView.cs`
- NuGet package: `AwAUI.Arc.A2UI`
