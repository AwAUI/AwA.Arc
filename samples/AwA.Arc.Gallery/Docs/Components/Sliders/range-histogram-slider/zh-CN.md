---
title: "范围直方图滑块"
summary: "在双滑块范围控件上方直接集成实时分箱数据直方图，支持亚像素柱条裁剪、柱边缘吸附与选区整体平移。"
---

<Demo name="Price per night" />

## 何时使用

`RangeHistogramSlider` 将双滑块范围选择器直接嵌入原始数值样本（`Data`）的分箱直方图下方。用户在收窄 `[LowerValue, UpperValue]` 之前就能直观看到数据集中在哪些区间，避免盲目筛选出零结果。

- **酒店预订与商品价格筛选**：清晰呈现双峰分布（如 `$140` 市区房源与 `$380` 整套房源），让用户在真实分布背景下设定预算。
- **延迟、时长与文件大小筛选**：针对长尾分布，结合 `Bins` 与 `MinStepsBetweenThumbs` 控制分箱粒度与最小窗口宽度。
- **等宽选区平移筛选**：开启 `AllowBandDrag`（或在拖动点亮区域时按住 `Shift`）并搭配 `ShowMatchCount`，平移整个选区同时实时统计命中样本数。

## 何时不用

- **背后没有真实数据分布支撑的范围**：需要带磁性参考点请使用 [透镜范围滑块](/arc/lens-range)，时间序列面积窗口请使用 [时间窗口范围](/arc/window-range)。
- **只需要选择单个数值**：请使用 [滑块](/arc/slider)、[弹性滑块](/arc/elastic-slider) 或 [刻度尺滑块](/arc/ruler-slider)。
- **需要键盘精确输入数字边界**：请使用 [数字输入框](/arc/number-field)。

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

<RangeHistogramSlider Label="每晚价格"
                      Data="_prices"
                      Minimum="0"
                      Maximum="600"
                      Step="5"
                      LowerValue="@_low.Value"
                      UpperValue="@_high.Value"
                      RangeChanged="(lo, hi) => { _low.Value = lo; _high.Value = hi; }"
                      ValueCommitted="(lo, hi) => RunSearch(lo, hi)"
                      ValueFormatter="v => $\"${v:N0}\"" />

@code {
    readonly State<double> _low = new(120);
    readonly State<double> _high = new(340);
    readonly double[] _prices = [85, 110, 140, 155, 220, 360, 390, 440];
    void RunSearch(double lo, double hi) { }
}
```

### 编程式 C# 用法

```csharp
var latencyFilter = new RangeHistogramSlider
{
    Label = "响应耗时",
    Data = responseTimes,
    Bins = 48,
    SnapToBins = false,
    MinStepsBetweenThumbs = 20,
    AllowBandDrag = true,
    ShowMatchCount = true,
    LowerThumbName = "最快响应",
    UpperThumbName = "最慢响应",
    ValueFormatter = v => $"{v:N0} ms",
    ValueCommitted = (lo, hi) => FilterTraces(lo, hi),
};
```

### 结构说明

1. **头部表面**：通过 `DrawingSurface` 绘制 `Label`、格式化后的 `"{low} – {high}"` 区间读数以及可选的 `"({selected}/{total})"` 命中数统计（`ShowMatchCount`）。
2. **直方图柱区**：在 `HistogramHeight`（默认 `76` px）高度内绘制 `Bins` 根等宽柱条（柱间间隙 `BarGap` 默认 `2` px），落在 `[LowerValue, UpperValue]` 内的柱条会被点亮并在两侧手柄处进行亚像素精确裁剪。
3. **轨道与双滑块手柄**：`TrackThickness`（`4` px）轨道与两枚 `ThumbDiameter`（`22` px）圆形手柄（`role="slider"`）；按住手柄时会放大至 `1.18x` 并向上升起一条 1 px 细线贯穿图表。

### 柱条边缘吸附与手柄间距

开启 `SnapToBins`（默认 `true`）时，松手位置距离柱条边缘 9 px 以内会自动吸附到该柱条边缘，使所选范围与直方图分箱对齐。如果 `Step` 网格上的每个数值都同等有效，可将其设为 `false`；调高 `MinStepsBetweenThumbs`（默认 `1`）可在长尾或密集分布中保证最小窗口跨度。

<Demo name="Bar edges and thumb separation" />

### 选区整体拖动与实时命中计数

开启 `AllowBandDrag = true` 后，直接拖动高亮的柱条区域即可保持选区宽度不变整体平移两个手柄（即便为 `false`，按住 `Shift` 拖动高亮带也始终可用）。搭配 `ShowMatchCount = true` 可在头部实时展示命中记录比例，或调用 `SetRange(lower, upper, animate)` 以编程方式更新范围。

<Demo name="Band dragging & live match count" />

### 禁用状态

设置 `Disabled = true` 会以 50% 不透明度保留直方图柱条与激活区间的可读性，同时屏蔽指针与键盘输入并将两个手柄移出 Tab 顺序。

<Demo name="Disabled" />

## 动效

- 高亮柱条与填充轨道共享同一套亚像素裁剪边界，即便切在一根柱条内部也能与手柄在同一帧精准对齐；拖过边界时最多产生 10 px 橡皮筋拉伸并弹回。
- 释放手柄时可根据释放速度最多向前投射一个柱宽，随后由 `UIClock` 驱动的弹簧平滑落位；按住手柄时放大至 `1.18x`，贯穿图表的细线在 `160 ms` 内淡入并从 60% 伸展至全高（`240 ms`）。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧、越界弹性、惯性投射与细线动画；**Reduced** 与 **Off** 直接跳转落位。

## 无障碍与键盘

- 外层容器带有 `role="group"` 并由 `Label` 命名，顶部视觉读数表面标记 `aria-hidden="true"`。
- 两枚手柄均为独立可聚焦的 `<button role="slider">`，默认命名为 `"{Label}, minimum"` 与 `"{Label}, maximum"`（可通过 `LowerThumbName` 与 `UpperThumbName` 自定义），实时上报受对侧手柄约束的 `aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与格式化 `aria-valuetext`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在下限手柄与上限手柄之间移动焦点。 |
| `ArrowRight` / `ArrowUp` | 将当前聚焦手柄提高一个 `Step` 并触发 `ValueCommitted`。 |
| `ArrowLeft` / `ArrowDown` | 将当前聚焦手柄降低一个 `Step` 并触发 `ValueCommitted`。 |
| `Shift+方向键` / `PageUp` / `PageDown` | 将当前聚焦手柄跳转到该方向上的下一个直方图柱条边缘。 |
| `Home` / `End` | 移动至当前手柄可到达的最低或最高值（受另一枚手柄与 `MinStepsBetweenThumbs` 限制）。 |

## API 参考

`RangeHistogramSlider` 的公开属性、方法与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Data` | `IReadOnlyList<double>` | `[]` | 统计为直方图的原始数值样本列表（数据变更时请赋新列表触发重绘）。 |
| `Label` | `string?` | `null` | 显示在直方图上方的标题文本，默认也用于生成两枚手柄的无障碍名称。 |
| `Min` | `double?` | `null` | 显式指定下限域；为 null 时根据 `Data` 向下取整且不高于 `0`。 |
| `Minimum` | `double?` | `null` | `Min` 的别名属性。 |
| `Max` | `double?` | `null` | 显式指定上限域；为 null 时根据 `Data` 向上取整。 |
| `Maximum` | `double?` | `null` | `Max` 的别名属性。 |
| `Step` | `double` | `1` | 数值吸附网格与方向键步进增量。 |
| `Bins` | `int` | `32` | 在 `[Min, Max]` 区间内绘制的等宽直方图柱条数量。 |
| `SnapToBins` | `bool` | `true` | 松手位置距离柱条边缘 9 px 以内时是否自动吸附到柱条边缘。 |
| `MinStepsBetweenThumbs` | `int` | `1` | 两枚手柄之间允许的最小步数间隔。 |
| `LowerValue` | `double?` | `null` | 受控模式下的选中范围下限（为 `null` 时取刻度起点）。 |
| `UpperValue` | `double?` | `null` | 受控模式下的选中范围上限（为 `null` 时取刻度终点）。 |
| `DefaultLowerValue` | `double?` | `null` | 非受控模式下的初始下限值。 |
| `DefaultUpperValue` | `double?` | `null` | 非受控模式下的初始上限值。 |
| `RangeChanged` | `Action<double, double>?` | `null` | 拖动、平移选区、按键或 `SetRange` 导致范围变化时持续触发。 |
| `ValueCommitted` | `Action<double, double>?` | `null` | 拖动释放或按键提交范围变化时触发一次的回调。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 格式化头部区间读数及无障碍 `aria-valuetext`。 |
| `LowerThumbName` | `string?` | `null` | 下限手柄的无障碍名称覆盖（默认为 `"{Label}, minimum"`）。 |
| `UpperThumbName` | `string?` | `null` | 上限手柄的无障碍名称覆盖（默认为 `"{Label}, maximum"`）。 |
| `HistogramHeight` | `float` | `76` | 直方图柱区高度（逻辑像素）。 |
| `ThumbDiameter` | `double` | `22` | 圆形滑块手柄直径（逻辑像素）。 |
| `TrackThickness` | `double` | `4` | 水平滑块轨道厚度（逻辑像素）。 |
| `BarGap` | `double` | `2` | 相邻直方图柱条之间的水平间距（逻辑像素）。 |
| `AllowBandDrag` | `bool` | `false` | 为 true 时可直接拖动高亮带平移整个区间（按住 `Shift` 拖动始终生效）。 |
| `ShowMatchCount` | `bool` | `false` | 为 true 时在头部读数旁显示实时命中记录数 `"(selected/total)"`。 |
| `Disabled` | `bool` | `false` | 以 50% 不透明度渲染、屏蔽交互并将手柄移出 Tab 顺序。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

**公开方法**：`SetRange(double lower, double upper, bool animate = true)` 以编程方式更新上下限并自动遵守 `MinStepsBetweenThumbs`。

## 相关组件

- [透镜范围滑块](/arc/lens-range)：带放大刻度、磁性预设点与融合气泡的双滑块范围控件。
- [时间窗口范围](/arc/window-range)：在时间序列面积图上平移与缩放连续窗口的控件。
- [滑块](/arc/slider)：不带直方图的轻量级单值滑块。
- [弹性滑块](/arc/elastic-slider)：带越界拉伸与磁性档位的单值滑块。
- [数字输入框](/arc/number-field)：适合精确键入上下限数字的表单输入控件。

## 源码

- `src/AwA.Arc.Primitives/Sliders/RangeHistogramSlider.cs`
- NuGet 包：`AwAUI.Arc`
