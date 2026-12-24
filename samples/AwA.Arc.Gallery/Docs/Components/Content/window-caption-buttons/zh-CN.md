---
title: "窗口控制按钮"
summary: "独立的最小化、最大化/还原与关闭按钮组，支持 Windows 图标与 macOS 红绿灯两种风格。"
---

<Demo name="Interactive Windows & macOS caption clusters" />

## 何时使用

`WindowCaptionButtons` 是 [标题栏](/arc/title-bar) 内置的最小化、最大化/还原与关闭按钮组合，也可作为独立组件嵌入到任意自定义顶栏中。

- **通栏侧边栏与顶部标签栏**：当应用采用浏览器式顶部页签或通顶侧边栏，不希望使用固定高度的 `TitleBar` 时，可将按钮组直接放在自定义页头的角落。
- **模态弹窗与固定尺寸工具窗口**：关闭 `CanMinimize` 与 `CanMaximize` 可仅保留关闭按钮；对不可调整大小的工具浮窗仅保留关闭与最小化按钮。
- **多窗口工作区与桌面外壳模拟**：通过 `StyleMode` 并排或动态切换 Windows 11 图标与 macOS 红绿灯，并通过 `OnMinimize`、`OnMaximizeRestore` 与 `OnClose` 响应交互。
- **受控窗口状态同步**：将 `IsMaximized` 绑定到宿主窗口状态，使 Windows 风格图标在 `Maximize2` 与 `Minimize2`（还原）之间切换并自动更新无障碍标签。

## 何时不用

- **标准窗口标题栏（含图标、主副标题与操作区）**：使用 [标题栏](/arc/title-bar)，自动处理平台左右对齐、文本截断与紧凑高度。
- **需要带侧边栏与状态栏的完整窗口外壳**：使用 [Arc 窗口](/arc/arc-window)，开箱即用地集成 `TitleBar` 与 `ArcWindowState`。
- **关闭页面内的弹窗、抽屉或卡片**：使用 [对话框](/arc/dialog) 或 [抽屉](/arc/drawer) 自带的关闭按钮，或普通图标 [按钮](/arc/button)。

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

<WindowCaptionButtons StyleMode="WindowCaptionStyle.MacOS"
                      IsMaximized="@_maximized.Value"
                      OnMinimize="@(() => HandleMinimize())"
                      OnMaximizeRestore="@(() => _maximized.Value = !_maximized.Value)"
                      OnClose="@(() => HandleClose())" />
```

### C# 用法

```csharp
using AwA.Arc;

new WindowCaptionButtons
{
    StyleMode = WindowCaptionStyle.Windows,
    IsMaximized = _maximized,
    CanMinimize = true,
    CanMaximize = true,
    CanClose = true,
    OnMinimize = HandleMinimize,
    OnMaximizeRestore = () => _maximized = !_maximized,
    OnClose = HandleClose,
};
```

## 示例

### 对话框与工具窗口能力开关

通过 `CanMinimize`、`CanMaximize` 与 `CanClose` 隐藏不需要的控制按钮——例如模态对话框仅显示关闭按钮，固定尺寸工具窗口隐藏最大化按钮。

<Demo name="Dialog & utility capability flags" />

## 结构与状态

### 平台风格

- **`WindowCaptionStyle.Windows`**（默认）：按最小化（`ArcIcons.Minus`）、最大化/还原（`ArcIcons.Maximize2` / `ArcIcons.Minimize2`）、关闭（`ArcIcons.X`）顺序排列 `32×36 px`（`h-8 w-9`）圆角按钮，间距 `gap-0.5`；关闭按钮悬停时切换为 `hover:bg-danger hover:text-accent-foreground` 危险红高亮。
- **`WindowCaptionStyle.MacOS`**：按 macOS 原生从左到右顺序排列关闭（`#FF5F57`）、最小化（`#FEBC2E`）、最大化/还原（`#28C840`）三个 `12×12 px`（`size-3`）圆形红绿灯圆点（`rounded-pill border border-black/15`），间距 `8 px`（`gap-2`）。

### 能力开关与最大化状态

- **`CanMinimize` / `CanMaximize` / `CanClose`**：设为 `false` 时从节点树中省略对应按钮，其余按钮自然靠拢，不留空白占位。
- **`IsMaximized`**：切换 Windows 风格的最大化/还原图标，并将两种平台下的无障碍标签在 `"Maximize window"` 与 `"Restore window"` 之间同步更新。

### 组合与通用属性

支持 AwAUI 通用属性：`Class` 合并工具类到按钮组容器、`Rest` 透传属性。根元素带有 `arc-window-caption-buttons` 部件类与 `data-caption-style`（`"windows"` 或 `"macos"`），每个按钮带有 `data-slot`（`"arc-caption-minimize"`、`"arc-caption-maximize"` 或 `"arc-caption-close"`）。

### 设计 Token

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- Windows 风格按钮通过 `transition-colors` 平滑过渡悬停背景与关闭危险高亮；macOS 红绿灯圆点通过 `transition-all` 在悬停时提供亮度反馈。
- 严格遵循 `ArcThemeManager.MotionLevel`：`Full` 播放标准过渡，`Reduced` 减弱视觉变化，`Off` 立即响应无动画。

## 无障碍与键盘

- 按钮组容器声明 `Role.Group` 与 `aria-label="Window controls"`。
- 每个可见按钮均渲染为原生 `<button type="button">`，带有明确的 `aria-label`（`"Minimize window"`、`"Maximize window"` 或 `"Restore window"`、`"Close window"`）。
- 所有可见按钮均可通过 `Tab` 聚焦、`Enter` 或 `Space` 触发，并显示 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环。

## API 参考

`WindowCaptionButtons` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CanClose` | `bool` | `true` | 为 true 时显示关闭按钮。 |
| `CanMaximize` | `bool` | `true` | 为 true 时显示最大化/还原按钮。 |
| `CanMinimize` | `bool` | `true` | 为 true 时显示最小化按钮。 |
| `IsMaximized` | `bool` | `false` | 将 Windows 最大化图标切换为还原，并同步更新按钮标签。 |
| `StyleMode` | `WindowCaptionStyle` | `Windows` | Windows 图标按钮或 macOS 红绿灯圆点风格。 |
| `OnClose` | `Action?` | `null` | 点击关闭按钮时触发。 |
| `OnMaximizeRestore` | `Action?` | `null` | 点击最大化或还原按钮时触发。 |
| `OnMinimize` | `Action?` | `null` | 点击最小化按钮时触发。 |
| `Class` | `string?` | `null` | 合并到按钮组容器的 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传给根元素的未匹配属性。 |

## 配套类型

### `WindowCaptionStyle`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Windows` | `0` | 带悬停反馈与危险色关闭高亮的 Windows 图标控制按钮组。 |
| `MacOS` | `1` | 按关闭、最小化、最大化/还原顺序排列的红、黄、绿 macOS 圆点控制组。 |

## 相关组件

- [Arc 窗口](/arc/arc-window)：集成 `TitleBar`、侧边栏、视口主体与状态栏的完整窗口外壳。
- [标题栏](/arc/title-bar)：包含图标、副标题、居中插槽、操作区与内置控制按钮的窗口页头。
- [页面标题栏](/arc/page-header)：包含面包屑、标题与操作按钮的页面级页头区块。
- [按钮](/arc/button)：用于关闭卡片、弹窗或面板的标准图标按钮。

## 源码

- `src/AwA.Arc.Primitives/Content/WindowCaptionButtons.cs`
- NuGet 包：`AwAUI.Arc`
