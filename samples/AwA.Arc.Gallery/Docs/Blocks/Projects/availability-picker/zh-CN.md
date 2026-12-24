---
title: "可用时间选择器"
summary: "在多位参会人的日程中查找共同空闲时段，查看每个时间谁空闲、谁存在冲突，并就地完成预订。"
---

<Demo name="Availability picker" />

## 何时使用

`AvailabilityPicker` 帮助会议组织者从多位参会人的日程中敲定共同会议时间。顶部的参会人胶囊栏支持按需纳入或排除特定成员，三日时段网格将所有人均空闲的时段与存在部分冲突的时段清晰区分，底部摘要栏则在确认预订前明确列出空闲与冲突人员名单。

- **跨团队设计评审或面试安排**：无需跳转完整日历应用，即可在一处对比工程、设计与产品成员的共同空闲窗口。
- **支持实时调整的冲突排查**：点击取消勾选某位可选参会人，网格立即重算并显现新的全员空闲时段；即使某个时段存在局部冲突，组织者仍可按需预订。
- **就地确认与状态同步**：直接在页脚完成预订，并在页眉实时展示已预订徽章；若随后更改参会人或另选时段，已预订标记会自动重置。

## 何时不用

- **仅选择单个日历日期**：请使用 [日历](/arc/calendar) 或 [日期选择器](/arc/date-picker)。
- **自由输入任意时刻**：请使用 [时间选择器](/arc/time-picker)，本区块面向给定的候选会议时段。
- **用自然语言偏好排序时间**：当需要输入“优先上午”“避开午休”等约束并对推荐时段打分时，请使用 [智能日程规划](/arc/smart-scheduler)。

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

<AvailabilityPicker MeetingTitle="设计评审 · v2.4 细节打磨"
                    Class="max-w-3xl" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var picker = new AvailabilityPicker
{
    MeetingTitle = "Q3 架构对齐会",
    Class = "max-w-3xl",
};
```

## 结构与状态

### 页眉栏、参会人筛选栏、三日时段网格与预订页脚

1. **页眉栏**：通过 `BlockParts.HeaderBar` 与 `ArcIcons.CalendarDays` 渲染，显示 `MeetingTitle`、动态统计当前选中人数的副标题（`"{count} attendee(s) selected · Pick a shared open slot"`），以及右侧状态 `Badge`（未预订时显示 `"30 min · Zoom"`，预订后切换为绿色圆点徽章 `"Booked: {day} {time}"`）。
2. **参会人胶囊栏**：通过 `BlockParts.PillButton` 展示每位成员（`Maya Lin`、`Devon Brooks`、`Priya Nair`、`Alex Rivera`）。切换任意成员会立即重算各时段的空闲人数并清除先前的预订状态；系统会保留至少一位活跃参会人，防止将列表全部取消。
3. **三日时段网格（`grid-cols-1 sm:grid-cols-3`）**：按 `Tue 12`、`Wed 13`、`Thu 14` 三天展示 `09:30`、`11:00`、`14:00`、`16:00` 四个时段，默认选中 `Wed 13|11:00`。
   - **全员空闲**：使用 `border-success/35 bg-success-subtle/25` 与 `text-success` 突出显示 `"{free}/{total} free"`。
   - **当前选中**：以 `border-accent bg-accent-subtle text-accent font-semibold` 高亮边框与底色。
   - **部分冲突**：保留在柔和背景（`border-border bg-surface-muted/40`）上，允许组织者查看具体冲突情况并决定是否仍要预订。
4. **预订页脚**：展示 `"Selected: {day} {time} (30m)"`，在文本中明晰列出空闲名单与冲突名单（或 `"Everyone available"`），并提供主按钮 `"Book slot"`（`ArcIcons.CalendarCheck`），点击确认后文案切换为 `"Booked"`。

### 组合与通用属性

`AvailabilityPicker` 外层由 `BlockParts.Shell`（`data-slot="arc-block-availability-picker"`）包裹：`Class` 用于向根节点合并 Tailwind/Arc 工具类，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传到根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-success-subtle`、`--arc-surface`、`--arc-surface-muted`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 时段行应用 `.arc-app-row`（`140ms var(--ease-arc-standard)`），在悬停与选中切换时平滑过渡背景色与边框色。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放标准 `140ms` 行过渡；**Reduced** 将 `.arc-app-row` 过渡收敛为 `120ms` 不透明度渐变；**Off** 立即完成状态切换。

## 无障碍与键盘

- 参会人胶囊按钮设置 `type="button"` 与 `aria-pressed`（`"true"` / `"false"`），并在键盘聚焦时通过 `--arc-focus-ring` 显示清晰焦点环。
- 每个时段按钮均为 `type="button"`，采用等宽数字 `tabular-nums` 显示时间，并以明确文本 `"{free}/{total} free"` 传达可用人数，不单独依赖色彩区分。
- 页脚在预订前以完整文本列出空闲与冲突成员，避免辅助技术用户漏读冲突信息。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在成功预订时段后播报 `"Booked meeting for {day} {time}"`。

## API 参考

`AvailabilityPicker` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `MeetingTitle` | `string` | `"Design Review · v2.4 Polish"` | 显示在区块页眉栏的主会议标题文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [智能日程规划](/arc/smart-scheduler)：结合自然语言偏好与约束标签，对无冲突会议时段进行自动打分排序。
- [周视图日历](/arc/week-calendar)：完整七日时间轴日历视图，适合直接浏览与编排日程块。
- [日历](/arc/calendar) 与 [日期选择器](/arc/date-picker)：用于单日选择的基础表单控件。
- [发布就绪度](/arc/release-readiness)：结合自动检查与人工签核的上线门禁清单区块。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Projects/AvailabilityPicker.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
