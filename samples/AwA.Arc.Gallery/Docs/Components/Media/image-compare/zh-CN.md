---
title: "图片对比"
summary: "交互式左右分屏对比框，支持零重构建 CSS clip-path 拖拽分割线与键盘滑块调节。"
---

<Demo name="Before and after" />

## 何时使用

`ImageCompare` 将两个同尺寸画面层（`Before` 与 `After`）叠放在同一对比框中，允许用户通过拖动垂直分割线或按方向键实时调整两侧的露出比例。由于 `Before` 图层通过命令式 `clip-path` 裁剪，拖拽过程中完全不会触发子树的重新布局或组件重构建。

- **界面设计稿与主题对比**：在同一画面中对比线框图与成品 Arc 界面，或直观对比浅色与深色主题的视觉反差。
- **修图与去背景效果审阅**：让审阅者拖动分割线核查原图与去背景/调色成品之间的边缘细节与阴影保留。
- **视觉回归测试比对**：在 QA 看板中将基准截图与最新构建渲染画面对齐对比。
- **产品硬件或建筑渲染前后对比**：让访客在同一视框内扫视改版前后的对齐视图，无需来回切换标签页。

## 何时不用

- **浏览三张及以上的独立图片或幻灯片**：请使用[轮播](/arc/carousel)。
- **逐张卡片执行保留或跳过审批**：请使用[卡片堆叠](/arc/card-stack)。
- **切分可独立交互和调整大小的应用工作区**：请使用[可调分栏](/arc/resizable-panels)，而非视觉裁剪层。
- **比较结构化数值或表格行差异**：请使用[表格](/arc/table)。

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

请确保 `Before` 与 `After` 具有一致的尺寸与构图，这样拖动分割线时才能像素级对齐地揭示差异：

```xml
@using AwA.Arc

<ImageCompare BeforeLabel="Wireframe"
              AfterLabel="Arc Surface"
              InitialPosition="0.52"
              Height="260"
              Before="@_wireframeNode"
              After="@_styledNode" />
```

### C# 编程使用

```csharp
using AwA.Arc;
using AwAUI.UI;

var compare = new ImageCompare
{
    BeforeLabel = "原图",
    AfterLabel = "精修后",
    InitialPosition = 0.5,
    Height = 280f,
    Before = originalPreviewNode,
    After = retouchedPreviewNode,
};
```

## 示例

### 浅色与深色对比检查

在同一分屏框内直观对比固定的浅色与深色主题面板效果。

<Demo name="Light vs Dark contrast check" />

## 结构与状态

1. **后图图层（`arc-image-compare-after`）**：铺满整个对比框底层（`inset-0`）。
2. **前图图层（`arc-image-compare-before`）**：覆盖在上方，根据当前比例（`0.0–1.0`）动态应用 `clip-path: inset(0 <rightInset>% 0 0)` 裁剪。
3. **角标标签**：位于左上角（`BeforeLabel`）和右上角（`AfterLabel`）的半透明胶囊标签；传入空字符串可隐藏对应标签。
4. **分割线与握柄（`arc-image-compare-handle`）**：位于分割比例处的 `2 px` 竖线，中央带有 `36 px`（`size-9`）圆形拖拽把手，指针按下拖拽时把手会轻微放大（`1.08×`）提供触觉反馈。

### 组合与外壳属性

`ImageCompare` 通过 `ArcParts.Style` 将 `Class` 合并到根 `slider` 容器，并通过 `Rest` 将未匹配属性（例如自定义 `aria-label` 以覆盖默认的 `"Comparison slider"`）透传到根元素。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`ImageCompare` 在拖拽期间通过命令式 `clip-path` 与 `left` 样式覆写一比一紧跟指针，并在握柄按住期间应用柔和的 `scale(1.08)` 缩放反馈（`transition-transform`）。键盘按键调整分割比例时直接平滑切换，在所有 `ArcThemeManager.MotionLevel` 设置下均无多余晃动。

## 无障碍与键盘

- **滑块语义**：根容器使用 `Role.Slider`、`TabIndex="0"`、`aria-label="Comparison slider"`（可通过 `Rest` 覆盖）、`aria-valuemin="0"`、`aria-valuemax="100"`，并在拖拽与按键时实时同步四舍五入后的百分比 `aria-valuenow`。
- **焦点环**：通过键盘导航聚焦时显示清晰的 `focus-visible` 轮廓环。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` | 将分割线向左移动 `5%`（`-0.05`）。 |
| `ArrowRight` | 将分割线向右移动 `5%`（`+0.05`）。 |
| `Home` | 将分割线移至 `0%`（完整显示 `After` 图层）。 |
| `End` | 将分割线移至 `100%`（完整显示 `Before` 图层）。 |

## 响应式与性能

- **指针拖拽零重构建**：`PointerDragSession<double>` 捕获指针后仅对 `_beforeLayerRef`、`_dividerRef`、`_knobRef` 和 `_containerRef` 执行命令式样式与属性覆写，整个拖动过程 `BuildCount` 保持不变。
- **自适应宽度与固定框高**：外框自动铺满容器宽度（`w-full`），高度由 `Height` 控制（最小 `80 px`）。

## API 参考

`ImageCompare` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `After` | `Node?` | `null` | 底层右侧铺满整个对比框的内容节点。 |
| `AfterLabel` | `string` | `"After"` | 右上角显示 `After` 名称的胶囊标签文本；设为空字符串可隐藏。 |
| `Before` | `Node?` | `null` | 叠放在上层并按比例裁剪的左侧内容节点。 |
| `BeforeLabel` | `string` | `"Before"` | 左上角显示 `Before` 名称的胶囊标签文本；设为空字符串可隐藏。 |
| `Height` | `float` | `240` | 对比框的逻辑像素高度（最小 `80`）。 |
| `InitialPosition` | `double` | `0.5` | 初始分割比例，钳制在 `0.0`（全显 `After`）与 `1.0`（全显 `Before`）之间。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 相关组件

- [轮播](/arc/carousel)：按顺序浏览多张同级幻灯片与圆点进度条。
- [可调分栏](/arc/resizable-panels)：带有可拖拽分隔条的可交互双栏/多栏布局容器。
- [页面查看器](/arc/page-viewer)：支持缩放、平移与单页/连续/双页模式的文档查看器。
- [图像标注器](/arc/image-annotator)：支持 OCR 联动与水印图层的文档/图像标注工作台。
- [滑块](/arc/slider)：不带双层对比画面的单值或范围滑动条。

## 源码

- `src/AwA.Arc.Extras/Media/ImageCompare.cs`
- NuGet 包：`AwAUI.Arc`
