---
title: "选择与滚轮"
summary: "十个移动端原生触控选择控件：Checkbox、Switch、Radio、RadioCards、Segmented、TouchSlider、NumberStepper、WheelPicker、DateWheelPicker 与 Picker。"
---

<Demo name="Selection & Wheel Pickers (10 controls)" />

## 何时使用

`Mobile.Selection` 为触控界面提供十个满足 `44 px+` 最小点击区域的交互选择控件，覆盖二元开关（`Checkbox`、`Switch`）、单选集合（`Radio`、`RadioCards`、`Segmented`）、数值调节（`TouchSlider`、`NumberStepper`）以及滚轮选择器（`WheelPicker`、`DateWheelPicker`、`Picker`）。所有控件均内建 `Haptics` 刻度/边界触感，并遵循 `ArcThemeManager.MotionLevel` 设置。

- **移动端设置开关与确认项**：使用 `Switch`（iOS 比例 `51 × 31` 胶囊轨道与 `27 px` 滑动圆钮）和 `Checkbox`（`44 × 44` 点击区内的 `22 × 22` 选框）构建开关与勾选清单。
- **单选列表、方案卡片与分段切换**：纵向列表使用 `Radio`，带描述与徽标的套餐对比使用 `RadioCards`（`Columns = 1 | 2 | 3`），顶部模式切换使用基于 `SelectionGlider` 的 `Segmented`。
- **连续滑块与离散步进计数**：亮度/音量等连续范围调节使用 `TouchSlider`（`44 px` 触控轨道与 `28 px` 滑块），席位或人数增减使用 `NumberStepper`。
- **滚轮鼓面与底部弹窗挑选**：直接嵌入 `WheelPicker` 或三列 `DateWheelPicker`，或通过 `Picker` 渲染 `44 px` 触发行，点击后在底部 `Sheet` 中以取消/完成工具栏确认选择。

## 何时不用

- **桌面端高密度表单控件**：请使用 `AwAUI.Arc` 中的[复选框](/arc/checkbox)、[开关](/arc/switch)、[单选框组](/arc/radio-group)、[单选卡片](/arc/radio-cards)、[分段控制器](/arc/segmented-control)或[滑块](/arc/slider)。
- **日历网格选日期**：请使用[日期选择器](/arc/date-picker)或[日期滚轮](/arc/date-reel)。
- **带搜索过滤的大数据集下拉框**：请使用[选择器](/arc/select)或[组合框](/arc/combobox)。
- **多步骤流程向导**：请使用[步骤条](/arc/stepper)。

## 用法

安装 `AwAUI.Arc.Mobile` 并在应用启动时注册一次 Arc 主题令牌与移动端控件：

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Mobile

<div class="flex flex-col gap-4">
    <Segmented DefaultValue="week" Items="@_periods" />
    <Switch Label="Haptic feedback" DefaultChecked="true" />
    <TouchSlider Label="Brightness" DefaultValue="65" Min="0" Max="100" Step="5" ShowValue="true" />
    <NumberStepper Label="Seats" DefaultValue="3" Min="1" Max="12" Step="1" />
    <Picker Label="Region" DefaultValue="us" Options="@_regions" />
    <DateWheelPicker DefaultValue="@(new DateOnly(2026, 6, 15))" />
</div>
```

### 编程式 C# 用法

```csharp
using AwA.Arc.Mobile;
using MobileSwitch = AwA.Arc.Mobile.Switch;
using MobileRadioCards = AwA.Arc.Mobile.RadioCards;

var notifications = new MobileSwitch
{
    Label = "Push notifications",
    DefaultChecked = true,
    CheckedChanged = enabled => SavePref(enabled),
};

var plans = new MobileRadioCards
{
    Columns = 2,
    DefaultValue = "pro",
    Options =
    [
        new MobileRadioCardOption("starter", "Starter", "$9/mo"),
        new MobileRadioCardOption("pro", "Pro", "$29/mo", Badge: "Popular"),
    ],
};

var wheel = new WheelPicker
{
    Items = ["Compact", "Balanced", "Spacious"],
    DefaultSelectedIndex = 1,
    AriaLabel = "Density",
};
```

### 结构与交互细节

- **`Checkbox` 与 `Switch`**：分别暴露 `Role.CheckBox` 与 `Role.Switch`、`aria-checked`，支持 `Label` 与 `Description`，并强制 `44 px` 最小高度。
- **`Radio` 与 `RadioCards`**：`Radio` 既可传入 `Options` 渲染完整 `radiogroup`，也可单独使用 `Label` / `Checked` 作为单选行；`RadioCards` 支持 `1`、`2` 或 `3` 列卡片网格并渲染选中边框与圆点。
- **`Segmented`**：基于 `SelectionGlider` 在等宽（`FullWidth = true`）或自适应选项间平滑滑动高亮胶囊，轨道最小高度 `50 px`，单项最小高度 `44 px`。
- **`TouchSlider`**：按 `Step` 吸附拖拽与键盘步进，到达 `Min` / `Max` 端点时触发 `HapticKind.Light`（中间步进为 `HapticKind.Selection`）；非受控且关闭 `ShowValue` 时通过 `SetStyleOverride` 实现零重建实时拖拽。
- **`NumberStepper`**：在等宽数字读数（`aria-live="polite"`）两侧放置 `44 × 44` 减/加按钮（`aria-label="Decrease"` / `"Increase"`）。
- **`WheelPicker` 与 `DateWheelPicker`**：`WheelPicker` 在居中高亮带上下展示奇数个（默认 `5` 个，最少 `3` 个）`44 px` 选项行，支持纵向拖动、`RubberBand` 边缘阻尼、`MomentumProjector` 惯性甩动、直接点击行以及 `SelectPrevious()` / `SelectNext()` / `SelectIndex(int)` 方法。`DateWheelPicker` 组合年、月、日三列滚轮，并自动处理大小月、闰年及 `[MinDate, MaxDate]` 日期钳制。
- **`Picker`**：渲染 `44 px` 高、带 `aria-haspopup="listbox"` 的触发行，点击后在底部 `Sheet` 中展示 `WheelPicker` 及 `CancelLabel` / `DoneLabel` 工具栏；仅点击 `Done` 后才提交变更并触发 `ValueChanged` 与 `SelectionChanged`。

## 动效

- **平滑胶囊与拨片位移**：`Segmented` 通过 `SelectionGlider` 驱动胶囊滑动（仅当 `ArcThemeManager.MotionLevel == ArcMotionLevel.Full` 时播放过渡，减弱或关闭动效时设为 `transition: none`）；`Switch` 滑块在轨道内平滑平移 `20 px`。
- **滚轮弹簧回弹**：`WheelPicker` 拖拽松手后的残余偏移通过 `MotionValue` 以 `ArcSpring.Snappy` 弹簧归零，在 `MobileParts.IsReducedMotion` 为 `true` 时直接静止复位。

## 无障碍与键盘

- **完整角色与状态语义**：`Checkbox`（`role="checkbox"`）、`Switch`（`role="switch"`）、`Radio` / `RadioCards` / `Segmented`（`role="radiogroup"` + `role="radio"` 及 `aria-checked`）、`TouchSlider`（`role="slider"`、`aria-valuemin`、`aria-valuemax`、`aria-valuenow`、`aria-orientation="horizontal"`）、`WheelPicker`（`role="listbox"` + `role="option"` 及 `aria-selected`）。
- **无障碍命名**：`NumberStepper` 为加减按钮与数值区提供 `"Decrease"`、`"Increase"` 及 `aria-live="polite"`；`DateWheelPicker` 为年、月、日滚轮分别标注 `"Year"`、`"Month"`、`"Day"`。

### 键盘交互

| 按键 | 适用控件 | 操作 |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | 全部 | 在启用的选择控件、步进按钮、滑块轨道与滚轮之间移动焦点。 |
| `Enter` / `Space` | `Checkbox`、`Switch`、`Radio`、`RadioCards`、`Segmented`、`Picker` | 切换或选中当前聚焦选项，或打开 `Picker` 底部弹窗。 |
| `ArrowLeft` / `ArrowRight` | `TouchSlider` | 按 `Step` 步长减小或增大滑块数值。 |
| `ArrowUp` / `ArrowDown` | `TouchSlider`、`WheelPicker` | `TouchSlider` 按 `Step` 增减；`WheelPicker` 向上或向下切换一项。 |
| `PageUp` / `PageDown` | `TouchSlider` | 按 `[Min, Max]` 范围的 `10%`（至少一个 `Step`）快速步进。 |
| `Home` / `End` | `TouchSlider`、`WheelPicker` | 跳转至滑块最小值/最大值或滚轮首项/末项。 |

## API 参考

### `AwA.Arc.Mobile.Checkbox` 与 `AwA.Arc.Mobile.Switch`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | 受控选中状态。 |
| `DefaultChecked` | `bool` | `false` | 非受控初始选中状态。 |
| `CheckedChanged` | `Action<bool>?` | `null` | 选中状态切换时触发的回调。 |
| `Label` | `string?` | `null` | 显示在指示器旁的主标签文本（`Switch` 设置后自动铺满行宽）。 |
| `Description` | `string?` | `null` | 显示在 `Label` 下方的辅助说明文本。 |
| `Disabled` | `bool` | `false` | 禁用点击切换并将不透明度降至 `45%`。 |
| `Id` | `string?` | `null` | 传递到底层 `<button>` 元素的可选 ID。 |
| `Class` | `string?` | `null` | 合并到控件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `AwA.Arc.Mobile.Radio`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<RadioOption>?` | `null` | 非空时渲染完整 `radiogroup` 列表；为空时渲染独立单选按钮项。 |
| `Value` | `string?` | `null` | 分组模式下的受控选中值。 |
| `DefaultValue` | `string` | `""` | 分组模式下的非受控初始选中值。 |
| `ValueChanged` | `Action<string>?` | `null` | 分组模式下选中值变化时触发的回调。 |
| `Checked` | `bool?` | `null` | 独立项模式下的受控选中状态。 |
| `DefaultChecked` | `bool` | `false` | 独立项模式下的初始选中状态。 |
| `CheckedChanged` | `Action<bool>?` | `null` | 独立项选中状态变化时触发的回调。 |
| `Label` | `string?` | `null` | 独立项模式下的主标签文本。 |
| `Description` | `string?` | `null` | 独立项模式下的辅助说明文本。 |
| `Disabled` | `bool` | `false` | 禁用整个单选组或独立项。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `AwA.Arc.Mobile.RadioCards`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<MobileRadioCardOption>?` | `null` | 网格中渲染的卡片选项列表。 |
| `Value` | `string?` | `null` | 受控选中卡片值。 |
| `DefaultValue` | `string` | `""` | 非受控初始选中卡片值。 |
| `ValueChanged` | `Action<string>?` | `null` | 选中卡片变更时触发的回调。 |
| `Columns` | `int` | `2` | 卡片网格列数（支持 `1`、`2` 或 `3` 列）。 |
| `Disabled` | `bool` | `false` | 禁用网格中的所有选项卡片。 |
| `Class` | `string?` | `null` | 合并到网格容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `Segmented`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<SegmentedItem>?` | `null` | 分段轨道内显示的选项列表。 |
| `Value` | `string?` | `null` | 受控选中分段值。 |
| `DefaultValue` | `string` | `""` | 非受控初始分段值（默认回退至第一项的 `Value`）。 |
| `ValueChanged` | `Action<string>?` | `null` | 激活分段变化时触发的回调。 |
| `FullWidth` | `bool` | `true` | 为 `true` 时各分段等宽拉伸铺满容器宽度。 |
| `Disabled` | `bool` | `false` | 禁用所有分段按钮。 |
| `Class` | `string?` | `null` | 合并到轨道容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `TouchSlider`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | 受控当前数值（自动钳制在 `[Min, Max]`）。 |
| `DefaultValue` | `double?` | `null` | 非受控初始数值（默认取 `Min`）。 |
| `ValueChanged` | `Action<double>?` | `null` | 数值变化时触发的回调。 |
| `Min` | `double` | `0` | 允许的最小值。 |
| `Max` | `double` | `100` | 允许的最大值。 |
| `Step` | `double` | `1` | 拖拽与键盘步进的吸附增量。 |
| `Label` | `string?` | `null` | 显示在轨道上方的标签文本，同时作为滑块的 `aria-label`。 |
| `ShowValue` | `bool` | `false` | 是否在标题行右侧显示当前格式化数值。 |
| `Disabled` | `bool` | `false` | 禁用滑块拖拽与键盘调节。 |
| `Class` | `string?` | `null` | 合并到外层容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `NumberStepper`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | 受控当前数值（钳制在 `[Min, Max]`）。 |
| `DefaultValue` | `double?` | `null` | 非受控初始数值（默认取 `Min`）。 |
| `ValueChanged` | `Action<double>?` | `null` | 增减操作后触发的回调。 |
| `Min` | `double` | `0` | 允许的最小值（到达后禁用减号按钮）。 |
| `Max` | `double` | `100` | 允许的最大值（到达后禁用加号按钮）。 |
| `Step` | `double` | `1` | 每次点击加减的步进幅度。 |
| `Label` | `string?` | `null` | 显示在步进胶囊左侧的可选行标题。 |
| `Disabled` | `bool` | `false` | 禁用加减按钮并降低整体不透明度。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `WheelPicker`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<string>?` | `null` | 滚轮中展示的文本选项列表。 |
| `SelectedIndex` | `int?` | `null` | 受控模式下从 0 开始的选中索引。 |
| `DefaultSelectedIndex` | `int` | `0` | 非受控模式下的初始选中索引。 |
| `SelectedIndexChanged` | `Action<int>?` | `null` | 选中索引变化时触发的回调。 |
| `VisibleCount` | `int` | `5` | 滚轮可见行数（自动规范化为 `>= 3` 的奇数）。 |
| `AriaLabel` | `string?` | `null` | 赋予 `role="listbox"` 滚轮容器的无障碍名称。 |
| `Disabled` | `bool` | `false` | 禁用指针拖拽、点击选行与键盘调节。 |
| `Class` | `string?` | `null` | 合并到滚轮根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

命令式方法：`SelectPrevious()`、`SelectNext()`、`SelectIndex(int index)`。

### `DateWheelPicker`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `DateOnly?` | `null` | 受控 `DateOnly` 日期值（钳制在 `[MinDate, MaxDate]`）。 |
| `DefaultValue` | `DateOnly?` | `null` | 非受控初始日期（默认为当天 `DateTime.Today`）。 |
| `ValueChanged` | `Action<DateOnly>?` | `null` | 年、月、日滚轮变动时触发的回调。 |
| `MinDate` | `DateOnly` | `1900-01-01` | 可选日期下界。 |
| `MaxDate` | `DateOnly` | `2100-12-31` | 可选日期上界。 |
| `Disabled` | `bool` | `false` | 禁用全部三列 `WheelPicker`。 |
| `Class` | `string?` | `null` | 合并到分组容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `Picker`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<PickerOption>?` | `null` | 底部滚轮面板中展示的选项集合。 |
| `Value` | `string?` | `null` | 受控选中项的值。 |
| `DefaultValue` | `string?` | `null` | 非受控初始选中值。 |
| `ValueChanged` | `Action<string>?` | `null` | 用户点击 `Done` 确认新值后触发的回调。 |
| `SelectionChanged` | `Action<PickerChangedEventArgs>?` | `null` | 提交选择时触发的回调，携带新旧值及新旧索引。 |
| `Label` | `string?` | `null` | 显示在触发行左侧的标题文字。 |
| `Placeholder` | `string` | `"Select…"` | 未选中任何选项时显示的占位文本。 |
| `SheetTitle` | `string?` | `null` | 底部 `Sheet` 工具栏中间显示的标题（为空时回退至 `Label`）。 |
| `CancelLabel` | `string` | `"Cancel"` | 弹窗工具栏左侧取消按钮文案。 |
| `DoneLabel` | `string` | `"Done"` | 弹窗工具栏右侧完成按钮文案。 |
| `Disabled` | `bool` | `false` | 禁用点击打开底部选择面板。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

## 配套类型

### `RadioOption`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 选项唯一值，选中时提交到 `Radio.Value`。 |
| `Label` | `string` | `—` | 选项主文本。 |
| `Description` | `string?` | `null` | 显示在 `Label` 下方的可选说明文本。 |
| `Disabled` | `bool` | `false` | 禁用该单个选项。 |

### `MobileRadioCardOption`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 卡片唯一值，选中时提交到 `RadioCards.Value`。 |
| `Title` | `string` | `—` | 卡片标题文本。 |
| `Description` | `string?` | `null` | 显示在卡片标题行下方的可选摘要。 |
| `Badge` | `string?` | `null` | 显示在标题旁的可选胶囊徽标。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标题左侧的可选 `18 px` 图标。 |
| `Disabled` | `bool` | `false` | 禁用该选项卡片。 |

### `SegmentedItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 分段唯一值，选中时提交到 `Segmented.Value`。 |
| `Label` | `string` | `—` | 分段显示文本。 |
| `Icon` | `SvgDocument?` | `null` | 显示在文字前的可选 `16 px` 图标。 |
| `Disabled` | `bool` | `false` | 禁用该分段按钮。 |

### `PickerOption` 与 `PickerChangedEventArgs`

| 类型 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PickerOption.Value` | `string` | `—` | `Picker` 提交的底层选项值。 |
| `PickerOption.Label` | `string` | `—` | 触发行与 `WheelPicker` 中展示的可读文本。 |
| `PickerChangedEventArgs.OldValue` | `string?` | `null` | 变更前已选中的值（此前未选时为 `null`）。 |
| `PickerChangedEventArgs.NewValue` | `string?` | `null` | 本次确认的新选中值。 |
| `PickerChangedEventArgs.OldIndex` | `int` | `-1` | 变更前的选项索引（未选中时为 `-1`）。 |
| `PickerChangedEventArgs.NewIndex` | `int` | `—` | 本次确认的选项索引。 |

## 相关组件

- [弹层与通知](/arc/mobile-overlays)：`Picker` 内部依赖 `Sheet` 展示滚轮面板。
- [列表与手势](/arc/mobile-lists)：常与 `Switch`、`Picker` 组合搭配的 `ListGroup` 与 `ListCell`。
- [移动端输入框](/arc/mobile-text-fields)：适用于触屏的输入框、搜索栏与验证码网格。
- [日期滚轮](/arc/date-reel)：`AwAUI.Arc.Special` 中的滚轮式日期选择器。

## 源码

- `src/AwA.Arc.Mobile/Selection/Checkbox.cs`
- `src/AwA.Arc.Mobile/Selection/Switch.cs`
- `src/AwA.Arc.Mobile/Selection/Radio.cs`
- `src/AwA.Arc.Mobile/Selection/RadioCards.cs`
- `src/AwA.Arc.Mobile/Selection/Segmented.cs`
- `src/AwA.Arc.Mobile/Selection/TouchSlider.cs`
- `src/AwA.Arc.Mobile/Selection/NumberStepper.cs`
- `src/AwA.Arc.Mobile/Selection/WheelPicker.cs`
- `src/AwA.Arc.Mobile/Selection/DateWheelPicker.cs`
- `src/AwA.Arc.Mobile/Selection/Picker.cs`
- `src/AwA.Arc.Mobile/_Shared/SelectionGlider.cs`
- NuGet 包：`AwAUI.Arc.Mobile`
