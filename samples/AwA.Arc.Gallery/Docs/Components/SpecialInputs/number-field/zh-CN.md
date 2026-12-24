---
title: "数字输入框"
summary: "带 +/- 步进按钮、单位后缀、百分比/比率模式、快捷预设标签及上下限钳制的有界数字输入框。"
---

<Demo name="Playground" />

## 何时使用

`NumberField` 是两侧带有减号和加号步进按钮的有界数字输入框。它适合用户需要设定精确数值并频繁按固定步长微调的表单与设置项，例如团队席位数、购物车行项目数量、重试次数、超时秒数或单价。组件在步进和失焦/回车提交时都会强制执行 `Min`、`Max`、`AllowZero` 与 `AllowNegative` 约束，并在越界点击或按键时触发边界抖动反馈。

- **管理后台中的席位与配额设置**：限制团队席位在 `Min="1"` 到 `Max="10"` 之间，配合 +/- 按钮与 `Home`/`End` 快捷键快速调整。
- **商品数量与小数单价编辑**：配合 `Step="0.5"`、`Format="0.00"` 与 `Precision`/`RoundingMode`，精确控制步进和显示小数位。
- **百分比、比率与告警阈值**：通过 `Mode="NumberFieldMode.Percentage"`（`25` 显示为 `25 %`）或 `Mode="NumberFieldMode.Ratio"`（存储 `0.25` 显示为 `25 %`）搭配 `Presets` 快捷预设芯片一键切换常用阈值。
- **紧凑表格或端口/IP 段输入**：设置 `ShowSteppers="false"` 隐藏 +/- 按钮，同时保留数字校验、范围钳制与方向键步进能力。

## 何时不用

- **看重区间相对位置而非精确数值**：请使用 [滑块](/arc/slider)，让用户沿着轨道直观拖动定位。
- **需要货币符号、千分位与最小单位输出的金额**：请使用 [金额输入框](/arc/money-input)，它原生支持 ISO 4217 精度与 `long? MinorUnits`。
- **在紧凑属性面板中拖拽调节**：请使用 [拖动数值](/arc/scrub-input)，用户可直接拖拽标签并输入算术表达式。
- **邮政编码、订单号或验证码等数字字符串**：标识符请使用 [文本输入框](/arc/input)，一次性验证码请使用 [验证码输入框](/arc/otp-input)。
- **在数量归零时折叠回“添加”按钮的加购组件**：请使用 [数量变形步进器](/arc/quantity-morph)。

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

<NumberField DefaultValue="8" Min="0" Max="10" Step="1" />
```

### C# 组件写法

```csharp
using AwA.Arc;

var seats = new NumberField
{
    Value = _seats.Value,
    ValueChanged = v => _seats.Value = v,
    Min = 1,
    Max = 50,
    Step = 1,
    Unit = "seats",
    Presets = [1, 5, 10, 25],
};
```

### 结构

1. **减少步进按钮**：带减号图标的方形按钮（`data-slot="arc-number-decrement"`），设置 `ShowSteppers="false"` 时隐藏；到达 `Min` 后点击会触发边界抖动。
2. **数字编辑框**：居中对齐的等宽数字输入区（`data-slot="arc-number-input"`），输入有效数值时实时同步，并在按 `Enter` 或失焦时完成对齐与钳制。
3. **单位后缀**：位于输入区右侧的单位标识（`data-slot="arc-number-unit"`）；在 `Percentage` 与 `Ratio` 模式下若未设置 `Unit` 则默认显示 `"%"`。
4. **增加步进按钮**：带加号图标的方形按钮（`data-slot="arc-number-increment"`）；到达 `Max` 后点击会触发边界抖动。
5. **快捷预设行**：提供 `Presets` 时在外壳下方渲染一排可点击的预设数值标签（`data-slot="arc-number-presets"`）。

### 价格、小数精度与负数范围

通过 `Step` 自动推导步进精度（`Precision` 为 `null` 时按 `Step` 的小数位数四舍五入），也可显式设置 `Precision` 和 `Format` 固定小数格式。设置负数的 `Min` 并保持 `AllowNegative="true"` 即可支持温度或偏差值等负区间；设置 `AllowZero="false"` 则在步进时自动跳过 0。

<Demo name="Price & Negative range" />

### 尺寸与禁用状态

`Size` 可在 `ControlSize.Small`、`ControlSize.Medium` 与 `ControlSize.Large` 之间切换控件高度、内边距和步进按钮大小。`Disabled="true"` 会降低整体对比度并禁用输入、步进与预设点击。

<Demo name="Sizes & Disabled" />

### 组合与通用属性

所有 AwA.Arc 控件均支持通用组合钩子：`Class` 合并根节点样式类，`Rest` 透传未匹配属性（例如 `aria-label`），`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **边界抖动**：在 `ArcThemeManager.MotionLevel` 为 `ArcMotionLevel.Full` 时，越过 `Min` 或 `Max` 点击步进器外框或按方向键会触发持续 340 ms 的 `animate-arc-limit-shake` 抖动反馈。
- **动效等级**：当 `ArcThemeManager.MotionLevel` 为 `Reduced` 或 `Off` 时，跳过抖动动画并直接将数值钳制在边界内。

## 无障碍与键盘

- **ARIA 属性**：在数字输入框上自动设置 `aria-valuenow`、`aria-valuemin`（当存在 `Min` 或非负下限时）及 `aria-valuemax`（当设置 `Max` 时），并为减少/增加按钮分别设置 `aria-label="Decrease value"` 与 `aria-label="Increase value"`。
- **可访问名称**：若控件旁没有可见标签，请配合 `Field` / `FormItem` 使用，或通过 `Rest` 提供 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `ArrowDown` | 按 `+Step` 或 `-Step` 步进（`AllowZero` 为 `false` 时自动跳过 `0`）。 |
| `PageUp` / `PageDown` | 按 `+10 × Step` 或 `-10 × Step` 大步进。 |
| `Home` | 存在有效下限时跳转到最小值。 |
| `End` | 存在 `Max` 上限时跳转到最大值。 |
| `Enter` | 提交当前草稿并执行精度对齐与范围钳制。 |
| `Tab` / `Shift+Tab` | 在步进按钮、数字输入区与预设芯片之间切换焦点。 |

## API 参考

`NumberField` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | 为 `false` 时禁止或钳制负数。 |
| `AllowZero` | `bool` | `true` | 为 `false` 时禁止提交 `0`，步进时自动跳过 `0`。 |
| `DefaultValue` | `double` | `0` | 非受控模式下的初始数值。 |
| `Disabled` | `bool` | `false` | 禁用用户交互并呈现禁用态视觉样式。 |
| `Format` | `string?` | `null` | 标准数字格式字符串（如 `'0.00'`）。 |
| `Max` | `double?` | `null` | 控件接受的包含性最大值。 |
| `Min` | `double?` | `null` | 控件接受的包含性最小值。 |
| `Mode` | `NumberFieldMode` | `NumberFieldMode.Number` | 数值解释模式：普通数字、百分比或小数比率。 |
| `Precision` | `int?` | `null` | 显式小数舍入与显示精度（`null` 时遵循步长精度与常规格式）。 |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | 设置 `Precision` 或步进时使用的舍入模式。 |
| `ShowSteppers` | `bool` | `true` | 为 `false` 时隐藏 +/- 步进按钮，但保留键盘步进与范围钳制。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件尺寸与间距比例（`Small`、`Medium`、`Large`）。 |
| `Step` | `double` | `1` | 按钮和方向键的步进增量。 |
| `Unit` | `string?` | `null` | 显示在输入框内部的可选单位后缀（百分比/比率模式下默认 `"%"`）。 |
| `Value` | `double?` | `null` | 受控数值。 |
| `Presets` | `IReadOnlyList<double>?` | `null` | 渲染在输入框下方的快捷数值预设按钮。 |
| `ValueChanged` | `Action<double>?` | `null` | 步进、点击预设或提交有效输入时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸高度（`--arc-control-sm`）与 13 px 字号。 |
| `Medium` | `1` | 默认尺寸高度（`--arc-control-md`）与 14 px 字号。 |
| `Large` | `2` | 较大尺寸高度（`--arc-control-lg`）与 15 px 字号。 |

### `NumberFieldMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Number` | `0` | 普通数值模式，可搭配可选单位后缀。 |
| `Percentage` | `1` | 百分点模式（如数值 `25` 显示为 `25 %`）。 |
| `Ratio` | `2` | 小数比率模式（如存储 `0.25` 显示为 `25 %`；输入 `50` 存为 `0.5`）。 |

## 相关组件

- [数量变形步进器](/arc/quantity-morph)：由“添加”按钮展开而成的数量步进器，触底折叠回按钮并支持超限抖动。
- [拖动数值](/arc/scrub-input)：Figma 风格的标签拖拽数字输入器，支持算术表达式求值与单位循环。
- [金额输入框](/arc/money-input)：带可搜索货币选择器、快捷加值标签与范围校验的 ISO 4217 货币输入器。
- [滑块](/arc/slider)：沿轨道拖拽选择区间相对位置的滑动控件。
- [文本输入框](/arc/input)：适用于标识符与非数字文本的单行输入控件。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/NumberField.cs`
- NuGet 包：`AwAUI.Arc`
