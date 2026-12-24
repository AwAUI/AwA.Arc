---
title: "回复反馈 Response feedback"
summary: "AI 回复反馈卡片与独立的 FeedbackActions 操作栏：点踩在行内弹簧展开原因标签与备注抽屉，点赞询问具体优点，提交后绘制感谢对勾动画并自动收回到操作行中。"
---

<Demo name="Interactive Playground" />

## 何时使用

`ResponseFeedback` 提供完整的 AI 回复反馈卡片（可选用户提问气泡、模型标志与名称、回复正文，以及包含 Copy → Check、可选 Regenerate、可选 Share 和点赞/点踩的操作栏）；而 `FeedbackActions` 则是同一套反馈操作栏的独立版本，方便直接嵌入你已有的消息行布局中。点击点踩会在行内展开原因标签和可选备注面板；点击点赞会填充图标并展开正向原因标签；提交后会展示对勾动画与感谢提示（支持可选 `Undo`），随后平滑收拢回操作行。

- **对话、Copilot 与搜索答案的赞/踩评价**：让用户快速对单条 AI 回复表态。
- **结构化质量归因与分流**：收集带标签的负面原因（如不准确、不安全、过于冗长）及补充说明以驱动模型评估。
- **统一的消息操作行**：在单个 36 px 操作条中整合复制、重新生成、分享与评价埋点。

## 何时不用

- **五星或数值型产品/会话评分**：请使用 [Rating](/arc/rating)。
- **社交或团队讨论串中的轻量表情回应**：请使用 [Reactions](/arc/reactions)。
- **产品需求投票或通用问题反馈板**：请使用 [Feedback board](/arc/feedback-board)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与写作控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

配置 `MessageId`、`PromptText`、`ReplyText`（以及可选 `CopyText`），并将 `FeedbackHandler` 接到服务端以分别持久化 `FeedbackStage.Rating`（每次点按赞/踩）和 `FeedbackStage.Details`（提交原因与备注）。若 `FeedbackHandler` 抛出异常，抽屉会保持展开并内联显示错误原因，同时将主按钮切换为 `Try again`。

```xml
@using AwA.Arc.Special.Ai

<ResponseFeedback MessageId="msg_0192"
                  ModelName="Claude Sonnet 4"
                  PromptText="How do I rotate an API key without downtime?"
                  ReplyText="Create a secondary key, roll your services over to it, then revoke the original key."
                  AllowsRegenerate="true"
                  ShowCopyButton="true"
                  RequireSelectionToSubmit="true"
                  FeedbackHandler="@PersistFeedbackAsync"
                  OnRatingChanged="@(r => LogRating(r))" />
```

```csharp
var card = new ResponseFeedback
{
    MessageId = message.Id,
    ModelName = "Claude Sonnet 4",
    PromptText = message.Prompt,
    ReplyText = message.Reply,
    AllowsRegenerate = true,
    AllowsShare = true,
    AllowUndo = true,
    FeedbackHandler = async (submission, ct) =>
    {
        using var resp = await http.PostAsJsonAsync("/api/feedback", new
        {
            submission.MessageId,
            stage = submission.Stage.ToString(),
            rating = submission.Rating.ToString(),
            submission.Reasons,
            submission.Comment,
        }, ct);
        resp.EnsureSuccessStatusCode();
    },
    OnFeedbackSubmitted = (sub, simulated) => analytics.Track("ai_feedback", sub.Stage, simulated),
    OnRegenerate = () => RegenerateMessage(message.Id),
};
```

### 结构

1. **提问与回复主体**：可选右对齐用户提问气泡（`PromptText`）、16 px `ModelMark` + `ModelName` 模型行与自动换行的 `ReplyText`。
2. **操作栏**：Copy → Check 弹簧形变按钮（`ShowCopyButton`）、带旋转动效的 Regenerate（`AllowsRegenerate`）、可选 Share（`AllowsShare`）、竖向分隔线、`FeedbackActions` 两个 36 px 圆形赞/踩按钮以及右端 `Trailing` 插槽。
3. **行内原因抽屉**：点踩打开 `"What went wrong?"`，提供可选原因标签（`NegativeReasons`）、可选备注框（`AllowComment`、`CommentMaxLength = 1000`）、低调的 `PrivacyNote` 与 `Cancel` / `Submit`；点赞打开 `"What was good?"`（`PositiveReasons` 为空时直接跳过）与 `Skip` / `Send`。
4. **感谢状态**：280 ms 绘入的对勾图标、`"Thanks for your feedback"` + `ThanksMessage`（或模拟提示）以及可选 `Undo` 按钮（`AllowUndo`），停留 `ThanksDuration`（`1.6 s`）后自动收起。

### 独立 FeedbackActions 操作栏

可在你自定义的消息气泡模板中直接使用 `FeedbackActions`，通过 `Leading` 放入前置图标按钮，通过 `Trailing` 在行尾固定时间戳或 token 统计，零多余卡片外框。

<Demo name="Standalone FeedbackActions Bar" />

### 异步持久化与失败重试恢复

`FeedbackHandler` 在 `FeedbackStage.Rating` 与 `FeedbackStage.Details` 阶段均会收到带 `CancellationToken` 的 `FeedbackSubmission`（当抽屉关闭或用户切换赞/踩时自动取消过期请求）。若保存失败，操作栏旁出现内联危险色提示，并将 `Submit` / `Send` 切换为 `Try again`，保留用户已选标签与已输入备注。

<Demo name="Async Persistence & Retry Recovery" />

### 流式输出保护、本地化与设计 Token

当回复仍在流式输出时设置 `IsRatingEnabled="false"`，确保用户只针对完整回答评分。需要强制至少选择一个标签或填写备注后才能提交时，设置 `RequireSelectionToSubmit="true"`。替换 `Labels` 为自定义的 `ResponseFeedbackLabels` 即可本地化全部文案与屏幕阅读器播报。

`ResponseFeedback` 支持 `Class` 与 `Rest`，其保留式绘制面消费 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

全部赞/踩按压弹簧、Copy → Check 形变、抽屉高度弹簧与感谢对勾绘制均运行于单一 `UIClock` 循环，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 原因抽屉展开 / 收起 | 0.24 秒无回弹高度弹簧 + 160 ms 淡入淡出 | 高度立即到位，160 ms 淡入淡出 | 立即切换 |
| 表单切换为感谢状态 | 交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px）+ 高度弹簧 | 120 ms 交叉淡化，高度立即变化 | 立即切换 |
| 按钮填充与按压 | 实心图标 160 ms 淡入；按压缩放到 `0.94` | 相同淡入，不缩放 | 立即切换 |
| 感谢对勾 | 280 ms 单次描边绘制 | 立即显示 | 立即显示 |

## 无障碍与键盘

- **切换按钮与原因分组**：赞/踩按钮暴露 `aria-label`（`"Good response"`、`"Bad response"`）与按下状态；原因标签位于以抽屉标题命名的分组中，选中态反转为实心填充，不依赖颜色传达状态。
- **受控键盘焦点**：通过键盘触发点踩时焦点自动进入首个原因标签；通过键盘提交后焦点移至感谢状态，并在抽屉收拢时将焦点归还触发按钮。
- **礼貌实时播报**：`aria-live="polite"` 区域朗读评分变更、`"Sending"`、感谢提示（`FeedbackHandler` 为 `null` 时说明模拟状态）与错误信息。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过复制、重新生成、分享、点赞、点踩，以及展开后的原因标签、备注输入框和底部按钮。 |
| `Enter` / `Space` | 点按赞/踩（再次按下已激活按钮会清除为 `None`）、切换原因标签或激活 `Submit`、`Send`、`Skip`、`Cancel`、`Undo`、`Try again`。 |
| `Cmd/Ctrl + Enter` | 在备注输入框内直接提交详情反馈。 |
| `Escape` | 关闭展开的原因抽屉并保留当前赞/踩状态，同时将焦点归还触发按钮。 |

## API 参考

`ResponseFeedback` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowComment` | `bool` | `true` | 点踩后是否显示可选备注输入框。 |
| `AllowUndo` | `bool` | `true` | 是否在感谢状态中显示 `Undo` 按钮以撤销反馈并收起。 |
| `AllowsRegenerate` | `bool` | `true` | 是否在操作栏前部显示重新生成按钮。 |
| `AllowsShare` | `bool` | `false` | 是否在操作栏前部显示可选分享按钮。 |
| `CommentMaxLength` | `int` | `1000` | 可选备注输入框允许的最大字符长度。 |
| `CommentPlaceholder` | `string` | `"Add details (optional)"` | 可选备注输入框占位提示文本。 |
| `CopyText` | `string?` | `null` | 点击复制按钮复制的纯文本；为 `null` 时回退使用 `ReplyText`。 |
| `InitialRating` | `FeedbackRating` | `None` | 从存储加载的初始评分状态（`None`、`Up`、`Down`）。 |
| `IsRatingEnabled` | `bool` | `true` | 是否启用赞/踩评分按钮（回复仍在流式输出时可设为 `false`）。 |
| `Labels` | `ResponseFeedbackLabels` | `Default` | 可见标签、占位文本、错误消息与实时播报的完整本地化表。 |
| `MessageId` | `string?` | `"msg-42"` | 每次 `FeedbackSubmission` 载荷中透传的消息标识符。 |
| `ModelMark` | `SvgDocument?` | `null` | 16 px 绘制的模型 24 × 24 描边 SVG 标志；默认为 `Sparkles`。 |
| `ModelName` | `string` | `"Arc Assistant"` | 回复正文上方展示的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `PrivacyNote` | `string?` | `"Feedback is used to improve response quality."` | 显示在 Submit 旁的隐私说明（宽度低于 `400 px` 或设为 `null` 时隐藏）。 |
| `PromptText` | `string?` | `Sample prompt` | 可选的用户提问气泡文本（设为 `null` 隐藏）。 |
| `ReplyText` | `string` | `Sample reply` | 卡片内渲染的助手回复正文。 |
| `RequireSelectionToSubmit` | `bool` | `false` | 为 `true` 时，必须至少选择一个原因标签或填写非空备注才能 Submit/Send。 |
| `ShowCopyButton` | `bool` | `true` | 是否在操作栏前部显示 Copy → Check 复制按钮。 |
| `ThanksDuration` | `TimeSpan` | `1.6s` | 感谢提示停留多长时间后自动折回操作行。 |
| `ThanksMessage` | `string?` | `null` | 可选的感谢状态第二行文案覆盖。 |
| `NegativeReasons` | `IReadOnlyList<string>?` | `Default negative` | 点踩后供选择的原因标签列表。 |
| `PositiveReasons` | `IReadOnlyList<string>?` | `Default positive` | 点赞后供选择的优点标签列表（传入空列表可跳过后续追问行）。 |
| `Trailing` | `Node?` | `null` | 固定在操作栏最右端的可选节点（如时间戳或 token 数量）。 |
| `FeedbackHandler` | `Func<FeedbackSubmission, CancellationToken, Task>?` | `null` | 用于持久化 `Rating` 与 `Details` 两阶段的异步回调（为 `null` 时模拟提交）。 |
| `OnCopy` | `Action<string>?` | `null` | 点击复制按钮时触发，传入已复制文本。 |
| `OnFeedbackSubmitted` | `Action<FeedbackSubmission, bool>?` | `null` | 每次评分或详情提交时触发，参数为 `(submission, isSimulated)`。 |
| `OnRatingChanged` | `Action<FeedbackRating>?` | `null` | 点按赞/踩改变评分时触发（含清除为 `None`）。 |
| `OnReady` | `Action<ResponseFeedback>?` | `null` | 组件挂载后回调，传入当前实例。 |
| `OnRegenerate` | `Action?` | `null` | 点击重新生成按钮时触发。 |
| `OnShare` | `Action<string>?` | `null` | 点击分享按钮时触发，传入 `CopyText ?? ReplyText`。 |
| `OnSubmitFeedback` | `Action<FeedbackSubmission>?` | `null` | 提交详情反馈时同步触发的回调。 |
| `OnUndo` | `Action?` | `null` | 用户在感谢状态点击 `Undo` 时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `Actions` | `FeedbackActions?` | `null` | 只读属性，挂载后返回内部 `FeedbackActions` 实例。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整抽屉高度弹簧、赞/踩按压缩放、Copy 形变与对勾绘制动画。 |
| `Reduced` | `1` | 减弱动效：短时淡入淡出，禁用缩放与垂直位移。 |
| `Off` | `2` | 关闭动效：抽屉、赞/踩状态与感谢提示立即切换。 |

### `FeedbackActions` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Leading` | `Node?` | `null` | 渲染在赞/踩按钮之前的可选前置节点（如复制、重新生成、分享）。 |
| `Trailing` | `Node?` | `null` | 固定在操作栏末尾的可选节点（如时间或 token 统计）。 |
| `MessageId` | `string?` | `null` | 每次 `FeedbackSubmission` 附带的消息标识符。 |
| `InitialRating` | `FeedbackRating` | `None` | 从数据库加载的初始评分。 |
| `FeedbackHandler` | `Func<FeedbackSubmission, CancellationToken, Task>?` | `null` | 持久化评分与详情阶段的异步回调。 |
| `NegativeReasons` | `IReadOnlyList<string>?` | `null` | 点踩后提供的原因标签列表。 |
| `PositiveReasons` | `IReadOnlyList<string>?` | `null` | 点赞后提供的优点标签列表；空列表跳过追问行。 |
| `AllowComment` | `bool` | `true` | 点踩后是否显示可选备注输入框。 |
| `CommentPlaceholder` | `string` | `"Add details (optional)"` | 备注输入框的占位文字。 |
| `CommentMaxLength` | `int` | `1000` | 备注输入框的最大字符数限制。 |
| `PrivacyNote` | `string?` | `null` | Submit 旁的隐私说明（窄于 `400 px` 或 `null` 时隐藏）。 |
| `ThanksMessage` | `string?` | `null` | 感谢状态第二行文案的可选覆盖。 |
| `ThanksDuration` | `TimeSpan` | `1.6s` | 感谢提示收起前保持显示的时长。 |
| `IsRatingEnabled` | `bool` | `true` | 是否允许点击赞/踩评分按钮。 |
| `RequireSelectionToSubmit` | `bool` | `false` | 为 `true` 时需要至少选择一个标签或输入非空备注才能提交。 |
| `AllowUndo` | `bool` | `true` | 是否在感谢状态中提供 `Undo` 按钮。 |
| `Labels` | `ResponseFeedbackLabels` | `Default` | 可见文案与屏幕阅读器播报的本地化配置表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `OnRatingChanged` | `Action<FeedbackRating>?` | `null` | 评分改变时触发（包含清除为 `None`）。 |
| `OnSubmitFeedback` | `Action<FeedbackSubmission>?` | `null` | 提交详情反馈时同步触发。 |

### `FeedbackRating` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 未评分，或再次点击已选按钮清除评分。 |
| `Up` | `1` | 点赞：正向评价。 |
| `Down` | `2` | 点踩：负向评价。 |

### `FeedbackStage` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Rating` | `0` | 初始赞/踩点击，仅包含 `Rating` 状态（清除时为 `None`）。 |
| `Details` | `1` | 从行内抽屉提交的具体原因标签与可选备注文本。 |

### `FeedbackSubmission` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `MessageId` | `string?` | `—` | 关联被评价消息的标识符。 |
| `Rating` | `FeedbackRating` | `—` | 当前评分（`Up`、`Down` 或清除时的 `None`）。 |
| `Reasons` | `IReadOnlyList<string>` | `—` | `Details` 阶段选中的原因标签集合（`Rating` 阶段为空）。 |
| `Comment` | `string?` | `—` | 用户在备注框中输入的可选补充说明。 |
| `Stage` | `FeedbackStage` | `—` | 标识该提交来自 `Rating` 还是 `Details` 阶段。 |

### `ResponseFeedbackLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `GoodResponse` | `string` | `—` | 点赞按钮的无障碍名称与工具提示。 |
| `BadResponse` | `string` | `—` | 点踩按钮的无障碍名称与工具提示。 |
| `NegativeTitle` | `string` | `—` | 点踩抽屉标题及原因分组无障碍名称。 |
| `PositiveTitle` | `string` | `—` | 点赞追问行标题及原因分组无障碍名称。 |
| `Other` | `string` | `—` | 选中后自动聚焦备注框并切换占位文本的标签名。 |
| `OtherPlaceholder` | `string` | `—` | 选中 `Other` 时备注框显示的占位提示。 |
| `Submit` | `string` | `—` | 负面反馈抽屉中的提交按钮文案。 |
| `Send` | `string` | `—` | 正面反馈追问行中的发送按钮文案。 |
| `Skip` | `string` | `—` | 不提交详情直接关闭正面追问行的按钮文案。 |
| `Cancel` | `string` | `—` | 不提交详情直接关闭负面抽屉的按钮文案。 |
| `Close` | `string` | `—` | 抽屉右上角关闭按钮的无障碍名称与工具提示。 |
| `TryAgain` | `string` | `—` | 保存失败后替换 Submit/Send 或评分重试的按钮文案。 |
| `Note` | `string` | `—` | 可选备注输入字段的无障碍名称。 |
| `Thanks` | `string` | `—` | 感谢确认状态的第一行标题文案。 |
| `ThanksMessage` | `string` | `—` | 通过 `FeedbackHandler` 持久化成功时感谢状态的第二行文案。 |
| `SimulatedThanks` | `string` | `—` | 未配置 `FeedbackHandler`（模拟提交）时感谢状态的第二行文案。 |
| `SendFailed` | `string` | `—` | `Details` 阶段保存失败时的内联错误提示。 |
| `RatingFailed` | `string` | `—` | `Rating` 阶段保存失败时的行内错误提示。 |
| `Sending` | `string` | `—` | 异步提交进行中时的礼貌实时播报。 |
| `RatedUp` | `string` | `—` | 选中点赞后的礼貌实时播报。 |

## 相关组件

- [Rating](/arc/rating)：用于整体产品或会话体验的星级/数值评分控件。
- [Reactions](/arc/reactions)：适用于讨论串与评论的轻量表情回应胶囊。
- [Reasoning block](/arc/reasoning-block)：常位于 AI 回复上方的可折叠思考过程块。
- [Tool call](/arc/tool-call)：展示智能体工具调用明细的可展开卡片。
- [Copy button](/arc/copy-button)：带确认状态的独立剪贴板复制按钮。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/ResponseFeedback.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
