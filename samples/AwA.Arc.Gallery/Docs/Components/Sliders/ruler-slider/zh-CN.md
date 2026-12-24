---
title: "刻度尺滑块"
summary: "精密水平卷尺滑块，配备中心固定指针、甩动惯性滑行、轻点滑移与逐位滚动数字读数。"
---

<Demo name="Height" />

## 何时使用

`RulerSlider` 通过在固定中心强调色指针下方水平滑动刻度带来设定单个数值。由于刻度尺的量程可以远超容器可视宽度，用户在大跨度范围内依然能获得精细的调节手感，上方滚动里程表式读数则实时反馈当前数值与单位。

- **健康档案或引导页中的身体指标**：选取身高（`120–220 cm`）或体重（`30–150 kg`），在宽跨度下提供自然顺滑的触控与拖拽精度。
- **预算、贷款或目标金额设定**：以整洁步长在较大金额跨度（如 `$0–$5,000`，步长 `$50`）中平滑滑动并对齐主刻度。
- **摄影、音频与参数校准**：带有明确物理单位（焦距、色温、角度 `°`）的精细测量微调。
- **丰富的指针与触控手势**：原生支持横向滚轮微调、快速轻甩惯性滑行、点击任意刻度滑移以及双击重置为 `DefaultValue`。

## 何时不用

- **需要一眼看到当前值在完整量程中所处位置**：请使用 [滑块](/arc/slider) 或 [弹性滑块](/arc/elastic-slider)。
- **需要同时选择下限与上限范围**：请使用 [透镜范围滑块](/arc/lens-range) 或 [范围直方图滑块](/arc/range-histogram-slider)。
- **用户已明确知道数字并希望直接键入**：请使用 [数字输入框](/arc/number-field)。
- **高度受限的表格单元格或密集表单行**：请使用 [拖拽数值框](/arc/scrub-input) 或 [滑块](/arc/slider)，而非包含顶部读数与 `72px` 刻度带的完整布局。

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

<RulerSlider Label="身高"
             Unit="cm"
             Minimum="120"
             Maximum="220"
             Value="@_height.Value"
             ValueChanged="v => _height.Value = v"
             ValueCommitted="v => SaveHeight(v)" />

@code {
    readonly State<double> _height = new(172);
    void SaveHeight(double v) { }
}
```

### 编程式 C# 用法

```csharp
var weightRuler = new RulerSlider
{
    Label = "体重",
    Unit = "kg",
    Minimum = 30,
    Maximum = 150,
    SmallChange = 0.5,
    MajorEvery = 10,
    TickSpacing = 14f,
    DefaultValue = 72.5,
    ShowStepButtons = true,
    ValueChanged = w => PreviewWeight(w),
    ValueCommitted = w => SaveWeight(w),
};
```

### 结构说明

1. **标题与滚动数字读数**：居中显示 `13px` 的 `Label`，下方是由 `DrawingSurface` 绘制的 `32px` 高里程表式滚动数字读数，支持后缀 `Unit` 与可选的 `−` / `+` 步进按钮（`ShowStepButtons`）。
2. **刻度尺视口**：高度为 `72px` 的圆角边框容器（`role="slider"`），两侧带有渐隐遮罩以表现连续延伸的卷尺效果。
3. **滑动刻度带与中心指针**：小刻度、中点半高刻度（`MajorEvery` 为偶数时自动绘制）与带数字的主刻度全部在 `DrawingSurface` 上随手势 1:1 滑动，并对齐正中固定指针。

### 步长、刻度与间距

`SmallChange`（别名 `Step`，默认 `1`）决定每一格小刻度代表的数值，刻度带停止时始终落在精确刻度上。`MajorEvery`（默认 `10`）指定相邻主刻度之间的小刻度数（偶数时在正中自动绘制较高的半程刻度）。`TickSpacing`（默认 `10` px）设置相邻小刻度间的像素距离；增大间距可获得更细腻的拖拽控制。

<Demo name="Steps, ticks and spacing" />

### 格式化

`ValueFormatter` 用于统一格式化顶部滚动读数、主刻度数字及无障碍朗读文本（`aria-valuetext`）。即便包含货币符号（如 `"$"`）或前缀，其中的数字位仍可逐列平滑滚动而符号保持稳定。未设置 `ValueFormatter` 时，主刻度会自动按 `Step * MajorEvery` 精简多余小数位。

<Demo name="Formatting" />

### 禁用状态

设置 `Disabled = true` 后，刻度尺以 50% 不透明度渲染，屏蔽拖拽、横向滚轮、步进按钮与键盘操作，并从 Tab 焦点顺序中移除。

<Demo name="Disabled" />

## 动效

- 刻度带 1:1 跟随指针拖动；越过两端时产生最多 `44 px` 的橡皮筋阻尼拉伸，松手后按释放速度以弹簧弹回（`0.5 s`，弹性 `0.1`）。
- 快速轻甩后触发指数衰减惯性滑行（`0.42 s` 速度投射、`260 ms` 衰减）并停靠到目标刻度；每经过一格刻度触发一次 `ValueChanged`，静止落位后触发一次 `ValueCommitted`。
- 轻点刻度尺任意位置可平滑滑移至该刻度；双击可重置回 `DefaultValue`；横向滚轮（`|DeltaX| > |DeltaY|`）滑动后会自动吸附停靠到最近刻度。
- 顶部数字读数每位独立纵向滚动（`240 ms`），进退位列平滑展开与收起。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 由 `UIClock` 驱动惯性滑行、越界弹性与逐位滚动；**Reduced** 与 **Off** 直接跳转落位。

## 无障碍与键盘

- 刻度视口暴露 `role="slider"`、`aria-label`（取自 `Label` 或 `"Ruler slider"`）、`aria-orientation="horizontal"`、`aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与带单位的 `aria-valuetext`（如 `"172 cm"`）。
- 视觉读数画布标记为 `aria-hidden="true"`；开启 `ShowStepButtons` 时会渲染标注为 `"Decrement"` 与 `"Increment"` 的辅助步进按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowRight` / `ArrowUp` | 数值增加一个小刻度（`Step` / `SmallChange`）并平滑滑移刻度带。 |
| `ArrowLeft` / `ArrowDown` | 数值减小一个小刻度（`Step` / `SmallChange`）并平滑滑移刻度带。 |
| `Shift+方向键` / `PageUp` / `PageDown` | 按 `LargeChange` / `LargeStep`（默认为一个主刻度区间 `Step * MajorEvery`）大幅步进。 |
| `Home` / `End` | 直接滑移至 `Min`（`Minimum`）或 `Max`（`Maximum`）。 |

## API 参考

`RulerSlider` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | 受控模式下的当前数值；省略则为非受控模式。 |
| `DefaultValue` | `double?` | `null` | 非受控模式下的初始数值（同时作为双击重置的目标值）。 |
| `ValueChanged` | `Action<double>?` | `null` | 拖动、惯性滑行、点按、滚轮或按键导致刻度经过指针时触发。 |
| `ValueCommitted` | `Action<double>?` | `null` | 拖动或轻甩停止后触发一次，点按、滚轮停稳或按键后立即触发。 |
| `Min` | `double` | `0` | 刻度尺最小值边界。 |
| `Minimum` | `double` | `0` | `Min` 的别名属性。 |
| `Max` | `double` | `100` | 刻度尺最大值边界。 |
| `Maximum` | `double` | `100` | `Max` 的别名属性。 |
| `Step` | `double` | `1` | 单个小刻度代表的数值增量。 |
| `SmallChange` | `double` | `1` | `Step` 的别名属性。 |
| `LargeChange` | `double?` | `null` | `Shift+方向键` 与 `PageUp`/`PageDown` 的步长（默认为 `Step * MajorEvery`）。 |
| `LargeStep` | `double?` | `null` | `LargeChange` 的别名属性。 |
| `MajorEvery` | `int` | `10` | 相邻带数字主刻度之间的小刻度数量（偶数时自动绘制半程中点刻度）。 |
| `TickSpacing` | `float` | `10` | 相邻小刻度之间的逻辑像素间距（`1–64`）；间距越大调节精度越高。 |
| `Label` | `string?` | `null` | 显示在读数上方的居中标题文本，同时作为滑块的无障碍名称。 |
| `Unit` | `string?` | `null` | 显示在滚动读数后方并拼接进 `aria-valuetext` 的单位（如 `"cm"`、`"kg"`）。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 格式化滚动读数、主刻度文本与无障碍朗读文本（同时保留数字逐位滚动）。 |
| `ShowStepButtons` | `bool` | `false` | 为 true 时在滚动读数两侧显示 `−` / `+` 微调步进按钮。 |
| `Disabled` | `bool` | `false` | 以 50% 不透明度渲染、屏蔽拖拽/滚轮/键盘操作并移出 Tab 顺序。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

## 相关组件

- [滑块](/arc/slider)：适合常规表单与紧凑设置行的轻量级全量程滑块。
- [弹性滑块](/arc/elastic-slider)：带越界拉伸回弹与磁性档位刻度的单值滑块。
- [范围直方图滑块](/arc/range-histogram-slider)：集成实时数据分布直方图的双滑块范围控件。
- [数字输入框](/arc/number-field)：支持直接键入精确数字与步进微调的输入框。
- [拖拽数值框](/arc/scrub-input)：适合密集面板的紧凑型标签拖拽调值控件。

## 源码

- `src/AwA.Arc.Primitives/Sliders/RulerSlider.cs`
- NuGet 包：`AwAUI.Arc`
