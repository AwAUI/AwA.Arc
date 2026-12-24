---
title: "Arc 窗口"
summary: "集成标题栏、可选侧边栏、可滚动视口主体与底部状态栏的桌面应用窗口外壳。"
---

<Demo name="Complete desktop application window chrome" />

## 何时使用

`ArcWindow` 是带完整外观的桌面应用窗口外壳，在统一的主题容器中组合了内置 [标题栏](/arc/title-bar)、可选固定宽度 `Sidebar`、可滚动 `Children` 内容视口以及可选底部 `StatusBar`，并通过可控的 `ArcWindowState` 状态机处理 `Normal`、`Maximized`、`Minimized` 与 `Closed` 切换。

- **桌面 IDE 与工作台应用**：将 `Sidebar`（文件浏览器或导航树）、`TitleBarCenter`（命令栏或分支徽章）与 `StatusBar`（编译状态、编码、目标框架）组合在同一个窗口外壳中。
- **单文档编辑器与预览窗口**：省略 `Sidebar`，仅保留标题栏上的 `Icon`、`Title`、`Subtitle`、`TitleBarActions` 与底部 `StatusBar`，打造专注的 Markdown、代码或预览界面。
- **多窗口画布与可嵌入桌面模拟**：通过 `WindowState` 与 `WindowStateChanged` 在工作区切换器、多窗格画布或交互式文档中托管可控制的窗口实例。
- **跨平台 Windows 与 macOS 外观切换**：只需切换 `CaptionStyle` 为 `WindowCaptionStyle.Windows`（右侧图标按钮）或 `WindowCaptionStyle.MacOS`（左侧红绿灯圆点），无需重构外层布局。

## 何时不用

- **只需要顶部标题条而不包含主体与状态栏**：使用 [标题栏](/arc/title-bar)，可直接接入自定义容器并单独绑定 `OnMinimize`、`OnMaximizeRestore` 与 `OnClose`。
- **侧边栏或页签需要贴顶通栏显示**：在自定义页头中嵌入独立的 [窗口控制按钮](/arc/window-caption-buttons)，避免内置 `TitleBar` 占用顶部空间。
- **工作区内部的模态任务或侧滑抽屉**：确认弹窗或次级编辑面板应使用 [对话框](/arc/dialog)、[抽屉](/arc/drawer) 或 [底部抽屉](/arc/bottom-sheet)，而非嵌套窗口。
- **需要可拖拽分割线与多标签页停靠的复杂工作区**：在 `ArcWindow` 主体内使用 [停靠布局](/arc/dock-layout)。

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

<ArcWindow Title="AwA.Arc Studio"
           Subtitle="MainWorkspace.slnx"
           Icon="@ArcIcons.Layers"
           CaptionStyle="WindowCaptionStyle.MacOS"
           WindowState="@_windowState.Value"
           WindowStateChanged="@(s => _windowState.Value = s)"
           Sidebar="@_sidebarNode"
           StatusBar="@_statusNode">
    <Div Class="flex flex-col gap-2">
        <Text Class="text-sm font-semibold text-foreground">工作区视口</Text>
        <Text Class="text-xs text-secondary">主体区域在标题栏与状态栏之间独立滚动。</Text>
    </Div>
</ArcWindow>
```

### C# 用法

```csharp
using AwA.Arc;
using AwAUI.UI;

new ArcWindow
{
    Title = "AwA.Arc Studio",
    Subtitle = "MainWorkspace.slnx",
    Icon = ArcIcons.Layers,
    CaptionStyle = WindowCaptionStyle.Windows,
    DefaultWindowState = ArcWindowState.Normal,
    TitleBarCenter = commandPill,
    TitleBarActions = [syncButton],
    Sidebar = sidebarNode,
    StatusBar = statusNode,
    Children = [workspaceView],
};
```

## 示例

### 极简 macOS 文档窗口

省略 `Sidebar` 即可获得干净的单文档编辑器或预览窗口，同时保留 `CaptionStyle="WindowCaptionStyle.MacOS"` 与可选的 `StatusBar`。

<Demo name="Minimal macOS document window" />

## 结构与状态

### 外壳插槽

`ArcWindow` 在外层边框与阴影容器内按顺序组织四个区域：

- **页头（`TitleBar`）**：当 `ShowTitleBar` 为 `true`（默认）时自动渲染，透传 `Title`、`Subtitle`、`Icon`、`CaptionStyle`、`TitleBarCenter` 与 `TitleBarActions`，并将控制按钮接入 `ArcWindowState`。
- **侧边栏（`Sidebar`）**：可选的左侧固定栏（`w-52 shrink-0`），与主体之间以细边框分隔。
- **内容视口（`Children`）**：弹性可滚动主区域（`min-w-0 min-h-0 flex-1 overflow-auto p-4`），占据剩余高度与宽度。
- **状态栏（`StatusBar`）**：可选的 `28 px`（`h-7`）底部栏，带有 `data-slot="arc-window-status-bar"` 属性。

### 窗口状态

`ArcWindow` 同时支持受控模式（`WindowState` + `WindowStateChanged`）与非受控模式（`DefaultWindowState`）：

- **`Normal`**：带 `rounded-surface` 圆角外框（`min-h-[220px]`），完整呈现标题栏、主体与状态栏。
- **`Maximized`**：切换为直角贴边外框（`rounded-none`，`min-h-[280px]`），并将最大化图标切换为还原。
- **`Minimized`**：收起侧边栏、主体视口与状态栏，仅在标题栏下方保留紧凑的 `"Window minimized"` 提示条；再次点击最小化可恢复为 `Normal`。
- **`Closed`**：返回空 `Fragment`，从视图树中移除窗口外壳。

### 组合与通用属性

支持 AwAUI 通用属性：`Class` 合并工具类到外框、`Rest` 透传属性、`Children` 接收 `NodeList`。根节点附带 `arc-window` 部件类与 `data-window-state`（`"normal"`、`"maximized"` 或 `"minimized"`）。

### 设计 Token

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 控制按钮具备平滑的悬停背景与关闭按钮危险态高亮过渡；`ArcWindowState` 状态切换即时响应且无后台空转计时器。
- 严格遵循 `ArcThemeManager.MotionLevel`：`Full` 播放完整颜色与高亮过渡，`Reduced` 减弱过渡曲线，`Off` 立即切换无动画。

## 无障碍与键盘

- 窗口根节点设置 `Role.Region`，`aria-label` 与 `Title` 保持同步，并通过 `data-window-state` 暴露当前状态，便于屏幕阅读器识别区域地标。
- 内置控制按钮均为原生 `<button type="button">`，自带清晰的 `aria-label`（`"Minimize window"`、`"Maximize window"` / `"Restore window"`、`"Close window"`），支持 `Tab` 聚焦、`Enter`/`Space` 触发与 `focus-visible:ring-2` 焦点环。
- 请为窗口设置语义明确的 `Title`，并为放入 `TitleBarActions` 的纯图标按钮提供描述性 `aria-label`。

## API 参考

`ArcWindow` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CaptionStyle` | `WindowCaptionStyle` | `Windows` | Windows 图标按钮或 macOS 红绿灯圆点风格。 |
| `DefaultWindowState` | `ArcWindowState` | `ArcWindowState.Normal` | 非受控模式下的初始窗口状态。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标题栏左侧的可选应用图标。 |
| `ShowTitleBar` | `bool` | `true` | 是否显示内置 `TitleBar`。 |
| `Subtitle` | `string?` | `null` | 显示在主标题旁的可选副标题。 |
| `Title` | `string` | `"Arc Window"` | 标题栏文字，同时作为外层区域 `aria-label`。 |
| `WindowState` | `ArcWindowState?` | `null` | 受控窗口状态；省略时回退使用 `DefaultWindowState`。 |
| `Sidebar` | `Node?` | `null` | 可选的左侧导航栏插槽。 |
| `StatusBar` | `Node?` | `null` | 可选的底部状态栏插槽。 |
| `TitleBarActions` | `NodeList?` | `null` | 渲染在标题栏右侧控制按钮前的自定义操作节点列表。 |
| `TitleBarCenter` | `Node?` | `null` | 可选的标题栏居中内容插槽。 |
| `WindowStateChanged` | `Action<ArcWindowState>?` | `null` | 点击最小化、最大化/还原或关闭导致窗口状态变化时触发。 |
| `Children` | `NodeList?` | `null` | 渲染在可滚动视口内的主窗口内容节点。 |
| `Class` | `string?` | `null` | 合并到外层窗口框架的 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传给根元素的未匹配属性。 |

## 配套类型

### `ArcWindowState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Normal` | `0` | 默认常规窗口状态，圆角边框，显示标题栏、主体与可选状态栏。 |
| `Maximized` | `1` | 最大化状态，切换为直角边框（`rounded-none`）并显示还原图标。 |
| `Minimized` | `2` | 最小化状态，收起主体与状态栏并在标题栏下显示紧凑折叠条。 |
| `Closed` | `3` | 关闭状态，渲染空 `Fragment` 隐藏窗口。 |

### `WindowCaptionStyle`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Windows` | `0` | 右侧排列的 Windows 风格最小化、最大化/还原与关闭图标按钮。 |
| `MacOS` | `1` | 左侧排列的 macOS 风格红、黄、绿三色圆点控制按钮。 |

## 相关组件

- [标题栏](/arc/title-bar)：包含图标、副标题、自定义操作与窗口按钮的独立标题栏。
- [窗口控制按钮](/arc/window-caption-buttons)：支持 Windows 与 macOS 两种风格的独立最小化/最大化/关闭按钮组。
- [停靠布局](/arc/dock-layout)：适用于 IDE 工作区的多窗格分割与标签页停靠容器。
- [对话框](/arc/dialog)：居中模态弹层，用于确认操作与短表单输入。

## 源码

- `src/AwA.Arc.Primitives/Content/ArcWindow.cs`
- NuGet 包：`AwAUI.Arc`
