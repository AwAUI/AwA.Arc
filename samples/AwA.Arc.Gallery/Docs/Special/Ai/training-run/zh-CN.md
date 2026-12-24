---
title: "训练任务"
summary: "实时微调训练监控卡片：在固定步数轴兼轮次进度条上绘制训练与验证损失曲线，配备滚动 KPI 数字轮、事件日志、暂停取消与部署流程。"
---

<Demo name="Live fine-tuning dashboard" />

## 何时使用

`TrainingRun` 在一张卡片中实时监控单个模型微调、RLHF 或向量化训练任务。双曲线损失图沿着覆盖全程的固定 `TotalSteps` 横轴（同时作为分段轮次进度条）实时绘制，训练期间坐标轴永不跳动。图表下方配有滚动等宽 KPI 数字格（`Step`、`Learning rate`、`Elapsed`、`ETA`）、最新 3 条事件日志、生命周期操作按钮（**Pause**、**Resume**、防误触二次确认 **Cancel**、**Retry from checkpoint**、**Run again**），并在完成后解锁异步 **Deploy** 部署流程。

- **AI 平台训练与微调详情页**：让算法工程师实时观察 Loss 收敛趋势、逐点检视样本数值、暂停/恢复作业并一键部署产物。
- **评测或知识蒸馏任务**：持续汇报训练/验证损失曲线、检查点保存与最终指标摘要。
- **客户自定义模型引导流程**：引导用户从硬件排队、三轮训练完成一直走到复制线上推理端点。

## 何时不用

- **无任务生命周期的通用多序列图表**：请使用 [Line chart](/arc/line-chart)。
- **由离散步骤组成的短周期智能体任务**：请使用 [Agent status](/arc/agent-status)。
- **多任务总览列表**：请先用 [Table](/arc/table) 展示紧凑任务行，点击某行后再打开 `TrainingRun`。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与运维类控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

当 `Status` 为 `null` 且未显式关闭 `Simulation` 时，`TrainingRun` 会播放内置 2,400 步、3 个 epoch 的 `TrainingRunSimulation`（设置 `Scenario="TrainingRunScenario.Oom"` 可预览显存溢出回滚恢复流程）：

```xml
@using AwA.Arc.Special.Ai

<TrainingRun
    JobName="support-v4"
    BaseModel="llama-3.3-8b"
    DatasetName="your-org/support-tickets"
    TotalSteps="2400"
    Epochs="3"
    Scenario="TrainingRunScenario.Healthy"
    AutoPlay="true" />
```

### C# 代码流式接入

配置 `TotalSteps`、`Epochs` 与 `Status` 后，通过 `Apply(TrainingRunProgress)` 或 `FollowAsync(IAsyncEnumerable<TrainingRunProgress>, CancellationToken)` 持续推送进度即可。无需额外节流——保留式图表与滚动 KPI 数字会在 60 fps 下平滑缓动且零逐帧 DOM 重建：

```csharp
using AwA.Arc.Special.Ai;

var run = new TrainingRun
{
    JobName = job.Name,
    Model = new TrainingRunModel("Llama 3.3 70B", ArcIcons.Sparkles),
    Details = ["LoRA r16", "8× H200"],
    Dataset = new TrainingRunDataset("org/support-tickets-48k", 48210),
    TotalSteps = job.TotalSteps,
    Epochs = job.Epochs,
    Status = TrainingRunStatus.Running,
    OnPauseRequested = () => jobApi.PauseAsync(job.Id),
    OnResumeRequested = () => jobApi.ResumeAsync(job.Id),
    OnCancelRequested = () => jobApi.CancelAsync(job.Id),
    OnRetryRequested = () => jobApi.RetryFromCheckpointAsync(job.Id),
    DeployHandler = async ct =>
    {
        var deployment = await jobApi.DeployAsync(job.Id, ct);
        return deployment.Endpoint;
    },
};

// 在 UI 线程上直接消费更新流，无需手动节流：
await run.FollowAsync(jobApi.WatchProgressAsync(job.Id, cancellationToken), cancellationToken);
```

## 示例

### 交互式 OOM 恢复、图表检视与部署

在模拟的 2,400 步生命周期中跳转，体验第 940 步 GPU 显存溢出（OOM）失败、点击 **Retry from checkpoint** 回滚至第 800 步继续训练、两步确认 **Confirm cancel**、指针/键盘十字准星检视以及异步 **Deploy** 端点复制流程。

<Demo name="Interactive OOM recovery, scrubbing & deploy" />

### 训练完成指标与部署流程

进入 `TrainingRunStatus.Completed` 后，4 个滚动 KPI 格会在完全相同的预留高度内交叉淡化为最终结果指标（含初始损失提示的 `Train loss`、含最佳步数提示的 `Validation loss`、含轮次数的 `Steps` 与 `Duration`），同时解锁 **Deploy** 按钮。

<Demo name="Completed results & deploy flow" />

### 窄屏响应式卡片 (< 440 px)

卡片宽度低于 `440 px` 时，外边距从 `20 px` 收紧至 `16 px`，验证损失图例自动缩写为 `"Val"`，4 格指标折叠为 2×2 网格，页脚操作按钮整齐堆叠在数据集信息下方。

<Demo name="Narrow responsive card (< 440 px)" />

## 结构与状态

1. **头部栏**：基础模型 `24 × 24` 图标（`Model.Mark` 为空时绘制圆角首字母徽标）、`JobName`、模型名与 `Details` 摘要（`"LoRA r16 · 8× H200"`），以及带语义图标的 `160 ms` 交叉淡化状态词（`Queued`、`Starting`、`Training`、`Paused`、`Completed`、`Failed`、`Cancelled`）。
2. **图例与双曲线损失图**：显示最新或当前鼠标/键盘检视步数的训练与验证损失及所在轮次。`176 px` 高的 `TrainingRunChartEngine` 绘制交替轮次底带、浅色原始训练曲线、去偏 EMA 平滑训练曲线、带样本圆点的验证曲线、脉冲实时端点、智能悬浮提示框以及底部分段轮次进度条。
3. **KPI / 结果网格**：四个等宽滚动数字格（`Step`、`Learning rate`、`Elapsed`、`ETA`），训练完成后原地交叉淡化为最多 4 项 `Metrics`，不引起卡片高度跳动。
4. **事件与检查点日志**：展示最新 3 条 `TrainingRunEvent`（`Start`、`Checkpoint`、`Eval`、`Epoch`、`Info`、`Warning`、`Error`、`Done`），新事件到来时通过 `0.24 s` 无回弹弹簧平滑下滑。
5. **页脚栏**：交叉淡化展示数据集（`TrainingRunDataset`）、失败原因（`ErrorText`）或带复制按钮的已部署端点，右侧按 `Actions` 位掩码渲染对应操作按钮。

### 宿主驱动生命周期与回滚

操作按钮依次触发 `OnPauseRequested`、`OnResumeRequested`、`OnCancelRequested`、`OnRetryRequested` 与 `OnRestartRequested`。其中 **Cancel** 采用两步防误触设计（首次点击后变为持续 3 秒的 `Confirm cancel`）。当失败后从检查点回滚时，调用 `RollbackLossAfter(step)` 清除回滚点之后的样本，曲线会直接回退到位而不做前向缓动。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。回调均采用标准 C# 委托（`Action`、`Action<T>`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

所有动画运行在单个 `UIClock` 循环上（除按钮掩码变化外零 DOM 重建），并遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：

| 变化 | 完整 (`Full`) | 减弱 (`Reduced`) | 关闭 (`Off`) |
| --- | --- | --- | --- |
| 新损失样本到达 | 曲线头部与分段进度条指数缓动逼近（`120 ms`） | 直接落至目标样本 | 立即更新 |
| 检查点回滚或重置 | 立即跳回目标步数位置 | 立即跳回 | 立即跳回 |
| 新事件加入日志 | 列表以 `0.24 s` 无回弹弹簧下移，新行淡入 | 立即切换 | 立即切换 |
| 状态与页脚文案 | 旧文案 `100 ms` 淡出，新文案 `160 ms` 淡入并上升 `2 px` | 立即切换 | 立即切换 |
| KPI 滚动数值 | 等宽数字轮沿弹簧平滑滚动 | 立即刷新 | 立即刷新 |
| 加载旋转圈与空图微光 | 持续旋转与柔和微光扫过 | 静止显示 | 静止显示 |

## 无障碍与键盘

- 状态始终由矢量图标与清晰文字共同表达，失败原因同时呈现在页脚和事件日志中，绝不单靠颜色区分。
- 损失图表暴露包含当前步数与双损失值的 `aria-label`，支持全键盘样本步进检视并实时同步图例读数。
- 礼貌实时区域（`aria-live="polite"`、`aria-atomic="true"`）播报阶段流转、`Notice` 通知与部署完成状态，不会因逐帧步进频繁打扰读屏器。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在交互式损失图表与页脚操作按钮（**Pause**、**Resume**、**Cancel**、**Retry**、**Run again**、**Deploy**、**Copy**）间移动焦点。 |
| `ArrowLeft` / `ArrowRight` | 焦点位于图表上时，逐点向前或向后检视损失样本。 |
| `Shift+ArrowLeft` / `Shift+ArrowRight` | 一次向后或向前跨越 10 个样本。 |
| `Home` / `End` | 跳到第一个或最新的损失样本。 |
| `Escape` | 清除图表十字准星检视，恢复实时跟踪。 |
| `Enter` / `Space` | 触发聚焦的页脚按钮（**Cancel** 需在 3 秒内二次按键确认）。 |

## 响应式与性能说明

- **响应式断点**：卡片在 `640 px` 内自适应伸展。低于 `440 px`（`IsNarrow`，可通过 `ContainerWidthOverride` 测试）时，内边距由 `20 px` 降至 `16 px`，KPI 面板切换为 2×2 布局，验证图例缩短为 `"Val"`，页脚按钮移至数据集行下方。
- **零节流流式渲染**：Y 轴从初始样本即固定量程，避免训练中途曲线频繁重缩放；`Apply` 与 `FollowAsync` 直接驱动保留式 `DrawingSurface` 图层，不重建 DOM。

## API 参考

`TrainingRun` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Actions` | `TrainingRunActions` | `All` | 控制 Pause、Resume、Cancel、Retry、Restart 与 Deploy 按钮可见性的位掩码。 |
| `Activity` | `string?` | `null` | `Queued` 或 `Starting` 阶段覆盖在空图表上的活动提示文本。 |
| `AutoPlay` | `bool` | `true` | 挂载后是否自动推进内置模拟任务。 |
| `BaseModel` | `string` | `"llama-3.3-8b"` | 向后兼容的基础模型名称字符串；`Model` 优先级更高。 |
| `ContainerWidthOverride` | `double?` | `null` | 用于测试 `< 440 px` 窄屏布局的显式容器宽度覆盖（px）。 |
| `Dataset` | `TrainingRunDataset?` | `null` | 页脚展示的训练数据集信息（名称、可选图标与样本数）。 |
| `DatasetName` | `string` | `"org/support-tickets-18k"` | 向后兼容的数据集名称字符串。 |
| `Elapsed` | `TimeSpan?` | `null` | 已训练耗时（不含暂停时段）。 |
| `Epochs` | `int` | `3` | 总训练轮次数；将图表划分为交替背景带与分段进度条。 |
| `ErrorText` | `string?` | `null` | `Failed` 状态下在页脚替代数据集显示的失败原因。 |
| `Eta` | `TimeSpan?` | `null` | 预计剩余时间（`Queued` 状态下显示为 `"About …"`）。 |
| `IsPaused` | `bool` | `false` | 为 `true` 时冻结模拟时钟与所有动画。 |
| `JobName` | `string?` | `模拟任务名` | 头部标题；为 `null` 时回退到 `Simulation.JobName` 或 `Labels.DefaultName`。 |
| `Labels` | `TrainingRunLabels` | `Default` | 状态、统计项、按钮、图表无障碍标签与格式化函数的本地化表。 |
| `LearningRate` | `double?` | `null` | 当前优化器学习率（格式化如 `"1.84e-4"`）。 |
| `Model` | `TrainingRunModel?` | `null` | 基础模型标识及可选 `24 px` SVG 图标；优先于 `BaseModel`。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效覆盖（`Full` / `Reduced` / `Off`）；为 `null` 时跟随 `ArcThemeManager`。 |
| `Notice` | `string?` | `null` | 一次性触发的礼貌实时区域播报文本。 |
| `Scenario` | `TrainingRunScenario` | `Healthy` | 控制 `Simulation` 正常运行至完成（`Healthy`）或在第 940 步模拟 OOM（`Oom`）。 |
| `Simulation` | `TrainingRunSimulation?` | `CreateDefault()` | `Status` 为 `null` 时播放的模拟作业；显式设为 `null` 可展示空排队状态。 |
| `Status` | `TrainingRunStatus?` | `null` | 显式生命周期状态（`Queued`、`Running`、`Paused`、`Completed`、`Failed`、`Cancelled`）。 |
| `Step` | `int` | `0` | 已完成的优化器步数。 |
| `TotalSteps` | `int` | `1200` | 总优化器步数；从第 0 个样本起锁定图表 X 轴范围。 |
| `Curve` | `IReadOnlyList<TrainingRunLossPoint>?` | `null` | 向后兼容的损失曲线样本列表（按步数升序）。 |
| `Details` | `IReadOnlyList<string>?` | `["LoRA r16", "8× H200"]` | 头部副标题中以中点连接的简短元信息（微调方式与硬件）。 |
| `Events` | `IReadOnlyList<TrainingRunEvent>?` | `null` | 按时间顺序排列的事件日志（最新 3 条置顶显示）。 |
| `Loss` | `IReadOnlyList<TrainingRunLossPoint>?` | `null` | `Curve` 的别名，存放有序损失采样点。 |
| `Metrics` | `IReadOnlyList<TrainingRunMetric>?` | `null` | 完成后替换实时 KPI 的最多 4 项结果指标（为 `null` 时自动计算）。 |
| `DeployHandler` | `Func<CancellationToken, Task<string?>>?` | `null` | 返回推理端点 URL 的异步部署回调；组件卸载或离开完成态时自动取消。 |
| `OnCancelRequested` | `Action?` | `null` | 二次确认点击 **Cancel** 时触发。 |
| `OnCopyEndpoint` | `Action<string>?` | `null` | 复制已部署推理端点 URL 时触发。 |
| `OnDeploy` | `Action?` | `null` | 点击 **Deploy** 按钮时触发。 |
| `OnDeployed` | `Action<string?>?` | `null` | `DeployHandler`（或模拟部署）完成并返回端点 URL 时触发。 |
| `OnInspectedChanged` | `Action<int?>?` | `null` | 图表十字准星检视的样本索引变化时触发（清除检视时为 `null`）。 |
| `OnPauseRequested` | `Action?` | `null` | 点击 **Pause** 时触发。 |
| `OnReady` | `Action<TrainingRun>?` | `null` | 组件初始化挂载完成后触发，传出当前 `TrainingRun` 实例。 |
| `OnRestartRequested` | `Action?` | `null` | 点击 **Run again** 时触发。 |
| `OnResumeRequested` | `Action?` | `null` | 点击 **Resume** 时触发。 |
| `OnRetryRequested` | `Action?` | `null` | 点击 **Retry from checkpoint** 时触发。 |
| `OnStatusChanged` | `Action<TrainingRunStatus>?` | `null` | 有效状态发生变化时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根节点的未匹配属性集合。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整曲线缓动、弹簧日志滑入、滚动数字轮与微光动画。 |
| `Reduced` | `1` | 减弱动效：立即更新数值与日志，停用弹簧与微光。 |
| `Off` | `2` | 关闭动效：所有状态与遥测数值立即刷新。 |

### `TrainingRunActions`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 隐藏所有操作按钮，作为纯只读监控卡片展示。 |
| `Pause` | `1` | 在 `Running` 状态下允许显示 **Pause**。 |
| `Resume` | `2` | 在 `Paused` 状态下允许显示 **Resume**。 |
| `Cancel` | `4` | 在 `Queued`、`Running` 或 `Paused` 状态下允许两步 **Cancel**。 |
| `Retry` | `8` | 在 `Failed` 状态下允许显示 **Retry from checkpoint**。 |
| `Restart` | `16` | 在 `Completed`、`Failed` 或 `Cancelled` 后允许显示 **Run again**。 |
| `Deploy` | `32` | 在 `Completed` 状态下（且已配置部署回调或模拟时）允许显示 **Deploy**。 |
| `All` | `63` | 启用全部生命周期控制与部署按钮。 |

### `TrainingRunDataset`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 页脚展示的数据集名称（如 `"org/support-tickets-48k"`）。 |
| `Examples` | `int?` | `null` | 紧随名称显示的可选样本数量；为 `null` 时省略计数。 |
| `Mark` | `SvgDocument?` | `null` | 可选 `14 px` SVG 图标；为 `null` 时绘制数据库图标或首字母徽标。 |

### `TrainingRunEvent`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 运行内唯一事件 ID；顶部新增条目时触发弹簧下滑动画。 |
| `Kind` | `TrainingRunEventKind` | `—` | 决定日志行图标与语义样式的事件类型。 |
| `Label` | `string` | `—` | 单行展示的简洁事件描述。 |
| `Step` | `int?` | `null` | 与该事件关联的优化器步数。 |
| `Message` | `string` | `—` | `Label` 的向后兼容别名。 |
| `IsWarning` | `bool` | `false` | 判断 `Kind` 是否为 `Warning` 的兼容辅助属性。 |

### `TrainingRunEventKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 任务启动或从暂停恢复训练。 |
| `Checkpoint` | `1` | 检查点已保存至存储。 |
| `Eval` | `2` | 验证集评测完成。 |
| `Epoch` | `3` | 到达训练轮次边界。 |
| `Info` | `4` | 中性提示信息记录。 |
| `Warning` | `5` | 未中断训练的非致命警告（如梯度裁剪或 Loss 尖峰）。 |
| `Error` | `6` | 导致任务中断的致命错误。 |
| `Done` | `7` | 训练任务顺利完成。 |

### `TrainingRunLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultName` | `string` | `"Fine-tuning job"` | 未设置 `JobName` 与 `Simulation.JobName` 时的默认标题。 |
| `Queued` | `string` | `"Queued"` | 排队等待算力资源时的状态文案。 |
| `Starting` | `string` | `"Starting"` | 运行中但首个损失点尚未到达时的状态文案。 |
| `Training` | `string` | `"Training"` | 正在训练时的状态文案。 |
| `Paused` | `string` | `"Paused"` | 暂停时的状态文案。 |
| `Completed` | `string` | `"Completed"` | 训练完成后的状态文案。 |
| `Failed` | `string` | `"Failed"` | 失败后的状态文案。 |
| `Cancelled` | `string` | `"Cancelled"` | 用户取消后的状态文案。 |
| `Deployed` | `string` | `"Deployed"` | 部署完成时通过实时区域播报的提示文案。 |
| `WaitingInQueue` | `string` | `"Waiting in queue"` | 未设置自定义 `Activity` 时排队阶段空图表提示语。 |
| `StartingUp` | `string` | `"Starting up"` | 未设置自定义 `Activity` 时启动阶段空图表提示语。 |
| `Train` | `string` | `"Train"` | 训练损失图例名称。 |
| `Validation` | `string` | `"Validation"` | 宽屏下验证损失图例名称。 |
| `ValidationShort` | `string` | `"Val"` | `< 440 px` 窄屏下验证损失简短图例名称。 |
| `Step` | `string` | `"Step"` | 步数 KPI 格标题。 |
| `LearningRate` | `string` | `"Learning rate"` | 学习率 KPI 格标题。 |
| `Elapsed` | `string` | `"Elapsed"` | 已用耗时 KPI 格标题。 |
| `Eta` | `string` | `"ETA"` | 预计剩余时间 KPI 格标题。 |
| `About` | `string` | `"About"` | 排队状态下拼接在 ETA 前的估算前缀词。 |
| `Missing` | `string` | `"—"` | 指标尚未可用时的占位符号。 |

### `TrainingRunLossPoint`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Step` | `int` | `—` | 样本点对应的优化器步数。 |
| `Train` | `double?` | `—` | 该步数处的训练损失；仅含验证损失时可为 `null`。 |
| `Validation` | `double?` | `null` | 该步数处的验证损失；未运行验证时为 `null`。 |
| `TrainLoss` | `double` | `—` | 向后兼容的非空 `Train` 别名属性。 |
| `ValidationLoss` | `double?` | `null` | `Validation` 的向后兼容别名属性。 |

### `TrainingRunMetric`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 完成摘要格展示的指标标题。 |
| `Value` | `string` | `—` | 格式化后的指标数值（如 `"0.468"`）。 |
| `Hint` | `string?` | `null` | 显示在数值下方的可选补充说明（如 `"best at 2,100"`）。 |

### `TrainingRunModel`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 基础模型显示名称（如 `"Llama 3.3 70B"`）。 |
| `Mark` | `SvgDocument?` | `null` | 可选 `24 px` SVG 图标；为 `null` 时绘制圆角首字母徽标。 |
| `MarkColor` | `Color?` | `null` | 可选图标显式着色覆盖。 |

### `TrainingRunScenario`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Healthy` | `0` | 模拟顺利跑完 3 个轮次共 2,400 步直至完成。 |
| `Oom` | `1` | 模拟在第 940 步发生 GPU 显存溢出，用于演示检查点回滚重试流程。 |

### `TrainingRunSimulation`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `JobName` | `string?` | `null` | 模拟任务或输出模型名称。 |
| `Model` | `TrainingRunModel?` | `null` | 模拟任务使用的基础模型标识与图标。 |
| `Details` | `IReadOnlyList<string>?` | `null` | 展示在模型名称后的微调方法与硬件摘要。 |
| `Dataset` | `TrainingRunDataset?` | `null` | 模拟训练数据集信息。 |
| `Hardware` | `string?` | `null` | 排队与启动文案中提及的算力标签（默认为 `"GPUs"`）。 |
| `Endpoint` | `string?` | `null` | 模拟部署成功后返回的推理端点 URL。 |

### `TrainingRunStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Queued` | `0` | 等待分配算力：图表为空，ETA 显示 `"About …"`。 |
| `Running` | `1` | 训练进行中；首个损失点到达前显示启动微光提示。 |
| `Paused` | `2` | 已被用户暂停；点击 **Resume** 可从当前步数恢复。 |
| `Completed` | `3` | 训练完成；结果指标替换实时 KPI 并解锁 **Deploy**。 |
| `Failed` | `4` | 因异常中止；页脚显示 `ErrorText` 与 **Retry from checkpoint**。 |
| `Cancelled` | `5` | 经用户二次确认后取消中止。 |

## 相关组件

- [Agent status](/arc/agent-status)：展示单次智能体运行的紧凑实时状态胶囊。
- [Tool call](/arc/tool-call)：智能体对话记录中的可展开工具调用卡片。
- [Line chart](/arc/line-chart)：不含任务控制逻辑的通用多序列折线图。
- [Copy button](/arc/copy-button)：带即时对勾确认的复制按钮。
- [Table](/arc/table)：适合批量浏览大量训练任务列表的数据表格。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/TrainingRun.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
