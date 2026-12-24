---
title: "客服对话工作台"
summary: "面向客服坐席的单客户深度对话界面：整合队列与待回复侧边栏、支持截图灯箱与内部备注的对话画布、带快捷回复与帮助文章挂载的双模式输入区，以及含关联应用和历史记录的客户上下文面板。"
---

<Demo name="Support conversation" />

## 何时使用

`SupportConversation` 是面向单条客户工单深度处理的 Kitewing 整页客服工作台。它将左侧队列文件夹与按 SLA 排序的 `Waiting on you` 列表、一块渲染完整对话流（含客户气泡、坐席回复、带 `@mention` 高亮的琥珀色内部备注、可点击放大的矢量日历截图卡、关联帮助文章与附件）的 60fps `DrawingSurface` 画布、支持 `/` 宏模板与文章插入的 Reply/Note 双模式输入区，以及右侧客户档案与活动流面板无缝集成在一起。

- **帮助台与多坐席协作处理**：在同一工单中完成指派、推迟、星标优先级切换与关闭/重开流转（支持 `OnSend`、`OnResolve` 回调及关闭/推迟后的撤销提示）。
- **依赖上下游系统信息的复杂排查**：一站式查看客户套餐、席位、浏览器与最近访问页面、Google Calendar 同步状态、Stripe 账单、关联工程 Issue 开关以及可按 Product/Billing 过滤的活动事件。
- **高效率模板回复与知识库联动**：在公开回复（`Reply`）与内部备注（`Note`）之间安全切换，输入 `/` 呼出 `{first}` 变量替换的常用回复，或直接挂载帮助中心文章与文件附件。

## 何时不用

- **以快速批量清零为主的收件箱队列**：需要多选批量归档、延后与分拣时，请使用 [Inbox triage](/arc/inbox-triage)。
- **客户端网页内的嵌入式客服浮窗**：请使用面向终端用户的 [Support widget](/arc/support-widget)。
- **无工单队列与客户档案的纯聊天消息流**：请直接使用基础区块 [Chat thread](/arc/chat-thread)。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与 Support 屏幕控件样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<SupportConversation Workspace="Kitewing"
                     CurrentAgentId="jordan"
                     DefaultConversationId="c4821"
                     TicketId="#4821" />
```

### C# 示例

```csharp
using System;
using AwA.Arc.Blocks;

var conversation = new SupportConversation
{
    Workspace = "Kitewing",
    CurrentAgentId = "jordan",
    DefaultConversationId = "c4821",
    OnSend = text => Console.WriteLine($"Sent reply: {text}"),
    OnResolve = closed => Console.WriteLine(closed ? "Ticket closed" : "Ticket reopened"),
};
```

### 结构与状态

1. **工作区与等待队列侧边栏**：包含收件箱文件夹（`Your inbox`、`Mentions`、`Unassigned`、`All open`、`Snoozed`、`Closed`）、团队分队列（`Scheduling`、`Billing`、`Messaging`）以及按等待时长排序的 `Waiting on you` 工单列表。
2. **顶部工单操作栏**：提供上/下一单步进、工单号（`TicketId`）与主题、可点击切换的优先级星标、`Assign`、`Snooze`、`Close`/`Reopen` 以及 `?` 快捷键弹窗开关。
3. **对话时间线 `DrawingSurface`**：渲染日期分隔线、系统状态事件、客户与坐席消息气泡、带 `@mention` 高亮的内部备注、内嵌矢量日历截图卡（点击开启大图灯箱）、帮助文章卡片及附件列表。
4. **Reply / Note 双模式输入区**：在公开回复与仅团队可见备注之间切换；输入 `/` 触发常用回复（`DefaultSavedReplies`），并通过底部工具栏挂载帮助文章（`DefaultHelpArticles`）或附件。
5. **右侧客户档案与活动流面板**：提供 `Profile` 与 `Activity`（`All` / `Product` / `Billing`）标签页、Google Calendar 同步卡片、Stripe 支付卡片、关联 Issue 开关、可折叠历史工单列表与可编辑客户备注。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 发送新回复或添加内部备注时，新条目在 `DrawingSurface` 中平滑进入（`_itemEnterCur`），切换优先级标识时触发弹簧过渡（`_priorityAnimCur`），动画完成后立即停止帧调度。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 播放入场弹簧与抽屉/浮层过渡，**Reduced** 改为温和淡入淡出，**Off** 立即到位。

## 无障碍与键盘

- **角色与实时播报**：队列菜单使用 `aria-current`，浮层与折叠区块使用 `aria-expanded`；切换工单、发送回复、推迟、指派与撤销操作均通过 `role="status"`、`aria-live="polite"` 播报。
- **防误发语义区分**：公开回复与内部备注不仅使用不同背景与边框，还在状态与输入标签上明确区分（`Reply` 与 `Note`），降低误向客户发送内部讨论的风险。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `J` / `ArrowDown` | 切换到等待队列/当前列表中的下一条对话。 |
| `K` / `ArrowUp` | 切换到上一条对话。 |
| `R` | 在未关闭工单时切换输入区至公开回复（`Reply`）模式。 |
| `N` | 在未关闭工单时切换输入区至内部备注（`Note`）模式。 |
| `E` | 关闭当前打开的工单，或重开已关闭的工单（附带撤销提示）。 |
| `S` | 当工单处于打开状态时，呼出推迟时间选择弹层。 |
| `A` | 呼出坐席指派选择弹层。 |
| `?` | 打开或关闭键盘快捷键帮助弹窗。 |
| `Escape` | 依次关闭图片灯箱、快捷键弹窗、当前打开的下拉弹层，或窄屏队列/客户信息抽屉。 |

## API 参考

`SupportConversation` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Workspace` | `string` | `"Kitewing"` | 侧边栏切换器中显示的工作区名称。 |
| `CurrentAgentId` | `string` | `"jordan"` | 当前登录客服 ID（默认 `"jordan"` 即 Jordan Reyes）。 |
| `DefaultConversationId` | `string` | `"c4821"` | 挂载时默认打开的对话工单 ID。 |
| `TicketId` | `string` | `"#4821"` | 可选的工单展示编号覆盖值。 |
| `Subject` | `string` | `"Appointments show up twice in Google Calendar"` | 可选的初始工单主题覆盖值。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnSend` | `Action<string>?` | `null` | 发送面向客户的公开回复时触发，参数为回复正文。 |
| `OnResolve` | `Action<bool>?` | `null` | 关闭（`true`）或重开（`false`）工单时触发。 |
| `OnReady` | `Action<SupportConversation>?` | `null` | 组件挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到外层根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveConversation` | `SupportTicket?` | `not extracted` | 只读当前打开的 `SupportTicket` 对象，无选中时为 `null`。 |
| `ActiveConversationId` | `string` | `not extracted` | 只读当前激活对话的 ID。 |
| `ActiveCustomer` | `SupportCustomer?` | `not extracted` | 只读当前对话关联的 `SupportCustomer` 对象，或 `null`。 |
| `ActiveNavId` | `string` | `not extracted` | 只读当前激活的侧边栏文件夹或团队队列 ID。 |
| `ActivityFilter` | `string` | `not extracted` | 只读客户 Activity 标签页的筛选类型（`"all"`、`"product"` 或 `"billing"`）。 |
| `AttachedArticleId` | `string?` | `not extracted` | 只读当前草稿暂存的帮助文章 ID，未挂载时为 `null`。 |
| `AttachedFiles` | `IReadOnlyList<SupportAttachment>` | `not extracted` | 只读当前草稿暂存的附件列表。 |
| `ComposerMode` | `string` | `not extracted` | 只读当前输入区模式（`"reply"` 或 `"note"`）。 |
| `Conversations` | `IReadOnlyList<SupportTicket>` | `not extracted` | 只读工作区内全部对话工单列表。 |
| `CustomerTab` | `string` | `not extracted` | 只读右侧客户面板激活标签页（`"profile"` 或 `"activity"`）。 |
| `Customers` | `IReadOnlyList<SupportCustomer>` | `not extracted` | 只读工作区客户档案列表。 |
| `DraftText` | `string` | `not extracted` | 只读当前对话草稿中尚未发送的文本内容。 |
| `HasUndoToast` | `bool` | `not extracted` | 只读标志，指示当前是否显示可撤销提示条。 |
| `IsActiveCustomerIssueLinked` | `bool` | `not extracted` | 只读标志，指示当前客户的工程 Issue 是否处于关联状态。 |
| `IsAgentAway` | `bool` | `not extracted` | 只读标志，指示当前客服是否处于离开状态。 |
| `IsLightboxOpen` | `bool` | `not extracted` | 只读标志，指示截图预览灯箱是否打开。 |
| `IsShortcutsOpen` | `bool` | `not extracted` | 只读标志，指示快捷键帮助弹窗是否打开。 |
| `OpenPopover` | `string?` | `not extracted` | 只读当前打开的顶部或输入区弹层标识（`"assign"`、`"snooze"`、`"saved"`、`"article"`），未打开时为 `null`。 |
| `ToastMessage` | `string?` | `not extracted` | 只读当前提示条消息文本，无提示时为 `null`。 |
| `VisibleConversations` | `IReadOnlyList<SupportTicket>` | `not extracted` | 只读符合当前 `ActiveNavId` 条件的工单列表。 |
| `WaitingQueue` | `IReadOnlyList<SupportTicket>` | `not extracted` | 只读按 SLA 等待时长排序的待回复工单队列。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `SupportActivityItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 客户活动事件唯一标识符。 |
| `Kind` | `string` | `—` | 活动事件图标类型（如登录、同步或账单）。 |
| `Text` | `string` | `—` | 显示在 Activity 标签页中的活动描述文案。 |
| `When` | `string` | `—` | 相对或格式化时间戳字符串。 |
| `Group` | `string` | `—` | 活动过滤分组键（`"product"` 或 `"billing"`）。 |

### `SupportAttachment`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 附件胶囊上展示的文件名称。 |
| `Size` | `string` | `—` | 格式化的文件大小文案（例如 `"42 KB"`）。 |

### `SupportCalendarApp`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 已连接的日历应用或日历名称。 |
| `Synced` | `string` | `—` | 最近一次同步时间或状态文案。 |

### `SupportConversationItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 时间线条目稳定 ID。 |
| `Kind` | `string` | `—` | 条目类型（`"divider"`、`"event"`、`"message"` 或 `"note"`）。 |
| `Text` | `string` | `—` | 消息正文或分隔/系统事件标签文本。 |
| `Time` | `string?` | `null` | 可选的显示在消息或备注旁的时间戳。 |
| `From` | `string?` | `null` | 当 `Kind` 为 `"message"` 时的发送方角色（`"customer"` 或 `"agent"`）。 |
| `Author` | `string?` | `null` | 回复或内部备注的客服作者姓名或 ID。 |
| `Status` | `string?` | `null` | 可选的送达或已读状态文本。 |
| `ImageName` | `string?` | `null` | 可选的内嵌矢量截图文件名，点击可打开灯箱。 |
| `ImageSize` | `string?` | `null` | 可选的截图尺寸或大小标签。 |
| `ArticleId` | `string?` | `null` | 可选的附带帮助文章 ID。 |
| `Attachments` | `IReadOnlyList<SupportAttachment>?` | `null` | 可选的附加文件列表。 |

### `SupportCustomer`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 客户稳定唯一 ID。 |
| `Name` | `string` | `—` | 客户完整姓名。 |
| `Email` | `string` | `—` | 客户联系邮箱。 |
| `Company` | `string` | `—` | 客户所属公司名称。 |
| `Role` | `string` | `—` | 客户职位头衔。 |
| `City` | `string` | `—` | 客户所在城市名称。 |
| `LocalTime` | `string` | `—` | 显示在档案面板中的客户当地时刻。 |
| `Online` | `bool` | `—` | 指示客户当前是否显示在线状态圆点。 |
| `Phone` | `string` | `—` | 客户联系电话。 |
| `Plan` | `string` | `—` | 客户当前订阅方案名称。 |
| `Price` | `string` | `—` | 格式化的订阅费用文案。 |
| `Seats` | `string` | `—` | 格式化的席位数量描述。 |
| `Since` | `string` | `—` | 客户注册或起始订阅日期。 |
| `Browser` | `string` | `—` | 会话检测到的浏览器环境信息。 |
| `LastPage` | `string` | `—` | 客户最近访问的应用路由路径。 |
| `Tags` | `IReadOnlyList<string>` | `—` | 客户档案上挂载的分组标签列表。 |
| `Note` | `string` | `—` | 可在右侧面板中编辑保存的团队客户备注。 |
| `Calendar` | `SupportCalendarApp?` | `null` | 可选的 Google Calendar 集成同步卡片数据。 |
| `Stripe` | `SupportStripeApp?` | `null` | 可选的 Stripe 计费集成卡片数据。 |
| `Issue` | `SupportLinkedIssue?` | `null` | 可选的关联工程研发 Issue。 |
| `Past` | `IReadOnlyList<SupportPastConversation>` | `—` | 可折叠展开的过往已解决对话列表。 |
| `Activity` | `IReadOnlyList<SupportActivityItem>` | `—` | 展示在 Activity 标签页中的产品与计费事件流。 |

### `SupportLinkedIssue`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 工程单编号（例如 `"ENG-412"`）。 |
| `Title` | `string` | `—` | 问题摘要标题。 |
| `State` | `string` | `—` | 关联研发单的当前流转状态。 |
| `Owner` | `string` | `—` | 负责该问题的工程师姓名。 |

### `SupportPastConversation`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 历史对话的唯一 ID。 |
| `Subject` | `string` | `—` | 历史工单主题。 |
| `Date` | `string` | `—` | 历史工单处理日期。 |
| `Summary` | `string` | `—` | 展开后显示的处理结果摘要。 |

### `SupportStripeApp`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stripe 客户编号（例如 `"cus_..."`）。 |
| `LastPayment` | `string` | `—` | 最近一笔扣款记录摘要。 |

### `SupportTicket`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 工单稳定唯一标识符。 |
| `Number` | `int` | `—` | 工单数字序号。 |
| `CustomerId` | `string` | `—` | 关联 `SupportCustomer` 的 ID。 |
| `Subject` | `string` | `—` | 工单主题标题。 |
| `Channel` | `string` | `—` | 工单来源渠道。 |
| `Team` | `string` | `—` | 归属团队队列（`"scheduling"`、`"billing"` 或 `"messaging"`）。 |
| `Status` | `string` | `—` | 工单状态（`"open"`、`"snoozed"` 或 `"closed"`）。 |
| `Assignee` | `string?` | `null` | 当前指派的坐席 ID，未指派时为 `null`。 |
| `Priority` | `bool` | `—` | 是否标记为高优先级星标工单。 |
| `Unread` | `bool` | `—` | 工单是否有未读客户新消息。 |
| `Mention` | `bool` | `—` | 当前坐席是否在内部备注中被 `@mention` 提及。 |
| `Waiting` | `string` | `—` | 队列列表中显示的客户等待时长。 |
| `SnoozedUntil` | `string?` | `null` | 当 `Status` 为 `"snoozed"` 时的推迟唤醒时间。 |
| `Items` | `IReadOnlyList<SupportConversationItem>` | `—` | 渲染在对话时间线 `DrawingSurface` 中的有序条目集合。 |

## 相关组件

- [Inbox triage](/arc/inbox-triage)：面向批量快速处理工单的客服分拣收件箱。
- [Help center](/arc/help-center)：帮助中心内容工作室与客户站点。
- [Docs site](/arc/docs-site)：开发者 API 文档门户。
- [Chat thread](/arc/chat-thread)：独立的消息流与输入区组件。
- [Support widget](/arc/support-widget)：嵌入产品页面角落的自助客服浮窗。

## 源码

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/SupportConversation.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
