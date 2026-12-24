---
title: "颜色选择器 (ColorPicker)"
summary: "集成二维色板、色相/透明度滑轨、HEX/RGB/HSL/OKLCH 格式切换、WCAG 对比度实时读数与可保存色块。"
---

<Demo name="Interactive ColorPicker" />

## 何时使用

`ColorPicker` 在紧凑的 `304px` 面板中提供完整的视觉与数值取色体验：包含二维饱和度/明度色板、色相与可选透明度的频谱滑轨、支持四种格式（`HEX`、`RGB`、`HSL`、`OKLCH`）并带复制按钮的输入框、WCAG 2.1 对比度实时读数、Arc 预设色块、可排序删除的已保存色块以及 OKLCH 数值条。适用于用户需要精细调色、输入设计令牌或核验可读性的场景，而非从少数固定项中二选一。

- **主题与设计令牌编辑器**：设计师与开发者在微调表面色、边框色与半透明叠加色时，可直接读取并核对感知亮度（`L`）、彩度（`C`）与色相角（`H`）。
- **多租户品牌配置后台**：租户管理员为账单、登录页与门户设置品牌主色，并可直接从设计规范粘贴 CSS 颜色值。
- **文本可读性与对比度校验**：内容或界面编辑器通过内置的浅/深色背景切换按钮或自定义 `ContrastBackground`，实时验证颜色是否满足 `AAA`、`AA`、`AA large` 或 `Fails`。
- **可复用的团队配色板**：运营或图表工具允许团队保存最多 `MaxSwatches`（默认 `7`）个常用色块，最新保存排在最前，并支持键盘重排与删除。

## 何时不用

- **仅在少数固定选项中选择**：若只需在“浅色/深色”或有限几种状态色之间切换，请改用[分段控制器](/arc/segmented-control)或[单选组](/arc/radio-group)。
- **用于列表筛选或分类的预设标签**：若颜色仅代表标签过滤项，请使用[标签组](/arc/chip-group)。
- **只需粘贴纯文本色值、无需可视化调节**：请使用[输入框](/arc/input)，避免引入多余的色板界面。
- **单个数值通道或日期输入**：单独调整透明度或百分比请使用[滑块](/arc/slider)，选择日期请使用[日期选择器](/arc/date-picker)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<ColorPicker Label="Accent"
             Color="@_accent.Value"
             ColorChanged="@(c => _accent.Value = c)"
             AllowSaveSwatches="true" />

@code {
    readonly State<Color> _accent = new(Color.Parse("#2F6BFF"));
}
```

### C# 用法

```csharp
using AwA.Arc;
using UiColor = AwAUI.Color;

var picker = new ColorPicker
{
    Label = "Accent",
    DefaultColor = UiColor.Parse("#2F6BFF"),
    DefaultFormat = ColorPickerFormat.Oklch,
    AllowSaveSwatches = true,
    ContrastBackground = UiColor.Parse("#0F172A"),
    AgainstBackgroundText = "on Slate 900",
    ColorChanged = color => ApplyAccent(color),
};
```

### 结构

1. **实时预览头部**（`data-slot="arc-color-header"`）：`32px` 圆形色样（半透明时叠加 `5px` 棋盘格底纹），右侧展示可选的 `Label` 与实时大写 CSS 十六进制色值（`#RRGGBB` 或 `#RRGGBBAA`）。
2. **二维饱和度/明度色板**（`data-slot="arc-color-pad"`）：高 `164px`、圆角 `16px` 的采样区，水平方向为饱和度、垂直方向为明度，十字准星手柄通过弹簧跟随指针并支持边缘橡皮筋拉伸。
3. **色相与透明度滑轨**（`data-slot="arc-color-hue"`、`data-slot="arc-color-alpha"`）：高 `14px` 的滑轨置于 `22px` 命中区内；透明度滑轨带棋盘格底纹，可通过 `ShowAlpha="false"` 隐藏。
4. **格式切换、色值输入与复制按钮**（`data-slot="arc-color-field"`）：高 `40px` 的输入行，左侧按钮在 `HEX`、`RGB`、`HSL`、`OKLCH` 间循环切换；输入框支持宽松解析与校验提示（`InvalidColorText`）；右侧提供“复制 → 对勾”反馈按钮（`ShowCopyButton`）。
5. **WCAG 2.1 对比度行**（`data-slot="arc-color-contrast"`）：展示 `36 × 28px` 样本色块、对比度比值（`1..21`）、等级胶囊（`AAA`、`AA`、`AA large`、`Fails`）及 `AgainstBackgroundText`。当 `ContrastBackground` 为 `null` 时，右侧附带浅/深背景切换按钮。
6. **预设色块与已保存色块行**（`data-slot="arc-color-swatches"`、`data-slot="arc-color-saved-row"`）：默认提供 8 个 Arc 强调色预设（可通过 `Swatches` 替换）；开启 `AllowSaveSwatches` 或提供 `SavedSwatches` 后，显示虚线 `+` 保存按钮与可重排的已保存色块行。
7. **OKLCH 数值条**（`data-slot="arc-color-oklch"`）：由 `ShowOklchInfo` 控制，实时展示感知明度 `L`、彩度 `C` 与色相角 `H°`。

### 格式与宽松解析

`ColorPicker` 通过 `ColorPickerFormat`（`Format` / `DefaultFormat` / `FormatChanged`）支持四种 CSS 颜色表示法。点击格式切换按钮可在不改变当前颜色的前提下切换格式；代码侧可通过 `HexValue` 与 `FormattedValue` 读取格式化结果：

| 格式 | 示例输出 | 说明 |
| --- | --- | --- |
| `Hex` | `#2F6BFF` | 默认 CSS 十六进制顺序；含透明度时追加两位（`#2F6BFF80`）。 |
| `Rgb` | `rgb(47 107 255)` | 空格分隔通道；透明度小于 1 时追加 `/ 50%`。 |
| `Hsl` | `hsl(223 100% 59%)` | 色相采用角度，饱和度与亮度采用百分比。 |
| `Oklch` | `oklch(56.2% 0.214 263.5)` | 感知明度、彩度与色相角。 |

在输入框中键入合法颜色时预览会实时同步；按下 `Enter` 或失焦提交非法字符串时，将显示 `InvalidColorText`（带有 `role="alert"`）；按下 `Escape` 可放弃未提交草稿并恢复为上一个有效颜色。

### 已保存色块

设置 `AllowSaveSwatches="true"`（或绑定 `SavedSwatches` 与 `SavedSwatchesChanged`）即可启用虚线 `+` 按钮保存当前颜色。已保存列表按最新在前排列，最多保留 `MaxSwatches`（默认 `7`）项，并通过 `ColorSwatch.Create(color)` 为每个色块保留稳定的 `Id`。在聚焦的已保存色块上可使用 `Alt + ArrowLeft` / `Alt + ArrowRight` 调整顺序，或使用 `Delete` / `Backspace` 删除。

### WCAG 对比度读数

当 `ShowContrast` 为 `true` 时，`ColorPicker` 会将当前颜色（含 Alpha 通道）合成到 `_effectiveContrastBg`（你指定的 `ContrastBackground`，或内置浅/深背景开关）之上，计算 `ContrastRatio` 与 `ContrastGrade`：

- `≥ 7.0`：**`AAA`**（适用于任意字号正文）
- `≥ 4.5`：**`AA`**（适用于常规正文）
- `≥ 3.0`：**`AA large`**（仅适用于大号文本与界面图形）
- `< 3.0`：**`Fails`**（不应直接用作文本色）

## 示例

### 实时主题强调色工作室

拖动二维色板或色相滑轨，直接将选中颜色应用为整个图库的实时 OKLCH 强调色种子。

<Demo name="Live theme accent studio" />

### 自定义编辑色板与深色对比度

传入精选的 `Swatches` 列表并指定深色 `ContrastBackground`，以验证深色表面令牌的 `AAA`/`AA` 可读性。

<Demo name="Custom editorial palette & dark contrast" />

### 最佳实践

- **拖拽时对服务端持久化做防抖或延后保存**：指针在色板或滑轨上移动时会持续触发 `ColorChanged`，建议绑定在确认按钮上提交，或对网络请求做防抖处理。
- **为 `ContrastBackground` 传入真实底色**：对比度等级只针对其测量的背景有效；颜色用于深色卡片或带底色的横幅时，请显式传入对应背景色。
- **CSS 序列化优先读取 `HexValue`**：`HexValue` 始终输出标准 CSS 顺序（`#RRGGBB` / `#RRGGBBAA`），便于直接写入 CSS 变量与设计令牌系统。

## 动效

- **二维色板与滑轨弹簧**：点击、键盘步进或外部更改 `Color` 时，准星与滑轨手柄通过 `ColorPickerTokens.ThumbSpring`（`0.26s`，回弹 `0.22`）平滑过渡；拖拽期间切换为零回弹的 `DragSpring`（`0.10s`）使手柄紧贴指针，滑出边界时呈现 `10px` `RubberBand` 阻尼拉伸；键盘撞击边界时触发 `KickSpring`（`0.32s`，回弹 `0.28`）。
- **动效等级响应**：遵循 `ArcThemeManager.MotionLevel` 及实例级 `MotionLevelOverride`（`Full`、`Reduced`、`Off`）。在 `Reduced` 或 `Off` 模式下，手柄跳过弹簧过冲直接落位。
- **零逐帧 DOM 重建**：连续视觉表面均通过保留式 `DrawingSurface` 在 `UIClock.ScheduleFrame` 上重绘，弹簧收敛或组件卸载后自动停止所有帧调度。

## 无障碍与键盘

- **ARIA 语义与读数**：二维色板、色相轨与透明度轨均声明 `role="slider"` 与 `TabIndex="0"`；二维色板实时更新 `aria-valuetext`（`"Saturation X%, brightness Y%"`），色相（`0–360`）与透明度（`0–100`）暴露 `aria-valuemin`、`aria-valuemax` 和 `aria-valuenow`。校验提示使用 `role="alert"`，预览头部与对比度行使用 `role="img"` 提供完整文本摘要，色块行使用 `role="group"`。

| 按键 | 焦点位置 | 操作 |
| --- | --- | --- |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 二维色板 | 以 `1%` 步长调整饱和度与明度（按住 `Shift` 为 `10%`）。 |
| `PageUp` / `PageDown` | 二维色板 | 以 `10%` 步长调整饱和度。 |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 色相或透明度滑轨 | 色相步进 `1°`（`Shift` 或 `PageUp`/`PageDown` 为 `10°`），透明度步进 `1%`（`Shift` 为 `10%`）。 |
| `Home` / `End` | 色相或透明度滑轨 | 跳至最小值（`0°` / `0%`）或最大值（`359.9°` / `100%`）。 |
| `Enter` / `Escape` | 色值输入框 | `Enter` 提交输入颜色（非法时显示 `InvalidColorText`）；`Escape` 放弃草稿。 |
| `Alt + ArrowLeft` / `Alt + ArrowRight` | 已保存色块 | 将聚焦的已保存色块向左或向右移动一位。 |
| `Delete` / `Backspace` | 已保存色块 | 移除聚焦的已保存色块。 |

## 响应式与性能说明

- **保留式绘制管线**：实时预览头部、二维色板、色相轨、透明度轨与 WCAG 对比度行均在保留式 `DrawingSurface` 上配合缓存渐变与预整形文本布局渲染，在 60/120Hz 拖拽期间实现零逐帧 DOM 重建，并在稳定后保持零空转计时器。

## API 参考

`ColorPicker` 的公共属性、回调及只读检测属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Color` | `Color?` | `null` | 受控选中颜色；留空 (`null`) 时进入非受控模式。 |
| `DefaultColor` | `Color?` | `Arc Blue` | 非受控模式下的初始颜色。 |
| `ColorChanged` | `Action<Color>?` | `null` | 选中颜色发生变化时触发的回调。 |
| `Format` | `ColorPickerFormat?` | `null` | 受控色值输入框格式（`Hex`、`Rgb`、`Hsl`、`Oklch`）。 |
| `DefaultFormat` | `ColorPickerFormat` | `ColorPickerFormat.Hex` | 非受控模式下的初始输入格式。 |
| `FormatChanged` | `Action<ColorPickerFormat>?` | `null` | 当前显示格式切换时触发的回调。 |
| `Label` | `string?` | `null` | 头部实时十六进制读数上方显示的可选标签。 |
| `ShowAlpha` | `bool` | `true` | 是否显示带棋盘格底纹的透明度滑轨。 |
| `ShowContrast` | `bool` | `true` | 是否显示实时 WCAG 2.1 对比度色样、比值与等级胶囊。 |
| `ContrastBackground` | `Color?` | `null` | 用于计算 WCAG 对比度的显式背景色；为 `null` 时提供浅/深背景切换按钮。 |
| `AgainstBackgroundText` | `string` | `"against background"` | 显示在 WCAG 对比度比值旁的辅助说明文案。 |
| `ShowCopyButton` | `bool` | `true` | 是否在色值输入框旁显示“复制 → 对勾”按钮。 |
| `OnCopy` | `Action<string>?` | `null` | 用户点击复制按钮时携带格式化颜色文本触发的回调。 |
| `ShowOklchInfo` | `bool` | `true` | 是否显示底部的实时 OKLCH（`L`、`C`、`H`）数值条。 |
| `InvalidColorText` | `string` | `"Enter a hex, RGB, HSL, or OKLCH color"` | 提交无效颜色字符串时显示的校验错误提示。 |
| `Swatches` | `IReadOnlyList<Color>?` | `8 个 Arc 强调色` | 带选中指示环的预设色块列表。 |
| `AllowSaveSwatches` | `bool` | `false` | 启用虚线 `+` 保存色块按钮及可重排/删除的已保存色块行。 |
| `SavedSwatches` | `IReadOnlyList<ColorSwatch>?` | `null` | 受控的已保存色块列表（最新在前）。 |
| `SavedSwatchesChanged` | `Action<IReadOnlyList<ColorSwatch>>?` | `null` | 已保存色块新增、重排或移除时触发的回调。 |
| `MaxSwatches` | `int` | `7` | 最多保留的已保存色块数量（最新在前）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 覆盖全局动效等级（`Full`、`Reduced`、`Off`）。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 合并到根容器上的附加 HTML/ARIA 属性。 |
| `HexValue` | `string` | 只读 | 当前颜色的大写 CSS 十六进制表示（`#RRGGBB` 或 `#RRGGBBAA`）。 |
| `FormattedValue` | `string` | 只读 | 当前颜色按激活的 `ColorPickerFormat` 格式化后的字符串。 |
| `ContrastRatio` | `double` | 只读 | 当前颜色相对有效对比背景的 WCAG 2.1 对比度比值（`1..21`）。 |
| `ContrastGrade` | `string` | 只读 | `ContrastRatio` 对应的 WCAG 等级（`"AAA"`、`"AA"`、`"AA large"` 或 `"Fails"`）。 |
| `IsInputInvalid` | `bool` | 只读 | 指示当前色值输入框是否处于无效草稿错误状态。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果、边缘橡皮筋拉伸与平滑过渡。 |
| `Reduced` | `1` | 减弱动效：取消手柄弹簧过冲并直接落位，保留短促淡入淡出。 |
| `Off` | `2` | 关闭动效：所有状态与视觉变更立即完成。 |

### `ColorPickerFormat` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Hex` | `0` | CSS 十六进制格式（`#RRGGBB`，半透明时为 `#RRGGBBAA`）。 |
| `Rgb` | `1` | 空格分隔的 CSS RGB 格式（`rgb(47 107 255 / 80%)`）。 |
| `Hsl` | `2` | CSS HSL 格式（`hsl(223 100% 59%)`）。 |
| `Oklch` | `3` | 感知均匀的 CSS OKLCH 格式（`oklch(56.2% 0.214 263.5)`）。 |

### `ColorSwatch` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 通过 `ColorSwatch.Create` 生成的稳定唯一标识，重排色块时保持不变。 |
| `Color` | `Color` | `—` | 已保存色块槽位中存储的 `AwAUI.Color` 值。 |

## 相关组件

- [日历](/arc/calendar)：带月份导航、今日高亮与强调色选中胶囊的交互式月视图网格。
- [日期选择器](/arc/date-picker)：带格式化触发按钮的浮动 `Calendar` 弹层字段。
- [日期范围选择器](/arc/date-range-picker)：带预设、悬停预览及“应用/取消”草稿流程的双月范围选择器。
- [日期周期选择器](/arc/date-period-picker)：支持月、季度与财年切换的周期选择器，含预设与已结账期提示。
- [时间选择器](/arc/time-picker)：支持步长列表与多列时/分/秒布局的 12/24 小时制时间选择器。

## 源码

- `src/AwA.Arc.Primitives/Pickers/ColorPicker.cs`
- NuGet 包：`AwAUI.Arc`
