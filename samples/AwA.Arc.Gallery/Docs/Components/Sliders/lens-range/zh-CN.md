---
title: "透镜范围滑块"
summary: "精密刻度尺上的双滑块范围控件，手柄下方如程序坞般放大，支持磁性参考停靠点与靠近融合气泡。"
---

<Demo name="Annual salary" />

## 何时使用

`LensRange` 用于在带有参考地标的连续刻度尺上选择上下限区间。移动任一手柄时，附近的刻度会像程序坞鱼眼透镜一样向上隆起并向两侧舒展；可选 `Presets` 会在指定基准值处产生柔和磁性吸附；每个手柄上方的浮动数值气泡沿弹簧尾随，并在两者靠拢时平滑融合成一枚单独胶囊。

- **薪资与薪酬区间筛选**：搭配 `"Entry"`、`"Median"`、`"Top quarter"` 等磁性预设点，既可一键吸附行业基准，也能在基准之间精细微调。
- **预算、贷款或价格档位**：无论区间宽窄，手柄上方始终清晰显示格式化后的精确端点值。
- **免打扰时段、温度或容差带**：两个气泡接近时自动融合，彻底避免窄区间下的标签重叠冲突。
- **阈值与容量区间**：范围内的刻度自动使用 `AccentColor`（或 `ControlOn`）高亮，直观区分激活区间与外部刻度。

## 何时不用

- **需要结合真实数据分布决定筛选区间**：请使用 [范围直方图滑块](/arc/range-histogram-slider)，在轨道上方直观展示数据聚散形态。
- **只需要选择单个数值**：请使用 [滑块](/arc/slider)、[弹性滑块](/arc/elastic-slider) 或 [刻度尺滑块](/arc/ruler-slider)。
- **需要键盘精确输入数字边界**：请使用 [数字输入框](/arc/number-field)。
- **在时间序列图上平移固定时窗**：请使用 [时间窗口范围](/arc/window-range)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<LensRange Label="年薪范围"
           Minimum="30000"
           Maximum="180000"
           Step="2500"
           RangeStart="@_minSalary.Value"
           RangeEnd="@_maxSalary.Value"
           MinStepsBetweenThumbs="2"
           Presets="_presets"
           ValueFormatter="v => $\"€{v / 1000.0:0.#}k\""
           OnValueChanged="(lo, hi) => { _minSalary.Value = lo; _maxSalary.Value = hi; }" />

@code {
    readonly State<double> _minSalary = new(55_000);
    readonly State<double> _maxSalary = new(125_000);
    readonly LensRangePreset[] _presets =
    [
        new(45_000, "入门"),
        new(85_000, "中位数"),
        new(135_000, "前 25%"),
    ];
}
```

### 编程式 C# 用法

```csharp
var quietHours = new LensRange
{
    Label = "免打扰时段",
    Minimum = 0,
    Maximum = 24,
    Step = 1,
    DefaultStart = 9,
    DefaultEnd = 18,
    MagnetRadius = 16,
    ValueFormatter = h => $"{h:00}:00",
    Presets =
    [
        new LensRangePreset(6, "清晨"),
        new LensRangePreset(12, "正午"),
        new LensRangePreset(18, "傍晚"),
    ],
    OnValueCommitted = (start, end) => SaveQuietHours(start, end),
};
```

### 结构说明

1. **标题**（`Label`）：刻度上方的可见名称；设为 `null` 或空字符串时会折叠标题行（`data-headerless="true"`）。
2. **浮动数值气泡**：沿阻尼弹簧尾随每个手柄的高对比度胶囊，带底部指向尖角与等宽数字排版。
3. **程序坞放大刻度尺**：在 `DrawingSurface` 上均匀绘制主次刻度（未显式指定 `TickCount` 时按约 `7 px` 间距自适应宽度），选中区间内的刻度着色高亮并在手柄附近隆起散开。
4. **胶囊手柄**：两个可独立聚焦的滑块按钮（`role="slider"`），具备宽裕的触控与鼠标命中区。
5. **磁性预设点**（`Presets`）：基线下方停靠圆点与防重叠标签按钮（单值磁性点 `LensRangePreset(value, label)` 或快捷范围胶囊 `LensRangePreset(label, start, end)`）。

### 融合气泡

当两个浮动气泡边缘之间的水平距离小于 `8 px` 时，两者之间会长出平滑桥接并融合成一枚范围胶囊（`"{start} – {end}"`，`data-fused="true"`）；拉开超过 `12 px` 时再按迟滞阈值干净拆分，避免在临界点闪烁。

<Demo name="Fused bubbles" />

### 自定义格式化与禁用状态

向 `ValueFormatter` 传入任意 `Func<double, string>`（例如 `h => $"{h:00}:00"`）即可统一格式化浮动气泡与无障碍朗读文本。设置 `MagnetRadius <= 0` 可关闭磁性吸附同时保留可点击预设标签；`MinStepsBetweenThumbs` 用于约束两枚手柄的最小步数间隔；`Disabled = true` 则以 50% 不透明度锁定交互。调用 `SetRange(start, end)` 可在单次更新中原子设置上下限。

<Demo name="Custom formatting & disabled state" />

## 动效

- 由 `UIClock` 驱动的耦合弹簧直接在 `DrawingSurface` 上运行（零逐帧 DOM 重建），统一协调手柄滑行、透镜放大强度（静止 `0.28`、悬停/聚焦 `0.68`、拖动 `1.0`）、气泡尾随、胶囊宽度及融合过渡。
- 拖动进入 `MagnetRadius`（默认 `16` px）范围时产生非线性挣脱阻力，精确吸附到预设值。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用全套弹簧、透镜隆起与撞边回弹；**Reduced** 与 **Off** 立即落位并直接切换融合胶囊。

## 无障碍与键盘

- 两枚手柄分别渲染为可聚焦的 `<button role="slider">`，默认无障碍名称为 `"{Label}, minimum"` 与 `"{Label}, maximum"`（可通过 `MinThumbLabel` 与 `MaxThumbLabel` 覆盖），动态上报 `aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与格式化后的 `aria-valuetext`。
- 每个磁性预设点均渲染为可聚焦按钮，标注为 `"{Preset.Label}, {FormattedValue}"`。
- 焦点环仅在键盘导航时显现，指针点击操作后不残留多余焦点环。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在下限手柄、上限手柄与各预设按钮之间依次移动焦点。 |
| `ArrowRight` / `ArrowUp` | 将当前聚焦手柄提高一个 `Step` 并触发 `OnValueCommitted`。 |
| `ArrowLeft` / `ArrowDown` | 将当前聚焦手柄降低一个 `Step` 并触发 `OnValueCommitted`。 |
| `Shift+方向键` / `PageUp` / `PageDown` | 按 `LargeStep`（默认 1/10 量程并对齐到 `Step`）大幅调整。 |
| `Home` / `End` | 移动至当前手柄可到达的最小或最大边界（受对侧手柄与 `MinStepsBetweenThumbs` 约束）。 |
| `Enter` / `Space`（预设按钮） | 将距离最近的手柄直接移至该预设值并提交范围。 |

## API 参考

`LensRange` 的公开属性、方法与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string?` | `"Range"` | 刻度上方的标题文本；设为 `null` 或 `""` 可折叠标题行。 |
| `Min` | `double` | `0` | 刻度最小值边界。 |
| `Minimum` | `double` | `0` | `Min` 的别名属性。 |
| `Max` | `double` | `100` | 刻度最大值边界。 |
| `Maximum` | `double` | `100` | `Max` 的别名属性。 |
| `Step` | `double` | `1` | 数值吸附步长增量（从 `Min` 起算）。 |
| `LargeStep` | `double?` | `null` | `Shift+方向键`、`PageUp` 与 `PageDown` 的步长（默认 1/10 量程）。 |
| `MinStepsBetweenThumbs` | `int` | `0` | 两枚手柄之间强制保留的最小步数间隔。 |
| `RangeStart` | `double?` | `null` | 受控模式下的范围下限（为 `null` 时采用非受控模式）。 |
| `RangeEnd` | `double?` | `null` | 受控模式下的范围上限（为 `null` 时采用非受控模式）。 |
| `DefaultStart` | `double` | `25` | 非受控模式下的初始下限（默认取量程 25% 并对齐到步长）。 |
| `DefaultEnd` | `double` | `75` | 非受控模式下的初始上限（默认取量程 75% 并对齐到步长）。 |
| `Presets` | `IReadOnlyList<LensRangePreset>?` | `null` | 单值磁性停靠点 `(value, label)` 或快捷范围预设 `(label, start, end)`。 |
| `MagnetRadius` | `double` | `16` | 磁性停靠点的水平吸附半径（逻辑像素，`<= 0` 关闭磁性吸附）。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 格式化浮动气泡文本与无障碍 `aria-valuetext`。 |
| `MinThumbLabel` | `string?` | `null` | 下限手柄的无障碍名称覆盖（默认为 `"{Label}, minimum"`）。 |
| `MaxThumbLabel` | `string?` | `null` | 上限手柄的无障碍名称覆盖（默认为 `"{Label}, maximum"`）。 |
| `AccentColor` | `Color?` | `null` | 范围内刻度与吸附态预设圆点的颜色覆盖（默认使用 `ControlOn`）。 |
| `TickCount` | `int` | `41` | 可选显式刻度总数；未赋值时按轨道宽度自适应（约每 7 px 一格）。 |
| `Disabled` | `bool` | `false` | 禁用指针拖动、键盘步进与预设点激活。 |
| `OnValueChanged` | `Action<double, double>?` | `null` | 拖动、键盘操作、激活预设或调用 `SetRange` 导致边界变化时触发。 |
| `OnValueCommitted` | `Action<double, double>?` | `null` | 松手、按键更新手柄或激活预设后触发一次的提交回调。 |
| `RangeChanged` | `Action<double, double>?` | `null` | `OnValueChanged` 的兼容别名回调。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

**公开方法**：`SetRange(double start, double end)` 原子性地规范化、钳制并伴随弹簧动画更新上下限。

## 配套类型

### `LensRangePreset`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 显示在磁性停靠点下方或范围预设芯片上的简短标签。 |
| `Value` | `double` | `—` | 单值磁性停靠点的精确数值（范围预设时为其中心值）。 |
| `Start` | `double` | `—` | 范围预设的下限值（单值停靠点时等于 `Value`）。 |
| `End` | `double` | `—` | 范围预设的上限值（单值停靠点时等于 `Value`）。 |
| `IsRangePreset` | `bool` | `false` | 通过 `(label, start, end)` 构造的范围预设为 `true`，单值停靠点为 `false`。 |

## 相关组件

- [范围直方图滑块](/arc/range-histogram-slider)：叠在实时分布直方图下方的双滑块范围选择控件。
- [滑块](/arc/slider)：适合表单与紧凑工具栏的轻量级单值滑块。
- [弹性滑块](/arc/elastic-slider)：支持越界拉伸回弹与摇摆气泡的单值滑块。
- [刻度尺滑块](/arc/ruler-slider)：围绕固定中心指针精细滑动的水平卷尺滑块。
- [时间窗口范围](/arc/window-range)：在时间序列面积图上平移与缩放连续窗口的选择器。

## 源码

- `src/AwA.Arc.Primitives/Sliders/LensRange.cs`
- NuGet 包：`AwAUI.Arc`
