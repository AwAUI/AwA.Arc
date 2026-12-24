---
title: "智能体例行任务"
summary: "按计划周期执行的自动化智能体任务：自然语言描述的 cron 频率与下次运行时间、近期结果圆点条、暂停/恢复开关、立即运行按钮，以及可展开查看的指令与历史运行记录。"
---

<Demo name="Agent routines" />

## 何时使用

`AgentRoutines` 用于管理按计划周期自动运行的智能体例行任务，例如早间值班摘要、过期 PR 催办或每周流失风险扫描。每行展示平实语言描述的执行频率与下次运行时间、`Active` / `Paused` 状态徽章、由最近 8 次结果组成的圆点条、`Run now` 立即运行按钮以及暂停/恢复 `Switch`。展开任意任务即可查看智能体指令、底层 cron 表达式以及带状态点、摘要和耗时的近期运行记录。

- **周期性智能体运维**：在一处集中监控日报生成、定期巡检和周期性健康扫描。
- **随时手动触发并核验**：点击 `Run now` 即可立刻运行一次，向结果条追加成功圆点、将本次记录插入历史列表顶部并自动展开详情。
- **无损暂停与恢复**：通过 `Switch` 临时暂停某个例行任务，同时完整保留其指令和历史遥测。

## 何时不用

- **一次性或临时委派任务**：请使用 [Agent tasks](/arc/agent-tasks) 在四列看板中跟踪非周期性任务。
- **单次运行的逐步明细追踪**：请使用 [Agent run](/arc/agent-run) 查看思考、工具输入输出与文件修改。
- **敏感操作的事前人工审批**：请使用 [Agent approvals](/arc/agent-approvals)。
- **面向人工日程的日历排班**：请使用 [Scheduler](/arc/scheduler) 或 [Calendar](/arc/calendar)。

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

<AgentRoutines Class="max-w-4xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentRoutines
{
    Class = "max-w-4xl",
}
```

### 结构与状态

- **头部栏**：显示日历勾选图标、`"Agent routines"` 标题、副标题，以及随开关实时更新的 `N of M active` 徽章。
- **例行任务卡片头部**：
  - **展开触发器**：折叠箭头（`ChevronDown` / `ChevronRight`）、任务名称、`Active` / `Paused` 状态徽章，以及频率与下次执行时间（暂停时显示 `"Paused"`）。
  - **遥测与控制**：显示最近 8 次结果圆点条（成功绿色、失败红色）、`Run now` 按钮以及 `Switch` 开关。
- **展开详情区**：展示附带 cron 表达式（如 `30 8 * * 1-5`）的 `Instructions` 指令区块，以及最多显示 4 条最近运行的 `Recent run history`（包含结果圆点、时间、摘要和耗时）。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`

## 动效

- 任务卡片通过 `.arc-ai-card` 在 `160ms var(--ease-arc-standard)` 内过渡边框与背景反馈，暂停/恢复 `Switch` 沿用 Arc 开关弹簧动效。
- 展开或收起任务行时同步切换折叠箭头并原地呈现指令与运行历史。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度过渡，**Off** 模式立即生效。

## 无障碍与键盘

- 每一行的展开标题按钮、`Run now` 按钮与 `Switch` 按自然顺序独立可聚焦。
- 状态不依赖单一颜色：启用/暂停状态同时展示圆点与文字徽章，运行历史每条记录均配有结果摘要文字。
- 内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）在手动触发运行或暂停/恢复时播报提示。
- 装饰性图标均标记 `aria-hidden="true"`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次在每行的展开标题、`Run now` 按钮和 `Switch` 开关之间移动焦点。 |
| `Enter` 或 `Space` | 展开/收起当前聚焦的例行任务，或触发 `Run now`。 |
| 在 `Switch` 上按 `Space` | 暂停或恢复该例行任务的调度。 |

## API 参考

`AgentRoutines` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Agent tasks](/arc/agent-tasks)：展示一次性委派任务的四列智能体任务看板。
- [Agent run](/arc/agent-run)：实时追踪单次智能体运行的思考、工具调用与文件修改。
- [Agent approvals](/arc/agent-approvals)：高风险智能体操作的人工审批队列。
- [Switch](/arc/switch)：用于暂停和恢复例行任务的开关原语。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentRoutines.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
