---
title: "动画计数器"
summary: "由弹簧驱动的里程表式滚轮数字与连续计数显示器，基于缓存等宽字形实现零重排动画。"
---

<Demo name="Directional odometer & spring counter" />

## 何时使用

`AnimatedCounter` 独立展示一个大号核心数值，并在数值更新时平滑过渡变化部分。在滚动滚轮模式（`UseRollingDigits = true`）下，只有发生变化的数位列会像机械里程表一样按方向转动，未变的数位保持静止，且位数变化时列宽平滑形变，不会造成周边布局抖动。

- **账单概览中的核心汇总数字**：SaaS 管理后台顶部的月度经常性收入（MRR）或活跃订阅总数。数字滚动能直观传达数据已刷新，同时不闪烁页面。
- **运维控制台中的实时遥测计数**：未闭环告警、队列积压任务或在线会话数，既可绑定 `Value` 更新，也可通过 `SetValue(double)` 高频推送且不触发组件重建。
- **首次进入视口时的计数揭示**：落地页或季度报告中的“128,400 teams”等关键统计，通过 `AnimateOnView` 或 `IsArmed` 错落从零滚动至目标值。
- **金融与结账页面的余额与金额**：钱包余额或购物车总价，固定 `Decimals` 可使小数位数与宽度始终对齐。
- **增长看板中的比率与百分比**：配合 `Decimals="2"` 与 `Suffix="%"` 紧邻总量指标展示转化率或留存率。

## 何时不用

- **需要完整卡片外框、涨跌徽章与迷你趋势图**：请使用[指标卡片](/arc/metric-card)。
- **变化的是文字或短语而非数字**：请使用[文本形变](/arc/text-morph)。
- **已自带主读数的图表旁**：[柱状图](/arc/bar-chart)和[分段条形图](/arc/split-bar)本身已绘制同步主标题读数，旁侧再放置计数器会重复信息。
- **数据表格的密集数值列**：请使用[表格](/arc/table)或[数据网格](/arc/data-grid)，同时为数十行启用滚动动画会分散视线。
- **需要用户输入或编辑数值**：请使用[数字输入框](/arc/number-field)或[金额输入框](/arc/money-input)；`AnimatedCounter` 为纯只读展示。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次主题令牌与基础控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <AnimatedCounter Label="月度经常性收入"
                     Value="@_value.Value"
                     Prefix="$"
                     UseRollingDigits="true"
                     Class="text-4xl font-bold tracking-tight" />
    <div class="flex flex-wrap items-center justify-center gap-2">
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v - 1_000))">-1,000</Button>
        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 125))">+125</Button>
        <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => _value.Value = 48_250)">Reset</Button>
    </div>
</div>

@code {
    readonly State<double> _value = new(48_250);
}
```

### C# 代码用法

```csharp
var counter = new AnimatedCounter
{
    Label = "转化率",
    Value = 3.42,
    Decimals = 2,
    Suffix = "%",
    Spring = ArcSpring.Smooth,
    Falloff = RollingDigitsFalloff.Linear,
    Class = "text-3xl font-semibold",
};
```

## 示例

### 账单核心指标三联组

同时滚动展示收入、活跃用户与转化率，等宽数字（tabular numerals）确保相邻 KPI 卡片在刷新时纹丝不动。

<Demo name="Billing headline trio" />

### 衰减曲线与最短路径滚轮

对比 `Linear`（`1 - d`）、`Eased` 与 `None`（硬裁切不淡出）三种滚轮透明度衰减曲线，以及开启 `IsShortestTurn` 后的最短路径循环转动与 `AnimateOnView` / `PlayReveal()` 错落揭示。

<Demo name="Falloff curves & shortest-turn wheels" />

### 紧凑单位、区域格式与自定义格式化器

在 `Compact`（K/M/B 缩写）、不同区域分隔符（`en-US` / `de-DE`）、负向差值以及自定义 `ValueFormatter` 委托之间切换。

<Demo name="Compact, locale & custom formatters" />

## 结构与状态

`AnimatedCounter` 基于保留式 `DrawingSurface` 与缓存的等宽 `TextLayout` 字形绘制滚轮与连续计数文本，整个动画周期内 `BuildCount` 保持恒定：

1. **标签**（`Label`）：数字上方可选标题，文案变化时带模糊交叉淡入效果，底部间距 8 px。
2. **数字主体**（`Value`）：采用等宽步进字形绘制的格式化数字；支持按数位垂直转动的方向性滚轮（`UseRollingDigits = true`）或解析式连续弹簧计数（`UseRollingDigits = false`）。
3. **前后缀**（`Prefix`、`Suffix`）：紧邻数字前后的静态符号或单位（如 `"$"`、`"€"`、`"%`、`"` ms"`），随位数增减平滑跟随位移。

### 格式化优先级与精度

`AnimatedCounter` 按以下固定优先级格式化数值：
1. `ValueFormatter`（非空时最高优先级）
2. `Compact`（通过 `ArcFormatting.Compact` 生成 `K`/`M`/`B` 缩写）
3. `Decimals`（受 `UseGrouping` 与 `CultureName` 控制）
4. `Format`（默认 `"N0"`，配合默认 `"en-US"` 区域格式）

展示比率或金额时建议显式固定 `Decimals`，保证每次更新后的小数位数与水平宽度稳定。

### 高频更新与揭示播放

- 高频实时遥测场景可直接调用 `SetValue(double)` 更新数值，避免触发父组件重新执行 `Build()`。
- 当用户正在拖动滑块或键入内容时，可设 `IsInstant = true` 让数字立即跳转而不拖尾。
- 设置 `AnimateOnView = true`，或配合 `IsArmed` / `PlayReveal()`，可在 `Full` 动效下触发从 0 到目标值的错落滚动揭示。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **数位滚轮**：按数位键控的滚动轮依数值变化方向（`Direction`）向上或向下转动；开启 `IsShortestTurn = true` 时则沿 0–9 最短圆弧路径转动。
- **宽度形变**：位数增减或千分位分隔符进出时（例如 `999 ↔ 1,000`），列宽通过 `ArcSpring.Morph` 平滑伸缩。
- **物理弹簧与补间**：可通过 `Spring` 选择内置 `ArcSpring` 预设，通过 `WheelSpringSpec` 传入自定义弹簧参数，或指定 `WheelTweenDuration` 与 `WheelTweenEasing` 定时缓动。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放滚轮与列宽形变动画；**Reduced** 与 **Off** 立即跳转至目标值。所有轨道稳定或组件卸载后 `UIClock` 自动停止。

## 无障碍与键盘

- `AnimatedCounter` 为纯只读展示组件，不参与键盘焦点流，也不响应按键。
- 根节点通过 `AccessibleName` 暴露 `aria-label`（若设置了 `Label`，则为 `"{Label}: {DisplayText}"`，否则为 `DisplayText`）。
- 内部滚轮画布设置 `aria-hidden="true"`，使屏幕阅读器朗读完整的格式化数值而非中间滚动字形；需要自动播报后台刷新时可通过 `Rest` 添加 `aria-live="polite"`。

## 响应式与性能说明

- **响应式**：`AnimatedCounter` 通过 `Class` 继承字号与排版样式，可自然嵌入各类弹性和网格 KPI 卡片，无需固定断点。
- **性能**：所有等宽数字字形均预缓存于 `TextLayout` 中并在保留式 `DrawingSurface` 上直接绘制；动画帧期间零 DOM 重建（`BuildCount` 保持不变）且无多余堆分配。

## API 参考

`AnimatedCounter` 的公开属性与方法：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnimateOnView` | `bool` | `false` | 在 `Full` 动效模式下，首次挂载时播放从 0 错落滚动至目标值的揭示动画。 |
| `Compact` | `bool` | `false` | 启用后使用 `ArcFormatting.Compact` 将大数值格式化为 `K`/`M`/`B`。 |
| `CultureName` | `string` | `"en-US"` | 控制千分位分隔符与小数点的区域性名称。 |
| `Decimals` | `int?` | `null` | 小数点后保留位数（负值视为 0）；设置后覆盖默认 `Format`。 |
| `Falloff` | `RollingDigitsFalloff` | `Linear` | 滚轮字形随距离衰减的透明度曲线（`Linear`、`Eased` 或 `None`）。 |
| `Format` | `string` | `"N0"` | 当 `Decimals` 为 null 且 `Compact` 为 false 时使用的标准 .NET 数字格式字符串。 |
| `GlyphPitch` | `double` | `1.0` | 滚轮上相邻字形之间的垂直间距（单位 `em`）。 |
| `IsArmed` | `bool` | `false` | 为 true 时将滚轮锁定在 0，置回 false 后触发从 0 滚动到目标值的揭示动画。 |
| `IsInstant` | `bool` | `false` | 为 true 时数值变化立即跳转而不播放动画（适合输入联动）。 |
| `IsShortestTurn` | `bool` | `false` | 使每个数位轮走最短路径（如 `9 → 2` 向前滚 `+3`），而非严格跟随整体增减方向。 |
| `Label` | `string?` | `null` | 显示在数字上方的可选无障碍标题（带模糊切换效果与 8 px 下边距）。 |
| `Prefix` | `string?` | `null` | 显示在数字前的文本（如 `"$"`、`"€"`）。 |
| `Spring` | `ArcSpring` | `Smooth` | 驱动滚轮转动与连续计数的弹簧预设。 |
| `Suffix` | `string?` | `null` | 显示在数字后的文本（如 `"%"`、`" USD"`、`" ms"`）。 |
| `UseGrouping` | `bool` | `true` | 通过 `Decimals` 或默认 `Format` 格式化时是否启用千分位分组。 |
| `UseRollingDigits` | `bool` | `true` | `true` 为按数位滚动的里程表滚轮模式；`false` 为连续弹簧插值计数模式。 |
| `Value` | `double` | `0` | 要展示的目标数值；变化时平滑滚动或插值过渡。 |
| `WheelSpringSpec` | `SpringSpec?` | `null` | 可选自定义 `SpringSpec`，在揭示动画之后覆盖 `Spring`。 |
| `WheelTweenDuration` | `TimeSpan?` | `null` | 可选定时补间时长，在揭示动画之后替代弹簧物理计算（`Reduced`/`Off` 仍立即跳转）。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 可选自定义格式化委托，优先级高于 `Compact`、`Decimals` 与 `Format`。 |
| `WheelTweenEasing` | `Func<double, double>?` | `null` | 与 `WheelTweenDuration` 配对的缓动函数 `t ∈ [0,1] → progress`（默认三次方 ease-out）。 |
| `Class` | `string?` | `null` | 合并到根元素的附加 Tailwind CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `AccessibleName` | `string` | `—` | 只读无障碍名称（`"{Label}: {DisplayText}"` 或 `DisplayText`）。 |
| `ActiveColumnCount` | `int` | `—` | 只读属性，返回当前活跃（非退场）格式列数量。 |
| `BuildCount` | `int` | `—` | 诊断计数，记录 `Build()` 执行次数（动画期间保持不变）。 |
| `ColumnPresences` | `IReadOnlyList<double>` | `—` | 只读属性，返回各活跃列的实时宽度存在度（`0..1`）。 |
| `CurrentNumericValue` | `double` | `—` | 只读属性，返回连续计数模式下的当前插值（或滚动模式下的目标值）。 |
| `Direction` | `int` | `—` | 只读属性，返回最近一次数值变化方向（`+1` 递增，`-1` 递减）。 |
| `DisplayText` | `string` | `—` | 只读属性，返回包含 `Prefix` 与 `Suffix` 的完整显示文本。 |
| `FormattedValue` | `string` | `—` | 只读属性，返回不含前后缀的格式化数字文本。 |
| `IsAnimating` | `bool` | `—` | 只读属性，指示当前时钟或任意轨道是否仍在运动中。 |
| `LeavingColumnCount` | `int` | `—` | 只读属性，返回当前正在通过 `ArcSpring.Morph` 收缩退场的列数。 |
| `LiveFormattedValue` | `string` | `—` | 只读属性，返回连续计数模式下当前绘制的实时格式化文本。 |
| `MeasureCount` | `int` | `—` | 诊断计数，记录 `DrawingSurface` 测量固有尺寸的次数。 |
| `PaintCount` | `int` | `—` | 诊断计数，记录 `DrawingSurface` 重绘次数。 |
| `WheelPositions` | `IReadOnlyList<double>` | `—` | 只读属性，按高位到低位返回各活跃数位轮的当前位置。 |
| `WheelTargets` | `IReadOnlyList<double>` | `—` | 只读属性，按高位到低位返回各活跃数位轮的目标位置。 |

## 配套类型

### `ArcSpring`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Smooth` | `0` | 临界阻尼平滑弹簧（`0.4s`，无过冲），滚轮转动默认预设。 |
| `Snappy` | `1` | 灵敏弹簧（`0.26s`，轻微 `0.12` 回弹），适合快速悬停与光标跟随。 |
| `Morph` | `2` | 形状形变弹簧（`0.42s`，`0.16` 回弹），用于数位列宽平滑过渡。 |
| `Responsive` | `3` | 高刚度物理弹簧（`刚度 520，阻尼 38`），提供即时响应手感。 |
| `Gentle` | `4` | 柔和物理弹簧（`刚度 340，阻尼 34`），适合舒缓过渡。 |
| `Quick` | `5` | 快速临界阻尼弹簧（`0.25s`，无过冲）。 |
| `Settle` | `6` | 均衡临界阻尼落位弹簧（`0.33s`，无过冲）。 |

### `RollingDigitsFalloff`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Linear` | `0` | 透明度随滚轮偏移距离线性衰减：`1 - d`。 |
| `Eased` | `1` | 数字输入框滚轮曲线：中心停留更久后快速淡出（`max(0, 1 - 1.1 * d^1.5)`）。 |
| `None` | `2` | 无渐变淡出：字形保持不透明并严格裁剪在行框内。 |

### `SpringSpec`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Stiffness` | `double` | `—` | 弹簧刚度系数，决定向目标值加速的力度。 |
| `Damping` | `double` | `—` | 阻尼系数，抑制弹簧往复振荡。 |
| `Mass` | `double` | `—` | 动画系统的等效质量。 |
| `NaturalFrequency` | `double` | `—` | 由刚度与质量推导的无阻尼固有角频率。 |
| `DampingRatio` | `double` | `—` | 无量纲阻尼比（`1.0` 为临界阻尼，`< 1.0` 产生欠阻尼回弹）。 |

## 相关组件

- [指标卡片](/arc/metric-card)：将核心数字、涨跌趋势徽章与迷你趋势图组合在卡片中。
- [文本形变](/arc/text-morph)：为文字和短语变化而非数字提供平滑过渡动画。
- [迷你趋势图](/arc/sparkline)：嵌在数字旁的紧凑趋势折线与浅色填充面积。
- [数字输入框](/arc/number-field)：供用户输入与步进调整数值的交互控件。
- [金额输入框](/arc/money-input)：支持货币符号与本地化千分位格式的输入控件。

## 源码

- `src/AwA.Arc.Primitives/Charts/AnimatedCounter.cs`
- NuGet 包：`AwAUI.Arc`
