---
title: "Voice recorder"
summary: "语音留言输入区与对话气泡流：录制实时滚动波形，回听并拖动定位录音片段，然后通过弹簧飞入动效直接发送为对话气泡。"
---

<Demo name="VoiceRecorder" />

## 何时使用

`VoiceRecorder` 将可滚动的语音气泡对话流与底部可形变的录音输入栏结合在一起。轻点 48 px 麦克风按钮，它会原地舒展为一条录音胶囊，显示呼吸闪烁的玫红 REC 圆点、等宽 `m:ss.d` 计时器与每 90 ms 向左滚动的实时波形；停止后胶囊无缝过渡为 40 根柱条的回听与拖动定位界面；点击发送时，胶囊会沿弹簧轨迹飞入对话流末端成为最新的一条语音气泡，而点击垃圾桶或按 `Escape` 则将其平滑收回麦克风按钮。

- **对话中的异步语音回复**：客服沟通、团队协作讨论串或客户与施工方之间互发的简短语音留言。
- **不便打字的场景**：手机端、柜台前或佩戴手套的现场作业环境。
- **先听后发的防误触流程**：发送前可先回听并拖动检查整段录音，避免误发。
- **双向混排消息流**：收到的语音居左对齐并展示 28 px 头像或首字母，自己发送的语音居右对齐。

## 何时不用

- **音乐、播客或长篇媒体播放**：请使用[正在播放 (Now playing)](/arc/now-playing)或[音频播放器 (Audio player)](/arc/audio-player)。
- **带实时字幕的免提语音对话**：请使用[语音光球 (Voice orb)](/arc/voice-orb)。
- **通过长按按钮确认高危操作**：请使用[长按确认 (Hold to confirm)](/arc/hold-to-confirm)。
- **向文本框实时口述转文字**：请使用[听写按钮 (Dictation button)](/arc/dictation-button)。
- **朗读一段文字回复**：请使用[语音朗读器 (Speech player)](/arc/speech-player)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Visuals 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Special

<VoiceRecorder Messages="@threadMessages"
               ShowHeader="true"
               ContactName="Tomas Novak"
               Topic="Garden fence"
               MaxDuration="@TimeSpan.FromSeconds(60)"
               Label="Voice messages with Tomas Novak"
               Style="max-width: 416px; height: 408px;" />
```

### C# 代码用法

```csharp
using AwA.Arc.Special;

var recorder = new VoiceRecorder
{
    Messages = VoiceRecorderSamples.Thread(),
    ShowHeader = true,
    ContactName = "Tomas Novak",
    Topic = "Garden fence",
    MaxDuration = TimeSpan.FromSeconds(60),
    SentMeta = "Just now",
    Variant = VoiceRecorderVariant.Card,
    Style = "max-width: 416px; height: 408px;",
    OnMessageSent = msg => store.Save(msg),
    OnCancelled = msg => logger.Info($"Discarded {msg.Duration}"),
};
```

### 消息模型与波形峰值

对话流按时间从旧到新接收 `IReadOnlyList<VoiceRecorderMessage>`。包含 `From` 或 `Avatar` 的消息会被识别为接收消息（`IsIncoming == true`）：居左展示 28 px 圆形头像（位图或 `From` 首字母）、柔和底色气泡与深色播放按钮；两者均为空则为自己发出的消息，居右展示前景色气泡与表面色播放按钮。`Meta` 用于在气泡下方显示 12 px 附注（如 `"10:12 AM"` 或 `"Just now"`）。

```csharp
var message = new VoiceRecorderMessage(
    Id: "fence-1",
    Duration: TimeSpan.FromSeconds(14),
    Peaks: VoiceRecorderPeaks.Generate(seed: 1, seconds: 14),
    From: "Tomas Novak",
    Meta: "10:12 AM");
```

`Peaks` 保存 `0.12`（静音）到 `0.98` 之间的归一化柱高。气泡会根据 `VoiceRecorderPeaks.BarCount` 绘制 `14 + 1.3 × seconds` 根柱条（限制在 18–36 根），因此在约 20 秒内消息越长气泡越宽。可调用 `VoiceRecorderPeaks.Resample` 将真实音频采样序列压缩到指定柱数，或用 `VoiceRecorderPeaks.Generate` 生成稳定可复现的演示波形。

### 录音、回听与麦克风接入

- **录音阶段**：显示每 1.2 s 呼吸一次的玫红圆点、`m:ss.d` 计时器及每 90 ms 新增一根柱条的左滑实时波形（左侧边缘渐隐）。达到 `MaxDuration`（默认 60 秒，最小 1 秒）时自动停止并进入 `Review`。
- **回听阶段**：保持胶囊尺寸原地交叉淡化为播放/暂停按钮、40 根可拖动定位波形条和总时长；在波形任意位置按下即可定位但不自动起播。
- **真实音频接入**：传入 `LevelSource`（`double (int take, int sample)`）即可在录音期间每 90 ms 提供 `0..1` 实时麦克风电平；留空时自动由 `VoiceRecorderPeaks.Levels` 按录音序号生成确定性模拟语音。
- **命令式控制**：通过 `OnReady` 获取实例后，可调用 `StartRecording()`、`StopRecording()`、`Send()`、`Discard()`、`ResetMessages(...)`、`PlayMessage(id)`、`PauseMessage(id)`、`SeekMessage(id, fraction)`、`ToggleReviewPlayback()` 与 `SeekReview(fraction)`。

同一时间仅允许播放一段音频：起播某条气泡会自动暂停其余气泡和回听预览，开始新录音则会暂停全部播放。

## 结构与状态

1. **顶部栏**（可选）：自定义 `Header` 节点或通过 `ShowHeader="true"` 启用自带头像/联系人/话题栏，下方由 1 px 发丝线分隔。
2. **对话流**：底部对齐的可滚动 `role="list"` 语音气泡列表，隐藏滚动条。
3. **语音气泡**：44 px 胶囊，内含 32 px 播放/暂停按钮、双色调可拖动波形（已播部分实色，未播部分 28% 不透明度）与时长文本。
4. **附注行**：气泡下方 12 px 柔和文字时间戳或状态说明。
5. **输入栏**：待机时显示提示语与 48 px 麦克风按钮；录音或回听时切换为丢弃、胶囊条与停止/发送按钮。
6. **实时播报区域**：隐藏的礼貌型实时区域，播报开始录音、录制完成时长、已发送及已丢弃状态。

### 内容准则

待机提示语保持单行简短，明确告知点击操作即可。`Meta` 使用简短的绝对或相对时间（`"10:16 AM"`、`"Just now"`），并在 `Label` 中写明对话对象（`"Voice messages with Tomas Novak"`）。

### 最佳实践

- 在 `OnMessageSent` 中及时持久化新发送的语音消息；控件自身仅将其追加到当前列表状态中。
- 为 `VoiceRecorder` 指定固定高度（或受限高度的父容器），使对话流内部滚动而非撑高整张卡片。
- 在已有外框的抽屉、侧边栏或手机宽度列中使用 `VoiceRecorderVariant.Plain`。
- 接入真实音频时保持 `LevelSource` 回调轻量，它会在录音期间每 90 ms 在 UI 时钟上触发一次。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **输入栏形变**：48 px 麦克风按钮以临界阻尼弹簧舒展为录音胶囊（丢弃时沿同弹簧收回，中途反向保留速度）；垃圾桶与停止/发送按钮以 70% 缩放弹出并在退出时于 120 ms 内淡出。
- **行内容切换与实时波形**：提示语、录音行与回听行之间伴随 2 px 模糊交叉淡化（120 ms 退场、50 ms 延迟后 240 ms 入场）；实时波形以约 55 px/s 左移，新柱条在约 110 ms 内长高。
- **发送飞入**：点击发送后，胶囊沿形变弹簧飞入对话流末尾形成气泡，列表在约 130 ms 内平滑滚至底部，麦克风按钮从 80% 缩放弹回。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）：**Full** 播放全部弹簧、滑动与模糊淡化；**Reduced** 跳过胶囊/气泡弹簧并以 90 ms 采样步进更新波形；**Off** 立即切换状态且录音圆点保持静止。全程零每帧 DOM 重建。

## 无障碍与键盘

- 根区域通过 `Label`（默认 `"Voice messages"`）命名，消息列表使用 `role="list"`，每个操作按钮均有精确的动态无障碍标签（`"Record voice note"`、`"Stop recording at 0:04"`、`"Discard voice note"`、`"Send voice note"`、`"Play preview"` 及每条气泡的播放/暂停描述）。
- 礼貌型实时区域自动播报录音开始、录制时长、发送和丢弃状态；装饰性波形、计时文本与 REC 圆点标记 `aria-hidden="true"`。
- 焦点自动衔接输入流程：麦克风将焦点交给停止按钮，停止交给发送按钮，发送或丢弃后回到麦克风按钮。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次经过头部控件、气泡播放按钮以及当前输入栏按钮（待机为麦克风；录音为垃圾桶+停止；回听为垃圾桶+回放+发送） |
| `Enter` / `Space` | 触发当前聚焦按钮的操作 |
| `Escape` | 在录音或回听阶段，从控件内部任意位置按下即可丢弃本次录音并将焦点交回麦克风 |

## API 参考

`VoiceRecorder` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ContactName` | `string` | `"Tomas Novak"` | 内置头部联系人姓名。 |
| `Label` | `string` | `"Voice messages"` | 语音录制器区域的无障碍名称。 |
| `Labels` | `VoiceRecorderLabels` | `VoiceRecorderLabels` | 界面文案与无障碍播报本地化配置。 |
| `MaxDuration` | `TimeSpan` | `60s` | 允许的最大录音时长（最小限制为 1 秒）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `SentMeta` | `string?` | `"Just now"` | 新发送语音气泡下方显示的附注文本。 |
| `ShowHeader` | `bool` | `false` | 是否渲染内置联系人头部（当未传 `Header` 且自定义了 `ContactName`/`Topic` 时也会自动显示）。 |
| `Topic` | `string` | `"Garden fence"` | 内置头部副标题话题。 |
| `Variant` | `VoiceRecorderVariant` | `VoiceRecorderVariant.Card` | 外观变体（`Card` 带边框卡片或 `Plain` 无框透明模式）。 |
| `Messages` | `IReadOnlyList<VoiceRecorderMessage>?` | `null` | 初始对话语音列表；为 `null` 时默认使用 `VoiceRecorderSamples.Thread()`。 |
| `Header` | `Node?` | `null` | 可选自定义头部节点，位于对话流上方并由 1 px 分隔线隔开。 |
| `LevelSource` | `VoiceRecorderLevelSource?` | `null` | 录音期间每 90 ms 提供输入电平（`0..1`）的委托；为 `null` 时使用确定性模拟语音。 |
| `OnCancelled` | `Action<VoiceRecorderMessage>?` | `null` | 录音或回听片段被丢弃时触发。 |
| `OnMessageSent` | `Action<VoiceRecorderMessage>?` | `null` | 录制的片段发送后触发。 |
| `OnPhaseChanged` | `Action<VoiceRecorderPhase>?` | `null` | `Phase` 发生切换时触发。 |
| `OnReady` | `Action<VoiceRecorder>?` | `null` | 挂载完成时传入当前实例，便于命令式调用。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 合并到根容器的内联样式（如 `max-width`/`height`）。 |
| `Elapsed` | `TimeSpan` | `只读` | 当前正在录制或回听片段的时长（空闲时为 `TimeSpan.Zero`）。 |
| `Phase` | `VoiceRecorderPhase` | `只读` | 当前输入栏阶段（`Idle`、`Recording` 或 `Review`）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧形变、实时滚动波形、模糊淡化与气泡飞入动画。 |
| `Reduced` | `1` | 胶囊瞬时切换、按钮仅淡入淡出、波形按采样步进。 |
| `Off` | `2` | 关闭所有动效：状态立即切换且 REC 圆点静止。 |

### `VoiceRecorderLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Hint` | `string` | `—` | 待机时麦克风旁的提示文案。 |
| `Record` | `string` | `—` | 麦克风录音按钮的无障碍名称。 |
| `StopAt` | `Func<string, string>` | `—` | 停止按钮的无障碍名称（含当前已录 `m:ss` 时长）。 |
| `Discard` | `string` | `—` | 丢弃按钮的无障碍名称。 |
| `Send` | `string` | `—` | 发送按钮的无障碍名称。 |
| `PlayPreview` | `string` | `—` | 回听播放按钮的无障碍名称。 |
| `PausePreview` | `string` | `—` | 回听暂停按钮的无障碍名称。 |
| `PlayIncoming` | `Func<string, string, string>` | `—` | 收到的语音气泡播放按钮无障碍名称（发送者、时长）。 |
| `PauseIncoming` | `Func<string, string, string>` | `—` | 收到的语音气泡暂停按钮无障碍名称（发送者、时长）。 |
| `PlayOwn` | `Func<string, string>` | `—` | 自己发出的语音气泡播放按钮无障碍名称（时长）。 |
| `PauseOwn` | `Func<string, string>` | `—` | 自己发出的语音气泡暂停按钮无障碍名称（时长）。 |
| `MessagesList` | `string` | `—` | 语音消息列表区域的无障碍名称。 |
| `AnnounceRecording` | `string` | `—` | 开始录音时的实时区域播报文本。 |
| `AnnounceRecorded` | `Func<string, string>` | `—` | 录音停止后的实时区域播报文本（含总时长）。 |
| `AnnounceSent` | `string` | `—` | 语音发送成功时的实时播报文本。 |
| `AnnounceDiscarded` | `string` | `—` | 语音丢弃时的实时播报文本。 |

### `VoiceRecorderMessage` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 语音消息的稳定唯一标识。 |
| `Duration` | `TimeSpan` | `—` | 语音消息时长。 |
| `Peaks` | `IReadOnlyList<double>` | `—` | 气泡波形柱条的归一化高度数组（`0..1`）。 |
| `From` | `string?` | `null` | 发送者姓名；非空时该气泡作为收到的消息显示在左侧。 |
| `Meta` | `string?` | `null` | 气泡下方显示的附注（如 `"10:12 AM"` 或 `"Just now"`）。 |
| `Avatar` | `Bitmap?` | `null` | 可选 28 px 圆形头像位图；为 `null` 时绘制 `From` 首字母。 |
| `IsIncoming` | `bool` | `计算属性` | 设置了 `From` 或 `Avatar` 时为 `true`（左侧柔和底色气泡）。 |

### `VoiceRecorderPhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 待机阶段：显示提示语与 48 px 麦克风按钮。 |
| `Recording` | `1` | 录音阶段：显示丢弃、呼吸 REC 圆点、`m:ss.d` 计时器、实时波形与停止按钮。 |
| `Review` | `2` | 回听阶段：显示丢弃、播放/暂停、40 根可拖动定位波形条与发送按钮。 |

### `VoiceRecorderVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Card` | `0` | 带边框与圆角的表面卡片样式，适合独立摆放。 |
| `Plain` | `1` | 无边框、无圆角、透明背景，适合嵌入面板或窄列中。 |

## 相关组件

- [正在播放 (Now playing)](/arc/now-playing)：可弹簧展开的迷你音频播放条。
- [语音光球 (Voice orb)](/arc/voice-orb)：具备倾听/思考/说话状态的流体大理石语音球体。
- [听写按钮 (Dictation button)](/arc/dictation-button)：将语音直接听写进文本输入框的按钮。
- [语音朗读器 (Speech player)](/arc/speech-player)：将文本回复朗读出来的播放器。

## 源码

- `src/AwA.Arc.Special.Visuals/AudioVideo/VoiceRecorder.cs`
- NuGet 包：`AwAUI.Arc.Special`
