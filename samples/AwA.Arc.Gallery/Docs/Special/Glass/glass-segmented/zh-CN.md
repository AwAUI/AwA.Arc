---
title: "Glass segmented 磨砂玻璃分段控制器"
summary: "具备双弹簧拉伸液态玻璃透镜、按压膨胀与指针拖拽擦洗交互的磨砂玻璃分段切换器。"
---

<Demo name="GlassSegmented" />

## 何时使用

`GlassSegmented` 悬浮于图片或彩色页头之上，在 2 到 5 个相关视图或模式之间进行流畅切换。磨砂玻璃轨道通过 `DrawBackdrop` 模糊后方画面，并辅以 1px 方向性高光边缘与指针光泽；选中项包裹在更亮透的折射玻璃透镜中，切换时前沿弹簧与后沿弹簧（`LeadSpring` 与 `TrailSpring`）以不同速度驱动，使透镜如液滴般向前拉伸并在落定后自然收拢。按住当前选中项可使透镜微微鼓起，拖动越过 `DragSlop`（`4 px`）阈值即可在不等宽分段间平滑擦洗，松手时自动吸附到最近的可用分段。

- **图表或地图上方的时间粒度切换**：Day、Week、Month、Year。
- **媒体页头上的视图切换**：照片与相册、网格与列表。
- **玻璃工具栏内的模式与倍速选择**：浅色、深色、屏幕适配，或 `0.5×`–`2×` 播放倍速。

## 何时不用

- **常规纯色页面**：没有彩色或图文背景可模糊时，请使用更轻量的 [Segmented control](/arc/segmented-control)。
- **超过 5 个选项或长文本标签**：为避免拥挤或换行，请改用 [Tabs](/arc/tabs) 或 [Select](/arc/select)。
- **单一开关切换**：仅控制开/关布尔状态时，请使用 [Switch](/arc/switch)。
- **移动应用顶层导航**：应用外壳底部主导航请使用 [Glass tab bar](/arc/glass-tab-bar)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<GlassSegmented Label="Time range"
                DefaultSelectedIndex="1"
                Segments="@timeSegments"
                OnSelect="HandleRangeChanged" />
```

### C# 示例

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var segments = new[]
{
    new GlassSegment { Value = "light", Label = "Light", Icon = ArcIcons.Sun },
    new GlassSegment { Value = "dark", Label = "Dark", Icon = ArcIcons.Moon },
    new GlassSegment { Value = "auto", Label = "Auto", Icon = ArcIcons.SunMoon, IsEnabled = false },
    new GlassSegment { Value = "screen", Label = "Screen", Icon = ArcIcons.Monitor },
};

var segmented = new GlassSegmented
{
    Label = "Appearance mode",
    DefaultSelectedIndex = 0,
    Segments = segments,
    OnSelect = (index, seg) => Console.WriteLine($"选中 {index}: {seg.Value}"),
};
```

### 分段定义、图标与快捷字符串列表

需要指定独立的 `Value` 标识、SVG 图标（如 `ArcIcons`）或禁用单个选项（`IsEnabled = false`）时，请传入 `Segments`（`IReadOnlyList<GlassSegment>`）——键盘方向键与拖拽松手吸附均会自动跳过禁用项。若仅需纯文本选项，可直接传入 `Items`（`IReadOnlyList<string>`）。使用 `SelectedIndex` 可进入受控模式，省略则从 `DefaultSelectedIndex` 开始内部管理。

### 光学回退模式

- **磨砂玻璃模式（默认）**：以 `BlurRadius`（`22` px）模糊轨道后方像素并绘制方向性边缘光与指针光泽（`IsFrosted == true`）。
- **无背景模糊模式（`NoBackdrop = true`）**：禁用合成器背景模糊，改用较高不透明度的半透明填充，使背景图形清晰透出。
- **减弱透明模式（`ReduceTransparency = true`）**：轨道与滑块透镜均渲染为带 1px 实线边框的不透明表面，关闭模糊与光泽（`IsSolid == true`）。

### 最佳实践

- 每个分段的文案尽量控制在单个短词，并保持各分段长度相近。
- 要么所有分段统一配置图标，要么全部不带图标，保证视觉重心均衡。
- 尽量将分段条放置在背景较为平缓的区域，避免轨道下方过于杂乱的纹理影响文字可读性。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-radius-pill`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- **双弹簧拉伸透镜**：前沿弹簧响应比后沿弹簧更敏捷（`LeadSpring` 与 `TrailSpring`），使选中透镜在切换时向目标方向拉伸变形，落定后贴合新分段宽度，动画期间零节点重建。
- **按压鼓起与拖拽擦洗**：按住当前选中分段时透镜四周向外鼓起 `LensSwell`（默认每边 `2 px`）；拖拽超过 `DragSlop`（`4 px`）后即可在不等宽分段间平滑滑动。
- **动效等级支持**：遵循 `ArcThemeManager.MotionLevel` — **Full** 启用双弹簧拉伸、按压鼓起与指针光泽；**Reduced** 在新位置原地淡入淡出，取消拉伸与鼓起；**Off** 立即到位。

## 无障碍与键盘

- 轨道容器暴露 `aria-label`（取自 `Label`）与 `aria-disabled`，每个分段按钮暴露 `role="tab"`、`aria-selected`、`aria-disabled` 及漫游 `TabIndex`（当前选中分段为 `0`，其余为 `-1`）。
- 方向键与 `Home`/`End` 支持首尾循环，并自动跳过 `IsEnabled = false` 的禁用分段。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移入当前选中的分段或移出控件。 |
| `ArrowRight` / `ArrowDown` | 选中并聚焦下一个启用分段（支持循环）。 |
| `ArrowLeft` / `ArrowUp` | 选中并聚焦上一个启用分段（支持循环）。 |
| `Home` / `End` | 选中第一个或最后一个启用分段。 |

## API 参考

`GlassSegmented` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Segments` | `IReadOnlyList<GlassSegment>?` | `null` | 显式分段定义列表（含 `Value`、`Label`、`Icon`、`IsEnabled`）；为 `null` 时默认展示 `Day / Week / Month / Year`。 |
| `Items` | `IReadOnlyList<string>?` | `null` | 未传入 `Segments` 时使用的快捷字符串选项列表。 |
| `SelectedIndex` | `int?` | `null` | 受控模式下的选中分段索引，外部更新时会平滑动画切换。 |
| `DefaultSelectedIndex` | `int` | `0` | 非受控模式下的初始选中分段索引。 |
| `Label` | `string` | `"Glass segmented control"` | 分段控件的无障碍名称（`aria-label`）。 |
| `Disabled` | `bool` | `false` | 是否整体禁用控件（不透明度降至 `0.5` 并屏蔽交互）。 |
| `LensSwell` | `double` | `2` | 按住或拖拽时选中透镜向四周鼓起的像素量。 |
| `BlurRadius` | `double` | `22` | 合成器背景模糊半径（像素）。 |
| `SheenIntensity` | `double` | `1` | 指针光泽与边缘高光强度系数（`0..1`）。 |
| `NoBackdrop` | `bool` | `false` | 为 `true` 时关闭背景模糊，改用较高不透明度的半透明回退底色。 |
| `ReduceTransparency` | `bool` | `false` | 为 `true` 时渲染带 1px 边框的不透明轨道与透镜，关闭模糊与光泽。 |
| `OnSelect` | `Action<int, GlassSegment>?` | `null` | 通过点击、拖拽松手或键盘选中可用分段时触发。 |
| `ActiveSelectedIndex` | `int` | `0` | 只读属性：当前激活的分段索引。 |
| `UnderLensIndex` | `int` | `0` | 只读属性：当前位于玻璃透镜正下方的分段索引（含拖拽过程中）。 |
| `IsDragging` / `IsFrosted` / `IsSolid` | `bool` | `—` | 只读属性：是否正在拖拽以及当前光学渲染模式状态。 |
| `Class` | `string?` | `null` | 合并到根轨道元素的额外 CSS 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |

## 配套类型

### `GlassSegment`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | 与该分段关联的稳定程序值标识。 |
| `Label` | `string` | `""` | 显示在界面上的分段文字与无障碍标签名。 |
| `Icon` | `SvgDocument?` | `null` | 可选矢量图标（如 `ArcIcons.Sun`），显示在文案左侧。 |
| `IsEnabled` | `bool` | `true` | 该分段是否允许点击、拖拽落点或键盘选中。 |

## 相关组件

- [Segmented control](/arc/segmented-control)：适用于纯色常规页面的标准分段控制器。
- [Glass tab bar](/arc/glass-tab-bar)：悬浮在页面内容底部的磨砂玻璃应用导航栏。
- [Glass card](/arc/glass-card)：带 1px 高光描边与指针倾斜效果的磨砂玻璃卡片。
- [Glass menu](/arc/glass-menu)：带弹簧滑动高亮胶囊的磨砂玻璃命令菜单。
- [Tabs](/arc/tabs)：适用于多于 5 个选项或较长标题的标签页导航。

## 源码

- `src/AwA.Arc.Special.Surfaces/Glass/GlassSegmented.cs`
- NuGet 包：`AwAUI.Arc.Special`
