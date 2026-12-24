---
title: "波浪文字"
summary: "基于弹簧与重力物理的可交互动态排版，每个字素在悬停、进入视口或代码触发时沿波浪起伏。"
---

<Demo name="Spring physics kinetic wave typography" />

## 何时使用

`WaveText` 为简短标题与展示标语赋予真实的物理动量。文本会被切分为完整的 Unicode 字素簇（确保组合变音符号、Emoji 与中日韩字符不被拆散），每个字符作为独立的弹簧或重力质点，在跃起时于 OKLab 色彩空间向 `WaveColor`（默认取 Arc `Accent` 令牌）染色，回落时平稳归位。

- **产品首屏与活动主标题**：搭配 `Trigger="WaveTextTrigger.Both"` 与 `WaveTextVariant.Wave`，进入视图时扫过一次波浪，指针掠过时再泛起顺滑涟漪。
- **里程碑与庆祝标题**：为 `"10,000 workspaces shipped"` 等标题选用 `WaveTextVariant.Bounce` 或 `WaveTextVariant.Scatter`，传递轻快而有分量的触感。
- **克制的交互式品牌字标**：在关于页或启动页标题上设置 `Trigger="WaveTextTrigger.Hover"`，未触碰前保持静止，悬停时才回应交互。
- **环境微动效或按钮联动播放**：开启 `Continuous="true"` 叠加轻柔的持续正弦波，或结合 `Trigger="WaveTextTrigger.Manual"` 在按钮点击与步骤切换时调用 `Play()` / `Play(int from)`。

## 何时不用

- **页面首屏的平静一次性入场标题**：请使用 [文字呈现](/arc/text-reveal)，其词元从羽化裁剪区升起后即永久静止，不响应悬停。
- **长页面随滚动显现的分节标题**：需要 `Blur`、`Word`、`Line`、`Tracking` 或 `Wipe` 显现效果时，请使用 [视口内标题](/arc/in-view-title)。
- **后台持续进行中的状态提示**：请使用 [文字闪光](/arc/text-shimmer) 循环扫光。
- **在状态间切换文案的短标签**：请使用 [文字变形](/arc/text-morph) 让共有字母或单词平滑过渡。
- **长段落正文与表单标签**：请使用普通 `Text`（`AwAUI.UI.Text`），在密集文本上启用逐字物理会造成阅读干扰。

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

<div class="flex flex-col items-start gap-4">
    <WaveText Text="Motion with weight"
              Variant="WaveTextVariant.Wave"
              Trigger="WaveTextTrigger.Both"
              Level="WaveTextLevel.H2"
              Amplitude="0.4"
              Stagger="@TimeSpan.FromMilliseconds(32)" />
</div>
```

### 命令式 C# 用法

```csharp
using System;
using AwA.Arc;

var headline = new WaveText
{
    Text = "Release notes for spring",
    Level = WaveTextLevel.H1,
    Variant = WaveTextVariant.Bounce,
    Trigger = WaveTextTrigger.Manual,
    Amplitude = 0.45,
    Stagger = TimeSpan.FromMilliseconds(28),
    MaxWidthInChars = 28,
};

// 从第 0 个字素或指定索引向外发起行进波：
headline.Play();
headline.Play(from: 8);
```

### 结构

1. **无障碍文本桥接**（`data-part="value"`）：根 `Div` 内的 `sr-only` 节点，配合 `aria-label`（换行符折叠为空格）以及 `H1`–`H3` 对应的 `role="heading"` 与 `aria-level`。
2. **保留式波浪绘制表面**（`data-part="wave-canvas"`）：标记为 `aria-hidden="true"` 且 `ClipToBounds="false"` 的 `DrawingSurface`，缓存每个字素的 `TextLayout` 并直接处理指针命中矩形，全程零 DOM 重建。
3. **物理求解器（`WaveTextEngine`）**：以 `em` 为单位驱动每个字素的 `WaveLetterBody` 弹簧/重力积分（`Wave`、`Bounce` 或 `Scatter`），帧更新零堆内存分配。
4. **OKLab 色彩抬升**（`WaveColor`）：字符跃升至峰值位移时在 OKLab 空间向 `WaveColor`（为 `null` 时取 `ArcDesignTokens.Accent`）渐染，回落时恢复前景色。

### 物理变体与持续环境波

- `Wave`（默认）：平滑行进的纵向弹簧波（峰值由 `Amplitude` 决定，默认 `0.4em`），伴随顺着传播方向的轻微倾角。
- `Bounce`：受重力驱动的跳跃，空中微拉伸，落地时在基线上呈现阻尼挤压回弹。
- `Scatter`：确定性的向上散射与旋转，随后每个字素沿柔和弹簧精确归位。
- `Continuous`：与 `Animated="true"` 共同开启时，即使没有悬停涟漪也会叠加一道温和的连续正弦波（`Frequency = 0.55` rad/字）。

### 触发方式与指针追踪

- `Both`（默认）：当 `InView` 为 `true` 时在等待 `Delay` 后从索引 `0` 扫过一次，并在指针悬停或触摸拖动时泛起涟漪。
- `Hover`：仅响应指针悬停/移动与触摸拖动（需保持 `Interactive="true"`）。
- `InView`：仅在 `InView` 进入 `true` 时扫过一次，之后忽略指针交互。
- `Manual`：保持静止，仅在代码调用 `Play()` 或 `Play(int from)` 时播放。

指针首次移入文本时，会从悬停字母向整行扩散波浪；随后沿字母滑动时，仅推送紧随指针或手指的局部短波（`reach = 2`），避免反复停留导致字母叠加过度抬升。

### 组合属性与设计令牌

`WaveText` 支持通过 `Class` 向根 `Div` 合并样式类，并通过 `Rest` 透传其余未匹配属性。建议在容器上方留出约 `Amplitude * FontSize` 的垂直空间（默认已附带 `py-2`），确保跃起的字形不被相邻元素遮挡。

组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### 最佳实践

- 建议将 `Amplitude` 控制在 `0.25`–`0.6` `em` 之间，确保字母在空中运动时依然保持良好可读性。
- 若希望挂载时保持安静、仅在用户悬停时产生涟漪，可将 `Animated` 设为 `false` 或使用 `Trigger="WaveTextTrigger.Hover"`。
- 当版面更适合纯单色动效时，将 `WaveColor` 设为与前景色一致即可取消强调色染色。

## 示例

### Wave、Bounce 与 Scatter 物理变体

对比带方向倾角的弹性行进波（`Wave`）、带基线挤压拉伸的重力弹跳（`Bounce`）以及确定性二维散射回弹（`Scatter`）。

<Demo name="Wave, Bounce & Scatter physics variants" />

### 多行自动换行与持续环境波

遵循 `MaxWidthInChars` 与显式 `\n` 换行符保持整词不断裂，同时通过 `Continuous="true"` 叠加轻柔的持续正弦涟漪。

<Demo name="Multi-line wrapping & continuous ambient mode" />

## 动效

- 基于 `UIClock` 采用子步长辛积分驱动三种物理模型：`Wave`（弹簧刚度 `230`、阻尼 `13`）、`Bounce`（重力 `70`、恢复系数 `0.34` 与挤压弹簧）和 `Scatter`（刚度 `150`、阻尼 `10.5`）。
- 切换 `Variant` 会立即将进行中的运动重置回静止；触摸抬手会清除悬停索引，确保下一次轻触可重新触发整行波浪。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 模式完整运行物理波浪、环境正弦波、悬停涟漪与 `Play()`；**Reduced** 与 **Off** 模式下关闭所有波浪物理、悬停涟漪与 `Play()`，仅呈现静止文本并立即停止 `UIClock`。

## 无障碍与键盘

- **ARIA 属性**：根 `Div` 设置 `aria-label`（`AccessibleName`，换行符折叠为空格），`H1`–`H3` 自动设置 `role="heading"` 与 `aria-level`（`1`–`3`，`Paragraph` 使用 `Role.None`）；完整文本保存在 `sr-only` 节点中，`DrawingSurface` 标记为 `aria-hidden="true"`。
- **状态属性**：根节点提供 `data-animated`、`data-hovered-index`、`data-variant` 与 `data-playing`。
- **键盘交互**：纯展示型组件，不占焦点或 Tab 停靠点；悬停涟漪仅作视觉反馈，不隐藏或阻断任何内容与操作。

## 响应式与性能

- **英文整词与中日韩换行**：英文按整词在可用宽度（或当 `MaxWidthInChars > 0` 时的字符上限）内换行并保留 `\n`；中日韩字符可在字间折行且保持标点附着。
- **零分配渲染**：`WaveTextRenderer` 缓存每个字素的 `TextLayout`，动画帧期间零 DOM 重建（`BuildCount` 保持恒定）且零堆内存分配，在所有弹簧稳定或 `OnUnmount` 时立即停止 `UIClock`。

## API 参考

`WaveText` 的公开属性、方法与诊断指标：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Amplitude` | `double` | `0.4` | 峰值抬升高度，单位为 `em`（`<= 2.0`）或兼容逻辑像素（`> 2.0`）。 |
| `Animated` | `bool` | `true` | 为 `true` 时启用入场与波浪动画；设为 `false` 则在悬停前保持静止。 |
| `Continuous` | `bool` | `false` | 在交互波浪之外叠加柔和的持续环境正弦涟漪。 |
| `Delay` | `TimeSpan` | `0 ms` | 视口入场扫过触发前的初始等待时间。 |
| `Frequency` | `double` | `0.55` | 启用 `Continuous` 环境波时每个字符之间的弧度相位步长。 |
| `InView` | `bool` | `true` | 标题当前是否处于视口内（用于 `InView` / `Both` 扫过触发）。 |
| `Interactive` | `bool` | `true` | 为 `true` 时启用指针悬停涟漪与局部跟随波峰。 |
| `Level` | `WaveTextLevel` | `H2` | 排版尺寸与标题级别（`H1`、`H2`、`H3`、`Paragraph`）。 |
| `MaxWidthInChars` | `double` | `0` | 以 `"0"` 字形宽度计量的折行上限（`0` 表示不限制）。 |
| `Stagger` | `TimeSpan` | `32 ms` | 行进波传播时相邻字符之间的延迟间隔。 |
| `Text` | `string` | `""` | 显示并参与动效的文本；整词换行，`\n` 强制换行。 |
| `Tracking` | `double` | `0` | 字间距（`em`；`0` 表示使用计算后的 CSS 字距）。 |
| `Trigger` | `WaveTextTrigger` | `Both` | 启动波浪的触发器：`Both`、`Hover`、`InView` 或 `Manual`。 |
| `Variant` | `WaveTextVariant` | `Wave` | 物理模型：`Wave`、`Bounce` 或 `Scatter`。 |
| `WaveColor` | `Color?` | `null` | OKLab 峰值抬升染色目标（`null` 默认取 Arc `Accent` 令牌）。 |
| `Leading` | `double` | `1.1` | 行高倍数（标题默认 `1.1`，`Paragraph` 默认 `1.4`）。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `AccessibleName` | `string` | `""`（只读） | 供屏幕阅读器朗读的无障碍名称（换行符折叠为空格）。 |
| `BuildCount` | `int` | `0`（只读） | `Build` 执行次数（动画期间保持恒定）。 |
| `HoveredLetterIndex` | `int` | `-1`（只读） | 当前指针悬停的字素索引（无悬停时为 `-1`）。 |
| `IsPlaying` | `bool` | `false`（只读） | 是否有字素正在运动、等待队列脉冲或处于持续环境波状态。 |
| `LetterCount` | `int` | `0`（只读） | 文本中参与动效的字素数量。 |
| `LineCount` | `int` | `0`（只读） | 最近一次布局测量得到的折行行数。 |
| `MeasureCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 测量固有尺寸的次数。 |
| `PaintCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 绘制的次数。 |

命令式方法：`Play()`、`Play(int from)`、`LetterState(int index)`、`LetterBounds(int index)` 与 `LetterText(int index)`。

## 配套类型

### `WaveTextLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `H1` | `0` | 展示型 H1 标题（`role="heading"`，`aria-level="1"`，`1.1` 行高）。 |
| `H2` | `1` | 展示型 H2 标题（`role="heading"`，`aria-level="2"`，`1.1` 行高，默认值）。 |
| `H3` | `2` | 展示型 H3 标题（`role="heading"`，`aria-level="3"`，`1.1` 行高）。 |
| `Paragraph` | `3` | 正文段落排版，使用宽松行高（`1.4`）且不设标题角色。 |

### `WaveTextTrigger`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Both` | `0` | 进入视口时扫过一次，并在指针悬停或拖动时泛起涟漪（默认）。 |
| `Hover` | `1` | 仅在指针悬停或拖动时泛起涟漪。 |
| `InView` | `2` | 仅在进入视口时扫过一次。 |
| `Manual` | `3` | 仅在代码调用 `Play()` 或 `Play(int)` 时触发。 |

### `WaveTextVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Wave` | `0` | 平滑弹性纵向波浪，并伴随顺行进方向的轻微倾斜（默认）。 |
| `Bounce` | `1` | 重力驱动跳跃，空中轻微拉伸并在落地时于基线呈现阻尼挤压。 |
| `Scatter` | `2` | 轻快的确定性向上散射与旋转，随后每个字素沿弹簧归位。 |

## 相关组件

- [文字呈现](/arc/text-reveal)：适合首屏顶部的一次性羽化模糊平静入场标题。
- [视口内标题](/arc/in-view-title)：支持五种显现编排、随滚动触发的分节标题。
- [文字变形](/arc/text-morph)：状态更新时让共有字符或单词平滑滑向新位置。
- [文字闪光](/arc/text-shimmer)：表示后台任务持续进行中的柔和扫光效果。
- [老虎机文字](/arc/slot-text)：机械式滚轮与里程表数字翻滚读数。

## 源码

- `src/AwA.Arc.Primitives/TextEffects/WaveText.cs`
- NuGet 包：`AwAUI.Arc`
