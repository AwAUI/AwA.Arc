---
title: "起始提示词"
summary: "AI 应用空状态中的问候语与起始提示卡片：配备分类标签页、错开交叉淡化的“换一批”，以及选卡后自动填入的输入框。"
---

<Demo name="Interactive Playground" />

## 何时使用

`StarterPrompts` 用于聊天、助手或智能体工作区在第一条消息发送前的空状态。它将可选的问候语与简短说明、分类筛选标签页、换一批按钮、固定槽位卡片网格以及内置输入框组合在一起。点选卡片会把完整提示词填入输入框、聚焦输入并触发 `OnPromptSelected`；按 Enter 提交并触发 `OnSubmit` / `OnSubmitAsync`。

- **新对话或助手空状态**：在首轮对话开始前，为用户提供动词开头、可直接发送的切入点。
- **展示已连接的集成能力**：为卡片配置 `StarterPromptApp` 图标与名称（邮件、代码仓库、文档、工单、日历），直观传达助手能调用哪些工具。
- **工作区新手引导**：为新创建的工作区预置按场景（`Write`、`Code`、`Analyze`、`Plan`）分类的提示模板。

## 何时不用

- **对话已经开始之后**：多轮交流中请改用 [Chat thread](/arc/chat-thread) 中的后续建议标签或 [Ai composer](/arc/ai-composer)。
- **带关键字搜索的命令启动器**：需要输入过滤动作列表时，请使用 [Command palette](/arc/command-palette)。
- **输入框内的单条行内补全**：只需要光标前的浅色补全提示时，请使用 [Ghost text](/arc/ghost-text)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与写作类控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

不传入自定义 `Prompts` 与 `Categories` 时，`StarterPrompts` 会使用内置预设数据（`StarterPromptsPresets.DefaultPrompts`）。你也可以传入自己的 `Greeting`、`Description` 与 `ModelName`：

```xml
@using AwA.Arc.Special.Ai

<StarterPrompts
    Greeting="Good morning, Maya"
    Description="Pick a starter below or write your own instruction."
    ModelName="Qwen3.8-Max"
    VisibleCount="4"
    Placeholder="Ask anything..." />
```

### C# 代码配置与异步发送

通过 `OnSubmitAsync` 将真实发送任务赋值给 `ctx.Sending`，即可驱动发送中、已发送、停止取消与失败重试状态：

```csharp
using AwA.Arc.Special.Ai;

var prompts = new StarterPrompts
{
    Greeting = "What would you like to work on?",
    ModelName = "Qwen3.8-Max",
    Categories =
    [
        new("write", "Write", ArcIcons.PenLine),
        new("code", "Code", ArcIcons.Code),
        new("analyze", "Analyze", ArcIcons.BarChart3),
    ],
    Prompts =
    [
        new("p-1", "write", "Draft release notes", "Summarize the merged PRs from v2.4 into customer-facing release notes.", "Turn merged PRs into a crisp changelog")
        {
            App = new StarterPromptApp("Repository", ArcIcons.GitBranch),
        },
        new("p-2", "analyze", "Triage unread mail", "Group my unread emails from today by urgency and draft short replies.", "Prioritize and draft quick responses")
        {
            App = new StarterPromptApp("Mail", ArcIcons.Mail),
        },
    ],
    OnPromptSelected = prompt => telemetry.Track("starter_picked", prompt.Id),
    OnSubmitAsync = ctx =>
    {
        ctx.Sending = chatService.SendAsync(ctx.Message, ctx.Prompt?.Id, ctx.CancellationToken);
    },
};
```

## 示例

### 仅卡片网格（外接自定义输入框）

设置 `ShowsComposer="false"` 隐藏内置输入框，将分类标签页、换一批按钮与固定槽位起始卡片接入你自己的聊天输入框。点选卡片仍会更新 `CurrentText` 并触发 `OnPromptSelected`。

<Demo name="Cards-Only Deck (External Composer)" />

### 加载骨架节奏

异步加载起始提示时设置 `IsLoading="true"`（或通过 `SetLoading(bool)` 命令式切换）。占位卡片会保持与真实卡片完全一致的网格尺寸，在 `Full` 动效下以 1.6 秒为周期柔和呼吸，同时禁用换一批和卡片点击；数据到达后，真实卡片会直接在相同槽位中淡入。

<Demo name="Loading Skeleton Rhythm" />

## 结构与状态

1. **问候语与说明**：工具栏上方可选的标题（`role="heading"`、`aria-level="2"`）与一行简短说明；将 `Greeting` 或 `Description` 设为 `null` 或空字符串即可隐藏。
2. **分类工具栏**：以自动前置的 `All` 标签页开始的 `tablist`（空分类自动隐藏），由保留式 `DrawingSurface` 驱动高亮滑块，右侧搭配 `Shuffle` 按钮。
3. **固定槽位卡片网格**：渲染 `VisibleCount`（限制在 1–12，默认 4；`Count` 为别名）个固定高度为 `112 px` 的卡片槽位，全部绘制在保留式 `DrawingSurface` 上。每张卡片包含单行标题、两行说明、可选的 `StarterPromptApp` 着色图标方块与名称，以及悬停时右上角浮现的 `ArrowUpRight` 箭头。
4. **内置输入框**：当 `ShowsComposer` 为 `true` 时显示，包含独立托管状态的 `StarterPromptsComposerHost` 输入框、可选的 `ModelMark` + `ModelName` 徽章、底栏发送状态（`Sending`、`Sent`、`Stopped`、`Failed` 及 `Retry`）以及圆形发送/停止变形按钮。

### 发送生命周期

当 `OnSubmitAsync` 为 `ctx.Sending` 赋值后，底栏状态切换为 `Sending`，发送按钮变为停止方块，`CancellationToken` 持续有效直到任务结束。任务完成后输入框自动清空并显示 `Sent`（若未赋值 `Sending` 则运行模拟发送并显示 `SentSimulated`）；抛出异常时进入 `Failed`，保留当前输入内容并显示错误提示与 `Retry` 按钮；点击停止或按 `Escape` 会取消令牌并进入 `Stopped`，同时保留文本。

### 已连接应用标识

为 `StarterPrompt` 设置 `StarterPromptApp(name, mark)`，即可在卡片上以着色圆角方块绘制 `24 × 24` 描边 `SvgDocument` 图标并显示应用名称；若 `Mark` 为 `null`，则显示名称的大写首字母。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。回调均采用标准 C# 委托（`Action`、`Action<T>`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

所有基于时间的动画均由单个共享 `UIClock` 循环驱动，整个过程零 DOM 重建，并遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：

| 交互 | 完整 (`Full`) | 减弱 (`Reduced`) | 关闭 (`Off`) |
| --- | --- | --- | --- |
| 切换分类标签页 | 选中滑块以 `0.26 s` 临界阻尼弹簧平滑滑动；卡片原地切换 | 滑块直接跳转 | 立即切换 |
| 换一批或切换标签后的卡片刷新 | 按槽位错开 `35 ms × slot`：`100 ms` 淡出后 `160 ms` 淡入并上升 `2 px` | 短促透明度交叉淡化 | 立即替换 |
| 加载骨架占位 | 占位卡片以 `1.6 s` 为周期柔和呼吸 | 静止显示 | 静止显示 |
| 点选卡片填入输入框 | 输入框文本在 `160 ms` 内淡入 | 立即显示 | 立即显示 |
| 底栏发送状态与按钮 | `100 ms` 淡出 / `160 ms` 淡入；发送箭头与停止方块平滑变形 | `120 ms` 短淡化 | 立即切换 |

## 无障碍与键盘

- 问候语使用 `role="heading"` 与 `aria-level="2"`；分类标签使用 `role="tablist"` 与 `role="tab"`，配合 `aria-selected` 与漫游 `tabindex`。
- 每张起始卡片按钮通过 `Labels.CardName(title, appName, categoryLabel)` 生成完整无障碍名称，让读屏器一次性播报标题、关联应用与分类。
- 礼貌实时区域（`role="status"`、`aria-live="polite"`）会播报选卡、换一批后的数量、发送中、已发送（明确区分模拟发送）、已停止与错误信息。
- 所有可见文案与语音播报均可经由 `StarterPromptsLabels` 完整本地化。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在当前分类标签页、换一批按钮、卡片网格与输入框之间移动焦点。 |
| `ArrowLeft` / `ArrowRight` | 在分类标签页之间切换，或在卡片网格同一行左右移动焦点。 |
| `ArrowUp` / `ArrowDown` | 在卡片网格不同行之间上下移动焦点。 |
| `Home` / `End` | 跳到第一个或最后一个分类标签页或卡片槽位。 |
| `Enter` / `Space` | 激活分类标签页、选择聚焦的起始卡片或触发换一批。 |
| `Enter` | 在输入框中提交当前非空提示词。 |
| `Escape` | 发送过程中取消当前请求（`StopSending()`）并保留输入文本。 |

## 响应式与性能说明

- **响应式断点**：卡片网格在宽度 `≥ 560 px` 时以两列排布，低于该宽度自动折叠为单列；宽度低于 `480 px`（`Narrow`）时，内边距、圆角与问候语字号自动收敛一档；宽度低于 `440 px`（`Compact`）时，换一批按钮自动收起文字为纯图标按钮并保留 `aria-label`。
- **零逐帧 DOM 重建**：卡片、标签页滑块、换一批图标与底栏状态全部绘制在保留式 `DrawingSurface` 上，`StarterPromptsComposerHost` 独立隔离输入状态更新，确保 `BuildCount` 在所有交互和动画帧中保持恒定。

## API 参考

`StarterPrompts` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Count` | `int?` | `null` | `VisibleCount` 的可选别名（限制在 `1..12`）。 |
| `Description` | `string?` | `"Pick a starter below or write your own instruction."` | 标题下方的简短说明行；为 `null` 或空字符串时隐藏。 |
| `Greeting` | `string?` | `"What would you like to work on?"` | 分类标签页上方的问候标题；为 `null` 或空字符串时隐藏。 |
| `IsLoading` | `bool` | `false` | 显示呼吸加载骨架卡片，并禁用换一批与卡片点击。 |
| `Labels` | `StarterPromptsLabels` | `Default` | 可见文案、无障碍卡片名称与实时播报的完整本地化表。 |
| `ModelMark` | `SvgDocument?` | `ArcIcons.Sparkles` | 显示在 `ModelName` 旁的可选 `24 × 24` 描边模型图标。 |
| `ModelName` | `string?` | `null` | 显示在输入框底栏的可选模型名称芯片。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效级别覆盖（`Full` / `Reduced` / `Off`）；为 `null` 时跟随 `ArcThemeManager`。 |
| `Placeholder` | `string?` | `"Ask anything..."` | 输入框占位提示文本。 |
| `SelectedCategory` | `string` | `"all"` | 初始选中的分类 ID；`"all"` 会按分类轮询交错展示卡片。 |
| `ShowsComposer` | `bool` | `true` | 是否在卡片网格下方显示内置提示词输入框。 |
| `SimulatedSendDuration` | `TimeSpan` | `550 ms` | 未给 `ctx.Sending` 赋值自定义异步任务时的模拟发送时长。 |
| `Text` | `string?` | `null` | 初始输入框文本。 |
| `VisibleCount` | `int` | `4` | 同时展示的固定卡片槽位数（限制 `1..12`），防止切换标签时布局跳动。 |
| `Categories` | `IReadOnlyList<StarterPromptCategory>?` | `null` | 按顺序排列的分类标签页；会自动前置 `All` 并隐藏空分类。 |
| `Prompts` | `IReadOnlyList<StarterPrompt>?` | `null` | 起始提示词列表；`null` 时使用 `StarterPromptsPresets.DefaultPrompts`，空列表则不显示卡片。 |
| `OnCategoryChanged` | `Action<string>?` | `null` | 当前激活分类标签页变化时触发。 |
| `OnPromptSelected` | `Action<StarterPrompt>?` | `null` | 点选某张起始提示卡片时触发。 |
| `OnReady` | `Action<StarterPrompts>?` | `null` | 组件首次挂载完成时触发，传出当前 `StarterPrompts` 实例。 |
| `OnSendStatusChanged` | `Action<StarterPromptsSendStatus>?` | `null` | `SendStatus` 状态发生切换时触发。 |
| `OnSubmit` | `Action<string>?` | `null` | 输入框提交非空且去除首尾空白的消息时触发。 |
| `OnSubmitAsync` | `Action<StarterPromptsSubmitContext>?` | `null` | 接收 `StarterPromptsSubmitContext` 的异步提交钩子；赋值 `Sending` 即可接入真实请求。 |
| `Class` | `string?` | `null` | 合并到根表面节点的额外 CSS 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根节点的未匹配属性集合。 |
| `ActiveCategory` | `string` | `—` | 只读属性，返回当前激活的分类标签页 ID。 |
| `CurrentText` | `string` | `—` | 只读属性，返回当前输入框中的文本。 |
| `SendError` | `string?` | `—` | 只读属性，返回最近一次发送失败的错误消息，无错误时为 `null`。 |
| `SendStatus` | `StarterPromptsSendStatus` | `Idle` | 只读属性，返回当前发送生命周期状态。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果、错开卡片交叉淡化与骨架呼吸动画。 |
| `Reduced` | `1` | 减弱动效：仅保留短促透明度淡入淡出，无位移动画。 |
| `Off` | `2` | 关闭动效：所有状态切换与内容替换立即完成。 |

### `StarterPrompt`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 起始提示词的稳定唯一标识符。 |
| `Category` | `string` | `—` | 对应 `StarterPromptCategory.Id` 的分类 ID。 |
| `Title` | `string` | `—` | 供用户快速浏览的动词开头简短标题。 |
| `Prompt` | `string` | `—` | 选卡后填入输入框的完整提示指令。 |
| `Description` | `string?` | `null` | 标题下方可选的两行补充说明。 |
| `AppName` | `string?` | `null` | 未提供 `App` 时的旧版应用名称字符串。 |
| `App` | `StarterPromptApp?` | `null` | 显示在卡片上的已连接应用信息（名称与 `24 × 24` 描边图标）。 |

### `StarterPromptApp`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在卡片上并供读屏器朗读的应用名称（如 `"Mail"`）。 |
| `Mark` | `SvgDocument?` | `null` | 绘制在浅色底方块中的可选 `24 × 24` 描边图标；为 `null` 时显示名称首字母。 |

### `StarterPromptCategory`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `StarterPrompt.Category` 与 `SelectedCategory` 引用的分类 ID。 |
| `Label` | `string` | `—` | 显示在分类筛选标签页中的可见文本。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标签文字前的可选 `24 × 24` 描边图标。 |

### `StarterPromptsLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `All` | `string` | `"All"` | 自动前置的首个“全部”标签页文本。 |
| `Shuffle` | `string` | `"Shuffle"` | 换一批按钮上的可见文本。 |
| `ShuffleName` | `string` | `"Shuffle starter prompts"` | 换一批按钮的无障碍名称（在紧凑图标模式下生效）。 |
| `Loading` | `string` | `"Loading starter prompts"` | `IsLoading` 为 `true` 时网格的无障碍标签。 |
| `CardName` | `Func<string, string, string, string>` | `—` | 根据标题、应用名称与分类标签生成卡片无障碍名称的格式化函数。 |
| `Composer` | `string` | `"Message"` | 输入框的 `aria-label` 无障碍名称。 |
| `Send` | `string` | `"Send message"` | 空闲状态下发送按钮的无障碍名称。 |
| `StopSending` | `string` | `"Stop sending"` | 发送进行中停止按钮的无障碍名称。 |
| `Sending` | `string` | `"Sending..."` | 异步或模拟发送进行中的底栏状态文本。 |
| `Sent` | `string` | `"Sent"` | 真实异步发送完成后的底栏状态文本。 |
| `SentSimulated` | `string` | `"Sent (simulated)"` | 模拟发送完成后的底栏状态文本。 |
| `Stopped` | `string` | `"Stopped"` | 用户取消发送后的底栏状态文本。 |
| `Failed` | `string` | `"Failed to send"` | 异常没有消息时的兜底失败状态文本。 |
| `Retry` | `string` | `"Retry"` | 失败时内联重试按钮的文本。 |
| `ModelName` | `Func<string, string>` | `—` | 根据 `ModelName` 格式化底栏模型芯片的无障碍标签。 |
| `Picked` | `Func<string, string>` | `—` | 点选卡片时通过实时区域播报的提示语。 |
| `Shuffled` | `Func<int, string>` | `—` | 换一批后播报当前可见卡片数量的提示语。 |
| `SendingAnnouncement` | `string` | `"Sending message"` | 开始发送时触发的实时区域播报。 |
| `SentAnnouncement` | `string` | `"Message sent"` | 真实发送完成时触发的实时区域播报。 |
| `SentSimulatedAnnouncement` | `string` | `"Message sent (simulated)"` | 模拟发送完成时触发的实时区域播报。 |

### `StarterPromptsSendStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 当前没有正在发送的消息。 |
| `Sending` | `1` | 发送任务或模拟正在执行，发送按钮变为停止方块。 |
| `Sent` | `2` | 发送完成，输入框已清空并显示对勾确认。 |
| `Stopped` | `3` | 用户主动停止了发送，输入框文本予以保留。 |
| `Failed` | `4` | 发送抛出异常，显示警示图标、错误说明与重试按钮。 |

### `StarterPromptsSubmitContext`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Message` | `string` | `—` | 去除首尾空白后的输入框消息文本。 |
| `Prompt` | `StarterPrompt?` | `null` | 来自点选卡片时的源 `StarterPrompt`，手动输入时为 `null`。 |
| `CancellationToken` | `CancellationToken` | `—` | 用户点击停止、按 `Escape` 或组件卸载时取消的令牌。 |
| `Sending` | `Task?` | `null` | 赋值你的异步发送任务以驱动 `Sending` / `Sent` / `Failed`；留空则运行模拟发送。 |

## 相关组件

- [Chat thread](/arc/chat-thread)：首轮消息发出后的多轮会话容器。
- [Ai composer](/arc/ai-composer)：支持附件、模型选择与斜杠命令的专用提示输入框。
- [Agent status](/arc/agent-status)：运行开始后展示智能体实时状态的紧凑状态胶囊。
- [Command palette](/arc/command-palette)：面向键盘的全局搜索与命令启动面板。
- [Empty state](/arc/empty-state)：通用的空状态引导与主操作块。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/StarterPrompts.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
