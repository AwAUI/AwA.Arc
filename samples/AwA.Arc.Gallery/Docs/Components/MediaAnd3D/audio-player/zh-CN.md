---
title: "音频播放器"
summary: "基于原生 AVFoundation 与 PCM/WAV 解码的音频播放器，支持封面渲染、交互式波形拖拽定位、播放列表切换、循环播放、音量条与键盘快捷键。"
---

<Demo name="Night Ferry Playlist — Audible AudioPlayer" />

## 何时使用

`AudioPlayer` 是由 `IAudioPlayer` 驱动的自包含音频播放组件（`ArcAudio.CreatePlayer()` 在 macOS 上使用原生 AVFoundation，在无头/CI 环境下自动回退至 `SimulatedAudioBackend`）。它集成了可选专辑封面（`Cover` 位图或矢量回调 `DrawCover`）、曲目标题与副标题、上一曲/下一曲列表切换、播放/暂停控制、真实 PCM WAV 峰值波形拖拽进度条、音量滑条、静音与循环开关及键盘快捷键。

- **播客、配音与音乐播放列表**：绑定 `OnPrevious` 与 `OnNext` 即可在多首曲目间切换，并展示自定义矢量或位图封面。
- **音频素材试听与质检**：通过 `AudioSource.FromBytes` 传入 WAV 字节流后，组件会自动提取 48 根真实振幅峰值柱（`WavFile.ComputePeaks`）供拖拽定位。
- **紧凑行内音频条**：设置 `ShowWaveform="false"` 与 `DefaultLoop="true"`，将波形折叠为 12 px 细进度条嵌入卡片、消息流或检查器。
- **语音消息与 AI 语音播报**：展示实时播放时长，且每秒之间的波形刷新无需重建组件树。

## 何时不用

- **需要同步字幕与章节导航的视频播放**：请使用[视频播放器](/arc/video-player)。
- **录制麦克风音频**：请使用[录音机](/arc/voice-recorder)。
- **精简的外部媒体状态卡片或 AI 语音朗读卡片**：请分别使用[正在播放](/arc/now-playing)或[语音播放器](/arc/speech-player)。

## 用法

安装 `AwAUI.Arc.Audio`，并在应用启动时注册 Arc 主题令牌与音频控件：

```bash
dotnet add package AwAUI.Arc.Audio
```

```csharp
ArcTheme.Register();
AwA.Arc.Audio.ArcAudioControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Audio

<AudioPlayer Title="Harbor lights"
             Subtitle="Low Static · Night ferry"
             Source="@_trackSource"
             ShowWaveform="true"
             DefaultLoop="false"
             Width="480"
             OnPrevious="@PrevTrack"
             OnNext="@NextTrack" />
```

### C# 编程使用

可通过 `AudioSource.FromBytes`、`AudioSource.FromFile` 或 `AudioSource.FromUri` 创建音源，也可通过 `Player` 传入自定义的 `IAudioPlayer` 实例：

```csharp
using AwA.Arc.Audio;

var player = new AudioPlayer
{
    Source = AudioSource.FromBytes(wavBytes),
    Title = "Harbor lights",
    Subtitle = "Low Static · Night ferry",
    DrawCover = (dc, bounds) => PaintAlbumArt(dc, bounds),
    OnPrevious = PrevTrack,
    OnNext = NextTrack,
    OnStateChanged = state => LogPlayback(state),
    Width = 580f,
};
```

## 示例

### 紧凑型进度条模式

设置 `ShowWaveform="false"` 与 `DefaultLoop="true"`，以紧凑的细长进度滑条替代 48 柱振幅波形，适合行内试听场景。

<Demo name="Compact Scrubber Bar" />

```xml
@using AwA.Arc.Audio

<AudioPlayer Title="Slow orbit"
             Subtitle="Low Static · Compact bar"
             Source="@_loopSource"
             ShowWaveform="false"
             DefaultLoop="true"
             Width="520" />
```

### 结构与状态

1. **封面图块（可选）**：当提供 `DrawCover` 或 `Cover` 时，在左侧渲染 `48 × 48` 圆角 `DrawingSurface` 封面。
2. **播控与曲目信息**：可选的上一曲/下一曲按钮（仅在绑定 `OnPrevious` / `OnNext` 时显示）、强调色圆形播放/暂停按钮（`arc-audio-play`），以及自动截断的 `Title` 与 `Subtitle` 文本。
3. **时间、音量与循环区**：等宽 `MM:SS / MM:SS` 进度与总时长读数、静音/音量百分比切换按钮（`arc-audio-mute`）、`54 px` 可拖拽音量条（`arc-audio-volume`）以及 `Loop` 循环开关（`arc-audio-loop`）。
4. **波形/进度拖拽表面（`arc-audio-waveform`）**：`ShowWaveform="true"` 时绘制 `40 px` 高的 48 柱 PCM 峰值波形；为 `false` 时绘制带圆形滑块的 `12 px` 轨道，支持指针捕获与连续拖拽跳转。

### 组合与外壳属性

`AudioPlayer` 通过 `TailwindMerge.Cn` 将 `Class` 合并到根面板容器（`rounded-panel`、`border-border`、`bg-surface`、`shadow-resting`），并通过 `Rest` 透传未匹配属性。`data-state` 属性实时反映当前小写的 `AudioPlaybackState`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

播放进度推进期间仅通过 `InvalidatePaint()` 局部重绘波形/进度条与音量条的 `DrawingSurface`，在整秒数字未变更时不触发任何 DOM 重建。按钮状态切换在所有 `ArcThemeManager.MotionLevel` 设置下均直接响应。

## 无障碍与键盘

- **ARIA 属性**：播放/暂停按钮动态更新 `aria-label="Play"` 与 `"Pause"`；当同一页面存在多个播放器时，建议通过 `Rest` 为根元素补充区分性的 `aria-label`。
- **键盘快捷键**：聚焦播放器根容器（`TabIndex="0"`）即可直接控制播放暂停及 5 秒步进快进/快退。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Space` | 当播放器容器获得焦点时切换播放与暂停。 |
| `ArrowLeft` | 向后快退 `5` 秒。 |
| `ArrowRight` | 向前快进 `5` 秒。 |
| `Tab` / `Shift+Tab` | 在播控按钮、静音按钮与循环开关之间移动焦点。 |

## 响应式与性能

- **低开销进度刷新**：`OnPlayerTick` 直接失效波形 `DrawingSurfaceElement` 的绘制缓存，仅在当前秒或总秒数变化时递增 `_revision` 更新时间文字。
- **安全宽度钳制**：`Width` 钳制在 `260–1200` 逻辑像素之间（默认 `460`）。

## API 参考

`AudioPlayer` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Cover` | `Bitmap?` | `null` | 在 `DrawCover` 为空时渲染于曲目头部的 `48 × 48` 封面位图。 |
| `DefaultLoop` | `bool` | `false` | 播放器首次挂载时初始化 `ActivePlayer.IsLooping` 的默认值。 |
| `Player` | `IAudioPlayer?` | `null` | 可选的外部 `IAudioPlayer` 实例；为 `null` 时由组件自动创建并管理生命周期。 |
| `ShowWaveform` | `bool` | `true` | 为 `true` 时渲染 `40 px` 高的 48 柱 PCM WAV 峰值波形；为 `false` 时渲染 `12 px` 细进度条。 |
| `Source` | `AudioSource?` | `null` | 从字节数组、本地文件或 URI 加载的音频源；变更时自动加载。 |
| `Subtitle` | `string?` | `null` | 显示在 `Title` 下方的艺术家或状态副标题（默认显示 `player.State`）。 |
| `Title` | `string?` | `null` | 头部展示的曲目标题（默认显示 `"Audio Track"`）。 |
| `Width` | `float` | `460` | 播放器整体宽度（设备无关像素，钳制范围 `260–1200`）。 |
| `DrawCover` | `Action<DrawingContext, Rect>?` | `null` | 用于绘制 `48 × 48` 封面区域的自定义矢量绘制回调（优先级高于 `Cover`）。 |
| `OnNext` | `Action?` | `null` | 可选的下一曲回调；设置后会在右侧显示下一曲按钮。 |
| `OnPrevious` | `Action?` | `null` | 可选的上一曲回调；设置后会在左侧显示上一曲按钮。 |
| `OnStateChanged` | `Action<AudioPlaybackState>?` | `null` | 底层播放器的 `AudioPlaybackState` 变化时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActivePlayer` | `IAudioPlayer` | `—` | 当前生效的播放引擎（优先返回外部传入的 `Player`，否则返回组件自建实例）。 |

## 配套类型

### `AudioPlaybackState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 播放器已初始化，当前无加载或播放会话。 |
| `Loading` | `1` | 正在打开或缓冲音频资源。 |
| `Paused` | `2` | 音频已就绪并暂停在当前位置。 |
| `Playing` | `3` | 音频正在播放并持续推进 `Position`。 |
| `Ended` | `4` | 非循环模式下已播放至曲目结尾。 |
| `Failed` | `5` | 音频加载或解码过程中发生错误。 |

### `AudioSource`（类）

抽象音频源描述符，可通过静态工厂方法 `AudioSource.FromUri(Uri uri)`、`AudioSource.FromFile(string path)` 或 `AudioSource.FromBytes(ReadOnlyMemory<byte> data, string mediaType = "audio/wav")` 创建。

## 相关组件

- [视频播放器](/arc/video-player)：支持零拷贝 Metal/AVFoundation 合成、字幕与章节的视频播放器。
- [正在播放](/arc/now-playing)：展示曲目封面与播放状态的紧凑信息卡片。
- [语音播放器](/arc/speech-player)：面向 AI 语音朗读优化的轻量音频播放控件。
- [录音机](/arc/voice-recorder)：带实时波形可视化的麦克风音频录制组件。

## 源码

- `src/AwA.Arc.Audio/AudioPlayer.cs`
- NuGet 包：`AwAUI.Arc.Audio`
