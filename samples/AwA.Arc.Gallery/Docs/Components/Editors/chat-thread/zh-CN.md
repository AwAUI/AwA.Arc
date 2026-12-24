---
title: "聊天会话"
summary: "带作者消息分组、日期分隔线、流式 Markdown 回复、表情回应、已读回执、正在输入指示以及内置输入区的对话界面。"
---

<Demo name="Preview" />

## 何时使用

`ChatThread` 是面向客服挂件、AI 助手、CRM 客户会话和团队协作房间的完整对话组件。它将 `CurrentUserId` 的消息右对齐显示，他人消息左对齐并附带姓名与头像；在 `GroupWindow` 时间窗口内自动合并同一作者的连续消息并插入本地化日期分隔线；通过 `AppendToMessage` / `CompleteMessage` 增量流式渲染 Markdown 回复；并内置滚动贴底、未读跳转胶囊、表情回应、已读回执、正在输入气泡和集成式 `ChatComposer`。

- **客户支持与账单工作台**：展示客服与客户的对话，支持文件附件、送达/已读状态，以及失败消息的重试操作。
- **AI 助手对话界面**：借助 `AppendToMessage` 与 `CompleteMessage` 逐块流式渲染 Markdown 回复，并配合 `StreamReveal`（`Fade`、`SoftEdge`、`Decode`、`PixelTrail`、`BlurIn`、`Rise`）和 `ShowStreamCaret` 展现平滑文字浮现效果，无需从头重复解析已完成区块。
- **团队协作与事故处理频道**：将 `GroupWindow`（默认 5 分钟）内同一成员的消息归组，展示图片网格与文件附件行，并支持表情回应切换。
- **需要已读回执与实时输入状态**：传入 `ReadBy` 与 `TypingParticipantIds`，即可实时更新已读成员头像位置和正在输入动画气泡。

## 何时不用

- **围绕单个文档或条款的嵌套评审讨论**：使用 [评论讨论](/arc/comment-thread)，支持多级嵌套回复与解决状态。
- **无输入区的审计或部署事件时间线**：使用 [时间线](/arc/timeline)。
- **需要结构化 `@` 或 `/` 令牌芯片的多行输入框**：使用 [令牌文本编辑器](/arc/token-text-editor) 或 [提及输入框](/arc/mention-input)。
- **展示单篇独立的 Markdown 文档**：使用 [Markdown](/arc/markdown)。

## 用法

安装 `AwAUI.Arc.Chat` 并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Chat
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc
@using StreamMark.AwAUI.Rendering
@using StreamMark.Core.Pacing

<div class="h-[420px] w-full rounded-panel border border-border overflow-hidden">
    <ChatThread Label="客服会话"
                Participants="@_participants"
                CurrentUserId="me"
                Messages="@_messages"
                ReadBy="@_readBy"
                TypingParticipantIds="@_typingIds"
                StreamReveal="@StreamRevealOptions.SoftEdge(charsPerSecond: 110)"
                OnSendRequested="@HandleSend" />
</div>
```

### 结合增量流式回复的 C# 用法

```csharp
using System.Collections.ObjectModel;
using AwA.Arc;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;

var participants = new ChatParticipant[]
{
    new("ai", "AwA 助手"),
    new("me", "Alex Kim"),
};

var messages = new ObservableCollection<ChatMessage>
{
    new() { Id = "m1", AuthorId = "ai", Text = "有什么可以帮您？", CreatedAt = DateTimeOffset.Now },
};

ChatThread? threadRef = null;

var thread = new ChatThread
{
    Label = "助手对话",
    Participants = participants,
    CurrentUserId = "me",
    Messages = messages,
    StreamReveal = StreamRevealOptions.BlurIn(unit: StreamRevealUnit.Word),
    OnReady = t => threadRef = t,
    OnSendRequested = e =>
    {
        var replyId = $"ai-{Guid.NewGuid():N}";
        messages.Add(new ChatMessage { Id = replyId, AuthorId = "ai", CreatedAt = DateTimeOffset.Now });
        threadRef?.AppendToMessage(replyId, "正在流式输出 **Markdown** 回复...");
        threadRef?.CompleteMessage(replyId);
    },
};
```

### 结构与功能

1. **可滚动消息日志**：当 `IsPinned` 为 true 时自动跟随最新消息；向上滚动时收到新消息会累计 `UnreadCount` 并弹出跳转胶囊（调用 `ScrollToBottom()` 复位）。
2. **日期分隔线**：依据 `Culture` 与 `TimeZone` 格式化本地化日期分隔标签。
3. **作者分组**：同一 `AuthorId` 在 `GroupWindow` 间隔内的连续消息共享作者头信息并采用更紧凑的间距。
4. **消息气泡**：支持 `ChatMessageFormat.Markdown`（通过 `DefaultMarkdownServices` 启用语法高亮与单换行折行）或 `PlainText`，以及图片/文件 `ChatAttachment` 展示。
5. **回应、回执与输入状态**：可点击的 `Reactions` 表情标签与选择器、`ReadBy` 成员已读头像、发送状态标签（`Sending`、`Sent`、`Delivered`、`Read`、`Failed`）、失败重试按钮（`OnRetryRequested`）以及 `TypingParticipantIds` 输入中指示气泡。
6. **集成输入区**（`IsComposerVisible`）：内置 `ChatComposer`，支持 `Placeholder`、文件附件托盘（`IsAttachmentEnabled`、`AcceptedFileTypes`）与 `OnSendRequested`。

### 组合与外壳属性

`ChatThread` 支持通过 `Class` 合并 Tailwind/Arc 容器类名，并通过 `InlineStyle` 设置行内样式（例如固定滚动高度）。运行时可读取 `Composer`、`IsPinned` 与 `UnreadCount`，或通过 `OnReady` 获取实例调用 `FocusComposer()` 与 `ScrollToBottom()`。

### 设计令牌

`ChatThread` 及其消息气泡引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-foreground`、`--arc-surface`、`--arc-surface-muted`

## 动效

- 通过 `AppendToMessage` / `CompleteMessage` 输出的流式片段会自动根据 `ArcThemeManager.MotionLevel` 调整 `StreamReveal`：**Full** 播放配置的揭示动效（`Fade`、`SoftEdge`、`Decode`、`PixelTrail`、`BlurIn` 或 `Rise`），**Reduced** 退化为 140 ms 淡入，**Off** 立即呈现（`StreamRevealOptions.None`）。
- 正在输入指示动画与跳转胶囊过渡同样遵守主题动效级别。

## 无障碍与键盘

- **语义角色**：`log`（用于实时消息列表）。
- **ARIA 属性**：`aria-label`（会话区域取自 `Label`，各操作按钮取自 `Labels`）。
- 建议传入具象的 `Label`（如 `"客服会话"`），避免屏幕阅读器仅播报泛化的 `"Conversation"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Enter`（输入区） | 当草稿包含文本或附件时通过 `OnSendRequested` 发送。 |
| `Shift+Enter`（输入区） | 插入换行符而不触发发送。 |
| `Tab` / `Shift+Tab` | 在消息操作按钮（添加表情回应、重试、附件）与输入区控件之间移动焦点。 |
| `Escape`（表情选择器） | 关闭已打开的表情回应选择器。 |

## API 参考

`ChatThread` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `null` | 用于格式化时间戳与日期分隔线的区域设置。 |
| `CurrentUserId` | `string?` | `null` | 对齐到右侧（当前用户发送方）的参与者 ID。 |
| `GroupWindow` | `TimeSpan` | `5 minutes` | 合并同一作者连续消息的最大时间间隔。 |
| `InlineStyle` | `string?` | `null` | 应用于会话根容器的可选行内 CSS 样式。 |
| `IsAttachmentEnabled` | `bool` | `true` | 是否在内置 `ChatComposer` 中启用附件功能。 |
| `IsComposerVisible` | `bool` | `true` | 是否在底部渲染集成式 `ChatComposer`。 |
| `Label` | `string` | `"Conversation"` | 消息日志区域的无障碍名称。 |
| `Labels` | `ChatThreadLabels` | `Localized defaults` | 状态文案、跳转胶囊及输入区按钮的本地化字符串集合。 |
| `MarkdownServices` | `MarkdownServices?` | `null` | 自定义 StreamMark 服务；默认使用 `ChatThread.DefaultMarkdownServices`。 |
| `MessageFormat` | `ChatMessageFormat` | `ChatMessageFormat.Markdown` | 未显式指定 `Format` 的消息默认渲染格式。 |
| `Placeholder` | `string?` | `"Message"` | 输入框为空时显示的占位提示文本。 |
| `ShowStreamCaret` | `bool` | `true` | 消息流式输出期间是否显示呼吸光标。 |
| `StreamReveal` | `StreamRevealOptions?` | `null` | 应用于 `AppendToMessage` 流式文本的揭示效果与节奏配置。 |
| `TimeZone` | `TimeZoneInfo?` | `null` | 用于格式化消息时间与日期边界的时区。 |
| `AcceptedFileTypes` | `IReadOnlyList<FilePickerFileType>?` | `null` | 传递给输入区文件选择器的可选类型过滤条件。 |
| `Messages` | `IReadOnlyList<ChatMessage>?` | `null` | 受控或可观察的消息集合；为 null 时使用组件内部列表。 |
| `Participants` | `IEnumerable<ChatParticipant>?` | `null` | 提供作者显示名称与头像的参与者目录。 |
| `Reactions` | `IReadOnlyList<string>` | `6 default emoji` | 表情回应选择器中展示的快捷表情列表。 |
| `ReadBy` | `IReadOnlyDictionary<string, string>?` | `null` | 将参与者 ID 映射到其已读的最后一条消息 ID。 |
| `TypingParticipantIds` | `IEnumerable<string>?` | `null` | 当前在正在输入气泡中展示的参与者 ID 集合。 |
| `OnAttachmentClicked` | `Action<ChatAttachmentEventArgs>?` | `null` | 用户点击图片或文件附件时触发。 |
| `OnReactionToggled` | `Action<ChatReactionToggledEventArgs>?` | `null` | 用户点击回应标签或选择器表情时触发。 |
| `OnReady` | `Action<ChatThread>?` | `null` | 会话挂载完成后触发，传出组件实例。 |
| `OnRetryRequested` | `Action<ChatRetryEventArgs>?` | `null` | 用户点击失败消息上的重试按钮时触发。 |
| `OnSendRequested` | `Action<ChatSendEventArgs>?` | `null` | 用户从输入区提交草稿时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Composer` | `ChatComposer?` | `只读` | 可见时对内置 `ChatComposer` 实例的引用。 |
| `IsPinned` | `bool` | `只读` | 滚动视口当前是否固定在最新消息处。 |
| `UnreadCount` | `int` | `只读` | 向上滚动查看历史期间新到达的未读消息计数。 |

## 配套类型

### `ChatAttachment`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 附件唯一标识符。 |
| `Name` | `string` | `—` | 文件行或无障碍标签中显示的文件名。 |
| `Kind` | `ChatAttachmentKind` | `—` | 附件类型（`Image` 或 `File`）。 |
| `Url` | `string?` | `null` | 用于图片加载或链接打开的可选 URL。 |
| `File` | `StorageFile?` | `null` | 从选择器附加的可选本地 `StorageFile` 引用。 |
| `Size` | `long?` | `null` | 显示在文件附件行上的可选字节大小。 |
| `Width` | `double?` | `null` | 用于布局计算的图像固有宽度。 |
| `Height` | `double?` | `null` | 用于布局计算的图像固有高度。 |
| `Alt` | `string?` | `null` | 图片附件的替代文本描述。 |

### `ChatAttachmentEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Message` | `ChatMessage` | `—` | 包含被点击附件的所属消息。 |
| `Attachment` | `ChatAttachment` | `—` | 被点击的附件对象。 |
| `Handled` | `bool` | `false` | 设为 `true` 可阻止会话默认的打开行为。 |

### `ChatComposer`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string?` | `null` | 输入区当前的草稿文本。 |
| `Placeholder` | `string?` | `"Message"` | 输入框为空时显示的占位提示。 |
| `IsEnabled` | `bool` | `true` | 是否允许在输入区中输入和发送。 |
| `IsAttachmentEnabled` | `bool` | `true` | 是否显示附件按钮并接收拖放/粘贴的文件。 |
| `AcceptedFileTypes` | `IReadOnlyList<FilePickerFileType>?` | `null` | 传递给文件选择器的可选过滤类型。 |
| `Labels` | `ChatComposerLabels` | `—` | 发送、附加和移除文件操作的本地化文案。 |
| `Class` | `string?` | `null` | 合并到输入区根元素的额外 Tailwind 类名。 |
| `InlineStyle` | `string?` | `null` | 输入区根元素的可选行内 CSS 样式。 |
| `OnReady` | `Action<ChatComposer>?` | `null` | 输入区挂载完成时触发。 |
| `OnTextChanged` | `Action<string>?` | `null` | 草稿文本发生变化时触发。 |
| `OnSent` | `Action<ChatSendEventArgs>?` | `null` | 提交草稿时触发。 |
| `Files` | `IReadOnlyList<ChatComposerFile>` | `只读` | 当前暂存在输入区托盘中的附件列表。 |
| `HasFiles` | `bool` | `只读` | 托盘中是否至少包含一个待发送文件。 |
| `IsReady` | `bool` | `只读` | 输入区是否已完成挂载。 |

### `ChatComposerFile`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 暂存文件的稳定标识符。 |
| `File` | `StorageFile` | `—` | 用户选择或拖入的底层 `StorageFile`。 |
| `Name` | `string` | `—` | 显示文件名。 |
| `Size` | `long?` | `null` | 已知时的文件字节大小。 |
| `IsImage` | `bool` | `—` | 该文件是否被识别为图片类型。 |

### `ChatComposerLabels`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Send` | `string` | `—` | 发送按钮的无障碍名称与提示文本。 |
| `Attach` | `string` | `—` | 附件按钮的无障碍名称与提示文本。 |
| `Attachments` | `string` | `—` | 暂存附件托盘的无障碍标签。 |
| `RemoveFile` | `Func<string, string>` | `—` | 根据文件名生成移除按钮无障碍标签的格式化函数。 |

### `ChatDraft`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 从输入区提交的去除首尾空白后的文本。 |
| `Files` | `IReadOnlyList<StorageFile>` | `—` | 本次提交携带的本地 `StorageFile` 列表。 |
| `Attachments` | `IReadOnlyList<ChatAttachment>` | `—` | 与 `Files` 对应的预构建 `ChatAttachment` 描述符列表。 |

### `ChatMessage`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 消息唯一标识符，用于流式追加、回应与 `ReadBy` 追踪。 |
| `AuthorId` | `string` | `—` | 对应 `ChatParticipant.Id` 的作者标识（与 `CurrentUserId` 比对）。 |
| `Text` | `string?` | `null` | 消息正文（Markdown 或纯文本）。 |
| `CreatedAt` | `DateTimeOffset` | `—` | 用于排序、分组与日期分隔线的时间戳。 |
| `Attachments` | `IReadOnlyList<ChatAttachment>?` | `null` | 气泡内展示的可选图片或文件附件列表。 |
| `Reactions` | `IReadOnlyList<ChatReaction>?` | `null` | 气泡下方展示的可选表情回应列表。 |
| `Status` | `ChatMessageStatus?` | `null` | 本人发送消息下方显示的投递状态。 |
| `Format` | `ChatMessageFormat?` | `null` | 单条消息的可选格式覆盖（`PlainText` 或 `Markdown`）。 |

### `ChatMessageFormat`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `PlainText` | `0` | 按纯文本原样渲染，不进行 Markdown 解析。 |
| `Markdown` | `1` | 使用 StreamMark 解析并渲染 Markdown 与代码语法高亮。 |

### `ChatMessageStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Sending` | `0` | 消息正在发送至服务器。 |
| `Sent` | `1` | 服务器已接收该消息。 |
| `Delivered` | `2` | 消息已送达对方设备或会话。 |
| `Read` | `3` | 对方已阅读该消息。 |
| `Failed` | `4` | 发送失败；降低气泡不透明度并在最新本人消息上显示重试按钮。 |

### `ChatParticipant`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 参与者稳定标识符，与 `ChatMessage.AuthorId` 及 `CurrentUserId` 匹配。 |
| `Name` | `string` | `—` | 显示在他人消息组上方及正在输入/已读回执中的名称。 |
| `Avatar` | `string?` | `null` | 可选头像图片地址；省略时渲染姓名首字母。 |

### `ChatReaction`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Emoji` | `string` | `—` | 回应标签上显示的表情字符。 |
| `Count` | `int` | `—` | 添加该回应的参与者总数。 |
| `Mine` | `bool` | `false` | 当前用户是否已点亮该回应。 |

### `ChatReactionToggledEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Message` | `ChatMessage` | `—` | 触发回应切换的目标消息。 |
| `Emoji` | `string` | `—` | 被点击或选中的表情字符串。 |
| `Handled` | `bool` | `false` | 由宿主自行更新回应状态时设为 `true`。 |

## 相关组件

- [Markdown](/arc/markdown)：基于 StreamMark 的独立流式 Markdown 查看器。
- [评论讨论](/arc/comment-thread)：支持嵌套回复、编辑与解决状态的评审评论树。
- [时间线](/arc/timeline)：不含输入区的按时间顺序排列的活动流。
- [令牌文本编辑器](/arc/token-text-editor)：支持结构化 `/` 与 `@` 令牌片段的多行输入框。
- [附件面板](/arc/attachment-panel)：带上传进度与内联预览的多文件附件管理器。

## 源码

- `src/AwA.Arc.Chat/ChatThread.cs`
- NuGet 包：`AwAUI.Arc.Chat`
