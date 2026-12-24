---
title: "Voice orb"
summary: "五阶谐波流体大理石语音球体：静止时缓缓呼吸，倾听时泛起双环涟漪，思考时边缘光带旋转，说话时随音节脉动。"
---

<Demo name="VoiceOrb" />

## 何时使用

`VoiceOrb` 是实时语音对话界面的核心视觉载体。它的域扭曲（domain-warped）流体大理石球体能让人一眼看清当前轮到谁说话：`Idle` 时缓缓呼吸；`Listening` 时随输入电平膨胀并从边缘发出双环声学涟漪（静音时则褪色收拢）；`Thinking` 时向内收缩并沿边缘顺时针运行明亮光带；`Speaking` 时生长出 5 阶谐波 Catmull-Rom 流体轮廓随语音脉动。既可直接使用自带状态按钮与实时字幕的独立模式（`ShowControls="true"`、`ShowTranscript="true"`），也可将两者设为 `false`，得到纯净无框光球并自由组合 `VoiceTranscript`、`VoiceControls` 与 `VoiceOrbSession`。

- **免提语音助手界面**：厨房屏、车载中控、服务台自助终端或实时语音通话页面。
- **聊天应用中的语音模式**：轻点麦克风后文字输入退居后台，由光球接管整场对话直到结束通话。
- **需要明确传达收音与静音反馈的场景**：倾听、思考、说话和静音具有鲜明可辨的形态与色彩差异。

## 何时不用

- **录制并试听一条语音消息再发送**：请使用[语音录制器 (Voice recorder)](/arc/voice-recorder)，它提供实时波形、回听拖动与发送气泡。
- **纯文本流式对话**：请使用[对话消息流 (Chat thread)](/arc/chat-thread)或[AI 回答 (AI answer)](/arc/ai-answer)；字幕区域仅保留当前轮次。
- **通用的加载等待状态**：请使用[进度条 (Progress)](/arc/progress)或[骨架屏 (Skeleton)](/arc/skeleton)；思考光带专指语音助手的轮次思考。
- **向输入框直接口述文字**：请使用[听写按钮 (Dictation button)](/arc/dictation-button)。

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

<VoiceOrb State="@orbState"
          IsMuted="@isMuted"
          Size="200"
          ShowControls="true"
          ShowTranscript="true" />
```

### C# 代码用法（纯净光球 + `VoiceTranscript` + `VoiceControls`）

```csharp
using AwA.Arc.Special;

var state = new State<VoiceOrbState>(VoiceOrbState.Idle);
var muted = new State<bool>(false);
var active = new State<bool>(false);
var elapsed = new State<TimeSpan>(TimeSpan.Zero);

new Div
{
    Class = "flex flex-col items-center gap-3.5 max-w-[480px]",
    Children =
    [
        new VoiceOrb
        {
            State = state.Value,
            IsMuted = muted.Value,
            Size = 200f,
            ShowControls = false,
            ShowTranscript = false,
            OnReady = orb => orb.PulseOutput(0.8),
        },
        new VoiceTranscript
        {
            Turn = 1,
            Speaker = VoiceTranscriptSpeaker.Assistant,
            Text = "听起来是个很棒的周末计划。",
            IsComplete = true,
        },
        new VoiceControls
        {
            IsActive = active.Value,
            IsMuted = muted.Value,
            Elapsed = elapsed.Value,
            OnStartRequested = () => { active.Value = true; state.Value = VoiceOrbState.Listening; },
            OnMuteChanged = next => muted.Value = next,
            OnEndRequested = () => { active.Value = false; state.Value = VoiceOrbState.Idle; },
        },
    ],
};
```

### 状态与视觉表现

| 状态 | 球体主体 | 光晕与边缘 | 归一化半径（占 `Size` 比例） |
| --- | --- | --- | --- |
| `Idle` | 缓慢流动的大理石纹 | 柔和外光晕；每 5.03 s 呼吸一次 | `0.302 ± 0.0085` |
| `Listening` | 随 `InputLevel` 膨胀 | 两道同心声波涟漪向外扩散；光晕变亮 | `0.31`，高音量时最高约 `0.34` |
| `Listening` + `IsMuted` | 褪色为偏暗中性灰 | 无涟漪，光晕变暗 | `0.295` |
| `Thinking` | 向内收缩；纹理扭转成漩涡 | 约 60° 明亮光带以 160°/s 顺时针绕行 | `0.275` |
| `Speaking` | 五阶谐波轮廓起伏，随输出脉动 | 最强光晕 | `0.31`，最高约 `0.34` |

### 音频电平与自定义配色

`VoiceOrb` 本身不会直接打开麦克风或扬声器。`Listening` 状态下每帧读取 `InputLevel`（0..1），`Speaking` 状态下读取 `OutputLevel`（0..1）。留空时自动回退到 `LevelSource`（`IVoiceOrbLevelSource`）或内置的 `VoiceOrbSimulatedLevels.Default`。对于语音合成播放，也可以在每个词出现时调用 `PulseOutput(strength)`，触发快速抬升并在 1.5 秒内线性衰减的语音脉动。

`Tint` 默认跟随主题强调色，控制球体主体、外光晕和声波涟漪；`Tint2` 控制浅色大理石脉络，留空时通过 `VoiceOrb.DeriveTint2(Color)` 在 OKLCH 空间自动派生（亮度提升至 ≥ 68%、55% 彩度，并将暖色相向橙金色偏移）。

## 结构与状态

1. **球体主体**：CPU 实时绘制域扭曲 Perlin 大理石纹理，并裁剪进 96 点闭合 Catmull-Rom 三次贝塞尔曲线轮廓内。
2. **外光晕**：25 阶指数衰减径向渐变，在 `0.47 × Size` 处完全淡出。
3. **声波涟漪**（`Listening`）：从边缘外侧 4 px 处生成双层细环并向外扩散至 19 px；输入电平越高，涟漪生成越密集。
4. **思考光带**（`Thinking`）：以 160°/s 顺时针绕行的边缘高光弧及外溢辉光。
5. **独立字幕与通话栏**（开启 `ShowTranscript` / `ShowControls` 时）：内置 `VoiceTranscript` 字幕行以及用于切换状态和静音的胶囊按钮组。

### 内容准则

字幕句子保持简短，使居中排布的 `VoiceTranscript` 在 480 px 宽度内平衡换行在两行以内；提示语与通话结束计时使用系统语气（例如 `"Call ended after 1:07."`）。静音按钮必须同时关闭真实的麦克风采集，而不仅仅是让光球变灰。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 每次状态切换都由 10 组耦合弹簧驱动（`k=55`、`c=17`），在快速打断或连续切换状态时保留当前速度，绝不会发生跳变。
- 所有帧均在 `DrawingSurface` 中复用地表纹理位图与矢量路径并通过 `InvalidatePaint()` 与 `UIClock` 调度完成，零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）：**Full** 播放全部呼吸、涟漪、漩涡与弹簧形变；**Reduced** 与 **Off** 立即定格到对应状态的清晰静态帧并停止帧循环。

## 无障碍与键盘

- 纯净光球模式（`ShowControls == false && ShowTranscript == false`）下，根节点声明 `role="img"` 并根据当前状态从 `Labels`（或 `Label`）生成描述性 `aria-label`。
- 独立模式下，光球触发器、状态切换按钮和静音按钮均使用原生 `<button type="button">`，静音按钮维护 `aria-pressed`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在独立模式下的光球触发按钮、状态按钮与静音开关之间移动焦点 |
| `Enter` / `Space` | 在光球上循环切换状态，或在状态/静音按钮上激活对应操作 |

## API 参考

`VoiceOrb` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `Full` 动效下是否自动运行环境流体呼吸动画。 |
| `InputLevel` | `double?` | `null` | 可选显式麦克风输入电平（`0..1`）；为 `null` 时使用 `LevelSource` 或模拟语音。 |
| `IsMuted` | `bool?` | `null` | 可选受控静音状态（在倾听状态下生效）。 |
| `Label` | `string?` | `null` | 固定无障碍名称覆盖；为 `null` 时按当前状态从 `Labels` 派生。 |
| `Labels` | `VoiceOrbLabels` | `VoiceOrbLabels` | 各状态无障碍名称本地化配置。 |
| `LevelSource` | `IVoiceOrbLevelSource?` | `null` | 未提供显式电平时每帧轮询的自定义电平数据源。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `OutputLevel` | `double?` | `null` | 可选显式语音输出电平（`0..1`）；为 `null` 时使用 `PulseOutput()`、`LevelSource` 或模拟语音。 |
| `ShowControls` | `bool` | `true` | 是否在光球下方渲染状态切换与静音控制条；与 `ShowTranscript="false"` 联用可得到纯净无框光球。 |
| `ShowTranscript` | `bool` | `true` | 是否在光球下方显示 `VoiceTranscript` 实时字幕。 |
| `Size` | `float` | `208` | 光球画布逻辑像素直径（限制在 32–512；球体占约 60%，其余空间用于光晕与涟漪）。 |
| `State` | `VoiceOrbState?` | `null` | 可选受控光球状态（`Idle`、`Listening`、`Thinking`、`Speaking`）。 |
| `Tint` | `Color?` | `null` | 主色调（控制球体、光晕与涟漪）；默认使用主题 `Accent`。 |
| `Tint2` | `Color?` | `null` | 大理石浅色脉络色调；默认通过 `DeriveTint2(Tint)` 自动派生。 |
| `Script` | `IReadOnlyList<VoiceOrbScriptTurn>?` | `null` | 独立模式下实时字幕循环展示的对话脚本轮次。 |
| `OnMuteChanged` | `Action<bool>?` | `null` | 静音按钮切换时触发。 |
| `OnReady` | `Action<VoiceOrb>?` | `null` | 挂载完成时触发，方便外部调用 `PulseOutput()`。 |
| `OnStateChanged` | `Action<VoiceOrbState>?` | `null` | 交互切换状态时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 10 弹簧物理形变、流动纹理、涟漪与旋转光带。 |
| `Reduced` | `1` | 减弱动效：每种状态呈现一帧清晰静止画面。 |
| `Off` | `2` | 关闭动效：状态变更立即切换至静止帧。 |

### `VoiceOrbLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | `Idle` 状态下的无障碍名称。 |
| `Listening` | `string` | `—` | `Listening` 状态下的无障碍名称。 |
| `Thinking` | `string` | `—` | `Thinking` 状态下的无障碍名称。 |
| `Speaking` | `string` | `—` | `Speaking` 状态下的无障碍名称。 |
| `Muted` | `string` | `—` | 倾听且静音时的无障碍名称。 |

### `VoiceOrbScriptTurn` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `User` | `string` | `—` | 以次要文字颜色显示的用户语句。 |
| `Assistant` | `string` | `—` | 以前景色显示的助手回复。 |

### `VoiceOrbState` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 静止待命状态，带缓慢大理石流动与 5.03 s 呼吸节奏。 |
| `Listening` | `1` | 倾听状态，随 `InputLevel` 膨胀并发出双层边缘声波涟漪。 |
| `Thinking` | `2` | 思考状态，球体收拢并伴随顺时针绕行的亮色光带。 |
| `Speaking` | `3` | 说话状态，呈现 5 阶谐波流体轮廓并随 `OutputLevel` 或 `PulseOutput()` 脉动。 |

## 相关组件

- [正在播放 (Now playing)](/arc/now-playing)：可弹簧形变展开的迷你播放条与 54 段波形播放器。
- [语音录制器 (Voice recorder)](/arc/voice-recorder)：带实时波形、回听拖动与发送气泡的语音留言组件。
- [听写按钮 (Dictation button)](/arc/dictation-button)：将语音实时听写进文本框的触发控件。
- [语音朗读器 (Speech player)](/arc/speech-player)：将书面文本回复朗读出来的播放器。
- [AI 吉祥物 (AI mascot)](/arc/ai-mascot)：以拟人化角色形象呈现助手状态。

## 源码

- `src/AwA.Arc.Special.Visuals/AudioVideo/VoiceOrb.cs`
- NuGet 包：`AwAUI.Arc.Special`
