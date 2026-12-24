---
title: "计费价格"
summary: "带数字滚动、原价划线与计费周期原地切换的价格展示组件。"
---

<Demo name="Pricing cards with BillingToggle" />

## 何时使用

`BillingPrice` 用于展示订阅或按量单价，并在计费周期、币种或席位数量变化时提供平滑的视觉反馈。它内部通过 `AnimatedCounter` 滚动金额数字，在有折扣时展示带删除线的 `WasAmount` 原价，并使用 `ArcBlurSwap` 原地切换 `Period` 周期文案，避免定价卡片在切换时发生版面跳动。

- **定价对比卡片**：与 [计费切换](/arc/billing-toggle) 搭配使用，在 Starter、Pro 与 Team 等套餐卡片中同步滚动月付/年付价格并显示折前原价。
- **席位与用量估算器**：当用户拖动 [滑块](/arc/slider) 或修改 [数字输入框](/arc/number-field) 中的席位数量时，动态更新 `Amount` 金额。
- **多币种商店展示**：支持自定义 `Currency` 前缀（`$`、`€`、`£`、`¥`）以及通过 `Decimals` 显示小数分位，同时利用 `tabular-nums` 保持跨行数字对齐。
- **结账与升级摘要**：将原价传入 `WasAmount`、折后价传入 `Amount`，清晰呈现当前优惠幅度。

## 何时不用

- **无价格语义的普通统计数值**：展示数量、延迟或营收总额而非带周期后缀的单价时，请使用 [动画计数器](/arc/animated-counter) 或 [指标卡片](/arc/metric-card)。
- **需要用户交互切换计费周期**：周期选择请使用 [计费切换](/arc/billing-toggle)；`BillingPrice` 是纯展示型配套组件，不接收用户输入。
- **需要用户直接编辑金额**：请使用 [金额输入框](/arc/money-input)。

## 用法

安装 `AwAUI.Arc`，并确保在应用启动时注册 Arc 主题令牌与控件：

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

<div class="flex flex-col items-start gap-4">
    <BillingToggle Period="@_period.Value"
                   PeriodChanged="p => _period.Value = p"
                   SavingsBadge="Save 20%" />
    <BillingPrice Amount="@(_period.Value == BillingPeriod.Annual ? 19m : 24m)"
                  WasAmount="@(_period.Value == BillingPeriod.Annual ? 24m : null)"
                  Currency="$"
                  Period="@(_period.Value == BillingPeriod.Annual ? "per seat / mo, billed annually" : "per seat / month")" />
</div>

@code {
    readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var isAnnual = period == BillingPeriod.Annual;

new BillingPrice
{
    Amount = isAnnual ? 19m : 24m,
    WasAmount = isAnnual ? 24m : null,
    Currency = "$",
    Decimals = 0,
    Period = isAnnual ? "per seat / mo, billed annually" : "per seat / month",
    Size = ControlSize.Medium,
};
```

## 示例

### 尺寸、币种与小数位数

支持 `Small`、`Medium`、`Large` 三种字号规格、自定义货币前缀，以及通过 `Decimals` 控制小数位数。

<Demo name="Sizes, currencies & decimals" />

## 结构与状态

### 结构

1. **原价（`WasAmount`）**：仅当 `WasAmount` 严格大于 `Amount` 时，在当前价格左侧以删除线和弱化文字色（`line-through tabular-nums text-muted`）显示。
2. **当前金额（`Amount` + `Currency`）**：通过 `AnimatedCounter` 渲染，启用 `tabular-nums` 等宽数字对齐与 `en-US` 格式化（`N{Decimals}`）。
3. **计费周期（`Period`）**：可选的后缀说明文字，包裹在 `ArcBlurSwap`（`ArcSwapMode.BlurSwap`）中，文案变更时原地平滑过渡。

### 变体与尺寸

- **`ControlSize.Small`**：`text-2xl` 金额搭配 `text-xs` 周期与原价，适合紧凑卡片或摘要行。
- **`ControlSize.Medium`**（默认）：`text-4xl` 金额搭配 `text-sm` 周期与原价，适合常规套餐卡片。
- **`ControlSize.Large`**：`text-5xl` 金额搭配 `text-base` 周期与原价，适合主视觉定价区。

### 折扣与小数处理

- `WasAmount` 仅在 `WasAmount > Amount` 时渲染；设为 `null` 或小于等于 `Amount` 时会自动隐藏，不会影响周围元素布局。
- `Decimals` 会将负数钳制为 `0`，并统一格式化 `Amount` 与 `WasAmount`。

### 组合与通用属性

`BillingPrice` 支持 `Class`（合并至 `inline-flex flex-wrap items-baseline gap-2` 根容器）与 `Rest`（将未匹配属性透传到根 `Div` 元素）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-foreground`, `--arc-muted`, `--arc-surface`, `--arc-background`, `--arc-border`

## 动效

- **数字滚动**：`Amount` 变更时通过 `AnimatedCounter` 平滑滚动过渡，并在动画期间保持 `tabular-nums` 宽度稳定。
- **周期文字过渡**：`Period` 改变时触发 `ArcBlurSwap` 的 `BlurSwap` 模糊交叉淡入淡出，让 `"per seat / month"` 与 `"per seat / mo, billed annually"` 原地自然替换。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整数字滚动与模糊切换，**Reduced** 减弱空间位移，**Off** 立即跳变。

## 无障碍与键盘

- **自动合成 `aria-label`**：`BillingPrice` 会根据 `Currency`、`Amount`、折前价 `WasAmount`（如 `", was $24"`）与 `Period` 自动拼接完整的屏幕阅读器描述，并写入根元素的 `aria-label`。
- **非交互展示**：`BillingPrice` 为不可聚焦的展示组件（`select-none`），应搭配 [计费切换](/arc/billing-toggle) 或操作 [按钮](/arc/button) 供用户交互。
- **自定义播报**：若本地化文案或特殊计价规则需要自定义朗读文本，可通过 `Rest` 覆盖 `aria-label`。

## API 参考

`BillingPrice` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Amount` | `decimal` | `0` | 当前显示的金额数值。 |
| `Currency` | `string` | `"$"` | 金额前缀货币符号或代码。 |
| `Decimals` | `int` | `0` | 显示的小数位数（负数自动按 `0` 处理）。 |
| `Period` | `string?` | `null` | 价格后方的计费周期说明（如 `"per month"` 或 `"/ mo"`）。 |
| `Size` | `ControlSize` | `Medium` | 排版尺寸预设（`Small`、`Medium`、`Large`）。 |
| `WasAmount` | `decimal?` | `null` | 折前原价，仅在严格大于 `Amount` 时以删除线显示。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸（`text-2xl` 金额，`text-xs` 周期与原价）。 |
| `Medium` | `1` | 默认尺寸（`text-4xl` 金额，`text-sm` 周期与原价）。 |
| `Large` | `2` | 展示大号尺寸（`text-5xl` 金额，`text-base` 周期与原价）。 |

## 相关组件

- [计费切换](/arc/billing-toggle)：按月与按年计费周期切换器，附带内联节省徽标。
- [动画计数器](/arc/animated-counter)：内部用于价格数字平滑滚动的基础组件。
- [单选卡片](/arc/radio-cards)：带标题、描述、徽标与强调色选中边框的选项卡片。
- [分段控件](/arc/segmented-control)：带凸起滑块的紧凑模式切换器。
- [金额输入框](/arc/money-input)：供用户输入货币金额的可编辑控件。

## 源码

- `src/AwA.Arc.Primitives/Toggles/BillingPrice.cs`
- NuGet 包：`AwAUI.Arc`
