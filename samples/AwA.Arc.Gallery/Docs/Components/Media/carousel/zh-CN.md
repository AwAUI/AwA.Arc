---
title: "轮播"
summary: "配备物理弹簧横向轨道、指针拖拽滑动、循环切换箭头、键盘方向键导航与胶囊圆点指示器的幻灯片视口组件。"
---

<Demo name="Slides" />

## 何时使用

`Carousel` 在裁剪视口中按顺序展示一组同级幻灯片，用户可以通过指针拖拽、点击悬浮左右箭头、点击底部指示圆点或使用键盘方向键逐张浏览。组件底层采用基于 `ArcSpring.Smooth` 的连续横向弹簧轨道，在拖拽与回弹过程中直接通过 `translate3d` 驱动位移（零重构建），并在首尾边缘提供 `RubberBand` 橡皮筋阻尼。

- **商城精选合集或房型画廊**：展示三到六个季节专题、房型卡片或精选作品，让访客横向滑动比较，无需纵向拉长页面。
- **版本亮点与功能引导**：分步展示新版本特性或产品导览，让用户按自己的节奏翻看。
- **客户案例与评价卡片**：在统一卡片尺寸下依次展示精简的证言或案例卡片。
- **紧凑型卡片切换器**：隐藏左右悬浮箭头（`ShowArrows="false"`），仅保留手势滑动、键盘方向键与底部圆点指示器。

## 何时不用

- **需要对每张卡片逐一做保留或跳过决策**：请使用[卡片堆叠](/arc/card-stack)。
- **在同一画面下左右对比两张图的差异**：请使用[图片对比](/arc/image-compare)，通过可拖动的分割把手揭示前后变化。
- **需要同时扫描、排序或跨行对比字段的记录列表**：请使用[表格](/arc/table)。
- **在不同主题内容面板之间切换**：请使用[标签页](/arc/tabs)。
- **用户不可错过的重要提示或需完整阅读的条款**：请使用[警告提示](/arc/alert)、[公告栏](/arc/announcement-bar)或[折叠面板](/arc/accordion)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与扩展控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

将包含各张幻灯片节点的 `NodeList` 传入 `Slides`，并可选择绑定 `CurrentIndex` 与 `CurrentIndexChanged` 实现受控切换：

```xml
@using AwA.Arc

<Carousel ShowArrows="true"
          ShowDots="true"
          CurrentIndex="@_index.Value"
          CurrentIndexChanged="@(i => _index.Value = i)"
          Slides="@_slides" />

@code {
    readonly State<int> _index = new(0);
}
```

### C# 编程使用

```csharp
using AwA.Arc;
using AwAUI.UI;

var carousel = new Carousel
{
    ShowArrows = true,
    ShowDots = true,
    DefaultIndex = 0,
    Slides =
    [
        SlideCard("OKLCH Color Engine", "Perceptually uniform accent ramps."),
        SlideCard("Harmonic Springs", "Physical motion curves that settle naturally."),
        SlideCard("Corner System", "Switch between Default, Half, and Square radii."),
    ],
    CurrentIndexChanged = idx => Console.WriteLine($"当前幻灯片: {idx}"),
};
```

## 示例

### 纯圆点切换器

将 `ShowArrows="false"` 设为关闭左右悬浮按钮，呈现更简洁的卡片切换界面，支持拖拽、点击圆点或方向键切换。

<Demo name="Dot-only slide switcher" />

```xml
@using AwA.Arc

<Carousel ShowArrows="false" ShowDots="true" Slides="@_slides" />
```

## 结构与状态

1. **视口（`arc-carousel-viewport`）**：带圆角与边框的裁剪容器（`rounded-panel`、`border-border`、`bg-surface`、`shadow-resting`），当指针横向移动超过 `5 px` 时捕获拖拽。
2. **弹簧轨道（`arc-carousel-track`）**：由等宽幻灯片宿主组成的横向弹性行，通过命令式 `translate3d(...)` 样式覆写移动位置，拖拽和弹簧动画期间零组件重构建。
3. **上一张与下一张箭头**：当 `ShowArrows` 为 `true` 且幻灯片超过一张时渲染两侧圆形箭头按钮，点击支持首尾循环跳转。
4. **圆点指示栏（`arc-carousel-dots`）**：视口下方居中的胶囊进度条；当前指示点宽度由 `8 px`（`w-2`）平滑拉伸至 `24 px`（`w-6`），并高亮为 `bg-control-on`。

建议保持每张幻灯片内容自洽，且内部不嵌套横向滚动容器，以免与 `ArrowLeft`/`ArrowRight` 导航或滑动手势冲突。

### 组合与外壳属性

`Carousel` 支持通过 `Class` 合并自定义 Tailwind/Arc 工具类（经由 `ArcParts.Style`），并通过 `Rest` 透传未匹配属性到根容器。非当前激活的幻灯片会自动附带 `aria-hidden="true"` 与 `data-active="false"`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- **连续弹簧滑动**：切换幻灯片时通过 `ArcSpring.Smooth` 驱动轨道平移，并在快速轻扫（速度超过 `320 px/s` 或位移超过视口宽度的 `22%`）松手时继承初始速度。
- **边缘橡皮筋阻力**：拖出首张或末张边界时通过 `RubberBand.Apply` 施加弹性阻尼，松手后自然回弹。
- **减弱与关闭动效**：遵循 `ArcThemeManager.MotionLevel`。在 `Reduced` 或 `Off` 模式下直接通过 `_trackX.Jump(targetX)` 瞬时定位，不播放位移动画。

## 无障碍与键盘

- **ARIA 属性**：左右切换按钮提供 `aria-label="Previous slide"` 与 `aria-label="Next slide"`；底部圆点按钮提供 `aria-label="Go to slide N"` 与 `aria-current="true"` / `"false"`；非激活幻灯片设置 `aria-hidden="true"`。
- **键盘焦点**：根容器具有 `TabIndex="0"`，箭头和圆点按钮均配有清晰的 `focus-visible` 焦点环。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` | 切换到上一张幻灯片（在第一张时循环跳转至最后一张）。 |
| `ArrowRight` | 切换到下一张幻灯片（在最后一张时循环跳转至第一张）。 |
| `Tab` / `Shift+Tab` | 在轮播根容器、左右箭头按钮和底部圆点按钮之间移动焦点。 |
| `Enter` / `Space` | 激活当前获得焦点的箭头或圆点按钮。 |

## 响应式与性能

- **拖拽零重构建**：拖拽与弹簧帧期间仅通过 `SetStyleOverride("transform", "translate3d(...)")` 更新轨道变换，不触发 `Build()` 重建。
- **自适应容器宽度**：`Carousel` 会在挂载与布局变化时读取 `_viewportRef.Current.BoundingRect.Width`，容器尺寸变化时自动保持对齐。

## API 参考

`Carousel` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CurrentIndex` | `int?` | `null` | 受控的当前幻灯片索引；留空 `null` 表示使用非受控内部状态。 |
| `DefaultIndex` | `int` | `0` | 非受控模式下的初始幻灯片索引（从 0 开始）。 |
| `ShowArrows` | `bool` | `true` | 当幻灯片数量大于 1 时，是否在视口两侧显示圆形切换箭头。 |
| `ShowDots` | `bool` | `true` | 当幻灯片数量大于 1 时，是否在视口下方显示胶囊进度指示点。 |
| `Slides` | `NodeList?` | `null` | 要展示的幻灯片 `Node` 集合，每次以单张占满视口宽度展示。 |
| `CurrentIndexChanged` | `Action<int>?` | `null` | 当前幻灯片索引发生变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 相关组件

- [卡片堆叠](/arc/card-stack)：适合对每张卡片执行保留/跳过手势决策的堆叠组件。
- [封面流](/arc/cover-flow)：带镜面地面倒影的 3D 透视专辑轮播。
- [图片对比](/arc/image-compare)：支持拖拽分割线对比两张视觉画面的组件。
- [页面查看器](/arc/page-viewer)：支持缩放、分页与连续/双页布局的多页文档查看器。
- [标签页](/arc/tabs)：用于在不同内容分区之间切换。

## 源码

- `src/AwA.Arc.Extras/Media/Carousel.cs`
- NuGet 包：`AwAUI.Arc`
