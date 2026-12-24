---
title: "页面查看器"
summary: "虚拟化多页文档与图像查看器，支持单页、连续与双页跨页布局、指针锚定缩放、页面旋转、IPageSource 按需渲染及 PageLayer 图层叠加。"
---

<Demo name="Interactive PageViewer" />

## 何时使用

`PageViewer` 基于 AwAUI 的保留式 `DrawingSurface` 渲染多页文档与图像集，具备 `O(log n)` 视口虚拟化与按字节预算管理的 LRU 位图缓存（默认 `192 MB`），在连续滚动、平移和缩放期间保持每帧零 DOM 重建。页面在浅色与深色主题下均呈现为带有立体阴影的白纸质感。

- **扫描合同、发票与档案浏览**：借助页码跳转框、`0°/90°/180°/270°` 旋转以及以指针为中心的滚轮缩放（默认 `25%–400%`）精细审阅多页扫描件。
- **出版校样与书籍跨页预览**：切换 `LayoutMode` 为 `PageLayoutMode.TwoPage` 并排检查对页排版，配合 `FitMode`（`Width`、`Height`、`Page` 或 `None`）自适应视口。
- **超长报告按需异步渲染**：实现 `IPageSource`，仅在可见页及邻近缓冲页进入视口时按需渲染位图，并可开启 `EnableProgressiveThumbnails` 先展示低分缩略图。
- **自定义交互图层**：通过 `AddLayer` / `RemoveLayer` 挂载 `PageLayer` 子类，实现签章水印（`StampWatermarkLayer`）或几何标注（`ImageAnnotationLayer`）。

## 何时不用

- **需要目录大纲、全文搜索、文字选择、超链接与密码提示的 PDF 阅读**：请使用 `AwAUI.Arc.Pdf` 中的 [PDF 查看器](/arc/pdf-viewer)。
- **需要开箱即用的矩形/多边形/点标注工具与 OCR 联动核验**：请使用[图像标注器](/arc/image-annotator)。
- **浏览一小组横向平铺的卡片或照片**：请使用[轮播](/arc/carousel)。
- **在同一画面下左右拖动对比两张图片**：请使用[图片对比](/arc/image-compare)。
- **需要随容器宽度自动重排的流式长文章**：请使用 [Markdown](/arc/markdown)。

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

```xml
@using AwA.Arc

<PageViewer Pages="@_specPages"
            DefaultLayoutMode="PageLayoutMode.Continuous"
            DefaultFitMode="PageFitMode.Width"
            ViewportHeight="420"
            ShowToolbar="true"
            ShowRotationControls="true" />
```

### C# 编程使用与 `IPageSource`

可传入静态 `Pages`、`ItemsSource`（`Bitmap` 或 `PageImage` 集合），或实现 `IPageSource` 进行按需异步渲染：

```csharp
using AwA.Arc;

var viewer = new PageViewer
{
    PageSource = new ReportPageSource(),
    DefaultLayoutMode = PageLayoutMode.TwoPage,
    DefaultFitMode = PageFitMode.Page,
    EnableProgressiveThumbnails = true,
    ViewportHeight = 460f,
    OnPageChanged = e => Console.WriteLine($"页面 {e.OldIndex + 1} -> {e.NewIndex + 1}"),
    OnReady = ctrl =>
    {
        ctrl.AddLayer(new StampWatermarkLayer());
        ctrl.GoToPage(2);
    },
};
```

## 示例

### 120 页虚拟化连续文档

无论文档总页数多少，`O(log n)` 累积高度布局与保留式 `DrawingSurface` 虚拟化都只实例化当前可见页，确保连续滚动与缩放期间每帧 DOM 重建数严格为 `0`。

<Demo name="120-page virtualized continuous document" />

### 双页跨页与按需 IPageSource

由带字节预算 LRU 缓存的 `IPageSource` 位图渲染器驱动的并排双页布局（`PageLayoutMode.TwoPage`），支持渐进式缩略图与零 `PaintSurface` 额外开销。

<Demo name="Two-page spread & on-demand IPageSource" />

### 结构与状态

1. **顶部工具栏（`ShowToolbar`）**：包含上一页/下一页按钮、页码输入跳转框、总页数、布局模式切换（`Single`、`Continuous`、`TwoPage`）、缩小/缩放预设菜单/放大、适应模式选择器、`Select` 与 `Pan` 交互模式切换，以及可选的逆/顺时针旋转按钮（`ShowRotationControls`）。可通过 `ToolbarStart` 与 `ToolbarEnd` 扩展工具栏两端。
2. **纸张画布**：在中性背景（`bg-surface-muted`）上绘制带柔和阴影的白纸页面（浅色与深色主题均保持白纸呈现）。
3. **叠加插槽与图层**：支持在视口左侧放置 `LeadingPane`、在视口上方悬浮 `ContentOverlay`，以及按页裁剪的自定义 `PageLayer`。
4. **加载与错误状态**：`IsLoading` 反馈异步渲染进度；设置 `ErrorMessage` 时展示可访问错误横幅及绑定 `OnRetry` 的 **Retry** 按钮。

### 组合与外壳属性

`PageViewer` 将 `Class` 合并到外层容器，并通过 `Rest` 转发未匹配属性。所有核心状态（`CurrentPage`、`Zoom`、`LayoutMode`、`FitMode`、`InteractionMode`、`Rotation`）均同时支持受控（`Prop` + `PropChanged`）与非受控（`DefaultProp`）模式，并可通过 `OnReady` 调用命令式方法（`GoToPage`、`NextPage`、`PreviousPage`、`ZoomIn`、`ZoomOut`、`ResetZoom`、`ZoomBy`、`SetFitMode`、`RotateClockwise`、`RotateCounterClockwise`、`ScrollIntoView`、`PageHitTest`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **弹簧滚动与缩放**：当 `ArcThemeManager.MotionLevel`（或实例级 `MotionLevel` 覆盖）为 `Full` 时，工具栏缩放档位、`GoToPage` 和 `ScrollIntoView` 通过 `UIClock` 播放平滑弹簧过渡。
- **滚轮与双指即时跟手**：以指针为锚点的滚轮缩放即时响应，清晰重绘的 `IPageSource` 位图在 `120 ms` 稳定延迟后直接替换旧图，文字不闪烁。
- **减弱与关闭动效**：跳过弹簧插值，缩放与跳页立即到位。

## 无障碍与键盘

- **对比度与焦点指示**：工具栏控件与页面读数在明暗 OKLCH 主题下均保持充足对比度与清晰焦点环；展示具名文档时建议通过 `Rest` 提供描述性 `aria-label`。
- **键盘导航**：视口聚焦后可直接用键盘完成平移、翻页、缩放与旋转操作。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `ArrowDown` | 按 `PageViewerTokens.ArrowKeyStep` 垂直滚动页面。 |
| `ArrowLeft` / `ArrowRight` | 在 `Single` 布局下切换上一页/下一页；在 `Continuous` / `TwoPage` 布局下横向滚动。 |
| `PageUp` / `PageDown` | 滚动一屏高度，或在 `Single` 布局下翻至上一页/下一页。 |
| `Home` / `End` | 跳转至文档首页或末页。 |
| `+` / `=` / `-` / `0` | 放大、缩小或重置缩放至 `100%`（同样支持配合 `Ctrl`/`Cmd`）。 |
| `R` / `Shift+R` | 顺时针或逆时针旋转页面 `90°`。 |
| 按住 `Space` + 拖拽 | 临时进入手掌平移模式，不受当前 `InteractionMode` 限制。 |

## 响应式与性能

- **滚动与缩放零重构建**：连续滚动、平移与缩放仅更新视口字段并重绘保留式 `DrawingSurface`，`BuildCount` 保持不变。
- **字节预算 LRU 缓存**：`PageRenderScheduler` 严格遵循 `RenderCacheBytes`（默认 `192 MB`）上限淘汰不可见页位图，同时保证当前可见页永不被驱逐。

## API 参考

`PageViewer` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CurrentPage` | `int?` | `null` | 受控的当前页从 0 开始索引。 |
| `DefaultFitMode` | `PageFitMode` | `PageFitMode.None` | 非受控模式下的初始视口适应模式。 |
| `DefaultInteractionMode` | `PageInteractionMode` | `PageInteractionMode.Select` | 非受控模式下的初始指针交互模式（`Select` 或 `Pan`）。 |
| `DefaultLayoutMode` | `PageLayoutMode` | `PageLayoutMode.Single` | 非受控模式下的初始页面布局模式（`Single`、`Continuous` 或 `TwoPage`）。 |
| `DefaultPage` | `int` | `0` | 非受控模式下的初始页码索引（从 0 开始）。 |
| `DefaultRotation` | `int` | `0` | 非受控模式下的初始页面旋转角度（`0`、`90`、`180` 或 `270`）。 |
| `DefaultZoom` | `double` | `1` | 非受控模式下的初始缩放倍率（`1.0 = 100%`）。 |
| `EnableProgressiveThumbnails` | `bool` | `false` | 在全分辨率页面渲染完成前，先拉取并展示降采样渐进式缩略图。 |
| `ErrorMessage` | `string?` | `null` | 显示在错误横幅中的自定义提示文本（可配合重试按钮）。 |
| `FitMode` | `PageFitMode?` | `null` | 受控的页面适应模式（`None`、`Width`、`Height` 或 `Page`）。 |
| `InteractionMode` | `PageInteractionMode?` | `null` | 受控的交互模式（`Select` 交由 `PageLayer` 处理；`Pan` 拖拽平移画布）。 |
| `LayoutMode` | `PageLayoutMode?` | `null` | 受控的布局模式（`Single`、`Continuous` 或 `TwoPage`）。 |
| `MaxZoom` | `double` | `4` | 允许的最大缩放倍率（`4.0 = 400%`）。 |
| `MinZoom` | `double` | `0.25` | 允许的最小缩放倍率（`0.25 = 25%`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖设置。 |
| `PageSource` | `IPageSource?` | `null` | 带 LRU 缓存的按需异步页面渲染器（优先级高于 `ItemsSource` 与 `Pages`）。 |
| `RenderCacheBytes` | `long` | `192 MB` | 已渲染位图的 LRU 缓存字节预算（当前可见页不会被淘汰）。 |
| `Rotation` | `int?` | `null` | 受控的页面旋转角度（`0`、`90`、`180` 或 `270`）。 |
| `ShowRotationControls` | `bool` | `true` | 是否在工具栏显示逆时针/顺时针旋转按钮。 |
| `ShowToolbar` | `bool` | `true` | 是否显示顶部查看器工具栏。 |
| `ThumbnailMaxDimension` | `int` | `256` | 渐进式缩略图的最大像素边长。 |
| `ViewportHeight` | `float` | `380` | 查看器视口的逻辑像素高度。 |
| `Zoom` | `double?` | `null` | 受控的缩放倍率，钳制在 `[MinZoom, MaxZoom]` 范围内。 |
| `ItemsSource` | `IEnumerable?` | `null` | 包含 `Bitmap`、`PageImage` 或 `PageViewerPage` 的集合，内部自动包装为 `ImagePageSource`。 |
| `Pages` | `IReadOnlyList<PageViewerPage>` | `[]` | 声明式文档页面集合，包含尺寸、标题、`Content` 或 `Bitmap` 图片。 |
| `ContentOverlay` | `Node?` | `null` | 可选的悬浮于页面视口之上的覆盖节点。 |
| `LeadingPane` | `Node?` | `null` | 可选的显示在页面视口左侧的侧边面板节点。 |
| `ToolbarEnd` | `Node?` | `null` | 可选的放置在工具栏右侧末尾的自定义节点。 |
| `ToolbarStart` | `Node?` | `null` | 可选的放置在工具栏左侧开头的自定义节点。 |
| `CurrentPageChanged` | `Action<int>?` | `null` | 当前页码（从 0 开始）变化时触发。 |
| `FitModeChanged` | `Action<PageFitMode>?` | `null` | 适应模式变化时触发。 |
| `InteractionModeChanged` | `Action<PageInteractionMode>?` | `null` | 指针交互模式变化时触发。 |
| `LayoutModeChanged` | `Action<PageLayoutMode>?` | `null` | 页面布局模式变化时触发。 |
| `OnPageChanged` | `Action<PageChangedEventArgs>?` | `null` | 携带 `OldIndex` 与 `NewIndex` 的页面切换事件回调。 |
| `OnReady` | `Action<PageViewer>?` | `null` | 组件挂载时触发一次，传入当前 `PageViewer` 实例以便命令式控制。 |
| `OnRetry` | `Action?` | `null` | 点击错误横幅中的重试按钮时触发的回调。 |
| `RotationChanged` | `Action<int>?` | `null` | 页面旋转角度变化时触发。 |
| `ThumbnailLoader` | `Func<int, PixelSize, CancellationToken, ValueTask<PageImage>>?` | `null` | 自定义渐进式缩略图加载钩子，缓存受调度器 LRU 预算管理。 |
| `ZoomChanged` | `Action<double>?` | `null` | 缩放倍率变化时触发。 |
| `Class` | `string?` | `null` | 合并到外层容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActivePage` | `int` | `0` | 只读的当前激活页索引（从 0 开始）。 |
| `ActiveRotation` | `int` | `0` | 只读的当前页面旋转角度（度）。 |
| `ActiveZoom` | `double` | `1` | 只读的目标缩放倍率。 |
| `BuildCount` | `int` | `0` | 只读的 `Build()` 执行次数（可用于验证滚动缩放期间零重构建）。 |
| `DisplayZoom` | `double` | `1` | 只读的当前插值显示缩放倍率。 |
| `FailedPageCount` | `int` | `0` | 只读的渲染失败页面计数。 |
| `HasError` | `bool` | `false` | 只读标志，表示存在显式 `ErrorMessage` 或渲染调度错误。 |
| `IsAnimating` | `bool` | `false` | 只读标志，表示当前是否有缩放或滚动弹簧动画正在运行。 |
| `IsLoading` | `bool` | `false` | 只读标志，表示当前有异步页面渲染任务正在执行或排队。 |
| `IsPanning` | `bool` | `false` | 只读标志，表示当前正在执行指针拖拽平移。 |
| `LastPaintedPageCount` | `int` | `0` | 只读的最近一次 `DrawingSurface` 绘制的页面数量。 |
| `Layers` | `IReadOnlyList<PageLayer>` | `[]` | 只读的已挂载 `PageLayer` 叠加层列表。 |
| `LayoutEngine` | `PageLayoutEngine` | `—` | 只读的页面与跨页坐标布局引擎。 |
| `MaterializedOverlayCount` | `int` | `0` | 只读的最近一次构建中实际挂载的虚拟化页面内容插槽数量。 |
| `PageCount` | `int` | `0` | 只读的当前文档总页数。 |
| `PaintCount` | `int` | `0` | 只读的保留式 `DrawingSurface` 重绘次数。 |
| `RenderScheduler` | `PageRenderScheduler` | `—` | 只读的渲染调度器，负责异步并发控制与 LRU 缓存回收。 |
| `ScrollOffset` | `Point` | `(0, 0)` | 只读的当前画布滚动偏移量（逻辑像素坐标）。 |
| `VisibleRange` | `(int First, int Last)` | `(-1, -1)` | 只读的当前视口内可见页面闭区间索引范围。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧与过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，禁用缩放与弹性动画。 |
| `Off` | `2` | 关闭所有动效，状态立即切换。 |

### `PageChangedEventArgs`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | 切换前当前页的从 0 开始索引。 |
| `NewIndex` | `int` | `—` | 切换后当前页的从 0 开始索引。 |

### `PageFitMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 保持当前显式缩放倍率，不自动适应视口。 |
| `Width` | `1` | 缩放页面使宽度填满视口（连续/双页模式下按最宽页计算，单页模式下按当前页计算）。 |
| `Height` | `2` | 缩放页面使高度填满视口（连续/双页模式下按最高页计算，单页模式下按当前页计算）。 |
| `Page` | `3` | 将完整一页或双页跨页完整放进视口。 |

### `PageImage`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Bitmap` | `Bitmap` | `—` | 渲染生成的页面像素位图。 |
| `OwnsBitmap` | `bool` | `—` | 为 `true` 时，位图从 LRU 缓存淘汰后由 `PageViewer` 自动释放。 |

### `PageInteractionMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Select` | `0` | 指针拖拽交由挂载的 `PageLayer` 叠加层处理。 |
| `Pan` | `1` | 指针拖拽用于平移页面画布。 |

### `PageLayer`（类）

用于挂接至 `PageViewer`（`AddLayer` / `RemoveLayer`）的抽象页面叠加层基类，支持逐页自定义矢量绘制（`Render`）、指针输入响应、光标定制与局部重绘通知。

### `PageLayoutMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Single` | `0` | 仅展示当前页，翻页时直接切换。 |
| `Continuous` | `1` | 所有页面排成一列垂直连续滚动。 |
| `TwoPage` | `2` | 在垂直滚动列中每行并排展示两页跨页视图。 |

### `PageRenderScheduler`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SettleDelay` | `TimeSpan` | `120 ms` | 缩放或快速滚动停稳后发起高清晰度位图请求前的防抖延迟。 |
| `EnableProgressiveThumbnails` | `bool` | `false` | 开启后在完整分辨率渲染到位前先拉取低分辨率缩略图。 |
| `ThumbnailMaxDimension` | `int` | `256` | 渐进式缩略图的最大像素边长。 |
| `ThumbnailLoader` | `Func<int, PixelSize, CancellationToken, ValueTask<PageImage>>?` | `null` | 可选的自定义渐进式缩略图加载委托，受 LRU 预算管理。 |
| `HasError` | `bool` | `false` | 是否至少有一页渲染发生错误。 |
| `FailedPageCount` | `int` | `0` | 当前处于渲染失败状态的页面总数。 |
| `LastErrorMessage` | `string?` | `null` | 最近一次页面渲染失败捕获的错误消息。 |
| `IsLoading` | `bool` | `false` | 是否有异步页面渲染任务正在执行或等待调度。 |
| `CachedBytes` | `long` | `0` | 拥有所有权的位图在 LRU 缓存中占用的总字节数。 |
| `CachedCount` | `int` | `0` | 当前缓存在内存中的页面位图数量。 |
| `RunningCount` | `int` | `0` | 当前正在执行的渲染任务数量。 |
| `QueuedCount` | `int` | `0` | 当前排队等待执行的渲染请求数量。 |
| `CompletedRenderCount` | `int` | `0` | 已完成的渲染任务总数（用于诊断与测试）。 |
| `Budget` | `long` | `192 MB` | LRU 缓存允许占用的最大字节预算。 |

### `PageViewerPage`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 页面的稳定唯一标识符。 |
| `Title` | `string?` | `—` | 可选的页面显示标题。 |
| `Width` | `float` | `—` | 页面在 100% 缩放倍率下的逻辑宽度。 |
| `Height` | `float` | `—` | 页面在 100% 缩放倍率下的逻辑高度。 |
| `Content` | `Node?` | `—` | 可选的直接绘制在纸张表面的声明式 AwAUI 节点内容。 |
| `Image` | `Bitmap?` | `—` | 可选的预加载页面位图图像。 |

## 相关组件

- [PDF 查看器](/arc/pdf-viewer)：在多页查看器基础上增加缩略图、目录大纲、搜索、文本选择与密码验证的 PDF 阅读器。
- [图像标注器](/arc/image-annotator)：基于 `PageViewer` 构建的图像标注与 OCR 核验工作台。
- [轮播](/arc/carousel)：用于水平浏览一组同级卡片或照片的幻灯片组件。
- [图片对比](/arc/image-compare)：用于双版本画面左右对比的拖拽分割组件。

## 源码

- `src/AwA.Arc.Extras/Media/PageViewer.cs`
- NuGet 包：`AwAUI.Arc`
