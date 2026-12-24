---
title: "仪表盘"
summary: "可配置扫描角度（180°–360°）的径向圆弧仪表盘，支持滚动数字读数、OKLab 阈值渐变、刻度、目标标记与指针。"
---

<Demo name="Thresholds & OKLab live sweep" />

## 何时使用

`Gauge` 直观回答一个问题：当前读数在已知业务范围中处于什么位置？它绘制平滑的径向圆弧（默认 `270°`，亦支持 `220°` 与 `180°` 半圆）、居中的滚轮百分比或自定义单位读数、随阈值切换并在 OKLab 色彩空间平滑过渡的 `GaugeThreshold` 状态标签，以及可选的分区色带、刻度线、基准 `Target` 标记与精密指针。

- **管理控制台中的磁盘或内存使用率**：在 `Healthy`、`Filling up`、`Critical` 等阈值区间内展示 `72%`（`360 of 500 GB`），通过 OKLab 色彩与状态文字双重传达健康度。
- **自定义量纲的健康或风险评分**：设置 `Min="300"`、`Max="850"` 并按原始量纲定义阈值区间（`From="300"`、`520`、`700`），无需人工换算百分比即可直接读出所处等级。
- **可靠性页面中的错误预算或 SLA 指标**：固定 `Tone = GaugeTone.Danger` 或设置 `Target` 基准刻度线，一眼标明消耗是否越过警戒线。
- **多指标遥测仪表集群**：并排放置三个紧凑仪表盘，分别监测 CPU 负载、API 延迟（`Unit="ms"`）与存储吞吐量（`Unit="GB"`）。

## 何时不用

- **正在执行的任务或文件上传进度**：请使用[进度条](/arc/progress)。
- **按计费周期消耗的方案配额**：需要体现续期时间与超额规则时，请使用[用量表](/arc/usage-meter)。
- **随时间推移的指标趋势变化**：请使用[迷你趋势图](/arc/sparkline)或[折线图](/arc/line-chart)；仪表盘只呈现当前快照。
- **整体按比例拆分为多个部分**：请使用[环形图](/arc/donut-chart)或[分段条形图](/arc/split-bar)。
- **强调环比/同比涨跌幅的核心 KPI**：请使用[指标卡片](/arc/metric-card)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次主题令牌与图表控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<Gauge Value="@_value.Value"
       Label="磁盘用量"
       Detail="@($"{Math.Round(_value.Value * 5):0} of 500 GB")"
       Thresholds="@GaugeDemo.DiskThresholds" />

@code {
    readonly State<double> _value = new(72);
}
```

### C# 代码用法

```csharp
var gauge = new Gauge
{
    Value = 640,
    Min = 300,
    Max = 850,
    Label = "摄取健康度",
    Detail = "640 of 850",
    SweepAngle = 220,
    ShowThresholdBands = true,
    ShowTicks = true,
    ShowNeedle = true,
    Target = 720,
    Thresholds =
    [
        new GaugeThreshold(300, GaugeTone.Danger, "At risk"),
        new GaugeThreshold(520, GaugeTone.Warning, "Fair"),
        new GaugeThreshold(700, GaugeTone.Success, "Strong"),
    ],
};
```

## 示例

### 扫描几何、阈值色带、刻度、目标线与指针

通过 `SweepAngle` 切换 `180°` 半圆、`220°` 经典表盘或 `270°` 弧环，并叠加缓存的 `ShowThresholdBands` 分区色带、`ShowTicks` 刻度、`Target` 基准缺口与精密指针（`ShowNeedle`）。

<Demo name="Sweep geometry, bands, ticks, target & needle" />

### 自定义范围与多指标遥测集群

将任意区间（如 `300–850` 健康评分）映射为整百分比，或传入 `"ms"`、`"GB"` 等自定义单位（当 `Unit` 不为 `"%"` 且 `ShowAsPercent` 为 null 时，自动展示原始业务数值）。

<Demo name="Custom ranges & multi-metric cluster" />

## 结构与状态

`Gauge` 在保留式 `DrawingSurface` 上自绘全部元素，动画与悬停期间零 DOM 重建：

1. **轨道与数值弧**：圆角端头背景轨道（`TrackColor`）与前景弧（`SweepAngle` 默认 `270°`，未设置 `StartAngle` 时自动沿顶部对称居中）。
2. **辅助层**（`ShowThresholdBands`、`ShowTicks`、`Target`、`ShowNeedle`）：可选的阈值分区色带、内缘刻度线（默认 `TickCount = 10`）、跨环基准缺口以及指向当前扫描角的精密指针。
3. **中心读数区**：默认当 `Unit` 为 null 或 `"%"` 时展示滚轮百分比，否则展示按 `ValueFormatter` 或自定义单位格式化的原始数值；下方跟随当前匹配的 `GaugeThreshold.Label` 状态文本。
4. **标题与图例**（`Label`、`Detail`、`ShowLegend`）：表盘下方 `CaptionGap`（10 px）处为主标题，次行显示弱化 `Detail`，配置阈值后还可选显示底部图例。
5. **指针沿弧检视**（`AllowHoverInspect`、`ShowTooltip`）：指针沿圆弧移动时实时预览对应位置的数值、百分比与所在阈值区间，并触发 `OnInspectChanged`。

### 阈值解析规则

`GaugeThreshold.From` 使用仪表盘自身的 `Min..Max` 数值单位（而非百分比）。区间按 `From` 升序排列，实时显示数值跨过的最高 `From` 区间决定当前的 `CurrentThreshold`、圆弧颜色与状态名称。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：`AnimateOnMount = true` 时，圆弧在临界阻尼弹簧驱动下从 `Min` 扫入目标 `Value`。
- **数值更新**：圆弧长度沿 `ArcMotionPresets.Morph` 弹簧平滑伸缩，中心数字同步滚动计数；当实时计数跨越 `GaugeThreshold.From` 边界的一刻，圆弧与状态文本在 OKLab 色彩空间中平滑切换颜色，状态标签通过模糊切换过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弧线扫入、OKLab 混色与滚轮数字；**Reduced** 与 **Off** 立即落位目标读数与阈值状态。所有计时由 `UIClock` 驱动。

## 无障碍与键盘

- `Gauge` 为纯只读显示组件，不获取键盘焦点，也不响应按键。
- 根元素暴露 `role="meter"`，结合 `aria-label`（取自 `Label`）、`aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与 `aria-valuetext`（如 `"72%, Filling up"`）向屏幕阅读器完整播报数值与状态。
- 装饰性表盘图形标记 `aria-hidden="true"`，确保屏幕阅读器仅读取清晰的语义计量值。

## 响应式与性能说明

- **响应式**：`Size`（`DialMaxWidth` 默认 176 px）限定最大表盘宽度，在更窄容器中自动等比缩放；中心数字与状态框具备固定最小宽度，状态切换时不引起数字抖动。
- **性能**：阈值色带、刻度线与等宽数字字形均在 `DrawingSurface` 上预缓存，悬停沿弧检视与数值扫描全程零 DOM 重建（`BuildCount` 保持恒定）。

## API 参考

`Gauge` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowHoverInspect` | `bool` | `true` | 是否启用指针沿圆弧移动时的交互式数值检视。 |
| `AnimateOnMount` | `bool` | `true` | 在 `Full` 动效模式下，首次挂载时播放临界阻尼入场填充动画。 |
| `CaptionGap` | `double` | `10` | 表盘底部与主标题之间的垂直间距（逻辑像素）。 |
| `Detail` | `string?` | `null` | 显示在 `Label` 下方的辅助说明文本（如 `"360 of 500 GB"`）。 |
| `DialMaxWidth` | `double` | `176` | `Size` 的别名属性。 |
| `FillColor` | `Color?` | `null` | 可选显式圆弧填充色覆盖。 |
| `Label` | `string?` | `null` | 表盘下方的主标题，同时作为无障碍计量名称。 |
| `Max` | `double` | `100` | 刻度上限。 |
| `Maximum` | `double` | `100` | `Max` 的别名属性。 |
| `Min` | `double` | `0` | 刻度下限。 |
| `Minimum` | `double` | `0` | `Min` 的别名属性。 |
| `RingThickness` | `double` | `9` | 未显式设置 `StrokeWidth` 时，在 100 宽 viewBox 中的圆环线宽。 |
| `ShowAsPercent` | `bool?` | `null` | 显式控制显示百分比（`0..100%`）或原始数值；为 null 时在 `Unit` 为空或 `"%"` 时显示百分比，其余自定义单位显示原始值。 |
| `ShowLegend` | `bool` | `false` | 配置了 `Thresholds` 时是否在表盘下方显示紧凑阈值图例。 |
| `ShowNeedle` | `bool` | `false` | 是否绘制跟随当前扫描角度的精密指针。 |
| `ShowThresholdBands` | `bool` | `false` | 是否在轨道沿线渲染带色调的阈值区间段与边界刻度缺口。 |
| `ShowTicks` | `bool` | `false` | 是否沿圆弧内缘绘制径向刻度线（含阈值边界主刻度）。 |
| `ShowTooltip` | `bool` | `true` | 沿圆弧悬停检视时是否显示悬浮提示气泡。 |
| `Size` | `float` | `176` | 表盘宽度（逻辑像素）。 |
| `StartAngle` | `double?` | `null` | 可选起始角度（从 12 点钟方向顺时针度数；为 null 时自动沿顶部对称居中）。 |
| `StrokeWidth` | `float` | `15.84` | 圆环描边厚度（逻辑像素；未设置时按 `RingThickness` 等比缩放）。 |
| `SweepAngle` | `double` | `270` | 圆弧扫描角度（支持 `180°` 半圆、`220°` 表盘、默认 `270°` 至 `360°`）。 |
| `Target` | `double?` | `null` | 可选目标基准数值，在圆环上绘制清晰缺口标记。 |
| `Thickness` | `float` | `15.84` | `StrokeWidth` 的别名属性。 |
| `TickCount` | `int` | `10` | `ShowTicks` 为 true 时绘制的刻度分段数。 |
| `Tone` | `GaugeTone` | `Accent` | 无匹配阈值区间时使用的语义色调（`Accent`、`Success`、`Warning`、`Danger`）。 |
| `TrackColor` | `Color?` | `null` | 可选背景轨道颜色覆盖。 |
| `Unit` | `string?` | `"%"` | 基线对齐的单位后缀；设置自定义单位时默认显示原始数值。 |
| `Value` | `double` | `0` | 当前读数（自动限制在 `Min` 与 `Max` 之间）。 |
| `Thresholds` | `IList<GaugeThreshold>` | `[]` | 命名阈值区间列表（`From`、`Tone`、`Label`、`Color`），驱动 OKLab 变色与状态副标题。 |
| `OnInspectChanged` | `Action<GaugeInspectInfo?>?` | `null` | 指针沿圆弧进入、移动或离开检视时触发。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 中心数值读数的可选自定义格式化委托。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `BuildCount` | `int` | `—` | 诊断计数，记录 `Build()` 执行次数（动画与悬停期间恒定）。 |
| `CurrentRingColor` | `Color` | `—` | 只读属性，返回当前圆弧实际绘制的 OKLab 颜色。 |
| `CurrentTextColor` | `Color` | `—` | 只读属性，返回当前阈值状态文本的颜色。 |
| `CurrentThreshold` | `GaugeThreshold?` | `—` | 只读属性，返回与当前显示读数匹配的 `GaugeThreshold`，无匹配时为 null。 |
| `DialCenter` | `Point` | `—` | 只读属性，返回表盘在 `DrawingSurface` 内的几何中心点坐标。 |
| `DigitsText` | `string` | `—` | 只读属性，返回不含单位后缀的中心格式化数字字符串。 |
| `DisplayValue` | `double` | `—` | 只读属性，返回当前在表盘上动画呈现的实时数值。 |
| `DrawnSweep` | `double` | `—` | 只读属性，返回当前圆弧已绘制的实时扫描角度（度数）。 |
| `HoveredInfo` | `GaugeInspectInfo?` | `—` | 只读属性，返回当前指针角度对应的检视载荷（未悬停时为 null）。 |
| `IsAnimating` | `bool` | `—` | 只读属性，指示弧线扫描、颜色渐变或滚轮弹簧是否仍在运动中。 |
| `PaintCount` | `int` | `—` | 诊断计数，记录 `DrawingSurface` 重绘次数。 |
| `Percent` | `int` | `—` | 只读属性，返回当前数值在 `Min..Max` 范围内四舍五入后的整数百分比（`0..100`）。 |
| `ReadoutInk` | `Rect` | `—` | 只读属性，返回中心数字读数的实际绘制边界矩形。 |
| `StatusText` | `string` | `—` | 只读属性，返回当前显示在数字下方的阈值状态名称。 |
| `ValueText` | `string` | `—` | 只读属性，返回包含 `DigitsText` 与 `Unit` 的完整读数文本。 |

## 配套类型

### `GaugeInspectInfo`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | 指针所在圆弧角度对应的业务数值。 |
| `Fraction` | `double` | `—` | 在扫描弧度范围内的归一化比例（`0..1`）。 |
| `Percent` | `int` | `—` | 悬停角度对应的四舍五入百分比（`0..100`）。 |
| `Threshold` | `GaugeThreshold?` | `—` | 悬停数值所落入的阈值区间（如有）。 |
| `RingPoint` | `Point` | `—` | 圆环中心线上对应悬停点的画布坐标。 |

### `GaugeThreshold`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `From` | `double` | `—` | 该阈值区间的下界（使用仪表盘自身的 `Min..Max` 单位）。 |
| `Tone` | `GaugeTone` | `—` | 读数处于该区间时应用的圆环与状态文本色调。 |
| `Label` | `string` | `—` | 显示在数字下方的状态名称（如 `"Healthy"`、`"Filling up"`、`"Critical"`）。 |
| `Color` | `Color?` | `—` | 可选显式颜色覆盖，替代默认色调令牌。 |

### `GaugeTone`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accent` | `0` | 圆环使用主题强调色 `Accent`，状态文本使用 `AccentStrong`。 |
| `Success` | `1` | 表示健康或正常状态的语义成功色。 |
| `Warning` | `2` | 表示接近上限或需关注状态的语义警告色。 |
| `Danger` | `3` | 表示超限或危急状态的语义危险色。 |

## 相关组件

- [进度条](/arc/progress)：用于展示任务执行进度或异步加载状态。
- [用量表](/arc/usage-meter)：展示带有计费周期、额度与超限提醒的配额进度条。
- [环形图](/arc/donut-chart)：展示整体由若干部分按比例构成的圆环图。
- [动画计数器](/arc/animated-counter)：不带径向圆弧的独立滚轮 KPI 数值读数。
- [指标卡片](/arc/metric-card)：将核心指标、环比涨跌与趋势线组合在卡片中。

## 源码

- `src/AwA.Arc.Charts/Charts/Gauge.cs`
- NuGet 包：`AwAUI.Arc`
