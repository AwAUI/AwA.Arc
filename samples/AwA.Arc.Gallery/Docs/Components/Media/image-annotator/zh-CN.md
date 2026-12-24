---
title: "图像标注器"
summary: "集成 PageViewer 的文档与图像标注工作台，支持矩形/多边形/点标注工具、顶点编辑、撤销重做、JSON 导入导出、OCR 联动核验与水印图层叠加。"
---

<Demo name="Annotator with OCR sync" />

## 何时使用

`ImageAnnotator` 将 `PageViewer` 与 `ImageAnnotationLayer`、绘图工具栏、可编辑标注列表侧栏以及可选的 OCR/字段识别对比面板组合在一起。用户可以在画布上缩放和平移扫描件，绘制矩形框、多顶点多边形或点位标记，拖拽调整顶点与框体，执行撤销/重做，并实现画布与识别结果列表之间的双向选中联动。

- **文档 AI、OCR 与发票抽取复核**：通过 `ComparisonBuilder` 将标注框与识别文本、置信度面板联动；点击画布标注即可查看对应 OCR 字段，点击列表项也可自动滚动定位到对应区域。
- **医学影像、工业质检与缺陷标注**：在多页扫描图上使用自动编号徽章（`ShowNumbers`）和分类色标标注点、多边形或矩形区域。
- **档案签批与水印盖章校验**：通过 `ExtraLayers` 叠加 `StampWatermarkLayer`（内置 `Confidential`、`Approved` 等预设印章或自定义文本印章）。
- **只读审阅模式**：设置 `ReadOnly="true"` 锁定标注图形并隐藏编辑/删除操作，同时保留选中、平移缩放与 OCR 结果查看能力。

## 何时不用

- **仅需浏览多页图像或按需渲染页面而无需标注工具**：请直接使用[页面查看器](/arc/page-viewer)。
- **阅读带有目录、全文搜索与文本复制的 PDF 文档**：请使用 [PDF 查看器](/arc/pdf-viewer)。
- **在同一画框内左右对比两张图像**：请使用[图片对比](/arc/image-compare)。
- **采集手写电子签名**：请使用[签名板](/arc/signature-pad)。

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

<ImageAnnotator Class="w-full"
                Pages="@_pages"
                DefaultAnnotations="@_annotations"
                ViewportHeight="420"
                ShowAnnotationList="true"
                ShowNumbers="true"
                ComparisonTitle="识别结果"
                ComparisonBuilder="@(sel => BuildOcrComparison(sel))" />
```

### C# 编程使用

传入静态 `Pages` 或按需渲染的 `IPageSource`，配置 `DefaultAnnotations`（非受控）或 `Annotations` + `AnnotationsChanged`（受控），并可通过 `ExportJson()` 与 `ImportJson()` 导出或恢复 NativeAOT 安全的 JSON 标注数据：

```csharp
using AwA.Arc;
using AwAUI.UI;

var pages = new PageViewerPage[]
{
    new("inv-1", "Invoice Page 1", 400f, 520f),
};

ImageAnnotation[] annotations =
[
    new("ann-1", 1, AnnotationShapeKind.Rectangle,
        [new(36, 48), new(196, 48), new(196, 92), new(36, 92)],
        "Total", OcrText: "$1,250.00", Confidence: 0.97),
    new("ann-2", 2, AnnotationShapeKind.Point,
        [new(260, 180)],
        "Stamp", OcrText: "APPROVED", Confidence: 0.94),
];

var annotator = new ImageAnnotator
{
    Pages = pages,
    DefaultAnnotations = annotations,
    ComparisonBuilder = sel => new Text(sel is null
        ? "请在画布或列表中选择一条标注以查看 OCR 文本。"
        : $"{sel.Label}: {sel.OcrText} ({sel.Confidence:P0})"),
    OnReady = ctrl => _annotator = ctrl,
};

// 导出或恢复标注 JSON：
string json = _annotator.ExportJson("inv-1");
```

## 示例

### StampWatermarkLayer 水印图层叠加

通过 `ExtraLayers` 在 `PageViewer` 或 `ImageAnnotator` 上方叠加预设文本印章与页码规则水印：

<Demo name="StampWatermarkLayer overlay" />

```csharp
var stamps = new StampWatermarkLayer();
stamps.AddItem(StampPresets.Confidential(x: 90f, y: 120f, StampPageRule.AllPages));
stamps.AddItem(StampPresets.Approved(x: 200f, y: 310f, StampPageRule.SinglePage, pageIndex: 0));

var annotator = new ImageAnnotator
{
    Pages = pages,
    DefaultAnnotations = annotations,
    ExtraLayers = [stamps],
};
```

### 结构与状态

1. **工具栏（`arc-image-annotator-toolbar`）**：切换 `Select`、`Rectangle`、`Polygon`、`Point` 工具；当草稿多边形至少包含 3 个顶点时显示 **Finish Polygon** 完成按钮；右侧提供 **Undo**、**Redo** 和 **Delete** 按钮（`ReadOnly="true"` 时替换为 **Read-only** 状态徽章）。
2. **内嵌 `PageViewer` 舞台**：挂载 `ImageAnnotationLayer` 与 `ExtraLayers`，保留缩放、平移、页面适应与旋转功能。
3. **标注列表侧栏（`arc-image-annotator-list`）**：展示带颜色序号圆标、当前选中项行内标签输入框（非只读时）、图形类型/置信度元信息以及单项删除按钮。
4. **对比面板（`arc-image-annotator-comparison`）**：右侧可选区域，由 `ComparisonBuilder(selectedAnnotation)` 或静态 `ComparisonSlot` 渲染。

### 组合与外壳属性

`ImageAnnotator` 支持 `Class`（合并到根区域容器）、`Rest`（透传至根元素）、`Annotations` / `AnnotationsChanged`、`SelectedAnnotationId` / `SelectedAnnotationIdChanged`，以及用于在挂载后获取 `Layer`、`Viewer`、`Undo()`、`Redo()`、`SelectAnnotation()`、`ExportJson()` 与 `ImportJson()` 的 `OnReady` 回调。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`ImageAnnotator` 将视口缩放与滚动定位过渡交由内嵌的 `PageViewer` 处理，从而自动遵循 `ArcThemeManager.MotionLevel`；工具切换、列表选中高亮与顶点拖拽则即时更新，保障精细标注时的跟手度。

## 无障碍与键盘

- **语义区域与工具栏**：根节点使用 `Role.Region`（`aria-label="Image annotator"`），工具栏使用 `Role.Toolbar` 并为激活工具按钮设置 `aria-pressed`，侧栏使用 `Role.List` / `Role.ListItem`，对比面板使用由 `ComparisonTitle` 命名的 `Role.Region`。
- **键盘编辑与导航**：标注列表项可通过 `Tab` 聚焦并按 `Enter` / `Space` 选中；当焦点不在行内输入框内时支持以下全局快捷键。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Ctrl+Z` / `Cmd+Z` | 撤销上一次标注添加、移动、顶点编辑或删除（非只读模式）。 |
| `Ctrl+Shift+Z` / `Cmd+Shift+Z` | 重做最近一次撤销的标注状态快照。 |
| `Delete` / `Backspace` | 删除当前选中的标注（非只读模式）。 |
| `Escape` | 取消正在绘制的多边形草稿并清除当前选中状态。 |
| `Enter` / `Space` | 选中当前获得焦点的标注列表项。 |

## 响应式与性能

- **虚拟化页面画布**：继承 `PageViewer` 的 `DrawingSurface` 虚拟化与按字节预算管理的 LRU 位图缓存，标注矢量叠加层独立绘制，不触发页面重排。
- **自适应多栏布局**：窄屏下标注列表自动堆叠在画布下方，宽屏（`lg:flex-row`）下与画布并排停靠。

## API 参考

`ImageAnnotator` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ComparisonTitle` | `string` | `"Recognition Result"` | 可选 OCR 或识别对比面板的标题文本。 |
| `ListTitle` | `string` | `"Annotations"` | 标注列表侧栏的标题文本。 |
| `PageSource` | `IPageSource?` | `null` | 传递给内嵌 `PageViewer` 的按需渲染数据源 `IPageSource`。 |
| `ReadOnly` | `bool` | `false` | 为 `true` 时禁止新建、编辑、拖拽或删除标注，仅保留查看与选中。 |
| `SelectedAnnotationId` | `string?` | `null` | 受控的当前选中标注 ID；留空 `null` 使用非受控内部选中态。 |
| `ShowAnnotationList` | `bool` | `true` | 是否显示标注/识别结果列表侧栏。 |
| `ShowNumbers` | `bool` | `true` | 是否在画布各标注旁显示自动编号圆形徽章。 |
| `ViewportHeight` | `float` | `420` | 内嵌图像视口的逻辑像素高度。 |
| `Annotations` | `IReadOnlyList<ImageAnnotation>?` | `null` | 受控标注列表；留空 `null` 由组件内部管理状态。 |
| `DefaultAnnotations` | `IReadOnlyList<ImageAnnotation>?` | `null` | 非受控模式下初始化使用的标注列表。 |
| `ExtraLayers` | `IReadOnlyList<PageLayer>?` | `null` | 额外叠加在查看器上的 `PageLayer`（例如 `StampWatermarkLayer`）。 |
| `Pages` | `IReadOnlyList<PageViewerPage>` | `[]` | 在查看器画布中展示的页面描述集合。 |
| `ComparisonSlot` | `Node?` | `null` | 可选的静态并排 OCR/识别对比面板插槽节点。 |
| `AnnotationsChanged` | `Action<IReadOnlyList<ImageAnnotation>>?` | `null` | 标注列表发生增删改时触发。 |
| `ComparisonBuilder` | `Func<ImageAnnotation?, Node?>?` | `null` | 根据当前选中标注动态构建 OCR/字段对比面板的回调。 |
| `OnReady` | `Action<ImageAnnotator>?` | `null` | 组件挂载后触发一次，便于获取实例进行命令式控制或测试。 |
| `SelectedAnnotationIdChanged` | `Action<string?>?` | `null` | 画布或列表选中项变化时触发（双向同步）。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActiveTool` | `AnnotationTool` | `Select` | 只读的当前激活绘图或选择工具。 |
| `CanRedo` | `bool` | `false` | 只读标志，表示当前是否存在可重做的历史快照。 |
| `CanUndo` | `bool` | `false` | 只读标志，表示当前是否存在可撤销的历史快照。 |
| `Layer` | `ImageAnnotationLayer` | `—` | 只读的底层 `ImageAnnotationLayer`，负责几何交互与撤销/重做栈。 |
| `Viewer` | `PageViewer?` | `null` | 只读的内嵌 `PageViewer` 实例（挂载后可用）。 |

## 配套类型

### `AnnotationPoint`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `X` | `float` | `—` | 页面坐标系中的水平位置（设备无关像素）。 |
| `Y` | `float` | `—` | 页面坐标系中的垂直位置（设备无关像素）。 |

### `AnnotationShapeKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Rectangle` | `0` | 四角矩形边界框标注。 |
| `Polygon` | `1` | 至少包含 3 个顶点的闭合多边形标注。 |
| `Point` | `2` | 单个坐标点位或关键点标记。 |

### `AnnotationTool`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Select` | `0` | 选择与编辑工具，可点选、拖拽整体或拖拽单个顶点。 |
| `Rectangle` | `1` | 指针拖拽绘制新的矩形边界框。 |
| `Polygon` | `2` | 逐次点击添加多边形顶点，完成后闭合生成标注。 |
| `Point` | `3` | 单击页面放置点位标记。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧与过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，禁用缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变化立即到位。 |

### `ImageAnnotation`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 标注记录的唯一标识符。 |
| `Number` | `int` | `—` | 显示在画布圆标与列表中的编号（从 1 开始）。 |
| `Kind` | `AnnotationShapeKind` | `—` | 标注几何类型（`Rectangle`、`Polygon` 或 `Point`）。 |
| `Points` | `IReadOnlyList<AnnotationPoint>` | `—` | 页面坐标空间下的有序顶点列表。 |
| `Label` | `string` | `—` | 显示在标注列表中的可编辑标签文本。 |
| `Category` | `string` | `—` | 标注所属语义分类名称。 |
| `ColorHex` | `string` | `—` | 用于描边、填充与编号徽章的十六进制颜色值。 |
| `PageIndex` | `int` | `—` | 标注所在页面的从 0 开始索引。 |
| `Notes` | `string?` | `—` | 附加在标注上的可选备注信息。 |
| `Confidence` | `double?` | `—` | 可选的识别模型置信度分数（`0.0–1.0`）。 |
| `OcrText` | `string?` | `—` | 与该标注区域关联的可选 OCR 识别文本。 |

### `ImageAnnotationLayer`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Annotations` | `IReadOnlyList<ImageAnnotation>` | `—` | 图层当前维护的标注集合。 |
| `Tool` | `AnnotationTool` | `—` | 当前激活的绘图或选择工具。 |
| `ReadOnly` | `bool` | `—` | 为 `true` 时禁用创建、编辑或拖拽标注。 |
| `SelectedId` | `string?` | `—` | 当前选中的标注 ID，未选中时为 `null`。 |
| `ShowNumbers` | `bool` | `—` | 是否在各标注旁绘制自动编号圆形徽章。 |
| `DefaultColorHex` | `string` | `—` | 新建标注默认使用的十六进制颜色（`"#2F6BFF"`）。 |
| `DefaultCategory` | `string` | `—` | 新建标注默认分配的分类名（`"Region"`）。 |
| `CanUndo` | `bool` | `—` | 是否存在可撤销的历史快照。 |
| `CanRedo` | `bool` | `—` | 是否存在可重做的历史快照。 |
| `DraftPolygonPointCount` | `int` | `—` | 当前正在绘制的多边形草稿已采集的顶点数。 |

### `PageChangedEventArgs`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | 切换前当前页的从 0 开始索引。 |
| `NewIndex` | `int` | `—` | 切换后当前页的从 0 开始索引。 |

### `PageFitMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 保持当前显式缩放倍率，不随视口自动重算。 |
| `Width` | `1` | 缩放页面使其宽度填满视口。 |
| `Height` | `2` | 缩放页面使其高度填满视口。 |
| `Page` | `3` | 将整页或双页跨页完整缩放容纳进视口。 |

### `PageImage`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Bitmap` | `Bitmap` | `—` | 渲染得到的页面像素位图。 |
| `OwnsBitmap` | `bool` | `—` | 为 `true` 时由 `PageViewer` 在缓存淘汰后自动释放该位图。 |

### `PageInteractionMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Select` | `0` | 指针拖拽事件分发给叠加的 `PageLayer`（如 `ImageAnnotationLayer`）。 |
| `Pan` | `1` | 指针拖拽用于平移文档视口。 |

### `PageLayer`（类）

可挂载到 `PageViewer`（`AddLayer` / `RemoveLayer`）的页面叠加层基类，用于实现逐页自定义绘制与指针命中测试。

### `PageLayoutMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Single` | `0` | 仅渲染当前页，翻页时切换页面。 |
| `Continuous` | `1` | 将所有页面垂直排列在连续滚动列中。 |
| `TwoPage` | `2` | 在滚动列中每行并排展示两页跨页视图。 |

## 相关组件

- [页面查看器](/arc/page-viewer)：为 `ImageAnnotator` 提供缩放、平移与图层画布能力的多页文档查看器。
- [PDF 查看器](/arc/pdf-viewer)：支持缩略图、目录大纲、全文搜索与文本选择的 PDF 阅读器。
- [图片对比](/arc/image-compare)：用于双版本图像左右分屏对比的滑块框架。
- [签名板](/arc/signature-pad)：用于手写签名与草图采集的画板组件。

## 源码

- `src/AwA.Arc.Extras/Media/ImageAnnotator.cs`
- NuGet 包：`AwAUI.Arc`
