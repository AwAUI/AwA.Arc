---
title: "语音朗读播放器 Speech player"
summary: "AI 回复朗读播放器：Read aloud 一键切换为与操作行等高的紧凑播放器，支持卡拉 OK 式逐词同步高亮、波形或极简轨道拖拽预览、倍速切换与音色选择。"
---

<Demo name="Read aloud with synchronized word highlight & waveform scrubber" />

## 何时使用

`SpeechPlayer` 为 AI 回复提供逐词同步高亮的朗读体验。正文下方是一条 `32 px` 高的操作坞（触屏设备为 `36 px`），点击 `Read aloud` 后原地切换为完整播放器——包含播放/暂停/重试按钮、`±5s` 快进快退、支持悬浮时间预览的波形或极简进度条、已播/总时长（或剩余倒计时）、`0.75×`–`2×` 倍速切换、音色选择弹出菜单以及 `Stop reading`。朗读期间，正在发音的词位于平滑滑动的 `AccentSubtle` 高亮胶囊上，未读词保持 58% 柔和暗化，点击任意单词还可直接跳转至对应时间点。

- **对话与问答界面**：让用户直接收听长回答并同步在正文中追踪朗读位置。
- **无障碍与免手眼阅读**：辅助收听长篇摘要、汇报或文档回答。
- **语音合成音色与倍速试听**：在真实产品文案上对比不同语音风格和朗读节奏。

## 何时不用

- **用户语音输入转文字**：请使用 [Dictation button](/arc/dictation-button) 或 [Voice recorder](/arc/voice-recorder)。
- **音乐、播客或无逐词高亮需求的纯音频**：请使用 [Audio player](/arc/audio-player)。
- **未剥离 Markdown 或代码标记的文本**：传入 `Text` 前请先清洗非朗读符号，因为每个空白分隔词都会一一对应一个高亮步。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与多模态控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

将待朗读文本传给 `Text`（空行分段），并连接 `Synthesize` 返回包含 `ISpeechAudio` 适配器、可选逐词对齐 `Timings`（`SpeechWordTiming`）及/或 `Duration` 的 `SpeechAudio`。若省略 `Timings`，播放器会自动调用 `SpeechSimulation.EstimateTimings` 估算时长并按音频长度对齐（`SpeechSimulation.FitTimings`）。留空 `Synthesize` 则运行内置静默定时模拟。

```xml
@using AwA.Arc.Special.Ai

<SpeechPlayer Text="@_replyText"
              AuthorName="Claude Sonnet 4"
              ScrubberStyle="SpeechScrubberStyle.Waveform"
              Variant="SpeechPlayerVariant.Card"
              Voices="@_voices"
              Synthesize="@SynthesizeSpeechAsync"
              OnWordChanged="@(e => UpdateCaption(e.Word))"
              OnStateChanged="@(s => LogState(s))" />
```

```csharp
var player = new SpeechPlayer
{
    Text = message.PlainText,
    AuthorName = "Claude Sonnet 4",
    Voices =
    [
        new SpeechVoice("ava", "Ava", "Warm and conversational"),
        new SpeechVoice("leo", "Leo", "Calm, lower register"),
    ],
    Synthesize = async request =>
    {
        var speech = await ttsClient.SpeakAsync(
            request.Text,
            request.Voice.Id,
            request.CancellationToken);

        return new SpeechAudio
        {
            Audio = new AppAudioAdapter(speech.Stream),
            Timings = speech.Words
                .Select(w => new SpeechWordTiming(w.Start, w.End))
                .ToList(),
        };
    },
    OnWordChanged = e => captionLabel.Text = e.Word,
    OnVoiceChanged = voice => SavePreferredVoice(voice.Id),
};
```

### 结构与状态

1. **作者行**：回复上方的可选 16 px `AuthorMark` 与 `AuthorName`（`AuthorName` 为 `null` 时隐藏）。
2. **同步高亮文稿**：多段落保留式绘制层，已读词呈完整前景色，当前词附着在平滑滑动的 `AccentSubtle` 胶囊上，未读词以 `58%` 不透明度显示；点击任意词可直接跳转播放位置。
3. **32 px 操作 / 播放坞**：在操作行（`Read aloud`、复制、赞/踩或自定义 `Actions`）与紧凑播放器（播放/暂停/重播/重试/加载圈、可选 `±SkipStepSeconds` 按钮、波形或轨道进度条、已播/总时长或剩余倒计时、倍速循环、音色弹出菜单及 `Stop reading`）之间原地切换。
4. **生命周期状态（`SpeechPlayerState`）**：`Idle`、`Preparing`（加载圈 + `"Preparing Ava's voice"` 微光）、`Playing`、`Paused`、`Finished`（`Play again`）与 `Failed`（`Retry` + 内联错误提示）。播放中途切换音色会取消旧请求，拉取新音色（已缓存音色立即命中），并从当前正在朗读的词继续。

### 对话流精简样式与极简轨道进度条

设置 `Variant="SpeechPlayerVariant.Plain"` 与 `ScrubberStyle="SpeechScrubberStyle.Track"` 可直接嵌入聊天记录气泡而无双重边框，提供悬停加粗的 `3→5 px` 细轨道、`12 px` 滑块与悬浮时间预览。

<Demo name="Plain chat-column variant with minimal track scrubber" />

### 失败恢复与一键重试

当 `Synthesize` 抛出异常时，播放器在时间线旁显示危险警示图标与错误原因，圆形播放按钮同步形变为 `Retry`。点击 `Retry`（或调用 `Retry()`）即可无损重发起语音合成，全过程零 DOM 重建。

<Demo name="Failure & one-click retry recovery" />

### 动效合规（Reduced 与 Off）

在 `Reduced` 动效下，同行高亮滑动与双音色交替循环均关闭，仅保留柔和的词不透明度淡入；在 `Off` 动效下，高亮、未读暗化与按钮图标切换全部立即到位。替换 `Labels` 为自定义的 `SpeechPlayerLabels` 即可本地化所有按钮、音色提示与播报文本。

<Demo name="Motion compliance (Reduced & Off)" />

### 组合属性与设计 Token

`SpeechPlayer` 支持 `Class` 与 `Rest`，其保留式绘制层消费以下主题 Token：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

所有文稿逐词高亮、进度条、播放/暂停/加载圈形变及操作坞行切换均运行在单一 `UIClock` 循环上，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 操作坞切换（`Read aloud` ↔ 播放器） | 在固定 `32 px` 槽位内 `100 ms` 淡出、`160 ms` 淡入并上移 `2 px` | `120 ms` 交叉淡化 | 立即切换 |
| 同行高亮胶囊滑动 | `1×` 下 `150 ms`、`1.5×` 下 `100 ms`、`2×` 下 `75 ms`（换行直接切换） | 立即移动 | 立即切换 |
| 词语不透明度与暗化 | 高亮落定后由 `58%` 渐显至 `100%`；启停时暗化 `160 ms` 淡入淡出 | 保持淡入淡出 | 立即切换 |
| 进度条悬停 / 拖动与播放按钮 | 轨道 `160 ms` 加粗及 `0.26 s` 无回弹按钮形变 | `120 ms` 淡入淡出 | 立即切换 |
| `SpeechSimulation` 循环播放 | 停顿 `1.6 s` 后交替使用前两个音色循环，直到用户交互 | 仅朗读一遍 | 仅朗读一遍 |

## 无障碍与键盘

- **状态感知播放按钮与滑块**：播放按钮随状态动态更新无障碍名称（`Play`、`Pause`、`Play again`、`Retry`、`Preparing audio`）；进度条暴露 `aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与每秒更新一次的 `aria-valuetext`（如 `"0:04 of 0:22"`）。
- **礼貌实时播报**：`aria-live="polite"` 区域朗读开始朗读（如 `"Reading with Ava at 1×"`，`IsSimulated` 时附带模拟说明）、暂停位置、切换音色、朗读完成、倍速调整与错误详情。
- **严谨焦点管理**：激活 `Read aloud` 时自动将焦点移至播放按钮；激活 `Stop reading` 时将焦点归还 `Read aloud`；淡出隐藏的另一半操作坞离开焦点顺序。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 空闲时经过 `Read aloud` 与操作按钮；播放器打开后经过播放/暂停、快进快退、进度条、倍速、音色选择器与 `Stop reading`。 |
| `Enter` / `Space` | 在 `Read aloud` 上展开并开始朗读，在播放按钮上切换播放/暂停，循环切换倍速，打开音色菜单，或从 `Stop reading` 关闭播放器。 |
| `ArrowLeft` / `ArrowRight` | 聚焦在进度条上时，向后或向前快进/快退 `2 秒`。 |
| `PageUp` / `PageDown` | 聚焦在进度条上时，向前或向后跳转 `10 秒`。 |
| `Home` / `End` | 跳至朗读回复的开头或结尾。 |
| `Space` / `K` | 聚焦在进度条上时直接切换播放与暂停。 |
| `ArrowUp` / `ArrowDown` | 在音色选择弹出菜单中上下切换音色（`Enter` 选中，`Escape` 关闭菜单）。 |

## API 参考

`SpeechPlayer` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AuthorMark` | `SvgDocument?` | `Sparkles` | 回复上方以 `16 px` 绘制的可选 24 × 24 描边作者图标；设为 `null` 隐藏。 |
| `AuthorMarkColor` | `Color?` | `null` | `AuthorMark` 的可选自定义颜色；默认使用主题 `Accent`。 |
| `AuthorName` | `string?` | `"Arc Assistant"` | 回复上方显示的作者/模型名称（设为 `null` 隐藏整行）。 |
| `AutoPlay` | `bool?` | `null` | 挂载后是否自动开始朗读（`null` 时仅在播放 `Simulation` 时自动开始，显式设 `Text` 时关闭）。 |
| `ContainerWidthOverride` | `double?` | `null` | 用于确定性测试窄容器断点（`< 440 px`）的可选宽度覆盖（px）。 |
| `DurationSeconds` | `double` | `9` | 显式模拟时长覆盖（秒）；设置后估算的逐词时间会按该时长缩放对齐。 |
| `IsPaused` | `bool` | `false` | 精确冻结全部播放定时器与动画且零活动定时器。 |
| `IsSimulated` | `bool?` | `null` | 是否在音色菜单与播报中注明无实际音频输出（`null` 在 `Synthesize` 为 `null` 时自动为 `true`）。 |
| `Labels` | `SpeechPlayerLabels` | `Default` | 操作坞按钮、错误文案、倍速与实时播报的完整本地化表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `ScrubberStyle` | `SpeechScrubberStyle` | `Waveform` | 时间轴进度条外观：`Waveform` 波形柱或极简 `Track` 轨道。 |
| `SelectedVoiceId` | `string?` | `null` | 当前选中的音色 ID（`null` 选首个可用音色）；播放中修改会无缝切换音色并从当前词续播。 |
| `ShowRemainingTime` | `bool` | `false` | 是否显示剩余倒计时（`-0:18`）而非总时长；点击右侧时间文本可实时切换。 |
| `ShowsDefaultActions` | `bool` | `true` | 当 `Actions` 为 `null` 时是否显示默认的 `Copy`、`Good response` 与 `Bad response` 按钮。 |
| `ShowsSkipControls` | `bool` | `true` | 宽度充足时是否在操作坞显示 `±SkipStepSeconds` 快进/快退按钮。 |
| `Simulation` | `SpeechSimulation?` | `null` | 未显式设置 `Text` 时展示的自播放演示模拟数据。 |
| `SkipStepSeconds` | `double` | `5` | 快进与快退按钮每次跳转的秒数（默认 `5 s`）。 |
| `Speed` | `SpeechSpeed` | `Normal` | 当前倍速档位（`0.75×`、`1×`、`1.25×`、`1.5×`、`2×`）。 |
| `Text` | `string?` | `DefaultReplyText` | 要朗读的回复文本（空行分段，空白分隔的每个词对应一个高亮步）。 |
| `Variant` | `SpeechPlayerVariant` | `Card` | 外观变体：`Card`（带边框与内边距）或 `Plain`（无边框零内边距，适配聊天列）。 |
| `SpeedPresets` | `IReadOnlyList<SpeechSpeed>?` | `AllSpeedPresets` | 倍速按钮循环切换的速率列表（默认 `0.75×`、`1×`、`1.25×`、`1.5×`、`2×`）。 |
| `Voices` | `IReadOnlyList<SpeechVoice>?` | `null` | 音色选择器中提供的音色列表（`null` 时回退为 `Simulation.Voices` 或默认音色）。 |
| `Actions` | `Node?` | `null` | `Read aloud` 后的可选自定义操作节点，替换默认 Copy/Good/Bad 按钮。 |
| `OnCopy` | `Action<string>?` | `null` | 点击复制按钮时触发，传入完整朗读文本。 |
| `OnReady` | `Action<SpeechPlayer>?` | `null` | 组件挂载后回调，返回当前实例。 |
| `OnSpeedChanged` | `Action<SpeechSpeed>?` | `null` | 播放倍速 `Speed` 改变时触发。 |
| `OnStateChanged` | `Action<SpeechPlayerState>?` | `null` | 播放状态 `State` 发生跃迁时触发。 |
| `OnVoiceChanged` | `Action<SpeechVoice>?` | `null` | 当前生效音色 `EffectiveVoice` 改变时触发。 |
| `OnWordChanged` | `Action<SpeechWordEventArgs>?` | `null` | 正在朗读的高亮词语索引改变时触发。 |
| `Synthesize` | `Func<SpeechRequest, Task<SpeechAudio>>?` | `null` | 可取消的 TTS 合成回调，返回 `ISpeechAudio`、逐词时间及/或时长（为 `null` 时运行定时模拟）。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `Announcement` | `string?` | `null` | 只读属性，返回最近一次礼貌实时播报内容。 |
| `CurrentWordIndex` | `int` | `-1` | 只读属性，返回当前高亮朗读词的从零起始索引。 |
| `Duration` | `TimeSpan` | `0s` | 只读属性，返回 `1×` 时间轴上的总时长。 |
| `EffectiveVoice` | `SpeechVoice` | `First voice` | 只读属性，返回当前实际使用的音色（`SelectedVoiceId`、首个可用或默认音色）。 |
| `IsOpen` | `bool` | `false` | 只读属性，指示紧凑播放器操作坞当前是否处于展开状态。 |
| `Position` | `TimeSpan` | `0s` | 只读属性，返回 `1×` 时间轴上的当前播放位置。 |
| `State` | `SpeechPlayerState` | `Idle` | 只读属性，返回当前播放生命周期状态。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整同行高亮滑动、操作坞交叉淡化、播放按钮形变与双音色交替循环。 |
| `Reduced` | `1` | 减弱动效：保留词语不透明度渐变，禁用高亮滑动与双音色循环。 |
| `Off` | `2` | 关闭动效：高亮、暗化与操作坞图标切换立即到位。 |

### `SpeechAudio` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Audio` | `ISpeechAudio?` | `—` | 实现 `ISpeechAudio` 的音频播放适配器，静默定时模拟时为 `null`。 |
| `Timings` | `IReadOnlyList<SpeechWordTiming>?` | `—` | 与 `Text` 中空白分隔词一一对应的起止时间戳列表；为 `null` 时自动估算。 |
| `Duration` | `TimeSpan?` | `—` | `1×` 时间轴上的语音总时长；在 `Timings` 为 `null` 时用于对齐估算时间。 |

### `SpeechPlayerLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ReadAloud` | `string` | `—` | 操作行中触发朗读的 `Read aloud` 按钮文案。 |
| `Player` | `string` | `—` | 紧凑播放器操作坞的无障碍分组名称。 |
| `Play` | `string` | `—` | 暂停或就绪时播放按钮的无障碍名称。 |
| `Pause` | `string` | `—` | 播放中暂停按钮的无障碍名称。 |
| `PlayAgain` | `string` | `—` | 朗读结束后重播按钮的无障碍名称。 |
| `Retry` | `string` | `—` | 合成失败后重试按钮的无障碍名称。 |
| `PreparingAudio` | `string` | `—` | 语音准备期间播放按钮的无障碍名称。 |
| `PreparingVoice` | `Func<string, string>` | `—` | 准备音色时显示微光状态的格式化函数（如 `"Preparing Ava's voice"`）。 |
| `SkipBack` | `string` | `—` | 快退按钮的无障碍名称。 |
| `SkipForward` | `string` | `—` | 快进按钮的无障碍名称。 |
| `Progress` | `string` | `—` | 时间轴进度条滑块的无障碍名称。 |
| `PositionOf` | `Func<string, string, string>` | `—` | 进度条 `aria-valuetext` 格式化函数（如 `"0:04 of 0:22"`）。 |
| `SpeedButton` | `Func<string, string>` | `—` | 倍速切换按钮的无障碍名称格式化函数（如 `"Playback speed, 1×"`）。 |
| `VoiceButton` | `Func<string, string>` | `—` | 音色选择按钮的无障碍名称格式化函数（如 `"Voice, Ava"`）。 |
| `DefaultVoice` | `string` | `—` | 当 `Voices` 为空时提供的服务默认音色名称。 |
| `SimulatedNote` | `string` | `—` | `IsSimulated` 为 `true` 时在音色菜单底部显示的提示说明。 |
| `StopReading` | `string` | `—` | `Stop reading` 按钮的无障碍名称与工具提示。 |
| `Failed` | `string` | `—` | 合成失败时显示在警示图标与错误详情旁的标题文案。 |
| `Copy` | `string` | `—` | 默认操作行中复制按钮的文案。 |
| `Copied` | `string` | `—` | 复制成功后的确认文案与无障碍播报。 |

### `SpeechPlayerState` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 显示包含 `Read aloud` 的操作行，播放器未展开。 |
| `Preparing` | `1` | 播放器已展开并等待 `Synthesize` 返回，显示加载圈与 `"Preparing..."` 微光。 |
| `Playing` | `2` | 音频/时钟推进中，高亮胶囊随朗读词同步移动。 |
| `Paused` | `3` | 暂停在当前位置，高亮停留在当前词上。 |
| `Finished` | `4` | 已朗读至最后一个词，播放按钮切换为 `Play again`。 |
| `Failed` | `5` | `Synthesize` 抛出异常，播放按钮切换为 `Retry` 并展示错误详情。 |

### `SpeechPlayerVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Card` | `0` | 带边框与内边距的独立卡片容器。 |
| `Plain` | `1` | 无边框、零内边距，便于直接嵌入聊天消息列。 |

### `SpeechRequest` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 与界面展示文稿完全一致的待合成文本。 |
| `Voice` | `SpeechVoice` | `—` | 用户当前请求的 `SpeechVoice` 对象。 |
| `CancellationToken` | `CancellationToken` | `—` | 用户切换音色、停止朗读或更换 `Text` 时触发的取消令牌。 |

### `SpeechScrubberStyle` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Waveform` | `0` | 贴合语速节奏的可交互音频波形条，支持悬浮时间戳预览。 |
| `Track` | `1` | 极简 `3→5 px` 悬停加粗进度轨道配 `12 px` 滑块与悬浮时间戳预览。 |

### `SpeechSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string?` | `—` | 模拟演示朗读的回复文本（空行分隔段落）。 |
| `AuthorName` | `string?` | `—` | 当 `SpeechPlayer.AuthorName` 未设置时显示在回复上方的作者名。 |
| `Voices` | `IReadOnlyList<SpeechVoice>` | `—` | 模拟模式下音色选择器提供的音色列表；自动播放会在前两个音色间交替。 |

### `SpeechSpeed` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Normal` | `0` | 标准 `1×` 朗读语速。 |
| `OneAndHalf` | `1` | `1.5×` 加速朗读语速。 |
| `Twice` | `2` | `2×` 两倍朗读语速。 |
| `ThreeQuarter` | `3` | `0.75×` 慢速朗读语速。 |
| `OneAndQuarter` | `4` | `1.25×` 轻快朗读语速。 |

### `SpeechVoice` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 在 `SpeechRequest.Voice` 中传递的唯一音色标识符。 |
| `Name` | `string` | `—` | 操作坞与音色菜单中显示的人类可读音色名称。 |
| `Description` | `string?` | `—` | 音色选择弹出菜单中的单行音色特点描述。 |

### `SpeechWordEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Word` | `string` | `—` | 当前高亮朗读到的词语文本。 |

## 相关组件

- [Audio player](/arc/audio-player)：无需逐词同步高亮的通用音频文件播放器。
- [Dictation button](/arc/dictation-button)：用于用户输入区的语音转文字麦克风按钮。
- [Voice recorder](/arc/voice-recorder)：带试听回放的交互式语音录制胶囊。
- [Agent status](/arc/agent-status)：紧凑的实时智能体运行状态胶囊。
- [Copy button](/arc/copy-button)：带确认状态的独立剪贴板复制按钮。

## 源码

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/SpeechPlayer.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
