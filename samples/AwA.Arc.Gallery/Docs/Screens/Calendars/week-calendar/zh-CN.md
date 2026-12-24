---
title: "周历规划"
summary: "支持画布直接拖拽新建、移动改期与拉动底边调时长的周历工作台，带有一键撤销提示、迷你月历与日历图层开关、可折叠全天行，以及三日视图与议程视图。"
---

<Demo name="Week calendar" />

## 何时使用

`WeekCalendar` 是一个以小时为粒度的整页周程规划工作台，由顶部工具栏、带迷你月历与分组图层开关的侧边栏、可折叠的多日全天条，以及一块基于 60fps `DrawingSurface` 的小时时间网格构成。同一天的重叠日程会自动并排分列，只读同事图层以斜线阴影显示忙碌时段；用户可以直接在画布上拖选空白时段创建日程、跨天拖拽改期或拖动底边以 15 分钟步长调整时长，并通过提示条或 `Ctrl+Z` 撤销上一步操作。

- **按小时排程与时间块规划**：在纵向时钟网格中同时查看会议、专注时间与跨日行程，实时标出当前时间线（`NowMinutes`）与时区缩写（`TimeZoneLabel`）。
- **团队与会议室可用性叠加**：将个人日历与设置为只读（`ReadOnly = true`）的同事或资源日历叠加对比，斜线纹理让忙碌块清晰可辨。
- **直接画布编辑与即时数据同步**：通过 `OnEventCreate`、`OnEventUpdate` 与 `OnEventDelete` 回调同步每一次拖拽创建、修改或删除，且全程保持根节点零重建。

## 何时不用

- **以整月为视角查看跨周项目条**：请改用 [Month calendar](/arc/month-calendar)，它提供完整月网格与停靠式 24 小时日概览面板。
- **表单中选择单个日期**：请使用 [Calendar](/arc/calendar) 或 [Date picker](/arc/date-picker)。
- **无需小时网格线的精简日程列表**：若大多数时段为空，使用 [Timeline](/arc/timeline) 会更紧凑易读。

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

<WeekCalendar Title="Team Week"
              DefaultView="week"
              StartHour="8"
              EndHour="20"
              TimeZoneLabel="PST"
              DefaultDate="@(new DateOnly(2026, 11, 12))" />
```

### C# 示例

```csharp
using System;
using AwA.Arc.Blocks;

var planner = new WeekCalendar
{
    Title = "Engineering Schedule",
    DefaultView = "workweek",
    StartHour = 8,
    EndHour = 19,
    TimeZoneLabel = "UTC",
    Calendars =
    [
        new WeekCalendarSource("eng", "Engineering", "sky", "eng@acme.dev"),
        new WeekCalendarSource("team", "Alex Rivera", "teal", "alex@acme.dev", ReadOnly: true),
    ],
    InitialEvents =
    [
        new WeekCalendarEvent("e1", "Architecture review", "eng", new DateOnly(2026, 11, 12), 600, 660,
            Location: "Room 4B", Rsvp: "yes"),
    ],
    OnEventUpdate = ev => Console.WriteLine($"Updated {ev.Title} ({ev.Date})"),
};
```

### 结构与状态

1. **顶部工具栏**：包含 `Today` 按钮、前/后翻页步进器、当前日期范围标题与周次、5 模式 `SegmentedControl`（`Week`、`Work week`、`3 days`、`Day`、`Agenda`）、窄屏（`< 900 px`）日历弹层触发按钮及 `+ New event` 按钮。
2. **左侧边栏与窄屏日历弹层**：内置可交互迷你月历（`ShiftMiniMonth` / `JumpToDate`）、分组的 `My Calendars` 开关与 `Teammates` 只读叠加开关。
3. **全天条与小时 `DrawingSurface`**：渲染吸顶日期表头、可折叠多日全天泳道（默认折叠至 2 行，可通过 `ToggleAllDayExpanded` 展开）、`StartHour` 至 `EndHour` 小时刻度线、当前时间线以及自动分列排布的定时日程卡片。
4. **画布直接拖拽交互**：在空白网格拖选即按 15 分钟对齐新建日程；拖动卡片本体可跨天调整起止时刻；拖动底部 `10 px` 把手可调整时长；单击日程打开浮动检查器，支持内联改名、切换日历、RSVP 回复（`yes` / `maybe` / `no`）、复制会议链接与删除。
5. **议程视图与撤销提示**：切换至 `agenda` 视图时在同一画布渲染按天分组的议程卡片；每次新建、移动、调时长或删除都会生成快照，点击底部提示条 `Undo` 或按 `Ctrl+Z` 即可还原。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 前后翻页或跳转日期时画布执行临界阻尼水平弹簧滑移（`_paneSlideX`），悬停日程与半小时槽位通过 `_hoverSlotAlpha` 与 `_eventHoverAlpha` 平滑渐变，静止后自动关闭帧调度。
- 通过 `ArcThemeManager.MotionLevel` 或组件 `MotionLevel` 统一控制动效级别：**Full** 启用弹簧滑移与淡入淡出，**Reduced** 取消空间滑动改为即时切换与温和渐变，**Off** 立即生效。

## 无障碍与键盘

- **角色与实时播报**：时间网格具备 `Role.Region` 与可访问名称，日历开关使用 `checkbox` 角色及 `aria-checked`，浮动事件弹窗使用 `dialog` 语义，切视图、翻页与日程编辑均通过 `role="status"`、`aria-live="polite"` 实时区域播报。
- **多维度状态提示**：每张卡片同时标注文字与颜色，待回复邀请采用虚线边框，已拒绝日程标题加删除线，只读同事日程叠印斜线阴影。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 按当前视图跨度（1 天、3 天或 7 天）向前后导航。 |
| `T` | 跳转回 `TodayDate` 所在日期范围。 |
| `N` | 在下一个空闲整点快速新建日程并打开详情弹窗。 |
| `W` / `D` | 快速切换为 `Week` 或 `Day` 视图。 |
| `Delete` / `Backspace` | 删除当前选中的日程，并弹出撤销提示条。 |
| `Ctrl+Z` / `Cmd+Z` | 撤销最近一次新建、移动、调整时长或删除操作。 |
| `Escape` | 取消进行中的画布拖拽、关闭紧凑日历弹层或详情弹窗，或清除当前选中状态。 |

## API 参考

`WeekCalendar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Week calendar"` | 显示在网格区域 `aria-label` 与标题中的屏幕名称。 |
| `DefaultView` | `string` | `"week"` | 初始视图模式（`"week"`、`"workweek"`、`"3day"`、`"day"` 或 `"agenda"`）。 |
| `DefaultDate` | `DateOnly?` | `null` | 初始聚焦锚点日期（未设置时默认取 `TodayDate`）。 |
| `TodayDate` | `DateOnly?` | `null` | 可选的“今天”日期覆盖（默认为 `2026-11-12`）。 |
| `NowMinutes` | `int` | `735` | 当前时间线所在的自零点起分钟数（`735` 即 12:15 PM）。 |
| `StartHour` | `int` | `8` | 纵向时间网格的起始小时（钳制于 `0..22`）。 |
| `EndHour` | `int` | `21` | 纵向时间网格的结束小时（钳制于 `StartHour + 2..24`）。 |
| `TimeZoneLabel` | `string` | `"PST"` | 显示在表头左上角的时区标签。 |
| `Calendars` | `IReadOnlyList<WeekCalendarSource>?` | `null` | 可选的日历与同事图层源列表；为 `null` 时加载默认数据集。 |
| `InitialEvents` | `IReadOnlyList<WeekCalendarEvent>?` | `null` | 可选的初始日程列表；为 `null` 时加载默认示例日程。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnReady` | `Action<WeekCalendar>?` | `null` | 挂载完成后触发一次，用于编程式控制或测试检查。 |
| `OnViewChange` | `Action<string>?` | `null` | 切换视图模式后触发，参数为新的视图标识。 |
| `OnEventCreate` | `Action<WeekCalendarEvent>?` | `null` | 通过拖拽或 `+ New event` 创建新日程后触发。 |
| `OnEventUpdate` | `Action<WeekCalendarEvent>?` | `null` | 移动、调时长、改名、修改 RSVP 或切换日历后触发。 |
| `OnEventDelete` | `Action<WeekCalendarEvent>?` | `null` | 删除日程后触发。 |
| `Class` | `string?` | `null` | 合并到根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveDragLabel` | `string?` | `not extracted` | 只读拖拽预览时的实时起止时间标签，未拖拽时为 `null`。 |
| `ActiveView` | `string` | `not extracted` | 只读当前激活的视图模式。 |
| `AnchorDate` | `DateOnly` | `not extracted` | 只读决定当前显示范围的锚点日期。 |
| `Events` | `IReadOnlyList<WeekCalendarEvent>` | `not extracted` | 只读当前规划器内的全部日程集合。 |
| `HasUndoToast` | `bool` | `not extracted` | 只读标志，指示当前是否显示撤销提示条。 |
| `HiddenCalendarIds` | `IReadOnlyCollection<string>` | `not extracted` | 只读当前处于隐藏状态的日历 ID 集合。 |
| `IsDragActive` | `bool` | `not extracted` | 只读标志，指示当前是否正在进行画布拖拽创建、移动或调时长。 |
| `IsInspectorOpen` | `bool` | `not extracted` | 只读标志，指示浮动事件详情弹窗是否处于打开状态。 |
| `MiniMonth` | `DateOnly` | `not extracted` | 只读侧边栏迷你月历当前展示月份的第一天。 |
| `SelectedEventId` | `string?` | `not extracted` | 只读当前选中日程的 ID，未选中时为 `null`。 |
| `VisibleDays` | `IReadOnlyList<DateOnly>` | `not extracted` | 只读当前画布展示的有序日期列表。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `WeekCalendarAttendee`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在事件详情弹窗中的参与者姓名。 |
| `Email` | `string` | `—` | 参与者邮箱地址。 |
| `Status` | `string` | `"yes"` | 回复状态字符串（`"yes"`、`"maybe"`、`"no"` 或 `"pending"`）。 |
| `IsOrganizer` | `bool` | `false` | 标记该参与者是否为日程组织者。 |

### `WeekCalendarConference`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | 视频会议平台名称。 |
| `Url` | `string` | `—` | 会议链接，详情弹窗内附带一键复制按钮。 |

### `WeekCalendarEvent`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 日程稳定唯一标识符。 |
| `Title` | `string` | `—` | 绘制在日程块上且可在详情内编辑的标题。 |
| `CalendarId` | `string` | `—` | 所属 `WeekCalendarSource` 的 ID。 |
| `Date` | `DateOnly` | `—` | 日程起始日期。 |
| `StartMinute` | `int` | `—` | 开始时刻（自零点起的分钟数）。 |
| `EndMinute` | `int` | `—` | 结束时刻（自零点起的分钟数）。 |
| `IsAllDay` | `bool` | `false` | 为 `true` 时将日程置入顶部全天行。 |
| `SpanDays` | `int` | `1` | 全天横条跨越的连续天数。 |
| `Location` | `string?` | `null` | 可选的地点副标题。 |
| `Description` | `string?` | `null` | 可选的日程描述文本。 |
| `Rsvp` | `string?` | `null` | 当前登录用户的 RSVP 回复状态（`"yes"`、`"maybe"`、`"no"` 或 `"pending"`）。 |
| `Conference` | `WeekCalendarConference?` | `null` | 可选的视频会议链接信息。 |
| `Attendees` | `IReadOnlyList<WeekCalendarAttendee>?` | `null` | 可选的参与者与组织者列表。 |

### `WeekCalendarSource`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `WeekCalendarEvent.CalendarId` 引用的稳定 ID。 |
| `Name` | `string` | `—` | 显示在侧边栏与详情选择器中的日历名称。 |
| `ColorTone` | `string` | `—` | 语义色调（`"sky"`、`"violet"`、`"teal"`、`"rose"`、`"green"`、`"amber"`、`"orchid"`）。 |
| `Account` | `string` | `—` | 用于侧边栏分组归类的账户或分组名称。 |
| `DefaultHidden` | `bool` | `false` | 初始挂载时是否默认取消勾选隐藏。 |
| `ReadOnly` | `bool` | `false` | 将同事日历标为只读并在画布中以斜线纹理渲染忙碌块。 |

## 相关组件

- [Month calendar](/arc/month-calendar)：带跨日横条与停靠日面板的月度规划工作台。
- [Calendar](/arc/calendar)：用于单日或区间日期选择的轻量月历基础组件。
- [Date picker](/arc/date-picker)：表单中常用的弹出式日期选择框。
- [Timeline](/arc/timeline)：按时间顺序排布的纯事件流列表。

## 源码

- `src/AwA.Arc.Blocks.Screens.Support/Screens/Calendars/WeekCalendar.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
