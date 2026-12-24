---
title: "收件箱分拣"
summary: "面向高频客服清零的快速分拣工作台：支持单键或点选归档、稍后处理、分配、加标签与批量勾选，底部提示条可随时撤销操作，同时集成消息时间线、双模式回复框与客户计费上下文栏。"
---

<Demo name="Inbox triage" />

## 何时使用

`InboxTriage` 是专为快速清零（Inbox Zero）设计的 Fieldnote 整页客服收件箱工作台。它将左侧队列与团队负载侧边栏（`Inbox`、`Mine`、`Unassigned`、`Snoozed`、`Resolved` 及按客服成员筛选）、基于 60fps `DrawingSurface` 的高性能工单列表（带 SLA 倒计时、渠道/优先级标签与批量复选框）、中间消息时间线与回复/内部备注双模式编辑器（支持 `/` 快捷回复模板），以及右侧客户计费/重复扣费与关联工程 Issue 上下文面板整合于一体，并为每一步分拣动作提供可撤销提示条。

- **高频客服工单队列**：支持按 `All`、`Unread`、`At risk` 筛选以及按 `Newest`、`Waiting longest`、`Reply due first` 排序，并用单键完成单个或批量工单的解决、推迟与指派。
- **账户与工程联动的客户支持**：在同一视图内直接查看客户 MRR、席位数、重复扣款提示与一键退款入口、关联 GitHub Issue 状态以及历史工单。
- **键盘优先、随时可撤销的操作流**：使用 `J`/`K` 浏览工单、`X` 批量勾选、`E` 解决、`H` 延后、`A` 分配给自己，误操作时直接点击底部撤销条还原。

## 何时不用

- **聚焦单条复杂会话与实时活动流**：需要内嵌日历截图预览卡、客户档案/活动分栏与帮助文章插入器时，请使用 [Support conversation](/arc/support-conversation)。
- **仅需独立滑动操作列表项**：自行搭建页面布局时可使用基础区块 [Swipe actions](/arc/swipe-actions)。
- **纯只读的系统通知汇总**：无多人协同指派与 SLA 队列需求时，请使用 [Notification center](/arc/activity-notification-center)。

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

<InboxTriage Title="Fieldnote Support"
             CurrentAgentId="hannah" />
```

### C# 示例

```csharp
using System;
using AwA.Arc.Blocks;

var inbox = new InboxTriage
{
    Title = "Support Triage",
    CurrentAgentId = "jordan",
    OnConversationsChange = threads => Console.WriteLine($"Updated queue: {threads.Count} threads"),
};
```

### 结构与状态

1. **工作区与队列侧边栏**：支持切换工作区、切换当前客服在线状态（`IsAvailable`）、查看各队列实时计数，以及通过团队负载条按成员过滤工单。
2. **工单列表头与 `DrawingSurface` 画布**：提供队列子筛选（`All` / `Unread` / `At risk`）、关键字搜索与 3 种排序（`Newest`、`Waiting longest`、`Reply due first`）；画布使用缓存的 `TextLayout` 高效绘制渠道图标、优先级标识、SLA 剩余时间、标签胶囊与多选复选框。
3. **对话详情与双模式输入区**：按时间线展示客户消息、客服回复与内部备注，支持切换 `Reply` / `Note` 模式、插入预设快捷回复（`DefaultSavedReplies`）、设置稍后提醒预设（`DefaultSnoozeOptions`）及增删工单标签。
4. **右侧客户上下文栏**：展示 `InboxCustomer` 套餐与 MRR 信息、当地时钟、最近与下期账单、重复扣款快捷处理、关联研发 Issue（`InboxLinkedIssue`）以及历史对话记录，支持一键复制邮箱。
5. **可撤销分拣提示条**：每次解决、推迟、指派或批量处理都会展示包含 `Undo` 按钮的提示条（`ToastText`），点击即可无损恢复原队列状态。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 在列表中切换工单时，画布上的当前激活高亮带（`_activeBandY`）通过 60fps 平滑弹簧移动到位，静止后自动停止帧调度。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 播放高亮弹簧与提示条/抽屉动画，**Reduced** 退化为温和淡入淡出，**Off** 立即应用所有更改。

## 无障碍与键盘

- **角色与实时播报**：队列导航具备 `aria-current`，状态开关使用 `aria-pressed`，所有解决、推迟、指派、撤销、多选与队列切换均向 `role="status"`、`aria-live="polite"` 实时播报区发送反馈。
- **多维度状态提示**：工单优先级（`urgent`、`high`、`normal`、`low`）、SLA 紧急度、未读标记与消息渠道（`email`、`chat`、`github`、`x`）均同时搭配文字标签与矢量图标区分。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `J` / `ArrowDown` | 选中列表中的下一条对话。 |
| `K` / `ArrowUp` | 选中列表中的上一条对话。 |
| `E` | 解决/归档当前或已批量勾选的进行中工单（若已解决或延后则重新打开）。 |
| `H` | 将当前或已批量勾选的进行中工单推迟到明天处理。 |
| `A` | 将当前或已批量勾选的工单指派给 `CurrentAgentId`。 |
| `X` | 切换当前工单的批量选择复选框。 |
| `R` | 聚焦底部输入区并切换至公开回复（`Reply`）模式。 |
| `N` | 聚焦底部输入区并切换至内部备注（`Note`）模式。 |
| `?` | 打开或关闭键盘快捷键帮助弹窗。 |
| `Escape` | 依次关闭下拉菜单或快捷键弹窗、清空批量勾选，或退出窄屏对话详情页。 |

## API 参考

`InboxTriage` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Fieldnote"` | 显示在工作区切换器与根标签中的名称。 |
| `Workspace` | `string` | `"Fieldnote"` | `Title` 的别名属性。 |
| `CurrentAgentId` | `string` | `"hannah"` | 当前登录的客服人员 ID，用于 `Mine` 队列过滤与快捷键 `A` 快速指派。 |
| `DefaultConversations` | `IReadOnlyList<InboxConversation>?` | `null` | 可选的初始工单列表；为 `null` 时加载默认 16 条 Fieldnote 示例对话。 |
| `Customers` | `IReadOnlyList<InboxCustomer>` | `12 items` | 展示在右侧上下文面板的客户目录数据。 |
| `Agents` | `IReadOnlyList<InboxAgent>` | `4 items` | 可用于指派和展示团队负载的客服人员列表。 |
| `Tags` | `IReadOnlyList<InboxTag>` | `5 items` | 可附加到对话上的标签分类体系。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnConversationsChange` | `Action<IReadOnlyList<InboxConversation>>?` | `null` | 对话集合发生任何变更（分拣、回复、指派或撤销）时触发。 |
| `OnReady` | `Action<InboxTriage>?` | `null` | 挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到外层容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveConversationId` | `string?` | `not extracted` | 只读当前打开的对话 ID，无选中时为 `null`。 |
| `ActiveFilter` | `string` | `not extracted` | 只读队列子筛选状态（`"all"`、`"unread"` 或 `"risk"`）。 |
| `ActiveQueue` | `string` | `not extracted` | 只读当前激活的侧边栏队列（`"inbox"`、`"mine"`、`"unassigned"`、`"snoozed"`、`"resolved"` 或 `"agent-<id>"`）。 |
| `ComposerMode` | `string` | `not extracted` | 只读当前输入区模式（`"reply"` 或 `"note"`）。 |
| `Conversations` | `IReadOnlyList<InboxConversation>` | `not extracted` | 只读工作区内的全部对话集合。 |
| `HasToast` | `bool` | `not extracted` | 只读标志，指示当前是否显示分拣提示条。 |
| `IsAvailable` | `bool` | `not extracted` | 只读当前客服在线接单开关状态。 |
| `IsEmailCopied` | `bool` | `not extracted` | 只读标志，指示客户邮箱是否处于已复制提示状态。 |
| `IsShortcutsOpen` | `bool` | `not extracted` | 只读标志，指示快捷键弹窗是否处于打开状态。 |
| `IsSignedOut` | `bool` | `not extracted` | 只读标志，指示是否处于退出登录状态页面。 |
| `SearchQuery` | `string` | `not extracted` | 只读当前搜索筛选文本。 |
| `SelectedConversationIds` | `IReadOnlyCollection<string>` | `not extracted` | 只读当前通过复选框批量选中的对话 ID 集合。 |
| `SortBy` | `string` | `not extracted` | 只读当前排序键（`"newest"`、`"oldest"` 或 `"sla"`）。 |
| `ToastText` | `string?` | `not extracted` | 只读当前提示条消息文本，无提示时为 `null`。 |
| `VisibleConversations` | `IReadOnlyList<InboxConversation>` | `not extracted` | 只读经过当前队列、搜索与排序过滤后的可见对话列表。 |
| `WorkspaceId` | `string` | `not extracted` | 只读当前激活的工作区 ID。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `InboxAgent`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 客服人员稳定唯一 ID。 |
| `Name` | `string` | `—` | 显示在侧边栏、指派菜单与消息头部的客服姓名。 |
| `Role` | `string` | `—` | 客服岗位职称（例如 `"Support lead"`）。 |
| `Away` | `string?` | `null` | 可选的离开状态说明（例如 `"Back at 2 PM"`）。 |

### `InboxConversation`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 对话线程稳定唯一标识符。 |
| `CustomerId` | `string` | `—` | 关联的 `InboxCustomer` 客户 ID。 |
| `Subject` | `string` | `—` | 显示在列表卡片与对话顶部的工单主题。 |
| `Channel` | `string` | `—` | 来源渠道（`"email"`、`"chat"`、`"github"` 或 `"x"`）。 |
| `Status` | `string` | `—` | 对话状态（`"open"`、`"snoozed"` 或 `"resolved"`）。 |
| `Priority` | `string` | `—` | 优先级（`"urgent"`、`"high"`、`"normal"` 或 `"low"`）。 |
| `Tags` | `IReadOnlyList<string>` | `—` | 关联到 `Tags` 的标签 ID 列表。 |
| `AssigneeId` | `string?` | `null` | 当前指派的 `InboxAgent` ID，未指派时为 `null`。 |
| `Unread` | `bool` | `—` | 是否在队列中标为未读。 |
| `Age` | `int` | `—` | 用于 `Newest` / `Waiting longest` 排序的相对分钟数。 |
| `Time` | `string` | `—` | 列表卡片上展示的相对时间字符串。 |
| `Messages` | `IReadOnlyList<InboxThreadMessage>` | `—` | 按时间顺序排列的消息与内部备注列表。 |
| `SlaMinutes` | `int?` | `null` | 可选的剩余 SLA 分钟数，用于紧迫度徽章与 `sla` 排序。 |
| `SnoozedUntil` | `string?` | `null` | 当 `Status` 为 `"snoozed"` 时显示的恢复提醒时间文案。 |
| `ResolvedAt` | `string?` | `null` | 当 `Status` 为 `"resolved"` 时的解决时间戳。 |
| `Issue` | `InboxLinkedIssue?` | `null` | 可选的关联工程研发 Issue。 |
| `Refunded` | `bool` | `false` | 标记该工单关联的重复扣款是否已完成退款。 |

### `InboxCustomer`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 客户稳定唯一 ID。 |
| `Name` | `string` | `—` | 客户完整姓名。 |
| `Email` | `string` | `—` | 支持一键复制的客户联系邮箱。 |
| `Company` | `string` | `—` | 客户所属公司或组织名称。 |
| `Plan` | `string` | `—` | 订阅套餐及付费周期。 |
| `Seats` | `int` | `—` | 客户账号当前购买的席位数。 |
| `Mrr` | `int` | `—` | 客户月度经常性收入（美元）。 |
| `Since` | `string` | `—` | 客户加入或首付日期标签。 |
| `Location` | `string` | `—` | 客户所在城市或地区。 |
| `LocalTime` | `string` | `—` | 客户所在地当前时间。 |
| `LastInvoice` | `string` | `—` | 最近一次账单支付摘要文案。 |
| `NextInvoice` | `string` | `—` | 下一期账单日期标签。 |
| `DuplicateCharge` | `int?` | `null` | 可选的重复扣费金额，用于触发快捷退款操作。 |
| `History` | `IReadOnlyList<InboxCustomerHistory>?` | `null` | 可选的该客户历史工单摘要列表。 |

### `InboxCustomerHistory`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Subject` | `string` | `—` | 历史对话工单的主题。 |
| `Date` | `string` | `—` | 历史对话发生日期。 |

### `InboxLinkedIssue`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Repo` | `string` | `—` | 跟踪该问题的代码仓库名称。 |
| `Number` | `int` | `—` | Issue 编号（展示为 `#<Number>`）。 |
| `Title` | `string` | `—` | 显示在客户上下文面板中的 Issue 标题。 |
| `State` | `string` | `—` | Issue 当前状态（`"open"`、`"in progress"` 或 `"closed"`）。 |

### `InboxTag`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `InboxConversation.Tags` 引用的标签唯一 ID。 |
| `Label` | `string` | `—` | 标签胶囊中显示的文本。 |
| `Tone` | `string` | `—` | 标签胶囊使用的语义色调键。 |

### `InboxThreadMessage`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 消息条目的稳定 ID。 |
| `Kind` | `string` | `—` | 消息类型（`"customer"`、`"agent"`、`"note"` 或 `"system"`）。 |
| `Body` | `string` | `—` | 消息或内部备注的正文内容。 |
| `Time` | `string` | `—` | 消息时间线上的时间戳文案。 |
| `AuthorId` | `string?` | `null` | 客服回复与内部备注对应的 `InboxAgent` ID。 |

## 相关组件

- [Support conversation](/arc/support-conversation)：聚焦单条复杂会话、内嵌附件预览与客户活动流的客服对话工作台。
- [Help center](/arc/help-center)：带内容工作室与读者反馈的知识库工作台。
- [Docs site](/arc/docs-site)：开发者 API 参考文档门户。
- [Swipe actions](/arc/swipe-actions)：可独立使用的左滑/右滑操作行组件。

## 源码

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/InboxTriage.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
