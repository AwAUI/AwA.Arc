---
title: "拖动数值"
summary: "Figma 风格的属性检查器数字输入框，支持拖拽标签调参、Shift/Alt 步长倍率、双击复位、算术表达式求值与单位循环切换。"
---

<Demo name="Interactive Transform Inspector" />

## 何时使用

`ScrubInput` 是专为设计器、画布编辑器和属性检视面板打造的紧凑数字字段，其 `Label` 同时充当横向拖动手柄（`cursor-ew-resize`）。用户按住标签左右拖拽即可实时微调数值（按住 `Shift` 为 `×10` 粗调、按住 `Alt` 为 `×0.1` 精调），双击标签恢复 `ResetValue`，也可点击输入区直接键入数值或 `320/2`、`(100-24)/2` 等算术表达式。

- **画布与组件布局检查器**：调节 `X`、`Y`、`W`、`H`、圆角以及旋转角度（设置 `Minimum="0"`、`Maximum="360"` 与 `IsWrapping="true"`），通过 `ValueChanged` 驱动实时预览，通过 `OnCommit` 记录落定状态。
- **支持单位切换的样式属性**：传入 `Units`（如 `["px", "%", "rem"]`），点击单位后缀即可循环切换，或在输入框内键入 `50%` 自动同步切换单位。
- **阈值、百分比与比率设置**：配合 `Mode`（`NumberFieldMode.Percentage` 或 `NumberFieldMode.Ratio`）、`Presets` 快捷预设标签及 `AllowZero` / `AllowNegative` 约束灵活配置参数。
- **主题与设计令牌编辑器**：利用 `ValueChanged` 实时刷新预览画面，将开销较大的持久化保存绑定到 `OnCommit`。

## 何时不用

- **需要明确 +/- 按钮的表单数量**：购物车数量、团队席位或结账表单请使用 [数字输入框](/arc/number-field)。
- **更关注区间相对位置而非精确数字**：请使用 [滑块](/arc/slider) 直观展示完整取值范围。
- **带有货币代码与最小单位要求的金额**：请使用 [金额输入框](/arc/money-input)。
- **成百上千行的数值表格**：请使用 [数据表格](/arc/data-grid) 或 [电子表格](/arc/spreadsheet)，而非逐个放置属性框。
- **无数值含义的自由文本**：标识符、名称或 URL 请使用 [文本输入框](/arc/input)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式写法

```xml
@using AwA.Arc

<ScrubInput Label="W"
            Value="@_width.Value"
            ValueChanged="v => _width.Value = v"
            Minimum="40"
            Maximum="360"
            Unit="px"
            ResetValue="180" />

@code {
    readonly State<double> _width = new(180);
}
```

### C# 组件写法

```csharp
using AwA.Arc;

var padding = new ScrubInput
{
    Label = "Pad",
    DefaultValue = 24,
    Minimum = 0,
    Maximum = 200,
    Step = 1,
    PixelsPerStep = 4,
    Units = ["px", "%", "rem"],
    DefaultUnit = "px",
    ResetValue = 16,
    OnCommit = (val, source) => Console.WriteLine($"已提交 {val}（来源：{source}）"),
};
```

### 结构

1. **拖拽手柄标签**（`data-slot="arc-scrub-handle"`）：开启指针捕获与 `cursor-ew-resize` 光标的按钮。横向每拖动 `PixelsPerStep` 像素步进一次；400 ms 内双击则复位至 `ResetValue` 并触发 `OnCommit(..., ScrubInputChangeSource.Reset)`。
2. **倍率徽章**（`data-slot="arc-scrub-modifier"`）：拖拽期间按住 `Shift` 或 `Alt` 时，在输入框上方悬浮显示 `"×10"` 或 `"×0.1"` 提示胶囊。
3. **数值与表达式编辑器**（`data-slot="arc-scrub-input-control"`）：右对齐的等宽数字框，在按 `Enter` 或失焦时调用 `ScrubExpression.Evaluate` 解析表达式。
4. **单位后缀 / 切换按钮**（`data-slot="arc-scrub-unit"`）：单一单位时显示为静态文本；配置多个 `Units` 时变为可点击循环切换的按钮。
5. **快捷预设标签**（`data-slot="arc-scrub-presets"`）：配置 `Presets` 时在外壳下方渲染一行可点击的常用数值胶囊。

### 算术表达式与单位循环

`ScrubExpression.Evaluate` 支持 `+`、`-`、`*`、`/`、括号 `(...)`、`×`/`x`/`÷`/`−`、小数逗号（如 `1,5em`）以及单位后缀（含 `deg` 与 `°` 别名）。输入未知单位、非法表达式或除以零时，控件会保留旧值并触发持续 900 ms 的红色边框与抖动（`data-invalid="true"`）。拖拽过程中 `ValueChanged` 实时触发，而 `OnCommit` 仅在拖动结束（移动 `>= 3 px`）、表达式提交、方向键步进或双击复位时触发。

<Demo name="Cycling units & commit telemetry" />

### 尺寸与禁用状态

`Size` 支持紧凑型 `ControlSize.Small`（`32 px` 高度、`text-xs`）与默认 `ControlSize.Medium`（`38 px` 高度、`13 px` 字号）。设置 `Disabled="true"` 会使外壳呈半透明禁用态并屏蔽拖拽、键入与单位切换。

<Demo name="Sizes & disabled state" />

### 组合与通用属性

所有 AwA.Arc 控件均支持通用组合钩子：`Class` 合并外框样式类，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **无效输入抖动**：表达式解析失败或违反 `AllowZero` / `AllowNegative` 约束时，添加 `border-danger animate-arc-limit-shake` 并在 900 ms 后自动恢复。
- **拖拽高亮环**：拖拽手柄期间外框显示 `border-accent ring-2 ring-focus-ring` 并将标签文字高亮为主题强调色。
- **动效等级响应**：边框过渡与抖动关键帧遵循 `ArcThemeManager.MotionLevel`。

## 无障碍与键盘

- **ARIA 属性**：拖拽手柄按钮标注 `aria-label="{Label} drag handle"`，数字输入区标注 `aria-label="{Label}"`，多单位切换按钮标注 `aria-label="Switch unit"`。
- **键盘步进倍率**：除指针拖拽外，在输入框内按 `ArrowUp`/`ArrowDown` 同样支持 `Shift`（`×10`）与 `Alt`（`×0.1`）倍率缩放。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `ArrowDown` | 按 `+Step` 或 `-Step` 步进数值，并触发 `OnCommit(..., Key)`。 |
| `Shift` + `ArrowUp` / `ArrowDown` | 按 `10 × Step` 粗调步进。 |
| `Alt` + `ArrowUp` / `ArrowDown` | 按 `0.1 × Step` 精调步进。 |
| `Enter` | 解析并提交输入的数值或算术表达式（`OnCommit(..., Type)`）。 |
| `Escape` | 放弃未提交的文本草稿并恢复当前格式化数值。 |
| `Tab` / `Shift+Tab` | 在拖拽手柄、数字输入框、多单位按钮及预设标签之间移动焦点。 |

## API 参考

`ScrubInput` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | 为 `false` 时禁止或钳制负数。 |
| `AllowZero` | `bool` | `true` | 为 `false` 时禁止 `0` 值并在拖动或步进时自动跳过 `0`。 |
| `DefaultUnit` | `string` | `""` | 非受控模式下的初始单位后缀。 |
| `DefaultValue` | `double` | `0` | 非受控模式下的初始数值。 |
| `Disabled` | `bool` | `false` | 禁用拖拽、输入、步进与单位切换。 |
| `IsWrapping` | `bool` | `false` | 当上下限均有限时按 `[Minimum, Maximum]` 取模回绕（适合 `0..360°` 角度）。 |
| `Label` | `string` | `"X"` | 可拖拽的手柄标签（双击可复位至 `ResetValue`）。 |
| `Maximum` | `double` | `Infinity` | 数值上限。 |
| `Minimum` | `double` | `-Infinity` | 数值下限。 |
| `Mode` | `NumberFieldMode` | `NumberFieldMode.Number` | 数值模式：`Number`、`Percentage` 或 `Ratio`。 |
| `PixelsPerStep` | `double` | `4` | 横向拖动每步进一个 `Step` 所需的像素距离。 |
| `Precision` | `int?` | `null` | 可选显式小数舍入与显示精度。 |
| `ResetValue` | `double` | `0` | 双击手柄标签时恢复的默认数值。 |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | 数值舍入策略。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件尺寸预设（`Small` 或 `Medium`）。 |
| `Step` | `double` | `1` | 每次方向键或拖动步进的基础增量。 |
| `Unit` | `string?` | `null` | 受控单位后缀（如 `"px"`、`"%"`、`"°"`）。 |
| `Value` | `double?` | `null` | 受控数值。 |
| `Presets` | `IReadOnlyList<double>?` | `null` | 渲染在输入框下方的快捷数值预设按钮。 |
| `Units` | `IReadOnlyList<string>?` | `null` | 可循环切换的单位后缀列表（如 `["px", "%", "rem"]`）。 |
| `OnCommit` | `Action<double, ScrubInputChangeSource>?` | `null` | 拖动结束、表达式提交、按键步进或双击复位时触发的回调。 |
| `UnitChanged` | `Action<string>?` | `null` | 单位变更时触发的回调。 |
| `ValueChanged` | `Action<double>?` | `null` | 数值每次变化（含拖动实时帧）时触发的回调。 |
| `Class` | `string?` | `null` | 合并到外层容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑型 32 px 检查器行高与 `text-xs` 字体。 |
| `Medium` | `1` | 默认 38 px 检查器行高与 `13 px` 字体。 |
| `Large` | `2` | 在 `ScrubInput` 中使用默认 38 px 检查器行高。 |

### `NumberFieldMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Number` | `0` | 普通数值模式，可搭配可选单位后缀。 |
| `Percentage` | `1` | 百分点模式（如数值 `25` 显示为 `25 %`）。 |
| `Ratio` | `2` | 小数比率模式（如存储 `0.25` 显示为 `25 %`；输入 `50` 存为 `0.5`）。 |

### `ScrubInputChangeSource` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Programmatic` | `0` | 通过点击预设标签或代码赋值更新。 |
| `Scrub` | `1` | 用户横向拖拽手柄标签（移动距离 `>= 3 px`）。 |
| `Type` | `2` | 用户通过 `Enter` 或失焦提交输入的数字或表达式。 |
| `Key` | `3` | 用户使用 `ArrowUp` 或 `ArrowDown` 步进。 |
| `Reset` | `4` | 用户双击手柄标签恢复为 `ResetValue`。 |

## 相关组件

- [数字输入框](/arc/number-field)：带 +/- 步进按钮、上下限钳制与键盘方向键步进的数字框。
- [滑块](/arc/slider)：沿可视化轨道调节有界区间数值的滑块控件。
- [数量变形步进器](/arc/quantity-morph)：由“添加”按钮展开而成的数量步进器，触底折叠回按钮并支持超限抖动。
- [金额输入框](/arc/money-input)：带可搜索货币选择器、快捷加值标签与范围校验的 ISO 4217 货币输入器。
- [数据表格](/arc/data-grid)：适合展示大批量数值行与列的虚拟化表格控件。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/ScrubInput.cs`
- NuGet 包：`AwAUI.Arc`
