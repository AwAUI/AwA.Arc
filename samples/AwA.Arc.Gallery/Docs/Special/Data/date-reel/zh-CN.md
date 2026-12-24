---
title: "日期滚轮"
summary: "由日、月、年三个圆柱滚轮组成的日期选择器。拖动或快速拨动滚轮时，它会带着惯性继续滑行，并平滑吸附停稳在中央选中带内。"
---

<Demo name="DateReel" />

## 何时使用

`DateReel` 以并排的日、月、年三个圆柱滚轮选择单个日期，通过 `DrawingSurface` 结合 `cos(angle)` 圆柱透视缩短与边缘渐隐绘制而成。拖动时滚轮 1:1 跟随指针；带着速度松手后，滚轮按指数衰减（`FlickDecay`）滑行并由保留初速度的弹簧落到最近一行。日和月滚轮首尾循环，年滚轮在 `MinDate` 与 `MaxDate` 处提供橡皮筋阻尼回弹；切换月份时，日滚轮天数会自动同步为当月实际天数（28、29、30 或 31 天）。

- **距离今天较远的日期**：出生日期、纪念日或证件有效期等需要跨越多年选择、逐月翻页效率较低的场景。
- **触控屏与窄屏表单**：36 px 的高行距便于手指拨动或直接点按上下行切换。
- **无需关注星期几的日期输入**：只需要精确年月日而不需要对照周历的表单。

## 何时不用

- **今天附近的日期或日期区间**：当用户需要查看星期排布或选择起止跨度时，请使用 [Calendar](/arc/calendar)、[Date picker](/arc/date-picker) 或 [Date range picker](/arc/date-range-picker)。
- **桌面端键盘高频录入**：已知具体日期数字时，支持直接键入的日期输入框速度更快。
- **需要展示可约状态**：滚轮无法直观标出哪些日子空闲或已满。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Visuals 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<DateReel SelectedDate="@(new DateTime(2026, 3, 14))"
          Order="DateReelOrder.MonthDayYear"
          VisibleItemCount="5"
          UsesFullMonthNames="true" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var birthDateReel = new DateReel
{
    DefaultSelectedDate = new DateTime(1996, 8, 24),
    MinDate = new DateTime(1920, 1, 1),
    MaxDate = new DateTime(2026, 12, 31),
    Order = DateReelOrder.DayMonthYear,
    CultureName = "en-US",
    YearLabel = "出生年份",
    OnSelectedDateChanged = (oldDate, newDate) =>
    {
        Console.WriteLine($"已从 {oldDate:yyyy-MM-dd} 切换为 {newDate:yyyy-MM-dd}");
    },
};
```

### 列顺序、范围限制与区域格式

- `Order` 控制三列滚轮从左到右的排列顺序（`MonthDayYear`、`DayMonthYear` 或 `YearMonthDay`）。
- `CultureName` 与 `UsesFullMonthNames` 控制月份名称（完整 `"March"` 或缩写 `"Mar"`）及数字的区域化格式。
- `MinDate` 与 `MaxDate` 决定年滚轮的起止年份，并将超出有效范围的日、月行淡化显示；若停在越界行上，滚轮会通过弹簧回弹到有效日期内。
- `VisibleItemCount` 支持奇数行数 `3`、`5`、`7` 或 `9`（默认 `5`），`ItemHeight`（默认 36 px）同时决定单行高度与中央选中条高度。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 拖动时滚轮 1:1 跟随指针；快速甩手后按 `FlickDecay`（0.995）推算滑行落点，并由保留初速度的 `ArcSpring.Smooth` 弹簧平滑吸附到位。
- 非循环的年滚轮在超过 `MinDate.Year` 或 `MaxDate.Year` 时呈现橡皮筋拉伸阻尼，松手后自动弹回边界。
- 各行沿圆柱面按 `cos(angle)` 透视压缩并结合 `EdgeFade` 淡出，全部通过 `DrawingSurface.InvalidatePaint()` 与缓存文本布局渲染，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`（或单实例 `MotionLevelOverride`）：**Full** 启用惯性滑行、边界回弹与弹簧定位；**Reduced** 与 **Off** 直接跳至目标行。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 快速拨动 | 惯性滑行并由弹簧吸附停稳 | 直接跳至目标行 | 直接跳至目标行 |
| 按键、滚轮或点按 | 平滑弹簧滚动到目标行 | 直接跳至目标行 | 直接跳至目标行 |
| 越界选择 | 弹簧回弹至 `[MinDate, MaxDate]` 内 | 立即跳回边界内 | 立即跳回边界内 |

## 无障碍与键盘

- 每个滚轮均作为独立微调控件暴露，分别由 `DayLabel`、`MonthLabel` 与 `YearLabel` 命名并参与 Tab 焦点顺序。
- 键盘聚焦时在对应滚轮的中央选中行四周绘制焦点环；鼠标或触屏聚焦时不显示焦点环。
- 点击或轻触中央带上方或下方的可见行，可直接将该行旋转至中央选中带。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在日、月、年三个滚轮之间移动焦点。 |
| `ArrowUp` / `ArrowDown` | 将当前聚焦滚轮向后或向前步进一行。 |
| `PageUp` / `PageDown` | 按 `PageRows`（默认 `5` 行）大幅步进。 |
| `Home` / `End` | 跳到当前滚轮的第一行或最后一行。 |
| `ArrowLeft` / `ArrowRight` | 将焦点切换到左侧或右侧相邻滚轮。 |

## 响应式表现

- 启用完整月份名称时默认宽 `300 px`（缩写月份为 `260 px`），也可通过 `Width` 显式指定；三列共享总宽度，月份列获得更宽的空间。
- 在滚轮上的纵向触摸拖动会驱动滚轮旋转，横向滑动仍可正常触发外部页面滑动；鼠标滚轮每格步进一行，触控板滚动会平滑累积行数。

## API 参考

`DateReel` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SelectedDate` | `DateTime?` | `null` | 受控选中日期（忽略时间部分并限制在 `[MinDate, MaxDate]`）；省略时默认为今天。 |
| `DefaultSelectedDate` | `DateTime?` | `null` | 非受控模式下省略 `SelectedDate` 时的初始选中日期。 |
| `MinDate` | `DateTime` | `1900-01-01` | 最早可选日期，决定年滚轮的首行年份。 |
| `MaxDate` | `DateTime` | `2100-12-31` | 最晚可选日期，决定年滚轮的末行年份。 |
| `Order` | `DateReelOrder` | `DateReelOrder.MonthDayYear` | 三个滚轮从左到右的排列顺序。 |
| `CultureName` | `string` | `"en-US"` | 用于格式化月份名称与日期数字的区域设置名称。 |
| `UsesFullMonthNames` | `bool` | `true` | 为 true 时显示完整月份名（`March`），为 false 时显示缩写（`Mar`）。 |
| `VisibleItemCount` | `int` | `5` | 每个滚轮可见的奇数行数（`3`、`5`、`7` 或 `9`）。 |
| `DayLabel` | `string` | `"Day"` | 日滚轮的无障碍名称。 |
| `MonthLabel` | `string` | `"Month"` | 月滚轮的无障碍名称。 |
| `YearLabel` | `string` | `"Year"` | 年滚轮的无障碍名称。 |
| `ItemHeight` | `double` | `36` | 单行与中央选中带的逻辑像素高度。 |
| `ColumnPadding` | `double` | `10` | 每列内部水平内边距逻辑像素。 |
| `ColumnSpacing` | `double` | `4` | 相邻滚轮列之间的水平间距逻辑像素。 |
| `EdgeFade` | `double` | `0.85` | 圆柱边缘透明度衰减强度（`0` 无衰减，`1` 完全衰减）。 |
| `FlickDecay` | `double` | `0.995` | 甩手松开后每毫秒的指数动量衰减系数。 |
| `PageRows` | `int` | `5` | 按 `PageUp` 与 `PageDown` 时步进的行数。 |
| `Width` | `float?` | `null` | 可选的显式宽度逻辑像素（默认随 `UsesFullMonthNames` 取 `300` 或 `260`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的单实例动效等级覆盖。 |
| `OnSelectedDateChanged` | `Action<DateTime, DateTime>?` | `null` | 选中日期变化时调用（`oldDate`, `newDate`）。 |
| `OnReady` | `Action<DateReel>?` | `null` | 组件挂载完成后传入实例的可选回调。 |
| `CurrentDate` | `DateTime` | `—` | 当前选中日期，已限制在 `[MinDate, MaxDate]`（只读）。 |
| `IsTurning` | `bool` | `—` | 任意滚轮是否正处于拖动或弹簧收敛中（只读）。 |
| `DayCount` | `int` | `—` | 当前月份对应的日滚轮总行数（`28`–`31`，只读）。 |
| `DayPosition` | `double` | `—` | 日滚轮当前的浮点行位置（从 0 计，只读）。 |
| `MonthPosition` | `double` | `—` | 月滚轮当前的浮点行位置（从 0 计，只读）。 |
| `YearPosition` | `double` | `—` | 年滚轮当前的浮点行位置（从 0 计，只读）。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧、惯性滑行与边界橡皮筋阻尼。 |
| `Reduced` | `1` | 减弱动效：步进直接跳至目标行，无惯性滑行。 |
| `Off` | `2` | 关闭动效：立即跳至目标行，无动画过渡。 |

### `DateReelOrder`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `MonthDayYear` | `0` | 月、日、年顺序（例如 `March 14 2026`）。 |
| `DayMonthYear` | `1` | 日、月、年顺序（例如 `14 March 2026`）。 |
| `YearMonthDay` | `2` | 年、月、日顺序（例如 `2026 March 14`）。 |

## 相关组件

- [Calendar](/arc/calendar)：按月展示星期排布与可用状态的日历网格。
- [Date picker](/arc/date-picker)：带文本输入与弹出月历的常用日期选择器。
- [Date range picker](/arc/date-range-picker)：用于选择起止时间段的日期范围选择器。
- [Time dial](/arc/time-dial)：通过旋转手柄选择时刻或时长的圆形表盘。

## 源码

- `src/AwA.Arc.Special.Visuals/Data/DateReel.cs`
- NuGet 包：`AwAUI.Arc.Special`
