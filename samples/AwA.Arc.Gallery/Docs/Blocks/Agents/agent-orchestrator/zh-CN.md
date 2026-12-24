---
title: "智能体编排"
summary: "主智能体向子智能体委派任务的实时编排视图：展示主从委派拓扑节点、按时间顺序排列的智能体间消息日志，以及显示各节点任务、当前步骤与最新产出的详情面板。"
---

<Demo name="Agent orchestrator" />

## 何时使用

`AgentOrchestrator` 用于可视化一次由主规划智能体（`Orchestrator`）向多位专业子智能体（`Repo Analyst`、`Telemetry Scout`、`Release Scribe`）并行分发任务的多智能体协同运行。界面上方呈现主从委派拓扑图，下方按时间线列出智能体间的 `Task` 与 `Result` 消息日志，右侧详情面板展示所选节点的任务、当前步骤与最新产出。头部控制按钮支持暂停/继续（`Pause`/`Resume`）以及逐帧步进与重放（`Step`/`Replay`，共 `0`–`4` 步）。

- **多智能体协同监控**：直观查看主智能体与各个专业子智能体处于等待、协调、流式输出还是已完成状态。
- **分步回放与排障**：通过 `Step` / `Replay` 按步骤推进事件流，观察每条任务分发和结果回传的时机。
- **节点级明细检查**：点击任意智能体卡片，即可在右侧面板核对其分配任务、当前进度与产出结论。

## 何时不用

- **观察单个智能体的内部步骤**：请使用 [Agent run](/arc/agent-run) 查看单次运行的思考、工具调用输入输出和文件修改。
- **单个助手的问答交互**：请使用 [AI chat](/arc/ai-chat) 或 [AI answer](/arc/ai-answer)。
- **跨团队多任务状态看板**：请使用 [Agent tasks](/arc/agent-tasks) 在 Queued、Running、Needs you、Done 四列间管理任务。
- **自由拖拽编排流程图**：请使用 [Workflow canvas](/arc/workflow-canvas)。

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

<AgentOrchestrator Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentOrchestrator
{
    Class = "max-w-6xl",
}
```

### 结构与步进生命周期

- **头部栏**：包含图标、`"Agent orchestrator"` 标题、副标题，以及 `Pause`/`Resume` 与 `Step`/`Replay` 控制按钮（`tick` 在 `0` 到 `4` 之间步进）。在未暂停且 `tick < 4` 时，**Full** 动效模式下每 `650ms` 自动推进一帧，并在到达第 4 步时播报 `"Orchestration completed (step 4 of 4)."`；处于第 `4` 步时点击 `Replay` 会重置到第 `0` 步并取消暂停，点击 `Resume` 在 **Full** 模式下从第 `0` 步重新播放（在 **Reduced**/**Off** 模式下直接保持或落定到第 `4` 步）。
- **委派拓扑图**：上方为主智能体 `Orchestrator`（`Lead planner`），通过并行委派连线指示连接到下方三列响应式网格（`grid-cols-1 sm:grid-cols-3`）中的三位子智能体。每个节点展示语义状态圆点、名称、状态徽章（`Waiting`、`Coordinating`、`Streaming`、`Completed`）、角色与任务描述。
- **消息日志**：按时间顺序展示截至当前步数的 `Task` 与 `Result` 事件，标明发送方、接收方、摘要及类型徽章。
- **详情检查器**：右侧面板（`lg:col-span-1`）显示所选节点的角色、名称、`Assigned task`、`Current step` 与 `Latest output`（未到达激活步数前提示 `"Pending dispatch from lead orchestrator..."`）。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-raised`、`--arc-warning`

## 动效

- 在 `ArcMotionLevel.Full` 下，未暂停的编排会按 `650ms` 周期自动推进至第 `4` 步。拓扑节点卡片使用 `.arc-ai-card` 过渡（`160ms var(--ease-arc-standard)`），在悬停和选中时平滑更新边框、底色与阴影。
- 步进或重放时，节点状态圆点、徽章与消息日志同步刷新而不造成布局抖动。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度渐变，**Off** 模式立即生效；在 **Reduced** 与 **Off** 模式下不启用自动定时器，点击 `Resume` 会直接落定到第 `4` 步（仍可手动点击 `Step` / `Replay` 逐帧查看）。

## 无障碍与键盘

- 拓扑图中的每个智能体卡片均渲染为带 `type="button"` 与 `:focus-visible` 焦点环的交互按钮，键盘用户可选择主节点或任意子智能体查看详情。
- 状态表达不依赖单一颜色：每个节点同时搭配状态圆点与明确文字徽章，每条日志同时标注流向箭头与 `Task` / `Result` 徽章。
- 内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）在暂停、继续和步进时向屏幕阅读器播报当前进展。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `Pause`/`Resume`、`Step`/`Replay`、主节点和三个子智能体卡片之间移动焦点。 |
| `Enter` 或 `Space` | 暂停/继续编排、推进或重放步数，或将当前聚焦节点加载到右侧详情面板。 |

## API 参考

`AgentOrchestrator` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Agent run](/arc/agent-run)：深入查看单个智能体运行的思考步骤、工具输入输出与文件改动。
- [Agent tasks](/arc/agent-tasks)：按 Queued、Running、Needs you、Done 四列追踪多个独立任务。
- [Agent approvals](/arc/agent-approvals)：审核并授权智能体发起的高风险操作请求。
- [Workflow canvas](/arc/workflow-canvas)：编写并查看多节点自定义工作流图。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentOrchestrator.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
