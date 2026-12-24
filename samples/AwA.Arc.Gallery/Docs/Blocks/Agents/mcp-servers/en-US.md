---
title: "MCP servers"
summary: "Manage the tool servers an assistant can call: each server with a live health badge, transport tag, latency, error log and Reconnect action, per-tool switches, and an inline form to add servers by URL or command."
---

<Demo name="MCP servers" />

## When to use

`McpServers` is the control panel for Model Context Protocol (MCP) tool servers connected to an assistant or agent workspace. The header reports how many servers are connected (`N of M tool servers connected`) and toggles an inline `Add MCP server` form supporting both `URL (SSE / HTTP)` and `Command (stdio)` transports. Each server card displays its health badge (`Connected`, `Degraded`, `Error`), transport badge (`URL` or `Command`), endpoint string, latency in milliseconds, a `Reconnect` button and monospace diagnostic log when unhealthy, and a two-column grid of per-tool `Switch` toggles.

- **Agent tool server administration**: Inspect connected GitHub, Postgres, and Linear MCP servers, monitor latency, and recover degraded or unauthorized connections with `Reconnect`.
- **Granular least-privilege control**: Disable high-impact write tools (such as `create_issue_comment` or `update_issue_state`) individually via per-tool switches while keeping read tools active.
- **Onboarding new tool servers**: Open the inline `Add server` form to register a new SSE/HTTP endpoint or local stdio command and immediately add it to the active list.

## When not to use

- **Directory of third-party OAuth app connectors**: Use [Integrations](/arc/integrations) for high-level SaaS app connections rather than MCP tool servers and individual tool switches.
- **Managing raw API keys or environment variables**: Use [API keys](/arc/api-keys) or [Env variables](/arc/env-variables) when editing credentials and secrets.
- **Picking the assistant's LLM**: Use [Model picker](/arc/model-picker) or [Provider status](/arc/provider-status) for model selection and inference provider health.

## Usage

Install `AwAUI.Arc.Blocks.Ai` and register Arc theme tokens and AI block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<McpServers Class="max-w-4xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new McpServers
{
    Class = "max-w-4xl",
}
```

### Anatomy and states

- **Header bar**: Displays the server icon, `"MCP servers"` title, live connected summary, and an `Add server` toggle button.
- **Inline add form (`Add MCP server`)**: Appears at the top of the card body when toggled open, featuring `URL (SSE / HTTP)` and `Command (stdio)` transport pills, name and endpoint `Input` fields with transport-aware placeholders, and `Cancel` / `Connect server` buttons.
- **Server cards**:
  - **Identity & telemetry**: Server name, health badge (`Connected`, `Degraded`, `Error`) with status dot, transport badge (`URL` / `Command`), monospace endpoint/command string, latency counter (`84 ms`, `460 ms`), and a `Reconnect` button whenever health is not `Connected`.
  - **Diagnostic log banner**: Renders monospace warning or error logs (such as connection pool saturation or HTTP 401 token expiry) with matching semantic border/background tints; cleared upon reconnection.
  - **Per-tool switches (`grid-cols-1 sm:grid-cols-2`)**: Lists each tool's monospace name, one-line description, and an interactive `Switch` toggle.

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-raised`, `--arc-warning`, `--arc-warning-subtle`

## Motion

- Server cards transition border and background styles over `160ms var(--ease-arc-standard)` via `.arc-ai-card`.
- Transport selector pills use `.arc-block-pill` transitions (`150ms`), and per-tool `Switch` controls follow Arc's native toggle spring.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** narrows transitions to `120ms` opacity fades without transforms, and **Off** snaps all updates immediately.

## Accessibility and keyboard

- Server health never relies on color alone: each badge combines a dot indicator, semantic tint, and explicit text (`Connected`, `Degraded`, `Error`), while diagnostic logs pair color with explicit `[WARN]` / `[ERR]` prefixes.
- Transport pills use `type="button"` and `aria-pressed`, and every tool `Switch` and action button (`Add server`, `Reconnect`, `Cancel`, `Connect server`) sits in natural DOM tab order.
- A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces toggled tools, reconnections, and newly added servers.

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across `Add server`, inline form transport pills/inputs/buttons, `Reconnect` triggers, and each tool's `Switch`. |
| `Enter` or `Space` | Opens/closes the add form, selects `URL` or `Command` transport, reconnects a server, or submits `Connect server`. |
| `Space` on tool `Switch` | Enables or disables the focused MCP tool. |

## API reference

Public properties on `McpServers` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Integrations](/arc/integrations): Catalog of third-party workspace apps to connect.
- [API keys](/arc/api-keys): Create, scope, and revoke workspace API keys.
- [Env variables](/arc/env-variables): Manage environment variables for local or hosted tool runtimes.
- [Agent builder](/arc/agent-builder): Enable or disable tools inside an agent's configuration workspace.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/McpServers.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
