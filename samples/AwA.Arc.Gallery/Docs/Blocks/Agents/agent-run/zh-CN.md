---
title: "智能体运行追踪"
summary: "实时展示单次 AI 智能体运行：顶部目标与运行状态、思考与工具调用输入输出时间线、改动文件与消息、耗时/token/费用统计，以及停止、重试和单步推进控制。"
---

<Demo name="Agent run" />

## 何时使用

`AgentRun` 用于展示单次自主智能体运行的完整执行轨迹。头部展示任务 `Goal`、状态徽章（`Completed`、`Running` 或 `Stopped`）以及 `Stop`、`Retry`、`Next step` 操作按钮；中部四格指标条实时统计 `Elapsed`（耗时）、`Tokens`、`Est. cost`（预估费用）与 `Steps`（完成步数）；下方时间线按顺序呈现 `Thinking`、`Tool call`、`File touched` 与 `Message` 步骤卡片，其中工具调用卡片支持点击 `Inspect I/O` / `Hide I/O` 展开并排的 JSON `CodeBlock` 面板查看 `Tool input` 与 `Tool result`。

- **编程、迁移与运维运行监控**：逐步查看智能体如何规划方案、检索代码、修改文件并运行测试套件。
- **任务详情下钻页面**：从 [Agent tasks](/arc/agent-tasks) 等总览看板点击进入单次运行明细。
- **事后审计与重放**：回顾已结束或已停止运行的完整工具载荷、文件变更行数（如 `+28 -9`）、token 消耗与费用明细。

## 何时不用

- **带少量工具调用的问答对话**：请使用 [AI chat](/arc/ai-chat) 或 [AI answer](/arc/ai-answer)。
- **同时监控多条并发任务**：请使用 [Agent tasks](/arc/agent-tasks) 查看 Queued、Running、Needs you 与 Done 四列状态。
- **多智能体协同拓扑**：请使用 [Agent orchestrator](/arc/agent-orchestrator) 查看主智能体与多个子智能体的委派过程。
- **侧重网页检索与引用综述的研究过程**：请使用 [Research run](/arc/research-run)。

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

<AgentRun Goal="Migrate webhook signature verification to HMAC-SHA256 with zero-downtime key rotation"
          Class="max-w-4xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentRun
{
    Goal = "Migrate webhook signature verification to HMAC-SHA256 with zero-downtime key rotation",
    Class = "max-w-4xl",
}
```

### 结构与步骤类型

- **头部栏**：显示活动图标、`"Agent run"` 标题、`Goal` 副标题、状态徽章（`Completed`、`Running`、`Stopped`）以及运行控制按钮（运行中显示 `Stop`，空闲或停止后显示 `Retry`，步进重试时显示 `Next step`）。
- **遥测指标条**：四格响应式 `KpiTile`（`grid-cols-2 sm:grid-cols-4`），分别展示 `Elapsed` 秒数、`Tokens`（`BlockParts.FormatCompact`）、`Est. cost`（`BlockParts.FormatCurrency`）与 `Steps`。
- **执行时间线**：每张步骤卡片包含类型图标（`Brain`、`Terminal`、`FileCode`、`MessageSquare`）、标题、类型徽章（`Thinking`、`Tool call`、`File touched`、`Message`）、可选的等宽文件路径与行变更统计、摘要及单步耗时。
- **可展开的工具输入输出**：包含 JSON 载荷的步骤（如 `search_code`、`run_tests`）提供 `Inspect I/O` / `Hide I/O` 按钮，展开后以两列布局展示只读 `CodeBlock`（`Language = "json"`）呈现 `Tool input` 与 `Tool result`。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`

## 动效

- 步骤卡片通过 `.arc-ai-card` 在 `160ms var(--ease-arc-standard)` 内过渡边框与背景反馈，`KpiTile` 平滑过渡颜色。
- 点击 `Inspect I/O` 会在步骤卡片下方展开 `Tool input` 与 `Tool result` 代码块面板。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度渐变，**Off** 模式立即生效。

## 无障碍与键盘

- 头部 `Stop` / `Retry` / `Next step` 按钮与各步骤的 `Inspect I/O` / `Hide I/O` 触发器均支持键盘聚焦并带有清晰焦点环。
- 步骤类型与运行状态不单靠颜色区分：每一步都配有专属图标与文本徽章，头部状态徽章同时带有圆点与文字标签。
- 内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）在停止、重试和推进步骤时向读屏软件播报更新。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `Stop` / `Retry`、`Next step` 与各工具步骤的 `Inspect I/O` / `Hide I/O` 按钮之间移动焦点。 |
| `Enter` 或 `Space` | 触发聚焦的运行控制按钮，或展开/收起当前步骤的 JSON 输入输出面板。 |

## API 参考

`AgentRun` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Goal` | `string` | `"Migrate webhook signature verification to HMAC-SHA256 with zero-downtime key rotation"` | 展示在区块头部栏中的当前运行目标描述。 |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Agent tasks](/arc/agent-tasks)：按四列管理多个智能体任务的看板视图。
- [Agent approvals](/arc/agent-approvals)：需要人工授权的敏感操作审批队列。
- [Agent routines](/arc/agent-routines)：按周期计划运行的自动化例行任务。
- [Agent orchestrator](/arc/agent-orchestrator)：主从多智能体委派拓扑与消息日志。
- [Research run](/arc/research-run)：面向资料检索与引用综合的研究型智能体追踪视图。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentRun.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
