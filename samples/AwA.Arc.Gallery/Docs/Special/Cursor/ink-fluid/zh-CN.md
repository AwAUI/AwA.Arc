---
title: "Ink fluid"
summary: "前景内容背后的实时二维稳定流体水彩墨水模拟：指针划动搅出随扩散褪向中性色的强调色墨缕，无人操作时由柔和环境搅动保持流动。"
---

<Demo name="InkFluid" />

## 何时使用

`InkFluid` 在任意前景 `Children` 或 `Child` 下方运行实时的 CPU 二维欧拉稳定流体（stable fluids）模拟。移动指针会搅入由 `AccentInkColor`（默认主题 `Accent`）与中性 `InkColor`（默认主题 `Foreground`）调和而成的柔和墨水；墨缕通过涡度约束形成卷曲漩涡，在扩散过程中从强调色逐渐转为中性灰并在数秒后消散。停止移动指针 1.2 秒后（`IsAmbient="true"`），缓慢的李萨如（Lissajous）环境搅动会让画布保持轻柔流动，绝不显得僵硬。

- **落地页首屏与登录界面**：无需重型视频资源，即可营造平静而富有生机的动态背景。
- **空状态与等待页面**：通过无染色（`Tint="0"`）、低浓度（`Intensity`）与 `Quality="Low"` 打造细腻克制的背景质感。

## 何时不用

- **数据表格、复杂表单或分析仪表板背后**：数据底部的有机流动会分散阅读注意力。
- **同一页面同时摆放多个实例**：每个 `InkFluid` 均独立运行一套流体求解器。
- **深色墨水叠加低对比度小字**：请适度控制 `Intensity`，确保前景文本始终具备充足可读对比度。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Motion 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Special

<InkFluid MinHeight="440" Intensity="0.5" Tint="0.8" Force="0.5" Class="w-full">
    <div class="flex flex-col items-center gap-2 text-center px-6">
        <text class="text-2xl font-semibold text-foreground">Calm until you move</text>
        <text class="text-sm text-secondary">轻移指针即可搅动柔和的强调色与中性色墨水。</text>
    </div>
</InkFluid>
```

### C# 代码用法与参数调优

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var fluid = new InkFluid
{
    Label = "首屏水墨背景",
    MinHeight = 320f,
    Intensity = 0.65,
    Tint = 0.9,
    Force = 0.7,
    Quality = InkFluidQuality.Medium,
    IsAmbient = true,
    IsInteractive = true,
    Class = "w-full",
    Child = new Text("Quiet surface") { Class = "text-xl font-medium text-foreground" },
};
```

### 墨水参数、网格质量与环境流动

- **视觉调优（`Intensity`、`Tint`、`Force`）**：三者取值范围均为 `0..1`。`Intensity`（默认 `0.5`）控制最大不透明度上限（即使设为 `1.0` 也分别限制在浅色 ~34% / 深色 ~42%，保护前景文本对比度）；`Tint`（默认 `0.8`）控制新注入墨水中强调色的占比；`Force`（默认 `0.5`）调节指针移动对流场的推动力度。
- **模拟精度（`Quality`）**：支持 `Low`（短边 96 速度网格 / 192 墨水网格）、`Medium`（128 / 256，默认）与 `High`（192 / 384）。宽高比超过 2.5:1 的超宽或超高横幅会自动缩减短边格数，确保 CPU 开销不超过 2.5:1 卡片。
- **环境与交互开关**：`IsAmbient`（默认 `true`）在停止移动 1.2 秒后启动缓慢李萨如搅动；`IsInteractive`（默认 `true`）允许指针滑动实时搅动流体。

## 结构与状态

1. **流体画布**（`DrawingSurface`）：不可点击拦截（`pointer-events-none`、`aria-hidden="true"`），通过双缓冲预乘 `BGRA8888` 位图配合线性采样平滑缩放渲染。
2. **前景内容层**（`Children` / `Child` / `Content`）：居中叠放在画布之上（`z-10`），内部按钮、链接与交互组件照常工作。
3. **根容器**：使用捕获阶段指针事件感知指针轨迹，并在容器尺寸稳定 120 ms 后防抖重建流体求解网格。

### 内容准则

将前景内容保持居中精简，四周留出空白以展现墨水卷曲扩散层次。避免把组件放进尺寸每帧连续变化的动画容器中，因为每次尺寸变更都会触发网格重建。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **欧拉稳定流体求解器**：采用半拉格朗日平流、涡度约束保留小尺度卷曲以及 20 步压力投影求解，并结合墨水梯度柔光着色在 CPU 流畅运行；触屏上仅在手指按住时搅动，不影响页面上下滚动。
- **自适应步调与空闲自动停帧**：关闭 `IsAmbient` 后，待残留墨水完全消散（`TotalInk <= 0.5`）即自动停止帧循环以节省算力。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用实时流体仿真；**Reduced** 与 **Off**（在 `IsAmbient` 为 `true` 时）预先合成并缓存一帧确定性的 140 步静态纹理并停止帧循环。全程零每帧 DOM 重建。

## 无障碍与键盘

- 流体位图画布标记 `aria-hidden="true"`，不参与键盘聚焦与指针命中；前景 `Children` 保留原有焦点顺序、标签与文本对比度。
- 外层容器设置 `role="group"` 与来自 `Label` 的 `aria-label`（若 `Label` 为空则省略标签）。

## API 参考

`InkFluid` 公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentInkColor` | `Color?` | `null` | 强调色墨水颜色；默认跟随主题 `Accent`。 |
| `Force` | `double` | `0.5` | 指针移动搅动流体的推力强度（`0..1`）。 |
| `Height` | `float?` | `null` | 可选固定高度（逻辑像素）；为 `null` 时由 `MinHeight` 与内容决定。 |
| `InkColor` | `Color?` | `null` | 中性墨水颜色；默认跟随主题 `Foreground`。 |
| `Intensity` | `double` | `0.5` | 墨水最大浓度/深浅（`0..1`），内部设有柔和上限以保护文字可读性。 |
| `IsAmbient` | `bool` | `true` | 是否在指针静止 1.2 秒后启用缓慢李萨如环境搅动。 |
| `IsInteractive` | `bool` | `true` | 是否允许指针移动与拖动搅动流体。 |
| `Label` | `string` | `"Ink fluid"` | 根容器的无障碍分组名称。 |
| `MaxWidth` | `float?` | `null` | 可选最大宽度（逻辑像素）。 |
| `MinHeight` | `float?` | `240` | 最小高度（逻辑像素）。 |
| `Quality` | `InkFluidQuality` | `InkFluidQuality.Medium` | 流体速度网格与墨水网格分辨率预设（`Low`、`Medium`、`High`）。 |
| `Tint` | `double` | `0.8` | 新注入墨水中采用强调色的比例（`0..1`），扩散时逐渐转向中性色。 |
| `Width` | `float?` | `null` | 可选固定宽度（逻辑像素）；为 `null` 时自适应容器宽度。 |
| `Child` | `Node?` | `null` | 当 `Children` 为空时渲染在流体之上的单个前景子元素。 |
| `Content` | `Node?` | `null` | `Child` 的别名属性。 |
| `Children` | `NodeList?` | `null` | 叠放在流体画布之上（`z-10`）的前景子元素集合。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 附加到根容器的内联 CSS 样式。 |

## 配套类型

### `InkFluidQuality` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Low` | `0` | 短边 96 个速度网格与 192 个墨水网格（适合小面积区域或低功耗设备）。 |
| `Medium` | `1` | 短边 128 个速度网格与 256 个墨水网格（默认均衡档位）。 |
| `High` | `2` | 短边 192 个速度网格与 384 个墨水网格，呈现更细腻的流体卷曲细节。 |

## 相关组件

- [点阵网格 (Dot grid)](/arc/dot-grid)：更轻量的几何点阵交互背景。
- [引力井 (Gravity well)](/arc/gravity-well)：随指针弯曲并对点击产生冲击波的方块网格。
- [图片轨迹 (Image trail)](/arc/image-trail)：随指针移动留下图片画框轨迹的平面。
- [轨迹画板 (Cursor trail draw)](/arc/cursor-trail-draw)：支持压感/速度笔迹与图形吸附的交互白板。

## 源码

- `src/AwA.Arc.Special.Motion/Cursor/InkFluid.cs`
- NuGet 包：`AwAUI.Arc.Special`
