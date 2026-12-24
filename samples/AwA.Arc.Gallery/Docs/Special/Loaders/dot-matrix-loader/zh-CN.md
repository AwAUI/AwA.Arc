---
title: "点阵加载器"
summary: "六种点阵图案加载器：等待时播放动态图案，传入进度后按同一图案顺序平滑填充，完成时由圆点绘出对勾或叉号。"
---

<Demo name="DotMatrixLoader" />

## 何时使用

`DotMatrixLoader` 在固定尺寸的正方形 LED 点阵（默认 `7 × 7`，可配 `5` 到 `15`）中呈现操作从等待到完成的完整生命周期。当 `Progress` 为 `null`（不确定进度）时，它播放六种标志性图案之一（`Wave`、`Spiral`、`Rain`、`Ripple`、`Snake` 或 `Scan`）或自定义 `CustomPattern`；一旦传入确定进度 `Progress`（`0..1`），圆点会无缝衔接进该图案对应的填充顺序——`Wave` 自左向右逐列推进、`Spiral` 顺时针扫描、`Rain` 自底向上蓄满、`Ripple` 自中心向外扩散为圆盘、`Snake` 由外向内逐圈收拢、`Scan` 自上而下逐行填满。当 `Status` 变为 `Success` 或 `Error` 时，非图标圆点从中心淡出，剩余圆点沿笔画绘制对勾或带阻尼水平抖动的叉号。

- **同步、索引、上传或模型推理卡片**：初期进度未知，随后流式接收百分比进度并落定为明确结果。
- **空状态、启动面板与紧凑状态徽章**：相比普通旋转圈，几何点阵更具质感与辨识度。
- **可复用的请求指示器**：在同一占位内循环切换 `Idle`、`Loading`、`Success` 与 `Error`，绝不引发布局跳动。

## 何时不用

- **14–20 px 的极小行内按钮图标**：低于约 28 px 时单个圆点难以分辨，请改用 [变形加载器](/arc/morph-loader)。
- **卡片或列表的内容骨架占位**：请使用 [骨架屏](/arc/skeleton) 或 [骨架变形](/arc/skeleton-morph)。
- **需要明确步骤说明的宽条形进度展示**：请使用 [进度条](/arc/progress)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

选定 `Variant`，并由异步任务驱动 `Status` 与可选的 `Progress`。总量未知前保持 `Progress` 为 `null`；传入 `0..1` 后，点阵会直接从当前运动位置平滑过渡至对应填充顺序，不会跳变。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<DotMatrixLoader Variant="DotMatrixLoaderVariant.Spiral"
                 Size="64"
                 ShowLabel="true"
                 Label="Syncing workspace"
                 SuccessLabel="Synced"
                 ErrorLabel="Sync failed"
                 Status="@_status"
                 Progress="@_progress" />
```

### 编程式 C#

```csharp
using AwA.Arc.Special;

var syncLoader = new DotMatrixLoader
{
    Variant = DotMatrixLoaderVariant.Spiral,
    SizePreset = DotMatrixLoaderSize.Large,
    DotShape = DotMatrixDotShape.Circle,
    ShowLabel = true,
    LabelPlacement = DotMatrixLabelPlacement.Right,
    Label = "Syncing workspace",
    SuccessLabel = "Synced",
    ErrorLabel = "Sync failed",
    OnSettled = e =>
    {
        statusText = e.Status == DotMatrixLoaderStatus.Success ? "Up to date" : "Retry sync";
    },
};
```

### 图案与填充顺序

| 图案 | 不确定态动效 | 确定态填充顺序（`Progress` 0 → 1） |
| --- | --- | --- |
| `Wave` | 斜向波浪横穿点阵 | 自左向右逐列填充 |
| `Spiral` | 双旋臂绕中心旋转 | 像时钟指针般从 12 点顺时针扫过 |
| `Rain` | 各列以独立速度落下光雨拖尾 | 自底向上逐行蓄满 |
| `Ripple` | 同心波纹自中心向外扩散 | 自中心向外生长为圆盘 |
| `Snake` | 多条贪吃蛇沿同心方环交替绕行 | 由最外圈向中心逐圈收拢 |
| `Scan` | 水平扫描光束带余晖上下往返 | 像打印机一样自上而下逐行填满 |

### 尺寸、点形与颜色

通过 `SizePreset`（`Small` = 32 px、`Medium` = 48 px、`Large` = 64 px、`ExtraLarge` = 96 px）或显式设置 `Size` 控制尺寸；通过 `GridSize`（`5..15`）、`DotShape`（`Circle`、`RoundedSquare`、`Square`）、`MinDotRadiusRatio`、`MaxDotRadiusRatio` 与 `GlyphDotRadiusRatio` 调整矩阵质感。

活跃圆点默认使用主题 `Accent` 令牌（`AccentColor`），结果态在 240 ms 内通过 OKLab 色彩空间平滑渐变至 `Success`（`SuccessColor`）或 `Danger`（`ErrorColor`）。可通过 `InactiveColor` 与 `TrackOpacity` 调节背景轨道点；开启 `ShowLabel = true` 配合 `LabelPlacement`（`Bottom` 或 `Right`）与 `LabelGap` 可在点阵旁显示当前状态标签。

### 最佳实践

- 在同一产品中保持统一的 `Variant`，让用户形成一致的进度预期。
- 当加载器位于已自行播报状态的按钮或面板内时，将 `IsDecorative` 设为 `true`。
- 重试时直接复用同一实例：将 `Status` 切回 `Loading` 会将对勾或叉号圆点平滑释放回活跃图案。

## 动效

- 切换 `Variant`、从不确定态交接到确定态 `Progress`、推进填充序号以及进出 `Idle` 均由临界阻尼弹簧驱动，全程零堆分配且零 DOM 重建。
- 进入 `Success` 或 `Error` 时，非图标圆点在 130 ms 内自中心向外淡出，图标圆点沿笔画依次落位（对勾间隔 45 ms、叉号间隔 30 ms）并带有约 8% 轻弹；`Error` 在 60 ms 停顿后附加 420 ms 阻尼水平抖动，颜色在 240 ms 内于 OKLab 空间过渡。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevel`）：**Full** 运行 60 fps 完整图案与结果笔画绘制；**Reduced** 在 `Loading` 期间停留在代表性姿态并平滑呼吸透明度，结果态立即切换且不抖动；**Off** 立即展示静态图案与结果。

## 无障碍与键盘

- 被动状态指示器（`DrawingSurface` 不接收指针命中），不参与键盘焦点导航。
- 在 `Loading` 或 `Idle` 状态下根节点暴露 `role="progressbar"`，附带 `aria-valuemin="0"`、`aria-valuemax="100"`、进度百分比 `aria-valuenow` / `aria-valuetext`（设置 `Progress` 时）以及 `aria-live="off"`，避免同屏多个加载器产生播报干扰。
- 进入 `Success` 或 `Error` 时切换为 `role="img"` 与 `aria-live="polite"`，播报 `SuccessLabel` 或 `ErrorLabel`，并通过清晰图形与颜色双重区分结果。
- 将 `IsDecorative` 设为 `true` 时输出 `role="none"` 与 `aria-hidden="true"`。

## 响应式与性能说明

- 当 `ShowLabel = false` 时控件严格占据 `Size × Size` 正方形，在图案、进度与结果切换时绝不引发布局偏移。
- 处于 `Idle`、结果已落定或组件卸载时，`UIClock` 计时器自动停止。

## API 参考

`DotMatrixLoader` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Variant` | `DotMatrixLoaderVariant` | `DotMatrixLoaderVariant.Wave` | 不确定态图案及确定态 `Progress` 的填充顺序。 |
| `Status` | `DotMatrixLoaderStatus` | `DotMatrixLoaderStatus.Loading` | 当前状态（`Loading`、`Success`、`Error` 或 `Idle`）。 |
| `Progress` | `double?` | `null` | 确定进度（`0..1`）；为 `null` 时播放不确定态图案。 |
| `Size` | `float` | `48` | 正方形点阵的逻辑像素宽高（显式设置时覆盖 `SizePreset`）。 |
| `SizePreset` | `DotMatrixLoaderSize` | `DotMatrixLoaderSize.Medium` | 命名尺寸预设（`Small` 32、`Medium` 48、`Large` 64、`ExtraLarge` 96 px）。 |
| `GridSize` | `int` | `7` | 每行与每列的点数（限制在 `5..15`）。 |
| `DotShape` | `DotMatrixDotShape` | `DotMatrixDotShape.Circle` | 每个点阵单元绘制的形状（`Circle`、`RoundedSquare`、`Square`）。 |
| `AccentColor` | `Color?` | `null` | 加载与空闲时的圆点颜色；`null` 使用主题 `Accent`。 |
| `SuccessColor` | `Color?` | `null` | `Success` 状态对勾颜色；`null` 使用主题 `Success`。 |
| `ErrorColor` | `Color?` | `null` | `Error` 状态叉号颜色；`null` 使用主题 `Danger`。 |
| `InactiveColor` | `Color?` | `null` | 可选背景轨道点颜色；`null` 时以 `TrackOpacity` 复用前景色。 |
| `TrackOpacity` | `double?` | `null` | 非活跃轨道点的基础透明度覆盖（浅色默认 `0.13`，深色 `0.16`）。 |
| `MinDotRadiusRatio` | `double` | `0.15` | 非活跃点半径占单元格间距的比例。 |
| `MaxDotRadiusRatio` | `double` | `0.34` | 加载态活跃点半径占单元格间距的比例。 |
| `GlyphDotRadiusRatio` | `double` | `0.36` | 结果对勾/叉号圆点半径占单元格间距的比例。 |
| `Label` | `string` | `"Loading"` | 加载时的无障碍名称；`ShowLabel` 为 true 时作为可见文本。 |
| `SuccessLabel` | `string` | `"Done"` | `Success` 状态的无障碍名称与可见文本。 |
| `ErrorLabel` | `string` | `"Failed"` | `Error` 状态的无障碍名称与可见文本。 |
| `IdleLabel` | `string` | `"Idle"` | `Idle` 状态的无障碍名称与可见文本。 |
| `ShowLabel` | `bool` | `false` | 是否在点阵旁或下方显示当前状态文本。 |
| `LabelPlacement` | `DotMatrixLabelPlacement` | `DotMatrixLabelPlacement.Bottom` | 可见状态文本位置（`Bottom` 或 `Right`）。 |
| `LabelGap` | `float` | `8` | 点阵与可见文本之间的逻辑像素间距。 |
| `IsDecorative` | `bool` | `false` | 对辅助技术隐藏加载器（`aria-hidden="true"`）。 |
| `CustomPattern` | `DotMatrixPatternEvaluator?` | `null` | 可选自定义逐点图案计算回调，覆盖内置图案算法。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖。 |
| `OnStatusChanged` | `Action<DotMatrixLoaderStatus>?` | `null` | `Status` 变化时触发（同时提供 `StatusChanged` 事件）。 |
| `OnSettled` | `Action<DotMatrixLoaderSettledEventArgs>?` | `null` | 结果图形绘制、抖动与变色全部完成后触发（同时提供 `Settled` 事件）。 |
| `OnReady` | `Action<DotMatrixLoader>?` | `null` | 组件挂载时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |

## 配套类型

### `DotMatrixLoaderVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Wave` | `0` | 斜向波浪横穿点阵；按列自左向右填充。 |
| `Spiral` | `1` | 双旋臂旋转；像时钟指针从 12 点顺时针扫过填充。 |
| `Rain` | `2` | 逐列独立雨滴光尾；像水槽自底向上填充。 |
| `Ripple` | `3` | 中心同心波纹；从中心向外扩张成圆盘填充。 |
| `Snake` | `4` | 沿同心环交替绕行的多条蛇形光带；由外向内逐圈填充。 |
| `Scan` | `5` | 带余晖的垂直往返扫描线；像打印机自上而下逐行填充。 |

### `DotMatrixLoaderStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Loading` | `0` | 运行中状态：播放 `Variant` 图案或按 `Progress` 填充。 |
| `Success` | `1` | 成功状态：以圆点沿笔画绘制对勾。 |
| `Error` | `2` | 失败状态：以圆点绘制叉号并伴随阻尼水平抖动。 |
| `Idle` | `3` | 静止空闲状态：显示均匀点阵且不运行帧循环。 |

### `DotMatrixLoaderSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑型 32 px 正方形点阵。 |
| `Medium` | `1` | 默认 48 px 正方形点阵。 |
| `Large` | `2` | 大号 64 px 正方形点阵。 |
| `ExtraLarge` | `3` | 超大号 96 px 正方形点阵。 |

### `DotMatrixDotShape`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Circle` | `0` | 利落的圆形 LED 圆点（默认）。 |
| `RoundedSquare` | `1` | 微圆角方形 LED 像素点。 |
| `Square` | `2` | 锐利方形 LED 像素点。 |

### `DotMatrixLabelPlacement`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Bottom` | `0` | 将可选状态标签居中置于点阵下方。 |
| `Right` | `1` | 将可选状态标签垂直居中置于点阵右侧。 |

### `DotMatrixLoaderSettledEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Status` | `DotMatrixLoaderStatus` | `—` | 当前静止展示的结果状态（`Success` 或 `Error`）。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 60 fps 图案动画、弹簧过渡与笔画绘制。 |
| `Reduced` | `1` | 减弱动效：加载时保持静态代表姿态并呼吸透明度，结果立即切换。 |
| `Off` | `2` | 关闭动效，静态展示点阵并立即切换结果图形。 |

## 相关组件

- [变形加载器](/arc/morph-loader)：适用于按钮与表格行内的 16–32 px 紧凑四笔画行内加载器。
- [进度条](/arc/progress)：适用于已知进度的线性数值进度条。
- [骨架屏](/arc/skeleton)：适用于页面布局加载时的静态或脉冲占位条。
- [骨架变形](/arc/skeleton-morph)：从占位骨架平滑伸展变形为真实内容块的容器。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/DotMatrixLoader.cs`
- NuGet 包：`AwAUI.Arc.Special`
