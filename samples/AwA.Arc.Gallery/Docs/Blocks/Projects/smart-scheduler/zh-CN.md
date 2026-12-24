---
title: "智能日程规划"
summary: "用自然语言描述会议偏好并搭配约束标签，实时为候选时段重新打分排序，呈现匹配度、推荐理由与团队日程上下文，一键完成预订。"
---

<Demo name="Smart scheduler" />

## 何时使用

`SmartScheduler` 将实时解析的自然语言偏好输入与快捷约束切换标签（`Prefer mornings`、`Protect lunch`、`No back-to-back`）结合在一起，帮助团队快速选出最合适的会议窗口。当用户输入时长、上下午时段、星期、午休/缓冲关键词或参会人名称，或切换约束胶囊时，下方会即时展示解析后的条件徽标，并实时重算各候选时段的匹配度、会议起止时间区间与排序，突出显示 `"Best match"` 首选方案供一键预订。

- **AI 日程助手与智能排期面板**：将自由文本偏好输入与快捷约束胶囊组合，让用户直观观察输入提示（如 `"30 min afternoon with Priya"`）以及勾选“保护午休”或“避免连轴会议”后候选时段排名与时长的即时变化。
- **存在软偏好的跨团队约会**：清晰对比 `98% fit`（全员空闲且前后留有缓冲）与 `64% fit`（虽无人冲突但占用午休时间）等方案，并用易懂的文字说明取舍原因。
- **一键确认最推荐时段**：为排名第一的时段高亮 `"Best match"` 徽章与主按钮 `"Book"`，点击任意时段后立即进入绿色 `"Booked"` 确认态。

## 何时不用

- **需要手动勾选参会人并逐格对比忙闲状态**：请使用 [可用时间选择器](/arc/availability-picker)。
- **在完整七日网格中浏览或拖拽日程块**：请使用 [周视图日历](/arc/week-calendar)。
- **仅在表单中选择单个日期或时间**：请使用 [日期选择器](/arc/date-picker) 或 [时间选择器](/arc/time-picker)。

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

<SmartScheduler Class="max-w-3xl" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var scheduler = new SmartScheduler
{
    Class = "max-w-3xl",
};
```

## 结构与状态

### 页眉栏、偏好输入与约束标签、排序推荐卡片

1. **页眉栏**：通过 `BlockParts.HeaderBar` 与 `ArcIcons.CalendarCheck` 渲染，显示 `"Smart scheduler"`、说明副标题以及带有 `ArcIcons.Sparkles` 的 `"Auto-ranked"` 徽章。
2. **偏好输入、约束胶囊与解析条件徽标**：
   - **偏好输入框**：带标签 `"Scheduling preferences"` 与前置 `ArcIcons.Sparkles` 图标的 `Input` 控件，默认示例文案为 `"45 min with Design & Platform, prefer mornings with buffer"`。`ParsePrompt` 会实时提取会议时长（按分钟/小时解析并限制在 `15–120` 分钟，默认 `45` 分钟）、时段偏好（`morning`/`am` 与 `afternoon`/`pm`）、午休避让（`avoid lunch`/`no lunch`/`protect lunch`）、缓冲需求（`buffer`/`no back-to-back`）、偏好星期（`tue`、`wed`、`thu`）以及已知参会团队或成员（`Maya`、`Devon`、`Priya`、`Design`、`Platform`、`Engineering`）。
   - **约束切换胶囊**：三个 `BlockParts.PillButton`（`"Prefer mornings"`、`"Protect lunch"`、`"No back-to-back"`）。结合文本解析结果共同调整各候选时段的 `AdjustedScore`（限幅 `10–99`）并降序重排；若用户在文本中明确指定上午或下午，则会优先采信文本中的时段偏好。
   - **解析条件摘要徽标**：约束胶囊下方会动态展示一组 `Badge`，回显当前识别出的时长（`"{N} min"`）、时段（`"Morning"` / `"Afternoon"`）、星期（`"TUE"` / `"WED"` / `"THU"`）及参会方。
3. **推荐时段卡片列表**：每张卡片应用 `.arc-app-row` 样式（首位推荐项带 `border-accent/50 bg-accent-subtle/15`，已预订项带 `border-success bg-success-subtle/20`）：
   - 显示 `"{DayLabel} · {TimeRange}"`（起止时间会根据解析出的会议时长实时重新格式化）、匹配分 `Badge`（`"{AdjustedScore}% fit"`，`90%` 及以上呈 `Success`），并为榜首条目展示 `"Best match"` 强调徽章。
   - 下方展示人类可读的 `Reason` 推荐理由与 `"Team context: {BusyNote}"` 邻近忙闲说明。
   - 右侧 `"Book"` 按钮（`ArcIcons.CalendarCheck`）点击后切换为带绿色对勾图标（`ArcIcons.CircleCheck`）的 `"Booked"` 状态。

### 组合与通用属性

`SmartScheduler` 外层由 `BlockParts.Shell`（`data-slot="arc-block-smart-scheduler"`）包裹：`Class` 用于向根节点合并 Tailwind/Arc 工具类，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传到根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-success-subtle`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 推荐时段卡片通过 `.arc-app-row`（`140ms var(--ease-arc-standard)`）实现悬停与预订状态下的边框与底色平滑过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放标准 `140ms` 过渡；**Reduced** 收敛为 `120ms` 不透明度渐变；**Off** 立即切换所有状态。

## 无障碍与键盘

- 约束胶囊按钮设置 `type="button"` 与 `aria-pressed`（`"true"` / `"false"`），并通过 `--arc-focus-ring` 呈现明显焦点环。
- 匹配度百分比（`"{AdjustedScore}% fit"`）、`"Best match"` 标签、推荐理由与团队日程上下文均通过明确文本展示，不依赖单一颜色编码。
- 偏好 `Input`、约束胶囊及每张卡片的 `"Book"` 按钮均遵循自然 `Tab` 焦点顺序。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在确认预订后播报 `"Meeting slot booked"`。

## API 参考

`SmartScheduler` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `SmartScheduler.RecommendedSlot` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一时段标识，用于绑定角标/按钮键值及追踪已预订时段。 |
| `DayLabel` | `string` | `—` | 候选时段对应的日期标签（如 `"Wed, May 13"`）。 |
| `TimeRange` | `string` | `—` | 格式化的会议时间段文本（如 `"10:00 – 10:45 AM"`）。 |
| `Score` | `int` | `—` | 基础匹配分（`0–100`），会根据当前激活的约束标签动态加减分。 |
| `Morning` | `bool` | `—` | 标记该时段是否位于上午，开启 `"Prefer mornings"` 时获得加分。 |
| `AvoidsLunch` | `bool` | `—` | 标记该时段是否避开午休时间；开启 `"Protect lunch"` 且为 `false` 时会大幅扣分。 |
| `NoBackToBack` | `bool` | `—` | 标记该时段前后是否留有缓冲时间，开启 `"No back-to-back"` 时获得加分。 |
| `Reason` | `string` | `—` | 解释为何推荐该时段的可读理由。 |
| `BusyNote` | `string` | `—` | 团队成员在邻近时段的忙碌上下文提示。 |

## 相关组件

- [可用时间选择器](/arc/availability-picker)：以成员勾选与多日网格形式手动对比空闲时段。
- [周视图日历](/arc/week-calendar)：按周展示完整时间轴与日程块的日历面板。
- [输入框](/arc/input) 与 [按钮](/arc/button)：构成偏好输入与预订触发的基础控件。
- [任务拆解](/arc/task-breakdown)：将大型项目目标拆分为带估时与负责人的子任务清单。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Projects/SmartScheduler.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
