---
title: "启动屏"
summary: "启动过渡遮罩组件，集成品牌徽标、实时状态文案、确定/不确定进度条与可选自动关闭计时器。"
---

<Demo name="Interactive launch sequence" />

## 何时使用

`SplashScreen` 用于在应用或工作区初始化期间展示品牌徽标、主标题、版本副标题与实时加载进度。它直接渲染在当前 `UIRoot` 内（支持内联卡片或 `Fullscreen="true"` 全视口 Portal 遮罩），避免了跨平台桌面、浏览器或无头环境下独立启动窗口带来的闪烁与兼容限制。

- **应用初始化加载**：在加载本地缓存、主题令牌或鉴权凭证时，实时反馈阶段状态（例如 `"Hydrating OKLCH theme ramps…"`）。
- **定时展示与自动退出**：配置 `AutoCloseMs` 自动结束启动画面，或通过 `Open` 绑定异步初始化完成状态。
- **可跳过的加载引导卡片**：开启 `Dismissible="true"` 显示 `"Skip"` 按钮，允许用户在后台继续加载时手动跳过。

## 何时不用

- **已打开页面内的局部卡片或列表加载**：请使用 [Skeleton](/arc/skeleton) 或 [Progress ring](/arc/progress-ring)，以免遮挡可用区域。
- **需要用户确认或选择的阻断式弹窗**：请使用 [Dialog](/arc/dialog)。
- **表单或工具栏中的行内进度提示**：请使用 [Progress](/arc/progress)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<SplashScreen Open="@_isLoading"
              OpenChanged="@(v => _isLoading = v)"
              Title="AwA.Arc Workbench"
              Subtitle="Version 2.4.0"
              StatusMessage="@_statusMessage"
              Progress="@_progress"
              Dismissible="true" />
```

### C# 代码用法

```csharp
using AwA.Arc;

var splash = new SplashScreen
{
    Title = "AwA.Arc Workbench",
    Subtitle = "Version 2.4.0",
    StatusMessage = "Hydrating OKLCH theme ramps…",
    Progress = 72,
    Dismissible = true,
    AutoCloseMs = 3000,
    OpenChanged = open => OnSplashChanged(open),
};
```

## 示例

### 不确定进度启动卡片

当启动耗时无法预估时，将 `Progress` 设为 `null`，进度条会切换为连续脉冲动画（`animate-pulse`）的不确定加载状态。

<Demo name="Indeterminate boot card" />

## 结构与状态

1. **品牌徽标（`Logo` / `Icon`）**：支持传入自定义 `Logo` 节点；未指定时默认渲染 `56 × 56 px`（`size-14`）强调色圆角徽标（`rounded-surface shadow-floating`），内部显示 `Icon`（默认 `ArcIcons.Sparkles`）。
2. **标题与副标题（`Title`、`Subtitle`）**：居中的产品名称（`text-lg font-semibold`）及可选的版本或副标题行（`text-xs text-secondary`）。
3. **进度轨道（`data-slot="arc-splash-progress"`）**：`208 px`（`w-52`）胶囊轨道，根据 `Progress` 显示 `0..100%` 确定进度或不确定脉冲条。
4. **状态文案（`StatusMessage`）**：支持等宽数字百分比格式（例如 `"Initializing workspace... (72%)"`）。
5. **跳过按钮（`Dismissible`）**：开启后在底部显示 `"Skip"` 胶囊按钮（`data-slot="arc-splash-dismiss"`），点击后通过 `OpenChanged` 关闭启动屏。

### 内联卡片与全屏 Portal 模式

- **`Fullscreen = false`（默认）**：渲染为带边框与阴影的内联卡片（`min-h-[240px] rounded-surface border bg-surface p-8 shadow-resting`），适合嵌入展示区或工作台面板。
- **`Fullscreen = true`**：通过 `OverlayZOrder.Toast` 层级的 `Portal` 铺满整个视口（`fixed inset-0 z-50 bg-background/95 p-8`），直到受控关闭、点击跳过或达到 `AutoCloseMs`。

### 自动关闭计时器

当 `AutoCloseMs > 0` 时，`SplashScreen` 会在打开后通过 `Root.Clock` 调度一次性自动关闭计时器，并在组件卸载时自动清理。

### 最佳实践

- **提供清晰的 `StatusMessage`**：向用户说明当前正在执行的阶段（例如 `"Connecting to workspace daemon…"`），避免笼统的 `"Loading..."`。
- **保持 `Title` 简洁明确**：它同时作为屏幕阅读器播报的 `aria-label`。
- **长耗时启动建议开启 `Dismissible` 或设置超时**：防止全屏模式下因网络阻塞导致用户无法进入工作区。

### 设计令牌

组件及样式表引用的主题令牌包括：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 当 `Progress` 在 `0` 到 `100` 之间更新时，进度条宽度通过 `transition-all duration-200` 平滑过渡。
- 不确定模式（`Progress = null`）使用 `animate-pulse` 指示持续加载；`AutoCloseMs` 通过 `Root.Clock` 调度，确保在桌面、浏览器与无头测试中计时一致。

## 无障碍与键盘

- **语义角色**：容器带有 `Role.Status` 与 `AriaLabel = Title`，并同步输出 `data-fullscreen` 与 `data-progress` 状态属性。
- **键盘焦点**：当 `Dismissible="true"` 时，`"Skip"` 按钮（`type="button"`）提供 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环，可通过 `Enter` 或 `Space` 激活关闭。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 当 `Dismissible` 为 `true` 时，将焦点移动到 `"Skip"` 按钮。 |
| `Enter` / `Space` | 激活当前聚焦的 `"Skip"` 按钮以关闭启动屏。 |

## API 参考

`SplashScreen` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoCloseMs` | `int` | `0` | 可选的自动关闭毫秒数；`<= 0` 时禁用自动关闭。 |
| `DefaultOpen` | `bool` | `true` | 非受控模式下的初始可见状态。 |
| `Dismissible` | `bool` | `false` | 为 `true` 时显示 `"Skip"` 跳过按钮。 |
| `Fullscreen` | `bool` | `false` | 为 `true` 时通过 Portal 渲染为固定全视口遮罩（`OverlayZOrder.Toast`）。 |
| `Icon` | `SvgDocument?` | `null` | 居中徽标内显示的可选品牌图标（默认使用 `ArcIcons.Sparkles`）。 |
| `Logo` | `Node?` | `null` | 可选的自定义 Logo 节点，设置后覆盖默认 `Icon` 徽标。 |
| `Open` | `bool?` | `null` | 受控模式下的显隐状态。 |
| `Progress` | `double?` | `null` | `0..100` 的确定进度百分比；为 `null` 时显示不确定进度条。 |
| `StatusMessage` | `string?` | `"Initializing workspace..."` | 进度条下方显示的实时状态提示文案。 |
| `Subtitle` | `string?` | `null` | 显示在 `Title` 下方的可选副标题或版本号。 |
| `Title` | `string` | `"AwA.Arc"` | 主产品或应用名称（同时用作 `aria-label`）。 |
| `OpenChanged` | `Action<bool>?` | `null` | 启动屏打开或关闭时触发的回调。 |
| `Class` | `string?` | `null` | 合并到启动屏表面的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的其余未匹配属性。 |

## 相关组件

- [Progress](/arc/progress)：用于行内任务进度的线性确定/不确定进度条。
- [Progress ring](/arc/progress-ring)：适用于紧凑卡片或按钮的环形进度指示器。
- [Skeleton](/arc/skeleton)：在已渲染页面中用于局部数据加载占位。
- [Dialog](/arc/dialog)：用于用户确认与短表单的居中模态对话框。

## 源码

- `src/AwA.Arc.Primitives/Overlays/SplashScreen.cs`
- NuGet 包：`AwAUI.Arc`
