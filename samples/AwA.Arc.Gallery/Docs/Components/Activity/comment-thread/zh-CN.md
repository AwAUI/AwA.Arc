---
title: "评论线程"
summary: "支持头像、时间戳、嵌套回复导轨、表情回应、@提及与行内编辑的讨论串组件。"
---

<Demo name="Interactive review thread" />

## 何时使用

`CommentThread` 用于附着在单个对象上的结构化讨论——例如设计稿画框、文档条款、拉取请求或支持工单。每条评论沿可悬停高亮的连接导轨展开嵌套回复，支持表情回应、原位编辑、带确认与撤销的删除、`@提及` 自动补全、排序与筛选，并在达成结论后折叠为紧凑的已解决胶囊标签。

- **页面或组件的设计评审**：设计师与工程师围绕间距、文案或视觉细节展开讨论；回复嵌套在对应评论下，问题解决后直接折叠归档并保留决策上下文。
- **文档条款或技术方案批注**：审阅人针对具体章节发表意见并用 `@` 提及负责人，让待办与上下文留在正文旁。
- **工单或故障排查讨论**：值班人员梳理根因、用表情快速表态，并将已解决的分支折叠起来，必要时可随时重新打开。
- **分析指标旁的数据答疑**：业务方询问指标波动原因，分析师在紧邻图表的数据线程中直接答复。

## 何时不用

- **在线参与者之间的实时多轮聊天**：请使用 [对话线程（Chat thread）](/arc/chat-thread)，它面向实时消息流与流式输出，而非嵌套批注。
- **跨多个对象的按时间顺序排列的活动流**，例如构建、部署或审计日志：请使用 [时间线（Timeline）](/arc/timeline)。
- **只需要带 `@提及` 自动补全的独立输入框**：请使用 [提及输入框（Mention input）](/arc/mention-input)。
- **无需他人回复的单条静态备注**：请直接使用 [多行文本框（Textarea）](/arc/textarea)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<CommentThread Title="Hero headline & mobile typography"
               ThreadComments="@_comments"
               CurrentUser="@_me"
               People="@_people"
               Sort="CommentThreadSort.Oldest"
               ShowToolbar="true"
               ShowResolved="true"
               OnCommentsChanged="@HandleCommentsChanged"
               OnResolvedChanged="@HandleResolvedChanged" />
```

### 命令式 C# 用法

```csharp
var mina = new CommentAuthor("u-mina", "Mina Park", role: "Design");
var you = new CommentAuthor("u-you", "Alex Rivera", role: "Author");

var thread = new CommentThread
{
    Title = "价格表间距评审",
    CurrentUser = you,
    People = [you, mina],
    ShowToolbar = true,
    ThreadComments =
    [
        new ThreadComment("c-1", mina, "移动端副标题字距能否再收紧一些？@Alex Rivera", "2h")
        {
            Reactions = [new CommentReaction("👍", ["u-you"])],
            Replies =
            [
                new ThreadComment("c-1-1", you, "窄视口下已调整为 -0.02em。", "1h"),
            ],
        },
    ],
    OnCommentsChanged = (nextTree, change) => PersistChange(change),
    OnResolvedChanged = resolved => SaveResolvedState(resolved),
};
```

## 示例

### 懒加载按需子树与折叠分支

通过 `InitialCollapsedIds` 折叠的回复分支、未打开的行内编辑表单、表情选择器与删除确认行在展开前完全不会挂载节点，使大型多分支讨论保持轻量且零空闲定时器开销。

<Demo name="Lazy on-demand subtrees & collapsed branches" />

### 本地化与紧凑兼容模式

覆盖 `Labels`（`CommentThreadLabels`）可翻译全部可见文案、无障碍名称与复数格式器；也可以直接传入旧版 `CommentItem` 列表与 `OnReply` 回调实现零成本迁移兼容。

<Demo name="Localization & compact legacy mode" />

## 结构与状态

### 结构

1. **页眉与工具栏**：渲染 `Title`、评论/参与人数统计、可选 `ShowToolbar` 控件（`Oldest` / `Newest` / `Top` 排序胶囊与 `Show resolved` 筛选），以及 `Resolve` 按钮。当 `IsResolved` 为 `true` 时，页眉会变形为紧凑的 22 px 圆角已解决胶囊，附带参与者头像堆叠与 `Reopen` 按钮。
2. **评论行**：确定性 OKLCH 首字母头像（或 `Avatar` 图片地址）、作者姓名、可选 `Role` 徽标、相对或预格式化时间戳（`CreatedAt` / `CreatedAtUtc`），以及 `IsEdited` 为 `true` 时的 `"· edited"` 标记。
3. **提及高亮正文**：识别正文中匹配 `People` 的 `@全名` 片段并以中等字重强调显示。
4. **保留式 `DrawingSurface` 连接导轨**：悬停或点击纵向回复导轨时高亮整条分支，并支持折叠或展开嵌套子回复。
5. **按需挂载的行内操作**：回复、表情选择器开关，以及仅在 `Author.Id == CurrentUser.Id` 时显示的编辑与删除（删除后可配合 `EnableUndoDelete` 显示行内撤销横幅）。
6. **底部输入区**：随输入内容增高，输入 `@` 时弹出按姓名词首匹配的补全列表，并支持针对主楼层或当前 `ReplyingToId` 回复目标提交。

### 持久化与命令式控制

- 每次变更都会生成一棵新的不可变 `IReadOnlyList<ThreadComment>` 树，并通过 `OnCommentsChanged(nextTree, change)` 抛出离散的 `CommentThreadChange`（`Reply`、`Edit`、`Delete`、`React` 或 `Resolve`），无需手动比对整棵树即可持久化单次操作。
- 可通过 `OnReady` 获取组件实例并调用命令式 API：`Resolve()`、`Reopen()`、`ReplyTo(id)`、`CancelReply()`、`BeginEdit(id)`、`SaveEdit(id, body)`、`DeleteComment(id)`、`UndoDelete()` 与 `ToggleReaction(id, emoji)`。
- 诊断与测试可读取只读属性 `SubtreeStats`、`BuildCount`、`HasActiveAnimationTimer`、`EffectiveComments`、`IsThreadResolved`、`ReplyingToId` 与 `ActiveSort`。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 在渲染前务必设置 `CurrentUser`，确保编辑与删除按钮仅对当前用户自己的评论开放，同时在服务端再次校验权限。
- 为每条 `ThreadComment` 提供稳定的 `Id`，使展开状态、导轨高亮与行内编辑器在数据刷新时保持锚定。
- 删除含有回复的父评论时应保留占位符（`IsDeleted = true`）而不是连同子回复一起删掉，`DeleteComment` 已自动处理此逻辑。
- 在窄屏或侧栏（`<420 px`）中可开启 `IsNarrow`，将回复缩进收紧为 12 px 并隐藏多余头像占位。

## 动效

- 讨论串折叠为已解决胶囊或重新展开时，会通过 AwAUI 的 `UIClock` 执行命令式样式覆盖过渡，不产生逐帧 DOM 重建，静止时零后台定时器。
- 遵循 `ArcThemeManager.MotionLevel` 与实例级 `MotionLevel`：**Full** 播放平滑的淡入与上移过渡（240 ms），**Reduced** 回退为无位移动效的短淡入（140 ms），**Off** 立即切换最终状态。

## 无障碍与键盘

- **语义角色**：`article`、`group` 与 `region`。
- **ARIA 属性**：可折叠回复按钮带有 `aria-expanded`，装饰性图标与导轨带有 `aria-hidden`，线程区域与纯图标按钮带有 `aria-label`，表情回应与工具栏筛选胶囊带有 `aria-pressed`。
- **已删除占位**：已删除但保留子回复的评论会通过 `Labels.DeletedComment` 暴露安静的无障碍名称，保证子讨论依然可导航。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在页眉操作、评论操作按钮、表情胶囊、回复折叠按钮与底部输入区之间移动焦点。 |
| `@`（在输入区中） | 打开按姓名词首匹配的 `@提及` 建议列表。 |
| `ArrowUp` / `ArrowDown`（在提及列表中） | 上下切换候选 `People` 列表中的人员。 |
| `Enter` 或 `Tab`（在提及列表中） | 将当前高亮人员的 `@全名` 插入输入区。 |
| `Enter` / `Space` | 激活当前聚焦的回复、编辑、删除、表情或分支折叠按钮。 |
| `Escape` | 优先关闭提及建议列表，其次取消当前行内编辑、回复目标、删除确认或表情选择器。 |

## API 参考

`CommentThread` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CurrentUser` | `CommentAuthor` | `You` | 当前登录用户；仅其本人发表的评论会显示编辑和删除操作。 |
| `EnableUndoDelete` | `bool` | `true` | 删除评论后是否显示安静的行内撤销横幅。 |
| `IsNarrow` | `bool` | `false` | 窄布局开关（<420px：12px 回复缩进与紧凑输入区）。 |
| `IsResolved` | `bool` | `false` | 是否将线程折叠为 22px 圆角的已解决胶囊（含参与者堆叠与重新打开按钮）。 |
| `Labels` | `CommentThreadLabels` | `Default` | 自定义本地化文案、复数格式器及所有 `aria-label`。 |
| `MaxDepth` | `int` | `2` | 最大嵌套层级；更深层级的回复会挂载到允许的最深祖先下。 |
| `MotionLevel` | `ArcMotionLevel?` | `Theme default` | 实例级动效级别覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `NowLabel` | `string` | `"Just now"` | 新提交评论显示的时间戳文本。 |
| `Placeholder` | `string` | `"Reply, or @mention someone"` | 底部输入区的占位提示文本。 |
| `ShowComposer` | `bool` | `true` | 是否渲染底部评论输入区。 |
| `ShowHeader` | `bool?` | `null` | 是否渲染页眉（标题、计数、解决按钮）；设置了 `Title`、`ThreadComments` 或 `ShowToolbar` 时默认为 `true`。 |
| `ShowResolved` | `bool` | `true` | 是否在列表中包含单独标记为已解决的评论。 |
| `ShowToolbar` | `bool` | `false` | 是否在页眉中显示排序胶囊与已解决筛选开关。 |
| `Sort` | `CommentThreadSort` | `Oldest` | 顶层评论排序方式：`Oldest`、`Newest` 或 `Top`（按回应+回复数）。 |
| `Title` | `string?` | `null` | 显示在页眉与已解决胶囊上的可选讨论标题。 |
| `Comments` | `IReadOnlyList<CommentItem>` | `Empty` | 向后兼容的旧版评论列表（支持递归 `Replies`）。 |
| `InitialCollapsedIds` | `IReadOnlyCollection<string>?` | `null` | 初始保持折叠状态的评论 ID 集合（展开前不会挂载子树）。 |
| `People` | `IReadOnlyList<CommentAuthor>?` | `null` | `@自动补全` 候选人员列表（默认使用线程参与者加 `CurrentUser`）。 |
| `Reactions` | `IReadOnlyList<string>` | `6 items` | 行内表情选择器提供的表情符号列表。 |
| `ThreadComments` | `IReadOnlyList<ThreadComment>?` | `null` | 不可变富评论树，包含作者、角色、表情、编辑/删除/解决标记与嵌套回复。 |
| `OnCommentsChanged` | `Action<IReadOnlyList<ThreadComment>, CommentThreadChange>?` | `null` | 每次评论变更后触发，携带最新不可变树与离散变更记录。 |
| `OnReady` | `Action<CommentThread>?` | `null` | 组件挂载时调用一次并传入组件实例，用于命令式控制或测试。 |
| `OnReply` | `Action<string, string>?` | `null` | 向后兼容的回复提交回调，参数为 `(parentId, body)`。 |
| `OnResolvedChanged` | `Action<bool>?` | `null` | 线程被标记为已解决或重新打开时触发。 |
| `OnSortChanged` | `Action<CommentThreadSort>?` | `null` | 当前排序方式改变时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `ActiveSort` | `CommentThreadSort` | `Oldest` | 组件暴露的只读当前排序模式。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 调用次数。 |
| `EffectiveComments` | `IReadOnlyList<ThreadComment>` | `[]` | 组件当前生效并渲染的只读评论树。 |
| `HasActiveAnimationTimer` | `bool` | `false` | 只读标志，指示当前是否有命令式微动效定时器正在运行。 |
| `IsThreadResolved` | `bool` | `false` | 组件当前的只读有效已解决状态。 |
| `ReplyingToId` | `string?` | `null` | 输入区当前正在回复的目标评论 ID（未回复特定评论时为 `null`）。 |
| `SubtreeStats` | `CommentThreadSubtreeStats` | `default` | 最近一次构建中已挂载与懒折叠子树的只读统计快照。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与微动效过渡。 |
| `Reduced` | `1` | 减弱动效：使用快速淡入淡出，无位移动画。 |
| `Off` | `2` | 关闭所有动效，状态立即切换。 |

### `CommentAuthor` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的作者标识，用于匹配 `CurrentUser` 权限与表情回应列表。 |
| `Name` | `string` | `—` | 显示姓名（如 `"Mina Park"`），提及语法为 `"@Mina Park"`。 |
| `Avatar` | `string?` | `null` | 可选头像图片地址；为 `null` 时渲染确定性 OKLCH 首字母头像。 |
| `Role` | `string?` | `null` | 显示在作者姓名旁的可选角色徽标（如 `"Design"`、`"Maintainer"`）。 |

### `CommentItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的评论唯一标识。 |
| `Author` | `string` | `—` | 评论作者显示姓名。 |
| `Timestamp` | `string` | `—` | 预格式化的时间展示文本（如 `"2h"`）。 |
| `Body` | `string` | `—` | 纯文本正文；匹配已知人员的 `"@全名"` 会自动高亮。 |
| `Replies` | `IReadOnlyList<CommentItem>?` | `null` | 按从旧到新排列的嵌套子回复列表。 |
| `AuthorId` | `string?` | `null` | 可选作者标识（省略时回退为 `Author`）。 |
| `AuthorRole` | `string?` | `null` | 显示在作者姓名旁的可选角色徽标。 |
| `Avatar` | `string?` | `null` | 可选头像图片地址；为 `null` 时使用确定性 OKLCH 首字母头像。 |
| `CreatedAtUtc` | `DateTimeOffset?` | `null` | 可选 UTC 创建时间，用于相对时间格式化与时间排序。 |
| `IsEdited` | `bool` | `false` | 为 `true` 时在时间戳后显示 `"· edited"`。 |
| `IsDeleted` | `bool` | `false` | 渲染安静的已删除占位，同时保留子回复结构。 |
| `IsResolved` | `bool` | `false` | 标记该评论或子线程为已解决，用于 `ShowResolved` 筛选。 |
| `Reactions` | `IReadOnlyList<CommentReaction>?` | `null` | 附着在该评论上的可选表情回应集合。 |

### `CommentReaction` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Emoji` | `string` | `—` | 表情符号字符串（如 `"👍"`）。 |
| `UserIds` | `IReadOnlyList<string>` | `—` | 点选过该表情的用户 ID 列表。 |

### `CommentThreadChange` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `CommentThreadChangeKind` | `—` | 变更类型（`Reply`、`Edit`、`Delete`、`React` 或 `Resolve`）。 |
| `Id` | `string` | `—` | 新建或被修改评论的 ID。 |
| `Comment` | `ThreadComment?` | `null` | `Reply` 变更时新建的 `ThreadComment` 对象。 |
| `ParentId` | `string?` | `null` | 回复所属父评论 ID（顶层评论为 `null`）。 |
| `Body` | `string?` | `null` | `Edit` 变更后更新的正文内容。 |
| `Emoji` | `string?` | `null` | `React` 变更中被切换的表情符号。 |
| `Added` | `bool` | `false` | 表情回应是否被添加（`true` 添加，`false` 移除）。 |
| `IsResolved` | `bool` | `false` | `Resolve` 变更后的已解决状态。 |

### `CommentThreadChangeKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Reply` | `0` | 提交了一条新的顶层评论或嵌套回复。 |
| `Edit` | `1` | 编辑了已有评论的正文。 |
| `Delete` | `2` | 删除了一条评论（移除叶子节点或转为已删除占位）。 |
| `React` | `3` | 在评论上添加或移除了一个表情回应。 |
| `Resolve` | `4` | 评论或整条线程的已解决状态发生变化。 |

### `CommentThreadLabels` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Thread` | `string` | `"Comment thread"` | 线程容器的无障碍区域名称。 |
| `CommentCount` | `Func<int, string>` | `"{n} comments"` | 页眉评论总数的复数格式化委托。 |
| `PeopleCount` | `Func<int, string>` | `"{n} people"` | 已解决胶囊上参与人数的复数格式化委托。 |
| `Resolve` | `string` | `"Resolve"` | 页眉“解决”按钮文案。 |
| `Resolved` | `string` | `"Resolved"` | 已解决胶囊状态文案。 |
| `Reopen` | `string` | `"Reopen"` | 已解决胶囊上“重新打开”按钮文案。 |
| `Empty` | `string` | `"No comments yet..."` | 没有可见评论时的空状态提示。 |
| `Reply` | `string` | `"Reply"` | 回复评论的操作按钮文案。 |
| `Edit` | `string` | `"Edit"` | 编辑自己评论的操作按钮文案。 |
| `Delete` | `string` | `"Delete"` | 删除自己评论的操作按钮文案。 |
| `Cancel` | `string` | `"Cancel"` | 行内编辑、回复与删除确认的取消按钮文案。 |
| `Send` | `string` | `"Send"` | 发送按钮的无障碍与提示文案。 |
| `Save` | `string` | `"Save"` | 保存行内编辑的提交按钮文案。 |
| `EditComment` | `string` | `"Edit comment"` | 行内编辑输入框的无障碍名称。 |
| `Edited` | `string` | `"edited"` | 已编辑评论时间戳旁显示的后缀标记。 |
| `DeleteConfirm` | `string` | `"Delete this comment?"` | 删除前在行内展示的二次确认提示文案。 |
| `DeletedText` | `string` | `"This comment was deleted"` | 保留子回复时已删除评论的可见占位文案。 |
| `DeletedComment` | `string` | `"Deleted comment"` | 已删除评论占位的无障碍播报名称。 |
| `Undo` | `string` | `"Undo"` | 删除后行内撤销横幅上的按钮文案。 |
| `DeletedBanner` | `string` | `"Comment deleted"` | 删除后撤销横幅显示的提示文案。 |

### `CommentThreadSort` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Oldest` | `0` | 按时间顺序排列（最旧的顶层评论在前，默认）。 |
| `Newest` | `1` | 按时间倒序排列（最新的顶层评论在前）。 |
| `Top` | `2` | 按互动热度排序（总表情数 + 回复数最高者在前）。 |

### `CommentThreadSubtreeStats` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `MountedComments` | `int` | `0` | 当前已挂载到视觉树中的评论节点数。 |
| `CollapsedSubtrees` | `int` | `0` | 当前处于折叠未挂载状态的回复子树数。 |
| `MountedEditors` | `int` | `0` | 当前已挂载的行内编辑表单数（`0` 或 `1`）。 |
| `MountedPickers` | `int` | `0` | 当前已挂载的表情选择器数（`0` 或 `1`）。 |
| `MountedConfirms` | `int` | `0` | 当前已挂载的删除确认提示行数（`0` 或 `1`）。 |
| `MountedReactionBars` | `int` | `0` | 当前渲染出的带回应表情栏数量。 |
| `MountedRails` | `int` | `0` | 当前已挂载的保留式 `DrawingSurface` 连接导轨数量。 |

### `ThreadComment` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的评论唯一标识。 |
| `Author` | `CommentAuthor` | `—` | 作者信息，包含 id、姓名、可选头像与角色。 |
| `Body` | `string` | `—` | 纯文本正文；匹配已知人员的 `"@全名"` 会高亮显示。 |
| `CreatedAt` | `string` | `""` | 显示文本如 `"2h"` 或 `"Sep 18"`；为空时依据 `CreatedAtUtc` 自动计算相对时间。 |
| `CreatedAtUtc` | `DateTimeOffset?` | `null` | 可选 UTC 创建时间，用于相对时间格式化与时间排序。 |
| `IsEdited` | `bool` | `false` | 为 `true` 时在时间戳后显示 `"· edited"`。 |
| `IsDeleted` | `bool` | `false` | 渲染安静的已删除占位，同时保留子回复。 |
| `IsResolved` | `bool` | `false` | 标记该评论或子线程为已解决，用于 `ShowResolved` 筛选。 |
| `Reactions` | `IReadOnlyList<CommentReaction>` | `[]` | 附着在该评论上的表情回应列表。 |
| `Replies` | `IReadOnlyList<ThreadComment>` | `[]` | 按从旧到新排列的嵌套子回复。 |

## 相关组件

- [时间线（Timeline）](/arc/timeline)：带有语义色里程碑节点、连接导轨与时间戳的纵向活动流。
- [通知中心（Notification center）](/arc/activity-notification-center)：支持分类标签页、未读角标、铃铛弹出层与批量已读的持久化收件箱。
- [对话线程（Chat thread）](/arc/chat-thread)：面向多轮实时问答与流式输出的对话列表。
- [提及输入框（Mention input）](/arc/mention-input)：单独使用的带 `@提及` 补全的输入框。

## 源码

- `src/AwA.Arc.Extras/Activity/CommentThread.cs`
- NuGet 包：`AwAUI.Arc`
