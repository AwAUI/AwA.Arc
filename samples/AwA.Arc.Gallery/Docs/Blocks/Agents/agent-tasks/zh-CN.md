---
title: "智能体任务看板"
summary: "面向 AI 智能体委派任务的四列看板：按 Queued、Running、Needs you、Done 组织卡片，展示负责人、进度条或阻塞提问，支持按智能体筛选并在底部检查器中回复解阻、完成或重跑。"
---

<Demo name="Agent tasks" />

## 何时使用

`AgentTasks` 以 `Queued`、`Running`、`Needs you` 和 `Done` 四列看板集中展示交由多个 AI 智能体执行的任务状态。顶部筛选栏自动汇总各个负责智能体（如 `Billing Bot`、`Docs Curator`、`Repo Analyst`、`Release Copilot`）的胶囊筛选器及数量；每张卡片展示负责智能体、耗时、标题、运行中进度条（`ProgressBar`）或需要人工介入的警示提问框。点击任意卡片后，底部检查器会呈现最新步骤及对应操作，让管理员直接回答以解除阻塞、标记完成或重新排队运行。

- **多智能体工作台总览**：并行跟踪多个智能体的任务推进，并通过头部 `N needs you` 徽章第一时间发现阻塞项。
- **人工介入解阻**：在底部检查器填写回复（`Answer agent to unblock...`）并点击 `Unblock & resume`，将阻塞任务推回 `Running`。
- **任务流转与重跑**：在看板内直接将排队或运行中任务标记为 `Done`（`Mark done`），或对已完成任务发起 `Re-run`。

## 何时不用

- **查看单次运行的完整步骤时间线**：请使用 [Agent run](/arc/agent-run) 检查思考过程、工具 JSON 输入输出与文件改动。
- **高风险敏感操作的逐条审批**：请使用 [Agent approvals](/arc/agent-approvals) 审阅事实依据并长按授权。
- **支持拖拽的人工项目管理看板**：请使用 [Kanban board](/arc/kanban-board) 或 [Project board](/arc/project-board)。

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

<AgentTasks Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentTasks
{
    Class = "max-w-6xl",
}
```

### 结构与操作流程

- **头部栏**：显示任务列表图标、`"Agent tasks"` 标题、副标题，以及统计 `Needs you` 列任务数的警告徽章。
- **智能体筛选栏**：包含 `All` 与每个去重后的智能体名称胶囊（`PillButton`），并标注各自任务数量。
- **四列看板（`grid-cols-1 md:grid-cols-2 xl:grid-cols-4`）**：
  - `Queued`：中性圆点标示等待调度的任务。
  - `Running`：强调色圆点标示执行中任务，卡片内嵌 `BlockParts.ProgressBar`（`h-1.5`）。
  - `Needs you`：警告色圆点标示阻塞任务，卡片内突出展示智能体的提问内容。
  - `Done`：成功色圆点标示已完成任务。
- **底部任务检查器**：展示选中任务的智能体徽章、标题、`Latest` 最新步骤，以及随列状态切换的操作区（`NeedsYou` 显示回复框与 `Unblock & resume`，未完成任务显示 `Mark done`，`Done` 显示 `Re-run`）。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning`、`--arc-warning-subtle`

## 动效

- 任务卡片通过 `.arc-ai-card` 在 `160ms var(--ease-arc-standard)` 内过渡边框与背景色。
- `Running` 列中的进度条通过 `.arc-block-bar` 在 `320ms var(--ease-arc-smooth)` 内平滑过渡宽度变化。
- 筛选胶囊通过 `.arc-block-pill` 在 `150ms` 内过渡切换态。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度过渡并取消位移动效，**Off** 模式立即生效。

## 无障碍与键盘

- 筛选胶囊带有 `type="button"` 与 `aria-pressed`，每张任务卡片均为可聚焦 `button` 并具备清晰的 `:focus-visible` 焦点环。
- 列的语义状态不依赖单一颜色：每列同时配有圆点、标题与数量角标，阻塞提问框同时使用警告边框、底色与清晰文本。
- 内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）在任务跨列流转时向辅助技术播报更新。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次在智能体筛选胶囊、四列任务卡片与底部检查器输入框和按钮间移动焦点。 |
| `Enter` 或 `Space` | 切换筛选条件、将聚焦卡片加载到底部检查器，或触发 `Unblock & resume`、`Mark done`、`Re-run`。 |

## API 参考

`AgentTasks` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Agent run](/arc/agent-run)：深入查看单次运行的思考、工具调用与文件修改时间线。
- [Agent approvals](/arc/agent-approvals)：高风险智能体操作的人工审批队列。
- [Agent routines](/arc/agent-routines)：按 cron 频率自动执行的智能体例行任务。
- [Kanban board](/arc/kanban-board)：面向团队协作与拖拽排序的通用看板组件。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentTasks.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
