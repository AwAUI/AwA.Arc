---
title: "工单路由"
summary: "实时 AI 客服分拣与路由卡片：逐条识别进线消息的意图、情绪与置信度，通过脉冲连接线路由至对应团队泳道，或将低置信度工单送入人工复核泳道。"
---

<Demo name="AI support ticket triage & routing" />

## 何时使用

`TicketRouter` 直观展示 AI 分类器对来自邮件、在线聊天、团队消息与帮助台工单进行逐条分拣的全过程。系统为每条消息标注意图、情绪与置信度条，一道 `240 ms` 的强调色脉冲沿连接线滑向目标团队泳道，并按轮询规则分配负责人。置信度低于 `ReviewThreshold` 的工单会停留在人工复核泳道并给出推荐目标，运营人员点击一次即可确认送出。

- **客服帮助台与运营大盘**：作为实时分拣挂件嵌入工作台，同时为不确定工单保留人工复核通道。
- **解释 AI 路由决策**：清晰展示分类器读取的结果、置信百分比及最终去向，建立团队信任。
- **产品演示与新手引导**：在尚未接入真实模型 API 时，利用 `TicketRouterSimulation` 循环播放完整收件箱流程。

## 何时不用

- **支持搜索、筛选与批量操作的完整工单列表**：请使用 [Table](/arc/table) 或 [Data grid](/arc/data-grid)。
- **智能体对话中的单次工具调用**：请使用 [Tool call](/arc/tool-call)。
- **通用的多步骤智能体执行进度**：请使用 [Agent status](/arc/agent-status) 或 [Agent plan](/arc/agent-plan)。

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

未设置自定义 `Tickets` 时，`TicketRouter` 会自动播放 `Simulation`（`TicketRouterSimulation.CreateDefault()`）。可在 `.awaui` 标记中配置标题、模型名称、复核阈值与初始播放状态：

```xml
@using AwA.Arc.Special.Ai

<TicketRouter
    Title="Support triage"
    ModelName="Claude Haiku 4.5"
    ReviewThreshold="0.70"
    MaxVisible="3"
    AutoPlay="true" />
```

### C# 代码配置与真实分类器接入

传入 `Tickets`、`Lanes` 以及异步 `Classifier` 委托即可接入真实模型，并通过 `OnTicketRouted` 与 `OnReviewConfirmed` 持久化分配结果：

```csharp
using AwA.Arc.Special.Ai;

var router = new TicketRouter
{
    Title = "Ticket routing",
    Model = "Claude Haiku 4.5",
    ReviewThreshold = 0.70,
    Lanes =
    [
        new("billing", "Billing", Assignees: ["Andre Williams", "Maya Lin"]),
        new("engineering", "Engineering", Assignees: ["Devon Park"]),
        new("success", "Enterprise", Assignees: ["Elena Rostova"]),
        new("review", "Needs review", IsReview: true),
    ],
    Tickets = inboundTickets,
    Classifier = async (ticket, ct) =>
    {
        var result = await classifierClient.ClassifyAsync(ticket, ct);
        return new TicketClassification(result.Intent, result.Sentiment, result.Confidence);
    },
    OnTicketRouted = routed => helpdesk.Assign(routed.Ticket.Id, routed.LaneId, routed.Assignee),
    OnReviewConfirmed = (routed, destLaneId) => helpdesk.Assign(routed.Ticket.Id, destLaneId, routed.Assignee),
};
```

## 示例

### 企业支持队列（手动步进与复核）

以暂停状态（`AutoPlay="false"`）挂载，并预置 Billing、Engineering、Enterprise 与 Needs review 泳道。点击 `Needs review` 中的任意工单即可确认其建议目标并轮询指派成员，也可点击 **Route next** 手动步进处理下一条消息。

<Demo name="Enterprise support queue (manual stepping & review)" />

### 窄屏 2×2 布局与减弱动效

内容宽度低于 `600 px` 时，四条泳道折叠为 2×2 网格（每条最多显示 2 行），连接线树自动隐藏，路由目标芯片折行到第二行。在 `Reduced` 动效下，脉冲光束与上升位移会被省略，仅保留柔和的透明度淡入淡出。

<Demo name="Narrow 2×2 layout & Reduced motion" />

## 结构与状态

1. **头部栏**：`28 × 28` 着色闪光标记块（`ModelMark`）、标题、分类模型 `ModelName`、实时状态指示器（`Routing`、`Paused`、`CaughtUp`）、暂停/继续开关以及 **Route next** 步进按钮。
2. **进线工单舞台**：固定 `88 px` 高度的进线卡片，展示 `24 × 24` 渠道图标（`Email`、`Chat`、`Messages`、`HelpDesk`）、客户与公司名、到达时间、单行截断主题与预览正文；队列为空或处理完毕时居中显示 `Empty` / `CaughtUp` 提示。
3. **分类结果条**：分类进行中显示 `"Classifying with …"` 微光提示，随后依次淡入意图、情绪、等宽置信度条与百分比以及目标泳道（或 `"Needs review · Suggested …"`）。若 `Classifier` 抛出异常，将显示包含 **Retry** 与 **Send to review** 的错误覆盖层。
4. **连接线树**：宽屏模式下展示 `24 px` 高的主干、横总线与各泳道分支，并在路由时以 `240 ms` 强调色脉冲引向目标泳道。
5. **团队与复核泳道**：顶部显示泳道名与滚动计数，下方最多显示 `MaxVisible` 条最新工单，包含负责人首字母头像、主题、意图与客户（复核行显示置信度与建议目标箭头，支持点击确认）。

### 路由与复核规则

默认路由函数 `TicketRouter.DefaultRoute` 将 `Billing` 与 `Refund` 送往 `billing`，将 `Bug` 送往 `engineering`，将 `Feature` 与 `Question` 送往 `success`。任意置信度低于 `ReviewThreshold`（默认 `0.70`）的工单都会进入 `IsReview = true` 的复核泳道，并附带 `SuggestedLaneId`。调用 `ConfirmReview(ticket)` 或直接点击复核行，即可将该工单送往目标泳道并轮询分配负责人。`RoutedTickets` 保留最新 80 条路由记录。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。回调均采用标准 C# 委托（`Action<T>`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

所有流转时序与视觉更新均运行在单个 `UIClock` 循环中，暂停、收敛或卸载时零计时器、零逐帧 DOM 重建，并遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：

| 变化 | 完整 (`Full`) | 减弱 (`Reduced`) | 关闭 (`Off`) |
| --- | --- | --- | --- |
| 进线工单切换 | `100 ms` 淡出后 `160 ms` 淡入并上升 `4 px` | 仅透明度淡化，无上升 | 立即替换 |
| 分类条与结果芯片 | 分类提示微光扫过；结果标签以 `50 ms` 间隔 `160 ms` 淡入 | 静止提示，透明度淡入 | 立即显示 |
| 连接线脉冲 | `240 ms` 三次缓动脉冲沿主干 → 横线 → 目标泳道绘制 | 隐藏 | 隐藏 |
| 工单落地与泳道展开 | 无回弹 `0.24 s` 行高展开，落地行保持 `240 ms` 高亮并在 `900 ms` 内淡去 | 原地出现 | 立即显示 |
| 泳道计数 | 在固定等宽区域内滚动递增 | 立即更新 | 立即更新 |

## 无障碍与键盘

- 舞台卡片与各泳道暴露清晰的 `aria-label`（包含泳道名称与实时工单数），纯装饰性的 `DrawingSurface` 层标记 `aria-hidden="true"`。
- 意图、情绪与复核状态始终采用图标加文字及百分比数字双重表达，不依赖单一颜色。
- 礼貌实时区域（`aria-live="polite"`、`aria-atomic="true"`）播报每次工单落地、进入复核、分类失败、暂停/恢复与模拟运行提示。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在暂停/继续按钮、Route next、失败重试/转复核按钮以及可点击复核行之间移动焦点。 |
| `Enter` / `Space` | 触发聚焦的暂停/继续开关、Route next、错误恢复操作或确认一条复核工单。 |

## 响应式与性能说明

- **响应式断点**：`Wide`（`≥ 600 px`）展示 4 列泳道、连接线树与单行分类条；`Narrow`（`< 600 px`）折叠为 2×2 泳道网格（每泳道最多 2 行）、隐藏连接线并将目标芯片折行；`Compact`（`< 400 px`）在此基础上进一步隐藏置信度进度条与头部模型名称，仅保留百分比数字。
- **零逐帧 DOM 重建**：进线舞台、连接线脉冲、泳道计数头与每条固定槽位均绘制在保留式 `DrawingSurface` 上，通过命令式更新实现高帧率运行。

## API 参考

`TicketRouter` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | 挂载后是否自动开始播放路由流程。 |
| `IsPaused` | `bool` | `false` | 为 `true` 时暂停流程并取消正在执行的 `Classifier` 调用。 |
| `Labels` | `TicketRouterLabels` | `Default` | 泳道名、意图、情绪、按钮与语音播报的完整本地化表。 |
| `LayoutModeOverride` | `TicketRouterLayoutMode?` | `null` | 覆盖响应式布局断点（`Wide`、`Narrow`、`Compact`）。 |
| `Loop` | `bool?` | `null` | `null` 时对 `Simulation` 循环播放，对自定义 `Tickets` 在 `CaughtUp` 停止。 |
| `MaxVisible` | `int` | `3` | 每条泳道最多展示的工单行数（`Narrow` 与 `Compact` 上限为 `2`）。 |
| `Model` | `string?` | `null` | 分类模型名称；为 `null` 时沿用当前模拟数据的模型名称。 |
| `ModelMark` | `SvgDocument?` | `ArcIcons.Sparkles` | 头部标题前渲染的可选 `24 × 24` 描边 SVG 图标。 |
| `ModelName` | `string` | `"Claude Haiku 4.5"` | 显示在头部和分类条中的模型名称（`Model` 的别名）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效覆盖（`Full` / `Reduced` / `Off`）；为 `null` 时跟随 `ArcThemeManager`。 |
| `ReviewThreshold` | `double` | `0.70` | 置信度低于此阈值时将工单送入复核泳道并附带建议目标。 |
| `Simulation` | `TicketRouterSimulation?` | `CreateDefault()` | `Tickets` 为 `null` 时播放的内置收件箱模拟；显式设为 `null` 可展示空状态。 |
| `Speed` | `double` | `1.0` | 播放速率倍率（`1.0` 约每张工单 2 秒）。 |
| `Title` | `string` | `"Ticket routing"` | 头部栏显示的卡片标题。 |
| `InitialRouted` | `IReadOnlyList<RoutedTicket>?` | `null` | 首次渲染时已预置在各泳道中的工单列表（最新在前）。 |
| `Lanes` | `IReadOnlyList<TicketLane>?` | `null` | 从左到右排列的团队泳道（及可选复核泳道）；为 `null` 时使用模拟或默认 4 泳道。 |
| `Tickets` | `IReadOnlyList<TicketMessage>?` | `null` | 按到达顺序处理的进线支持消息；为 `null` 时播放 `Simulation`。 |
| `Classifier` | `Func<TicketMessage, CancellationToken, Task<TicketClassification>>?` | `null` | 异步分类器委托；抛出异常时进入 `Failed` 状态并提供重试与转交复核按钮。 |
| `OnClassificationFailed` | `Action<TicketMessage, Exception>?` | `null` | `Classifier` 抛出异常时触发。 |
| `OnPausedChanged` | `Action<bool>?` | `null` | `IsPaused` 发生变化时触发。 |
| `OnReady` | `Action<TicketRouter>?` | `null` | 首次挂载完成时触发，传出当前 `TicketRouter` 实例。 |
| `OnReviewApproved` | `Action<RoutedTicket>?` | `null` | 向后兼容回调：复核工单被确认时触发。 |
| `OnReviewConfirmed` | `Action<RoutedTicket, string>?` | `null` | 复核工单被确认时触发，携带目标泳道 ID。 |
| `OnTicketRouted` | `Action<RoutedTicket>?` | `null` | 每次工单落入泳道时触发。 |
| `Route` | `Func<TicketMessage, TicketClassification, string>?` | `DefaultRoute` | 将已分类工单映射到目标团队泳道 ID。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根节点的未匹配属性集合。 |
| `RoutedTickets` | `IReadOnlyList<RoutedTicket>` | `—` | 只读历史已路由工单列表，最新在前（上限 80 条）。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整连接线脉冲、错开标签淡入与弹簧行高动画。 |
| `Reduced` | `1` | 减弱动效：保留透明度淡入淡出，省略连接线脉冲与位移动画。 |
| `Off` | `2` | 关闭动效：舞台、分类条与泳道变化立即生效。 |

### `RoutedTicket`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Ticket` | `TicketMessage` | `—` | 已路由的原始进线支持消息。 |
| `LaneId` | `string` | `—` | 工单当前所在泳道的标识符。 |
| `NeedsReview` | `bool` | `false` | 工单当前是否停留在人工复核泳道中等待确认。 |
| `Message` | `TicketMessage` | `—` | `Ticket` 属性的别名。 |
| `Classification` | `TicketClassification?` | `null` | 分类器输出结果；分类失败转复核时为 `null`。 |
| `Assignee` | `string?` | `null` | 在目标团队泳道中轮询选出的负责人，复核泳道内为 `null`。 |
| `SuggestedLaneId` | `string?` | `null` | 在复核泳道中供一键确认的推荐目标泳道 ID。 |

### `TicketChannel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Email` | `0` | 来自支持邮箱的客户邮件。 |
| `Chat` | `1` | 网页或应用内的实时在线对话。 |
| `Messages` | `2` | 来自团队协作消息工作区的消息。 |
| `HelpDesk` | `3` | 通过帮助台门户提交的工单。 |

### `TicketClassification`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Intent` | `TicketIntent` | `—` | 识别出的客户意图分类。 |
| `Sentiment` | `TicketSentiment` | `—` | 识别出的客户情绪倾向。 |
| `Confidence` | `double` | `—` | 分类器置信度分数，范围 `0.0` 到 `1.0`。 |

### `TicketIntent`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Billing` | `0` | 与账单、套餐或扣费相关的咨询。 |
| `Refund` | `1` | 申请退款或账务冲正。 |
| `Bug` | `2` | 产品缺陷或功能异常反馈。 |
| `Feature` | `3` | 新功能建议或能力增强诉求。 |
| `Question` | `4` | 使用方法咨询或其他常规问题。 |

### `TicketLane`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `Route` 与 `RoutedTicket.LaneId` 引用的稳定泳道 ID。 |
| `Label` | `string` | `—` | 泳道顶部展示的名称文本。 |
| `Assignee` | `string` | `""` | 未配置 `Assignees` 列表时使用的默认负责人。 |
| `IsReview` | `bool` | `false` | 标记该泳道是否为收集低置信度工单的人工复核队列。 |
| `Assignees` | `IReadOnlyList<string>?` | `null` | 泳道内的轮询负责人名单；复核泳道留空即可。 |
| `Count` | `int` | `0` | 历史基线工单数，会与当前泳道新增数量累加显示。 |

### `TicketMessage`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 支持消息的稳定唯一标识 ID。 |
| `Channel` | `TicketChannel` | `—` | 决定来源图标与标签的渠道类型。 |
| `Customer` | `string` | `—` | 显示在舞台卡片与泳道行上的客户姓名。 |
| `Company` | `string` | `—` | 显示在客户姓名旁的所属公司名称。 |
| `Subject` | `string` | `—` | 单行展示的工单主题。 |
| `Preview` | `string` | `—` | 主题下方单行截断的消息摘要正文。 |
| `Classification` | `TicketClassification?` | `null` | 可选的预置分类结果回退值。 |
| `ReceivedAt` | `string?` | `null` | 可选到达时间文本（如 `"2m ago"`），按原文显示。 |
| `Sample` | `TicketClassification?` | `null` | 未配置 `Classifier` 时供模拟分类器使用的样本结果。 |

### `TicketRouterLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Routing` | `string` | `"Routing"` | 工单正在自动流转时的头部状态文本。 |
| `Paused` | `string` | `"Paused"` | 流程暂停时的头部状态文本。 |
| `CaughtUp` | `string` | `"All caught up"` | 非循环队列全部处理完毕时的舞台标题。 |
| `CaughtUpHint` | `string` | `—` | `CaughtUp` 标题下方的补充提示。 |
| `Empty` | `string` | `"No tickets yet"` | 无工单且未运行模拟时的舞台空状态标题。 |
| `EmptyHint` | `string` | `—` | `Empty` 标题下方的补充提示。 |
| `Pause` | `string` | `"Pause"` | 运行中暂停按钮的文本。 |
| `Resume` | `string` | `"Resume"` | 暂停后继续按钮的文本。 |
| `RouteNext` | `string` | `"Route next"` | 立即分类并路由当前工单的步进按钮文本。 |
| `ClassifyingWith` | `Func<string, string>` | `—` | 结合当前模型名称格式化闪烁分类条文案的函数。 |
| `BillingLane` | `string` | `"Billing"` | 内置账单泳道的默认名称。 |
| `EngineeringLane` | `string` | `"Engineering"` | 内置工程泳道的默认名称。 |
| `SuccessLane` | `string` | `"Enterprise"` | 内置客户成功/企业支持泳道的默认名称。 |
| `Classifying` | `string` | `"Classifying"` | 未指定模型名称时分类条显示的回退文本。 |
| `Failed` | `string` | `"Couldn't classify"` | `Classifier` 抛出异常时显示的错误提示。 |
| `Retry` | `string` | `"Retry"` | 分类失败时重试按钮的文本。 |
| `SendToReview` | `string` | `"Send to review"` | 分类失败时直接送入复核泳道的按钮文本。 |
| `NeedsReview` | `string` | `"Needs review"` | 内置人工复核泳道的默认名称。 |
| `Suggested` | `Func<string, string>` | `—` | 格式化建议目标泳道标签的函数（如 `"Suggested Billing"`）。 |
| `Unclassified` | `string` | `"Unclassified"` | 未经分类直接送入复核的工单标签。 |

### `TicketRouterLayoutMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Wide` | `0` | `≥ 600 px`：4 列泳道、完整连接线树与单行分类条。 |
| `Narrow` | `1` | `< 600 px`：2×2 泳道网格（每条最多 2 行）、隐藏连接线、两行堆叠分类条。 |
| `Compact` | `2` | `< 400 px`：继承 `Narrow` 布局并隐藏置信度进度条与头部模型名称。 |

### `TicketRouterSimulation`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Model` | `string?` | `null` | 模拟运行时显示的分类模型名称。 |
| `Lanes` | `IReadOnlyList<TicketLane>?` | `null` | 从左到右排列的模拟泳道；为 `null` 时使用默认 4 泳道。 |
| `Tickets` | `IReadOnlyList<TicketMessage>?` | `null` | 按到达顺序排列的模拟进线消息。 |
| `Routed` | `IReadOnlyList<RoutedTicket>?` | `null` | 初始化时已预置在泳道中的模拟工单（最新在前）。 |

### `TicketSentiment`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Positive` | `0` | 客户情绪积极或表示感谢。 |
| `Neutral` | `1` | 客户语气客观平实。 |
| `Negative` | `2` | 客户情绪焦急、不满或受挫。 |

## 相关组件

- [Agent status](/arc/agent-status)：展示单次智能体运行的紧凑实时状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent plan](/arc/agent-plan)：按步骤展示可执行状态的智能体计划清单。
- [Inbox triage](/arc/inbox-triage)：多栏式工单与收件箱分拣完整工作台。
- [Table](/arc/table)：适合大容量工单检索与批量操作的表格视图。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/TicketRouter.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
