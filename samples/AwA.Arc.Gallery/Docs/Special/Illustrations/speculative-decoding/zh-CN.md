---
title: "Speculative decoding"
summary: "小型草稿模型先行猜测多个 token，大型目标模型在单次并行前向计算中逐一核验，保留命中的前缀并纠正首个错误。"
---

<Demo name="SpeculativeDecoding" />

## 何时使用

`SpeculativeDecoding` 解释为何将轻量的草稿模型与大型目标模型协同搭配能够显著加速自回归文本生成。每一轮中，草稿通道先以虚线幽灵标签块一次提出 `DraftLength`（`2..8`）个候选 token；随后目标通道在单次前向计算（默认 `PassDuration = 640ms`）内扫过所有单元格，为命中的猜测打上对勾、划掉首个猜错的 token 并替换为目标模型自己的输出（若全部命中则额外追加一个奖励 token），最后将保留的 token 经临界阻尼弹簧飞入答案行。底部读数实时统计 `Speedup` 加速比、草稿接受率与每次前向计算的产出 token 数。除通过 `Rounds` 回放真实服务端录制数据外，其余耗时与命中数均作教学示意。

- **模型推理与延迟优化产品页**：用直观动画解释“响应最高提速 `2.6×`”的底层原因——昂贵的目标模型每次前向计算可以同时敲定多个 token，而不只是 1 个。
- **回放真实服务器推理日志**：传入真实录制的 `Rounds`（如 `SpeculativeDecodingSamples.CodeCompletion` 或线上采集轮次），在聚合指标旁展示单次请求的真实接受率与单步产出。
- **讲解草稿长度（K）的权衡**：拖动 `2..8` 滑块，让读者体会更长的草稿在命中时产出更高，但首个失误之后的所有候选都会作废，因此接受率反而下降（内置示例中 `DraftLength = 4` 取得最高 `2.6×` 加速比）。
- **与传统逐词解码赛跑对比**：开启 `IsComparing` 在同一时钟上并行运行仅使用目标模型的基线行（每次前向仅写 1 个 token），让速度差距一目了然。

## 何时不用

- **向用户流式展示真实对话回复**：实时文本流请使用 [Chat thread](/arc/chat-thread) 或 [Markdown](/arc/markdown)。
- **展示单位置候选词概率分布**：`SpeculativeDecoding` 聚焦二元草稿核验与跳过代价，不展示 top-k 概率分布。
- **在多个模型间调度路由请求**：请求级模型选择请使用 [Select](/arc/select) 或 [Model picker](/arc/model-picker)，模型层内稀疏路由请使用 [Mixture of experts](/arc/mixture-of-experts)。
- **监控线上真实吞吐与延迟曲线**：请使用 [Line chart](/arc/line-chart) 绘制实测延迟或吞吐量指标。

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

未配置 `Tokens` 或 `Rounds` 时，`SpeculativeDecoding` 默认以 `DraftLength = 4`、`Seed = 25` 播放内置的 22-token 维护通知示例，共耗时 `6` 次目标前向计算（`24` 个草稿命中 `16` 个，最终实现 `2.6×` 加速）。

```xml
@using AwA.Arc.Special

<SpeculativeDecoding Title="Refund reply"
                     DraftLength="5"
                     IsComparing="true"
                     DraftLabel="Lark 1B"
                     DraftDetail="1B, fast"
                     TargetLabel="Orca 70B"
                     TargetDetail="70B" />
```

在 C# 中传入自定义 `Tokens`（`DecodeToken` 保留分词前导空格并可配置 `Ease` 与 `Miss`），或传入录制的 `Rounds` 并监听 `OnRunCompleted` 获取完整 `DecodeStats`：

```csharp
using AwA.Arc.Special;

var decoder = new SpeculativeDecoding
{
    Title = "Refund reply",
    DraftLength = 5,
    IsComparing = true,
    DraftLabel = "Lark 1B",
    DraftDetail = "1B, fast",
    TargetLabel = "Orca 70B",
    TargetDetail = "70B",
    Tokens =
    [
        new("Your", 0.97),
        new(" refund", 0.7, " order"),
        new(" of", 0.95),
        new(" $", 0.9),
        new("48", 0.1, "40"),
        new(".", 0.95),
        new("20", 0.2, "00"),
        new(" was", 0.95),
        new(" approved", 0.8, " sent"),
        new(" and", 0.9),
        new(" should", 0.75, " will"),
        new(" reach", 0.8, " show"),
        new(" your", 0.95),
        new(" card", 0.6, " account"),
        new(" within", 0.85, " in"),
        new(" 5", 0.3, " 3"),
        new(" business", 0.9),
        new(" days", 0.97),
        new(".", 0.99),
    ],
    OnRunCompleted = stats => Console.WriteLine($"{stats.Speedup:0.0}× faster in {stats.Passes} passes ({stats.Acceptance:P0} accepted)"),
};
```

### 结构与核验计算

1. **标题栏**：展示 `Title`、当前步骤状态行（窄卡片上预留两行防止通道跳动）、播放/暂停与重启按钮（`AreControlsVisible`），以及 `Error` 状态下配置了 `OnRetryRequested` 时出现的重试按钮。
2. **草稿与目标通道**：草稿通道按每 `64ms`（默认 `640ms` `PassDuration`）提出 `k` 个虚线幽灵芯片；目标扫描在 `0.4` 次前向时间（`256ms`）内划过全部单元格——命中打勾、首个错误划掉并替换为目标 token、其后猜测淡出，若全部命中则新增 `+` 奖励单元格。
3. **输出行与仅目标基线行**：整句位置预先排定以避免行重排，草稿命中的词加草稿色下划线，目标写入的词加目标色下划线；开启 `IsComparing` 后，仅目标基线行在同一时钟上按每次前向 `1` 个 token 同步赛跑。
4. **交互控件与统计指标**：包含 `DraftLength` 滑块（`2..8`，传入非空 `Rounds` 时自动隐藏）、`Compare` 对比开关以及滚动更新的 `Speedup`、接受率与单次前向 token 数读数。

统计公式如下（实时结算 `Stats` 或全量预估 `PlannedStats`）：

- **加速比（`Speedup`）**：`Tokens / (Passes + DraftCost * Drafted)`（计入草稿推理开销，默认 `DraftCost = 0.1`）。
- **接受率（`Acceptance`）**：`Accepted / Drafted`（百分比）。
- **单步产出（`TokensPerPass`）**：`Tokens / Passes`（仅用目标模型恒为 `1.0`）。

### 加载态、错误态与命令式控制

将 `Status` 设为 `SpeculativeDecodingStatus.Loading` 会使通道变暗并展示带微光动画的加载状态；设为 `SpeculativeDecodingStatus.Error` 并配合 `ErrorText` 与 `OnRetryRequested` 可展示错误提示与重试按钮。通过 `OnReady` 获取组件实例后，可调用 `Play()`、`Pause()`、`TogglePlay()`、`Step()`、`Restart()`、`SetDraftLength(int, bool)`、`SetComparing(bool)` 或 `SeekStoryTime(double, bool)`。

### 组合属性与设计令牌

所有 AwA.Arc 控件均支持标准的 AwAUI 组合挂钩：`Class` 合并根节点工具类，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

组件引用的设计令牌包括：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

## 响应式行为

`SpeculativeDecoding` 根据自身卡片宽度自适应布局（在窄预览容器内建议预设 `CardWidthHint`）：

- **宽布局（`≥ 560px`，`NarrowWidth`）**：通道名称与各行平行对齐，草稿长度滑块上限 `320px` 并与对比开关同排展示。
- **窄布局（`< 560px`）**：收紧内边距，通道名折叠为列上方的图例，输出行标题置于文本上方且前向次数右对齐，超出宽度的草稿列以平滑弹簧换至第二行，滑块占满全宽并堆叠在对比开关上方。

## 动效

- 基于 `UIClock` 在单一 `DrawingSurface` 上绘制，零 DOM 重建：幽灵芯片左移 `4px` 淡入并带文字微光，目标扫描线平滑扫过单元格，命中的 token 以 `20ms` 错峰沿临界阻尼弹簧飞入答案行，指标数字逐位滚动。
- 遵循 `ArcThemeManager.MotionLevel` 与 `MotionLevelOverride`。在 **Reduced** 或 **Off** 模式下，卡片停在 `Ready` 态等待用户点击播放；播放后芯片原地显现无微光与滑动，扫描按整格步进，答案 token 原地淡入而非飞入。

## 无障碍与键盘

- 卡片根节点使用以 `Title` 命名的分组；隐藏无障碍文本在每轮结束后摘要播报草稿提案、命中数量及目标替换词，并将输出行作为完整自然句朗读而非零散词元。
- 统计指标提供可读语音值（如 `"Speedup: 2.6 times"`、`"Drafts accepted: 67 percent"`），判定结果同时结合颜色、对勾、删除线叉号与淡出状态。
- 礼貌型实时区域仅播报播放、暂停、重启、切换对比、新草稿长度预期及最终结束统计，不在每一轮中间频繁打断朗读。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在播放/暂停、重新开始、重试（若可见）、草稿长度滑块与对比开关间移动焦点 |
| `Enter` / `Space` | 激活播放/暂停、重新开始、重试按钮或切换对比开关 |
| `ArrowLeft` / `ArrowDown`、`ArrowRight` / `ArrowUp` | 在滑块上按 `1` 增减 `DraftLength`（`2..8`）并自动重放 |
| `Home` / `End` | 在滑块上直接跳至 `MinDraftLength`（`2`）或 `MaxDraftLength`（`8`） |

## API 参考

`SpeculativeDecoding` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | 是否显示标题栏中的播放与重启图标按钮。 |
| `AutoPlay` | `bool` | `true` | Full 动效下挂载后是否自动播放（Reduced/Off 下等待手动点击）。 |
| `CardWidthHint` | `float?` | `null` | 可选的初始宽度提示（如 `380`），避免首帧窄布局断点跳变。 |
| `DraftCost` | `double` | `0.1` | 单个草稿 token 相对于一次目标前向计算的模拟成本比例（`0..1`）。 |
| `DraftDetail` | `string?` | `"Small, fast"` | 显示在 `DraftLabel` 下方的草稿模型副标题。 |
| `DraftLabel` | `string?` | `"Draft model"` | 草稿模型通道名称。 |
| `DraftLength` | `int` | `4` | 草稿模型每轮提出的候选 token 数量（`2..8`）。 |
| `ErrorText` | `string?` | `null` | `Status` 为 `Error` 时显示的自定义错误提示文本。 |
| `IsComparing` | `bool` | `false` | 是否在同一时钟上显示并运行仅目标模型的基线对比行。 |
| `Labels` | `SpeculativeDecodingLabels` | `SpeculativeDecodingLabels` | 状态文本、通道名与摘要句子的本地化格式化集合。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 按实例覆盖主题动效等级（如 `ArcMotionLevel.Reduced`）。 |
| `PassDuration` | `TimeSpan` | `640 ms` | `Speed = 1` 时单次目标前向计算的屏幕时长（限制在 `50 ms..10 s`）。 |
| `Seed` | `int` | `25` | 决定模拟猜测命中序列的确定性随机种子。 |
| `Speed` | `double` | `1` | 播放速度倍率（`0..4`）。 |
| `Status` | `SpeculativeDecodingStatus` | `Ready` | 卡片状态（`Ready`、`Loading` 或 `Error`）。 |
| `TargetDetail` | `string?` | `"Large"` | 显示在 `TargetLabel` 下方的目标模型副标题。 |
| `TargetLabel` | `string?` | `"Target model"` | 目标验证模型通道名称。 |
| `Title` | `string` | `"Speculative decoding"` | 卡片标题栏文本与无障碍分组名称。 |
| `Rounds` | `IReadOnlyList<DecodeRound>?` | `null` | 传入服务端录制的验证轮次以替代模拟；非空时自动隐藏草稿长度滑块。 |
| `Tokens` | `IReadOnlyList<DecodeToken>?` | `null` | 用于模拟运行的自定义目标答案 token 序列；`null` 使用内置 22-token 示例。 |
| `OnComparingChanged` | `Action<bool>?` | `null` | 通过界面或 `SetComparing()` 切换 `IsComparing` 时触发。 |
| `OnCompleted` | `Action<int, int, double>?` | `null` | 兼容旧版的完成回调，参数为 `(tokens, passes, speedup)`。 |
| `OnDraftLengthChanged` | `Action<int>?` | `null` | 通过滑块或 `SetDraftLength()` 更改 `DraftLength` 时触发。 |
| `OnReady` | `Action<SpeculativeDecoding>?` | `null` | 挂载完成时触发并传出当前实例，便于命令式控制。 |
| `OnRetryRequested` | `Action?` | `null` | 用户在 `Error` 态点击重试按钮时触发（绑定后即显示重试按钮）。 |
| `OnRunCompleted` | `Action<DecodeStats>?` | `null` | 推测解码行完成时触发，传出完整的 `DecodeStats` 统计对象。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `EffectiveDraftLength` | `int` | `—` | 只读属性，当前实际生效的草稿长度。 |
| `EffectiveIsComparing` | `bool` | `—` | 只读属性，当前是否开启仅目标模型基线对比。 |
| `IsFinished` | `bool` | `—` | 只读属性，推测解码行是否已运行结束。 |
| `IsNarrow` | `bool` | `—` | 只读属性，当前卡片宽度是否处于 `< 560px` 的窄布局模式。 |
| `IsPlaying` | `bool` | `—` | 只读属性，当前是否正在播放。 |
| `IsReplay` | `bool` | `—` | 只读属性，当前是否正在回放录制的 `Rounds`。 |
| `LastAnnouncement` | `string` | `—` | 只读属性，最近一次无障碍实时播报文本。 |
| `PlannedStats` | `DecodeStats?` | `—` | 只读属性，当前整套运行计划的预计算汇总 `DecodeStats`。 |
| `Stats` | `DecodeStats?` | `—` | 只读属性，截至目前已结算各轮的累计 `DecodeStats`。 |
| `StatusText` | `string` | `—` | 只读属性，当前标题栏显示的状态文本。 |
| `StoryTime` | `double` | `—` | 只读属性，当前故事时钟秒数。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整动效：包含弹簧飞入、微光幽灵标签、连续扫描与数字滚动。 |
| `Reduced` | `1` | 减弱动效：等待手动播放；按整格推进扫描并原地淡入 token。 |
| `Off` | `2` | 关闭动效：所有 token 落位与统计指标更新瞬时完成。 |

### `DecodeRound` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Drafts` | `List<string>` | `—` | 本轮草稿模型按顺序提出的候选 token 文本列表（含前导空格）。 |
| `Accepted` | `int` | `—` | 目标模型从开头起连续接受的草稿数量（以草稿数为上限）。 |
| `TargetToken` | `string` | `—` | 目标模型亲自写出的 token（对首个拒绝项的纠正或全对后的奖励词）。 |

### `DecodeStats` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Passes` | `int` | `—` | 目标模型验证前向计算次数（每轮一次）。 |
| `Drafted` | `int` | `—` | 草稿模型提出的候选 token 总数。 |
| `Accepted` | `int` | `—` | 被目标模型接受的草稿 token 总数。 |
| `Tokens` | `int` | `—` | 最终写入答案行的 token 总数。 |
| `Acceptance` | `double` | `—` | 草稿接受比例 `Accepted / Drafted`（`0..1`）。 |
| `TokensPerPass` | `double` | `—` | 平均每次目标前向计算产出的答案 token 数。 |
| `Speedup` | `double` | `—` | 计入 `DraftCost` 后相对仅用目标模型的总体加速倍数。 |

### `DecodeToken` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 包含前导空格的目标 token 文本（标点符号通常无前导空格）。 |
| `Ease` | `double?` | `null` | 草稿模型猜中该 token 的概率（`0..1`），为 `null` 时取 `0.9`。 |
| `Miss` | `string?` | `null` | 草稿猜错时展示的合理错误替代词（为 `null` 时显示省略号）。 |
| `WrongGuess` | `string?` | `null` | `Miss` 的向后兼容别名属性。 |

### `SpeculativeDecodingLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Ready` | `Func<int, string>` | `—` | 开始前状态格式化函数，参数为当前草稿长度。 |
| `Drafting` | `Func<int, string>` | `—` | 草稿模型生成候选时的状态格式化函数（本轮草稿数）。 |
| `Verifying` | `Func<int, string>` | `—` | 目标模型并行核验时的状态格式化函数（本轮草稿数）。 |
| `LastToken` | `string` | `—` | 仅剩最后一个 token 由目标直接写出时的状态文本。 |
| `Kept` | `Func<int, int, string>` | `—` | 部分接受后的状态格式化函数 `(kept, drafted)`。 |
| `FirstMissed` | `string` | `—` | 本轮首个草稿即被拒绝时的状态文本。 |
| `AllKept` | `Func<int, string>` | `—` | 本轮全部草稿均被接受时的状态格式化函数。 |
| `Done` | `Func<int, string>` | `—` | 运行结束时的状态格式化函数（总目标前向次数）。 |
| `SpeculationDone` | `Func<int, string>` | `—` | 推测行完成但仅目标基线仍在赛跑时的状态格式化函数。 |
| `CompareDone` | `Func<int, int, string>` | `—` | 对比两条线均完成时的状态格式化函数 `(specPasses, targetPasses)`。 |
| `Loading` | `string` | `"Loading"` | `Status` 为 `Loading` 时显示的状态文本。 |
| `Error` | `string` | `—` | `ErrorText` 为空时显示的默认错误状态文本。 |
| `Retry` | `string` | `"Retry"` | `Error` 状态下重试按钮的文本。 |
| `Output` | `string` | `"Output"` | 未开启对比时答案行的名称。 |
| `Speculative` | `string` | `"Speculative"` | 开启对比时推测解码答案行的名称。 |
| `TargetOnly` | `string` | `"Target only"` | 开启对比时仅目标基线行的名称。 |
| `PassCount` | `Func<int, string>` | `—` | 每行名称下方前向次数读数的格式化函数。 |
| `DraftSummary` | `Func<int, int, string>` | `—` | 结束时通道摘要第一行格式化函数 `(drafted, accepted)`。 |
| `PassSummary` | `Func<int, int, string>` | `—` | 结束时通道摘要第二行格式化函数 `(passes, tokens)`。 |
| `Speedup` | `string` | `"Speedup"` | 加速比统计项标签文本。 |

### `SpeculativeDecodingStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Ready` | `0` | 正常就绪状态，可进行模拟或回放。 |
| `Loading` | `1` | 加载中状态，通道变暗并展示带微光的加载提示。 |
| `Error` | `2` | 错误状态，显示 `ErrorText` 并在绑定 `OnRetryRequested` 时提供重试按钮。 |
| `Running` | `3` | 向后兼容别名，行为等同于 `Ready`。 |
| `Completed` | `4` | 向后兼容别名，行为等同于 `Ready`。 |

## 相关组件

- [Mixture of experts](/arc/mixture-of-experts)：展示单次前向计算内部稀疏专家路由的图解。
- [Prompt cache](/arc/prompt-cache)：展示共享前缀缓存命中与首字延迟节省的图解。
- [Agent loop](/arc/agent-loop)：智能体收集上下文、行动与验证的循环图解。
- [Reasoning tree](/arc/reasoning-tree)：树状候选思路打分、剪枝与路径搜索图解。
- [Line chart](/arc/line-chart)：绘制服务端实测延迟与吞吐量变化的折线图组件。

## 源码

- `src/AwA.Arc.Special.Visuals/Illustrations/SpeculativeDecoding.cs`
- NuGet 包：`AwAUI.Arc.Special`
