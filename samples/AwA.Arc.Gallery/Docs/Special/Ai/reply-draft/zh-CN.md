---
title: "AI 回复起草器 Reply draft"
summary: "嵌入来信下方的 AI 回复起草卡片：快捷意图标签引导流式生成草稿，滑动的语气与长度分段组原地改写内容，支持用户在插入前直接编辑正文。"
---

<Demo name="Interactive Playground" />

## 何时使用

`ReplyDraft` 将来信上下文与 AI 回复起草区组合在同一张卡片中。点击快捷回复标签后，模型以柔和淡入的 3–8 词分块流式写出草稿；带有滑动胶囊的 `Tone`（`Friendly`、`Concise`、`Formal`）与 `Length`（`Short`、`Medium`、`Long`）选项组通过单次暗化交叉淡化原地改写已完成草稿；随后草稿框转为可编辑纯文本输入框，点击 `Insert` 即可把包含用户修改的最终文本交还给你的编辑器。

- **邮件、工单或 CRM 回复辅助**：在发件前由人工审阅、改写并微调模型草稿。
- **快捷意图 + 语气/长度受控改写**：在同一会话上下文中快速切换不同答复风格。
- **AI 写作能力展示**：在产品引导或落地页演示流式草稿、语气改写与一键插入流程。

## 何时不用

- **多轮自由对话**：请使用 [AI chat](/arc/ai-chat) 或 [Chat thread](/arc/chat-thread)；`ReplyDraft` 聚焦于回复单封来信。
- **输入光标处的行内续写补全**：请在编辑器内使用 [Ghost text](/arc/ghost-text)。
- **无需 AI 辅助起草的普通多行输入**：请使用 [Textarea](/arc/textarea)。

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

传入来信 `Message`、快捷回复 `Suggestions` 与异步流式 `Generator`（或同步 `DraftBuilder`），并配置 `InsertHandler` 接收最终草稿。每次切换快捷标签、语气、长度或点击 Regenerate，组件都会自动取消上一个请求的 `CancellationToken`。

```xml
@using AwA.Arc.Special.Ai

<ReplyDraft Message="@_incomingEmail"
            Suggestions="@_quickReplies"
            Model="@(new ReplyDraftModel("Claude Sonnet 4"))"
            AutoPlay="false"
            Generator="@StreamReplyAsync"
            InsertHandler="@InsertIntoComposerAsync"
            OnDraftCompleted="@(e => TrackDraft(e.Tone, e.Length))" />
```

```csharp
var draft = new ReplyDraft
{
    Message = new ReplyDraftMessage(
        FromName: email.FromName,
        Subject: email.Subject,
        Body: email.PlainText,
        FromEmail: email.FromEmail,
        ReceivedAt: email.ReceivedAt),
    Suggestions =
    [
        new ReplyDraftSuggestion("yes", "Sounds good"),
        new ReplyDraftSuggestion("later", "Propose Friday"),
    ],
    Model = new ReplyDraftModel("Claude Sonnet 4"),
    AutoPlay = false,
    Generator = request => replyApi.StreamAsync(
        email.Id,
        request.Tone,
        request.Length,
        request.Suggestion?.Id,
        request.Mode,
        request.Previous,
        request.CancellationToken),
    InsertHandler = async args => await composer.InsertAsync(args.Draft),
    OnDraftCompleted = args => telemetry.Log("reply_draft.ready", args.Tone, args.Length),
};
```

### 结构与状态

1. **来信头部与正文**：邮件标志（`SourceMark`）、主题、到达时间（`ReceivedLabel` 或 `ReceivedAt`）、发件人首字母头像、邮箱、收件人（`To` / `Labels.ToMe`）以及头像下方缩进的多段落正文（卡片窄于 `480 px` 时自动取消缩进）。
2. **回复标题与状态行**：模型图标 + `"Reply with ..."` 搭配右侧保留式状态图标与文字（`No draft yet`、`Drafting`、`Rewriting`、`Ready to edit`、`Inserting`、`Inserted`、`Couldn't draft`）。
3. **快捷回复标签**：位于草稿框上方的切换胶囊，选中后触发新一轮 `ReplyDraftMode.Draft`。
4. **草稿框**：依次呈现 `"Reading Maya's email"` 微光提示、3–8 词分块流式文本、`Rewriting` 暗化过渡、`Ready` 可编辑纯文本框或失败时的 `Try again` 提示。
5. **语气与长度轨道**：带有 0.26 秒无回弹滑动胶囊的 `Friendly`/`Concise`/`Formal` 与 `Short`/`Medium`/`Long` 单选轨道（窄于 `460 px` 时自动上下堆叠）。
6. **页脚操作栏**：平台快捷键提示（`⌘ Enter` / `Ctrl Enter`）、`Regenerate`、可选 Copy → Check 按钮（`ShowCopyButton`）以及 `Insert` 主按钮。

### 脚本化自动巡演

当存在 `Simulation` 且 `AutoPlay` 为 `true`（或模拟模式下的 `null`）时，组件会流式生成初始回复，随后循环演示 `Concise`、`Formal`、`Short`、第二个快捷回复、`Insert` 与重置，直到用户点击、聚焦或输入文本即永久停止。正式产品界面请将 `AutoPlay` 设为 `false`。

<Demo name="Scripted AutoPlay Tour" />

### 手动触发开始（AutoStart = false）

设置 `AutoStart="false"` 可让卡片挂载后保持在 `Idle` 状态，显示空提示与 `Draft reply` 按钮，仅在用户主动触发后调用模型；也可在代码中调用 `StartDraft()` 或 `Regenerate()`。

<Demo name="Manual Start (AutoStart = false)" />

### 改写、复制与插入

在草稿处于 `Ready` 时更改 `Tone` 或 `Length`，会以 `ReplyDraftMode.Rewrite` 发起改写并将当前包含用户编辑的文本作为 `request.Previous` 传入。点击 `Insert` 或在卡片任意位置按下 `Cmd/Ctrl + Enter` 会触发 `OnInsertRequested` 并等待 `InsertHandler`（若已配置）；在 `OnInsertRequested` 中设置 `e.Handled = true` 可标记为已处理，避免触发模拟提示。

### 组合属性与设计 Token

`ReplyDraft` 支持 `Class` 与 `Rest`，其保留式绘制层消费以下主题 Token：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

全部流式分块淡入、改写交叉淡化、草稿框高度弹簧、滑动胶囊以及 Copy → Check 形变均运行在单一 `UIClock` 循环中，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 流式草稿输出 | 每 34 ms 输出 3–8 个词，每块 140 ms 淡入 | 整段一次显示 | 整段一次显示 |
| 语气或长度改写 | 旧草稿变暗，100 ms 淡出 / 160 ms 淡入并上移 2 px | 立即切换 | 立即切换 |
| 草稿框高度与选项胶囊 | 0.26 秒临界阻尼无回弹弹簧 | 立即到位 | 立即到位 |
| 状态图标与标签 | 100 ms 淡出 / 160 ms 淡入交叉淡化；工作中标签微光 | 交叉淡化，无微光 | 立即切换 |
| 按下标签或选项 | 轻微缩放至 `0.97` | 不缩放 | 不缩放 |

## 无障碍与键盘

- **语义结构**：整张卡片以发件人命名（如 `"Email from Maya Chen"`），快捷回复暴露 `aria-pressed`，`Tone` 与 `Length` 分别构成带有游走 `tabindex` 与 `aria-checked` 的 `role="radiogroup"` / `role="radio"`。
- **可编辑草稿框**：完成后的草稿提供名为 `"Draft reply"`（`Labels.DraftText`）的纯文本编辑区，读屏用户可在插入前自由修订内容。
- **礼貌状态播报**：`aria-live="polite"` 区域朗读 `Drafting`、`Rewriting`、`Ready`、`Inserted`、复制成功与失败提示（自动巡演期间保持安静）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过快捷回复标签、可编辑草稿框、当前选中的 Tone 与 Length 单选项、`Regenerate`、`Copy` 与 `Insert`。 |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 在 `Tone` 或 `Length` 单选组内切换选项并立即触发改写。 |
| `Home` / `End` | 跳至 `Tone` 或 `Length` 单选组的首个或最后一个选项。 |
| `Enter` / `Space` | 激活快捷回复标签、单选项或页脚操作按钮。 |
| `Cmd/Ctrl + Enter` | 草稿就绪后在卡片内任意位置快速触发 `Insert`。 |

## API 参考

`ReplyDraft` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | 循环巡演 `Concise` → `Formal` → `Short` → 第二个快捷回复 → `Insert` → 重置；为 `null` 时仅在播放 `Simulation` 时开启。 |
| `AutoStart` | `bool` | `true` | 使用 `Simulation` 或 `Generator` 时挂载后是否自动起草第一份回复。 |
| `ContainerWidthOverride` | `double?` | `null` | 用于确定性测试窄屏断点的可选容器宽度覆盖（单位：px）。 |
| `IsSimulated` | `bool?` | `null` | 为 `true` 时在播报和错误信息后附加 `"Simulated, nothing was sent"`。 |
| `Labels` | `ReplyDraftLabels` | `Default` | 全部可见文案、快捷键提示与礼貌播报的完整本地化配置表。 |
| `Length` | `ReplyDraftLength` | `Medium` | 回复长度目标（`Short`、`Medium`、`Long`）；修改会改写已完成草稿。 |
| `Message` | `ReplyDraftMessage?` | `Default / Simulation` | 收到的来信对象，包含发件人、主题、多段正文、邮箱、收件人与时间戳。 |
| `Model` | `ReplyDraftModel?` | `null` | 署名模型信息（名称、可选标志图标与颜色）。 |
| `ModelName` | `string` | `"Arc Writer"` | 回复区域显示的模型名称（`Model` 的字符串快捷方式）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `SelectedSuggestionId` | `string?` | `First suggestion` | 当前激活的快捷回复建议 ID。 |
| `ShowCopyButton` | `bool` | `true` | 是否在 `Regenerate` 与 `Insert` 旁显示 Copy → Check 按钮。 |
| `Simulation` | `ReplyDraftSimulation?` | `null` | 离线预览用的自包含来信、快捷回复、模型署名与预置回复集。 |
| `SourceMark` | `SvgDocument?` | `null` | 主题前方可选的自定义邮件/来源图标。 |
| `Tone` | `ReplyDraftTone` | `Friendly` | 回复语气（`Friendly`、`Concise`、`Formal`）；修改会改写已完成草稿。 |
| `Suggestions` | `IReadOnlyList<ReplyDraftSuggestion>?` | `3 default chips` | 草稿框上方展示的快捷意图胶囊列表；选中后会重新生成新草稿。 |
| `DraftBuilder` | `Func<string, ReplyDraftTone, ReplyDraftLength, string>?` | `null` | 用于确定性同步生成回复的回退构建函数。 |
| `Generator` | `ReplyDraftGenerator?` | `null` | 返回 `IAsyncEnumerable<string>` 文本增量的异步流式生成器（遵守 `CancellationToken`）。 |
| `InsertHandler` | `ReplyDraftInsertHandler?` | `null` | 异步插入处理回调，运行期间按钮显示 `Inserting` 加载状态。 |
| `OnCopy` | `Action<string>?` | `null` | 点击复制按钮时触发，传入当前草稿文本。 |
| `OnDraftCompleted` | `Action<ReplyDraftEventArgs>?` | `null` | 每次起草或改写完成时触发。 |
| `OnInsert` | `Action<string>?` | `null` | 点击 Insert 时触发，传入当前草稿文本。 |
| `OnInsertRequested` | `Action<ReplyDraftEventArgs>?` | `null` | 触发插入（点击或 `Cmd/Ctrl+Enter`）时在 `InsertHandler` 执行前回调。 |
| `OnLengthChanged` | `Action<ReplyDraftLength>?` | `null` | 用户选择新 `Length` 时触发。 |
| `OnReady` | `Action<ReplyDraft>?` | `null` | 组件挂载后回调，返回当前实例。 |
| `OnSuggestionSelected` | `Action<ReplyDraftSuggestion>?` | `null` | 用户选中快捷回复标签时触发。 |
| `OnToneChanged` | `Action<ReplyDraftTone>?` | `null` | 用户选择新 `Tone` 时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `Draft` | `string` | `""` | 只读属性，返回当前草稿内容（含用户手动编辑）。 |
| `IsRunning` | `bool` | `false` | 只读属性，指示当前是否处于 `Drafting`、`Rewriting` 或 `Inserting`。 |
| `Status` | `ReplyDraftStatus` | `Ready` | 只读属性，返回当前生命周期状态。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整分块流式淡入、弹簧胶囊滑动、高度弹簧与交叉淡化。 |
| `Reduced` | `1` | 减弱动效：短时交叉淡化，禁用微光、缩放与弹簧位移动画。 |
| `Off` | `2` | 关闭动效：草稿、选项胶囊与状态变更立即到位。 |

### `ReplyDraftEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Draft` | `string` | `—` | 当前草稿文本（包含用户在编辑框内的修改）。 |
| `Tone` | `ReplyDraftTone` | `—` | 本次草稿所使用的语气。 |
| `Length` | `ReplyDraftLength` | `—` | 本次草稿的目标长度。 |
| `Suggestion` | `ReplyDraftSuggestion?` | `—` | 引导本草稿的快捷回复项，无则 `null`。 |
| `Mode` | `ReplyDraftMode` | `—` | 区分本次为全新 `Draft` 还是针对旧文本的 `Rewrite`。 |
| `Handled` | `bool` | `—` | 在 `OnInsertRequested` 中设为 `true` 可标记插入已处理，避免播报模拟提示。 |

### `ReplyDraftLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Article` | `Func<string, string>` | `—` | 根据发件人名称格式化卡片无障碍名称（如 `"Email from Maya Chen"`）。 |
| `ToMe` | `string` | `—` | 当 `Message.To` 为 `null` 时显示的默认收件人文本。 |
| `ReceivedAt` | `Func<DateTimeOffset, string>` | `—` | 邮件头部到达时间戳 `Message.ReceivedAt` 的格式化函数。 |
| `ReplySection` | `string` | `—` | 回复区域的无障碍名称。 |
| `ReplyWith` | `Func<string, string>` | `—` | 根据模型名称生成回复标题（`"Reply with Arc Writer"`）。 |
| `QuickReplies` | `string` | `—` | 快捷回复标签行的无障碍名称。 |
| `DraftText` | `string` | `—` | 可编辑草稿文本框的无障碍名称。 |
| `Tone` | `string` | `—` | 语气单选组标题。 |
| `Length` | `string` | `—` | 长度单选组标题。 |
| `Friendly` | `string` | `—` | `ReplyDraftTone.Friendly` 选项文案。 |
| `Concise` | `string` | `—` | `ReplyDraftTone.Concise` 选项文案。 |
| `Formal` | `string` | `—` | `ReplyDraftTone.Formal` 选项文案。 |
| `Short` | `string` | `—` | `ReplyDraftLength.Short` 选项文案。 |
| `Medium` | `string` | `—` | `ReplyDraftLength.Medium` 选项文案。 |
| `Long` | `string` | `—` | `ReplyDraftLength.Long` 选项文案。 |
| `EmptyPrompt` | `Func<string, string>` | `—` | 手动开始模式下（`AutoStart = false`）等待起草的提示语格式化函数。 |
| `DraftReply` | `string` | `—` | 空闲提示中的起草按钮文案（`"Draft reply"`）。 |
| `Reading` | `Func<string, string>` | `—` | 模型阅读来信时草稿框内显示的微光提示（`"Reading Maya's email"`）。 |
| `Drafting` | `string` | `—` | 流式起草新回复时的状态文字。 |
| `Rewriting` | `string` | `—` | 调整语气或长度改写时的状态文字。 |

### `ReplyDraftLength` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Short` | `0` | 简短的一到两句话回复。 |
| `Medium` | `1` | 篇幅适中的短段落回复（默认）。 |
| `Long` | `2` | 展开具体细节的完整回复。 |

### `ReplyDraftMessage` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `FromName` | `string` | `—` | 发件人显示姓名。 |
| `Subject` | `string` | `—` | 邮件或消息主题。 |
| `Body` | `string` | `—` | 纯文本正文（以空行分隔段落）。 |
| `FromEmail` | `string?` | `—` | 可选发件人邮箱地址。 |
| `ReceivedLabel` | `string?` | `—` | 覆盖 `ReceivedAt` 的预格式化到达时间文本。 |
| `To` | `string?` | `—` | 收件人描述（如 `"me"`、`"Design team"`）；`null` 时回退为 `Labels.ToMe`。 |
| `ReceivedAt` | `DateTimeOffset?` | `—` | 到达时间戳；当 `ReceivedLabel` 为 `null` 时通过 `Labels.ReceivedAt` 格式化。 |
| `Paragraphs` | `IReadOnlyList<string>` | `—` | 从 `Body` 拆分并去除空白后的非空段落列表。 |

### `ReplyDraftMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Draft` | `0` | 根据来信与当前选中的快捷建议从头起草回复。 |
| `Rewrite` | `1` | 基于 `Previous`（含用户手动修改的当前文本）按新语气或长度改写。 |

### `ReplyDraftModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 回复标题处署名的模型显示名称。 |
| `Mark` | `SvgDocument?` | `—` | 可选 24 × 24 描边 SVG 标志；默认为 `Sparkles`。 |
| `MarkColor` | `Color?` | `—` | 可选自定义标志颜色。 |

### `ReplyDraftSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Message` | `ReplyDraftMessage?` | `—` | 模拟模式展示的来信内容。 |
| `Suggestions` | `IReadOnlyList<ReplyDraftSuggestion>?` | `—` | 显示在草稿上方的快捷回复胶囊列表（`null` 或空列表隐藏该行）。 |
| `Model` | `ReplyDraftModel?` | `—` | 未设置 `ReplyDraft.Model` 时模拟使用的模型署名。 |
| `Replies` | `IReadOnlyList<ReplyDraftVersion>?` | `—` | 按快捷建议、语气与长度预置的回复版本集合。 |

### `ReplyDraftStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 尚未开始起草或显示 `Draft reply` 按钮。 |
| `Drafting` | `1` | 正在流式生成新的回复草稿。 |
| `Streaming` | `1` | 向后兼容的 `Drafting` 别名。 |
| `Rewriting` | `2` | 正在按新语气或长度改写，旧草稿保持暗化只读。 |
| `Ready` | `3` | 草稿生成完毕且可在纯文本输入框中自由编辑。 |
| `Inserting` | `4` | `InsertHandler` 异步执行中，`Insert` 按钮显示加载圈。 |
| `Inserted` | `5` | 草稿已通过 `Insert` 插入（或模拟插入完成）。 |
| `Failed` | `6` | 生成器或插入失败，展示内联错误与 `Try again` 按钮。 |

### `ReplyDraftSuggestion` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 选中时传递给 `Generator` / `DraftBuilder` 的唯一标识。 |
| `Label` | `string` | `—` | 草稿框上方显示的 2–3 词简短胶囊文本。 |

### `ReplyDraftTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Friendly` | `0` | 亲切自然（默认）。 |
| `Concise` | `1` | 简洁直入主题，省略寒暄。 |
| `Formal` | `2` | 礼貌正式的商务口吻。 |

### `ReplyDraftVersion` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SuggestionId` | `string?` | `—` | 模拟查找时匹配的快捷回复 ID。 |
| `Tone` | `ReplyDraftTone` | `—` | 该模拟版本对应的语气。 |
| `Length` | `ReplyDraftLength` | `—` | 该模拟版本对应的长度。 |
| `Text` | `string` | `—` | 模拟流式输出的预置纯文本回复内容。 |

## 相关组件

- [Ghost text](/arc/ghost-text)：在输入框光标处实时呈现的行内续写建议。
- [Textarea](/arc/textarea)：用于纯人工撰写的标准多行文本域。
- [AI chat](/arc/ai-chat)：完整的多轮对话式助手界面。
- [Segmented control](/arc/segmented-control)：独立的平滑滑动分段切换器。
- [Agent status](/arc/agent-status)：紧凑的实时智能体运行状态胶囊。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/ReplyDraft.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
