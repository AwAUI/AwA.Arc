---
title: "老虎机文字"
summary: "带有方向性数字滚轮与确定性字母洗牌的机械式字符翻滚读数。"
---

<Demo name="Mechanical slot-machine reel text" />

## 何时使用

`SlotText` 为数值或短标签的变化赋予机械式的节奏感。每个字符都是独立的转轮：数字会根据增减方向沿 `0`–`9` 滚动，字母在各自大小写内按固定序列洗牌，并从左到右沿平滑不回弹的立方贝塞尔曲线依次落定。

- **定价与账单计算器**：当用户切换计费周期或增减席位数量时滚动展示新总额，让价格变化清晰而有分量。
- **关键指标展示**：在概览页或发布页上呈现低频更新的核心数值，同时不引起周围文本的布局抖动。
- **上线状态与版本标签**：在发布或倒计时到达节点时以滚轮方式切换到新版本号或状态词。
- **触感交互卡片**：在指标卡片上开启 `ReplayOnHover="true"`，鼠标悬停时即可零 DOM 重建地重播一次转轮滚动。

## 何时不用

- **高频跳动的实时计数器**：每秒都在刷新数值的监控流请使用 [动画计数器](/arc/animated-counter)，它能更快收拢停稳并保持实时可读性。
- **原地替换的短状态标签**：需要让新旧文案共有的字母或词水平滑动过渡时，请使用 [文字变形](/arc/text-morph)。
- **需要顺畅阅读的标题或引导语**：请使用 [文字呈现](/arc/text-reveal)，逐词显现比单字滚轮更利于连续阅读。
- **长句或段落文本**：每个字符都会分配独立转轮，因此请将 `SlotText` 用于简短的数字、金额、编号或 1–3 个词的标签。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <SlotText Value="@_amount.Value"
              Format="@(n => $"${n:#,##0.00}")"
              Class="text-4xl font-bold tracking-tight text-foreground" />
    <div class="flex flex-wrap items-center justify-center gap-2">
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Primary"
                OnClick="@(_ => _amount.Update(v => v + 345.25))">
            +$345.25
        </Button>
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Secondary"
                OnClick="@(_ => _amount.Value = 999.00)">
            $999.00
        </Button>
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Secondary"
                OnClick="@(_ => _amount.Value = 1000.00)">
            $1,000.00
        </Button>
    </div>
</div>

@code {
    readonly State<double> _amount = new(14_820.50);
}
```

### 命令式 C# 用法

```csharp
using System;
using AwA.Arc;

var ticker = new SlotText
{
    Value = 14_820.50,
    Format = n => $"${n:#,##0.00}",
    Duration = TimeSpan.FromMilliseconds(900),
    Stagger = TimeSpan.FromMilliseconds(70),
    Spins = 1,
    Tabular = true,
    Announce = true,
};

// 零 DOM 重建地以代码更新数值或重播转轮：
ticker.SetValue(15_165.75);
ticker.Replay();
```

### 结构

1. **无障碍数值桥接**（`data-part="value"`）：位于根 `Div` 内的 `sr-only` 文本节点，配合根节点 `aria-label`，对外始终暴露完整格式化文本而非单个转轮字符。
2. **保留式转轮绘制表面**（`data-part="slot-reels"`）：标记为 `aria-hidden="true"` 的 `DrawingSurface`，缓存单字形 `TextLayout` 并在上下带边缘渐隐的窗口（`WindowInsetXEm`、`WindowInsetYEm`、`EdgeFadeEm`）中裁剪绘制。
3. **方向性数字转轮**：数值通过 `Format` 格式化（默认使用 `en-US` 千分位 `#,##0.###`），从末尾对齐匹配转轮（`SlotTextAlign.End`），保留前导货币或正负号，并按数值增减方向转动。
4. **确定性字母转轮**：字符串从开头对齐匹配（`SlotTextAlign.Start`），字母在各自大小写内经线性同余序列洗牌，标点符号单步切换，多余转轮随弹簧收缩退场。

### 对齐方式与长度变形

当 `Align` 为 `null` 时，数字默认采用 `SlotTextAlign.End`，因此从 `999` 变为 `1,000` 时个位保持锚定，新转轮在左侧展开；普通文本默认采用 `SlotTextAlign.Start`，保持开头对齐并在右侧扩展。可显式设置 `Align` 覆盖默认策略。

### 时长、圈数与兼容参数

`Duration`（默认 `0.9s`）决定首个转轮的转动时长，`Stagger`（默认 `0.07s`）设置从左到右各转轮依次停止的间隔，`Spins`（默认 `1`）控制数字落定前额外转动的整圈数（设为 `0` 则直接滚向目标数字）。若自定义了 `RollSteps` 或 `StepDurationMs` 且未覆盖 `Duration`，组件会自动换算兼容时长。

### 组合属性与设计令牌

`SlotText` 支持通过 `Class` 追加样式类（`Tabular` 为 `true` 时默认附带 `tabular-nums`），通过 `Rest` 透传未匹配属性，并通过 `ReplayKey` 或 `ReplayOnHover` 控制重播。

组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### 最佳实践

- 数字与价格读数建议保持 `Tabular="true"`，使数字占据等宽水平空间，避免位数不变时相邻元素发生抖动。
- 仅在低频、重要的状态节点（如确认支付总额）开启 `Announce="true"`；高频变化的数字请保持关闭，以免过度打扰读屏器用户。
- 为大字号展示型 `SlotText` 上下保留适度留白，因为滚动字形会在基线上下轻微探出裁剪窗（`WindowInsetYEm = 0.22`）。

## 示例

### 字母洗牌与长度变形

文本从开头匹配转轮，字母在各自大小写中以确定性序列洗牌，退场转轮则以弹簧平滑收缩消失。

<Demo name="Alphabetic shuffle & length morphing" />

### 悬停重播与等宽数字指标条

在指标卡片上启用 `ReplayOnHover="true"` 获得触感交互，并保持 `Tabular="true"` 防止数值横向跳动。

<Demo name="Hover replay & tabular KPI strip" />

## 动效

- 每个转轮在 `Duration + index * Stagger` 时长内遵循 `(0.12, 0.8, 0.16, 1)` 立方贝塞尔落地曲线，附带与速度成正比的纵向动态模糊（每 cell/s 叠加 `0.05px`，上限 `2.4px`）以及窗口上下边缘淡出（`EdgeFadeEm = 0.24`）。
- 各字符槽位宽度通过解析式阻尼弹簧（`SpringSpec`，增长最长 `0.6s`、退场收缩 `0.35s`）平滑插值，长度变化不会在一帧内生硬跳变。
- 首次挂载时直接静止呈现；之后的 `Value`、`Text`、`ReplayKey` 变更或调用 `SetValue()`、`Replay()` 均通过 `UIClock` 驱动动画。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 或 **Off** 模式下调用 `SettleAll()` 立即落定全部转轮与槽宽，并停止 `UIClock`。

## 无障碍与键盘

- **ARIA 属性**：根 `Div` 设置完整格式化结果的 `aria-label` 与 `sr-only` 文本节点，`DrawingSurface` 标记为 `aria-hidden="true"`，防止读屏器逐帧朗读滚动中的过渡字符。
- **礼貌播报**：设置 `Announce="true"` 可附加 `aria-live="polite"`，在重要数值变化时播报新结果。
- **状态属性**：根节点维护 `data-settled`（`"true"` / `"false"`）与 `data-text`。
- **键盘交互**：纯展示型读数控件，不获取焦点也不占用 Tab 顺序；`ReplayOnHover` 仅作为辅助视觉交互，不影响任何信息的读取。

## 响应式与性能

- **单行排版**：`SlotText` 以 `inline-flex items-baseline` 单行呈现（`LineHeightEm = 1.15`），在窄列布局中请控制数值或短语长度以免溢出。
- **零重建渲染**：`SlotTextRenderer` 缓存单字形 `TextLayout` 与字符宽度，动画帧期间零 DOM 重建（`BuildCount` 保持恒定），并在落定或卸载时立即停止 `UIClock`。

## API 参考

`SlotText` 的公开属性、方法与诊断指标：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Align` | `SlotTextAlign?` | `null` | `End` 从末字符对齐匹配（适合数字）；`Start` 从首字符对齐（适合文本）。 |
| `Announce` | `bool` | `false` | 设置 `aria-live="polite"`，向屏幕阅读器礼貌播报更新后的值。 |
| `CellPitchEm` | `double` | `1.6` | 同一转轮相邻两格之间的垂直间距（`em`，对应 `SlotTextToken.CellPitchEm`）。 |
| `Duration` | `TimeSpan` | `0.9s` | 首个转轮的转动时长；后续转轮依次额外增加 `Stagger`。 |
| `EdgeFadeEm` | `double` | `0.24` | 字形在转轮窗口上下边缘渐隐的高度（`em`）。 |
| `LineHeightEm` | `double` | `1.15` | 文本行高（`em`，对应 `SlotTextToken.LineHeightEm`）。 |
| `ReplayKey` | `int` | `0` | 递增或更改该值会在 `Full` 动效模式下触发重播。 |
| `ReplayOnHover` | `bool` | `false` | 指针移入时以零 DOM 重建重播全部转轮滚动。 |
| `RollSteps` | `int` | `6` | 兼容滚动步数；在未修改 `Duration` 时按 `RollSteps * StepDurationMs` 计算滚动时长。 |
| `Spins` | `int` | `1` | 数字转轮落定前额外转动的整圈数（`0` 表示直接滚向目标数字）。 |
| `Stagger` | `TimeSpan` | `0.07s` | 转轮从左到右依次停止的错落间隔。 |
| `StepDurationMs` | `int` | `40` | 兼容单步毫秒数；在未修改 `Duration` 时用于缩放滚动时长。 |
| `Tabular` | `bool` | `true` | 启用等宽数字特性（`tnum`），消除数字变化时的水平抖动。 |
| `Text` | `string` | `""` | 当 `Value` 为 `null` 时显示的目标文本。 |
| `Value` | `object?` | `null` | 要显示的数字或文本；数字经 `Format` 格式化（默认 `en-US` 分组）且非空时优先于 `Text`。 |
| `WindowInsetXEm` | `double` | `0.08` | 转轮裁剪窗口向槽位左右两侧延伸的距离（`em`）。 |
| `WindowInsetYEm` | `double` | `0.22` | 转轮裁剪窗口向行框上下延伸的距离（`em`）。 |
| `Format` | `Func<double, string>?` | `null` | 数值型 `Value` 的自定义格式化委托（`null` 时使用 `en-US` `#,##0.###`）。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `BuildCount` | `int` | `0`（只读） | `Build` 执行次数（动画期间保持恒定）。 |
| `DisplayText` | `string` | `""`（只读） | 当前已格式化并显示的文本。 |
| `IsAnimating` | `bool` | `false`（只读） | 是否有转轮正在滚动或调整宽度。 |
| `IsSettled` | `bool` | `true`（只读） | 所有转轮是否均已停止归位。 |
| `MeasureCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 测量固有尺寸的次数。 |
| `PaintCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 绘制的次数。 |

命令式方法：`SetValue(object? nextValue)` 与 `Replay()`。

## 配套类型

### `SlotTextAlign`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 从第一个字符开始匹配转轮；新增字符在右侧展开。 |
| `End` | `1` | 从最后一个字符开始匹配转轮；新增字符在左侧展开，例如 `999` 变为 `1,000` 时个位保持锚定。 |

## 相关组件

- [动画计数器](/arc/animated-counter)：适合高频实时数据流的快速收拢数字滚轮。
- [文字变形](/arc/text-morph)：在状态切换时平滑移动共有字符或单词。
- [文字呈现](/arc/text-reveal)：由 `UIClock` 驱动、遵循 `MotionLevel` 的逐词标题入场。
- [文字闪光](/arc/text-shimmer)：指示后台任务持续进行中的柔和扫光。
- [视口内标题](/arc/in-view-title)：随滚动进入视口显现的动态分节标题。
- [波浪文字](/arc/wave-text)：带有物理变体与悬停涟漪的动态波浪文字。

## 源码

- `src/AwA.Arc.Primitives/TextEffects/SlotText.cs`
- NuGet 包：`AwAUI.Arc`
