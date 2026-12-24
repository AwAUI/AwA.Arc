---
title: "文字变形"
summary: "在标签文案更新时让共有的字符或单词平滑滑向新位置，并伴随进退场模糊与容器弹簧缩放。"
---

<Demo name="Kinetic status morph" />

## 何时使用

`TextMorph` 让原地变化的标签读起来像同一个元素的状态演化，而非生硬替换。共有的字母或单词会沿 `ArcSpring.Morph` 弹簧平滑滑向新的 X/Y 坐标，被移除的单元则轻微上移、缩小并模糊淡出，新增单元错落升起并由模糊变清晰。

- **部署与流水线状态徽标**：让状态从 `"Deploy"` → `"Deploying"` → `"Deployed"` 或 `"Rolled back"` 过渡，共有字母保持衔接，容器宽度随弹簧自然伸缩。
- **发票与单据状态栏**：在编号旁就地切换 `"草稿"`、`"已发送"` 或 `"已付款"`，无需弹窗或轻提示即可直观传达状态变更。
- **计费周期与套餐定价切换**：配合 `Matching="TextMorphMatching.PrefixSuffix"` 展示 `"$12 / month"` → `"$120 / year"`，保持前导货币符号与末尾单位锚定，仅让中间变化的数字产生变形。
- **多行摘要或句段对比**：开启 `Matching="TextMorphMatching.Word"` 与 `Wrap="true"`，让未改动的单词在折行之间平滑重排，容器高度同步弹性过渡。

## 何时不用

- **需要点击或聚焦交互的触发器**：请使用 [按钮](/arc/button)；`TextMorph` 是纯展示行内容器，本身不处理点击或焦点。
- **复制完成后的状态确认**：请使用 [复制按钮](/arc/copy-button)，它内置了剪贴板反馈与自动复位计时。
- **持续进行中的后台加载提示**：工作仍在持续（如 `"Generating summary"`）时请使用 [文字闪光](/arc/text-shimmer) 循环扫光。
- **逐秒高频跳动的实时指标**：请使用 [动画计数器](/arc/animated-counter) 或 [进度条](/arc/progress)，避免文本在高频更新中始终无法停稳。
- **需要完整句子解释的通知**：请使用 [轻提示](/arc/toast) 承载完整反馈文案与操作按钮。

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
    <TextMorph Text="@_statuses[_index.Value]"
               Matching="TextMorphMatching.Occurrence"
               Spring="ArcSpring.Morph"
               Class="text-2xl font-semibold tracking-tight" />
    <Button Variant="ButtonVariant.Primary"
            Size="ControlSize.Small"
            OnClick="@NextStatus">
        下一状态
    </Button>
</div>

@code {
    static readonly string[] _statuses = ["Deploy", "Deploying", "Deployed", "Rolled back"];
    readonly State<int> _index = new(0);
    void NextStatus(PointerEvent _) => _index.Update(v => (v + 1) % _statuses.Length);
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Motion;

var statusLabel = new TextMorph
{
    Text = "Deploy",
    Matching = TextMorphMatching.Occurrence,
    Spring = ArcSpring.Morph,
    BlurRadius = 4.0,
    Class = "text-xl font-semibold",
};

// 零组件重建地以代码触发文案变形：
statusLabel.SetText("Deploying");
```

### 结构

1. **无障碍差异桥接**（`data-part="sr-text"`）：位于根 `Span` 内的 `sr-only` 文本或差异片段容器，配合根节点的 `aria-label`，确保 DOM `TextContent` 始终与目标文本严格同步。
2. **保留式变形绘制表面**（`data-part="morph-surface"`）：标记为 `aria-hidden="true"` 的 `DrawingSurface`，缓存每个词元的 `TextLayout` 与量化模糊滤镜，动画帧零 DOM 重建。
3. **弹簧驱动的容器边界**：容器宽度（以及开启 `Wrap="true"` 时的高度）由解析式阻尼谐振弹簧 `SpringSolver` 驱动（`CurrentWidth`、`CurrentHeight` 趋向 `TargetWidth`、`TargetHeight`），在飞行途中重新设定目标时也会保留当前速度。
4. **进退场轨迹**：新插入单元从 80% 缩放与 `BlurRadius`（默认 `4.0px`）中抬升 `EnterRiseEm`（`0.14em`）并清晰化；离场单元上浮 `ExitLiftEm`（`0.10em`）并轻微缩小淡出。

### 选择匹配策略

`Matching`（`TextMorphMatching`）决定新旧文本之间如何配对单元：

- `Occurrence`（默认）：按字符出现次序配对（第二个 `"i"` 与新文本中的第二个 `"i"` 配对），适合单行状态词与短标签。
- `PrefixSuffix`：锁定长度不少于 2 个字符的共有前后缀，仅替换中间部分，适合价格、数量和带单位的标签。
- `Word`：按单词出现次序配对，配合 `Wrap="true"` 可让共享单词在单行或多行坐标之间平滑滑行。

### 多行自动换行

当设置 `Wrap="true"` 时，`TextMorph` 支持多行动态重排。搭配 `Matching="TextMorphMatching.Word"` 与可选的 `Leading` 行高倍率，换行后的段落也能自然过渡位置与容器高度。

### 组合属性与设计令牌

`TextMorph` 通过 `text-current` 继承前景色，支持 `Class` 合并样式类到根 `Span`、`Rest` 透传未匹配属性，以及 `SetText(string)` 进行零重建高频更新。

组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### 最佳实践

- 单行状态标签控制在 1–3 个词以内，或为父容器预留足够列宽，以免宽度弹簧伸缩推动周边元素。
- 带货币符号或计量单位的读数优先采用 `PrefixSuffix`，让稳定词缀保持锚定。
- 仅在真实状态切换时更新 `Text`；切勿在高频计时器中每帧修改，否则字符将持续运动无法落定。
- 若状态更新需要自动向屏幕阅读器播报，请将 `TextMorph` 放入带 `aria-live` 的父容器中。

## 示例

### 前后缀固定价格切换

通过 `Matching="TextMorphMatching.PrefixSuffix"` 锁定共有的前导符号与后缀单位（`>= 2` 字符），使货币与计费周期平滑滑动，仅让变化的数字发生变形。

<Demo name="Prefix and suffix pricing" />

### 词级多行文本变形

启用 `Matching="TextMorphMatching.Word"` 与 `Wrap="true"` 后，共有单词会在 X/Y 坐标间弹性滑动，退场词模糊淡出，入场词清晰升起，容器高度同步平滑插值。

<Demo name="Word-level multi-line morph" />

## 动效

- 共享单元沿所选 `Spring`（默认 `ArcSpring.Morph`）的解析式 `SpringSolver` 轨迹滑行，中途更改目标文案时会保留瞬时速度实现无顿挫衔接。
- 入场单元错落出现（初始延迟 `50ms`，随后每个间隔 `32ms`，最多计入 8 个单元），在 `280ms` 内从 `0.80` 缩放升起 `EnterRiseEm`（`0.14em`）并消除 `BlurRadius`（`4.0px`）；退场单元上浮 `ExitLiftEm`（`0.10em`）并淡出。
- 首次挂载直接静态呈现；之后每次修改 `Text` 或调用 `SetText()` 均通过 `UIClock` 驱动。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 或 **Off** 模式下调用 `SettleAll()` 立即落定位置、尺寸与文本，无模糊与滑动，并立即停止 `UIClock`。

## 无障碍与键盘

- **ARIA 属性**：在根 `Span` 上设置 `aria-label`，并通过 `sr-only` 节点（`data-part="sr-text"`）同步目标纯文本及变形期间的 `WordDiff` 片段；`DrawingSurface` 标记为 `aria-hidden="true"`。
- **状态属性**：根节点提供 `data-matching`（`"occurrence"`、`"prefix-suffix"` 或 `"word"`）与 `data-morphing`（`"true"` / `"false"`）。
- **键盘交互**：纯展示型组件，不占焦点或 Tab 顺序；如需自动播报状态变更，请在父容器添加 `aria-live="polite"`。

## 响应式与性能

- **单行与折行**：默认以 `whitespace-nowrap` 单行 `inline-flex` 排版；设置 `Wrap="true"` 后切换为 `max-w-full` 多行折行并附带高度弹簧插值。
- **零重建渲染**：`TextMorphRenderer` 在 `DrawingSurface` 上缓存每个单元的 `TextLayout` 与量化高斯模糊滤镜，动画期间 `BuildCount` 保持恒定，落定或卸载时立即停止 `UIClock`。

## API 参考

`TextMorph` 的公开属性、方法与诊断指标：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BlurRadius` | `double` | `4.0` | 入场与退场单元的峰值模糊半径（px，`0` 表示关闭模糊）。 |
| `EnterRiseEm` | `double` | `0.14` | 入场单元的垂直升起距离（`em`，对应 `TextMorphToken.EnterRiseEm`）。 |
| `ExitLiftEm` | `double` | `0.10` | 退场单元的垂直上浮距离（`em`，对应 `TextMorphToken.ExitLiftEm`）。 |
| `Matching` | `TextMorphMatching` | `Occurrence` | 单元配对策略：`Occurrence`、`PrefixSuffix` 或 `Word`。 |
| `Spring` | `ArcSpring` | `Morph` | 驱动单元滑行与容器尺寸过渡的弹簧预设。 |
| `Text` | `string` | `""` | 需要从上一个值平滑变形前往的目标文本。 |
| `Wrap` | `bool` | `false` | 启用多行折行，并伴随容器宽高弹簧插值。 |
| `Leading` | `double` | `0` | 可选显式行高倍数（`0` 使用继承的字体度量）。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `ActiveGlyphCount` | `int` | `0`（只读） | 当前排版中的活跃（非退场）字形或单词数量。 |
| `BuildCount` | `int` | `0`（只读） | `Build` 执行次数（动画全过程中严格保持不变）。 |
| `CurrentHeight` | `double` | `0`（只读） | 当前经弹簧插值的容器高度（逻辑像素）。 |
| `CurrentWidth` | `double` | `0`（只读） | 当前经弹簧插值的容器宽度（逻辑像素）。 |
| `DisplayText` | `string` | `""`（只读） | 当前目标显示文本。 |
| `IsAnimating` | `bool` | `false`（只读） | 是否有滑行、进退场或容器尺寸弹簧正在运行。 |
| `LeavingGlyphCount` | `int` | `0`（只读） | 当前正在模糊淡出的退场字形或单词数量。 |
| `MeasureCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 测量固有尺寸的次数。 |
| `PaintCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 绘制的次数。 |
| `TargetHeight` | `double` | `0`（只读） | 稳定后的目标容器高度（逻辑像素）。 |
| `TargetWidth` | `double` | `0`（只读） | 稳定后的目标容器宽度（逻辑像素）。 |

命令式方法：`SetText(string nextText)`，用于零重建高频更新。

## 配套类型

### `TextMorphMatching`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Occurrence` | `0` | 按字符及出现次序配对（默认；第二个 `"i"` 与第二个 `"i"` 配对）。 |
| `PrefixSuffix` | `1` | 保持共有的前导与末尾片段（`>= 2` 字符）不动，仅替换中间部分。 |
| `Word` | `2` | 按单词出现次序配对，使共有单词在单行或折行之间平滑滑动。 |

### `ArcSpring`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Smooth` | `0` | 临界阻尼平滑落定弹簧（`visualDuration = 0.4s`, `bounce = 0`）。 |
| `Snappy` | `1` | 带有轻微过冲的利落交互弹簧（`visualDuration = 0.26s`, `bounce = 0.12`）。 |
| `Morph` | `2` | 默认的布局与词元滑行弹簧（`visualDuration = 0.42s`, `bounce = 0.16`）。 |
| `Responsive` | `3` | 高刚度即时响应弹簧（`stiffness = 520`, `damping = 38`）。 |
| `Gentle` | `4` | 低刚度柔和弹簧（`stiffness = 340`, `damping = 34`）。 |
| `Quick` | `5` | 快速临界阻尼弹簧（`visualDuration = 0.25s`, `bounce = 0`）。 |
| `Settle` | `6` | 平稳临界阻尼收拢弹簧（`visualDuration = 0.33s`, `bounce = 0`）。 |

## 相关组件

- [按钮](/arc/button)：具备完整焦点、按压与加载状态的可点击触发控件。
- [复制按钮](/arc/copy-button)：内置剪贴板操作与状态确认反馈的按钮。
- [文字闪光](/arc/text-shimmer)：用于表示持续后台任务的光带扫过效果。
- [文字呈现](/arc/text-reveal)：适合首屏主标题与引导文案的一次性错落入场。
- [老虎机文字](/arc/slot-text)：机械式滚轮与里程表数字翻滚读数。
- [波浪文字](/arc/wave-text)：支持悬停涟漪与物理模型的波浪动态文字。

## 源码

- `src/AwA.Arc.Primitives/TextEffects/TextMorph.cs`
- NuGet 包：`AwAUI.Arc`
