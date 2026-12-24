---
title: "摘要切换卡"
summary: "文章阅读与摘要切换卡片：在原文位置流式输出 AI 摘要或要点清单，配备长度滑块与可跳回原文并高亮段落的出处链接。"
---

<Demo name="Interactive Playground" />

## 何时使用

`TldrToggle` 是一张文章阅读卡片，提供 **Full / Summary / Key points** 三态切换器与 1–5 档长度滑块。切换模式后，AI 摘要或重点清单会在正文区域流式呈现，卡片高度通过无回弹弹簧平滑适应内容；每条要点右侧带有源段落跳转链接（`¶ N`），点击后会切回原文并高亮对应段落。

- **长文快速提炼**：放在长文章、技术博客、文档或工单报告上方，让读者按需切换到精简摘要或要点。
- **核查 AI 结论出处**：通过要点与原文段落 ID 绑定，读者随时一键跳回原文核对上下文。
- **可调节阅读密度**：通过单一滑块在约 35–130 词（或 3–7 条要点）之间自由调节详略，无需重新输入提示词。

## 何时不用

- **围绕文档进行开放式问答**：请使用 [Ai answer](/arc/ai-answer) 或 [Chat thread](/arc/chat-thread)。
- **只有一两句的极短文本**：原文已经很短时，摘要切换反而增加操作步骤。
- **批量汇总多篇文档**：请使用列表或摘要汇编布局，避免为每篇文档渲染完整文章卡片。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与写作类控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

未设置自定义 `Article` 时，`TldrToggle` 会播放内置 `Simulation`（`TldrToggleSimulation.CreateDefault()`）。可在 `.awaui` 标记中配置初始模式、摘要长度、精简徽章、复制按钮与 `AutoPlay`：

```xml
@using AwA.Arc.Special.Ai

<TldrToggle
    Mode="TldrMode.Full"
    Length="2"
    ShowReductionPill="true"
    ShowCopyButton="true"
    AutoPlay="false" />
```

### C# 代码配置与流式摘要接入

传入段落带有稳定 `Id` 的 `TldrArticle`，并通过 `Summarizer` 流式产出 `TldrStreamEvent`（正文使用 `OfText`，要点先发送 `OfPoint(paragraphId)` 再发送对应 `OfText`）：

```csharp
using AwA.Arc.Special.Ai;

var card = new TldrToggle
{
    Article = new TldrArticle(
        Title: post.Title,
        Paragraphs: post.Paragraphs.Select(p => new TldrParagraph(p.Id, p.Text)).ToList(),
        SourceName: "Engineering blog",
        AuthorName: post.Author,
        Date: "Oct 21, 2026"),
    Model = new TldrModel("GPT-6 Luna", ArcIcons.Sparkles),
    Summarizer = request => summaryService.StreamTldrAsync(request),
    OnJumpToParagraph = paragraphId => telemetry.Track("tldr_jump", paragraphId),
    OnCompleted = completed => cache.Store(completed.Mode, completed.Length, completed.Text),
};
```

若模型服务一次性返回整段字符串或要点集合，可使用 `TldrStreams.FromResult(text, request.CancellationToken)` 或 `TldrStreams.FromResult(points, request.CancellationToken)` 包装，卡片依然会按 3–8 个词的分块节奏平滑流式呈现。

## 示例

### 自动播放编辑模拟

开启 `AutoPlay="true"`（或显式提供 `Simulation`）时，若读者未先操作卡片，组件会在挂载 1 秒后自动切入流式 `Summary`。所有完成结果按 `(Mode, Length)` 缓存，来回切换毫秒级响应。

<Demo name="AutoPlay Editorial Simulation" />

### 要点清单与原文段落跳转

按原文出现顺序流式输出高权重要点，每条完成时图标由虚线圆圈平滑变为对勾，并显示 `¶ N` 跳转按钮，点击可切回 `Full` 模式并高亮对应源段落。

<Demo name="Key Points Checklist & Source Jump" />

## 结构与状态

1. **头部信息**：可选来源图标（`14 × 14` 描边图标或浅底首字母方块）、来源名称、发布日期、自动计算或显式提供的阅读时长（按 230 WPM）、`20/28 px` 标题（`aria-level="2"`）以及作者头像首字母与姓名行。
2. **控制栏**：`0.26 s` 临界阻尼滑块驱动的 **Full / Summary / Key points** `tablist`，右侧搭配 `1–5` 长度滑块（`Full` 模式下禁用；宽度低于 `520 px` 时自动换行占满整行）。
3. **正文区域**：包在 `0.26 s` 无回弹高度弹簧容器中的保留式 `DrawingSurface`。负责绘制原文段落、思考阶段闪烁的 `"Reading the article"` 提示、3–8 词分块淡入流文本、带预分配 `¶ N` 跳转按钮的要点清单，以及带 **Try again** 的 `role="alert"` 错误条。
4. **页脚栏**：语义状态图标与闪烁中的 `Writing` / `Thinking` 状态字样、可选词数与阅读耗时节省徽章（`ShowReductionPill`）、可选 `Model` 署名、**Stop**（支持 `Escape`）、**Regenerate** 与 **Copy → Check** 变形按钮（`ShowCopyButton`）。

### 缓存、停止与重新生成

已完成的摘要或要点结果按 `(Mode, Length)` 键值缓存，切换回已生成过的档位时直接瞬间展示，不再重复调用 `Summarizer`。点击刷新按钮或调用 `Regenerate()` 会清除当前档位缓存并重新流式生成。`Stop()` 或 `Escape` 键会取消当前 `CancellationToken` 并保留已输出内容；切换模式、修改长度、替换文章或卸载组件同样会自动取消进行中的请求。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。回调均采用标准 C# 委托（`Action<T>`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

所有动画由单个共享 `UIClock` 循环驱动，零逐帧 DOM 重建，并遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：

| 变化 | 完整 (`Full`) | 减弱 (`Reduced`) | 关闭 (`Off`) |
| --- | --- | --- | --- |
| 正文高度自适应 | 切换视图或流式增长时以 `0.26 s` 无回弹弹簧平滑变形 | 立即跳变 | 立即跳变 |
| 模式切换选中块 | 沿 `0.26 s` 临界阻尼弹簧滑动 | 直接跳至目标标签 | 立即切换 |
| 流式文本分块 | 每 3–8 个词在 `140 ms` 内淡入显示 | 直接追加显示 | 立即显示 |
| 思考 / 书写微光 | 正文占位行与页脚状态文字柔和扫过微光 | 静止显示 | 静止显示 |
| 要点完成打勾 | 虚线圆圈淡出并缩放变形为对勾 | 立即切换 | 立即切换 |
| 原文段落跳转高亮 | 高亮 `160 ms` 淡入、停留 `1400 ms` 后 `600 ms` 淡出 | 仅透明度淡入淡出 | 立即高亮 |

## 无障碍与键盘

- 模式切换使用 `role="tablist"` / `role="tab"`，配合 `aria-selected`、`aria-pressed` 与漫游 `tabindex`；长度滑块使用 `role="slider"`，设置 `aria-valuemin="1"`、`aria-valuemax="5"`、`aria-valuenow` 与自然语言朗读值（`"~60 words"` 或 `"4 points"`）。
- 礼貌实时区域（`role="status"`、`aria-live="polite"`）仅在运行开始、完成、停止及模拟说明时播报一次，不会在流式片段到达时刷屏打断读屏器。
- 失败信息呈现在 `role="alert"` 容器中，并附带可聚焦的 **Try again** 按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在模式切换器、长度滑块、`¶ N` 段落跳转按钮及页脚操作按钮间移动焦点。 |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 在模式标签之间切换，或将长度滑块在 `1..5` 之间步进。 |
| `Home` / `End` | 跳到首/尾阅读模式或最短/最长档位（`1` 或 `5`）。 |
| `Enter` / `Space` | 激活当前模式标签、`¶ N` 原文跳转链接或页脚按钮。 |
| `Escape` | 停止正在运行的流式生成（`Stop()`）并保留已生成文本。 |

## 响应式与性能说明

- **响应式断点**：卡片在容器内最大扩展至 `680 px`。宽度低于 `520 px`（`Narrow`）时，长度滑块换到模式切换器下方并占满整行；低于 `440 px`（`Compact`）时内边距收窄，页脚模型名称优先让位给状态与操作按钮。
- **零逐帧 DOM 重建**：正文排版、要点清单、精简比例徽章、状态条与复制按钮变形均绘制在保留式 `DrawingSurface` 上，预分配的 `¶ N` 跳转按钮仅通过命令式样式定位，保持 `BuildCount` 恒定。

## API 参考

`TldrToggle` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Article` | `TldrArticle?` | `null` | 文章标题、带稳定 ID 的段落列表及可选元信息；为 `null` 时播放 `Simulation`。 |
| `AutoPlay` | `bool?` | `null` | 挂载 1 秒后是否自动展开 `Summary`；为 `null` 时仅在显式提供 `Simulation` 时启用。 |
| `IsSimulated` | `bool?` | `null` | 标记播报与错误是否为模拟运行；为 `null` 时根据 `Simulation` 或缺失 `Summarizer` 自动推断。 |
| `Labels` | `TldrToggleLabels` | `Default` | 可见文本、工具提示、长度格式化函数与实时播报的完整本地化表。 |
| `Length` | `int` | `2` | 摘要长度档位 `1..5`（约 `35`、`60`、`85`、`100`、`130` 词，或 `3..7` 条要点）。 |
| `Mode` | `TldrMode` | `Full` | 初始阅读模式（`Full`、`Summary` 或 `KeyPoints`）。 |
| `Model` | `TldrModel?` | `null` | 页脚署名的模型名称、图标与可选色调；为 `null` 时使用模拟数据中的模型。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效覆盖（`Full` / `Reduced` / `Off`）；为 `null` 时跟随 `ArcThemeManager`。 |
| `ShowCopyButton` | `bool` | `true` | 是否在页脚显示 Copy → Check 弹簧变形按钮。 |
| `ShowReductionPill` | `bool` | `true` | 摘要模式下是否显示字数与阅读时间节省徽章。 |
| `Simulation` | `TldrToggleSimulation?` | `CreateDefault()` | 内置演示文章、模型信息、5 档预设摘要及按权重排序的要点集合。 |
| `OnCompleted` | `Action<TldrCompletedEvent>?` | `null` | 摘要或要点流式完成并写入缓存时触发。 |
| `OnCopy` | `Action<string>?` | `null` | 点击复制按钮并复制当前摘要或要点文本时触发。 |
| `OnJumpToParagraph` | `Action<string>?` | `null` | 点击要点的 `¶` 链接跳回源段落 ID 时触发。 |
| `OnLengthChanged` | `Action<int>?` | `null` | 摘要长度（`1..5`）变化时触发。 |
| `OnModeChanged` | `Action<TldrMode>?` | `null` | 阅读模式切换时触发。 |
| `OnReady` | `Action<TldrToggle>?` | `null` | 组件首次挂载完成时触发，传出当前 `TldrToggle` 实例。 |
| `Summarizer` | `TldrSummarizer?` | `null` | 产出 `TldrStreamEvent` 块的异步流式摘要生成器委托。 |
| `Class` | `string?` | `null` | 合并到根卡片元素的额外 CSS 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根节点的未匹配属性集合。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整高度弹簧、分块淡入、微光扫过与对勾变形动画。 |
| `Reduced` | `1` | 减弱动效：保留透明度淡化，取消高度弹簧与微光。 |
| `Off` | `2` | 关闭动效：视图、高度与正文切换立即生效。 |

### `TldrArticle`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 卡片头部展示的文章标题。 |
| `Paragraphs` | `IReadOnlyList<TldrParagraph>` | `—` | 带有稳定 `Id`、支持来源跳转的文章段落列表。 |
| `SourceName` | `string?` | `null` | 显示在 `SourceMark` 旁的来源或专栏名称。 |
| `AuthorName` | `string?` | `null` | 头部展示的作者姓名（配首字母或头像）。 |
| `Date` | `string?` | `null` | 格式化的发布日期文本。 |
| `ReadingTime` | `string?` | `null` | 显式阅读时长文本；为 `null` 时按 230 WPM 自动估算。 |
| `SummaryText` | `string?` | `null` | 可选的预置摘要回退文本。 |
| `KeyPoints` | `IReadOnlyList<TldrKeyPoint>?` | `null` | 可选的预置要点清单回退列表。 |
| `SourceMark` | `SvgDocument?` | `null` | 可选 `14 × 14` 描边来源图标；为 `null` 时绘制浅底首字母方块。 |
| `AuthorAvatarUrl` | `string?` | `null` | 可选作者头像地址；为 `null` 时显示作者姓名首字母。 |

### `TldrCompletedEvent`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Mode` | `TldrMode` | `—` | 已完成的阅读模式（`Summary` 或 `KeyPoints`）。 |
| `Length` | `int` | `—` | 本次运行请求的长度档位 `1..5`。 |
| `Text` | `string` | `—` | 最终生成的摘要正文或格式化要点文本。 |
| `Points` | `IReadOnlyList<TldrKeyPoint>?` | `null` | `KeyPoints` 模式下生成的完整要点列表。 |
| `Words` | `int` | `—` | 已完成结果的词数统计。 |

### `TldrKeyPoint`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SourceId` | `string?` | `—` | 供 `¶` 跳转按钮定位的 `TldrArticle.Paragraphs` 段落 ID。 |
| `Text` | `string` | `—` | 单条要点的文本内容。 |
| `Source` | `string?` | `—` | `SourceId` 的兼容别名属性。 |

### `TldrMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 逐段显示完整原文内容。 |
| `Summary` | `1` | 在原文位置流式输出对应长度的连贯摘要。 |
| `KeyPoints` | `2` | 流式输出带原文段落跳转链接的要点清单。 |

### `TldrModel`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在卡片页脚的模型名称。 |
| `Mark` | `SvgDocument?` | `null` | 可选 `24 × 24` 描边模型图标；为 `null` 时默认显示闪光图标。 |
| `MarkColor` | `Color?` | `null` | 可选模型图标显式着色。 |

### `TldrParagraph`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `TldrKeyPoint.SourceId` 与 `JumpTo` 引用的稳定段落 ID。 |
| `Text` | `string` | `—` | 段落正文文本。 |

### `TldrToggleLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Full` | `string` | `"Full"` | 全文阅读模式分段按钮文本。 |
| `Summary` | `string` | `"Summary"` | 摘要模式分段按钮文本。 |
| `KeyPoints` | `string` | `"Key points"` | 要点模式分段按钮文本。 |
| `ModeGroup` | `string` | `"Reading mode"` | 模式 `tablist` 的无障碍 `aria-label`。 |
| `Length` | `string` | `"Length"` | 长度滑块的无障碍 `aria-label`。 |
| `LengthValue` | `Func<TldrMode, int, string>` | `—` | 格式化并朗读滑块当前值（如 `"~60 words"`、`"4 points"`）。 |
| `ReadingTime` | `Func<int, string>` | `—` | 根据整数分钟格式化阅读时长（`"5 min read"`）。 |
| `Reading` | `string` | `"Reading the article"` | `Thinking` 阶段正文内显示的微光占位文案。 |
| `Thinking` | `string` | `"Thinking"` | 等待首个流事件到达时的页脚状态文本。 |
| `Writing` | `string` | `"Writing"` | 文本流式到达时的页脚微光状态文本。 |
| `FullArticle` | `string` | `"Full article"` | 处于 `Full` 模式时的页脚状态文本。 |
| `Words` | `Func<int, string>` | `—` | 摘要完成后的页脚词数提示（`"58 words"`）。 |
| `Points` | `Func<int, string>` | `—` | 要点完成后的页脚条数提示（`"4 key points"`）。 |
| `Stopped` | `string` | `"Stopped"` | 停止流式输出后的页脚状态文本。 |
| `Failed` | `string` | `"Couldn't summarize"` | 摘要器抛出异常时的页脚状态文本。 |
| `Stop` | `string` | `"Stop"` | 流式输出期间停止按钮的文本。 |
| `Regenerate` | `string` | `"Regenerate"` | 重新生成按钮的无障碍名称与悬停提示。 |
| `Copy` | `string` | `"Copy"` | 复制按钮常态下的文本。 |
| `Copied` | `string` | `"Copied"` | 复制成功后短暂保留的确认文本。 |
| `TryAgain` | `string` | `"Try again"` | 失败提示栏中重试按钮的文本。 |

### `TldrToggleSimulation`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Article` | `TldrArticle?` | `null` | 模拟过程中展示并用于摘要的文章内容。 |
| `Model` | `TldrModel?` | `null` | 当组件未设置 `Model` 时页脚显示的模型信息。 |
| `Summaries` | `IReadOnlyList<string>?` | `null` | 对应长度 `1..5` 的预设摘要文本（约 35–130 词）。 |
| `KeyPoints` | `IReadOnlyList<TldrKeyPoint>?` | `null` | 按重要性排序的要点（按 `Length` 取前 3–7 条并按文章顺序呈现）。 |
| `ThinkTime` | `TimeSpan` | `0.7 s` | 首个流式文本块到达前的模拟思考等待时长。 |

## 相关组件

- [Reasoning block](/arc/reasoning-block)：展示模型思考过程的可折叠推理块。
- [Segmented control](/arc/segmented-control)：用于模式与视图切换的滑动分段控制器。
- [Slider](/arc/slider)：连续或步进数值调节滑块。
- [Copy button](/arc/copy-button)：带即时对勾确认的复制按钮。
- [Ai answer](/arc/ai-answer)：带引用来源与追问入口的 AI 回答卡片。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/TldrToggle.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
