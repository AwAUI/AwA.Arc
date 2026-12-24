---
title: "全屏面板"
summary: "可将任意内联内容平滑展开至全视口 Portal 覆盖层并支持按 Escape 退出的容器面板。"
---

<Demo name="FLIP morph expandable analytics stage" />

## 何时使用

`FullScreenPanel` 用于包裹遥测画布、SQL 检查器、代码视图或仪表盘卡片，让用户可以将其无缝放大到全视口覆盖层查看，再无感返回原页面位置。展开期间，原位置会保留带有虚线边框与 **Restore** 按钮的等高占位框，避免周围布局跳动；默认按 `Escape` 即可退出全屏。

- **高密度分析图表与遥测舞台**：让分析人员在不离开当前仪表盘路由的情况下，全屏查看细节序列或多列数据。
- **查询检视器与代码/Diff 预览**：搭配 `Mode="FullScreenMode.Viewport"`，在带毛玻璃遮罩的浮框中聚焦展示 SQL、JSON 或源码片段。
- **自定义头部工具栏**：通过 `HeaderActions` 在切换按钮旁挂载导出、筛选等操作，使其在内联与全屏两种状态下保持一致。

## 何时不用

- **弹出独立的模态确认框或表单任务**：请使用 [对话框](/arc/dialog) 或 [抽屉](/arc/drawer)。
- **切换整个应用窗口的操作系统级全屏 Chrome**：请使用 [Arc 窗口](/arc/arc-window) 或 [标题栏](/arc/title-bar)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

`FullScreenPanel` 既支持通过 `DefaultFullScreen` 非受控使用，也支持通过 `IsFullScreen` + `FullScreenChanged` 受控管理，或调用 `EnterFullScreen()`、`ExitFullScreen()`、`ToggleFullScreen()` 命令式切换。

```xml
@using AwA.Arc

<FullScreenPanel Title="集群遥测画布"
                 Mode="FullScreenMode.Overlay"
                 ExitOnEscape="true"
                 ShowToggleButton="true"
                 ShowEscapeHint="true">
    @* 可展开至全屏覆盖层的内联内容 *@
</FullScreenPanel>
```

```csharp
bool expanded = false;

var panel = new FullScreenPanel
{
    Title = "集群遥测画布",
    Mode = FullScreenMode.Overlay,
    IsFullScreen = expanded,
    FullScreenChanged = v => expanded = v,
    ExitOnEscape = true,
    Children = [canvasContent],
};
```

### 视口浮框模式（Viewport）

支持两种展示模式：`FullScreenMode.Overlay`（默认铺满整个视口边缘的 `fixed inset-0` 表面）与 `FullScreenMode.Viewport`（在带 `backdrop-filter: blur(6px)` 模糊遮罩 `bg-scrim` 之上以带边距的圆角卡片呈递）。

<Demo name="Viewport mode container" />

### 结构与占位保持

1. **标题栏**（`data-slot="arc-fullscreen-header"`）：包含可截断显示的 `Title`、`HeaderActions`、展开时可选的 `Press Esc to exit` 快捷键提示（`ShowEscapeHint`），以及内置的 `Full screen` / `Exit full screen` 切换按钮（`ShowToggleButton`）。
2. **滚动主体**（`data-slot="arc-fullscreen-body"`）：内联状态使用 `flex-auto` 以保留自适应高度面板的固有高度不坍塌，全屏状态下切换为 `min-h-0 flex-1 overflow-auto` 在固定视口内滚动。
3. **占位保持容器**（`data-slot="arc-fullscreen-placeholder"`）：内容通过 `Portal`（`OverlayZOrder.Toast - 10`）与 `DismissableLayer` 挂载到顶层时，原位置保留高度不小于 `_savedInlineHeight`（至少 `96` px）的虚线占位框与 **Restore** 按钮。

### 组合与外壳属性

`FullScreenPanel` 支持 `Class`（合并到内联面板与占位框）、`FullScreenClass`（合并到全屏展开后的浮层表面）、`Rest`（透传未匹配属性）、`HeaderActions` 与 `Children`。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **FLIP 弹簧形变**：进入全屏前调用 `CaptureInlineGeometry()` 记录内联卡片的 `BoundingRect`；挂载到 `Portal` 后计算受限位移与缩放差值（`scale = 0.975 → 1.0`），通过单个 `MotionValue`（`ArcSpring.Smooth`）驱动 `SetVisualOverride` 平滑过渡，全程零 DOM 重建。
- **减弱 / 关闭动效**：跳过 FLIP 弹簧形变（`_morphProgress.Jump(1.0)`），直接呈现出全屏表面。

## 无障碍与键盘

- 切换按钮带有 `type="button"` 与同步状态的 `aria-pressed="true"` / `"false"`。
- 当 `ExitOnEscape="true"` 时，`DismissableLayer` 与面板自身的 `OnKeyDown` 都会捕获 `Escape` 键并还原为内联布局。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在头部操作按钮、全屏切换按钮与面板内部控件之间移动焦点。 |
| `Enter` / `Space` | 激活聚焦的 **Full screen**、**Exit full screen** 或 **Restore** 按钮。 |
| `Escape` | 当 `ExitOnEscape="true"` 时退出全屏模式。 |

## API 参考

`FullScreenPanel` 的公开属性、回调与方法：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | 显示在切换按钮旁的可选面板标题。 |
| `Mode` | `FullScreenMode` | `Overlay` | 全屏展示模式（`Overlay` 铺满视口，或 `Viewport` 带遮罩留白卡片）。 |
| `IsFullScreen` | `bool?` | `null` | 受控全屏状态。 |
| `DefaultFullScreen` | `bool` | `false` | 非受控模式下的初始展开状态。 |
| `FullScreenChanged` | `Action<bool>?` | `null` | 进入或退出全屏状态时触发的回调。 |
| `ShowToggleButton` | `bool` | `true` | 是否在标题栏显示内置的进入/退出全屏按钮。 |
| `ExitOnEscape` | `bool` | `true` | 是否允许按 `Escape` 键退出全屏恢复内联布局。 |
| `ShowEscapeHint` | `bool` | `true` | 展开时是否在退出按钮旁显示 `Press Esc to exit` 快捷键提示。 |
| `HeaderActions` | `NodeList?` | `null` | 渲染在标题栏切换按钮旁的额外操作节点。 |
| `Children` | `NodeList?` | `null` | 渲染在面板主体内的子节点内容。 |
| `Class` | `string?` | `null` | 合并到内联面板及其占位容器的额外 Tailwind 类名。 |
| `FullScreenClass` | `string?` | `null` | 合并到全屏展开后浮层表面的可选 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到面板表面根元素的未匹配属性字典。 |
| `EnterFullScreen()` / `ExitFullScreen()` / `ToggleFullScreen()` | `方法` | `—` | 命令式进入、退出或切换全屏模式。 |

## 配套类型

### `FullScreenMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Overlay` | `0` | 贴合整个视口边缘铺满展示（`fixed inset-0`）。 |
| `Viewport` | `1` | 在带模糊背景遮罩的视口内以留白圆角卡片形式展开。 |

## 相关组件

- [回到顶部](/arc/back-to-top)：滚动偏移超过阈值后浮现的返回顶部触发器。
- [循环面板](/arc/cyclic-panel)：首尾无缝循环滑动的固定槽位容器。
- [吸顶](/arc/sticky)：可配置偏移量、层级与吸顶阴影的边缘固定包装容器。
- [磁贴面板](/arc/tile-panel)：支持跨行跨列的 Bento 仪表盘网格布局。
- [瀑布流面板](/arc/waterfall-panel)：按最短列均衡排布不等高卡片的多列瀑布流布局。

## 源码

- `src/AwA.Arc.Primitives/Layout/FullScreenPanel.cs`
- NuGet 包：`AwAUI.Arc`
