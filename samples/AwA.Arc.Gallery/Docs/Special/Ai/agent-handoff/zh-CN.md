---
title: "Agent handoff"
summary: "AI 转人工客服升级卡片：左侧细时间线串联助手回复、可折叠交接摘要、实时转接进度与人类专员接入对话。"
---

<Demo name="Live AI-to-human escalation simulation" />

## 何时使用

`AgentHandoff` 展示一段完整的智能客服升级对话：AI 助手先响应常规问题，在需要人工介入时平滑转交给人类专员。转接期间，对话内嵌一张交接卡片，展示传递给人工团队的结构化上下文摘要与预计回复时间；专员接入后，左侧 24 px 时间线依次标出助手阶段、交接卡片、专员加入与最终解决四个里程碑，让客户无需重复描述问题。

- **产品内客服小组件**：由 AI 助手先行处理常见咨询，遇到账单、退款或账号异常时在同一会话中无缝升级给人工专员。
- **透明展示共享上下文**：向用户明确展示已传递给客服团队的问题摘要与关键字段（如 `Order`、`Invoice`、`Priority`）。
- **后端工单系统驱动**：将 `Stage`、`Messages`、`AgentMessages`、`Typing` 与 `Summary` 直接绑定至实时工单事件流。
- **交互式演示与新手引导**：利用 `AgentHandoffSimulation` 在无后端依赖的情况下回放完整转接或无人接听场景。

## 何时不用

- **无转接流程的普通对话**：如果对话仅在单助手或用户之间进行，请使用 [Chat thread](/arc/chat-thread) 或 [AI chat](/arc/ai-chat)。
- **内部多智能体执行追踪**：需要观察内部调用链路与耗时分布时，请使用 [Agent timeline](/arc/agent-timeline) 或 [Tool call](/arc/tool-call)。
- **面向客服坐席的全功能工单收件箱**：坐席端多栏列表与详情工作台请使用常规列表/详情布局，而非单个 560 px 卡片。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在 `.awaui` 标记中配置 `<AgentHandoff>` 的标题、能力开关与初始阶段：

```xml
@using AwA.Arc.Special.Ai

<AgentHandoff
    Title="Billing Support"
    Subtitle="Northwind Labs · Pro"
    AssistantName="Arc Support AI"
    AssistantModel="claude-sonnet"
    AllowsRequestHuman="true"
    AllowsCancelTransfer="true"
    ShowsComposer="true"
    Stage="AgentHandoffStage.Assistant" />
```

在 C# 中将 `Stage`、`Summary`、`Agent`、`Messages`、`AgentMessages` 与交互回调（`OnSend`、`OnHumanRequested`、`OnCancelTransfer`、`OnRetry`）连接到客服后端：

```csharp
var handoff = new AgentHandoff
{
    Title = "Order NW-48213",
    Subtitle = "Northwind Home support",
    Summary = new AgentHandoffSummary(
        "Desk arrived with a cracked leg. Customer wants a full refund.",
        new AgentHandoffSummaryField("Order", "NW-48213"),
        new AgentHandoffSummaryField("Asks for", "Full refund")),
    Agent = new AgentHandoffAgent("Jordan Reyes", "Support specialist", JoinedAt: "14:05"),
    ShowsComposer = true,
    AllowsRequestHuman = true,
    OnSend = text => backend.Send(text),
    OnHumanRequested = () => backend.Escalate(),
    OnCancelTransfer = () => backend.CancelEscalate(),
    OnRetry = () => backend.RetryEscalate(),
    Stage = conversation.Stage,
};
```

助手阶段消息放入 `Messages`，交接卡片之后的消息（排队补充说明与专员对话）放入 `AgentMessages`。

### 结构

1. **页眉栏**：32×32 交叉淡化的助手图标或专员首字母头像（转接期间带脉冲光环）、标题、可选弱化 `Subtitle` 与交叉淡化状态胶囊（`AI assistant`、`Transferring`、`With Jordan`、`Resolved`、`No one available`）。
2. **对话日志区（`role="log"`）**：固定高度（`CardHeight`，默认 600 px）的内部滚动线程，自动锚定到最新消息，左侧配有 24 px 时间线连接各节点。
3. **交接卡片**：显示转接状态、预计等待时间（`ReplyEstimate`）、`Cancel` / `Try again` 按钮、已接入专员信息行以及可弹簧折叠的 `Summary` 上下文抽屉（`IsSummaryExpanded`）。
4. **输入区**：底部消息输入框，占位文本随阶段变化（接入后变为 `"Message Jordan"`），并在助手最后一条完整答复下方提供 `"Talk to a person"` 快捷按钮。

### 受控阶段切换与交互式升级

<Demo name="Controlled stage switcher & interactive escalation" />

显式设置 `Stage` 即可由后端精确控制每个生命周期阶段；将 `Stage` 保持为 `null` 时则按非受控模式或 `AgentHandoffSimulation` 推进：

| `Stage` | 页眉状态 | 交接卡片 |
| --- | --- | --- |
| `Assistant` | 星芒图标与 `"AI assistant"` | 隐藏；助手最后一条消息下方可显示 `"Talk to a person"` 按钮 |
| `Transferring` | 旋转指示器与 `"Transferring"` | 显示 `"Transferring you to a person"`、`ReplyEstimate` 与 `Cancel` |
| `Connected`（别名 `Human`） | 人像图标与 `"With {FirstName}"` | 显示 `"{Name} joined from {ProviderName}"`、专员资料与上下文摘要 |
| `Resolved` | 对勾图标与 `"Resolved"` | 显示 `"Resolved by {Name}"`；时间线以最终节点收尾 |
| `Unavailable` | 警示图标与 `"No one available"` | 显示 `"No one is available right now"` 与 `Try again` |

将 `Typing` 设为 `AgentHandoffTyping.Assistant` 可显示 1.8 秒微光闪烁的 `"Thinking"` 行；设为 `AgentHandoffTyping.Agent` 可显示三个错峰呼吸的 6 px 输入圆点。在消息上设置 `IsStreaming = true` 并追加 `Text` 时，新分块会在 140 ms 内淡入。

### 窄屏响应式卡片 (< 400 px)

<Demo name="Compact responsive card (< 400 px)" />

`AgentHandoff` 按自身容器宽度缩放（最大 560 px）。低于 400 px（`IsCompact == true`）时，页眉、对话区与输入区内边距自动收紧，消息气泡宽度从 80%（`BubbleFraction`）扩充至 92%，全程零 DOM 重建，且 `CardHeight` 保持固定，不会引发表外页面跳动。

### 组合与外壳属性

`AgentHandoff` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。代码还可直接调用 `SendComposer()`、`ScrollToNewest()`、`RequestHuman()`、`CancelTransfer()`、`RetryTransfer()` 与 `ToggleSummary()` 触发对应操作。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **流式分块与输入指示**：流式消息片段在 140 ms 内逐段淡入；`Typing = Assistant` 显示 1.8 秒闪烁思考行，`Typing = Agent` 显示 1.2 秒错峰呼吸圆点。
- **时间线光束与状态切换**：在 `Transferring` 阶段，强调色圆点沿交接卡片旁的时间线以 1.6 秒周期行进；状态标题交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px），页眉旋转器以 450°/s 转动。
- **高度与摘要抽屉弹簧**：线程高度与可折叠摘要抽屉通过无回弹的临界阻尼弹簧（`0.24 s`）平滑伸缩。
- **动效规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）与 `MotionLevelOverride`，由 AwAUI `UIClock` 统一驱动。

## 无障碍与键盘

- **可聚焦对话日志**：线程区带有 `role="log"` 与无障碍标签（`"Conversation"`），支持独立键盘滚动且不会逐块打断读屏器。
- **一次性状态播报**：阶段变更与 `Notice` 通过礼貌型 `aria-live="polite"` 区域播报一次（模拟状态下自动附带模拟提示）。
- **状态与开关语义**：摘要折叠按钮维护 `aria-expanded`，每个阶段均以图标搭配文本表达，正在输入圆点带完整语义名称（`"{Name} is typing"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在可滚动对话区、`"Talk to a person"`、卡片按钮（`Cancel` / `Try again`）、摘要开关与输入框之间移动焦点。 |
| `ArrowUp` / `ArrowDown` | 向上或向下滚动已聚焦的对话日志。 |
| `PageUp` / `PageDown` | 按页滚动已聚焦的对话日志。 |
| `Home` / `End` | 跳至对话日志顶部或底部。 |
| `Enter` | 发送输入框草稿或激活当前焦点按钮。 |
| `Space` | 展开/收起上下文摘要抽屉，或激活当前焦点按钮。 |

## API 参考

`AgentHandoff` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Agent` | `AgentHandoffAgent?` | `null` | 接入后的专员信息，用于加入节点、交接卡片与页眉头像。 |
| `AllowsCancelTransfer` | `bool` | `true` | 转接中是否在交接卡片上显示 `Cancel` 按钮。 |
| `AllowsRequestHuman` | `bool` | `true` | 是否在助手最后一条完整答复下方显示 `"Talk to a person"` 快捷按钮。 |
| `AllowsRetry` | `bool` | `true` | 在 `Unavailable` 阶段是否显示 `Try again` 按钮。 |
| `AssistantMark` | `SvgDocument?` | `null` | 助手自定义 24×24 SVG 图标（默认 `ArcIcons.Sparkles`）。 |
| `AssistantMarkColor` | `Color?` | `null` | 助手图标可选自定义颜色（默认 Accent）。 |
| `AssistantModel` | `string?` | `"claude-sonnet"` | 紧随 `AssistantName` 后的弱化模型名称；设为 `null` 隐藏。 |
| `AssistantName` | `string` | `"Arc Support AI"` | 首个时间线节点的助手显示名称。 |
| `CardHeight` | `float` | `600` | 卡片固定逻辑像素高度。 |
| `HumanAgentName` | `string` | `"Elena Park"` | 专员名称简写属性；设置 `Agent` 时被覆盖。 |
| `HumanAgentRole` | `string` | `"Billing Specialist"` | 专员角色简写属性；设置 `Agent` 时被覆盖。 |
| `IsSummaryExpanded` | `bool` | `true` | 交接卡片内部上下文摘要抽屉是否展开。 |
| `Labels` | `AgentHandoffLabels` | `Default` | 全部可见文案、占位符与无障碍播报的本地化配置表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 单实例动效级别覆盖（`Full` / `Reduced` / `Off`）。 |
| `Notice` | `string?` | `null` | 每次值变化时通过实时区域播报一次的提示语。 |
| `Placeholder` | `string?` | `null` | 自定义输入框占位符；为 `null` 时随当前阶段动态切换。 |
| `ProviderMark` | `SvgDocument?` | `null` | 客服平台自定义 24×24 SVG 图标（默认 Inbox）。 |
| `ProviderMarkColor` | `Color?` | `null` | 客服平台图标可选自定义颜色。 |
| `ProviderName` | `string` | `"Help desk"` | 升级目标客服平台或队列名称。 |
| `ReplyEstimate` | `string?` | `"Usually replies in < 1 min"` | 转接中卡片显示的预计回复等待时间。 |
| `ShowsComposer` | `bool` | `true` | 是否显示底部消息输入框。 |
| `Simulation` | `AgentHandoffSimulation?` | `null` | 脚本化回放模拟，支持流式分段、转接光束与呼吸输入点。 |
| `Stage` | `AgentHandoffStage?` | `null` | 受控生命周期阶段（`Assistant`、`Transferring`、`Connected`、`Resolved`、`Unavailable`）。 |
| `Subtitle` | `string?` | `null` | 页眉标题下方可选的弱化副标题。 |
| `Summary` | `AgentHandoffSummary?` | `null` | 传递给专员的结构化问题描述与元数据字段。 |
| `Title` | `string?` | `"Billing Support"` | 页眉标题（设为 `null` 时回退到 `Labels.Title`）。 |
| `Typing` | `AgentHandoffTyping` | `None` | 输入指示模式（`None`、`Assistant` 闪烁行或 `Agent` 呼吸圆点）。 |
| `AgentMessages` | `IReadOnlyList<AgentHandoffMessage>?` | `null` | 交接卡片之后的消息列表（等待补充说明与专员对话）。 |
| `Messages` | `IReadOnlyList<AgentHandoffMessage>?` | `null` | 交接卡片之前的助手对话消息列表。 |
| `SummaryFields` | `IReadOnlyList<AgentHandoffSummaryField>?` | `null` | 可折叠摘要的键值元数据简写列表。 |
| `OnCancelTransfer` | `Action?` | `null` | 用户取消转接时触发。 |
| `OnHumanRequested` | `Action?` | `null` | 用户点击 `"Talk to a person"` 时触发。 |
| `OnReady` | `Action<AgentHandoff>?` | `null` | 组件挂载完成后触发一次，传入实例引用。 |
| `OnRetry` | `Action?` | `null` | 用户在 `Unavailable` 状态点击 `Try again` 时触发。 |
| `OnSend` | `Action<string>?` | `null` | 用户发送输入框消息时触发，传入去空格后的文本。 |
| `OnStageChanged` | `Action<AgentHandoffStage>?` | `null` | 当前显示阶段发生变化时触发。 |
| `OnSummaryExpandedChanged` | `Action<bool>?` | `null` | 摘要抽屉展开或收起状态变化时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `BubbleFraction` | `double` | `0.8` | 当前消息气泡宽度比例（常规 `0.8`，紧凑 `0.92`）。 |
| `DisplayedAgent` | `AgentHandoffAgent?` | `computed` | 屏幕上当前生效的专员资料。 |
| `DisplayedPlaceholder` | `string` | `computed` | 当前阶段解析后的输入框占位文本。 |
| `DisplayedStage` | `AgentHandoffStage` | `Assistant` | 当前实际显示的生命周期阶段。 |
| `DisplayedSummary` | `AgentHandoffSummary?` | `computed` | 屏幕上当前展示的交接上下文摘要。 |
| `DisplayedTyping` | `AgentHandoffTyping` | `None` | 当前生效的输入指示状态。 |
| `IsCompact` | `bool` | `false` | 宽度低于 400 px 时的只读紧凑标志。 |
| `IsPinned` | `bool` | `true` | 对话滚动区是否贴底锚定最新消息的只读标志。 |
| `IsSimulated` | `bool` | `false` | 当前是否由 `Simulation` 驱动的只读标志。 |

## 配套类型

### `AgentHandoffAgent` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 专员姓名；未提供 `AvatarUrl` 时渲染首字母头像。 |
| `Role` | `string?` | `null` | 专员职位或角色（如 `"Support specialist"`）。 |
| `AvatarUrl` | `string?` | `null` | 可选头像图片地址；为 `null` 时渲染确定性 OKLCH 首字母头像。 |
| `JoinedAt` | `string?` | `null` | 显示在加入时间线节点上的时间（如 `"14:05"`）。 |
| `FirstName` | `string` | `—` | 用于 `"With Jordan"` 等短标签的提取名。 |
| `Initials` | `string` | `—` | 用于头像兜底显示的两位姓名首字母。 |

### `AgentHandoffLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | `Title` 为 `null` 时的默认页眉标题。 |
| `AssistantStatus` | `string` | `—` | `Assistant` 阶段的页眉状态文案。 |
| `Transferring` | `string` | `—` | `Transferring` 阶段的页眉状态文案。 |
| `With` | `Func<string, string>` | `—` | 接入专员后的页眉状态格式化函数（如 `"With Jordan"`）。 |
| `Resolved` | `string` | `—` | `Resolved` 阶段的页眉状态文案。 |
| `Unavailable` | `string` | `—` | `Unavailable` 阶段的页眉状态文案。 |
| `TalkToPerson` | `string` | `—` | 助手答复下方的转人工快捷按钮文本。 |
| `Thinking` | `string` | `—` | `Typing` 为 `Assistant` 时显示的微光思考文案。 |
| `IsTyping` | `Func<string, string>` | `—` | 专员输入圆点的无障碍标签格式化函数（`"Jordan is typing"`）。 |
| `CardTransferring` | `string` | `—` | 转接中交接卡片的标题。 |
| `CardConnected` | `Func<string, string, string>` | `—` | 专员加入后交接卡片标题格式化函数（`"Jordan joined from Help desk"`）。 |
| `CardResolved` | `Func<string, string>` | `—` | 已解决时交接卡片标题格式化函数（`"Resolved by Jordan"`）。 |
| `CardUnavailable` | `string` | `—` | 无可用专员时交接卡片标题。 |
| `TypicalReply` | `Func<string, string>` | `—` | 转接中卡片副标题等待时长格式化函数。 |
| `UnavailableHint` | `string` | `—` | 无可用专员卡片副标题提示语。 |
| `ViaProvider` | `Func<string, string>` | `—` | 已连接后的平台来源说明格式化函数。 |
| `Cancel` | `string` | `—` | 转接中取消按钮文本。 |
| `TryAgain` | `string` | `—` | 无人接听时重试按钮文本。 |
| `SummaryShared` | `string` | `—` | 摘要展开状态下的切换按钮文案。 |
| `ShowSummary` | `string` | `—` | 摘要折叠状态下的切换按钮无障碍标签。 |

### `AgentHandoffMessage` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于增量比对与流式更新的稳定消息 ID。 |
| `Sender` | `AgentHandoffSender` | `—` | 发送方类型（`Customer`/`User`、`Assistant`、`Agent`/`Human` 或 `System`）。 |
| `Author` | `string` | `—` | 发送者显示名称。 |
| `Text` | `string` | `—` | 消息正文内容。 |
| `Timestamp` | `string` | `—` | 气泡旁显示的发送时间。 |
| `From` | `AgentHandoffSender` | `—` | 与 `Sender` 等效的发送方别名。 |
| `Time` | `string?` | `null` | 与 `Timestamp` 等效的时间别名。 |
| `IsStreaming` | `bool` | `false` | 是否处于流式追加状态；新增片段在 140 ms 内淡入。 |

### `AgentHandoffScenario` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Handoff` | `0` | 助手先答复，随后转接人类专员并最终解决对话。 |
| `Unavailable` | `1` | 转接超时且无专员接听，卡片呈现 `Try again`。 |

### `AgentHandoffScript` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CustomerOpening` | `string?` | `null` | 模拟对话中客户的首条消息。 |
| `AssistantAnswer` | `string?` | `null` | 转接前流式输出的助手答复。 |
| `CustomerRequest` | `string?` | `null` | 客户请求转接人工专员的消息。 |
| `AssistantHandoff` | `string?` | `null` | 助手执行转接时流式输出的说明消息。 |
| `Summary` | `AgentHandoffSummary?` | `null` | 传递给专员的结构化交接摘要。 |
| `CustomerNote` | `string?` | `null` | 等待转接期间客户追加的说明。 |
| `Agent` | `AgentHandoffAgent?` | `null` | 加入模拟会话的专员资料。 |
| `AgentGreeting` | `string?` | `null` | 专员接入后的首条问候消息。 |
| `AgentResolution` | `string?` | `null` | 专员给出的问题解决回复。 |
| `ResolutionNotice` | `string?` | `null` | 解决时播报的屏幕阅读器通知（如 `"Refund issued."`）。 |
| `CustomerThanks` | `string?` | `null` | 客户的致谢消息。 |
| `AgentClosing` | `string?` | `null` | 进入 `Resolved` 状态前专员的结束语。 |
| `AssistantCancelled` | `string?` | `null` | 客户取消转接后助手的回复。 |
| `AssistantReply` | `string?` | `null` | 客户在 `Assistant` 阶段发消息时的助手默认回复。 |
| `AgentReply` | `string?` | `null` | 客户在 `Connected` 阶段发消息时的专员默认回复。 |

### `AgentHandoffSender` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `User` | `0` | `Customer` 的兼容别名（右对齐气泡）。 |
| `Customer` | `0` | 客户消息，以右对齐气泡渲染。 |
| `Assistant` | `1` | AI 助手消息，渲染在左侧助手里程碑下。 |
| `Human` | `2` | `Agent` 的兼容别名（左对齐专员气泡）。 |
| `Agent` | `2` | 人类专员消息，渲染在左侧加入节点之后。 |
| `System` | `3` | 系统级信息提示条目。 |

### `AgentHandoffSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Scenario` | `AgentHandoffScenario` | `Handoff` | 剧本场景（`Handoff` 或 `Unavailable`）。 |
| `Script` | `AgentHandoffScript?` | `null` | 自定义台词脚本；为 `null` 时使用默认演示文案。 |
| `IsReduced` | `bool` | `false` | 减弱动效下整段呈现并仅播放一轮。 |
| `Stage` | `AgentHandoffStage` | `Assistant` | 模拟引擎当前所处阶段。 |
| `Messages` | `IReadOnlyList<AgentHandoffMessage>` | `[]` | 模拟生成的助手阶段消息列表。 |
| `AgentMessages` | `IReadOnlyList<AgentHandoffMessage>` | `[]` | 模拟生成的转接后消息列表。 |
| `Typing` | `AgentHandoffTyping` | `None` | 模拟引擎当前驱动的输入状态。 |
| `Summary` | `AgentHandoffSummary?` | `null` | 模拟生成的交接摘要。 |
| `Agent` | `AgentHandoffAgent?` | `null` | 模拟生成的专员资料。 |
| `Notice` | `string?` | `null` | 模拟产生的最新实时区域通知。 |
| `IsPlaying` | `bool` | `false` | 模拟时间线是否正在推进。 |
| `IsWaiting` | `bool` | `false` | 模拟是否处于等待用户交互的暂停状态。 |

### `AgentHandoffStage` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Assistant` | `0` | AI 助手作答阶段，可显示 `"Talk to a person"` 入口。 |
| `Transferring` | `1` | 交接卡片展示上下文摘要、`ReplyEstimate` 与 `Cancel`。 |
| `Human` | `2` | `Connected` 的兼容别名。 |
| `Connected` | `2` | 人类专员已接受转接并加入对话。 |
| `Resolved` | `3` | 专员已解决并关闭本次支持会话。 |
| `Unavailable` | `4` | 暂无专员接听转接，卡片可显示 `Try again`。 |

### `AgentHandoffSummary` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Issue` | `string` | `—` | 一到两句话概括客户问题。 |
| `Fields` | `List<AgentHandoffSummaryField>` | `—` | 展示在问题摘要下方的键值对上下文行。 |

### `AgentHandoffSummaryField` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 左侧显示字段名称（如 `"Invoice"`）。 |
| `Value` | `string` | `—` | 右侧显示字段内容（如 `"#INV-4821 · $240 duplicate"`）。 |

### `AgentHandoffTyping` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 不显示任何正在输入提示。 |
| `Assistant` | `1` | 显示 1.8 秒微光闪烁的 `"Thinking"` 行。 |
| `Agent` | `2` | 显示专员的三个错峰 6 px 呼吸输入圆点。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理、分段淡入与时间线行进光束。 |
| `Reduced` | `1` | 减弱动效：快速交叉淡化，无空间位移与旋转。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

## 相关组件

- [Chat thread](/arc/chat-thread)：不含人工转接卡片的多轮聊天线程视图。
- [Agent timeline](/arc/agent-timeline)：按时间轴记录多智能体步骤、耗时与 token 的甘特图。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent status](/arc/agent-status)：紧凑型实时智能体活动状态胶囊。
- [Support conversation](/arc/support-conversation)：完整的客服对话页面布局。

## 源码

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentHandoff.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
