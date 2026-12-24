---
title: "功能反馈看板"
summary: "面向产品与社区的功能请求看板：支持按路线图状态筛选、按热门/趋势/最新排序、带滚动数字动画的点赞投票、内嵌评论线程讨论，以及原地提交新建议。"
---

<Demo name="Feedback board" />

## 何时使用

`FeedbackBoard` 将产品路线图筛选、社区投票、需求详情讨论与新建议提报集成在主从双栏面板中。用户可按规划阶段过滤请求，按票数、热度或发布时间重新排序，点击带有滚动数字动画的投票按钮表态，在右侧面板通过 `CommentThread` 参与讨论，或展开顶部表单提交新的功能提案。

- **公开产品反馈门户**：向用户直观展示 `Planned`、`In Progress` 与 `Shipped` 等路线图状态，收集投票与补充意见。
- **内部需求池与优先级评审**：让产品与研发团队在同一面板按 `Top voted`、`Trending` 或 `Newest` 排序梳理高价值需求，并在评论区记录排期说明。
- **轻量级建议提报**：点击右上角 `"Suggest feature"` 展开折叠表单即可就地提交新提案，自动归入 `Planned` 并计入作者的一票。

## 何时不用

- **仅需少量选项的快速投票**：请使用 [功能投票](/arc/feature-voting)，无需详情分栏或嵌套评论讨论。
- **独立挂载在正文或任务下方的评论区**：请使用 [评论线程](/arc/comment-thread)。
- **一对一私密客服工单与自助问答**：请使用 [客服会话](/arc/support-conversation) 或 [帮助中心](/arc/help-center)。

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

<FeedbackBoard Class="max-w-6xl" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var board = new FeedbackBoard
{
    Class = "max-w-6xl",
};
```

## 结构与状态

### 页眉栏、建议提报抽屉、筛选排序栏与主从双栏

1. **页眉栏**：通过 `BlockParts.HeaderBar` 与 `ArcIcons.Lightbulb` 渲染，显示 `"Feature requests"`、引导语以及右侧 `"Suggest feature"` / `"Close"` 切换按钮（`ArcIcons.Plus` / `ArcIcons.X`）。
2. **折叠建议表单**：展开后显示 `"Feature title"`（支持按 `Enter` 提交；若标题为空会标记 `Invalid` 并显示 `"Enter a feature title before submitting."`，重新输入时自动清除）与 `"Details"` 两个 `Input` 输入框及 `"Submit proposal"` 主按钮。提交非空标题后会在列表顶部插入一条新的 `FeedbackItem`（`Status = "Planned"`、`Author = "You"`、`Votes = 1`、`TrendScore = 99`），自动选中并为其投票，随后收起表单。
3. **状态筛选与排序工具栏**：
   - **状态胶囊栏**：提供 `"All"`、`"Planned"`、`"In Progress"` 与 `"Shipped"` 四个 `BlockParts.PillButton`，并附带实时条目计数。
   - **排序选择器**：通过 `Select`（`ControlSize.Small`、`w-36`）在 `"Top voted"`（`top`）、`"Trending"`（`trending`）与 `"Newest"`（`newest`）间切换，并在同分时按 `Id` 稳定排序。
4. **主从网格（`grid-cols-1 lg:grid-cols-5`）**：
   - **左侧请求列表（`lg:col-span-3`）**：每张卡片包含带 `AnimatedCounter` 的投票按钮（`ArcIcons.ChevronUp`，点击时调用 `e.StopPropagation()` 避免误触切换当前选中行）、标题、状态 `Badge`（`Shipped` 为 `Success`、`In Progress` 为 `Secondary`、`Planned` 为 `Default`）、描述以及 `"By {Author} · {count} comment(s)"`。
   - **右侧详情与讨论区（`lg:col-span-2`）**：展示选中项的状态 `Badge`（`ShowDot = true`）、总票数（`tabular-nums`）、完整描述及始终挂载的 AwA.Arc `CommentThread`（`Key = "ct-" + selected.Id`，即使当前尚无评论也可直接通过 `OnReply` 原地追加 `CommentItem`）。若当前筛选无匹配项，则渲染虚线占位提示 `"Select a request to view discussion."`。

### 组合与通用属性

`FeedbackBoard` 外层由 `BlockParts.Shell`（`data-slot="arc-block-feedback-board"`）包裹：`Class` 用于向根节点合并 Tailwind/Arc 工具类，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传到根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 请求列表卡片使用 `.arc-app-row`（`140ms var(--ease-arc-standard)`）平滑过渡悬停和选中时的边框与底色。
- 票数变化由 `AnimatedCounter` 驱动逐位数字滚动动画。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用行过渡与数字滚动动画；**Reduced** 将 `.arc-app-row` 收敛为 `120ms` 淡入淡出；**Off** 立即更新状态与计数。

## 无障碍与键盘

- 状态筛选按钮使用 `type="button"` 与 `aria-pressed`（`"true"` / `"false"`），投票按钮同样使用原生 `type="button"` 并附带 `aria-pressed` 与动态 `aria-label`（`"Upvote {Title}"` 或 `"Remove vote for {Title}"`）。
- 路线图状态（`Planned`、`In Progress`、`Shipped`）均以明确文本呈现在 `Badge` 中，不单独依赖颜色区分。
- 排序 `Select`、提案表单 `Input` 以及详情区 `CommentThread` 回复框均遵循标准键盘 `Tab` 顺序访问。

## API 参考

`FeedbackBoard` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `FeedbackBoard.FeedbackItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一标识，用于追踪选中项、投票状态及列表键值。 |
| `Title` | `string` | `—` | 显示在列表卡片与右侧详情区的功能建议标题。 |
| `Description` | `string` | `—` | 描述用户痛点或预期功能细节的说明文本。 |
| `Status` | `string` | `—` | 路线图阶段标签（`"Planned"`、`"In Progress"` 或 `"Shipped"`）。 |
| `Author` | `string` | `—` | 提报该建议的作者姓名。 |
| `Votes` | `int` | `—` | 当前累计票数，用于 `AnimatedCounter` 渲染与详情页汇总展示。 |
| `DaysAgo` | `int` | `—` | 距今提交天数，用于按 `"Newest"` 排序。 |
| `TrendScore` | `int` | `—` | 近期热度评分，用于按 `"Trending"` 排序。 |
| `Comments` | `List<CommentItem>` | `—` | 传递给右侧 `CommentThread` 的讨论评论列表。 |

## 相关组件

- [功能投票](/arc/feature-voting)：适合轻量级短列表投票的紧凑区块。
- [评论线程](/arc/comment-thread)：支撑详情区讨论能力的嵌套评论组件。
- [滚动数字](/arc/animated-counter)：驱动点赞票数平滑滚动的基础数字组件。
- [帮助中心](/arc/help-center)：帮助用户在提报新需求前先检索已有解答的知识库区块。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Projects/FeedbackBoard.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
