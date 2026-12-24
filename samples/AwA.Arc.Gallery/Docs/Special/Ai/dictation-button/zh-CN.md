---
title: "语音听写按钮"
summary: "带实时流式语音输入的聊天输入框：麦克风向左弹性展开为录音胶囊，集成实时波形、计时器、取消与插入按钮，识别中的猜测词以柔和色调流式显示。"
---

<Demo name="Interactive voice composer with live word streaming" />

## 何时使用

`DictationButton` 将无边框多行输入框与原地变形的语音听写控件结合为一体。按下麦克风按钮后，它向左弹性展开为 `216 px` 录音胶囊，依次排列取消、实时音频波形、等宽计时器与锚定在麦克风原位的插入按钮（确保用户无需移动指针即可点击插入）。说话期间文字实时流入输入框，未确定的猜测词以 OKLab 混合浅色显示，确定后平滑落定为正文前景色。

- **聊天与智能体输入框**：适用于移动端触控输入、长提示词口述，以及需要无障碍语音输入的对话场景。
- **笔记、评论与客服回复**：先口述草稿并实时查看或微调纠错，确认无误后按 `Enter` 发送。
- **已有自定义输入栏**：可单独抽取其中的 `DictationControl` 胶囊嵌入现有工具栏，复用相同的 `240 ms` 临界阻尼弹簧与波形环形缓冲区。

## 何时不用

- **全双工实时语音通话**：当助手以语音回复而非文本插入时，请改用带通话控制的 [Voice orb](/arc/voice-orb)。
- **需要保存原始音频文件**：听写模式只保留文本并丢弃音频流；录制语音备忘录请使用 [Voice recorder](/arc/voice-recorder)。
- **带附件与工具菜单的复合提示栏**：需要附件面板、模型切换器与斜杠工具时，请使用 [AI composer](/arc/ai-composer)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<DictationButton Placeholder="Speak or type a message..."
                MaxDuration="60"
                ModelName="Whisper v3"
                OnSendRequested="@HandleSend"
                OnCommitted="@HandleCommitted" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var composer = new DictationButton
{
    Placeholder = "Message...",
    MaxDuration = 60,
    Model = new DictationModel("Whisper v3"),
    Recognizer = new MyPlatformRecognizer(),
    OnSendRequested = e =>
    {
        // 发送按钮在 Completion 完成前保持转圈，成功后自动清空输入框
        e.Completion = chatService.SendAsync(e.Text);
    },
    OnDictationCommitted = e => Analytics.Track("dictation_committed", e.WordCount),
};
```

`Text` 与 `CurrentText` 会在键盘输入、听写插入以及发送后清空中保持同步。当 `Recognizer` 为 `null` 且显式将 `Simulation` 设为 `null` 时，按下麦克风会报告 `DictationErrorCode.Unsupported`；保持默认 `Simulation` 则可离线播放包含临时猜测与自我纠正的模拟语音脚本，不访问任何真实麦克风设备。

### 结构组成

1. **卡片容器**：带 1 px 边框的 `Surface` 卡片，宽度自动填满所在容器。
2. **输入区**：无外框多行编辑器（`16/24 px`，`1` 至 `6` 行自适应增高后内部滚动），已确认词使用正文前景色，临时猜测词使用 OKLab 混合的 `InterimForeground`。
3. **工具栏（`36 px`）**：左侧标签位（依次显示 `Model`、聆听中的快捷键提示或错误说明）、右侧听写变形槽位与强调色发送按钮。
4. **录音胶囊（`216 × 36 px`）**：包含 `28 px` 取消按钮、`60 ms` 向左滚动音频波形、等宽计时器以及 `28 px` 强调色插入按钮（收尾阶段交叉淡化为转写加载圈）。

### 状态说明

| `Status` | 听写槽位显示 | 工具栏标签 |
| --- | --- | --- |
| `Idle` | `36 px` 幽灵麦克风按钮 | `Model` / `ModelName` |
| `Starting` | `216 px` 胶囊（波形静止为圆点） | 快捷键提示（`Enter` 插入，`Esc` 取消） |
| `Listening` | `216 px` 胶囊（实时波形与计时器） | 快捷键提示 |
| `Processing` | `216 px` 胶囊（插入按钮切换为转写加载圈） | `Model` / `ModelName` |
| `Denied` | 带麦克风禁用图标的 `Try again` 胶囊 | `"Microphone blocked in system settings"` |
| `Error` | 带警示图标的 `Try again` 胶囊 | 简短具体的错误原因 |

### 自定义语音识别器与模拟脚本

实现 `IDictationRecognizer` 即可接入 Whisper、Web Speech 或系统原生语音识别：`StartAsync` 在音频开始流入时完成（若麦克风被拒则抛出带 `DictationErrorCode.NotAllowed` 的 `DictationException`），运行期间通过 `DictationHandlers` 推送音量电平与累计转写结果，并在 `StopAsync` 返回最终文本。

```csharp
public sealed class MyPlatformRecognizer : IDictationRecognizer
{
    public async Task<IDictationSession> StartAsync(DictationHandlers handlers, CancellationToken cancellationToken)
    {
        var engine = await SpeechEngine.OpenAsync(cancellationToken)
            ?? throw new DictationException(DictationErrorCode.NotAllowed);
        engine.Result += (final, interim) => handlers.OnTranscript(final, interim);
        engine.Level += level => handlers.OnLevel(level);
        engine.UtteranceEnded += () => handlers.OnSpeechEnd();
        engine.Failed += code => handlers.OnError(code);
        cancellationToken.Register(engine.Dispose);
        return engine;
    }
}
```

## 示例

### 独立 `DictationControl` 胶囊

当你已有成熟的输入框时，可直接把 `DictationControl` 嵌入现有工具栏。它底层共享同一套 `DictationController` 状态机，通过 `OnTranscriptChanged`、`OnCommitted` 和 `OnCancelled` 同步实时词、确认文本与取消操作。

<Demo name="Standalone DictationControl pill" />

### 麦克风受限与错误恢复

当识别器上报 `DictationErrorCode.NotAllowed`（或 `SimulatedDictationRecognizer.Deny` 为 `true`）时，槽位弹性切换为带关闭麦克风图标的 **Try again** 按钮，工具栏同时给出权限开启指引。按下 `Escape` 可直接关闭错误提示并回到 `Idle`。

<Demo name="Blocked microphone & error recovery" />

### 动效等级合规（Reduced 与 Off）

响应式断点跟随卡片自身宽度：低于 `460 px` 隐藏快捷键提示，低于 `400 px` 缩短错误文案，`<= 360 px` 时录音期间隐藏工具栏标签，确保 `216 px` 录音胶囊在说话过程中绝不发生重排。在 `ArcMotionLevel.Reduced` 下，波形柱条按居中包络原地脉动而取消横向位移与弹簧过冲；在 `ArcMotionLevel.Off` 下静止为圆点并立即切换所有界面状态。

<Demo name="Motion compliance (Reduced & Off)" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnCancelled`、`OnCommitted`、`OnDictationCommitted`、`OnDictationStatusChanged`、`OnLiveTranscriptChanged`、`OnReady`、`OnSend`、`OnSendRequested`、`OnSpeechEnded`、`OnStatusChanged`、`OnTranscriptChanged`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层均运行在单一 `UIClock` 帧循环上，每帧零 DOM 重建，并在静止或暂停（`IsPaused`）时彻底停止计时器：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 麦克风展开为胶囊 | 向左宽度弹簧展开（`36 → 216 px`，`240 ms` 临界阻尼，无回弹） | 立即变化 | 立即变化 |
| 胶囊切换为 `Try again` | 平滑弹性过渡至实测标签宽度 | 立即变化 | 立即变化 |
| 槽位切面与工具栏标签 | 交叉淡化（旧 `100 ms` 淡出，新 `160 ms` 淡入且标签上移 `2 px`） | 短交叉淡化 | 立即切换 |
| 词语流式到达与纠错 | 新词 `140 ms` 淡入；猜测纠错时仅重新淡入发生变化的词 | 立即显示 | 立即显示 |
| 波形电平表 | `60 ms` 环形缓冲区自右向左流动，停止后收敛为圆点 | 柱条原地脉动 | 静止圆点 |

## 无障碍与键盘

- 礼貌型实时区域（`aria-live="polite"`）会播报开始聆听（及模拟状态）、正在转写、插入词数、取消、发送和错误恢复说明，同时不播报逐词流式更新，避免打断屏幕阅读器。
- 每种状态均配有语义图标与可读名称/提示（`Dictate`、`Cancel`、`Insert`、`Transcribing`、`Send`），装饰性波形标记为 `aria-hidden="true"`。
- 焦点沿操作流自然接续：激活麦克风后聚焦到 Insert，插入后焦点回到输入框文本末尾，取消后回到麦克风，失败时聚焦到 `Try again`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space`（在麦克风上） | 开始听写，并将焦点移至插入按钮。 |
| `Enter`（聆听期间） | 在卡片任意位置均可立即停止并插入当前转写文本。 |
| `Escape` | 聆听期间取消并丢弃临时文本；在 `Try again` 上关闭错误提示。 |
| `Enter` / `Shift+Enter`（在输入框内） | `Enter` 发送已编辑消息；`Shift+Enter` 插入换行。 |
| `Tab` / `Shift+Tab` | 在取消、插入与发送按钮之间移动，自动跳过隐藏的槽位切面。 |

## API 参考

`DictationButton` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | 挂载后是否自动播放脚本听写演示流程。 |
| `ContainerWidthOverride` | `double?` | `null` | 可选的固定卡片宽度覆盖值（px），用于断点测试。 |
| `Disabled` | `bool` | `false` | 是否禁用输入区、麦克风与发送按钮。 |
| `IsPaused` | `bool` | `false` | 冻结全部动画与模拟计时器，零活跃计时器残留。 |
| `Labels` | `DictationButtonLabels` | `Default` | 提示文字、快捷键说明、时间格式、错误文案与读屏播报配置。 |
| `LoopAutoPlay` | `bool` | `true` | 当 `AutoPlay` 为 `true` 时循环演示“聆听 → 插入 → 发送”，首次交互后停止。 |
| `MaxDuration` | `double` | `120` | `MaxDurationSeconds` 的别名。 |
| `MaxDurationSeconds` | `double` | `120` | 单次录音最长时间（秒），超时自动停止并插入（`<= 0` 表示不限制）。 |
| `Model` | `DictationModel?` | `null` | 工具栏左侧的富模型标签（名称与可选 24 × 24 SVG 徽标），优先于 `ModelName`。 |
| `ModelName` | `string?` | `"Whisper v3"` | 未设置 `Model` 时显示的识别或助手模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `Placeholder` | `string?` | `"Speak or type a message..."` | 输入框为空时显示的占位文本。 |
| `Recognizer` | `IDictationRecognizer?` | `null` | 自定义语音识别适配器，提供音频电平与累计转写结果。 |
| `Simulation` | `SimulatedDictationRecognizer?` | `Built-in default` | 内置离线语音模拟识别器；显式设为 `null` 且无 `Recognizer` 时报告 `Unsupported`。 |
| `Text` | `string?` | `null` | 输入框的初始或受控文本值。 |
| `Phrases` | `IReadOnlyList<DictationPhrase>?` | `null` | 供内置模拟识别器使用的自定义脚本短语列表。 |
| `OnCancelled` | `Action?` | `null` | 取消正在进行的听写时触发。 |
| `OnCommitted` | `Action<string>?` | `null` | 一轮听写提交最终文本时触发。 |
| `OnDictationCommitted` | `Action<DictationCommittedEventArgs>?` | `null` | 提交最终文本时触发，传入包含文本与词数的 `DictationCommittedEventArgs`。 |
| `OnDictationStatusChanged` | `Action<DictationStatusChangedEventArgs>?` | `null` | 状态切换时触发，传入状态与 `DictationErrorCode`。 |
| `OnLiveTranscriptChanged` | `Action<DictationTranscriptEventArgs>?` | `null` | 实时临时/已确认转写词更新时触发。 |
| `OnReady` | `Action<DictationButton>?` | `null` | 组件挂载完成时触发，传入组件实例。 |
| `OnSend` | `Action<string>?` | `null` | 用户发送已编辑消息时触发。 |
| `OnSendRequested` | `Action<DictationSendEventArgs>?` | `null` | 富发送回调，支持设置异步 `Completion` 任务驱动发送按钮加载状态。 |
| `OnSpeechEnded` | `Action?` | `null` | 识别器检测到语句结束时触发。 |
| `OnStatusChanged` | `Action<DictationStatus>?` | `null` | 听写生命周期状态变化时触发。 |
| `OnTranscriptChanged` | `Action<string>?` | `null` | 输入框正文发生变化（输入、插入或发送后清空）时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `AutoPlays` | `bool` | `只读` | 当前是否满足自动演示播放条件。 |
| `BuildCount` | `int` | `只读` | `Build` 调用次数统计（监听动画期间保持恒定）。 |
| `Controller` | `DictationController` | `只读` | 底层无界面听写状态机控制器。 |
| `CurrentText` | `string` | `只读` | 输入框当前已提交的文本内容。 |
| `Elapsed` | `TimeSpan` | `只读` | 当前录音会话的已录制时长。 |
| `Error` | `DictationErrorCode?` | `只读` | 处于 `Denied` 或 `Error` 状态时的错误码。 |
| `IsAutoPlaying` | `bool` | `只读` | 当前是否正在执行自动播放演示。 |
| `IsLoopActive` | `bool` | `只读` | 内部 `UIClock` 帧循环当前是否处于活跃调度状态。 |
| `IsSending` | `bool` | `只读` | 发送操作是否正在进行中。 |
| `LabelKind` | `string` | `只读` | 当前工具栏左侧标签展示类型（`"model"`、`"hints"`、`"error"` 或 `"none"`）。 |
| `LastAnnouncement` | `string` | `只读` | 最近一次礼貌型实时区域播报的文本。 |
| `Level` | `double` | `只读` | 当前归一化音频输入电平（`0..1`）。 |
| `Status` | `DictationStatus` | `只读` | 当前听写生命周期状态。 |
| `TimerText` | `string` | `只读` | 胶囊中显示的格式化计时器文本。 |
| `Transcript` | `DictationTranscript` | `只读` | 当前累计转写快照（`Final` 与 `Interim`）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整胶囊弹簧变形、流动波形与逐词淡入动画。 |
| `Reduced` | `1` | 减弱动效：尺寸立即切换，波形柱条原地脉动。 |
| `Off` | `2` | 关闭动效：波形静止为圆点，状态切换立即完成。 |

### `DictationButtonLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Dictate` | `string` | `—` | 麦克风触发按钮的无障碍名称与工具提示。 |
| `Cancel` | `string` | `—` | 录音胶囊内取消按钮的无障碍名称与提示。 |
| `Insert` | `string` | `—` | 录音胶囊内插入按钮的无障碍名称与提示。 |
| `Transcribing` | `string` | `—` | 收尾转写阶段插入按钮的无障碍名称与提示。 |
| `TryAgain` | `string` | `—` | 权限被拒或启动失败后重试按钮的文案。 |
| `Send` | `string` | `—` | 发送按钮的无障碍名称与提示。 |
| `Field` | `string` | `—` | 输入框的无障碍名称。 |
| `Elapsed` | `string` | `—` | 已录时长的无障碍标签。 |
| `InsertKey` | `string` | `—` | 插入快捷键帽文案（`"Enter"`）。 |
| `InsertHint` | `string` | `—` | 插入快捷键说明文案（`"to insert"`）。 |
| `CancelKey` | `string` | `—` | 取消快捷键帽文案（`"Esc"`）。 |
| `CancelHint` | `string` | `—` | 取消快捷键说明文案（`"to cancel"`）。 |
| `Time` | `Func<TimeSpan, string>` | `—` | 格式化胶囊计时器显示文本（如 `"0:07"`、`"1:05"`）。 |
| `Error` | `Func<DictationErrorCode, string>` | `—` | 工具栏完整错误文案（含修复指引）。 |
| `ErrorShort` | `Func<DictationErrorCode, string>` | `—` | 小于 `400 px` 宽度时使用的精简错误文案。 |
| `ListeningAnnouncement` | `string` | `—` | 开始聆听时的实时区域播报文本。 |
| `SimulatedAnnouncement` | `string` | `—` | 使用模拟识别器开始聆听时的播报文本。 |
| `TranscribingAnnouncement` | `string` | `—` | 收尾处理末尾词语时的播报文本。 |
| `InsertedAnnouncement` | `Func<int, string>` | `—` | 插入完成后按插入词数生成的播报文本。 |
| `CancelledAnnouncement` | `string` | `—` | 取消听写时的播报文本。 |

### `DictationCommittedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 去除首尾空白后的最终提交文本。 |
| `WordCount` | `int` | `—` | 本次听写插入的词数。 |

### `DictationController` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Recognizer` | `IDictationRecognizer?` | `—` | 语音识别源；为 `null` 时启动会失败并报告 `Unsupported`。 |
| `MaxDuration` | `TimeSpan` | `—` | 最长聆听时长，超时后自动停止并插入；`<= 0` 表示不限时。 |
| `Status` | `DictationStatus` | `—` | 当前听写会话所处的生命周期状态。 |
| `Transcript` | `DictationTranscript` | `—` | 当前会话的实时累计转写（空闲时为空）。 |
| `Error` | `DictationErrorCode?` | `—` | `Denied` 或 `Error` 状态下的错误码，其余状态为 `null`。 |
| `Level` | `double` | `—` | 驱动波形绘制的归一化音频输入电平（`0..1`）。 |
| `Elapsed` | `TimeSpan` | `—` | 当前会话的已录制时长；停止聆听后定格。 |
| `IsActive` | `bool` | `—` | 会话是否正在启动、聆听或处理中。 |
| `IsSimulated` | `bool` | `—` | 当前会话是否由 `SimulatedDictationRecognizer` 驱动。 |

### `DictationErrorCode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `NotAllowed` | `0` | 用户或系统阻止了麦克风权限，状态转为 `Denied`。 |
| `Unsupported` | `1` | 当前平台不支持语音识别或未提供识别器。 |
| `NoSpeech` | `2` | 识别器未检测到任何语音输入。 |
| `AudioCapture` | `3` | 未找到麦克风设备或无法打开音频流。 |
| `Network` | `4` | 无法连接到语音识别服务。 |
| `Failed` | `5` | 其他未分类识别错误。 |

### `DictationModel` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在工具栏上的模型名称。 |
| `Mark` | `SvgDocument?` | `—` | 名称前方的 24 × 24 描边图标；为 `null` 时默认绘制闪光图标。 |

### `DictationPhrase` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 最终确定的短语文本。 |
| `Guess` | `string?` | `—` | 可选的先流式输出、随后被纠正为 `Text` 的误听临时猜测文本。 |

### `DictationSendEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 提交发送的已修剪文本。 |
| `Completion` | `Task?` | `—` | 可选异步发送任务；任务无异常完成后自动清空输入框。 |
| `Handled` | `bool` | `—` | 若已在回调中同步完成发送且未提供 `Completion`，请设为 `true`。 |

### `DictationStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 待命状态，麦克风按钮等待触发。 |
| `Starting` | `1` | 识别器正在启动并请求麦克风权限。 |
| `Listening` | `2` | 音频采集进行中，胶囊显示波形与计时，词语流入输入框。 |
| `Processing` | `3` | 停止聆听，识别器正在结算最后几个词准备插入。 |
| `Finalizing` | `3` | `Processing` 的兼容别名。 |
| `Error` | `4` | 非权限类识别错误。 |
| `Denied` | `5` | 麦克风权限被阻止（`NotAllowed`）。 |

### `DictationStatusChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Status` | `DictationStatus` | `—` | 切换后的最新听写状态。 |
| `Error` | `DictationErrorCode?` | `—` | 处于 `Denied` 或 `Error` 时的对应错误码。 |

### `DictationTranscript` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Final` | `string` | `—` | 识别器已确认的稳定词语文本。 |
| `Interim` | `string` | `—` | 仍在识别修正中的临时猜测文本。 |
| `IsEmpty` | `bool` | `—` | `Final` 与 `Interim` 是否均为空。 |
| `Text` | `string` | `—` | 拼接后的完整转写文本（`Final` + `Interim`）。 |

### `DictationTranscriptEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Transcript` | `DictationTranscript` | `—` | 当前累计转写快照。 |
| `Final` | `string` | `—` | 已稳定的转写文本部分。 |
| `Interim` | `string` | `—` | 当前临时猜测文本部分。 |

## 相关组件

- [AI composer](/arc/ai-composer)：带附件、工具菜单与模型选择的完整提示输入栏。
- [Voice orb](/arc/voice-orb)：全双工实时语音对话球可视化组件。
- [Voice recorder](/arc/voice-recorder)：保留原始音频文件的录音控件。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。

## 源码

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/DictationButton.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
