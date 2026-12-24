---
title: "滑块"
summary: "轻量级单值范围滑块，支持指针捕获拖拽、可选等宽数字读数以及完整键盘步进控制。"
---

<Demo name="Playground" />

## 何时使用

`Slider` 沿着水平轨道选择单个数值，适合数值相对位置比精确数字更直观的设置与过滤场景。凭借精简的节点结构与无重建拖拽快速路径，它非常适合表单、设置页以及同时包含多个滑块的紧凑面板。

- **百分比与阈值设置**：如告警阈值、并发限制或压缩质量等，填充轨道能够直观呈现当前占比。
- **多行堆叠的调节面板**：在混音器、批量设置行或密集检查器中并列使用多个滑块而不显得过于跳脱。
- **配合快捷预设按钮使用**：绑定 `Value` 与 `ValueChanged`，结合预设按钮一键跳转至常用档位。
- **附带内联数值显示**：设置 `ShowValue="true"` 在轨道右侧显示对齐的等宽数字（`tabular-nums`）读数。

## 何时不用

- **需要同时选择下限与上限的双滑块范围**：带磁性预设点请使用 [透镜范围滑块](/arc/lens-range)，带实时数据分布直方图请使用 [范围直方图滑块](/arc/range-histogram-slider)。
- **需要橡皮筋越界拉伸与磁性刻度档位反馈**：请使用 [弹性滑块](/arc/elastic-slider)。
- **宽跨度带物理单位的精细调节**：请使用 [刻度尺滑块](/arc/ruler-slider)。
- **必须精确键入数值**：请使用 [数字输入框](/arc/number-field) 或 [金额输入框](/arc/money-input)。
- **只读进度展示或二元开关**：请使用 [进度条](/arc/progress) 或 [开关](/arc/switch)。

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

<Slider Min="0"
        Max="100"
        Step="1"
        Value="@_volume.Value"
        ValueChanged="v => _volume.Value = v"
        ShowValue="true" />

@code {
    readonly State<double> _volume = new(64);
}
```

### 编程式 C# 用法

```csharp
var balanceSlider = new Slider
{
    Min = -50,
    Max = 50,
    Step = 5,
    DefaultValue = 0,
    ShowValue = true,
    ValueChanged = next => UpdateStereoBalance(next),
};
```

### 结构说明

1. **交互宿主**：占满可用宽度的 `role="slider"` 按钮（`h-7`，`touch-none`），负责指针捕获与键盘事件监听。
2. **轨道与填充**：`6px`（`h-1.5`）圆角轨道（`bg-control-track`），左侧延伸至手柄位置的强调填充条（`bg-control-fill`）。
3. **圆形手柄**：`22px`（`size-[22px]`）立体圆盘手柄（`bg-control-thumb`、`shadow-thumb`），居中跟随当前比例位置。
4. **可选右侧读数**（`ShowValue`）：独立的 `tabular-nums` 文本叶节点（`min-w-[2.5rem]`、`text-right`），实时拖动更新数值时不会触发外层滑块树重建。

### 预设联动与数值读数

通过 `Value` 与 `ValueChanged` 接入受控状态并开启 `ShowValue="true"`，即可让外部预设按钮与滑块读数保持双向同步。在非受控且未绑定 `ValueChanged` 时，拖动期间会通过命令式样式覆盖直接更新填充宽度、手柄位置与 `aria-valuenow`，并在松手时统一提交，保障流畅响应。

<Demo name="Presets & Readout" />

### 步长刻度与禁用状态

配置 `Min`、`Max` 与 `Step`（支持如 `-50` 到 `50`、步长 `10` 的正负区间），指针拖拽与方向键都会自动对齐步长网格。设置 `Disabled="true"` 会将控件降至 50% 不透明度、释放正在进行的指针捕获，并禁用所有指针与键盘交互。

<Demo name="Stepped & Disabled" />

## 动效

- 轨道悬停底色通过 CSS 平滑过渡（`transition-colors`），拖拽过程中填充宽度与手柄位置逐帧同步响应。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 与 **Reduced** 保留流畅的悬停和焦点样式过渡，**Off** 立即完成更新。

## 无障碍与键盘

- 交互按钮带有 `role="slider"`、`aria-orientation="horizontal"`、`aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与 `data-state`（`"idle"`、`"dragging"` 或 `"disabled"`）。
- 内部的视觉轨道与手柄层均标记 `aria-hidden="true"`。
- 当 `Slider` 未置于带标签的 `<FormItem>` 内时，请通过 `Rest` 传入描述性的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowRight` / `ArrowUp` | 按 `Step` 增大数值并触发 `ValueChanged`。 |
| `ArrowLeft` / `ArrowDown` | 按 `Step` 减小数值并触发 `ValueChanged`。 |
| `PageUp` / `PageDown` | 按 `(Max - Min)` 的 10% 并对齐到 `Step` 进行大步增减。 |
| `Home` / `End` | 直接跳转至 `Min` 或 `Max`。 |

## API 参考

`Slider` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | 受控模式下的当前数值，自动钳制在 `[Min, Max]` 内。 |
| `DefaultValue` | `double?` | `null` | 非受控模式下的初始数值（默认取 `Min`）。 |
| `ValueChanged` | `Action<double>?` | `null` | 拖拽或键盘步进改变数值时触发的回调。 |
| `Min` | `double` | `0` | 滑块允许的最小值。 |
| `Max` | `double` | `100` | 滑块允许的最大值。 |
| `Step` | `double` | `1` | 指针拖拽与方向键步进对齐的步长增量。 |
| `ShowValue` | `bool` | `false` | 是否在轨道右侧显示等宽数字（`tabular-nums`）数值标签。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互并将控件降至 50% 不透明度。 |
| `Class` | `string?` | `null` | 合并到根元素的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

## 相关组件

- [弹性滑块](/arc/elastic-slider)：带越界拉伸回弹与磁性档位刻度的 Arc 标志性滑块。
- [透镜范围滑块](/arc/lens-range)：带局部放大刻度、磁性预设点与融合气泡的双滑块范围控件。
- [范围直方图滑块](/arc/range-histogram-slider)：在双滑块上方集成实时数据分布直方图的范围控件。
- [刻度尺滑块](/arc/ruler-slider)：围绕固定中心指针高精度滑动的水平卷尺滑块。
- [数字输入框](/arc/number-field)：带加减步进按钮的精确数字输入控件。

## 源码

- `src/AwA.Arc.Primitives/Sliders/Slider.cs`
- NuGet 包：`AwAUI.Arc`
