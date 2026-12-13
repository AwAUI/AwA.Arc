# 版本日志

本文件记录 AwA.Arc 的已发布版本变更。版本号遵循语义化版本。

## [0.1.2] - 2026-12-13

### 新增

- **AwA.Arc.Core**：新增 `LayoutFlipAnimator` FLIP 布局动画器，支持弹簧位移、进入动画、取消与卸载清理，并通过视觉变换通道避免动画帧触发组件重建。
- **布局组件**：`WaterfallPanel` 新增响应式 `MinColumnWidth` 与 FLIP 重排动画；`TilePanel` 新增 `Dense` 紧凑排列与布局动画；两者均提供 `AnimateLayout` 开关并遵循减少动态效果设置。
- **滚动与循环组件**：`BackToTop` 支持外部 `ScrollController`、进度环与平滑返回；`Sticky` 支持自动观察滚动及 `StuckChanged` 回调；`CyclicPanel` 支持弹簧滑动、指针滑动、滚轮与过渡动画开关。
- **交互组件**：全屏面板 morph 展开、可调整面板拖拽/双击弹簧复位、流体选项卡 glide、展开/收起、反应按钮、图片对比、滑杆、移动端列表/Sheet 与 Dock 拖拽路径补齐连续动画和交互行为。

### 性能

- 高频布局、拖拽、悬停与 impulse 动画改由视觉状态/槽位驱动，避免 pointermove 或动画帧触发父组件重建。
- `SwipeableRow` 暴露实时 `SwipeOffset`，移动端手势与 Dock sash/浮动/自动隐藏拖拽在指针移动期间保持零重建。

### 测试

- 新增布局动画性能保真测试，覆盖瀑布流/磁贴 FLIP 重排、循环面板、Sticky、BackToTop、全屏 morph、ResizablePanels、FluidTabControl、展开组件、Reactions/ButtonGroup/ImageCompare/Slider 的零逐帧重建要求。
- 新增移动端手势与 Dock 拖拽回归测试，并更新 Gallery 演示以展示新动画与交互能力。

## [0.1.1] - 2026-12-13

### 修复

- **AwA.Arc.Dock**：修复点击面板标题栏自动隐藏（以及浮动、最大化/还原、关闭）操作按钮无响应的问题（#3）。按钮与操作栏容器现在会在 `pointerdown` 时阻止事件冒泡，避免触发标题栏分组拖拽并捕获指针而吞掉 `click` 事件。
- **AwA.Arc.Dock**：修复左键按下单个标签页拖拽时 `pointerdown` 冒泡到分组标题栏导致单标签拖拽被覆盖为整组拖拽的问题。
- **AwA.Arc.Dock**：自动隐藏或浮动已最大化的面板时同步清理最大化状态，避免 `IsMaximized` 残留。
- **AwA.Arc.Gallery**：`DockLayoutGalleryDemo` 接入 `OnLayoutChanged` 回调，使面板内操作与示例顶部工具栏状态保持同步。

### 测试

- 新增 `DockLayout` 标题栏操作按钮（自动隐藏 / 侧边条展开与钉回 / 浮动 / 最大化与还原 / 关闭）、最大化面板自动隐藏及单标签拖拽的无头指针交互回归测试。

## [0.1.0] - 2026-12-12

### 新增

- **首个 NuGet 正式版本**（支持 `net10.0` 与 `net11.0`，兼容 NativeAOT 与裁剪）：发布 62 个模块化组件包，覆盖核心原语（`AwA.Arc.Primitives`）、图表（`AwA.Arc.Charts` / `AwA.Arc.AdvancedCharts`）、数据表格（`AwA.Arc.Tables` / `AwA.Arc.DataGrid`）、生产力套件（`AwA.Arc.Dock` / `AwA.Arc.Ribbon` / `AwA.Arc.Workflow` / `AwA.Arc.RichTextEditor` / `AwA.Arc.Editor.*`）、Markdown 与 StreamMark/RaTeX、Monarch 语法高亮、特效与 AI 组件（`AwA.Arc.Special.*`）、页面区块（`AwA.Arc.Blocks.*`）、主题与字体包。
- 提供聚合元包（`AwA.Arc`、`AwA.Arc.Special`、`AwA.Arc.Special.Ai`、`AwA.Arc.Blocks`、`AwA.Arc.Blocks.Screens`）及细粒度按需拆分包，并配置 NuGet Trusted Publishing 发布流水线。
