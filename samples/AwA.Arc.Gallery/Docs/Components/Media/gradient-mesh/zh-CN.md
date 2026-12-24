---
title: "网格渐变"
summary: "交互式线性光网格渐变编辑器与氛围背景渲染器，支持拖拽色点、20 秒利萨如漂移、胶片颗粒、OKLab 色彩形变与 CSS/PNG 导出。"
---

<Demo name="Preview" />

## 何时使用

`GradientMesh` 将直接操控的多点网格渐变编辑器与零装饰的实时背景渲染器合二为一。各个色点自底向上以平滑步进（smoothstep）椭圆径向色斑在线性光空间中叠画于 `BaseColor` 之上，辅以确定性的三角分布胶片颗粒与 20 秒无缝利萨如（Lissajous）漂移轨迹。

- **创意工具与主题工作室**：让用户在画布上直接拖动 44 px 手柄、滚轮调节扩散范围 `Spread`、从 `Palette` 色板或 HSV/十六进制取色器选色、随机生成配色方案，并直接导出可用于生产的 CSS 或 24 位 RGB PNG 图片。
- **首屏横幅与展示卡片**：将 `Mode` 设为 `GradientMeshMode.Background`，移除手柄、边框与悬浮毛玻璃检查器，让渐变边到边铺满容器背景。
- **随状态呼吸的氛围层**：在 `Background` 模式下动态切换 `Points`、`BaseColor` 或预设方案（`GradientMeshPreset`），各色点会在 OKLab 色彩空间中平滑插值形变。
- **预设品牌配色生成**：内置八套精选预设（Warm Editorial、Aurora、Sunset、Ocean、Velvet、Botanical Silk、Kyoto Dawn、Cobalt Atelier），支持实时预览与无依赖 PNG/CSS 导出。

## 何时不用

- **简单的双色线性或径向渐变底纹**：使用普通 CSS 渐变或工具类更加轻量。
- **真实摄影画面或视频背景**：请使用[插画](/arc/illustration)或[视频播放器](/arc/video-player)。
- **需要精确读数的数据可视化**：网格渐变表达情绪与氛围而非定量数值，展示数据请使用[柱状图](/arc/bar-chart)或[热力图](/arc/heatmap)。
- **可自由漫游的图片灵感板**：请使用[无限情绪板](/arc/infinite-moodboard)。

## 用法

安装 `AwAUI.Arc.GradientMesh`，并在应用启动时注册 Arc 主题令牌与网格渐变控件：

```bash
dotnet add package AwAUI.Arc.GradientMesh
```

```csharp
ArcTheme.Register();
AwA.Arc.GradientMesh.ArcGradientMeshControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.GradientMesh

<GradientMesh Label="Hero gradient mesh"
              Mode="GradientMeshMode.Editor"
              Grain="0.3"
              IsAnimated="true"
              Speed="1"
              MaxPoints="8" />
```

### C# 编程控制与导出

可直接设置 `BaseColor`、`Points`、`Grain`、`IsAnimated`、`Speed`、`IsPaused` 与 `SelectedPointIndex`，或调用 `AddPoint`、`RemovePoint`、`Randomize`、`ApplyPreset`、`GetSnapshot`、`ExportCss` 与 `ExportPngBytes` 等命令式 API：

```csharp
using AwA.Arc.GradientMesh;
using AwAUI.Graphics;

var mesh = new GradientMesh
{
    BaseColor = Color.Parse("#0B1026"),
    Grain = 0.28,
    Speed = 0.7,
    Points =
    [
        new GradientMeshPoint(Color.Parse("#1D4ED8"), 0.16, 0.22, 0.72, "Cobalt"),
        new GradientMeshPoint(Color.Parse("#14B8A6"), 0.84, 0.24, 0.68, "Teal"),
        new GradientMeshPoint(Color.Parse("#8B5CF6"), 0.78, 0.82, 0.62, "Violet"),
        new GradientMeshPoint(Color.Parse("#6EE7B7"), 0.20, 0.80, 0.56, "Mint"),
    ],
    OnChanged = snapshot => SaveDesign(snapshot),
    OnExported = (format, css, pngBytes) => LogExport(format, css, pngBytes),
};

string css = mesh.ExportCss();
byte[] png = mesh.ExportPngBytes(width: 2400, height: 1600);
```

## 示例

### 背景模式

设置 `Mode="GradientMeshMode.Background"` 后，渐变会边到边填满容器，不显示手柄、边框与悬浮检查器，不拦截指针输入，对辅助技术隐藏，并在切换调色板时于 OKLab 空间平滑过渡色点。

<Demo name="Background mode" />

```xml
@using AwA.Arc.GradientMesh

<div class="relative h-80 overflow-hidden rounded-panel">
    <GradientMesh Mode="GradientMeshMode.Background"
                  Grain="0.28"
                  Speed="0.7" />
    <div class="relative z-10 flex h-full items-center justify-center p-8">
        <span class="text-2xl font-medium text-white">Atmosphere that moves with your layout.</span>
    </div>
</div>
```

### 精选预设与实时导出

体验全部八套官方精选配色方案（Warm Editorial、Aurora、Sunset、Ocean、Velvet、Botanical Silk、Kyoto Dawn、Cobalt Atelier），支持 OKLab 槽位形变、手柄微调以及 CSS 与 24 位 RGB PNG 实时导出检查。

<Demo name="Curated presets & live export" />

### 编辑交互

在默认的 `Mode="GradientMeshMode.Editor"` 下：

- **拖动**任意 44 px 色点手柄移动色斑；按住期间该点的自身漂移会平滑静置，松手后自然回到轨道。
- **双击**画布空白处可在该位置新增色点（受 `MaxPoints` 限制，范围 `2–8`）；**单击**画布空白处可选中底色 `BaseColor`（`SelectedPointIndex = -1`）。
- 在手柄上**滚动鼠标滚轮**可放大或收紧该点的 `Spread`，画布会绘制虚线扩散范围椭圆作为预览。
- 通过**悬浮毛玻璃检查器**可切换编辑点与 `BaseColor`，从 `Palette`（默认 9 个命名色卡）或自定义 HSV/十六进制取色器选色，调节 `Spread` 与 `Grain`，开关 `Drift`（`IsAnimated`），删除色点（最少保留 2 个），点击 `Randomize`、**Copy CSS** 或 **Save PNG**。
- 将 `Hint` 设为 `""` 可隐藏画布上的操作引导胶囊。

### 结构与状态

1. **矢量绘制表面**：在线性光空间叠画径向椭圆色斑与确定性胶片颗粒（`Grain` `0–1`）。
2. **色点手柄**：`44 px` 触控热区的圆形手柄，选中点带有 `AccentColor` 高亮环，悬停或拖动时展示虚线影响范围圈。
3. **悬浮毛玻璃检查器**：集成目标切换、`Palette` 色板、HSV/十六进制取色面板、`Spread`/`Grain` 滑块、`Drift` 开关、`Randomize`、**Copy CSS** 与 **Save PNG**。开启 `ReduceTransparency="true"` 时会自动切换为不透明表面。

### 组合与外壳属性

`GradientMesh` 会将 `Class` 合并到根容器，并通过 `Rest` 透传未匹配的 HTML/UI 属性。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **临界阻尼物理模拟与利萨如漂移**：共享时钟驱动位置、扩散、绽放弹簧、OKLab 色彩追随以及 20 秒无缝利萨如漂移（每周期 `20 / Speed` 秒），每帧仅触发 `DrawingSurface` 的 `InvalidatePaint()`，整个动画期间 `BuildCount` 保持恒定。
- **动效等级响应**：遵循 `ArcThemeManager.MotionLevel`；在 `Reduced` 或 `Off` 模式下会调用 `_sim.SnapAll()` 停止漂移并将色点、扩散与颜色立即就位。

## 无障碍与键盘

- **语义角色与实时播报**：在 `Editor` 模式下暴露 `img` 与 `radiogroup` 色板、`aria-checked`、`aria-valuemin`/`aria-valuemax`/`aria-valuenow` 滑块，并通过 `LastAnnouncement` 播报操作反馈；`Background` 模式下设置 `aria-hidden` 且不接收交互。
- **可读的色点名称**：为自定义 `GradientMeshPoint` 和 `GradientMeshSwatch` 填写清晰的 `Name`，方便读屏软件播报。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 按 `1%` 步长微调当前选中色点位置（`Shift` 为 `10%`，`Alt` 为 `0.25%`）。 |
| `+` / `=` / `]` | 将当前选中色点的 `Spread` 增大 `5%`。 |
| `-` / `_` / `[` | 将当前选中色点的 `Spread` 减小 `5%`。 |
| `Delete` / `Backspace` | 在剩余色点超过两个时删除当前选中色点。 |
| `Escape` | 切换选中底色 `BaseColor`（`SelectedPointIndex = -1`）。 |
| `Enter` / `Space` | 当选中底色时选中第一个色点。 |
| `PageUp` / `PageDown` | 在聚焦的滑块控件上按更大步长增减数值。 |

## 响应式与性能

- **零重构建渲染**：拖拽、滚轮调扩散、悬停与漂移循环只刷新画布绘制，不触发布局或节点树重建。
- **紧凑布局断点**：容器宽度低于 `640 px`（`CompactBreakpoint`）时，舞台切换为 `1:1` 比例，检查器停靠在下方并折行排布色板按钮以保证触控舒适度。

## API 参考

`GradientMesh` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `Theme Accent` | 当前选中色点手柄与色卡高亮环的颜色。 |
| `BaseColor` | `Color` | `#F8EFE4` | 绘制在所有径向色斑下方的底色。 |
| `Grain` | `double` | `0.3` | 确定性三角分布胶片颗粒强度，范围 `0`（无）到 `1`（最强）。 |
| `Height` | `float` | `0` | 绘图表面显式高度（设备无关像素，`0` 时按响应式比例自适应）。 |
| `Hint` | `string` | `"Drag a point to move it. Double click to add one."` | 画布上方的引导提示胶囊文案，设为 `""` 可隐藏。 |
| `IsAnimated` | `bool` | `true` | 是否启用 20 秒无缝利萨如漂移动画。 |
| `IsPaused` | `bool` | `false` | 暂时暂停漂移循环同时保留当前模拟状态。 |
| `Label` | `string` | `"Gradient mesh"` | 渐变编辑器的无障碍名称与分组标签。 |
| `MaxPoints` | `int` | `8` | 允许的最多色点数，钳制在 `2` 到 `8` 之间。 |
| `Mode` | `GradientMeshMode` | `GradientMeshMode.Editor` | 交互式编辑器（`Editor`）或铺满容器的纯背景模式（`Background`）。 |
| `ReduceTransparency` | `bool` | `false` | 将悬浮毛玻璃检查器切换为不透明表面。 |
| `SelectedPointIndex` | `int?` | `0` | 受控选中色点索引（`0..N-1`），或 `-1` 表示选中 `BaseColor`。 |
| `Speed` | `double` | `1` | 漂移循环速度倍率（每周期时长为 `20 / Speed` 秒）。 |
| `Width` | `float` | `0` | 绘图表面显式宽度（设备无关像素，`0` 时撑满父容器宽度）。 |
| `Palette` | `IReadOnlyList<GradientMeshSwatch>?` | `9 default swatches` | 检查器中展示的命名色卡列表。 |
| `Points` | `IReadOnlyList<GradientMeshPoint>?` | `5 default points` | 自底向上在线性光空间混合的色斑节点列表。 |
| `OnChanged` | `Action<GradientMeshValue>?` | `null` | 每次编辑完成后触发，传入不可变的 `GradientMeshValue` 快照。 |
| `OnExported` | `Action<GradientMeshExportFormat, string?, byte[]?>?` | `null` | 调用 `ExportCss()` 或 `ExportPngBytes()` 时触发。 |
| `SelectedPointIndexChanged` | `Action<int>?` | `null` | 选中的色点或底色发生变化时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `BuildCount` | `int` | `0` | 只读的 `Build()` 执行次数（漂移与拖拽期间保持不变）。 |
| `CurrentPhase` | `double` | `0` | 只读的当前归一化漂移相位 `[0, 1)`。 |
| `CurrentSelectedIndex` | `int` | `0` | 只读的当前选中色点索引（`-1` 表示底色）。 |
| `HasEdited` | `bool` | `false` | 只读标志，表示用户是否至少执行过一次编辑。 |
| `HoveredPointIndex` | `int` | `-1` | 只读的当前指针悬停色点索引，未悬停为 `-1`。 |
| `IsColorPickerOpen` | `bool` | `false` | 只读标志，表示 HSV/十六进制取色面板是否打开。 |
| `LastAnnouncement` | `string` | `""` | 最近一次生成给屏幕阅读器的无障碍播报文本。 |

## 配套类型

### `GradientMeshExportFormat`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Css` | `0` | 包含多层径向渐变、漂移关键帧及 SVG 噪点颗粒的独立 CSS 文本。 |
| `Png` | `1` | 按指定分辨率编码的纯托管 24 位 RGB PNG 字节数组。 |

### `GradientMeshMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Editor` | `0` | 完整交互编辑器，包含可拖动手柄、毛玻璃悬浮检查器、提示胶囊与 CSS/PNG 导出。 |
| `Background` | `1` | 边到边铺满容器的纯实时动态渐变背景，不带手柄、检查器或外框装饰。 |

### `GradientMeshPoint`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 分配给该色点的唯一标识符。 |
| `Name` | `string?` | `—` | 用于无障碍播报的颜色名称。 |
| `Color` | `Color` | `—` | 在线性光空间混合的色斑颜色。 |
| `X` | `double` | `—` | 归一化水平坐标（`0.0–1.0`）。 |
| `Y` | `double` | `—` | 归一化垂直坐标（`0.0–1.0`）。 |
| `Spread` | `double` | `—` | 归一化径向扩散范围（`0.15–1.2`）。 |
| `Hex` | `string` | `—` | `Color` 对应的十六进制 CSS 字符串。 |

### `GradientMeshSwatch`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 色卡按钮的显示名称与无障碍标签。 |
| `Color` | `Color` | `—` | 应用到目标色点或 `BaseColor` 的颜色值。 |
| `Hex` | `string` | `—` | `Color` 对应的十六进制 CSS 字符串。 |

### `GradientMeshValue`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BaseColor` | `Color` | `—` | 快照中的底色。 |
| `BaseHex` | `string` | `—` | `BaseColor` 的十六进制表示。 |
| `Grain` | `double` | `—` | 快照中的胶片颗粒强度（`0.0–1.0`）。 |
| `IsAnimated` | `bool` | `—` | 快照中的漂移动画开关状态。 |
| `Points` | `IReadOnlyList<GradientMeshPoint>` | `—` | 快照中按自底向上顺序排列的色点不可变副本。 |

## 相关组件

- [毛玻璃卡片](/arc/glass-card)：适合叠加在 `GradientMesh` 等丰富动态画面之上的半透明毛玻璃容器。
- [视频播放器](/arc/video-player)：适合需要实拍动态视频背景时的视频表面与播放器。
- [无限情绪板](/arc/infinite-moodboard)：可自由拖拽漫游的参考图片与卡片画布。
- [轮播](/arc/carousel)：用于顺序浏览多张视觉卡片的幻灯片视口。

## 源码

- `src/AwA.Arc.GradientMesh/GradientMesh.cs`
- NuGet 包：`AwAUI.Arc.GradientMesh`
