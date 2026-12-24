---
title: "文字呈现"
summary: "由 UIClock 驱动、带羽化模糊升起动效的逐词或逐字标题显现组件。"
---

<Demo name="Feathered blur-rise headline reveal" />

## 何时使用

`TextReveal` 为页面顶部的标题与简短引导段落提供克制且易读的一次性入场。每个词（或当 `RevealBy="TextRevealUnit.Character"` 时为每个字符）在 `760ms` 内从羽化底边裁剪遮罩中升起 `0.62em`，同时在 `440ms` 内淡入并在 `580ms` 内清除高斯模糊。各行会在 `MaxWidthInChars`（默认 `24ch`）内按中日韩标点规则自动平衡行宽，且总错落时长被限制在 `480ms` 以内，确保长标题也能利落收尾。

- **引导与设置页欢迎标题**：在向导顶部以 `"用 3 步完成账单设置。"` 确立视觉层级，下方的表单从第一帧起即可直接操作。
- **产品与定价页首屏主标**：搭配 `TextLevel.H1` / `H2` 展示大标题，并在下方配一段采用柔和 `4px` 模糊与 `1.4` 行高的 `TextLevel.Paragraph` 导语。
- **更新日志与发布公告**：利用 `\n` 显式换行锁定关键句式断行，在桌面端与移动端均保持平衡版式。
- **工作区首页问候语**：在仪表板首次打开时显现一次问候语（如 `"早上好，Priya"`），之后保持静止不干扰下方数据浏览。

## 何时不用

- **页面下方随滚动逐步显现的分节标题**：请使用 [视口内标题](/arc/in-view-title)，它专为 `InView` 滚动触发与可选的 `IsReplayEnabled` 重播而设计。
- **持续进行中的状态提示**：表达仍在运行的任务（如 `"Reading 14 files..."`）请使用 [文字闪光](/arc/text-shimmer) 循环扫光。
- **会就地切换文案的状态标签**：当状态词在 `"草稿"` 与 `"已发送"` 之间演变时，请使用 [文字变形](/arc/text-morph)。
- **长篇正文段落或密集说明**：请使用普通 `Text`（`AwAUI.UI.Text`），逐词入场会拖慢大段文字的连续阅读效率。
- **必须立刻读到的警告或表单错误**：请使用 [警告提示](/arc/alert)，确保关键信息零延迟呈现。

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
    <TextReveal Text="Interfaces that feel considered from the first frame"
                Level="TextLevel.H2"
                MaxWidthInChars="24"
                BalanceLines="true"
                ReplayKey="@_replay.Value" />
    <TextReveal Text="连接账户、确认税务信息，几分钟内即可开出第一张发票。"
                Level="TextLevel.Paragraph"
                MaxWidthInChars="44"
                DelayMs="120" />
    <Button Variant="ButtonVariant.Secondary"
            Size="ControlSize.Small"
            OnClick="@(_ => _replay.Update(v => v + 1))">
        重播
    </Button>
</div>

@code {
    readonly State<int> _replay = new(0);
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var hero = new TextReveal
{
    Text = "用 3 步完成账单设置。\n随后发送你的第一张发票。",
    Level = TextLevel.H1,
    RevealBy = TextRevealUnit.Word,
    MaxWidthInChars = 28,
    IsTriggered = false,
};

// 零 DOM 重建地以代码触发或重播入场：
hero.Trigger();
hero.Replay();
```

### 结构

1. **无障碍文本桥接**（`data-part="text"`）：独立隔离的单节点 `sr-only` 文本桥接，在不重建父级 `TextReveal` 的前提下同步完整 `Text` 内容。
2. **保留式绘制表面**（`data-part="reveal-surface"`）：标记为 `aria-hidden="true"` 的 `DrawingSurface`，缓存每个词或字符的 `TextLayout` 与量化高斯模糊滤镜。
3. **排版层级**（`Level`）：`H1`（`text-4xl`）、`H2`（`text-3xl`，默认）和 `H3`（`text-2xl`）自动附加 `role="heading"` 与 `aria-level`，默认采用 `-0.03em` 字距、`1.1` 行高与 `8px` 起始模糊；`Paragraph`（`text-lg`）不设置标题语义，采用 `-0.01em` 字距、`1.4` 行高与 `4px` 柔和模糊。
4. **行宽平衡度量**（`MaxWidthInChars`、`BalanceLines`）：默认限制在 `24` 个 `"0"` 字形宽度内并均衡各行长度，同时完整保留显式 `\n` 换行与中日韩标点依附规则。

### 粒度、延迟与错落

默认 `RevealBy="TextRevealUnit.Word"` 以每词 `40ms`（`StaggerMs`）错落启动；开启 `CapTotalStagger="true"` 后会自动压缩步长，使总错落时间不超过 `480ms`。切换为 `RevealBy="TextRevealUnit.Character"` 可按 `16ms`（`CharStaggerMs`）保留字距地逐字显现。若需等待上方元素先落定，可将 `Delay` 或 `DelayMs` 设在 `500ms` 以内。

### 触发与重播控制

保持 `IsTriggered="true"` 可在挂载时立即播放；设为 `IsTriggered="false"` 则在暂停 `UIClock` 的状态下保持隐藏，直到属性变为 `true` 或调用 `Trigger()`。递增 `ReplayKey` 或调用 `Replay()` 均可从第 0 帧零 DOM 重建重播。

### 组合属性与设计令牌

`TextReveal` 支持通过 `Class` 向根 `Div` 合并样式类，并通过 `Rest` 透传其余未匹配属性。

组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### 最佳实践

- 每个页面仅在顶部放置一个主 `TextReveal` 标题（至多配一段 `Paragraph` 导语），让入场聚焦层级而非互相干扰。
- 在较长标题上保持 `CapTotalStagger="true"`，确保整段动画在约 1.2 秒内利落完成。
- 在约 360px 窄屏下检查显式 `\n` 换行效果；仅当标题确实需要撑满父容器宽度时才将 `MaxWidthInChars` 设为 `0`。

## 示例

### 逐词显现与逐字显现对比

对比 AwA.Arc 默认的逐词错落（`40ms` 且总错落封顶 `480ms`）与保留精确字距偏移的逐字错落（`16ms`）。

<Demo name="Word-by-word vs. character-by-character" />

### 排版层级与中日韩平衡换行

标题（`H1`–`H3`）采用紧凑展示字距、`1.1` 行高与 `8px` 模糊；`Paragraph` 切换为正文字体、`1.4` 行高与 `4px` 柔和模糊。中日韩文本支持按字符折行，并保持开闭标点与邻接字符紧贴。

<Demo name="Typography levels & CJK balanced wrapping" />

## 动效

- 每个单元在 `UIClock` 上同步运行三条轨道：在 `RiseDurationMs`（`760ms`，`Enter` 曲线 `(0.16, 1, 0.3, 1)`）内从羽化裁剪遮罩中升起 `0.62em`；在 `FadeDurationMs`（`440ms`，`Standard` 曲线 `(0.22, 1, 0.36, 1)`）内淡入；在 `FocusDurationMs`（`580ms`，`Enter`）内消除高斯模糊。
- 文本中的 `\n` 强制换行会额外增加一个错落步长，使下一行有序衔接。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 模式完整播放三条轨道；**Reduced** 模式取消位升、裁剪遮罩与模糊，仅做快速顺序淡入；**Off** 模式通过 `SettleImmediately()` 立即静止呈现并停止 `UIClock`。

## 无障碍与键盘

- **ARIA 属性**：根 `Div` 设置 `aria-label`（`AccessibleName`，将换行符折叠为空格）；`Level` 为 `H1`–`H3` 时设置 `role="heading"` 与 `aria-level`（`1`–`3`）；`DrawingSurface` 标记为 `aria-hidden="true"`。
- **状态属性**：根节点提供 `data-level`、`data-reveal-by`、`data-revealing` 与 `data-waiting`。
- **键盘交互**：纯展示型组件，不获取焦点，也不占用 Tab 停靠点。

## 响应式与性能

- **平衡换行**：以 `Math.Min(AvailableWidth, MaxWidthInChars * zeroWidth)` 为最大宽度进行排版；除非 `MaxWidthInChars` 为 `0` 或关闭 `BalanceLines`，否则会自动均衡各行长度。
- **零重建渲染**：`TextRevealRenderer` 在 `DrawingSurface` 上缓存每个词与字符的 `TextLayout` 及量化模糊滤镜，动画帧与 `Replay()` 期间 `BuildCount` 严格恒定，并在落定、未触发、`Off` 模式或卸载时立即停止 `UIClock`。

## API 参考

`TextReveal` 的公开属性、方法与诊断指标：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BalanceLines` | `bool` | `true` | 结合中日韩标点规则均衡折行后的各行宽度。 |
| `BlurRadius` | `double?` | `null` | 起始高斯模糊半径（px；为 `null` 时标题默认 `8px`，`Paragraph` 默认 `4px`）。 |
| `CapTotalStagger` | `bool` | `true` | 自动压缩单单元错落间隔，使总错落时长保持在 `480ms` 以内。 |
| `CharStaggerMs` | `int?` | `null` | `RevealBy` 为 `Character` 时的可选逐字错落毫秒数（默认 `16ms`）。 |
| `Delay` | `TimeSpan?` | `null` | 可选的 `TimeSpan` 初始等待延迟，设置后覆盖 `DelayMs`。 |
| `DelayMs` | `int` | `0` | 第一个单元开始升起前的初始等待时间（毫秒）。 |
| `FadeDurationMs` | `int` | `440` | 不透明度淡入时长（毫秒，使用 `Standard` 立方贝塞尔曲线）。 |
| `FocusDurationMs` | `int` | `580` | 模糊变清晰的对焦时长（毫秒，使用 `Enter` 立方贝塞尔曲线）。 |
| `IsTriggered` | `bool` | `true` | 为 `false` 时暂停 `UIClock` 并保持隐藏，直到设为 `true` 或调用 `Trigger()`。 |
| `Level` | `TextLevel` | `H2` | 排版与标题级别（`H1`–`H3` 附加 `role="heading"` 与 `aria-level`，`Paragraph` 为正文样式）。 |
| `MaxWidthInChars` | `double` | `24` | 以 `"0"` 字形宽度计量的最大行长（`0` 表示禁用上限）。 |
| `ReplayKey` | `int` | `0` | 更改该键值即可从第 0 帧重新播放入场动效。 |
| `RevealBy` | `TextRevealUnit` | `Word` | 错落粒度：`Word`（`40ms`）或 `Character`（`16ms`，保留字距）。 |
| `RiseDurationMs` | `int` | `760` | 垂直升起 `0.62em` 的时长（毫秒，使用 `Enter` 立方贝塞尔曲线）。 |
| `StaggerMs` | `int` | `40` | 逐词错落延迟（毫秒；开启 `CapTotalStagger` 时自动限制总错落不超过 `480ms`）。 |
| `Text` | `string` | `""` | 需要显现的标题或段落文本；使用 `\n` 插入显式换行。 |
| `Tracking` | `double?` | `null` | 可选字间距（`em`；为 `null` 时标题默认 `-0.03`，`Paragraph` 默认 `-0.01`）。 |
| `Leading` | `double?` | `null` | 可选行高倍数（为 `null` 时标题默认 `1.1`，`Paragraph` 默认 `1.4`）。 |
| `Class` | `string?` | `null` | 合并到根元素上的附加样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `AccessibleName` | `string` | `""`（只读） | 换行符折叠为空格后的无障碍名称。 |
| `BuildCount` | `int` | `0`（只读） | `Build` 执行次数（动画全过程中严格保持不变）。 |
| `ElapsedSeconds` | `double` | `0.0`（只读） | 当前动画已运行时间（秒）。 |
| `HeadingLevel` | `int` | `2`（只读） | 解析后的标题层级（`H1`–`H3` 为 `1`–`3`，`Paragraph` 为 `0`）。 |
| `IsAnimating` | `bool` | `false`（只读） | `UIClock` 动画循环是否正在调度运行。 |
| `IsRevealing` | `bool` | `false`（只读） | 错落入场时间线是否正在播放。 |
| `IsWaiting` | `bool` | `false`（只读） | 是否正处于等待 `IsTriggered` 或 `Trigger()` 的隐藏状态。 |
| `LineCount` | `int` | `0`（只读） | 平衡换行后的视觉行数。 |
| `MeasureCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 测量固有尺寸的次数。 |
| `PaintCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 绘制的次数。 |
| `TotalDurationSeconds` | `double` | `0.0`（只读） | 当前入场时间线的总时长（秒）。 |
| `TotalUnits` | `int` | `0`（只读） | 当前文本中的错落单元总数（词或字符）。 |
| `VisibleUnitCount` | `int` | `0`（只读） | 已开始显现的单元数量。 |

命令式方法：`Trigger()`、`Replay()`、`InspectUnit(int unitIndex)`，以及静态辅助方法 `StepFor(...)`、`ComputeDelays(...)` 与 `SplitWords(string)`。

## 配套类型

### `TextLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `H1` | `0` | 展示型 H1 标题（`role="heading"`，`aria-level="1"`，`8px` 模糊，`1.1` 行高）。 |
| `H2` | `1` | 展示型 H2 标题（`role="heading"`，`aria-level="2"`，`8px` 模糊，`1.1` 行高，默认值）。 |
| `H3` | `2` | 展示型 H3 标题（`role="heading"`，`aria-level="3"`，`8px` 模糊，`1.1` 行高）。 |
| `Paragraph` | `3` | 正文段落排版（`1.4` 行高、`-0.01em` 字距、`4px` 柔和模糊，无标题角色）。 |

### `TextRevealUnit`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Word` | `0` | 逐词错落显现（默认）。 |
| `Character` | `1` | 保留精确字距偏移的逐字错落显现。 |

## 相关组件

- [视口内标题](/arc/in-view-title)：支持五种显现编排、随滚动进入视口触发的分节标题。
- [文字闪光](/arc/text-shimmer)：用于表达后台任务持续进行中的斜向扫光效果。
- [文字变形](/arc/text-morph)：状态更新时让共有字符或单词平滑滑向新位置。
- [老虎机文字](/arc/slot-text)：机械式滚轮与里程表数字翻滚读数。
- [波浪文字](/arc/wave-text)：带有物理变体与悬停涟漪的动态波浪排版。
- [警告提示](/arc/alert)：需要用户立即阅读而不能等待入场动画的提示框。

## 源码

- `src/AwA.Arc.Primitives/TextEffects/TextReveal.cs`
- NuGet 包：`AwAUI.Arc`
