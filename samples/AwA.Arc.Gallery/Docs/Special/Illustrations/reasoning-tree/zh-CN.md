---
title: "Reasoning tree"
summary: "思维树束搜索讲解图解：候选思路在三层深度内分叉展开、逐项打分、剪除较弱分支，并最终点亮通往最优答案的获胜路径。"
---

<Demo name="ReasoningTree" />

## 何时使用

`ReasoningTree` 讲解“思维树（Tree of Thoughts）”提示工程与测试时束搜索（Beam Search）的工作原理。围绕根节点 `Question`，模型在第一层提出候选思路，借助动态分数条和等宽数字为每个节点打分，保留得分最高的 `BeamWidth`（`1..3`）个幸存分支并剪除其余路径（卡片淡化至 `40%` 且连线回缩），逐层展开至第 3 层后，以带流光的强调色路径点亮最终胜出的推理链。通过页脚即时切换 `BeamWidth`，读者能直观体会为何更宽的束搜索能发现贪心搜索（`BeamWidth = 1`）错过的全局更优方案。所有分值仅作教学示意，不会调用真实大模型。

- **推理策略文档与课程**：生动演示探索多条思维分支如何胜过只押注第一步最高分的贪心策略，支持逐拍单步查看每层保留数（`"2 of 4 kept"`）。
- **规划与智能体产品页**：用真实业务场景语言（架构迁移、构建提速、上线排期）呈现助手在拍板前权衡备选方案的过程。
- **空状态与技术分享**：进入视野自动播放（`Speed = 1` 下约 `7.5s`），最终停在带成功对勾的清晰结论画面。

## 何时不用

- **流式展示真实智能体的实时执行步骤**：请使用 [Chat thread](/arc/chat-thread) 或 [Timeline](/arc/timeline) 呈现实际运行记录；`ReasoningTree` 回放的是预定义推理树。
- **循环调用工具的规划-行动-验证周期**：单路径循环迭代请使用 [Agent loop](/arc/agent-loop)。
- **词元级解码或层内路由机制**：请使用 [Speculative decoding](/arc/speculative-decoding) 或 [Mixture of experts](/arc/mixture-of-experts)。
- **超大规模宽深树**：组件针对最多 3 层（首层约 3 个思路、每层约 2 个子分支）优化；过宽的树会挤压列宽。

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

未传入 `Thoughts` 时，`ReasoningTree` 默认播放内置的 21 节点“照片档案迁移”故事（`Lumen 4`）：`BeamWidth = 1` 会停在 `Done by Sunday`（`0.88`），而 `BeamWidth = 2` 或 `3` 会保留 `Mirror, then switch` 并在第 3 层找到更优解 `Small region first`（`0.93`）。

```xml
@using AwA.Arc.Special

<ReasoningTree Question="How do we halve the nightly build?"
               QuestionDetail="The nightly build takes 84 minutes. How do we get it under 40 without dropping a test suite?"
               BeamWidth="2" />
```

在 C# 中通过 `ReasoningThought.Create(...)` 构建最多三层的嵌套树，并监听 `OnAnsweredDetail` 或 `OnBeamWidthChanged`：

```csharp
using AwA.Arc.Special;

var tree = new ReasoningTree
{
    Question = "How do we halve the nightly build?",
    QuestionDetail = "The nightly build takes 84 minutes. How do we get it under 40 without dropping a single test suite?",
    BeamWidth = 1,
    Thoughts =
    [
        ReasoningThought.Create(
            "Cache dependencies", 0.78,
            "Restore packages and toolchains from a shared cache instead of downloading them every night.",
            [
                ReasoningThought.Create("Pin lockfiles", 0.81, "Pin every lockfile so the cache key only changes when a dependency really does.",
                [
                    ReasoningThought.Create("Weekly refresh", 0.84, "Rebuild the cache once a week and whenever a lockfile changes."),
                ]),
            ]),
        ReasoningThought.Create(
            "Split the tests", 0.71,
            "Run slow integration suites on four agents in parallel instead of one.",
            [
                ReasoningThought.Create("Shard by duration", 0.77, "Balance shards by last week's timings.",
                [
                    ReasoningThought.Create("Rebalance nightly", 0.89, "Recompute the shard plan every night from the previous run's timings."),
                ]),
            ]),
    ],
    OnAnsweredDetail = e => Console.WriteLine($"Beam {e.BeamWidth}: {e.Answer.Label} ({e.Score:0.00}) via {string.Join(" → ", e.Path.Select(t => t.Label))}"),
};
```

### 结构、确定性随机打分与节拍

1. **标题栏**：星光图标与 `ModelName`（默认 `"Lumen 4"`）、弱化色 `Title`（`"Tree of thoughts"`，低于 `520px` 时隐藏），以及右侧状态（`Reading`、`Proposing`、`Scoring`、`Keeping` 或绿色 `"Answer found"`）。
2. **主舞台**：列标题（`Question` 与 `Depth 1`–`Depth 3`，剪枝后附带 `"2 of 4 kept"` / `"Best of 4"`）、根问题卡片、候选思路卡片、三次贝塞尔 S 形连线（低于 `620px` 时改为缩进圆角折线）以及 `2px` 获胜路径高亮层。
3. **悬停/聚焦详情气泡**：紧邻目标节点展示完整 `Detail`/`Text`、分数与命运标签（`Not scored`、`Scored`、`Kept`、`Pruned` 或 `Answer`）。
4. **页脚控件**：左侧为播放/暂停、下一步与重启按钮，右侧为 `Beam width`（`1`、`2`、`3`）分段开关（`AreControlsVisible`）。

未显式提供 `Score` 的思路会根据 `Seed` 与祖先 `Key`（或 `Label`）路径的 FNV-1a 哈希值生成确定的示例分数（`0.18 + 0.78 × r`），因此设置稳定 `Key` 后修改展示标题也不会改变分数。

在 `Speed = 1` 时，阅读问题耗时 `0.56s`，随后每层依次用 `0.62s` 提出候选、`0.88s` 打分、`0.76s` 剪枝；末层在 `6.58s` 直接揭晓答案，停顿 `0.16s` 后用 `0.76s` 绘出获胜路径。通过 `OnReady` 可命令式调用 `Play()`、`Pause()`、`StepForward()`、`Restart()`、`SetBeamWidth(int)`、`SetSeed(int)` 或 `JumpToEnd()`。

### 组合属性与设计令牌

所有 AwA.Arc 控件均支持标准的 AwAUI 组合挂钩：`Class` 合并根节点工具类，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

组件引用的设计令牌包括：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

## 响应式行为

`ReasoningTree` 按自身卡片宽度（最大 `744px`，或通过 `Width` 固定）调整布局：

- **宽布局舞台（`≥ 620px`，`WideBreakpoint`）**：从左到右分为四列（`Question` 占 19%，`Depth 1–3` 各占 22.5%，列间距 4.5%），并预先保留所有束宽下的最大高度，避免切换 `BeamWidth` 时页面抖动。
- **大纲布局（`< 620px`）**：折叠为按 DFS 先序排列的垂直大纲，每层缩进 `16px` 并以圆角折线连接；插入新节点时，下方行会以临界阻尼弹簧平滑下移让出空间。
- **紧凑与超窄宽度（`< 520px` / `< 306px`）**：低于 `520px`（`CompactCardWidth`）时隐藏 `Title`、收紧内边距并将页脚标签缩短为 `"Beam"`；低于 `306px`（`TinyCardWidth`）时束宽开关折行至播放按钮下方。

## 动效

- 基于 `UIClock` 在单一 `DrawingSurface` 上渲染，零 DOM 重建（`240ms` 边线伸出与回缩、`640ms` 分数条填充与数字滚动、`760ms` 获胜路径流光绘制）。
- 遵循 `ArcThemeManager.MotionLevel` 与 `MotionLevelOverride`。在 **Reduced** 或 **Off** 模式下，卡片打开即停在已完成搜索的画面；播放、单步、重启与切换束宽均原地瞬时完成，无滑动、闪烁与路径绘制动画。

## 无障碍与键盘

- 主舞台使用以 `"Search tree for …"` 命名的 `role="tree"`；每个可见思路均为树节点，完整播报文本、分数、状态归属与所在深度位置（如 `"Depth 1, 1 of 3"`）。
- 被剪枝节点通过透明度下降与边线回缩标识，最终答案附带绿色对勾，确保状态不依赖单一颜色传达。
- 礼貌型实时区域在单步、暂停、切换束宽及找到答案时进行播报，自动播放过程中保持安静。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在树视图（单一停靠点）、播放/暂停、下一步、重启与束宽控件间移动焦点 |
| `ArrowUp` / `ArrowDown` | 在同列（宽布局）或相邻行（大纲布局）的可见思路间上下移动 |
| `ArrowRight` / `ArrowLeft` | 展开前往最优/首个可见子节点或返回父节点（位于页脚时切换束宽） |
| `Home` / `End` | 跳至根部 `Question` 或最终 `Answer`（尚未得出时跳至最深层首节点） |
| `Enter` / `Space` | 激活当前聚焦的播放或束宽按钮 |
| `Escape` | 清除临时悬停或详情气泡聚焦 |

## API 参考

`ReasoningTree` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | 覆盖保留节点与获胜路径的高亮强调色（默认取 `Series1`）。 |
| `AreControlsVisible` | `bool` | `true` | 是否显示页脚的播放与束宽控制栏。 |
| `AutoPlay` | `bool` | `true` | Full 动效下挂载后是否自动开始播放。 |
| `BeamWidth` | `int` | `2` | 每层搜索保留的最佳候选数量（`1..3`）。 |
| `IsLooping` | `bool` | `false` | 得出答案 4 秒后是否自动重新循环搜索。 |
| `Labels` | `ReasoningTreeLabels` | `ReasoningTreeLabels` | 列标题、阶段状态与节点命运文案的本地化对象。 |
| `ModelName` | `string` | `"Lumen 4"` | 显示在标题栏星光图标旁的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 按实例覆盖主题动效等级（如 `ArcMotionLevel.Reduced`）。 |
| `PlaybackLabels` | `ReasoningTreePlaybackLabels` | `ReasoningTreePlaybackLabels` | 播放、暂停、重播、单步与重启按钮的文本集合。 |
| `Question` | `string` | `"How should we move the photo archive?"` | 显示在根节点卡片上的简短问题文本。 |
| `QuestionDetail` | `string?` | `null` | 悬停/聚焦详情气泡与无障碍标签使用的完整问题句。 |
| `Seed` | `int` | `7` | 为未指定 `Score` 的思路生成确定性分数的随机种子。 |
| `Speed` | `double` | `1` | 故事时钟播放倍速（`0..4`）。 |
| `Title` | `string` | `"Tree of thoughts"` | 标题栏名称（在低于 `520px` 的紧凑卡片上自动隐藏）。 |
| `Width` | `float?` | `null` | 可选的固定卡片像素宽度（如 `360` 用于演示大纲布局）。 |
| `Thoughts` | `IReadOnlyList<ReasoningThought>?` | `null` | 最多嵌套 3 层的首层候选思路列表；为 `null` 时播放内置 21 节点示例。 |
| `OnAnswered` | `Action<ReasoningThought>?` | `null` | 搜索得出最优答案时触发，传出获胜的 `ReasoningThought`。 |
| `OnAnsweredDetail` | `Action<ReasoningTreeAnsweredEventArgs>?` | `null` | 搜索完成时触发，传出包含答案、完整路径、束宽与分数的详情参数。 |
| `OnBeamWidthChanged` | `Action<int>?` | `null` | 当前生效束宽（`1..3`）发生变化时触发。 |
| `OnPlayingChanged` | `Action<bool>?` | `null` | `IsPlaying` 状态变化时触发。 |
| `OnReady` | `Action<ReasoningTree>?` | `null` | 挂载完成时触发并传出当前实例，便于命令式控制。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `ActiveBeamWidth` | `int` | `—` | 只读属性，当前实际生效的束宽（`1..3`）。 |
| `ActiveSeed` | `int` | `—` | 只读属性，当前正在使用的随机种子值。 |
| `ActiveTagNodeIndex` | `int` | `—` | 只读属性，当前正显示详情气泡的节点索引（无则为 `-1`）。 |
| `Answer` | `ReasoningThought?` | `—` | 只读属性，搜索找到的获胜思路（完成前为 `null`）。 |
| `CanStep` | `bool` | `—` | 只读属性，当前是否可通过 `StepForward()` 单步推进。 |
| `FocusedNodeIndex` | `int` | `—` | 只读属性，当前键盘聚焦的节点索引（无则为 `-1`）。 |
| `HoveredNodeIndex` | `int` | `—` | 只读属性，当前指针悬停的节点索引（无则为 `-1`）。 |
| `IsFinished` | `bool` | `—` | 只读属性，搜索是否已到达答案节点。 |
| `IsPlaying` | `bool` | `—` | 只读属性，当前是否正在播放。 |
| `StoryTime` | `double` | `—` | 只读属性，当前故事时钟秒数。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整动效：包含边线生长、分数条滚动、获胜流光与大纲弹簧下移。 |
| `Reduced` | `1` | 减弱动效：打开即呈完成态，切换束宽或单步原地瞬时更新。 |
| `Off` | `2` | 关闭动效：所有搜索状态与过渡立即生效。 |

### `ReasoningThought` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | 思路节点的可选唯一标识符。 |
| `Label` | `string` | `—` | 单行简短思路标签（建议控制在 20 个字符以内）。 |
| `Score` | `double?` | `null` | 显式分数（`0..0.99`），为 `null` 时按 `Seed` 确定性生成。 |
| `Detail` | `string?` | `null` | 显示在悬停气泡与无障碍标签中的完整思路说明。 |
| `Children` | `IReadOnlyList<ReasoningThought>?` | `null` | 下一深度的子候选思路集合（最多支持 3 层）。 |
| `Key` | `string?` | `null` | 稳定键名，使节点在修改 `Label` 文本后仍保持原种子分数。 |
| `Text` | `string?` | `null` | `Detail` 的别名属性，用于提供完整思路句子。 |

### `ReasoningTreeAnsweredEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Answer` | `ReasoningThought` | `—` | 本轮搜索最终选出的获胜思路节点。 |
| `Path` | `IReadOnlyList<ReasoningThought>` | `—` | 从第 1 层直达 `Answer` 的有序获胜路径。 |
| `BeamWidth` | `int` | `—` | 本轮搜索所使用的束宽（`1..3`）。 |
| `Score` | `double` | `—` | `Answer` 的实际生效分数（显式设置或基于种子生成）。 |

### `ReasoningTreeLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `QuestionColumn` | `string` | `"Question"` | 宽布局下根问题列的标题。 |
| `DepthColumn` | `Func<int, string>` | `—` | 深度列标题格式化函数，接收从 1 开始的深度值（`1..3`）。 |
| `KeptCount` | `Func<int, int, string>` | `—` | 剪枝后深度列副标题格式化函数 `(kept, candidates)`。 |
| `BestOf` | `Func<int, string>` | `—` | 末层选出答案后的副标题格式化函数 `(candidates)`。 |
| `Ready` | `string` | `"Ready"` | 搜索开始前的标题栏状态。 |
| `Reading` | `string` | `"Reading"` | 阅读根问题时的标题栏状态。 |
| `Proposing` | `Func<int, string>` | `—` | 正在提出候选思路时的状态格式化函数。 |
| `Proposed` | `Func<int, string>` | `—` | 候选提出后暂停时的状态格式化函数。 |
| `Scoring` | `Func<int, string>` | `—` | 正在为候选思路打分时的状态格式化函数。 |
| `Scored` | `Func<int, string>` | `—` | 打分完成后暂停时的状态格式化函数。 |
| `Keeping` | `Func<int, string>` | `—` | 正在剪枝保留最佳思路时的状态格式化函数。 |
| `KeptBest` | `Func<int, string>` | `—` | 剪枝完成后暂停时的状态格式化函数。 |
| `AnswerFound` | `string` | `"Answer found"` | 找到获胜路径后的标题栏状态文本。 |
| `NothingToSearch` | `string` | `—` | 传入空 `Thoughts` 列表时显示的状态提示。 |
| `PlaybackGroup` | `string` | `—` | 页脚播放按钮组的无障碍名称。 |
| `BeamWidth` | `string` | `"Beam width"` | 宽卡片下束宽分段控件前的标签。 |
| `BeamWidthShort` | `string` | `"Beam"` | 小于 `520px` 卡片上使用的简短束宽标签。 |
| `NotScored` | `string` | `—` | 尚未打分节点的无障碍命运标签。 |
| `FateScored` | `string` | `—` | 已打分但尚未剪枝节点的无障碍命运标签。 |
| `FateKept` | `string` | `—` | 剪枝后存活节点的无障碍命运标签。 |

### `ReasoningTreePlaybackLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Play` | `string` | `"Play"` | 播放按钮文本与提示。 |
| `Pause` | `string` | `"Pause"` | 暂停按钮文本与提示。 |
| `Replay` | `string` | `"Play again"` | 搜索完成后的重播按钮文本。 |
| `Step` | `string` | `"Next step"` | 单步推进按钮文本与提示。 |
| `Restart` | `string` | `"Restart"` | 重新开始按钮文本与提示。 |

## 相关组件

- [Agent loop](/arc/agent-loop)：展示智能体收集上下文、行动与验证循环的图解。
- [Mixture of experts](/arc/mixture-of-experts)：展示稀疏专家路由与容量限制的动态图解。
- [Speculative decoding](/arc/speculative-decoding)：草稿模型与目标模型并行验证的推测解码图解。
- [Prompt cache](/arc/prompt-cache)：展示共享前缀缓存命中与延迟节省的图解。
- [Timeline](/arc/timeline)：按时间顺序记录真实已完成步骤的时间线组件。
- [Vector search](/arc/vector-search)：展示向量近邻检索匹配过程的图解。

## 源码

- `src/AwA.Arc.Special.Visuals/Illustrations/ReasoningTree.cs`
- NuGet 包：`AwAUI.Arc.Special`
