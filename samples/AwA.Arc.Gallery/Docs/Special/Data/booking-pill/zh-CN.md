---
title: "预订胶囊栏"
summary: "集成了地点、日期与人数选择的紧凑 64 px 预订栏。展开任意分段时，该分段在耦合弹簧上变宽并滑动凸起底片，搜索按钮随之展开显示文字，并在下方弹出 340 px 悬浮选择器。"
---

<Demo name="BookingPill" />

## 何时使用

`BookingPill` 将“去哪里（Where）、何时入住（When）、几个人（Who）”三个简短筛选条件与搜索按钮收进同一条 64 px 高的圆角胶囊栏中。点击或激活任一分段时，该分段按 `OpenGrow`（默认 30%）在耦合弹簧上变宽，凸起的高亮底片滑到其下方、相邻分割线淡出，搜索按钮同步拉宽显示 `SearchText`，并在下方弹出 340 px 悬浮面板：可筛选的目的地列表、基于 `DrawingSurface` 绘制并带实时入住范围色带的月历，以及带滚动里程表计数器的成人/儿童/婴儿步进器。选好地点后自动推进到日期选择，选定离店日期后自动推进到人数选择。

- **住宿与短租预订**：酒店房间、民宿、度假木屋或共享工位预订。
- **餐饮与体验活动**：由场地、日期区间与同行人数构成的紧凑预约栏。
- **三段式顺序搜索**：用户习惯按顺序依次填写目的地、时间与人数的任意搜索入口。

## 何时不用

- **复杂多维筛选面板**：价格区间滑块、房型标签与设施勾选更适合放进筛选工具栏或 [Drawer](/arc/drawer)。
- **自由文本关键词搜索**：直接使用 [Search field](/arc/search-field) 更轻量。
- **只需选择日期区间**：不需要地点和人数时，请使用 [Date range picker](/arc/date-range-picker) 或 [Calendar](/arc/calendar)。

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

<BookingPill Places="@(new BookingPlace[]
             {
                 new("Lisbon", "Old town by the river"),
                 new("Kyoto", "Temples and quiet lanes"),
                 new("Reykjavik", "Hot springs and long light")
             })"
             PlaceLabel="Where"
             DatesLabel="When"
             GuestsLabel="Who"
             SearchText="Search" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var pill = new BookingPill
{
    Place = "Lisbon",
    CheckIn = new DateOnly(2026, 6, 12),
    CheckOut = new DateOnly(2026, 6, 16),
    Adults = 2,
    Children = 1,
    CultureName = "en-US",
    OnSearchRequested = query =>
    {
        Console.WriteLine($"{query.Place}: {query.CheckIn} -> {query.CheckOut}, {query.Adults + query.Children} guests");
    },
};
```

### 受控状态、预填与本地化

所有条件（`OpenPart`、`Place`、`CheckIn`、`CheckOut`、`Adults`、`Children`、`Infants`）既支持非受控模式，也可通过对应的 `On*Changed` 回调（`OnOpenPartChanged`、`OnPlaceChanged`、`OnDatesChanged`、`OnGuestsChanged`）进行受控同步。还可通过组件实例调用命令式方法 `Open(BookingPillPart)`、`Close()`、`Search()`、`PickPlace(string)`、`PickDay(DateOnly)`、`ClearDates()` 与 `ChangeGuests(int, int)`（挂载时可通过 `OnReady` 获取实例）。

所有分段标题、空状态文案（`AnyPlaceText`、`AnyDatesText`、`AnyGuestsText`）、单复数格式（`GuestFormat`、`GuestsFormat`、`NightFormat`、`NightsFormat`）与区域化月份/星期格式（`CultureName`）均可替换；`MinDate`、`AllowPastDates`、`MaxGuests` 与 `MaxInfants` 用于约束可选边界。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 打开某个分段时，该分段按 `OpenGrow` 变宽、其余分段同步收窄，凸起底片在 `ArcSpring.Morph` 弹簧上滑至其下方，相邻分割线淡出，搜索按钮横向展开显示 `SearchText`。
- 切换分段时，悬浮面板水平锚点顺滑滑动并交叉淡化面板内容；人数步进器在 `DrawingSurface` 上通过滚动里程表数字表现数量增减。
- 遵循 `ArcThemeManager.MotionLevel`（或单实例 `MotionLevelOverride`）：**Full** 播放全套宽度弹簧、底片滑动、交叉淡化与滚动数字；**Reduced** 改为快速淡入淡出且无位移动效；**Off** 立即跳至最终状态。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 展开分段 | 各分段宽度与凸起底片同步弹簧变形 | 交叉淡化 | 立即到位 |
| 切换分段 | 面板锚点滑动且内容交叉淡化 | 交叉淡化 | 立即切换 |
| 搜索按钮 | 平滑拉宽显示文字 | 立即切换 | 立即切换 |
| 人数数字 | 里程表数字滚动 | 立即切换 | 立即切换 |

## 无障碍与键盘

- 每一段均渲染为 `<button type="button">`，设置 `aria-expanded` 与组合式 `aria-label`（`"{Label}, {Summary}"`，例如 `"Where, Lisbon"`）。
- 通过键盘打开分段时，焦点自动移入对应选择器的首个交互控件（地点搜索输入框、月历画布或成人加减器）；按 `Escape` 关闭面板并将焦点退回该分段按钮。
- 选中日期、增减人数或切换分段会写入礼貌型状态播报属性 `Announcement`。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在各分段、搜索按钮和当前打开的选择器控件之间切换焦点。 |
| `Enter` / `Space` | 展开或收起分段选择器，或确认当前聚焦的地点、日期或步进按钮。 |
| `ArrowUp` / `ArrowDown` | 在地点选择器中于搜索框与地点行间移动；在月历中按周上下移动光标。 |
| `ArrowLeft` / `ArrowRight` | 在胶囊栏分段间移动；在月历中逐日左右移动光标。 |
| `PageUp` / `PageDown` | 在月历中切换上一月或下一月。 |
| `Home` / `End` | 在月历中跳到当前周的起始日或末尾日。 |
| `Escape` | 关闭当前悬浮选择器并将焦点返回原分段。 |

## 响应式表现

- 胶囊栏最大宽度限制为 `720px`，三个分段按比例共享宽度并在空间紧凑时以省略号截断长摘要。
- 悬浮面板默认宽 `PanelWidth`（340 px），随当前激活分段对齐（地点左对齐、日期居中、人数右对齐），点击面板外部透明遮罩层会立即收起面板。

## API 参考

`BookingPill` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Places` | `IReadOnlyList<BookingPlace>?` | `null` | Where 选择器提供的目的地列表；为 null 时默认展示六个内置城市。 |
| `OpenPart` | `BookingPillPart?` | `null` | 可选的受控或初始展开分段。 |
| `Place` | `string?` | `null` | 可选的受控或初始目的地名称。 |
| `CheckIn` | `DateOnly?` | `null` | 可选的受控或初始入住日期。 |
| `CheckOut` | `DateOnly?` | `null` | 可选的受控或初始离店日期。 |
| `Adults` | `int?` | `null` | 可选的受控或初始成人数量（默认 `0`）。 |
| `Children` | `int?` | `null` | 可选的受控或初始儿童数量（默认 `0`）。 |
| `Infants` | `int?` | `null` | 可选的受控或初始婴儿数量（默认 `0`）。 |
| `MaxGuests` | `int` | `16` | 成人与儿童合计人数上限。 |
| `MaxInfants` | `int` | `5` | 婴儿人数上限（不计入 `MaxGuests`）。 |
| `MinDate` | `DateOnly?` | `null` | 最早可选日期；未设置且 `AllowPastDates` 为 false 时默认为今天。 |
| `AllowPastDates` | `bool` | `false` | 当 `MinDate` 为 null 时是否允许选择今天之前的日期。 |
| `CultureName` | `string` | `"en-US"` | 用于格式化月份名称、星期缩写与日期摘要的区域设置名称。 |
| `PlaceLabel` | `string` | `"Where"` | 地点分段的标题文本。 |
| `DatesLabel` | `string` | `"When"` | 日期分段的标题文本。 |
| `GuestsLabel` | `string` | `"Who"` | 人数分段的标题文本。 |
| `AnyPlaceText` | `string` | `"Anywhere"` | 未选择地点时显示的默认摘要文本。 |
| `AnyDatesText` | `string` | `"Add dates"` | 未选择日期时显示的默认摘要文本。 |
| `AnyGuestsText` | `string` | `"Add guests"` | 人数为零时显示的默认摘要文本。 |
| `PlaceSearchPlaceholder` | `string` | `"Search places"` | 地点选择器搜索输入框的占位文本。 |
| `NoPlacesText` | `string` | `"No places match"` | 无匹配目的地时显示的空状态文案。 |
| `SearchText` | `string` | `"Search"` | 搜索按钮展开后显示的标签文本。 |
| `GuestFormat` | `string` | `"{0} guest"` | 单数宾客摘要格式字符串。 |
| `GuestsFormat` | `string` | `"{0} guests"` | 复数宾客摘要格式字符串。 |
| `InfantFormat` | `string` | `"{0} infant"` | 单数婴儿摘要格式字符串。 |
| `InfantsFormat` | `string` | `"{0} infants"` | 复数婴儿摘要格式字符串。 |
| `NightFormat` | `string` | `"{0} night"` | 入住晚数单数格式字符串。 |
| `NightsFormat` | `string` | `"{0} nights"` | 入住晚数复数格式字符串。 |
| `PickCheckInText` | `string` | `"Pick the first night"` | 选择入住日期时在日历下方显示的引导语。 |
| `PickCheckOutText` | `string` | `"Pick the day you leave"` | 选择离店日期时在日历下方显示的引导语。 |
| `CheckInText` | `string` | `"check-in"` | 播报入住日期时附加的无障碍后缀。 |
| `CheckOutText` | `string` | `"check-out"` | 播报离店日期时附加的无障碍后缀。 |
| `ClearDatesText` | `string` | `"Clear"` | 清空入住与离店日期按钮的标签文本。 |
| `PreviousMonthText` | `string` | `"Previous month"` | 上一个月翻页按钮的无障碍名称。 |
| `NextMonthText` | `string` | `"Next month"` | 下一个月翻页按钮的无障碍名称。 |
| `AdultsText` | `string` | `"Adults"` | 成人步进器行标题。 |
| `ChildrenText` | `string` | `"Children"` | 儿童步进器行标题。 |
| `InfantsText` | `string` | `"Infants"` | 婴儿步进器行标题。 |
| `AdultsDetail` | `string` | `"Ages 13 or above"` | 成人步进器行副标题。 |
| `ChildrenDetail` | `string` | `"Ages 2 to 12"` | 儿童步进器行副标题。 |
| `InfantsDetail` | `string` | `"Under 2"` | 婴儿步进器行副标题。 |
| `DecreaseText` | `string` | `"Decrease"` | 减少按钮的无障碍名称前缀。 |
| `IncreaseText` | `string` | `"Increase"` | 增加按钮的无障碍名称前缀。 |
| `OpenGrow` | `double` | `0.3` | 展开分段相对均分宽度的额外增长比例。 |
| `DayCellSize` | `double` | `40` | 日历网格单日行高逻辑像素。 |
| `PanelWidth` | `double` | `340` | 悬浮选择器面板宽度逻辑像素。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选单实例动效等级覆盖（默认跟随 `ArcThemeManager.MotionLevel`）。 |
| `OnSearchRequested` | `Action<BookingPillQuery>?` | `null` | 用户点击搜索按钮时调用。 |
| `OnOpenPartChanged` | `Action<BookingPillPart>?` | `null` | 展开分段打开或关闭时调用。 |
| `OnPlaceChanged` | `Action<string?>?` | `null` | 选中地点变化时调用。 |
| `OnDatesChanged` | `Action<DateOnly?, DateOnly?>?` | `null` | 入住或离店日期变化时调用。 |
| `OnGuestsChanged` | `Action<int, int, int>?` | `null` | 宾客人数变化时调用（`adults`、`children`、`infants`）。 |
| `OnReady` | `Action<BookingPill>?` | `null` | 组件挂载完成并传入实例的可选回调。 |
| `CurrentOpenPart` | `BookingPillPart` | `—` | 当前打开的分段选择器（只读）。 |
| `CurrentPlace` | `string?` | `—` | 当前选中的目的地，未选为 `null`（只读）。 |
| `CurrentCheckIn` | `DateOnly?` | `—` | 当前入住日期（只读）。 |
| `CurrentCheckOut` | `DateOnly?` | `—` | 当前离店日期（只读）。 |
| `CurrentAdults` | `int` | `—` | 当前成人数（只读）。 |
| `CurrentChildren` | `int` | `—` | 当前儿童数（只读）。 |
| `CurrentInfants` | `int` | `—` | 当前婴儿数（只读）。 |
| `PlaceSummary` | `string` | `—` | Where 分段当前展示的格式化摘要（只读）。 |
| `DatesSummary` | `string` | `—` | When 分段当前展示的格式化摘要（只读）。 |
| `GuestsSummary` | `string` | `—` | Who 分段当前展示的格式化摘要（只读）。 |
| `StayLine` | `string` | `—` | 日历下方显示的引导或晚数摘要文本（只读）。 |
| `DisplayedMonth` | `DateOnly` | `—` | 日期选择器当前展示月份的第一天（只读）。 |
| `CursorDay` | `DateOnly` | `—` | 日期选择器当前的键盘光标日期（只读）。 |
| `Announcement` | `string?` | `—` | 最近一次屏幕阅读器实时播报文本（只读）。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧、面板滑动与滚动数字动画。 |
| `Reduced` | `1` | 减弱动效：使用快速淡入淡出，禁用空间位移动画。 |
| `Off` | `2` | 关闭动效：立即跳至目标状态。 |

### `BookingPillPart`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 当前没有展开任何分段选择器。 |
| `Place` | `1` | Where：目的地搜索与列表选择器。 |
| `Dates` | `2` | When：入住与离店日期范围日历选择器。 |
| `Guests` | `3` | Who：成人、儿童与婴儿人数步进器面板。 |

### `BookingPillQuery`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Place` | `string?` | `—` | 所选目的地名称，不限地点时为 `null`。 |
| `CheckIn` | `DateOnly?` | `—` | 所选入住日期，未选为 `null`。 |
| `CheckOut` | `DateOnly?` | `—` | 所选离店日期，未选为 `null`。 |
| `Adults` | `int` | `—` | 所选成人数量。 |
| `Children` | `int` | `—` | 所选儿童数量。 |
| `Infants` | `int` | `—` | 所选婴儿数量。 |

### `BookingPlace`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在列表和胶囊摘要中的目的地名称。 |
| `Detail` | `string?` | `null` | 可选的目的地副标题说明。 |

## 相关组件

- [Date range picker](/arc/date-range-picker)：专注于选择起止日期区间的表单控件。
- [Search field](/arc/search-field)：单一关键词文本搜索框。
- [Date reel](/arc/date-reel)：适合选择远期单个日期的圆柱滚轮选择器。
- [Activity rings](/arc/activity-rings)：同心圆环每日目标进度展示控件。

## 源码

- `src/AwA.Arc.Special.Visuals/Data/BookingPill.cs`
- NuGet 包：`AwAUI.Arc.Special`
