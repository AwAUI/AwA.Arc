---
title: "智能体审批"
summary: "需要人工确认的智能体待办操作队列：每个请求展示智能体的理由、依据事实、风险等级与可选备注，支持批准、拒绝、撤销以及高风险二次按住确认。"
---

<Demo name="Agent approvals" />

## 何时使用

`AgentApprovals` 是自主智能体在执行敏感操作前由人工把关的审批队列，适用于发布生产版本、发放账单抵扣、删除数据库索引或发起代码仓库 PR 等高影响动作。顶部筛选栏按状态和风险筛选请求，并实时统计已批准与已拒绝数量。每张卡片展示发起智能体、目标环境、相对时间、执行理由、结构化事实依据、可选审计备注输入框以及分级审批按钮；高风险请求会先进入警戒确认态，需要通过 `HoldToConfirm` 长按确认，避免误点直接触发破坏性操作。

- **生产发布与基础设施关口**：在智能体执行版本上线、变更路由或修改数据库结构前要求人工明确批准。
- **财务与账单安全防线**：结合账户 ARR、工单号与 SLA 规则等关键事实，审核超出自动授权阈值的退款或抵扣。
- **多智能体共享运维收件箱**：集中处理来自不同智能体的待审请求，快速定位高风险项，并支持撤销误操作。

## 何时不用

- **跟踪单个智能体的完整执行过程**：请使用 [Agent run](/arc/agent-run) 查看思考过程、工具调用输入输出和文件改动。
- **管理多阶段委派任务看板**：请使用 [Agent tasks](/arc/agent-tasks) 按 Queued、Running、Needs you、Done 四列跟踪任务流转。
- **就地确认单个普通界面操作**：请使用 [Dialog](/arc/dialog)、[Confirm morph](/arc/confirm-morph) 或 [Hold to confirm](/arc/hold-to-confirm)。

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

<AgentApprovals Class="max-w-4xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentApprovals
{
    Class = "max-w-4xl",
}
```

### 结构与交互流程

- **头部栏**：显示盾牌图标、标题、副标题，以及反映待审数量或 `"All reviewed"` 的实时状态徽章。
- **筛选栏**：提供 `Pending`、`High risk`、`Resolved`、`All` 四个带计数的胶囊按钮，右侧显示 `approved` 与 `denied` 统计徽章。
- **请求卡片**：展示智能体徽章、带圆点的风险徽章（`High risk`、`Medium risk`、`Low risk`）、目标环境与时间、操作标题、理由说明，以及三列事实依据网格。
- **审批操作区**：待审请求提供可选审计备注输入框、`Deny` 按钮及分级批准按钮——低/中风险直接点击 `Approve`，高风险需先点击 `Review & Approve` 展开危险提示并长按 `Hold to approve`（`700 ms`）完成授权，或点击 `Cancel` 取消警戒状态。
- **已处理与撤销**：已处理卡片显示 `Approved` 或 `Denied` 状态徽章、保存的备注以及可重新放回待审队列的 `Undo` 按钮。
- **空状态**：当筛选结果为空时，显示虚线边框的 `"Queue is clear"` 提示面板。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-danger-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning`

## 动效

- 请求卡片通过 `.arc-ai-card` 在 `160ms var(--ease-arc-standard)` 内平滑过渡边框、背景与阴影变化（如高风险警戒态切换）。
- 筛选胶囊通过 `.arc-block-pill` 在 `150ms` 内过渡悬停与激活态样式。
- 高风险确认内嵌 `HoldToConfirm`，需持续按住 `700 ms` 才会触发批准。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度渐变并禁用位移动效，**Off** 模式立即切换所有状态。

## 无障碍与键盘

- 筛选胶囊设置 `type="button"` 与 `aria-pressed`，向辅助技术准确报告当前选中项。
- 风险等级不依赖单一颜色表达，每个徽章同时包含语义底色、圆点与明确文字（`High risk`、`Medium risk`、`Low risk`），警戒态额外附带警告图标与文字提示。
- 内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）在进入高风险确认、批准/拒绝及撤销时播报状态更新。
- 装饰性图标均标记 `aria-hidden="true"`，交互控件通过 `--arc-focus-ring` 提供清晰的 `:focus-visible` 焦点环。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在筛选胶囊、备注输入框、`Deny`、`Review & Approve` / `Approve`、`Hold to approve`、`Cancel` 与 `Undo` 之间移动焦点。 |
| `Enter` 或 `Space` | 激活当前聚焦的筛选胶囊、`Deny`、`Approve`、`Review & Approve`、`Cancel` 或 `Undo` 按钮。 |
| 长按 `Space` 或 `Enter` | 完成高风险请求上 `Hold to approve` 的 `700 ms` 长按授权。 |

## API 参考

`AgentApprovals` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Agent run](/arc/agent-run)：实时展示单次 AI 智能体运行：目标、思考与工具调用时间线、改动文件、耗时/费用/token 统计以及停止或重试控制。
- [Agent tasks](/arc/agent-tasks)：按 Queued、Running、Needs you、Done 四列展示智能体任务看板与负责人筛选。
- [Agent routines](/arc/agent-routines)：按 cron 计划周期执行的自动化例行任务与运行历史。
- [Agent orchestrator](/arc/agent-orchestrator)：主智能体向子智能体委派任务的拓扑图、消息日志与详情面板。
- [Hold to confirm](/arc/hold-to-confirm)：用于高风险授权关口的长按确认按钮原语。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentApprovals.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
