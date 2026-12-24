---
title: "月历工作台"
summary: "以月为单位的完整日历应用：支持跨日长条与定时事件泳道排布、+N more 溢出展开、带 24 小时忙碌条与空闲专注时段锁定的停靠日面板、拖拽改期与跨日创建，以及近期日程、邀请与同事日历视图。"
---

<Demo name="Month calendar" />

## 何时使用

`MonthCalendar` 是一个完整的整页月度规划工作台，由三部分组成：左侧导航栏、基于 60fps `DrawingSurface` 的高性能月视图网格，以及右侧可停靠的日/事件/新建编辑面板。网格会把全天与跨日事件排布在上方横条泳道中，其余定时日程按时间顺序排列并在空间不足时折叠为 `+N more`；右侧面板提供 24 小时忙碌时间条、一键占用的空闲专注时段，以及事件详情、视频链接复制与邀请回复流程。

- **团队或个人月度排期工作台**：集中展示跨日发布周、假期与定时会议，并在侧边栏通过日历复选框、`Only` 独显过滤与同事日历快速切换视角。
- **原位拖拽改期与跨日创建**：支持直接拖拽事件卡片跨天改期（带 5 秒撤销提示条），或在空白日期格上拖选一段连续日期直接打开预填好起止日期的新建表单。
- **邀请处理与专注时段规划**：在 `Invitations` 视图中集中回复待定邀请（Going / Maybe / Decline），或在日概览面板的空闲间隙中一键创建专注时间块。

## 何时不用

- **按小时精度排期、拖动调时长**：请改用 [Week calendar](/arc/week-calendar)，它提供纵向小时网格、重叠列排布与底边调时长交互。
- **表单中的单日或日期区间选择**：请使用 [Calendar](/arc/calendar)、[Date picker](/arc/date-picker) 或 [Date range picker](/arc/date-range-picker)。
- **带前置依赖的项目甘特排期**：请使用 [Gantt timeline](/arc/gantt-timeline)。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与 Support 屏幕控件样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<MonthCalendar Title="Studio Calendar"
               Today="@(new DateOnly(2026, 11, 12))"
               Class="h-[760px]" />
```

### C# 示例

```csharp
using System;
using AwA.Arc.Blocks;

var calendar = new MonthCalendar
{
    Title = "Copperline Schedule",
    Today = new DateOnly(2026, 11, 12),
    OnReady = cal =>
    {
        cal.GoToMonth(new DateOnly(2026, 11, 1));
        cal.SelectDate(new DateOnly(2026, 11, 12));
    },
};
```

### 结构与状态

1. **工作区侧边栏**：提供 `Calendar`、`Upcoming`（未来四周日程）、`Invitations`（带待回复数量徽章）视图切换，以及 `My Calendars` 显隐复选框、`Only` 单选过滤和 `Teammates` 同事日历入口。
2. **顶部导航与实时搜索**：包含上/下月切换按钮、`Today` 快捷跳转、当前视图面包屑、标题实时搜索框（`SearchQuery`）与 `?` 快捷键弹窗按钮。
3. **月视图绘制画布（`DrawingSurface`）**：按 5 或 6 周平分高度，自动排布跨日横条与定时色块、计算 `+N more` 溢出提示并绘制拖拽预览；当容器宽度窄于 `500 px` 时自动切换为负载圆点模式与下方当日列表。
4. **右侧停靠面板**：在 **日概览**（24 小时忙碌条、全天事件、日程流与空闲时段 `QuickBlockFocusTime`）、**事件详情**（时段、地点、一键复制视频链接、RSVP 分段回复、参与者、日历改派与删除）与 **新建/编辑表单** 之间无缝切换。
5. **编程式控制**：可直接调用 `GoToMonth`、`JumpToToday`、`SelectDate`、`OpenEvent`、`OpenCreateForm`、`MoveEventByDays`、`RespondRsvp`、`QuickBlockFocusTime`、`SaveEvent`、`DeleteEvent` 与 `UndoLastAction`，全程通过局部叶状态更新，零根组件重建。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 切换月份时网格画布通过水平弹簧（`_monthSlideX`）平滑过渡；移动事件或快速锁定专注时段后目标事件播放高亮闪烁反馈（`_flashProgress`），静止后自动停止帧循环。
- 侧边栏与右侧抽屉遵循 `ArcThemeManager.MotionLevel`（或局部 `MotionLevel` 属性）：**Full** 启用弹簧物理动画，**Reduced** 退化为短淡入淡出，**Off** 立即到位。

## 无障碍与键盘

- **角色与实时播报**：快捷键面板与窄屏抽屉具备 `dialog` 语义，切月、选日、打开事件、回复邀请与筛选变化都会通过 `role="status"`、`aria-live="polite"`、`aria-atomic="true"` 的播报节点通知读屏软件。
- **ARIA 属性**：视图标签、状态按钮与弹层使用 `aria-current`、`aria-pressed`、`aria-label`、`aria-labelledby` 与 `aria-modal`。
- **非纯色区分**：待定邀请采用虚线描边，已拒绝事件标题加删除线，各日历均同时配备名称文字与 OKLCH 色块。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 按天移动日焦点；打开事件详情时配合 `Alt` 可将事件前后移动 1 天。 |
| `ArrowUp` / `ArrowDown` | 按周移动日焦点；打开事件详情时配合 `Alt` 可将事件前后移动 7 天。 |
| `Enter` | 在右侧日概览面板中打开当前聚焦的日期。 |
| `PageUp` / `PageDown` | 切换到上一月或下一月。 |
| `T` | 跳转并选中 `Today` 当天。 |
| `N` | 为当前选中日期打开新建事件表单。 |
| `Delete` / `Backspace` | 删除当前打开的事件，并弹出带撤销按钮的提示条。 |
| `Escape` | 依次关闭快捷键弹窗、收起窄屏抽屉或返回日概览面板。 |
| `?` | 打开或关闭键盘快捷键说明弹窗。 |

## API 参考

`MonthCalendar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Calendar"` | 显示在日历界面顶部的标题覆盖值。 |
| `Today` | `DateOnly?` | `null` | 可选的初始“今天”日期覆盖值（为 `null` 时默认 `2026-11-12`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖，便于测试或独立控制。 |
| `OnReady` | `Action<MonthCalendar>?` | `null` | 组件首次挂载完成时触发，用于编程式控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveView` | `string` | `not extracted` | 只读当前视图标识（`"calendar"`、`"upcoming"`、`"invites"` 或 `"person:<id>"`）。 |
| `Events` | `IReadOnlyList<MonthCalendarEvent>` | `not extracted` | 只读当前日历中的全部事件列表。 |
| `FocusedDate` | `DateOnly` | `not extracted` | 只读网格中当前获得键盘焦点的日期。 |
| `IsShortcutsOpen` | `bool` | `not extracted` | 只读标志，指示快捷键弹窗是否处于打开状态。 |
| `PendingInvitationCount` | `int` | `not extracted` | 只读待回复邀请（`MonthCalendarRsvp.Pending`）数量。 |
| `SearchQuery` | `string` | `not extracted` | 只读当前搜索筛选关键字。 |
| `SelectedDate` | `DateOnly` | `not extracted` | 只读当前选中并展示在日面板的日期。 |
| `SelectedEventId` | `string?` | `not extracted` | 只读当前在详情窗格中打开的事件 ID，未打开时为 `null`。 |
| `SoloCalendarId` | `string?` | `not extracted` | 只读当前通过 `Only` 独显的日历 ID，未独显时为 `null`。 |
| `ToastMessage` | `string?` | `not extracted` | 只读当前提示条消息文本，无提示时为 `null`。 |
| `VisibleMonth` | `DateOnly` | `not extracted` | 只读当前网格所展示月份的第一天日期。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `MonthCalendarAttendee`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PersonId` | `string` | `—` | 对应工作区成员列表中 `MonthCalendarPerson` 的唯一 ID。 |
| `Status` | `MonthCalendarRsvp` | `MonthCalendarRsvp.Yes` | 该参与者的当前 RSVP 回复状态。 |

### `MonthCalendarEvent`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 事件稳定唯一标识符。 |
| `Title` | `string` | `—` | 显示在网格色块与详情面板中的事件标题。 |
| `CalendarId` | `string` | `—` | 所属 `MonthCalendarSource` 日历源 ID。 |
| `StartDate` | `DateOnly` | `—` | 事件开始的日期。 |
| `EndDate` | `DateOnly?` | `null` | 可选的包含端点的结束日期，用于跨日横条。 |
| `StartMinute` | `int?` | `null` | 定时事件的开始分钟数（自零点起）；为 `null` 时表示全天事件。 |
| `EndMinute` | `int?` | `null` | 可选的结束分钟数（未指定时默认在 `StartMinute` 后 60 分钟）。 |
| `Location` | `string?` | `null` | 可选的会议室或物理地点说明。 |
| `OrganizerId` | `string?` | `null` | 可选的事件组织者 `MonthCalendarPerson` ID。 |
| `Rsvp` | `MonthCalendarRsvp` | `MonthCalendarRsvp.None` | 当前登录用户对该事件的回复状态。 |
| `Attendees` | `IReadOnlyList<MonthCalendarAttendee>?` | `null` | 可选的受邀参与者列表及其回复状态。 |
| `Video` | `MonthCalendarVideo?` | `null` | 可选的视频会议提供商与入会链接。 |
| `Notes` | `string?` | `null` | 可选的事件备注信息。 |
| `EffectiveEndDate` | `DateOnly` | `—` | 计算后的实际结束日期（若 `EndDate` 晚于 `StartDate` 则取之，否则取 `StartDate`）。 |
| `IsTimed` | `bool` | `—` | 计算属性，表示是否设置了具体起止时刻。 |
| `IsMultiDay` | `bool` | `—` | 计算属性，表示事件是否跨越多天。 |
| `EffectiveEndMinute` | `int` | `—` | 计算后的结束分钟数，上限钳制为 `1439`。 |
| `DurationMinutes` | `int` | `—` | 计算后的定时事件时长（分钟）；全天事件为 `0`。 |

### `MonthCalendarRsvp`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 无 RSVP 状态（个人创建的普通事件）。 |
| `Yes` | `1` | 已接受并参加（`Going`）。 |
| `Maybe` | `2` | 暂定参加（`Maybe`）。 |
| `No` | `3` | 已拒绝；事件标题以删除线显示且不再计入忙碌时间。 |
| `Pending` | `4` | 等待回复的邀请；以虚线描边色块显示并归入 `Invitations` 队列。 |

### `MonthCalendarVideo`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | 视频会议平台显示名称（例如 `"Video room"`）。 |
| `Url` | `string` | `—` | 支持在详情面板中一键复制的会议链接。 |

## 相关组件

- [Week calendar](/arc/week-calendar)：支持拖拽新建、移动与调时长的按小时周历视图。
- [Calendar](/arc/calendar)：用于单日或区间日期选择的轻量月历基础组件。
- [Date picker](/arc/date-picker)：表单中的弹出式日期选择框。
- [Gantt timeline](/arc/gantt-timeline)：带任务依赖与阶段条的项目甘特时间轴。

## 源码

- `src/AwA.Arc.Blocks.Screens.Support/Screens/Calendars/MonthCalendar.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
