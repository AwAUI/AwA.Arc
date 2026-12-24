---
title: "Mixture of experts"
summary: "稀疏混合专家路由器为每个 token 计算所有专家的门控得分，在容量约束内将光子包派发给得分最高的专家，并沿三次贝塞尔曲线混合输出。"
---

<Demo name="MixtureOfExperts" />

## 何时使用

`MixtureOfExperts` 演示稀疏混合专家（MoE）层如何处理词元序列：每个 token 从左侧滑入后，路由器通过动态概率条为全部专家打分，光子数据包沿门控连线飞向 `TopK`（1 或 2）位优选专家，被选中的专家方块亮起并滚动更新负载计数，最后经三次贝塞尔合并曲线汇总为输出芯片。它一眼就能回答读者对“480B 总参数、30B 激活参数”的疑问。图中的得分、负载与参数量均仅作示意，而非真实模型遥测。

- **模型架构与文档页面**：配合 `Parameters` 参数拆分（`Total`、`Shared`、`PerExpert`），直观解释为何单 token 仅激活一小部分参数。
- **交互式机器学习课程与新人引导**：让读者实时切换 `Top 1` 与 `Top 2`，悬停或固定任意 token 查看其门控分布，或固定某位专家高亮它处理过的全部 token。
- **容量限制与负载均衡讲解**：通过 `CapacityFactor` 演示为什么专家需要容量上限，以及超容时数据包在距满载专家 `5px` 处停下并出现警示标记或直接透传的过程。
- **推理平台产品介绍**：放在“稀疏 MoE 比同规模稠密模型推理成本更低”的说明文字旁作为动态图解。

## 何时不用

- **展示生产环境的真实专家负载统计**：请使用 [Bar chart](/arc/bar-chart) 或 [Data grid](/arc/data-grid) 绑定实际遥测数据；`MixtureOfExperts` 仅根据传入分数预先规划演示路径。
- **在产品中为不同请求选择模型路由**：请求级模型调度属于应用层选择，请使用 [Select](/arc/select) 或 [Model picker](/arc/model-picker)。
- **讲解草稿采样加速或提示词前缀缓存**：请分别使用 [Speculative decoding](/arc/speculative-decoding) 或 [Prompt cache](/arc/prompt-cache)。
- **展示大段长文本**：在 `1×` 速度下每个 token 耗时 `2.2s`，12–20 个 token 的短句节奏最佳，过长会导致等待冗长。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题与 Special 视觉组件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

未传入 `Experts` 或 `Tokens` 时，`MixtureOfExperts` 默认播放内置的 15 个 token、8 位专家的 Top-2 示例（总参数 `480B`、共享 `6B`、每专家 `12B` → Top 2 激活 `30B`，Top 1 激活 `18B`），并在结尾停留 `3.6s` 摘要后循环。

```xml
@using AwA.Arc.Special

<MixtureOfExperts Title="Sparse router"
                  TopK="1"
                  CapacityFactor="1.5" />
```

在 C# 中传入自定义 `Experts`（`2..12` 位）、`Tokens`（省略 `Scores` 时基于 `Text` 的 FNV-1a 哈希生成确定性得分）、`Parameters` 与事件回调：

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var moe = new MixtureOfExperts
{
    Title = "Routing in a code model",
    TopK = 1,
    Parameters = MixtureOfExpertsParameters.Parse("96, 4, 7.5"),
    CapacityFactor = 1.25,
    Experts =
    [
        new("Keywords", "Reserved words such as if, for and return.", ArcIcons.Code),
        new("Names", "Variables, functions and types.", ArcIcons.Hash),
        new("Literals", "Numbers and quoted strings.", ArcIcons.Quote),
        new("Operators", "Arithmetic, comparison and assignment.", ArcIcons.Equal),
        new("Punctuation", "Brackets, commas and semicolons.", ArcIcons.Terminal),
    ],
    Tokens =
    [
        new("for", [62, 12, 3, 4, 6]),
        new("(", [5, 3, 2, 9, 70]),
        new("item", [8, 66, 4, 3, 2]),
        new(" total"), // 省略 Scores 时根据文本自动生成稳定示例分数
        new(" return"),
    ],
    OnRouted = route => Console.WriteLine($"{route.Token.Trim()} -> Expert {route.Experts[0]} ({route.Weights[0]:P0})"),
    OnTopKChanged = k => Console.WriteLine($"Switched to Top {k}"),
};
```

### 结构与路由计算

1. **标题栏**：`Top 1` / `Top 2` 切换开关、实时激活参数读数（`ActiveParameters` / `Total`）以及圆形播放/暂停/重新路由按钮（`AreControlsVisible`）。
2. **主舞台**：输入词元芯片 → 路由器（按归一化得分等比例填充的概率条，以 `FirstChoiceColor` / `SecondChoiceColor` 或 `Series1` / `Series2` 着色）→ 门控连线（专家满载时转为虚线警示线）→ 专家方块（含图标、名称、滚动计数器和容量条）→ 三次贝塞尔合并曲线 → 输出芯片（按参与专家绘制圆点，透传时呈虚线轮廓）。
3. **序列条与页脚**：分隔线下方列出全部 token（未路由弱化、当前带环、已路由实心），页脚左侧显示路由公式与自然语言说明，右侧显示 `LoadBalance` 均衡度与分段负载条。

组件会在挂载时一次性算清整条序列的路由计划（`PlannedRoutes`）：

- **权重混合**：选中专家的原始得分按总和归一化（如 `44%` 与 `22%` 混合为 `67%` / `33%`）。被跳过的满载专家仍保留其名义权重，使容量丢弃一目了然。
- **容量上限**：`ceil(CapacityFactor * tokens * TopK / experts)`；传入 `double.PositiveInfinity` 可关闭容量限制。
- **负载均衡**：`(E - max / mean) / (E - 1)` 并钳制到 `[0, 1]`（全部专家完全均摊时为 `100%`，集中于单一专家时为 `0%`）。

### 悬停检视、固定与命令式控制

指向或键盘聚焦任意 token 时，动画会暂停并立即展示该 token 的完整路由（尚未播放到的 token 亦可预览）；指向某位专家则高亮其迄今处理过的所有 token，并在页脚显示其 `Handles` 职责描述。点击、轻触或按 `Enter`/`Space` 可将其固定（也可在代码中调用 `PinToken(int)`、`PinExpert(int)` 与 `Unpin()`）。通过 `OnReady` 可调用 `Play()`、`Pause()`、`Restart()`、`SetTopK(int)` 或 `SeekStoryTime(double, bool)`。

### 组合属性与设计令牌

所有 AwA.Arc 控件均支持标准的 AwAUI 组合挂钩：`Class` 合并根节点工具类，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

组件引用的设计令牌包括：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

## 响应式行为

- **宽布局（`≥ 568px`，`WideMinCardWidth`）**：主舞台从左到右展开，专家方块显示完整名称与容量计数。
- **窄布局（`< 568px`）**：舞台改为从上到下排布，路由器转为纵向柱状条，下方排列 `52px` 高的紧凑专家图标方块。在窄容器中使用时可预设 `CardWidthHint`（如 `360f`）以避免首帧断点跳变。
- **页脚与超窄布局（`< 640px` / `< 480px`，`CompactMaxCardWidth`）**：低于 `640px` 时负载均衡条移至页脚文案下方；低于 `480px` 时内边距收紧，激活参数读数换行独立成行，路由公式省略前置 token 芯片。

## 动效

- 在 `Speed = 1` 下每个 token 耗时 `2.2s`（`0.16–0.48s` 飞向路由器，`0.76–1.14s` 飞向优选专家，`1.38–1.84s` 经合并曲线抵达输出），末尾停留 `3.6s` 摘要后循环。
- 所有连续动画由 `UIClock` 驱动并在单一 `DrawingSurface` 上绘制，零 DOM 重建。
- 在 **Reduced** 或 **Off** 动效下（通过 `ArcThemeManager.MotionLevel` 或 `MotionLevelOverride` 控制），卡片打开即呈完成摘要；点击重播时以每个 token `1.8s` 原地切换，不播放飞包动画并在摘要处停止。

## 无障碍与键盘

- 根节点使用以 `Title` 命名的 `role="group"`；Top-K 开关采用 `role="radiogroup"` / `radio` 与 `aria-checked`；专家方块与序列 token 均为可聚焦按钮，完整朗读路由百分比、容量提示（`"full, skipped"`）与负载计数。
- 礼貌型实时区域仅在用户交互（暂停、继续、重启、固定/取消固定、切换 Top-K）时播报，自动轮播期间保持安静。
- 除颜色外，还结合位置顺序、虚线边框、警示图标及 `"full"` 文本标签传达满载与跳过状态。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 Top-K 开关、播放按钮、专家方块组和 token 序列之间移动焦点 |
| `ArrowLeft` / `ArrowRight`（Top-K 开关） | 切换 `Top 1` 与 `Top 2` |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | 在专家方块或 token 序列中移动并预览对应路由/负载 |
| `Home` / `End` | 跳至第一个或最后一个方块或 token |
| `Enter` / `Space` | 固定或解除固定当前聚焦的方块或 token（或在播放按钮上切换播放/暂停） |
| `Escape` | 取消当前固定的检视项 |

## API 参考

`MixtureOfExperts` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | 是否显示标题栏右侧的播放/暂停/重新路由按钮。 |
| `AutoPlay` | `bool` | `true` | Full 动效下挂载后是否自动开始播放。 |
| `CapacityFactor` | `double` | `1` | 容量系数 `ceil(factor * tokens * k / experts)`；传入 `double.PositiveInfinity` 表示不限容量。 |
| `CardWidthHint` | `float?` | `null` | 可选的初始卡片宽度提示（如 `360`），用于避免首帧断点跳变。 |
| `FirstChoiceColor` | `Color?` | `null` | 第一选择专家的颜色覆盖值（默认取 `Series1`）。 |
| `IsLooping` | `bool` | `true` | Full 动效下在 `3.6s` 摘要停留后是否自动重新循环。 |
| `Labels` | `MixtureOfExpertsLabels` | `MixtureOfExpertsLabels` | 舞台标签与无障碍句子格式化本地化对象。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 按实例覆盖主题动效等级（如 `ArcMotionLevel.Reduced`）。 |
| `Parameters` | `MixtureOfExpertsParameters?` | `null` | 十亿级参数拆分 `(Total, Shared, PerExpert)`，默认为 `(480, 6, 12)`。 |
| `SecondChoiceColor` | `Color?` | `null` | 第二选择专家的颜色覆盖值（默认取 `Series2`）。 |
| `Speed` | `double` | `1` | 故事播放倍速（`0` 到 `4`）。 |
| `Title` | `string` | `"Mixture of experts routing"` | 标题栏显示的无障碍标题文本。 |
| `TopK` | `int` | `2` | 每个 token 激活的专家数量（`1` 或 `2`）。 |
| `TotalParametersB` | `double` | `480` | 兼容旧版的总参数量（十亿），仅在 `Parameters` 为 `null` 时使用。 |
| `Experts` | `IReadOnlyList<MixtureOfExpertsExpert>?` | `null` | 自定义 `2..12` 位专家列表；为 `null` 或不足 2 位时回退到默认 8 位专家。 |
| `Tokens` | `IReadOnlyList<MixtureOfExpertsToken>?` | `null` | 自定义输入 token 序列；为 `null` 或空时使用内置 15 个示例 token。 |
| `OnReady` | `Action<MixtureOfExperts>?` | `null` | 挂载完成时触发并传出当前实例，便于调用命令式方法。 |
| `OnRouted` | `Action<MixtureOfExpertsTokenRoute>?` | `null` | token 数据包离开路由器时触发，传出完整的 `MixtureOfExpertsTokenRoute`。 |
| `OnTokenRouted` | `Action<int, IReadOnlyList<MixtureOfExpertsRoute>>?` | `null` | 向后兼容的路由回调，传出 `(tokenIndex, routes)`。 |
| `OnTopKChanged` | `Action<int>?` | `null` | 用户或代码切换 `Top 1` / `Top 2` 时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `ActiveParameters` | `double` | `—` | 只读属性，当前 `TopK` 下单 token 激活的参数量（十亿）。 |
| `Capacity` | `int?` | `—` | 只读属性，每位专家的 token 容量上限；不限容量时为 `null`。 |
| `CurrentTokenIndex` | `int` | `—` | 只读属性，当前正在路由的 token 索引（摘要阶段为 `-1`）。 |
| `FooterLineText` | `string` | `—` | 只读属性，页脚当前的路由公式文本。 |
| `FooterNoteText` | `string` | `—` | 只读属性，页脚当前的自然语言说明。 |
| `InspectedExpertIndex` | `int` | `—` | 只读属性，当前悬停或固定的专家索引（无则为 `-1`）。 |
| `InspectedTokenIndex` | `int` | `—` | 只读属性，当前悬停或固定的 token 索引（无则为 `-1`）。 |
| `IsFinished` | `bool` | `—` | 只读属性，是否已到达摘要阶段。 |
| `IsPlaying` | `bool` | `—` | 只读属性，当前是否正在播放。 |
| `IsReducedRun` | `bool` | `—` | 只读属性，当前是否处于减弱动效分步重播模式。 |
| `LastAnnouncement` | `string` | `—` | 只读属性，最近一次无障碍实时播报文本。 |
| `LoadBalance` | `double?` | `—` | 只读属性，截至当前已路由 token 的负载均衡度 `[0, 1]`。 |
| `PlannedRoutes` | `IReadOnlyList<MixtureOfExpertsTokenRoute>` | `—` | 只读属性，当前配置下预先计算好的全部 token 路由方案。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整动效：包含弹性数字滚动、光子数据包飞行与合并曲线动画。 |
| `Reduced` | `1` | 减弱动效：打开即呈摘要态，重播时原地逐个切换无飞包。 |
| `Off` | `2` | 关闭动效：所有路由状态与计数器变化瞬时完成。 |

### `MixtureOfExpertsExpert` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 宽布局下方块显示的专家简短名称。 |
| `Description` | `string` | `—` | 专家描述文本。 |
| `Icon` | `SvgDocument?` | `null` | 可选的 24×24 SVG 图标（缺省时显示名称首字母）。 |
| `Handles` | `string?` | `null` | 悬停或固定该专家时在页脚展示的职责说明句。 |

### `MixtureOfExpertsLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `TopOne` | `string` | `"Top 1"` | 单专家路由选项文本。 |
| `TopTwo` | `string` | `"Top 2"` | 双专家路由选项文本。 |
| `TopKGroup` | `string` | `—` | Top-K 分段开关的无障碍名称。 |
| `ActiveParameters` | `string` | `"Active parameters"` | 标题栏激活参数读数前缀。 |
| `OfTotal` | `Func<string, string>` | `—` | 拼接总参数量的格式化函数（如 `"of 480B"`）。 |
| `ParametersSpoken` | `Func<string, string, string>` | `—` | 参数读数无障碍完整句子格式化函数 `(active, total)`。 |
| `Input` | `string` | `"Input"` | 输入区列标题。 |
| `Router` | `string` | `"Router"` | 路由器列标题。 |
| `Experts` | `string` | `"Experts"` | 专家区列标题。 |
| `Output` | `string` | `"Output"` | 输出区列标题。 |
| `Scoring` | `Func<int, string>` | `—` | 路由器打分阶段页脚状态格式化函数。 |
| `ScoringNote` | `Func<int, int, string>` | `—` | 打分阶段无障碍提示格式化函数。 |
| `Full` | `string` | `"full"` | 专家达到容量上限时显示的徽标文本。 |
| `NotePair` | `Func<string, string, int, int, string>` | `—` | 双专家混合说明格式化函数 `(e1, e2, w1, w2)`。 |
| `NoteSingle` | `Func<string, int, string>` | `—` | 单专家路由说明格式化函数 `(expert, weight)`。 |
| `NoteDropped` | `Func<string, string, string>` | `—` | 所选专家满载被跳过时的说明格式化函数。 |
| `NotePassThrough` | `Func<string, string>` | `—` | 所有优选专家均满载、token 直接透传时的说明格式化函数。 |
| `And` | `Func<string, string, string>` | `—` | 连接自然语言说明子句的格式化函数。 |
| `Summary` | `Func<int, string>` | `—` | 末尾摘要标题格式化函数（接收 token 总数）。 |
| `SummaryNote` | `Func<int, int, string, string, string>` | `—` | 末尾摘要详细说明格式化函数。 |

### `MixtureOfExpertsParameters` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Total` | `double` | `480` | 模型总参数量（单位：十亿）。 |
| `Shared` | `double` | `6` | 每个 token 恒定激活的共享参数量（十亿）。 |
| `PerExpert` | `double` | `12` | 每选中一位专家额外激活的参数量（十亿）。 |

### `MixtureOfExpertsRoute` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `TokenIndex` | `int` | `—` | 被路由 token 的从零开始索引。 |
| `ExpertIndex` | `int` | `—` | 目标专家的从零开始索引。 |
| `Weight` | `double` | `—` | 分配给该专家的归一化门控权重。 |
| `Rank` | `int` | `—` | 选择顺位（`0` 为第一选择，`1` 为第二选择）。 |
| `Dropped` | `bool` | `—` | 该专家是否因达到容量上限而跳过此 token。 |

### `MixtureOfExpertsToken` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 包含前导空格的 token 文本（如 `" total"`）。 |
| `Scores` | `IReadOnlyList<double>?` | `null` | 可选的各专家原始得分列表（将归一化为总和 `1`）。 |

### `MixtureOfExpertsTokenRoute` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | 该 token 在序列中的从零开始索引。 |
| `Token` | `string` | `—` | 包含前后空格的 token 文本。 |
| `Scores` | `IReadOnlyList<double>` | `—` | 归一化后总和为 `1` 的各专家概率分布。 |
| `Experts` | `IReadOnlyList<int>` | `—` | 按得分从高到低排列的选中专家索引列表。 |
| `Weights` | `IReadOnlyList<double>` | `—` | 与 `Experts` 顺序对应的重归一化混合权重。 |
| `Dropped` | `IReadOnlyList<int>` | `—` | 因满载而被跳过的专家索引列表。 |
| `IsPassThrough` | `bool` | `—` | 所有优选专家均满载、token 原样透传时为 `true`。 |
| `Loads` | `IReadOnlyList<int>` | `—` | 路由完该 token 后每位专家累计接收的 token 数。 |
| `Routes` | `int` | `—` | 截至当前 token 累计成功分配的专家总次数。 |
| `LoadBalance` | `double?` | `—` | 负载均衡指标 `(E - max / mean) / (E - 1)`，钳制到 `[0, 1]`；未路由前为 `null`。 |

## 相关组件

- [Bar chart](/arc/bar-chart)：绘制来自真实遥测的各专家实测负载柱状图。
- [Progress](/arc/progress)：展示单一真实资源的容量占用进度。
- [Data flow](/arc/data-flow)：展示事件流经多级数据管线的流向图。
- [Vector search](/arc/vector-search)：展示向量检索如何从语料库中召回最近邻文档。
- [Speculative decoding](/arc/speculative-decoding)：草稿模型与目标模型并行验证的推测解码加速图解。

## 源码

- `src/AwA.Arc.Special.Visuals/Illustrations/MixtureOfExperts.cs`
- NuGet 包：`AwAUI.Arc.Special`
