---
title: "时间拨盘"
summary: "用于选择时刻或时长的圆形旋转表盘。沿轨道拖动手柄或点击圆环任意位置即可跳转，自动对齐步长并支持方向键与鼠标滚轮微调。"
---

<Demo name="TimeDial" />

## 何时使用

`TimeDial` 通过沿圆形轨道旋转手柄来选择时间，表盘中央同步显示清晰读数（如 `7:30 AM`、`18:45`、`25 min` 或 `1:25 hr`）。拖动时数值会自动对齐到 `Step`，粗略划动也能精准落在 5 分钟或 15 分钟刻度上。在 `TimeDialMode.Time` 模式下，转满一圈代表 12 小时，拖过 12 点会自动在上午和下午之间切换（也可直接点击中央读数或按 `A` / `P` 键切换）；在 `TimeDialMode.Duration` 模式下，轨道从 12 点方向顺时针填充，数值限制在 `Minimum` 与 `Maximum` 之间，并支持按 `TurnLength` 多圈累计。

- **闹钟与免打扰设置**：设定起床时刻、夜间免打扰时段或定时提醒触发点。
- **计时与专注时长**：番茄工作法专注时长、烹饪计时或会议预估时长。
- **触控优先界面**：宽大的环形轨道配合指针捕获与容错热区，单手拇指即可顺滑拨动。

## 何时不用

- **桌面端凭记忆直接输入精确时刻**：使用支持键盘键入或下拉选择的 [Time picker](/arc/time-picker) 更高效。
- **跨天或跨周的长时间跨度**：圆形表盘面向小时与分钟级时间，不适合展示日历跨度。
- **极度紧凑的密集表单**：表盘建议尺寸为 `240 px` 正方形（舒适操作直径不宜低于 `160 px`）。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Visuals 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<TimeDial Label="起床闹钟"
          Value="@(new TimeSpan(7, 30, 0))"
          Step="@(TimeSpan.FromMinutes(5))"
          Is24Hour="false" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var focusDial = new TimeDial
{
    Label = "专注时长",
    Mode = TimeDialMode.Duration,
    DefaultValue = TimeSpan.FromMinutes(25),
    Minimum = TimeSpan.FromMinutes(5),
    Maximum = TimeSpan.FromHours(2),
    TurnLength = TimeSpan.FromHours(1),
    Step = TimeSpan.FromMinutes(5),
    OnValueCommitted = duration => Console.WriteLine($"已确认时长：{duration.TotalMinutes} 分钟"),
};
```

### 时刻模式与时长模式

- **`TimeDialMode.Time`（默认）**：`Value` 表示一天内的时刻（`0:00` 至 `23:59`）。将 `Is24Hour` 设为 `true` 可显示为 `19:05`（24 小时制），也可通过 `AmText` / `PmText` 本地化上下午标签；在 12 小时制下点击中央读数或调用 `SwitchHalfOfDay()` 可切换上午/下午。
- **`TimeDialMode.Duration`**：`Value` 限制在 `[Minimum, Maximum]` 范围内。每顺时针旋转一圈增加 `TurnLength`（默认 1 小时），轨道逐圈累加填充；可通过 `HoursText` 与 `MinutesText` 替换单位文本。

拖动、滚轮滚动或步进调整时会持续触发 `OnValueChanged`；松手结束拖动、按键/滚轮步进或切换 AM/PM 时会触发 `OnValueCommitted`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 旋转手柄通过阻尼弹簧跟随数值变化（拖动过程中使用 `ArcMotionPresets.Snappy` 让每个 `Step` 干脆吸附到位；点击轨道另一侧或代码跳变时使用 `ArcMotionPresets.Smooth`，并在时刻模式下自动取较短圆弧方向）。
- 按住手柄时，按压状态 `PressProgress` 通过弹簧带动手柄轻微放大 12%。
- 全部轨道圆弧、刻度、手柄阴影与中心读数均直接绘制在 `DrawingSurface` 上，通过 `InvalidatePaint()` 刷新，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧跟随与按压放大；**Reduced** 与 **Off** 立即跳至目标角度。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 拖动与按键步进 | 手柄沿弹簧干脆吸附到每个步长 | 直接跳至目标步长 | 直接跳至目标步长 |
| 点击轨道远端 | 手柄沿弹簧平滑转至目标位置 | 直接跳至目标角度 | 直接跳至目标角度 |
| 按住手柄 | 手柄放大 12% | 尺寸不变 | 尺寸不变 |

## 无障碍与键盘

- 画布暴露 `role="slider"`、`tabindex="0"`（非 `Disabled` 状态）、来自 `Label` 的 `aria-label`、分钟数值边界（`aria-valuemin`、`aria-valuemax`、`aria-valuenow`）以及自然语言读数 `aria-valuetext`（`ValueText`，例如 `"7:30 AM"` 或 `"1 hr 25 min"`）。
- 键盘聚焦时会在手柄周围绘制焦点环，鼠标或触屏操作不显示焦点环。
- 设置 `Disabled="true"` 后整体透明度降至 50%、设置 `aria-disabled="true"` 并屏蔽所有指针、滚轮与键盘输入。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `ArrowUp` / `ArrowRight` | 增加一个 `Step` 并提交。 |
| `ArrowDown` / `ArrowLeft` | 减少一个 `Step` 并提交。 |
| `PageUp` / `PageDown` | 增加或减少一个 `LargeStep`（默认 `1 hour`）。 |
| `Home` / `End` | 跳到最小值 `MinMinutes` 或最大值 `MaxMinutes`（例如时钟模式下的 `12:00 AM` 与午夜前最后一档）。 |
| `A` / `P` | 在 12 小时制 `Time` 模式下直接切换到 AM 或 PM。 |

## 响应式表现

- 表盘始终渲染为边长 `Size` 逻辑像素的正方形画布（默认 `240`，最小 `100`）。
- 轨道命中检测在圆环内外均留有充裕的容错热区，指针捕获可确保即使拖动到表盘边界之外仍能围绕圆心稳定计算角度。

## API 参考

`TimeDial` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `TimeSpan?` | `null` | 受控的一天内时刻（`0:00`–`23:59`）或时长（取决于 `Mode`）；省略则为非受控模式。 |
| `DefaultValue` | `TimeSpan?` | `null` | 省略 `Value` 时的初始默认值。 |
| `Mode` | `TimeDialMode` | `TimeDialMode.Time` | 表盘工作模式：选择一天中的时刻或选择一段时间长度。 |
| `Step` | `TimeSpan` | `5 min` | 拖动对齐刻度以及方向键每次调整的步长。 |
| `LargeStep` | `TimeSpan` | `1 hr` | 按 `PageUp` 和 `PageDown` 时调整的步长。 |
| `Minimum` | `TimeSpan` | `TimeSpan.Zero` | `Duration` 模式下允许的最短时长。 |
| `Maximum` | `TimeSpan` | `2 hr` | `Duration` 模式下允许的最长时长。 |
| `TurnLength` | `TimeSpan` | `1 hr` | `Duration` 模式下手柄旋转完整一圈增加的时长。 |
| `Is24Hour` | `bool` | `false` | 在 `Time` 模式下是否以 24 小时制（如 `19:05`）显示。 |
| `Size` | `float` | `240` | 表盘直径逻辑像素（最小限制 `100`）。 |
| `Label` | `string` | `"Time"` | 滑块表盘的无障碍名称。 |
| `AmText` | `string` | `"AM"` | 中午之前时段的显示文本。 |
| `PmText` | `string` | `"PM"` | 中午及之后时段的显示文本。 |
| `HoursText` | `string` | `"hr"` | 时长达到一小时及以上时下方显示的单位文本。 |
| `MinutesText` | `string` | `"min"` | 时长不足一小时时下方显示的单位文本。 |
| `Disabled` | `bool` | `false` | 为 true 时将表盘淡化至 50% 透明度并禁用全部交互。 |
| `OnValueChanged` | `Action<TimeSpan>?` | `null` | 拖动、滚轮滚动、步进或切换 AM/PM 过程中持续调用。 |
| `OnValueCommitted` | `Action<TimeSpan>?` | `null` | 拖动结束、按键/滚轮步进或切换 AM/PM 时调用。 |
| `OnReady` | `Action<TimeDial>?` | `null` | 组件挂载时传入实例的可选回调。 |
| `CurrentValue` | `TimeSpan` | `—` | 经过边界约束后的当前值（只读）。 |
| `ValueText` | `string` | `—` | 供辅助技术朗读的文本值（如 `"7:30 AM"`、`"1 hr 25 min"`，只读）。 |
| `ReadoutText` | `string` | `—` | 绘制在表盘中央的读数文本（如 `"7:30 AM"`、`"18:45"`、`"25 min"`，只读）。 |
| `ShownMinutes` | `double` | `—` | 弹簧插值后手柄当前绘制角度对应的分钟数（只读）。 |
| `PressProgress` | `double` | `—` | 手柄按压弹簧进度（静止为 `0`，按住为 `1`，只读）。 |
| `IsPressed` | `bool` | `—` | 当前是否正在按住轨道手柄（只读）。 |
| `TurnMinutes` | `double` | `—` | 旋转完整 360 度对应的分钟数（只读）。 |
| `StepMinutes` | `double` | `—` | 对齐步长对应的分钟数（只读）。 |
| `MinMinutes` | `double` | `—` | 允许的最小分钟数（只读）。 |
| `MaxMinutes` | `double` | `—` | 允许的最大分钟数（只读）。 |
| `Track` | `(Point Center, double Radius)` | `—` | 当前尺寸下轨道圆心与中线半径的本地坐标（只读）。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `TimeDialMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Time` | `0` | 时刻模式：一圈代表 12 小时，转过 12 点自动切换 AM 与 PM。 |
| `Duration` | `1` | 时长模式：在 `Minimum` 到 `Maximum` 之间取值，每转一圈增加 `TurnLength`。 |

## 相关组件

- [Time picker](/arc/time-picker)：适合文本键入或列表点选的精确时间选择器。
- [Countdown](/arc/countdown)：实时跳动的倒计时展示组件。
- [Date reel](/arc/date-reel)：用于选择日历日期的三列圆柱滚轮选择器。
- [Slider](/arc/slider)：用于选择普通数值的线性滑块。

## 源码

- `src/AwA.Arc.Special.Visuals/Data/TimeDial.cs`
- NuGet 包：`AwAUI.Arc.Special`
