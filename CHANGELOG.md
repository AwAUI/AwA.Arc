# 版本日志

本文件记录 AwA.Arc 的已发布版本变更。版本号遵循语义化版本。

## [未发布]

### 修复

- 修复 Visual Studio 中启动/调试 `samples/AwA.Arc.Gallery.Desktop` 时抛 `PlatformNotSupportedException`（“AwAUI.Desktop 没有为目标平台引用窗口后端”）、而 `dotnet run` 正常的问题：改用与外部 NuGet 应用一致的平台元包（`AwAUI.Desktop.Windows / macOS / Linux`）+ `buildTransitive` 注册钩子，不再依赖 Visual Studio 会忽略的 `ProjectReference AdditionalProperties`（dotnet/msbuild#5599）。

## [0.1.3] - 2026-12-13

### 新增与完善

- **共享滑动高亮 (`ArcListHighlight`)**：为全系下拉菜单与选择器补齐平滑滑动高亮胶囊（支持 `Snappy` 弹簧过渡、危险操作高亮色及减少动态效果策略），覆盖 `DropdownMenu` / `ContextMenu` / `UserMenu`、`Select`、`Combobox`、`MorphSelect`、`ExpandingSearch`、`MultiSelect`、`TreeSelect`、`TimePicker`、`Cascader`、`MentionInput` 与 `CommentThreadComposer`。
- **交互与动效保真**：
  - `ExpandingSearch` 升级为单一持久化外框，展开/收起采用 `MotionValue` + `ArcSpring.Morph` 弹簧宽度过渡。
  - `ScrollArea` 新增可选渐隐边缘遮罩（`ShowFadeMask` / `FadeSizePx`），随滚动进度命令式渐显/渐隐。
  - `MetricTicker` 接入 `LayoutFlipAnimator`，自动轮播时平滑 FLIP 滑动。
  - `ToastStack` 支持动态测量高度展开防重叠及水平滑动关闭；`WorkflowCanvas` 支持平滑平移、节点拖拽、框选与撤销同步；`AwA.Arc.Mobile` 全系手势控件（`PullToRefresh`、`WheelPicker`、`TouchSlider`、`NavigationStack`、`SideDrawer`、`ModalPage`、`BannerNotification`、`Toast`）补齐连续物理手势与边界反馈。

### 性能

- **表格与数据网格零重建**：`AwA.Arc.AdvancedCharts.DataGrid` 移除 60Hz `_animTick` 状态刷新，选区/焦点/填充框弹簧滑动与横向滚动固定列同步全程 0 VDOM 重建；`AwA.Arc.DataGrid` 与 `AwA.Arc.Tables` 列宽拖拽改由命令式样式覆盖驱动，选区/填充拖拽增加同单元格去重；`ScrubInput` 亚步长移动去重。
- **多媒体 / PDF / 终端 / 二维码全面升级保留式 `DrawingSurface`**：`AudioPlayer`、`VideoPlayer`、`PdfViewer`、`TerminalView`、`QrCode` 全部移除活跃 `PaintSurface` 分配，改为保留式 `DrawingSurface` + 缓存委托；音频/视频亚秒级进度与音量拖拽、PDF/终端文字拖选及终端流式输出全程 **0 VDOM 重建**；`QrCode` 新增编码矩阵与绘制签名缓存；`GalleryComponentsView` Atlas 画布接入真实 Y 轴视口剔除与 overscan 缓冲。
- **高频悬停/指示器零重建**：`FloatingButtonGroup` 滑动与按压深化、`DateRangePicker` 双月 84 天范围悬停预览、`Rating` 星级悬停预览、`PhoneInput` / `MoneyInput` 下拉悬停与方向键导航、`BillingToggle` / `Ribbon` 指示器与 `Slider`（含 `ShowValue = true`）拖拽均改为零外层 VDOM 重建路径。

### 修复

- **Toast 动画填充模式**：将 `arc-toast-in` 由 `both` 调整为 `backwards` 并在拖拽时暂停入场动画，修复展开卡片与手势平移冲突导致重叠的问题。
- **Gallery 演示修复**：修复 `.gallery-toc-rail` 被卫星包扫描出的 `.hidden` 类覆盖、侧边栏活动分组展开时机、`GalleryComponentsView` 命中测试坐标及目录元数据残留条目。

### 测试

- 新增 20+ 项零重建与动效保真回归测试，覆盖 `AdvancedCharts.DataGrid`、`AwA.Arc.DataGrid`、`WorkflowCanvas`、`ToastStack`、`ScrubInput`、`AudioPlayer`、`VideoPlayer`、`PdfViewer`、`TerminalView`、`FloatingButtonGroup`、`ExpandingSearch`、全系菜单与选择器、`ScrollArea`、`MetricTicker`、`DateRangePicker`、`Rating`、`PhoneInput`、`MoneyInput`、`MentionInput`、`Slider`、`BillingToggle` 与移动端手势控件。
- 全方案 Release（`net10.0` + `net11.0`）0 警告 0 错误，全部 7 个测试集共 2,444 项测试 100% 通过。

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
