---
title: "目标追踪器"
summary: "周期性团队目标与关键结果（OKR）追踪区块：按目标分组展示进度条与今日应达基线标记、负责人头像、信心徽章，以及带数值与备注的原地进度更新。"
---

<Demo name="Goal tracker" />

## 何时使用

`GoalTracker` 用于在一个周期（如季度）内追踪团队目标（Objective）及各项可量化关键结果（Key Result）。每条关键结果均配有负责人 `Avatar`、信心状态徽章、带今日预期进度刻度线（`ExpectedPaceFraction`）的进度条，以及支持就地更新数值、选择信心状态和填报进展备注的 `"Check in"` 编辑器。

- **每周例行 OKR Check-in**：负责人无需离开页面即可点击 `"Check in"` 填报最新指标、手动选择信心评级（`"On track"`、`"At risk"` 或 `"Off track"`）并更新备注，进度条与周期总达成率即时重算。
- **季度管理层复盘**：按目标分组汇总关键结果，并通过页眉总览徽章（`"{avgProgress}% overall"`）一眼掌握整体达成率，同时支持越高越好（`%`、`teams`）与越低越好（`ms` 延迟）两类指标。
- **及早识别进度偏离**：将彩色进度填充条（达标时为 `bg-success`，落后于 `ExpectedPaceFraction - 0.05` 时为 `bg-warning`）与竖向预期进度刻度线直接对比，快速发现落后于时间基线的指标。

## 何时不用

- **日常研发任务与看板列流转**：请使用 [看板视图](/arc/kanban-board) 或 [项目看板](/arc/project-board)。
- **是非型发布前检查清单**：请使用 [发布就绪度](/arc/release-readiness) 管理二元门禁项，而非量化指标。
- **跨周排期与任务依赖关系**：请使用 [甘特时间线](/arc/gantt-timeline) 展示带起止日期的排期条。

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

<GoalTracker PeriodLabel="Q3 2026 · 第 7/12 周（已过 58%）"
             Class="max-w-4xl" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var tracker = new GoalTracker
{
    PeriodLabel = "Q4 2026 · 第 4/12 周（已过 33%）",
    Class = "max-w-4xl",
};
```

## 结构与状态

### 目标分组、基线刻度进度条与原地进度更新

1. **页眉栏**：通过 `BlockParts.HeaderBar` 与 `ArcIcons.Flag` 渲染，显示 `"Q3 Objectives & Key Results"`、由 `PeriodLabel` 驱动的周期副标题，以及计算全部关键结果平均完成率的右侧 `Badge`（`"{avgProgress:0}% overall"`）。
2. **目标分组头**：按 `KeyResult.Objective` 归组展示，每个目标上方呈现一条浅底色分组标题栏（`bg-surface-muted/30`）。
3. **关键结果行**：
   - **负责人与说明**：显示小号 `Avatar`（`Name = kr.Owner`）、关键结果 `Title` 与最新备注 `LatestNote`。
   - **信心徽章与操作**：展示带圆点的 `Badge`（`"On track"` 为 `BadgeVariant.Success`、`"At risk"` 为 `BadgeVariant.Warning`，其余为 `BadgeVariant.Danger`）及 `"Check in"` / `"Cancel"` 次按钮。
   - **带今日基线的进度条**：`h-2.5 rounded-pill` 轨道内叠加实际完成填充条（达到 `ExpectedPaceFraction - 0.05` 时呈 `bg-success`，否则呈 `bg-warning`）和位于 `ExpectedPaceFraction` 位置的竖向基线标记（`w-0.5 bg-foreground/70`）。对于单位为 `"ms"` 的越低越好指标，低于或等于 `Target` 计为 `100%`（更高则按 `Target / Current` 折算）并显示 `"{Current} ms (target ≤ {Target} ms · {pct}%)"`；其余单位显示 `"{Current} / {Target} {Unit} ({pct}%)"`，右侧配合 `"Expected pace: {pace}%"`。
4. **原地 Check-in 编辑区**：点击 `"Check in"` 后在该行下方展开带高亮边框的表单区（`border-accent/40 bg-surface-muted/40`），包含数值输入框（`"Current ({Unit})"`）、信心选择器（`"Confidence"` `Select`，提供 `"On track"` / `"At risk"` / `"Off track"`）、进展备注输入框（`"Check-in note"`）与 `"Save check-in"` 主按钮（`ArcIcons.Check`）。两个输入框均支持按 `Enter` 提交；保存时以 `CultureInfo.InvariantCulture` 校验非负数字（无效或负数会标红 `Invalid` 并提示 `"Enter a valid number."`），随后更新 `Current`、`LatestNote` 与所选 `Confidence` 并收起编辑区。

### 组合与通用属性

`GoalTracker` 外层由 `BlockParts.Shell`（`data-slot="arc-block-goal-tracker"`）包裹：`Class` 用于向根节点合并 Tailwind/Arc 工具类，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传到根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-text-muted`、`--arc-text-secondary`、`--arc-warning`

## 动效

- 进度条填充部分通过 `.arc-block-bar` 样式在轨道内平滑呈现 Check-in 后的最新完成度。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡效果；**Reduced** 收敛为轻量不透明度变化；**Off** 立即更新数值与状态展示。

## 无障碍与键盘

- 每条关键结果均结合色彩与明确文本表达进度状态（`"On track"` / `"At risk"` 信心 `Badge`、精确的 `Current / Target Unit` 读数及 `"Expected pace: ...%"`）。
- 进度与百分比文本使用 `tabular-nums`，避免更新数字时产生版式跳动。
- `"Check in"`、`"Cancel"`、`"Save check-in"` 按钮以及行内数值 `Input`、`"Confidence"` `Select` 和备注 `Input` 均按自然阅读顺序支持键盘 `Tab` 导航。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），保存 Check-in 后自动播报 `"Saved OKR check-in"`。

## API 参考

`GoalTracker` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PeriodLabel` | `string` | `"Q3 2026 · Week 7 of 12 (58% elapsed)"` | 显示在页眉标题下方的考核周期与已过时间说明。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `GoalTracker.KeyResult` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一标识，用于定位控件键值及追踪当前打开 Check-in 的条目。 |
| `Objective` | `string` | `—` | 所属上级目标名称，用于将相关关键结果分组显示。 |
| `Title` | `string` | `—` | 显示在负责人头像旁的可量化关键结果标题。 |
| `Owner` | `string` | `—` | 负责人姓名，渲染为带首字母缩写的 `Avatar`。 |
| `Current` | `double` | `—` | 当前最新进展数值，可通过原地 Check-in 更新。 |
| `Target` | `double` | `—` | 代表本周期 100% 达成的目标值。 |
| `Unit` | `string` | `—` | 数值单位后缀（如 `"%"`、`"teams"`、`"ms"`），同步用于进度标签和 Check-in 输入框。 |
| `ExpectedPaceFraction` | `double` | `—` | `0–1` 之间的归一化预期进度比例，决定进度条上今日基线刻度的位置。 |
| `Confidence` | `string` | `—` | 信心状态文本（`"On track"`、`"At risk"` 或其他警告状态），渲染在状态 `Badge` 中。 |
| `LatestNote` | `string` | `—` | 最近一次 Check-in 留下的进展说明。 |

## 相关组件

- [进度条](/arc/progress)：用于展示线性完成度的独立进度指示组件。
- [头像](/arc/avatar)：展示在每条关键结果左侧的负责人头像标识。
- [发布就绪度](/arc/release-readiness)：适合二元检查清单与上线审批的门禁区块。
- [甘特时间线](/arc/gantt-timeline)：支持多周起止日期与里程碑依赖的时间线区块。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Projects/GoalTracker.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
