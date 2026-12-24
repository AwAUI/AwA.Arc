---
title: "通话洞察"
summary: "销售与客户通话录音分析工作台：集成情绪走势 Sparkline、可拖拽 Slider 播放头、关键时刻胶囊、同步高亮文字记录、双方发言时长占比条及可勾选后续待办清单。"
---

<Demo name="Call insights" />

## 何时使用

`CallInsights` 将销售或客户成功通话录音拆解为可交互的复盘工作台。顶部提供 **Play** / **Pause** 播放控制与 `MM:00 / 26:00` 时长读数，中部通过情绪 `Sparkline`、`Slider` 播放头滑块与关键时刻胶囊（`01:12 · Intro`、`06:40 · Security`、`19:05 · Pricing` 等）联动下方文字记录，右侧配套双方发言占比条（`44% / 56%`）与可勾选行动项清单。

- **需求与续约通话复盘**：直接跳转到安全顾虑或报价谈判节点，结合情绪徽标核查当时的具体对话。
- **团队辅导与对话平衡度评估**：直观查看销售与客户发言时长比例（`Elena (AE) · 44%` / `Marcus (Customer) · 56%`）与话题转换。
- **商机交接与待办追踪**：逐项勾选约定好的后续动作（如发送订单、分享 EU-Central 零留存协议），清晰标注负责人。

## 何时不用

- **纯音频/视频播放器**：不需要文字记录对齐与销售行动清单时，请使用 [媒体播放器](/arc/media-player) 或 [音频播放器](/arc/audio-player)。
- **单纯的时间序列曲线展示**：请使用 [折线图](/arc/line-chart) 或 [迷你折线图](/arc/sparkline)。
- **客户健康度或线索优先级评估**：请使用 [客户健康度](/arc/account-health) 或 [线索评分](/arc/lead-scoring)。

## 用法

安装 `AwAUI.Arc.Blocks.Ai`，并在应用启动时注册 Arc 主题令牌与 AI 区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-5xl">
    <CallInsights Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var callInsights = new CallInsights
{
    Class = "max-w-5xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("CallInsights");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示电话图标、`"Call insights · Northwind Enterprise Renewal"` 标题、通话总结副标题，以及 **Play** / **Pause** 按钮和等宽时间读数。在 **Full** 动效下，点击 **Play** 会每 `500ms` 推进 1 分钟播放头直至 `26:00`（若已在结尾则从 `00:00` 重头播放）；在 **Reduced** 或 **Off** 动效下，点击 **Play** 不启动定时器循环，而是直接跳转到下一段关键发言时刻。
- **情绪时间轴与播放头卡片**：右侧展示情绪 `Sparkline`（含面积与终点圆点），下方提供 `0`–`26` 分钟步进的 `Slider` 播放头及五个关键时刻胶囊，点击任意胶囊或文字记录行均可跳转播放头位置。
- **同步文字记录（`lg:col-span-3`）**：每条 `TranscriptLine` 显示发言人 `Badge`、时间戳、带情绪色调的话题标签（`>= 0.7` 为 `Success`，否则 `Warning`）与原话文本，距离当前播放头最近的发言自动高亮。
- **发言占比与待办清单（`lg:col-span-2`）**：展示 `44%` / `56%` 双色占比条，以及带完成计数（`1/3 done`）、删除线完成态和负责人徽标的可勾选行动项列表。

### 组合与外壳属性

`CallInsights` 使用 `BlockParts.Shell("arc-block-call-insights", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## 动效

- 文字记录卡片应用 `.arc-ai-card` 的 `160ms` 边框、背景与阴影过渡；关键时刻胶囊使用 `.arc-block-pill`（`150ms`），**Full** 动效下播放以 `500ms` 为步长自动推进。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡与定时播放，**Reduced** 切换为 `120ms` 不透明度过渡并禁用位移，**Off** 立即更新无动画；在 **Reduced** 与 **Off** 模式下点击 **Play** 直接跳转至下一个通话节点而不运行定时器循环。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），播报播放状态切换（`"Playback started."`、`"Playback paused."`、`"Playback completed."`、`"Jumped to next call moment."`）以及待办事项的勾选状态。
- **语义化控件**：关键时刻胶囊设置 `type="button"` 与 `aria-pressed="true|false"`；发言记录行与待办项均渲染为原生 `<button type="button">`；`Slider` 支持方向键按分钟步进调节播放头。
- **非纯色区分**：已完成待办同时具备绿色 `CircleCheck` 图标与 `line-through` 删除线；装饰性图标均标记 `aria-hidden="true"`。

## 响应式

- 底部详情区使用 `grid-cols-1 lg:grid-cols-5` 布局：在 `1024px`（`lg`）以下，发言占比与待办清单自动堆叠到文字记录下方。
- 关键时刻胶囊与时间轴标题栏启用 `flex-wrap`，在窄容器下自动换行。

## API 参考

`CallInsights` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [线索评分](/arc/lead-scoring)：按匹配度、互动度与购买意向对销售线索排序的工作台。
- [客户健康度](/arc/account-health)：展示客户健康评分、续约倒计时、风险项与挽回建议。
- [迷你折线图](/arc/sparkline)：顶部情绪时间轴使用的轻量级趋势线原语。
- [时间轴](/arc/timeline)：无需播放头与通话对齐时的按时间顺序动态流。
- [媒体播放器](/arc/media-player)：独立的音视频播放控件。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/CallInsights.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
