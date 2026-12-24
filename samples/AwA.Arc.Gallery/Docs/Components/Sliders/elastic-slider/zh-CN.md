---
title: "弹性滑块"
summary: "Arc 标志性弹性滑块，支持越过两端橡皮筋拉伸回弹、随速度倾斜的数值气泡以及磁性档位刻度。"
---

<Demo name="Rubber band" />

## 何时使用

`ElasticSlider` 通过会在手指下让位的轨道来调节单个数值，适合凭手感微调并结合视觉反馈确认的场景——如音量条、屏幕亮度或图像编辑器的调色参数。拖过轨道任一端时轨道会像橡皮筋一样拉伸并在松手后弹回，让用户无需额外提示就能感知已达边界。

- **媒体播放与麦克风增益**：调节音量或输入增益，并通过 `Marks` 在 `Off`、`50`、`Max` 等常用位置设置磁性档位。
- **创意工具属性检查器**：调整曝光、对比度、模糊或图层不透明度时，依托滑块上方随速度微倾的浮动气泡实时观察数值。
- **设备硬件与控制台面板**：调节亮度或风扇转速时，左右 `StartIcon` / `EndIcon` 会随轨道越界拉伸向外轻推。
- **视觉效果强度调节**：按视觉观感调节遮罩不透明度或阴影强度，而非输入精确数字。

## 何时不用

- **安静表单或列表中重复堆叠的多行控件**：请使用 [滑块](/arc/slider)，避免大量重复的弹性拉伸分散注意力。
- **需要同时选择下限与上限的双滑块范围**：带参考预设的刻度范围请使用 [透镜范围滑块](/arc/lens-range)，带数据分布直方图请使用 [范围直方图滑块](/arc/range-histogram-slider)。
- **必须键盘输入精确数值**：如税率、折扣或数量，请使用 [数字输入框](/arc/number-field)。
- **只读的系统进度展示**：请使用 [进度条](/arc/progress)。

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

<ElasticSlider Label="音量"
               Value="@_volume.Value"
               ValueChanged="v => _volume.Value = v"
               ValueCommitted="v => SaveVolume(v)"
               StartIcon="@ArcIcons.Minus"
               EndIcon="@ArcIcons.Volume2"
               ValueFormatter="v => $\"{v:0}%\"" />

@code {
    readonly State<double> _volume = new(40);
    void SaveVolume(double v) { }
}
```

### 编程式 C# 用法

```csharp
var brightness = new ElasticSlider
{
    Label = "屏幕亮度",
    Minimum = 0,
    Maximum = 100,
    SmallChange = 1,
    DefaultValue = 50,
    StartIcon = ArcIcons.Moon,
    EndIcon = ArcIcons.Sparkles,
    Marks =
    [
        new SliderMark(0, "关闭"),
        new SliderMark(50, "50"),
        new SliderMark(100, "最大"),
    ],
    ValueChanged = v => PreviewBrightness(v),
    ValueCommitted = v => SaveBrightness(v),
};
```

### 结构说明

1. **标题与读数行**（`Label`、`IsValueVisible`）：左侧显示可截断标题，右侧通过 `DrawingSurface` 绘制等宽数字读数；拖动滑块出现浮动气泡时，读数会平滑淡出避免重复。
2. **首尾图标**（`LeadingIcon`/`StartIcon`、`TrailingIcon`/`EndIcon`）：位于轨道两侧的可选 16 px 图标，在越界拉伸时向外平移并轻微放大。
3. **弹性轨道与手柄**：默认 `8` px 厚的轨道与 `24` px 直径的立体手柄，全部在 `DrawingSurface` 上零 DOM 重建绘制。
4. **浮动数值气泡**（`IsBubbleVisible`）：拖动或键盘操作时悬浮在手柄上方，由柔和弹簧跟随并随拖动速度倾斜最多 11 度。
5. **档位刻度与标签行**（`Marks`）：轨道上绘制 `4` px 刻度点，带文本的刻度在轨道下方生成可直接点击的标签。

### 磁性档位

向 `Marks` 添加 `SliderMark` 即可在拖动经过 7 px 范围内时产生磁性吸附效果：手柄会自动卡入刻度并伴随刻度点弹出动画（`1 -> 2.1 -> 1`）。带有 `Label` 的刻度会在轨道下方打印可点击文本，点击后立即跳转并触发 `ValueCommitted`。

<Demo name="Detents" />

### 步长与格式化

`SmallChange`（别名 `Step`，默认 `1`）指定拖动与方向键吸附步长，`LargeChange`（别名 `LargeStep`）控制 `Shift+方向键` 与 `PageUp`/`PageDown` 的大步长（默认为总跨度的十分之一）。`ValueFormatter` 同时格式化顶部读数、浮动气泡及无障碍朗读文本；不传 `Label` 的 `SliderMark` 只绘制无文字的静默吸附刻度点。

<Demo name="Steps and format" />

### 照片编辑器调节面板

在创意调色检查器中，可以将带标签的中性点档位（`-100`、`0`、`100`）、仅保留零点静默档位的对比度滑块，以及无刻度的图层不透明度滑块组合使用。建议将实时预览绑定到 `ValueChanged`，而把持久化或网络保存放在松手/按键提交时才触发一次的 `ValueCommitted` 中。

<Demo name="Photo editor adjustments" />

### 禁用状态

设置 `Disabled = true`（或 `IsEnabled = false`）后，控件以 50% 不透明度显示、鼠标呈现禁用光标、移出 Tab 焦点顺序，并忽略所有指针与键盘输入。

<Demo name="Disabled" />

## 动效

- 拖过轨道两端时，轨道最多拉伸 26 px 并同步变细（`-32%`）以保持视觉体积守恒，松手后继承释放速度以弹簧动画弹回（`0.5 s`，弹性系数 `0.42`）。
- 按下时手柄放大至 `1.28x`、轨道加粗 `+45%`；浮动数值气泡带柔和缩放与微倾角度（最大 11 度）尾随手柄。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 由 `UIClock` 驱动全套弹簧与绘制动画，**Reduced** 移除拉伸、摇摆与刻度弹出并退化为短淡入淡出，**Off** 立即完成跳转。

## 无障碍与键盘

- 交互轨道宿主的语义角色为 `role="slider"`，具备 `aria-orientation="horizontal"`、`aria-valuemin`、`aria-valuemax`、`aria-valuenow`、`aria-valuetext`（使用 `ValueFormatter` 格式化）、`aria-label` 与禁用态 `aria-disabled`。
- 顶部读数与下方刻度标签行均标记 `aria-hidden="true"`，避免屏幕阅读器重复播报数值。
- 焦点环仅在键盘导航时显现，鼠标点击操作后不会残留多余焦点环。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowRight` / `ArrowUp` | 按 `Step`（`SmallChange`）增大数值并触发 `ValueCommitted`。 |
| `ArrowLeft` / `ArrowDown` | 按 `Step`（`SmallChange`）减小数值并触发 `ValueCommitted`。 |
| `Shift+方向键` / `PageUp` / `PageDown` | 按 `LargeChange`（默认总跨度的 1/10）增减数值。 |
| `Home` / `End` | 跳转至 `Min`（`Minimum`）或 `Max`（`Maximum`）；在极限处继续按键会触发轨道轻撞弹性反馈而不改值。 |

## API 参考

`ElasticSlider` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | 受控模式下的当前数值；省略则为非受控模式。 |
| `DefaultValue` | `double?` | `null` | 非受控模式下的初始数值（默认取 `Min`）。 |
| `ValueChanged` | `Action<double>?` | `null` | 拖动、键盘步进或点击刻度导致数值变化时持续触发。 |
| `ValueCommitted` | `Action<double>?` | `null` | 松手、按键改值或点击刻度标签时触发一次的提交回调。 |
| `Min` | `double` | `0` | 轨道允许的最小值边界。 |
| `Minimum` | `double` | `0` | `Min` 的别名属性。 |
| `Max` | `double` | `100` | 轨道允许的最大值边界。 |
| `Maximum` | `double` | `100` | `Max` 的别名属性。 |
| `Step` | `double` | `1` | 拖动与方向键吸附的最小步长增量。 |
| `SmallChange` | `double` | `1` | `Step` 的别名属性。 |
| `LargeChange` | `double?` | `null` | `Shift+方向键` 与 `PageUp`/`PageDown` 的步长（默认按步长网格对齐到 1/10 量程）。 |
| `LargeStep` | `double?` | `null` | `LargeChange` 的别名属性。 |
| `Label` | `string?` | `null` | 显示在轨道上方的标题文本，同时作为滑块的无障碍名称。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 格式化读数、浮动气泡及无障碍朗读文本。 |
| `IsValueVisible` | `bool` | `true` | 是否在标题右侧显示数值读数（浮动气泡显现时会自动淡出）。 |
| `IsBubbleVisible` | `bool` | `true` | 拖动或按键时是否在手柄上方显示随速度倾斜的浮动数值气泡。 |
| `ThumbDiameter` | `double` | `24` | 手柄圆盘直径（逻辑像素，按住时放大至 `1.28x`）。 |
| `TrackThickness` | `double` | `8` | 轨道厚度（逻辑像素，按下时增厚 `+45%`，最大拉伸时变细 `-32%`）。 |
| `LeadingIcon` | `SvgDocument?` | `null` | 轨道左侧前置图标，向左越界拉伸时向外推动。 |
| `StartIcon` | `SvgDocument?` | `null` | `LeadingIcon` 的别名属性。 |
| `TrailingIcon` | `SvgDocument?` | `null` | 轨道右侧后置图标，向右越界拉伸时向外推动。 |
| `EndIcon` | `SvgDocument?` | `null` | `TrailingIcon` 的别名属性。 |
| `Marks` | `IReadOnlyList<SliderMark>?` | `null` | 轨道磁性档位列表（7 px 吸附半径），带文本的档位会在轨道下方显示可点击标签。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互、移出 Tab 顺序并降至 50% 不透明度。 |
| `IsEnabled` | `bool` | `true` | `Disabled` 的反向布尔别名属性。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

## 配套类型

### `SliderMark`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | 档位刻度在 `[Min, Max]` 刻度上的数值位置。 |
| `Label` | `string?` | `null` | 轨道下方显示的可选标签文本；为 null 或空时仅渲染无文字的静默刻度点。 |

## 相关组件

- [滑块](/arc/slider)：无越界拉伸、适合表单与列表行堆叠的轻量滑块。
- [透镜范围滑块](/arc/lens-range)：带局部放大刻度、磁性预设点与融合气泡的双滑块范围控件。
- [范围直方图滑块](/arc/range-histogram-slider)：在双滑块上方集成实时数据分布直方图的范围筛选控件。
- [刻度尺滑块](/arc/ruler-slider)：围绕中心固定指针高精度横向滑动的卷尺滑块。
- [数字输入框](/arc/number-field)：支持直接键入精确数值与步进按钮的表单输入控件。

## 源码

- `src/AwA.Arc.Primitives/Sliders/ElasticSlider.cs`
- `src/AwA.Arc.Primitives/Sliders/ElasticSlider/SliderMark.cs`
- NuGet 包：`AwAUI.Arc`
