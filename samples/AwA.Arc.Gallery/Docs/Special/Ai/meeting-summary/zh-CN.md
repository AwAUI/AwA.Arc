---
title: "会议摘要"
summary: "结构化 AI 会议纪要卡片：展示会议平台与参会者头像堆叠，流式输出摘要、决策与待办事项，支持每行时间戳原话溯源、勾选删除线动画与一键推送至任务系统。"
---

<Demo name="Interactive Playground" />

## 何时使用

`MeetingSummary` 是会议结束后 AI 纪要助手产出的结构化复盘卡片。页眉展示 `36 px` 会议平台徽标、标题、日期/时长信息与参会者头像堆叠；经过约 `1 s` 的微光总结阶段后，**Summary**（摘要）、**Decisions**（决策）与 **Action items**（待办事项）按每 `34 ms` 流出 `3–8` 个词的节奏平滑淡入。每条内容均可关联带时间戳的 `MeetingSummaryQuote`，悬停或键盘聚焦即可查看发言原话；待办事项支持手绘勾选与划去动画、等宽完成计数统计以及多目标一键推送（`SendTargets` / `SendHandler`）。

- **通话与会议复盘**：在 CRM、招聘系统、会议录制工具或团队协作空间中沉淀结构化纪要。
- **从讨论到执行任务**：将带负责人和截止日期的待办事项直接推送至工单跟踪系统或文档库（`Linear`、`Issues`、`Docs` 或自定义 `MeetingSummarySendTarget`）。
- **可核查的 AI 摘要**：让读者随时对照带时间戳的原始转写引文核实每条结论或决定。

## 何时不用

- **通话进行中的实时滚动字幕**：会议尚未结束时，请直接渲染流式实时转写视图。
- **与会议无关的普通待办清单**：请直接在常规列表中使用 [Checkbox](/arc/checkbox)。
- **多章节长篇编辑文档**：请使用完整文档页面排版，而非受限宽度的摘要卡片。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<MeetingSummary Meeting="@_notes"
                Status="@_status"
                ModelName="Claude Sonnet 4"
                SendTargetName="Linear"
                StreamIn="true"
                SendHandler="@ExportActionItemAsync"
                OnActionItemChanged="@HandleItemChecked"
                OnRegenerate="@HandleRegenerate" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var card = new MeetingSummary
{
    ModelName = "Claude Sonnet 4",
    SendTargetName = "Linear",
    Meeting = new MeetingSummaryData(
        Title: "Onboarding flow review",
        DateLabel: "Tue, Oct 27 · 10:30 AM",
        DurationLabel: "48 min",
        Attendees:
        [
            new MeetingAttendee("ines", "Ines Duarte", "Design"),
            new MeetingAttendee("kofi", "Kofi Mensah", "Engineering"),
        ],
        Summary:
        [
            new MeetingSummaryPoint("s1", "Most new teams stall on the invite step.",
                new MeetingSummaryQuote("ines", TimeSpan.FromSeconds(252), "Seven of the ten teams got stuck on invites.")),
        ],
        Decisions:
        [
            new MeetingSummaryPoint("d1", "Move team invites after first project creation."),
        ],
        ActionItems:
        [
            new MeetingActionItem("a1", "Move the invite step after project creation", "kofi", new DateOnly(2026, 11, 3)),
        ])
    {
        Platform = "Video call",
        StartsAt = new DateTime(2026, 10, 27, 10, 30, 0),
        DurationMinutes = 48,
        TranscriptWords = 4_812,
    },
    SendHandler = async (item, target, cancellationToken) =>
    {
        var issue = await tracker.CreateAsync(item.Text, target.Id, cancellationToken);
        return new MeetingSummarySendResult(issue.Key, issue.Url);
    },
    OnActionItemChanged = (item, done) => Log($"{item.Id} -> {done}"),
    OnActionItemSent = (item, target, result, isSim) => Log($"Sent {item.Id} to {target.Name}: {result?.Reference}"),
};
```

既可显式驱动 `Status`（`Summarizing`、`Ready`、`Error`），也可接入异步流式 `Summarizer`（`Func<CancellationToken, IAsyncEnumerable<MeetingSummaryData>>?`），在首个快照到达前展示微光总结骨架，之后平滑流式刷新增量纪要。若未提供 `Meeting` 与 `Summarizer`，默认播放 `Simulation`；显式设置 `Simulation = null` 则呈现无转写记录空状态（`"No transcript to summarize"`）。

### 结构组成

1. **页眉**：`36 px` 平台徽标块（`PlatformMark` 或默认视频图标）、二级标题 `Title`、平台/日期/时长元数据以及参会者头像堆叠（`Attendees`）。
2. **主体区域**：在微光 **Summarizing** 骨架（`3` 条呼吸占位条）、**Summary / Decisions / Action items** 内容区（空分区自动省略）、带 `ErrorText` 与 **Try again** 的 **Error** 状态以及无转写 **Empty** 状态间平滑切换。
3. **待办行**：`16 px` 手绘复选框（`32 px` 点击热区）配合 `240 ms` 自左向右删除线横扫动画、可交互时间戳原话按钮（`OnQuoteOpened`）、负责人/截止日期元数据，以及多目标发送按钮（`Idle` → `Sending` 加载圈 → 带单号的 `Sent` 徽标或 `Failed` 重试）。
4. **页脚**：模型署名（`ModelName`）、`TranscriptWords` 转写词数、滚动等宽完成计数、Copy → Check 变形复制按钮（`OnCopy`）与 **Regenerate**（`OnRegenerate`）。

## 示例

### 流式生成与重播

开启 `AutoPlay="true"` 与 `StreamIn="true"` 时，组件先播放约 `1 s` 的微光总结动画，随后以每 `34 ms` 输出 `3–8` 个词、单块 `140 ms` 淡入的节奏写出全部纪要，并支持点击页脚 **Regenerate** 重新触发总结或模拟回放。

<Demo name="Streaming Pass & Replay" />

### 总结中、错误与空状态

| `MeetingSummaryStatus` | 主体展示 |
| --- | --- |
| `Summarizing` | 微光 `"Summarizing transcript"` 标签与 3 条呼吸占位骨架条 |
| `Ready` | 渲染 Summary、Decisions 与 Action items（空分区自动省略） |
| `Ready`（且 `IsEmpty == true`） | 显示 `"No transcript to summarize"` 空记录提示 |
| `Error` | 显示 `"Couldn't summarize this meeting"`、`ErrorText` 与 **Try again** |

在 `< 520 px` 宽度下，待办负责人自动缩写为名字（读屏器仍保留全名）以确保元信息保持单行；在 `< 460 px` 下，参会者头像堆叠移至日期行下方。

<Demo name="Summarizing, Error & Empty States" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnActionItemChanged`、`OnActionItemSent`、`OnCopy`、`OnQuoteOpened`、`OnReady`、`OnRegenerate`、`OnSendActionItem`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层由单一 `UIClock` 帧循环驱动，每帧零 DOM 重建，并在落定后停止一切空闲计时器：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| `Summarizing` 骨架 | 微光标签配合 3 条呼吸占位条（约 `1 s`） | 等长等待，无微光 | 静态骨架 |
| 逐词流式输出 | 每 `34 ms` 输出 `3–8` 词，每批 `140 ms` 淡入 | 整段一次性出现 | 整段一次性出现 |
| 勾选 / 取消待办 | `160 ms` 填充、`200 ms` 绘勾、`240 ms` `1 px` 删除线横扫（取消为 `120 ms` 反向） | 立即切换最终状态 | 立即切换最终状态 |
| 发送目标按钮 | 图标、加载圈与已发送单号徽标在平滑宽度过渡内交叉淡化 | 短交叉淡化，宽度立即切换 | 立即切换 |
| 转写原话浮层 | 悬停或聚焦后 `160 ms` 淡入并上移 `3 px`；下方不足时自动上翻 | 淡入，无位移 | 立即显示 |

## 无障碍与键盘

- 卡片作为具名区域呈现，会议标题为二级标题，各个非空分区（`Summary`、`Decisions`、`Action items`）为三级标题。
- 时间戳按钮在引文浮层打开时设置 `aria-expanded`；复选框具有 `checkbox` 角色（`aria-checked`）、`32 px` 触控热区以及包含完整待办文案的无障碍标签。
- 礼貌型实时区域（`aria-live="polite"`）播报总结开始、完成、勾选变更与推送结果（未配置 `SendHandler` 时注明为本地模拟发送），发送失败同时展示警示图标与 **Retry** 按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次经过参会者头像栈、时间戳原话按钮、待办复选框、发送目标按钮、Copy 与 Regenerate。 |
| 聚焦时间戳按钮 | 展开对应要点或待办的转写原话卡片。 |
| `Enter` / `Space` | 在时间戳上固定/关闭原话，在复选框上切换完成状态，在发送按钮上推送至目标系统。 |
| `Escape` | 关闭当前打开的转写原话浮层。 |

## API 参考

`MeetingSummary` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | 挂载后是否自动播放总结阶段与逐词流式输出演示。 |
| `ErrorText` | `string?` | `null` | `Status` 为 `Error` 时展示的错误说明文本。 |
| `Labels` | `MeetingSummaryLabels` | `Default` | 组件使用的本地化文案与格式化回调配置。 |
| `Meeting` | `MeetingSummaryData?` | `null` | 结构化会议纪要数据；为 `null` 时回退到示例或模拟（显式设 `Simulation = null` 则为空态）。 |
| `ModelName` | `string` | `"Claude Sonnet 4"` | 页脚署名的总结模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `SendTargetName` | `string` | `"Linear"` | 未设置 `SendTargets` 时主发送按钮显示的默认目标名称。 |
| `Simulation` | `MeetingSummarySimulation?` | `null` | `Meeting` 与 `Summarizer` 为空时播放的模拟数据；显式设为 `null` 可展示无转写空状态。 |
| `Status` | `MeetingSummaryStatus?` | `null` | 显式状态覆盖（`Summarizing`、`Ready`、`Error`）；为 `null` 时由 `AutoPlay` / `Summarizer` 驱动。 |
| `StreamIn` | `bool` | `true` | 从 `Summarizing` 切至 `Ready` 时是否以每 `34 ms` `3–8` 词的节奏流式写出。 |
| `TranscriptWords` | `int` | `0` | 可选转写词数覆盖值；为 `0` 时读取 `Meeting.TranscriptWords`。 |
| `SendTargets` | `IReadOnlyList<MeetingSummarySendTarget>?` | `[Issues, Docs]` | 待办事项可推送的目标系统列表。 |
| `OnActionItemChanged` | `Action<MeetingActionItem, bool>?` | `null` | 待办复选框勾选状态改变时触发。 |
| `OnActionItemSent` | `Action<MeetingActionItem, MeetingSummarySendTarget, MeetingSummarySendResult?, bool>?` | `null` | 待办推送完成时触发，传入事项、目标、结果与是否为模拟发送。 |
| `OnCopy` | `Action<string>?` | `null` | 点击 **Copy** 时触发，传入格式化后的纯文本会议纪要。 |
| `OnQuoteOpened` | `Action<MeetingSummaryPoint, MeetingSummaryQuote>?` | `null` | 打开某条要点的转写原话卡片时触发。 |
| `OnReady` | `Action<MeetingSummary>?` | `null` | 组件挂载完成时触发，传入组件实例。 |
| `OnRegenerate` | `Action?` | `null` | 点击 **Regenerate** 或 **Try again** 时触发。 |
| `OnSendActionItem` | `Action<MeetingActionItem, string>?` | `null` | 待办推送成功后触发的兼容回调，传入事项与引用单号字符串。 |
| `SendHandler` | `Func<MeetingActionItem, MeetingSummarySendTarget, CancellationToken, Task<MeetingSummarySendResult?>>?` | `null` | 自定义异步推送委托；为 `null` 时在 `UIClock` 上模拟推送流程。 |
| `Summarizer` | `Func<CancellationToken, IAsyncEnumerable<MeetingSummaryData>>?` | `null` | 异步流式总结委托，逐步产出增量 `MeetingSummaryData` 快照。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整逐词流式淡入、微光骨架、手绘对勾与删除线横扫动画。 |
| `Reduced` | `1` | 减弱动效：纪要整段直接显示，短交叉淡化，省略微光与横扫动画。 |
| `Off` | `2` | 关闭动效：纪要、勾选状态、原话浮层与发送状态立即到位。 |

### `MeetingActionItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于追踪勾选与推送状态的稳定唯一标识。 |
| `Text` | `string` | `—` | 待办任务正文描述。 |
| `OwnerId` | `string?` | `—` | 可选的责任人 `MeetingAttendee.Id`。 |
| `Due` | `string?` | `—` | 显示在待办下方的格式化截止日期文本。 |
| `IsDone` | `bool` | `—` | 初始勾选完成状态。 |
| `Quote` | `MeetingSummaryQuote?` | `—` | 可选的关联转写原话（绑定至时间戳按钮）。 |
| `DueDate` | `DateOnly?` | `—` | 可选结构化截止日期，通过 `MeetingSummaryLabels.Due` 本地化格式化。 |

### `MeetingAttendee` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `OwnerId` 与 `SpeakerId` 引用的参会者唯一标识。 |
| `Name` | `string` | `—` | 参会者全名（在 `< 520 px` 紧凑元数据中自动简写为名字）。 |
| `Role` | `string?` | `—` | 可选团队或职位说明，显示在提示信息与原话卡片中。 |
| `AvatarUrl` | `string?` | `—` | 可选头像图片地址；为 `null` 时自动绘制姓名首字母徽标。 |

### `MeetingSummaryData` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 卡片页眉展示的会议标题。 |
| `DateLabel` | `string` | `—` | 未设置 `StartsAt` 时展示的日期文本。 |
| `DurationLabel` | `string` | `—` | `DurationMinutes` 为 `0` 时展示的时长文本。 |
| `Attendees` | `IReadOnlyList<MeetingAttendee>` | `—` | 页眉头像堆叠展示的参会者列表。 |
| `Summary` | `IReadOnlyList<MeetingSummaryPoint>` | `—` | **Summary** 分区展示的要点列表。 |
| `Decisions` | `IReadOnlyList<MeetingSummaryPoint>` | `—` | **Decisions** 分区展示的决策列表。 |
| `ActionItems` | `IReadOnlyList<MeetingActionItem>` | `—` | **Action items** 分区展示的可交互待办列表。 |
| `Platform` | `string` | `—` | 会议平台名称（`"Video call"`、`"Google Meet"`、`"Zoom"`）；为空时隐藏。 |
| `PlatformMark` | `SvgDocument?` | `—` | 自定义 `24 × 24` 描边平台图标；为 `null` 时绘制默认视频图标。 |
| `StartsAt` | `DateTime?` | `—` | 可选结构化本地开始时间，通过 `Labels.StartsAt` 格式化。 |
| `DurationMinutes` | `int` | `—` | 可选结构化会议分钟数，通过 `Labels.Duration` 格式化。 |
| `TranscriptWords` | `int` | `—` | 页脚展示的转写词数（为 `0` 时隐藏）。 |
| `IsEmpty` | `bool` | `—` | 当 `Summary`、`Decisions` 与 `ActionItems` 均为空时返回 `true`。 |

### `MeetingSummaryLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Summary` | `string` | `—` | **Summary** 分区标题。 |
| `Decisions` | `string` | `—` | **Decisions** 分区标题。 |
| `ActionItems` | `string` | `—` | **Action items** 分区标题。 |
| `Summarizing` | `string` | `—` | 总结骨架阶段微光显示的提示文案。 |
| `ErrorTitle` | `string` | `—` | 错误状态主标题（`"Couldn't summarize this meeting"`）。 |
| `ErrorFallback` | `string` | `—` | `ErrorText` 为 `null` 时的兜底错误说明。 |
| `TryAgain` | `string` | `—` | 错误状态重试按钮文案。 |
| `EmptyTitle` | `string` | `—` | 无转写记录空状态主标题。 |
| `EmptyText` | `string` | `—` | 无转写记录空状态正文说明。 |
| `Regenerate` | `string` | `—` | 页脚重新生成按钮文案与提示。 |
| `Copy` | `string` | `—` | 页脚复制按钮文案与提示。 |
| `Copied` | `string` | `—` | 复制成功后的短暂确认文案。 |
| `SummarizedBy` | `Func<string, string>` | `—` | 格式化页脚模型署名（如 `"Summarized by Claude Sonnet 4"`）。 |
| `Words` | `Func<int, string>` | `—` | 格式化页脚转写词数（如 `"4,812 words"`）。 |
| `Duration` | `Func<int, string>` | `—` | 格式化分钟时长（如 `"34 min"`、`"1 h 05 min"`）。 |
| `StartsAt` | `Func<DateTime, string>` | `—` | 格式化页眉中的本地开始时间。 |
| `Due` | `Func<DateOnly, string>` | `—` | 格式化结构化 `DateOnly` 截止日期（如 `"Due Oct 31"`）。 |
| `Attendees` | `string` | `—` | 参会者头像堆叠的无障碍名称。 |
| `ShowQuote` | `Func<string, string>` | `—` | 格式化时间戳按钮的无障碍名称（如 `"Show quote at 12:04"`）。 |
| `UnknownSpeaker` | `string` | `—` | 当 `SpeakerId` 未匹配到参会者时原话浮层显示的发言人回退名称。 |

### `MeetingSummaryPoint` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于流式增量比对与原话展开切换的稳定唯一标识。 |
| `Text` | `string` | `—` | 摘要或决策条目正文文本。 |
| `Quote` | `MeetingSummaryQuote?` | `—` | 可选的带时间戳转写引文依据。 |

### `MeetingSummaryQuote` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SpeakerId` | `string` | `—` | 被引用发言人的 `MeetingAttendee.Id`。 |
| `Timestamp` | `string` | `—` | 时间戳按钮显示的格式化时间字符串（如 `"4:12"`）。 |
| `Text` | `string` | `—` | 原话浮层展示的会议转写摘录原文。 |
| `At` | `TimeSpan?` | `—` | 可选录音时间偏移量；设置时自动格式化为 `Timestamp`。 |
| `EffectiveTimestamp` | `string` | `—` | 实际解析显示的时间戳文本（`Timestamp` 或格式化后的 `At`）。 |

### `MeetingSummarySendResult` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Reference` | `string?` | `—` | 目标系统返回的工单号或引用标识（如 `"ENG-31"`）。 |
| `Url` | `Uri?` | `—` | 可选的外部跳转链接，点击已发送徽标时打开。 |

### `MeetingSummarySendTarget` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 发送目标稳定唯一标识（`"issues"`、`"docs"`、`"linear"`）。 |
| `Name` | `string` | `—` | 目标按钮显示名称（`"Issues"`、`"Docs"`、`"Linear"`）。 |
| `Mark` | `SvgDocument?` | `—` | 可选 `24 × 24` 描边 SVG 图标；为 `null` 时绘制默认发送图标。 |

### `MeetingSummarySimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Meeting` | `MeetingSummaryData?` | `—` | `Meeting` 与 `Summarizer` 为空时播放的模拟会议纪要。 |
| `ModelName` | `string?` | `—` | 未显式覆盖 `ModelName` 时页脚署名的模拟模型名称。 |
| `ReferenceFormats` | `IReadOnlyDictionary<string, string>?` | `—` | 按目标 `Id` 配置的模拟单号格式（如 `"ARC-{0}"`、`"ISS-{0}"`）；未配置时显示 `"Sent"`。 |
| `FirstReferenceNumber` | `int` | `—` | 模拟推送起始编号（默认 `411`）。 |

### `MeetingSummaryStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Summarizing` | `0` | 正在生成纪要：显示微光提示标签与呼吸骨架条。 |
| `Ready` | `1` | 纪要已就绪（当 `Meeting.IsEmpty` 为 `true` 时呈现无转写空状态）。 |
| `Error` | `2` | 生成失败：展示错误标题、`ErrorText` 与 **Try again**。 |

## 相关组件

- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。
- [Checkbox](/arc/checkbox)：用于独立任务列表的基础复选框原语。
- [Avatar](/arc/avatar) 与 [Avatar group](/arc/avatar-group)：参会人头像与堆叠展示组件。
- [Copy button](/arc/copy-button)：带复制成功确认的轻量复制按钮。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/MeetingSummary.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
