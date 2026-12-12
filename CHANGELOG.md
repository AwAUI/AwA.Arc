# 版本日志

本文件记录 AwA.Arc 的已发布版本变更。版本号遵循语义化版本。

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
