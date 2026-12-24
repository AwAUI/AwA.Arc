---
title: "倒计时"
summary: "由 UIClock 驱动的实时倒计时组件，配备等宽数字卡片与可选的开始/暂停/重置控制按钮。"
---

<Demo name="Duration with Pause" />

## 何时使用

`Countdown` 以等宽 `HRS`、`MIN` 和 `SEC` 数字卡片呈现固定 `Duration` 的剩余时间，并通过 AwAUI 的 `UIClock` 精确调度每秒递减。当剩余时间是页面的核心提示，或需要让用户通过内建控制按钮自行开始、暂停与重置计时器时，适合使用该组件。

- **结账保留与票务锁定**：在购物车、座位锁定或订单支付窗口中倒数固定时长（例如 15 分钟），保持 `ShowControls="false"`，并在 `OnCompleted` 回调中刷新或释放锁定状态。
- **专注计时与评测倒计时**：在番茄钟、在线测评或实验会话中使用 `ShowControls="true"`，让用户随时暂停、继续或重置当前倒计时。
- **发布窗口与维护截止时间**：展示距离版本开放或维护结束的剩余时长；当 `Duration` 达到或超过 1 小时时，组件会自动增加 `HRS` 卡片段。
- **桌面端与无头测试的一致计时**：所有滴答调度均基于 `Root?.Clock`，在桌面窗口、浏览器帧与自动化测试中均能保持确定性的时间推进。

## 何时不用

- **带文案与行动按钮的全站促销横幅**：当倒计时需要和通知文案、操作按钮一起放置在可关闭的顶部横幅中时，请使用 [Announcement bar](/arc/announcement-bar)。
- **可度量的任务完成度**：上传、导入或构建等反映“已完成比例”的进度，请使用 [Progress](/arc/progress) 或 [Progress ring](/arc/progress-ring)。
- **相对配额上限的消耗量**：存储空间、席位或 API 调用量对比配额阈值时，请使用 [Usage meter](/arc/usage-meter)。
- **随实时数据跳动的累计数字**：订单总量、在线人数等随业务数据增长的数值，请使用 [Animated counter](/arc/animated-counter)。
- **必须在归零时强打断的提醒**：`Countdown` 仅在数字区域使用礼貌的 `role="status"` 语义；如果截止时间到达必须立即引起注意，请配合 [Alert](/arc/alert) 或 [Toast](/arc/toast)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex flex-col items-start gap-3">
    <span class="text-xs font-medium text-secondary">锁定保留剩余时间</span>
    <Countdown Duration="@TimeSpan.FromMinutes(2.5)"
               AutoStart="true"
               ShowControls="true"
               OnCompleted="OnTimerDone" />
</div>
```

### 命令式 C# 用法

```csharp
using System;
using AwA.Arc;

var timer = new Countdown
{
    Duration = TimeSpan.FromMinutes(2.5),
    AutoStart = true,
    ShowControls = true,
    OnCompleted = () => toasts.Show("计时结束", "倒计时已归零。", ToastTone.Success),
};
```

### 发布窗口与按需启动

当 `Duration` 大于等于 1 小时（或剩余小时数大于 0）时，组件会自动显示 `HRS` 卡片段；将 `AutoStart` 设为 `false` 并开启 `ShowControls="true"`，即可创建由用户手动触发的倒计时。

<Demo name="Launch Window" />

### 结构与状态

1. **数字时间卡片**（`arc-countdown-segment`）：圆角表面卡片（`min-w-[60px]`、`border-border`、`bg-surface`、`shadow-resting`），上方显示两位等宽数字（`00`），下方显示大写单位标签（`HRS`、`MIN`、`SEC`）。
2. **分隔冒号**：在相邻时间段之间垂直居中显示 `:` 分隔符。
3. **控制按钮栏**（`ShowControls`）：开启后在数字卡片下方渲染胶囊形 `Start` / `Pause` 主按钮（带 Play/Pause 图标）与 `Reset` 次按钮。计时归零后再次点击 `Start` 会自动重置为完整 `Duration` 并重新开始计时。
4. **状态属性**：根节点带有 `data-slot="arc-countdown"` 与 `data-running="true"|"false"`，便于样式定制或测试断言。

### 组合与设计令牌

`Countdown` 通过 `Class` 将自定义 Tailwind/Arc 工具类合并到根容器上，内部引用了 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-surface`、`--arc-surface-muted`、`--arc-border`、`--arc-foreground`、`--arc-muted` 与 `--arc-focus-ring`。

### 最佳实践

- **在周边文案中说明倒计时对象**：`Countdown` 本身不包含可见标题，请在上方或旁边写明倒计时结束时会发生什么。
- **在 `OnCompleted` 中执行到期逻辑**：当剩余时间首次降为 `0` 时，`OnCompleted` 触发一次；调用 `Reset` 或更新 `Duration` 会重置触发标记。
- **仅在允许用户介入时开启 `ShowControls`**：对于服务端固定的截止窗口，请保持 `ShowControls="false"`，避免让用户误以为可以暂停服务端计时。

## 动效

- **数字滚动过渡**：在 `ArcMotionLevel.Full` 下，数字卡片通过 `ArcRollingDigits` 执行顺滑的数字滚动；在 `Reduced` 或 `Off` 模式下直接渲染静态文本，不产生空间位移。
- **时钟调度**：滴答间隔通过 AwAUI 的 `UIClock` 按真实流逝时间差调度（限制在 50 ms 到 1000 ms 之间），并在组件卸载时自动释放定时句柄。
- **主题联动**：自动响应全局 `ArcThemeManager.MotionLevel`，无需在每个实例上单独配置。

## 无障碍与键盘

- **状态语义**：时间卡片行具有 `role="status"`（`Role.Status`）；开启数字滚动动画时，视觉滚动节点设置 `aria-hidden="true"`，同时通过 `sr-only` 文本节点向屏幕阅读器提供清晰的两位数字读数。
- **键盘导航**：纯展示的数字卡片不进入 Tab 焦点顺序。当 `ShowControls="true"` 时，`Start`/`Pause` 与 `Reset` 按钮（`type="button"`）支持标准的 `Tab` 导航、`Enter`/`Space` 激活，并在键盘聚焦时显示 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环。

## API 参考

`Countdown` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Duration` | `TimeSpan` | `1 minute` | 初始倒计时时长；当 `Duration.TotalHours >= 1`（或剩余小时数大于 0）时自动显示 `HRS` 段。 |
| `AutoStart` | `bool` | `true` | 挂载后或 `Duration` 变更时是否立即自动开始计时。 |
| `ShowControls` | `bool` | `false` | 是否在数字卡片下方渲染 `Start`/`Pause` 与 `Reset` 胶囊控制按钮。 |
| `OnCompleted` | `Action?` | `null` | 剩余时间归零时触发一次的回调。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind/Arc 类名。 |

## 相关组件

- [Announcement bar](/arc/announcement-bar)：用于全站通知、内嵌倒计时与行动按钮的顶部横幅条。
- [Progress](/arc/progress)：支持语义色调的确定与不确定线性进度条。
- [Progress ring](/arc/progress-ring)：带弹簧圆弧扫描与不确定加载旋转模式的环形进度指示器。
- [Usage meter](/arc/usage-meter)：随正常、警告和危险阈值自动变色的配额用量条。
- [Animated counter](/arc/animated-counter)：适用于实时数据指标的弹簧数字计数器。

## 源码

- `src/AwA.Arc.Primitives/Progress/Countdown.cs`
- NuGet 包：`AwAUI.Arc`
