---
title: "插图宿主"
summary: "面向 Arc 动态架构插图的可复用保留模式 DrawingSurface 宿主容器。"
---

<Demo name="Arc retained DrawingSurface host" />

## 何时使用

`Illustration` 是 Arc 所有动态架构示意图（[数据流](/arc/data-flow)、[多区域故障转移](/arc/multi-region-failover)、[支付流程](/arc/payment-flow)、[向量搜索](/arc/vector-search)）共用的外框宿主与保留模式场景图引擎。当你需要通过 `OnPaint` 绘制自定义的动态系统示意图，并希望直接复用 `UIClock` 调度、双层保留 `DrawingSurface` 缓存、播放控制栏、键盘快捷键以及减弱动效静态海报机制时，可直接使用 `Illustration`。

- **自定义架构流程图**：通过 `OnPaint` 委托与主题响应式的 `IllustrationPalette` 令牌，绘制边缘节点 → 网关 → 缓存 → 主库等自定义拓扑动画。
- **文档头图与空状态插画**：嵌入轻量级矢量动画，在浅色/深色主题和 DPI 切换时自动重绘，且动画帧期间零 DOM 重建。
- **确定性动画测试与步骤回放**：借助 `Advance(double seconds)`、`Restart()`、`Play()` 与 `Pause()` 精确推进或冻结画面。

## 何时不用

- **直接使用内置经典场景**：若需求恰好匹配数据流、多区域故障转移、支付流程或向量搜索，请直接使用 [数据流](/arc/data-flow)、[多区域故障转移](/arc/multi-region-failover)、[支付流程](/arc/payment-flow) 或 [向量搜索](/arc/vector-search)。
- **展示真实的定量监控图表**：需要呈现实时业务指标、趋势或占比时，请使用 [折线图](/arc/line-chart)、[柱状图](/arc/bar-chart) 或 [仪表盘](/arc/gauge)。
- **仅需静态插图或位图展示**：若不需要矢量时间轴或步骤脚本，使用常规 `Card` 或图片元素会更轻量。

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

未设置 `OnPaint` 时，`Illustration` 会渲染内置的极简双源 → 旋转核心 → 双目标管道示意图；设置 `OnPaint` 后，舞台会交由你的 `(DrawingContext dc, Rect bounds, float phase, IllustrationPalette palette)` 回调进行绘制。

```xml
@using AwA.Arc

<Illustration Title="自定义管道插图"
              Badge="60fps 保留绘制"
              Caption="原始数据包以空心圆点进入核心转换，并作为实心强调色方块扇出。"
              DefaultPlaying="true"
              ShowControls="true"
              IsCaptionVisible="true"
              Speed="1" />
```

```csharp
var diagram = new Illustration
{
    Title = "边缘请求生命周期",
    Badge = "自定义 OnPaint",
    Caption = "边缘 PoP → API 网关 → Redis 缓存 → 主存储。",
    CanvasHeight = 200f,
    OnPaint = (dc, bounds, phase, pal) =>
    {
        float cy = bounds.Center.Y;
        var p0 = new Point(bounds.X + 40f, cy);
        var p1 = new Point(bounds.Right - 40f, cy);
        dc.DrawLine(p0, p1, pal.BorderStrong, new Stroke(1.5f, StrokeCap.Round));

        float px = p0.X + (p1.X - p0.X) * phase;
        dc.FillRoundRect(new RoundRect(new Rect(px - 4.5f, cy - 4.5f, 9f, 9f), 2.2f), pal.Accent);
    },
};
```

### 自定义 OnPaint 场景

`OnPaint` 回调会接收当前 `DrawingContext`、画布区域 `bounds`、`[0, 1)` 范围内的归一化相位 `phase`，以及从 `ArcThemeManager.Tokens` 派生的 `IllustrationPalette`。由于每一帧仅使 `DrawingSurface` 失效重绘，动画播放期间 `BuildCount` 始终保持不变。

<Demo name="Custom OnPaint scene" />

### 减弱动效静态海报帧

当 `ArcThemeManager.MotionLevel` 或实例级 `MotionLevelOverride` 为 `Reduced` 或 `Off` 时，`Illustration` 会立即停止 `UIClock` 定时器，将 `IsPoster` 设为 `true`，隐藏播放/倍速/重播按钮，并渲染平稳的静态海报帧。

<Demo name="Reduced motion poster frame" />

### 结构与播放控制

1. **标题栏**（使用默认宿主外观时）：包含可选的 `Title`、可选的 `Badge` 胶囊徽标，以及在 `ShowControls` 与 `IsPlaybackButtonVisible` 均为 true 时显示的倍速（`0.5×` / `1×` / `2×`）与重播按钮。
2. **保留模式 `DrawingSurface` 舞台**：绘制 16 px 点阵底纹（`ShowDottedBackdrop`）、缓存的静态 `DisplayList` 层（子类使用场景图时）以及零分配的动态层。
3. **底部说明栏**：`IsCaptionVisible` 开启时绘制带淡入淡出切换效果的 `CurrentCaption`，右侧附带圆形播放/暂停按钮（`IsPlaybackButtonVisible`）。

### 组合与外壳属性

`Illustration` 支持 `Class`（合并到外层卡片）、`Rest`（透传未匹配属性）与 `Ref`。既可通过 `IsPlaying`、`Paused`、`DefaultPlaying`、`Speed` 进行声明式控制，也可调用 `Play()`、`Pause()`、`TogglePlay()`、`SetSpeed(double)`、`Restart()`、`Advance(double)` 进行命令式控制。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **双层保留式渲染**：静态几何图元只录制一次到 `DisplayList`（仅在主题、缩放或文案改变时递增 `StaticLayerRebuildCount`），动态数据包、忙碌圆环和 `OnPaint` 场景以 60 fps（`UIClock` 16ms 间隔）在动态层零分配绘制。
- **确定性推进**：`Advance(double seconds)` 允许在测试或外层编排器中精确推进指定秒数，避免墙钟抖动。
- **遵循 `ArcThemeManager.MotionLevel`**：`Full` 模式下在挂载且处于播放状态时持续运行 `UIClock`；`Reduced` 与 `Off` 模式立即切换为静态海报帧并清理定时器。

## 无障碍与键盘

- 根容器设置了 `role="region"`、`tabindex="0"`、`aria-label`（由 `Label` 控制，默认 `"System illustration"`），以及与 `CurrentCaption` 同步的 `aria-description`。
- 头部和底部的交互按钮（`Cycle playback speed`、`Restart illustration`、`Play illustration` / `Pause illustration`）均带有明确的 `aria-label` 与 `focus-visible` 焦点环。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在插图区域与控制按钮之间移入或移出焦点。 |
| `Enter` / `Space` | 插图区域聚焦时切换播放/暂停（`Play` / `Pause`），按钮聚焦时触发对应操作。 |
| `R` | 将场景重置到初始步骤与相位 `0`。 |

## API 参考

`Illustration` 的公开属性、事件与方法：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | 显示在画布上方的可选标题。 |
| `Badge` | `string?` | `null` | 显示在标题旁的胶囊徽标文本。 |
| `Caption` | `string?` | `null` | 静态说明文字覆盖（设置后替代步骤说明）。 |
| `Label` | `string?` | `"System illustration"` | 面向屏幕阅读器的区域无障碍名称（`aria-label`）。 |
| `CanvasWidth` | `float` | `560` | 逻辑画布宽度（最小 `260`）。 |
| `CanvasHeight` | `float` | `220` | 逻辑画布高度（最小 `140`；内置场景未显式指定时自动缩放）。 |
| `DefaultPlaying` | `bool` | `true` | 非受控模式下的初始播放状态。 |
| `IsPlaying` | `bool?` | `null` | 受控播放状态。 |
| `Paused` | `bool?` | `null` | 受控暂停别名（`true` 表示暂停）。 |
| `Speed` | `double` | `1` | 播放速度倍率，限制在 `0.25`–`4.0`。 |
| `ShowControls` | `bool` | `true` | 是否显示播放控制栏（播放/暂停、重播、倍速）。 |
| `IsCaptionVisible` | `bool` | `true` | 是否显示画布下方的说明文字。 |
| `IsPlaybackButtonVisible` | `bool` | `true` | 是否显示播放/暂停及倍速/重播按钮。 |
| `AccentColor` | `Color?` | `主题强调色` | 传递给场景的可选强调色覆盖。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级动效等级覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | 自定义矢量场景绘制回调 `(dc, bounds, phase, palette)`。 |
| `IsPlayingChanged` | `Action<bool>?` | `null` | 播放或暂停状态切换时触发。 |
| `OnStepChanged` | `Action<int, string>?` | `null` | 步骤变更时触发的回调。 |
| `StepChanged` | `event EventHandler<IllustrationStepChangedEventArgs>?` | `—` | 步骤变更时触发的标准 .NET 事件。 |
| `Class` | `string?` | `null` | 合并到外层卡片的额外 Tailwind / Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Step` / `StepCount` | `int` | `0 / 1` | 当前 0 基步骤索引与总步骤数。 |
| `CurrentCaption` | `string` | `只读` | 当前显示的说明文本（`Caption` 覆盖或实时步骤说明）。 |
| `IsPoster` / `CurrentlyPlaying` / `IsAnimating` | `bool` | `只读` | 静态海报标记、当前播放状态与定时器运行状态。 |
| `HoveredNodeId` | `string?` | `只读` | 当前悬停的场景节点 ID，未悬停时为 `null`。 |
| `BuildCount` / `PaintCount` / `StaticLayerRebuildCount` | `int` | `只读` | 构建次数、舞台绘制次数与静态 `DisplayList` 重建次数诊断指标。 |
| `SceneNodeCount` / `PacketCount` | `int` | `只读` | 场景节点数与 64 槽位池中活跃的数据包数量。 |
| `Play()` / `Pause()` / `TogglePlay()` | `方法` | `—` | 命令式控制播放状态。 |
| `SetSpeed(double)` / `Restart()` / `Advance(double)` | `方法` | `—` | 设置倍速、重置到第 0 步或确定性推进指定秒数。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧、`UIClock` 播放与过渡动效。 |
| `Reduced` | `1` | 减弱动效：停止动画定时器并呈现静态海报帧。 |
| `Off` | `2` | 关闭动效：立即切换为静态海报帧并隐藏控制按钮。 |

### `IllustrationPalette` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Background` | `Color` | `—` | 页面背景色令牌（`ArcDesignTokens.Background`）。 |
| `Surface` | `Color` | `—` | 卡片与节点表面色令牌（`ArcDesignTokens.Surface`）。 |
| `SurfaceMuted` | `Color` | `—` | 柔和表面填充色（`ArcDesignTokens.SurfaceMuted`）。 |
| `Border` | `Color` | `—` | 常规边框与分割线颜色（`ArcDesignTokens.Border`）。 |
| `BorderStrong` | `Color` | `—` | 强调连接线与卡片描边颜色（`ArcDesignTokens.BorderStrong`）。 |
| `Ink` | `Color` | `—` | 主前景色与高对比度矢量墨色（`ArcDesignTokens.Foreground`）。 |
| `Secondary` | `Color` | `—` | 次要标签与图标描边颜色（`ArcDesignTokens.TextSecondary`）。 |
| `Muted` | `Color` | `—` | 弱化注解与说明文字颜色（`ArcDesignTokens.TextMuted`）。 |
| `Accent` | `Color` | `—` | 当前主题强调色（`ArcDesignTokens.Accent`）。 |
| `AccentSubtle` | `Color` | `—` | 柔和强调色背景填充（`ArcDesignTokens.AccentSubtle`）。 |
| `Success` / `SuccessSubtle` | `Color` | `—` | 成功/健康状态主色与浅色背景。 |
| `Warning` / `WarningSubtle` | `Color` | `—` | 降级/警告状态主色与浅色背景。 |
| `Danger` / `DangerSubtle` | `Color` | `—` | 错误/拒绝状态主色与浅色背景。 |
| `Series1` / `Series2` / `Series3` / `Series4` | `Color` | `—` | 来自当前主题令牌的分类系列配色。 |

### `IllustrationStepChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Step` | `int` | `—` | 激活步骤的 0 基索引。 |
| `Caption` | `string` | `—` | 与新步骤关联的说明文本。 |

## 相关组件

- [数据流](/arc/data-flow)：事件源沿曲线发出空心圆点进入 Transform 核心，变形为实心强调色方块后扇出到目标端。
- [多区域故障转移](/arc/multi-region-failover)：带 6 实例区域平台、抛物线请求弧线、健康检查与 6 步进度条的 2.5D 等距全局负载均衡演示。
- [支付流程](/arc/payment-flow)：双轨银行卡授权与次日结算示意图，含实时手续费扣除演示。
- [向量搜索](/arc/vector-search)：倾斜 2.5D 嵌入空间平面、主题聚类、图索引跳转与 Top-K 检索排行演示。

## 源码

- `src/AwA.Arc.Extras/Illustrations/Illustration.cs`
- NuGet 包：`AwAUI.Arc`
