---
title: "任务拆解"
summary: "将大型父级任务拆解为可编辑的子任务清单：支持调整顺序、修改标题、工时估算与负责人，实时聚合每位成员的工作负载进度条，并一键批量创建。"
---

<Demo name="Task breakdown" />

## 何时使用

`TaskBreakdown` 帮助团队在投入迭代开发前，将高层次需求或史诗任务（`ParentTitle` 与 `ParentSummary`）拆解为有序且已估时的子任务计划。每一行都支持上移/下移排序、原地修改标题、切换负责人与工时估算、增删子任务，并在底部实时展示每位成员的总工作量，确认平衡后再一键创建整批子任务。

- **迭代规划与史诗拆解**：把跨端或复杂需求（如 SAML SSO 与 SCIM 目录同步）拆成可执行子任务，并在点击 `"Create"` 前协调好研发与设计的工时分配。
- **提前识别成员过载**：当某位成员累计分配工时超过 `10h` 阈值时，其工作负载条会自动由 `--arc-accent` 切换为 `--arc-warning`，提示及时调配任务。
- **灵活的草案编辑**：随时上移/下移调整执行顺序、在 `2h` 至 `12h` 间切换估时，或补充新的后续子任务，无需离开当前规划卡片。

## 何时不用

- **进入迭代后的日常状态流转**：子任务创建完成后，请使用 [看板视图](/arc/kanban-board) 或 [项目看板](/arc/project-board) 管理列流转与执行状态。
- **需要明确起止日期与甘特依赖关系**：请使用 [甘特时间线](/arc/gantt-timeline)。
- **仅需纯列表拖拽或按键排序**：如果不需要工时统计与负责人负载条，请使用 [可排序列表](/arc/reorderable-list)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<TaskBreakdown ParentTitle="上线 SAML SSO 与 SCIM 目录同步"
               ParentSummary="端到端企业级身份认证，涵盖 Okta/Entra 自动配额与审计事件。"
               Class="max-w-4xl" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var breakdown = new TaskBreakdown
{
    ParentTitle = "迁移计费 Webhook 至 v2",
    ParentSummary = "补充幂等键支持、HMAC 密钥轮换与按时间段重放接口。",
    Class = "max-w-4xl",
};
```

## 结构与状态

### 页眉栏、子任务编辑行、负载统计面板与创建页脚

1. **页眉栏**：通过 `BlockParts.HeaderBar` 与 `ArcIcons.ListTodo` 渲染，展示 `ParentTitle`、`ParentSummary` 以及动态汇总子任务数量与总工时的 `Badge`（`"{count} subtasks · {totalHours}h total"`）。
2. **可编辑子任务行**：每条 `SubtaskDraft` 渲染在独立圆角行面板中，依次包含：
   - **排序按钮**：上移（`ArcIcons.ArrowUp`）与下移（`ArcIcons.ArrowDown`）幽灵按钮，在首行与末行边界自动禁用。
   - **标题输入框**：内联 `Input`（`ControlSize.Small`、`flex-1 min-w-[200px]`），实时同步修改子任务标题。
   - **负责人与工时选择器**：两个 `Select` 下拉框（`w-36` 用于在 `Maya Lin`、`Devon Brooks`、`Alex Rivera`、`Claire Zhou` 中选择负责人；`w-20` 用于选择 `2h`、`4h`、`5h`、`6h`、`8h`、`12h` 估时）。
   - **移除按钮**：幽灵按钮（`ArcIcons.X`），点击即删除当前子任务行。
3. **成员工作负载面板**：采用响应式双列网格（`grid-cols-1 sm:grid-cols-2`），按人汇总工时（`tabular-nums`）并渲染 `BlockParts.ProgressBar`（比例基数为 `Math.Max(12, maxAssigneeHours)`）。当某位成员总工时超过 `10h` 时，进度条自动变为 `bg-warning` 警示色。
4. **创建反馈与页脚**：
   - `"Add subtask"` 次按钮（`ArcIcons.Plus`）按轮询方式为团队成员追加一条 `2h` 草案，并清除先前的创建成功横幅。
   - `"Create {count} subtasks"` 主按钮（`ArcIcons.Check`，列表为空时禁用）点击后展示绿色 `Alert`（`"Created {count} subtasks ({totalHours}h estimated)"`），并将按钮文字更新为 `"Subtasks created"`。

### 组合与通用属性

`TaskBreakdown` 外层由 `BlockParts.Shell`（`data-slot="arc-block-task-breakdown"`）包裹：`Class` 用于向根节点合并 Tailwind/Arc 工具类，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传到根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-warning`

## 动效

- 工作负载进度条、内联 `Input` 焦点环、`Select` 弹出层及创建完成 `Alert` 均遵循 AwA.Arc 基础控件动效曲线。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用控件交互与弹出层过渡；**Reduced** 收敛为轻量渐显；**Off** 立即应用列表编辑与创建状态切换。

## 无障碍与键盘

- 每行中的上下排序按钮、标题 `Input`、负责人 `Select`、工时 `Select` 及删除按钮均按从左到右的自然顺序纳入键盘 `Tab` 导航；处于边界位置的排序按钮与空列表时的创建按钮均通过 `Disabled` 正确禁用。
- 成员工时读数使用 `tabular-nums` 与明确数字文本（`"{hours}h"`）呈现，不单独依赖警告进度条颜色区分高负载状态。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在批量创建子任务后播报 `"Created subtasks"`。

## API 参考

`TaskBreakdown` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ParentTitle` | `string` | `"Launch SAML SSO & SCIM directory sync"` | 显示在页眉栏的父级任务或史诗主标题。 |
| `ParentSummary` | `string` | `"End-to-end enterprise authentication with Okta/Entra provisioning and audit events."` | 显示在主标题下方的父级任务背景说明。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `TaskBreakdown.SubtaskDraft` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一标识，用于绑定行内控件键值及定位更新或删除操作。 |
| `Title` | `string` | `—` | 可原地编辑的子任务标题文本。 |
| `Hours` | `int` | `—` | 预估工时（`2`、`4`、`5`、`6`、`8` 或 `12`），参与页眉总工时与成员负载计算。 |
| `Assignee` | `string` | `—` | 选中的负责人姓名，决定该子任务工时计入哪位成员的工作负载条。 |

## 相关组件

- [可排序列表](/arc/reorderable-list)：适合纯列表项拖拽与键盘排序的基础交互组件。
- [看板视图](/arc/kanban-board) 与 [项目看板](/arc/project-board)：创建子任务后用于持续跟踪执行状态的多列看板。
- [甘特时间线](/arc/gantt-timeline)：需要配置起止日期与任务依赖时的排期视图。
- [目标追踪器](/arc/goal-tracker)：用于度量团队季度量化关键结果的 OKR 追踪区块。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Projects/TaskBreakdown.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
