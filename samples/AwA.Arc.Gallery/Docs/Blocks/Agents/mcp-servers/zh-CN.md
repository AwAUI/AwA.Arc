---
title: "MCP 服务器"
summary: "管理助手可调用的 Model Context Protocol 工具服务器：每个服务器展示实时健康状态徽章、传输方式标签、延迟、诊断错误日志与重连按钮，提供单工具开关网格以及按 URL 或命令添加服务器的内联表单。"
---

<Demo name="MCP servers" />

## 何时使用

`McpServers` 用于集中管理助手或智能体工作区接入的 Model Context Protocol（MCP）工具服务器。头部栏实时汇总已连接数量（`N of M tool servers connected`），并提供 `Add server` 按钮展开支持 `URL (SSE / HTTP)` 与 `Command (stdio)` 两种传输方式的内联添加表单。每张服务器卡片展示健康状态徽章（`Connected`、`Degraded`、`Error`）、传输标签、终端地址或命令、毫秒级延迟、异常时的 `Reconnect` 按钮与等宽诊断日志横幅，以及两列排列的单工具 `Switch` 开关网格。

- **智能体工具服务器运维**：监控 GitHub、Postgres、Linear 等 MCP 服务器的连接健康度与延迟，对降级或授权过期连接一键 `Reconnect`。
- **细粒度最小权限控制**：通过每个工具独立的 `Switch` 关闭写入类高风险工具（如 `create_issue_comment`、`update_issue_state`），同时保留只读查询工具在线。
- **接入新工具服务**：通过内联表单配置名称与 SSE/HTTP 地址或本地 stdio 命令，立即添加并连接至可用工具列表。

## 何时不用

- **第三方 SaaS 应用连接目录**：请使用 [Integrations](/arc/integrations)。
- **API 密钥或环境变量管理**：请使用 [API keys](/arc/api-keys) 或 [Env variables](/arc/env-variables)。
- **选择底层大模型或查看推理商状态**：请使用 [Model picker](/arc/model-picker) 或 [Provider status](/arc/provider-status)。

## 用法

安装 `AwAUI.Arc.Blocks.Ai`，并在应用启动时注册 Arc 主题令牌与 AI 区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui`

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

### 结构与状态

- **头部栏**：显示服务器图标、`"MCP servers"` 标题、实时连接汇总，以及 `Add server` 展开/收起按钮。
- **内联添加表单（`Add MCP server`）**：包含 `URL (SSE / HTTP)` 与 `Command (stdio)` 传输模式胶囊、服务器名称与端点输入框（带随传输模式切换的占位提示），以及 `Cancel` 与 `Connect server` 按钮。
- **服务器卡片**：
  - **标识与遥测**：展示服务器名称、带圆点的健康徽章（`Connected`、`Degraded`、`Error`）、传输标签（`URL` / `Command`）、等宽端点/命令字符串、延迟计数（如 `84 ms`、`460 ms`），并在非 `Connected` 状态下提供 `Reconnect` 按钮。
  - **诊断日志横幅**：存在警告或错误时展示等宽日志内容（如连接池饱和或 HTTP 401 令牌过期），重连成功后自动清除。
  - **单工具开关网格（`grid-cols-1 sm:grid-cols-2`）**：列出每个工具的等宽名称、简短说明与独立 `Switch` 开关。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-danger-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-raised`、`--arc-warning`、`--arc-warning-subtle`

## 动效

- 服务器卡片通过 `.arc-ai-card` 在 `160ms var(--ease-arc-standard)` 内过渡边框与底色。
- 传输方式切换胶囊复用 `.arc-block-pill` 过渡（`150ms`），单工具 `Switch` 沿用 Arc 开关弹簧动效。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度渐变并取消位移，**Off** 模式立即生效。

## 无障碍与键盘

- 服务器健康状态不依赖单一颜色表达：每个徽章同时使用圆点、语义色调与明确文本（`Connected`、`Degraded`、`Error`），诊断日志同时附带 `[WARN]` / `[ERR]` 文本前缀。
- 传输模式胶囊设置 `type="button"` 与 `aria-pressed`，所有按钮与工具 `Switch` 按自然 DOM 顺序可达。
- 内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）在工具开关切换、重连以及新增服务器时播报状态。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `Add server`、添加表单内的传输胶囊/输入框/按钮、`Reconnect` 按钮以及各工具 `Switch` 之间移动焦点。 |
| `Enter` 或 `Space` | 打开/关闭添加表单、切换 `URL`/`Command` 传输方式、重连服务器或提交 `Connect server`。 |
| 在工具 `Switch` 上按 `Space` | 启用或禁用当前聚焦的 MCP 工具。 |

## API 参考

`McpServers` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Integrations](/arc/integrations)：浏览并连接第三方工作区应用目录。
- [API keys](/arc/api-keys)：创建、配置权限范围并吊销工作区 API 密钥。
- [Env variables](/arc/env-variables)：管理本地或托管工具运行时的环境变量。
- [Agent builder](/arc/agent-builder)：在智能体配置面板中启用或停用工具权限。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/McpServers.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
