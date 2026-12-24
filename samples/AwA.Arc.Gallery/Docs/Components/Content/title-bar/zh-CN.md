---
title: "标题栏"
summary: "可定制的窗口顶部标题栏，支持前置图标或插槽、主副标题、居中内容区、右侧操作区及平台窗口控制按钮。"
---

<Demo name="Windows & macOS application title bars" />

## 何时使用

`TitleBar` 是独立的桌面窗口顶部标题栏控件，将前置标识区（`Leading`、`Icon`、`Title` 与 `Subtitle`）、可选居中区域（`CenterContent`）、右侧操作区（`Actions`）与集成的 [窗口控制按钮](/arc/window-caption-buttons) 组合在同一行，并自动根据平台风格调整控制按钮位置。

- **自定义桌面窗口框架**：在自建窗口布局中放置 `TitleBar`，并将 `OnMinimize`、`OnMaximizeRestore` 与 `OnClose` 直接绑定到宿主窗口控制器。
- **以命令搜索或标签页为核心的顶部栏**：在 `CenterContent` 中嵌入命令触发条、路径指示或紧凑标签栏，两侧分别保留标题与工具操作。
- **紧凑型工具窗口与检查器面板**：设置 `Compact="true"`（高度由 `44 px` 降至 `36 px`）并按需关闭 `ShowCaptionButtons`，用于停靠面板或内嵌子视图页头。
- **跨平台外观一致性**：切换 `CaptionStyle` 为 `WindowCaptionStyle.Windows` 或 `WindowCaptionStyle.MacOS`，即可自动将 macOS 红绿灯移至最左侧，同时保持右侧 `Actions` 对齐。

## 何时不用

- **需要完整窗口外壳（含侧边栏与状态栏）**：使用 [Arc 窗口](/arc/arc-window)，自动托管 `TitleBar`、`Sidebar`、可滚动内容区、`StatusBar` 与 `ArcWindowState` 状态机。
- **自定义通栏页头仅需窗口控制按钮**：使用独立的 [窗口控制按钮](/arc/window-caption-buttons)，避免受限于标题栏内部三段式结构。
- **页面内部带面包屑与主操作的标题区**：在滚动页面中使用 [页面标题栏](/arc/page-header)，而非窗口级标题栏。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册主题 Token 与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在根组件挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<TitleBar Title="AwA.Arc Workbench"
          Subtitle="main · synced"
          Icon="@ArcIcons.Layers"
          CaptionStyle="WindowCaptionStyle.Windows"
          IsMaximized="@_isMaximized.Value"
          OnMinimize="@(() => HandleMinimize())"
          OnMaximizeRestore="@(() => _isMaximized.Value = !_isMaximized.Value)"
          OnClose="@(() => HandleClose())">
</TitleBar>
```

### C# 用法

```csharp
using AwA.Arc;
using AwAUI.UI;

new TitleBar
{
    Title = "AwA.Arc Workbench",
    Subtitle = "main · synced",
    Icon = ArcIcons.Layers,
    CaptionStyle = WindowCaptionStyle.Windows,
    CenterContent = new Div
    {
        Class = "rounded-full border border-border-subtle bg-surface-muted px-3 py-1 text-[11px] text-muted",
        Children = [new Text("搜索命令… ⌘K")],
    },
    Actions = [syncButton],
    OnMinimize = HandleMinimize,
    OnMaximizeRestore = ToggleMaximize,
    OnClose = HandleClose,
};
```

## 示例

### 最大化与无边框工具栏

切换 `IsMaximized` 可将最大化图标变为还原图标；设置 `ShowCaptionButtons="false"` 并配合 `Compact="true"` 可用于内嵌检查器或无窗口按钮的工具头栏。

<Demo name="Maximized & borderless tool headers" />

## 结构与状态

### 布局插槽与平台顺序

`TitleBar` 采用禁止文本选中的三段式弹性布局（`select-none border-b border-border bg-surface-muted/50 px-3`）：

- **左侧区域（`flex-1 min-w-0`）**：依次渲染 `Leading`、`Icon`（`size-4`）以及带 `truncate` 截断保护的 `Title` 与 `Subtitle` 基线文本组。当 `ShowCaptionButtons` 为 `true` 且 `CaptionStyle` 为 `WindowCaptionStyle.MacOS` 时，macOS 红绿灯圆点会插入该区域最前方。
- **居中区域（`CenterContent`）**：可选的 `shrink-0` 居中插槽，用于放置搜索框、命令胶囊或标签页。
- **右侧区域（`shrink-0`）**：渲染 `Actions`（`gap-1.5`）；当 `ShowCaptionButtons` 为 `true` 且 `CaptionStyle` 为 `WindowCaptionStyle.Windows` 时，Windows 风格按钮紧随其后置于最右端。

### 高度与状态

- **标准与紧凑高度（`Compact`）**：默认高度为 `44 px`（`h-11`）；开启 `Compact="true"` 后切换为 `36 px`（`h-9`）并设置 `data-compact="true"`。
- **最大化状态（`IsMaximized`）**：将最大化按钮图标切换为还原图标并更新无障碍名称。
- **无控制按钮模式（`ShowCaptionButtons`）**：设为 `false` 时完全隐藏窗口控制按钮，适合作为嵌入式面板页头。

### 组合与通用属性

支持 AwAUI 通用属性：`Class` 合并工具类到标题栏容器、`Rest` 透传属性。根元素附带 `arc-title-bar` 部件类与 `data-compact`（`"true"` 或 `"false"`）。

### 设计 Token

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 内置窗口控制按钮与 `Actions` 操作项的悬停及焦点态过渡遵循 `ArcThemeManager.MotionLevel`：`Full` 播放平滑颜色过渡，`Reduced` 减弱过渡，`Off` 立即切换。

## 无障碍与键盘

- 根元素声明 `Role.Region` 与 `aria-label`（当 `Title` 非空时使用 `Title`，否则回退为 `"Title bar"`），方便辅助技术定位窗口标题栏区域。
- 内置的窗口控制按钮均为原生 `<button type="button">`，具备明确的 `aria-label`（`"Minimize window"`、`"Maximize window"` / `"Restore window"`、`"Close window"`），支持 `Tab` 聚焦、`Enter`/`Space` 激活及可见焦点环。
- 放入 `Leading`、`CenterContent` 或 `Actions` 的纯图标按钮请务必通过 `Rest` 或 `Attributes` 补充 `aria-label`。

## API 参考

`TitleBar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CaptionStyle` | `WindowCaptionStyle` | `Windows` | 平台控制按钮风格（Windows 右侧图标或 macOS 左侧红绿灯）。 |
| `Compact` | `bool` | `false` | 紧凑高度模式（`36 px`，默认 `44 px`）。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标题前的可选图标。 |
| `IsMaximized` | `bool` | `false` | 宿主窗口当前是否处于最大化状态（切换还原图标）。 |
| `ShowCaptionButtons` | `bool` | `true` | 是否显示内置窗口控制按钮。 |
| `Subtitle` | `string?` | `null` | 显示在主标题旁的可选副标题或文件路径。 |
| `Title` | `string` | `""` | 主标题文本。 |
| `Actions` | `NodeList?` | `null` | 渲染在右侧控制按钮前的自定义操作节点列表。 |
| `CenterContent` | `Node?` | `null` | 可选居中内容插槽（如搜索框或标签栏）。 |
| `Leading` | `Node?` | `null` | 渲染在图标与标题之前的自定义前置插槽。 |
| `OnClose` | `Action?` | `null` | 点击关闭按钮时触发。 |
| `OnMaximizeRestore` | `Action?` | `null` | 点击最大化或还原按钮时触发。 |
| `OnMinimize` | `Action?` | `null` | 点击最小化按钮时触发。 |
| `Class` | `string?` | `null` | 合并到标题栏根节点的 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传给根元素的未匹配属性。 |

## 配套类型

### `WindowCaptionStyle`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Windows` | `0` | 将 Windows 风格控制按钮放在标题栏最右侧。 |
| `MacOS` | `1` | 将 macOS 风格红绿灯圆点放在标题栏最左侧（位于 `Leading` 与标题之前）。 |

## 相关组件

- [Arc 窗口](/arc/arc-window)：集成 `TitleBar`、侧边栏、视口主体与状态栏的完整窗口外壳。
- [窗口控制按钮](/arc/window-caption-buttons)：Windows 与 macOS 风格的独立最小化/最大化/关闭按钮组。
- [页面标题栏](/arc/page-header)：适用于页面内滚动视口的标题、面包屑与操作区组合。
- [标签页](/arc/tabs)：适合嵌入 `CenterContent` 的标签导航组件。

## 源码

- `src/AwA.Arc.Primitives/Content/TitleBar.cs`
- NuGet 包：`AwAUI.Arc`
