---
title: "Model training"
summary: "神经网络从成批训练数据中学习的五步图解：信号前向传播，误差反向回传并强化有效连接，损失曲线随之下降，最后通过留出集验证准确率。"
---

<Demo name="ModelTraining" />

## 何时使用

`ModelTraining` 以自动循环的五个步骤（在 `Speed = 1` 下每轮约 `21.45s`）讲解神经网络如何学习。数据页从训练数据堆飞入绘制在 2.5D 透视底板上的输入层；信号前向流经各隐藏层更新类别概率；随后误差短线沿连线反向回传，逐步加粗有效连接、推进损失曲线并递增轮次计数；最后使用留出样本完成一次评估并对比目标准确率。图中的网络结构、损失值与分数仅作教学示意。

- **AI 产品落地页**：无需复杂公式即可一目了然地介绍模型训练、微调与评估流程。
- **机器学习文档与课程**：直观讲解批大小（batch）、前向/反向传播、学习率更新、轮次（epoch）以及留出集验证。
- **技术演讲与产品演示**：支持约 21 秒完整自循环播放、底部步骤栏任意跳转以及鼠标悬停慢放（`0.6×`）检视细节。

## 何时不用

- **实时展示训练作业指标**：请使用 [Training run](/arc/training-run) 或 [Line chart](/arc/line-chart) 绘制真实训练任务的损失与准确率曲线。
- **数据摄取与处理管线**：请使用 [Data flow](/arc/data-flow) 展示记录在 ETL 或流式管道中的流转。
- **避免被误读为真实基准评测**：需在周边文案中说明示例准确率和损失曲线仅用于教学演示。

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

不配置任何属性时，`ModelTraining` 默认演示一个训练 `12` 个轮次的 `3-4-4-2` 猫狗分类器（`12,800` 训练样本、`1,600` 留出样本、损失 `0.69 → 0.08`），最终以 `94.2%` 通过 `90%` 的评估目标。

```xml
@using AwA.Arc.Special

<ModelTraining InputCount="4"
               Samples="48000"
               HeldOutSamples="6000"
               BatchSize="64"
               Epochs="20"
               Accuracy="88.6"
               Target="92" />
```

在 C# 中可自定义 `ClassNames`、实测 `LossValues`、`Labels` 与 `OnIterationCompleted` 回调，例如模拟未达到目标的垃圾邮件分类器：

```csharp
using AwA.Arc.Special;

var training = new ModelTraining
{
    InputCount = 4,
    Samples = 48000,
    HeldOutSamples = 6000,
    BatchSize = 64,
    Epochs = 20,
    Accuracy = 88.6,
    Target = 92,
    ClassNames = ["Spam", "Inbox"],
    Labels = new ModelTrainingLabels { Unit = "emails" },
    LossValues = [1.12, 0.71, 0.52, 0.44, 0.4, 0.38, 0.37],
    OnIterationCompleted = e => Console.WriteLine($"Step {e.Iteration}: loss {e.Loss:0.00}"),
};
```

### 五个步骤

| 步骤 | 发生的过程 |
| --- | --- |
| `Batch` | 一张批次数据页从训练数据堆飞入输入层，并点亮输入神经元。 |
| `Forward` | 信号沿连线前向穿过隐藏层至输出层，实时更新两类预测概率。 |
| `Backward` | 误差短线沿连线反向回传，经过的有用连接逐渐加粗，损失点沿曲线下移。 |
| `Epochs` | 后续批次持续流过多个轮次，重要权重凸显强调色，其余保持浅淡。 |
| `Evaluate` | 留出数据仅运行一遍前向推理，得分向上计数并落定为 `Passed` 或 `Below target`。 |

### 交互控制与命令式接口

- **步骤栏与默认帧**：支持播放/暂停或直接跳至五个步骤中的任意一步（`GoToStep(int)`）。播放中跳转会从该步继续，暂停时则停在该步的静止画面。设置 `DefaultStep`（`0..4`）可在播放前停在指定步骤，默认 `-1` 则在开始前展示已完成评估的模型画面。
- **悬停慢放检视**：将鼠标悬停在数据堆或任意网络层（`ModelTrainingRegion`）上时，会弹出详情标签并经临界阻尼弹簧平滑减速至 `0.6×`（`HoverRate`）。
- **命令式方法**：通过 `OnReady` 获取实例后，可调用 `Play()`、`Pause()`、`TogglePlay()`、`Restart()`、`StepForward()`、`GoToStep(int)`、`SeekStoryTime(double)` 与 `SetHoveredRegion(ModelTrainingRegion)`。

### 组合属性与设计令牌

所有 AwA.Arc 控件均支持标准的 AwAUI 组合挂钩：`Class` 合并根节点工具类，`Style` 追加内联样式，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

组件引用的设计令牌包括：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

## 响应式行为

- **宽布局（`≥ 720px`，`WideWidth`）**：损失曲线图表与评估读数以 `232px` 宽度立于 2.5D 网络图右侧。
- **堆叠布局（`< 720px`）**：损失曲线与读数移至网络图下方。
- **紧凑步骤栏（`< 600px`，`CompactWidth`）**：步骤栏仅显示步骤编号（`1..5`），下方说明文字自动以当前步骤名开头。
- **超窄布局（`< 480px`，`ModelTrainingNetwork.NarrowWidth`）**：训练数据堆与留出数据堆并排移至网络上方，输出类别概率垂直堆叠在类名下方。固定宽度容器可传入 `WidthHint` 避免首帧布局跳变。

## 动效

- 基于 AwAUI 的 `UIClock` 驱动并在单一 `DrawingSurface` 上完成渲染，零 DOM 重建。
- 在 `Speed = 1` 下每轮约 `21.45s` 并无缝循环（每轮开头 `0.8s` 将训练后的权重平滑重置回初始状态）。
- 在 **Reduced** 或 **Off** 动效下（受 `ArcThemeManager.MotionLevel` 或 `MotionLevelOverride` 控制），播放按钮自动隐藏，组件直接停在已完成评估的静止画面；点击任意步骤可即时切换至该步骤的静态帧。

## 无障碍与键盘

- 根节点使用以 `Title` 命名的 `role="group"`，图示区域使用 `role="img"` 并自动拼接包含类别、样本量、轮次与目标准确率的完整描述（可通过 `Description` 覆盖）。
- 步骤栏将每个按钮标记为 `"Step N of 5: <Name>"`，并在用户手动单步或切换步骤时通过礼貌型实时区域朗读说明。
- 评估状态除颜色外还始终配以明确数值和文字徽标（`Pending`、`Scoring`、`Passed`、`Below target`）。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在播放/暂停按钮与五个步骤按钮之间移动焦点 |
| `Enter` / `Space` | 切换播放/暂停或跳转至当前聚焦的步骤 |

## API 参考

`ModelTraining` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | 覆盖信号点、误差短线、习得连接、损失曲线与当前步骤的强调色。 |
| `Accuracy` | `double` | `94.2` | 在留出数据上取得的评估准确率（百分比）。 |
| `AreControlsVisible` | `bool` | `true` | 是否显示底部的步骤栏与播放/暂停按钮。 |
| `AutoPlay` | `bool` | `true` | Full 动效下挂载后是否自动开始播放。 |
| `BatchSize` | `int` | `32` | 每批样本数量，用于步骤文案与数据堆详情提示。 |
| `DefaultStep` | `int` | `-1` | 播放前默认展示的步骤（`0..4`）；`-1` 表示先展示已评估的完成态并从头播放。 |
| `Description` | `string?` | `null` | 自定义无障碍图示描述；为 `null` 时根据类别与指标自动生成。 |
| `Epochs` | `int` | `12` | 训练轮次总数（`1..9999`）。 |
| `HeldOutSamples` | `int` | `1600` | 留出验证集样本数量。 |
| `InputCount` | `int` | `3` | 输入层神经元数量（`2..5`）。 |
| `IsCaptionVisible` | `bool` | `true` | 是否显示步骤栏下方的解释说明句。 |
| `Labels` | `ModelTrainingLabels` | `ModelTrainingLabels` | 步骤名、网络层、样本单位与评估状态的本地化文本集合。 |
| `LearningRate` | `double` | `0.05` | 学习率（`0.0001..1`），决定每次权重更新的步幅。 |
| `LossFrom` | `double` | `0.69` | 参数化损失曲线的起始损失值。 |
| `LossTo` | `double` | `0.08` | 参数化损失曲线的终点损失值。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 按实例覆盖主题动效等级（如 `ArcMotionLevel.Reduced`）。 |
| `Samples` | `int` | `12800` | 训练集数据堆的样本数量。 |
| `Speed` | `double` | `1` | 故事时钟播放倍速（设为 `0` 时保持静止）。 |
| `StepCount` | `int` | `6` | 演示展示的训练批次数（`2..20`）。 |
| `Target` | `double` | `90` | 评估通过所需的目标准确率百分比。 |
| `TargetAccuracy` | `double` | `0.9` | 兼容旧版的目标准确率（`0..1` 小数或 `0..100` 百分比），显式设置时覆盖 `Target`。 |
| `Title` | `string` | `"Model training"` | 卡片标题与无障碍分组名称。 |
| `WidthHint` | `float?` | `null` | 可选的初始宽度提示（如 `440`），用于避免首帧堆叠/紧凑布局跳变。 |
| `ClassNames` | `IReadOnlyList<string>?` | `null` | 输出层旁展示的两个分类名称列表（默认 `Cat` 与 `Dog`）。 |
| `HiddenUnits` | `IReadOnlyList<int>?` | `null` | 两个隐藏层的单元数量（每层 `2..6`，默认 `[4, 4]`）。 |
| `LossValues` | `IReadOnlyList<double>?` | `null` | 自定义损失曲线数值序列（至少 2 个）；为 `null` 时按 `LossFrom` 至 `LossTo` 绘制平滑曲线。 |
| `OnFinished` | `Action?` | `null` | 每次完整训练循环结束时触发。 |
| `OnIterationCompleted` | `Action<ModelTrainingIterationEventArgs>?` | `null` | 每次训练步权重更新完成时触发，传入步数与当前损失。 |
| `OnPhaseChanged` | `Action<ModelTrainingPhase, int>?` | `null` | 活跃的 `ModelTrainingPhase` 或轮次变化时触发。 |
| `OnReady` | `Action<ModelTraining>?` | `null` | 挂载完成时触发并传出组件实例，便于命令式驱动。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 附加到组件根节点的额外内联样式声明。 |
| `CaptionText` | `string` | `—` | 只读属性，当前 `CurrentStep` 对应的说明文字。 |
| `CurrentLoss` | `double` | `—` | 只读属性，当前沿曲线位置的损失数值。 |
| `CurrentStep` | `int` | `—` | 只读属性，当前活跃步骤索引（`0..4`）。 |
| `HoveredRegion` | `ModelTrainingRegion` | `—` | 只读属性，当前鼠标悬停的图示区域。 |
| `IsFinished` | `bool` | `—` | 只读属性，当前循环是否已到达评估完成阶段。 |
| `IsPlaying` | `bool` | `—` | 只读属性，当前是否正在播放。 |
| `Iteration` | `int` | `—` | 只读属性，从 `1` 开始的当前训练步索引。 |
| `LastAnnouncement` | `string` | `—` | 只读属性，最近一次无障碍实时区域播报文本。 |
| `LayerSizes` | `int[]` | `—` | 只读属性，各层神经元数量数组 `[InputCount, Hidden1, Hidden2, 2]`。 |
| `PaceRate` | `double` | `—` | 只读属性，计入悬停减速后的实际播放速率。 |
| `Phase` | `ModelTrainingPhase` | `—` | 只读属性，当前细粒度训练阶段。 |
| `RenderTime` | `double` | `—` | 只读属性，实际绘制所用的故事时间（播放前受 `DefaultStep` 影响）。 |
| `StoryTime` | `double` | `—` | 只读属性，当前故事时钟秒数。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整动效：包含批次飞页、前/反向信号脉冲与悬停弹簧减速。 |
| `Reduced` | `1` | 减弱动效：打开即停在已完成评估静止帧，步骤跳转原地生效。 |
| `Off` | `2` | 关闭动效：所有步骤切换与读数变化瞬时完成。 |

### `ModelTrainingIterationEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Iteration` | `int` | `—` | 完成权重更新的训练步序号（从 `1` 开始）。 |
| `Loss` | `double` | `—` | 该次更新结束后记录的损失值。 |

### `ModelTrainingLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Steps` | `string[]` | `—` | 五个步骤的名称数组（依次为批处理、前向、反向、轮次、评估）。 |
| `StepsName` | `string` | `—` | 底部步骤栏的无障碍分组名称。 |
| `StepName` | `Func<int, int, string, string>` | `—` | 步骤按钮无障碍名称格式化函数 `(stepOneBased, totalSteps, name)`。 |
| `TrainingSet` | `string` | `"Training data"` | 训练集数据堆标题。 |
| `HeldOutSet` | `string` | `"Held-out data"` | 留出验证集数据堆标题。 |
| `Unit` | `string` | `"photos"` | 跟在样本数量后的单位名词（如 `"12,800 photos"`、`"48,000 emails"`）。 |
| `SampleCount` | `Func<int, string, string>` | `—` | 拼接 `(count, Unit)` 的数据堆样本量格式化函数。 |
| `Input` | `string` | `"Input"` | 输入层标签。 |
| `Hidden` | `string` | `"Hidden"` | 隐藏层标签。 |
| `Output` | `string` | `"Output"` | 输出层标签。 |
| `LossCurve` | `string` | `"Loss"` | 损失曲线图表标题。 |
| `Epoch` | `string` | `"Epoch"` | 轮次读数标题。 |
| `NoBatch` | `string` | `—` | 首个批次尚未度量前在损失下方显示的提示文本。 |
| `StartedAt` | `Func<double, string>` | `—` | 展示初始损失值的副标题格式化函数。 |
| `EpochOf` | `Func<int, string>` | `—` | 展示总轮次数的副标题格式化函数。 |
| `Validation` | `Func<double, string>` | `—` | 损失图上留出集验证点标签格式化函数。 |
| `Evaluation` | `string` | `"Evaluation"` | 留出集评估指标行标题。 |
| `TargetReadout` | `Func<double, string>` | `—` | 展示目标准确率阈值的副标题格式化函数。 |
| `Pending` | `string` | `"Pending"` | 评估开始前的状态徽标文本。 |
| `Scoring` | `string` | `"Scoring"` | 正在对留出集评分时的状态徽标文本。 |

### `ModelTrainingPhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Ready` | `0` | 尚未开始播放前的初始静止阶段。 |
| `Batch` | `1` | 一个批次的数据页离开训练集落入输入层。 |
| `Forward` | `2` | 信号前向穿过各网络层并更新分类预测概率。 |
| `Loss` | `3` | 将预测结果与真实标签对比并计算当前损失。 |
| `Backward` | `4` | 误差反向回传，逐步加强沿途经过的有效连接。 |
| `Update` | `5` | 权重向收敛方向更新一步，损失点沿曲线推进。 |
| `Done` | `6` | 本轮完整训练与评估流程结束。 |
| `Epochs` | `7` | 多个轮次中批次连续流过，损失沿曲线持续下降。 |
| `Evaluate` | `8` | 留出样本运行一遍推理并与 `Target` 比较得分。 |
| `BatchInput` | `1` | `Batch` 的向后兼容别名。 |
| `ForwardPass` | `2` | `Forward` 的向后兼容别名。 |
| `ComputeLoss` | `3` | `Loss` 的向后兼容别名。 |
| `Backprop` | `4` | `Backward` 的向后兼容别名。 |

### `ModelTrainingRegion` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 当前未悬停任何区域。 |
| `TrainingSet` | `1` | 左侧训练集数据堆区域。 |
| `HeldOutSet` | `2` | 留出验证集数据堆区域。 |
| `Layer0` | `3` | 输入层底板（`InputCount` 个单元）。 |
| `Layer1` | `4` | 第一隐藏层底板。 |
| `Layer2` | `5` | 第二隐藏层底板。 |
| `Layer3` | `6` | 输出层底板（两个类别单元）。 |
| `Layer4` | `7` | 为扩展网络结构预留的附加层区域。 |

## 相关组件

- [Training run](/arc/training-run)：展示真实微调任务的实时指标与检查点进度面板。
- [Line chart](/arc/line-chart)：绘制实测训练与验证损失曲线的折线图组件。
- [Data flow](/arc/data-flow)：展示记录流经处理管线各阶段的流向图。
- [Mixture of experts](/arc/mixture-of-experts)：展示单次前向计算内部稀疏专家路由的图解。

## 源码

- `src/AwA.Arc.Special.Visuals/Illustrations/ModelTraining.cs`
- NuGet 包：`AwAUI.Arc.Special`
