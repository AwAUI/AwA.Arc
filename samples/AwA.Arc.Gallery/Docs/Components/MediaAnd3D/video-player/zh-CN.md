---
title: "视频播放器"
summary: "基于零拷贝 Metal/AVFoundation 合成的视频表面与播放器，支持 WebP 海报帧、WebVTT/SRT 字幕、章节标记、进度条拖拽定位、倍速播放与键盘快捷键。"
---

<Demo name="Aurora — VideoPlayer with Captions & Chapters" />

## 何时使用

`VideoPlayer` 将硬件加速的 `VideoSurface`（macOS 上支持零拷贝 Metal/IOSurface 视频合成）与海报图、`VideoCaptionLayer` 字幕层、章节导航（`VideoChapters`）、可拖拽定位的进度时间轴、音量条、倍速选择器（`0.5×–2.0×`）、静音/循环/字幕控制按钮、点击画面切换播放以及常用媒体快捷键融为一体。

- **产品导览、发布演示与教学视频**：在视频首帧解码前展示清晰的 `Poster` 静态海报，并可在左上角叠加 `Title` 标题徽章。
- **多语言培训与无障碍合规视频**：挂载多条 WebVTT 或 SRT `TextTracks`（`Captions`、`Subtitles`、`Descriptions`），并动态调节 `CaptionFontScale`（`0.7–2.0`）与 `CaptionBackgroundOpacity`（`0–1`）。
- **带分段目录的长视频或分享回放**：配置 `VideoTextTrackKind.Chapters` 轨道在进度条上绘制章节刻度，并可通过 `NextChapter()` 与 `PreviousChapter()` 跳转章节。
- **自定义播控栏或无边框循环视频背景**：直接使用底层 `VideoSurface` 配合 `IVideoPlayer`，构建个性化传输控制条或纯画面视频容器。

## 何时不用

- **纯音频播客、配音或音乐播放**：请使用[音频播放器](/arc/audio-player)，它提供真实 PCM 波形拖拽与紧凑行内条。
- **允许用户 360° 环绕检视的交互式 3D 模型**：请使用 [3D 图形与模型查看器](/arc/graphics-3d)（`ModelViewer`）。
- **程序化多色渐变动态背景**：请使用 `Background` 模式下的[网格渐变](/arc/gradient-mesh)。

## 用法

安装 `AwAUI.Arc.Video`，并在应用启动时注册 Arc 主题令牌与视频控件：

```bash
dotnet add package AwAUI.Arc.Video
```

```csharp
ArcTheme.Register();
AwA.Arc.Video.ArcVideoControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Video

<VideoPlayer Title="Aurora"
             Source="@_videoSource"
             Poster="@_posterBitmap"
             TextTracks="@_tracks"
             Stretch="VideoStretchMode.Contain"
             CaptionFontScale="1.15"
             CaptionBackgroundOpacity="0.8"
             ShowControls="true"
             IsLooping="false"
             Width="700"
             Height="394"
             OnStateChanged="@(state => HandlePlaybackState(state))" />
```

### C# 编程使用

使用 `VideoSource.FromUri`、`VideoSource.FromFile` 或 `VideoSource.FromBytes` 指定视频源，传入解析后的 WebVTT/SRT `VideoTextTrack` 列表，并可通过 `Play()`、`Pause()`、`Seek()`、`NextChapter()`、`PreviousChapter()` 和 `SelectCaptionTrack(index)` 控制播放：

```csharp
using AwA.Arc.Video;

var player = new VideoPlayer
{
    Title = "Aurora",
    Source = VideoSource.FromUri(new Uri("https://example.com/aurora.mp4")),
    Poster = posterBitmap,
    TextTracks = [captionEn, captionZhCn, chapterTrack],
    Width = 700f,
    Height = 394f,
    OnStateChanged = state => Console.WriteLine($"视频状态: {state}"),
};
```

## 示例

### 真实动画短片 — Sintel 与 Big Buck Bunny

在同一 `VideoPlayer` 实例上无缝切换 `Source` 与 `Poster`，在多部开放影片预告片间切源播放并同步切换音轨与海报。

<Demo name="Real Animated Films — Sintel & Big Buck Bunny" />

### 字幕样式 — 字号缩放与底框透明度

通过动态绑定 `CaptionFontScale`（`0.7–2.0`）与 `CaptionBackgroundOpacity`（`0–1`），在明暗变化剧烈的画面上保持字幕清晰易读。

<Demo name="Caption Styling — Text Size & Box Opacity" />

```xml
@using AwA.Arc.Video

<VideoPlayer Title="Aurora"
             Source="@_auroraSource"
             Poster="@_auroraPoster"
             TextTracks="@_tracks"
             CaptionFontScale="1.15"
             CaptionBackgroundOpacity="0.8" />
```

### 直接使用 VideoSurface 与自定义控制栏

当需要完全自定义的播控按钮或查看底层渲染路径诊断信息时，可直接将 `IVideoPlayer` 绑定到裸 `VideoSurface`：

<Demo name="Direct VideoSurface & Custom Chrome" />

```csharp
using AwA.Arc.Video;

var surface = new VideoSurface
{
    Player = player,
    Poster = posterBitmap,
    Stretch = VideoStretchMode.Contain,
    Width = 600f,
    Height = 338f,
};
```

### 结构与状态

1. **视频画面舞台**：依次叠加 `VideoSurface`（首帧到达前展示海报图，之后绘制硬件/位图帧）、`VideoCaptionLayer` 字幕层、左上角可选 `Title` 标题标签，以及暂停/就绪态时居中的播放图标提示；点击画面即可切换播放与暂停。
2. **进度与章节刻度条（`arc-video-seek`）**：支持指针捕获与拖拽定位的 `DrawingSurface`，并在轨道上标出 `Chapters` 轨道的各个章节分段节点。
3. **底部控制栏（`ShowControls`）**：包含播放/暂停、后退/前进 `10 秒`、当前章节名显示、`MM:SS / MM:SS` 时间读数、倍速切换（`0.5×`、`1×`、`1.25×`、`1.5×`、`2×`）、字幕轨道轮换开关、静音开关、`54 px` 拖拽音量条以及循环播放开关。

### 组合与外壳属性

`VideoPlayer` 将 `Class` 合并到外层容器，并通过 `Rest` 透传未匹配属性；只读属性 `ActivePlayer`、`ActiveCaptionTrack`、`Chapters`、`CurrentChapter` 与 `State` 可实时查询播放与轨道状态。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`VideoPlayer` 在正常播放过程中避免整棵组件树频繁重建：`OnPlayerPositionChanged` 仅刷新进度条 `DrawingSurface`（`InvalidateSeekSurface()`），只有在整秒读数、当前章节名或当前字幕文本发生变化时才更新组件状态。播放状态与倍速切换在所有 `ArcThemeManager.MotionLevel` 设置下均即时响应。

## 无障碍与键盘

- **可定制的字幕对比度与字号**：`VideoCaptionLayer` 支持缩放字幕大小（`CaptionFontScale`）并调节半透明暗色背景框不透明度（`CaptionBackgroundOpacity`），确保在复杂画面下满足阅读对比度。
- **键盘快捷操控**：聚焦舞台或播放器容器后，无需鼠标即可完成播放暂停、快进快退、静音与字幕切换。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Space` / `K` | 切换播放与暂停。 |
| `ArrowLeft` / `ArrowRight` | 后退或前进 `5` 秒。 |
| `J` / `L` | 后退或前进 `10` 秒。 |
| `M` | 切换静音状态（`IsMuted`）。 |
| `C` | 轮流切换可用的字幕轨道及关闭字幕。 |
| `Tab` / `Shift+Tab` | 在播控按钮、倍速、字幕、静音与循环按钮之间移动焦点。 |

## 响应式与性能

- **零拷贝视频合成**：在 macOS 平台支持的格式下，`VideoSurface` 直接通过 Metal 合成解码后的 CVPixelBuffer/IOSurface 视频帧，无需 CPU 像素拷贝；其他环境则平滑回退至位图呈现。
- **安全尺寸边界**：`Width` 钳制在 `240–2560` px 之间，`Height` 钳制在 `140–1440` px 之间。

## API 参考

`VideoPlayer` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CaptionBackgroundOpacity` | `double` | `0.78` | 渲染字幕背后深色衬底框的不透明度（`0–1`）。 |
| `CaptionFontScale` | `double` | `1.0` | 字幕文字大小的缩放倍率（`0.7–2.0`）。 |
| `Height` | `float` | `382` | 视频舞台高度（设备无关像素，钳制范围 `140–1440`）。 |
| `IsLooping` | `bool` | `false` | 挂载时是否在 `ActivePlayer` 上开启循环播放。 |
| `Player` | `IVideoPlayer?` | `null` | 可选的外部 `IVideoPlayer` 实例；留空时由组件通过 `ArcVideo.CreatePlayer()` 自动创建。 |
| `Poster` | `Bitmap?` | `null` | 首帧视频解码完成前显示的静态海报位图。 |
| `ShowControls` | `bool` | `true` | 是否显示底部的进度条与传输控制栏。 |
| `Source` | `VideoSource?` | `null` | 视频媒体源（文件、URI 或字节数据），赋值变更时自动加载。 |
| `Stretch` | `VideoStretchMode` | `VideoStretchMode.Contain` | 视频画面在舞台中的宽高比适配模式（`Contain`、`Cover` 或 `Fill`）。 |
| `Title` | `string?` | `null` | 叠加在视频舞台左上角的可选标题徽章文本。 |
| `Width` | `float` | `680` | 视频舞台宽度（设备无关像素，钳制范围 `240–2560`）。 |
| `TextTracks` | `IReadOnlyList<VideoTextTrack>?` | `null` | WebVTT/SRT 字幕、隐藏式字幕、音频描述与章节轨道集合。 |
| `OnStateChanged` | `Action<VideoPlaybackState>?` | `null` | `ActivePlayer.State` 发生变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActiveCaptionTrack` | `VideoTextTrack?` | `null` | 只读的当前激活字幕轨道；关闭字幕时为 `null`。 |
| `ActivePlayer` | `IVideoPlayer` | `—` | 只读的当前生效视频播放引擎（外部 `Player` 或内部自建实例）。 |
| `Chapters` | `IReadOnlyList<VideoCue>` | `[]` | 只读的从 `VideoTextTrackKind.Chapters` 轨道提取的章节条目列表。 |
| `CurrentChapter` | `VideoCue?` | `null` | 只读的当前播放位置 `Position` 所处的章节条目。 |
| `State` | `VideoPlaybackState` | `Idle` | 只读的 `ActivePlayer` 当前 `VideoPlaybackState` 状态。 |

## 配套类型

### `VideoCue`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string?` | `—` | 来自 WebVTT/SRT 文件的可选条目标识符。 |
| `Start` | `TimeSpan` | `—` | 字幕或章节条目的开始时间戳。 |
| `End` | `TimeSpan` | `—` | 字幕或章节条目的结束时间戳。 |
| `Text` | `string` | `—` | 字幕内容或章节名称的纯文本字符串。 |
| `Runs` | `IReadOnlyList<VideoCueRun>` | `—` | 从 WebVTT 行内标记解析出的富文本片段集合。 |
| `Line` | `double?` | `—` | 可选的 WebVTT 垂直行位置设置。 |
| `LineIsPercent` | `bool` | `—` | 为 `true` 时表示 `Line` 采用视口百分比而非行号。 |
| `Position` | `double?` | `—` | 可选的 WebVTT 水平定位百分比。 |
| `Size` | `double` | `—` | 字幕框最大宽度百分比（`0–100`）。 |
| `Align` | `VideoCueAlign` | `—` | 字幕文本在框内的水平对齐方式。 |

### `VideoPlaybackState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 播放器处于空闲态，尚未加载媒体源。 |
| `Loading` | `1` | 正在打开并准备 `VideoSource` 流或文件资源。 |
| `Paused` | `2` | 视频已加载并暂停在当前时间点。 |
| `Playing` | `3` | 视频与音频正在同步播放。 |
| `Buffering` | `4` | 播放因等待网络或解码帧数据而暂时缓冲。 |
| `Ended` | `5` | 非循环模式下已播放至视频末尾。 |
| `Failed` | `6` | 媒体打开或解码过程中出现错误。 |

### `VideoSource`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DisplayName` | `string?` | `—` | 用于标识当前视频媒体源的可读显示名称。 |

### `VideoStretchMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Contain` | `0` | 保持原始宽高比完整缩放入舞台内，必要时留黑边（默认）。 |
| `Cover` | `1` | 保持原始宽高比等比放大填满舞台，超出边缘部分裁剪。 |
| `Fill` | `2` | 非等比拉伸画面以精确填满舞台宽高。 |

### `VideoTextTrack`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsEmbedded` | `bool` | `—` | 为 `true` 时表示该轨道提取自媒体容器内部而非外部挂载。 |
| `Kind` | `VideoTextTrackKind` | `—` | 轨道用途类型（`Captions`、`Subtitles`、`Chapters` 或 `Descriptions`）。 |
| `Language` | `string?` | `—` | BCP-47 语言代码（例如 `"en"`、`"zh-CN"`、`"zh-TW"`）。 |
| `Label` | `string?` | `—` | 显示在字幕菜单中的轨道名称。 |
| `Source` | `Uri?` | `—` | 可选的外部 WebVTT/SRT 资源 URI。 |
| `IsDefault` | `bool` | `—` | 为 `true` 时在加载后自动选中该字幕轨道。 |
| `Text` | `string?` | `—` | 可选的原始 WebVTT/SRT 文本内容。 |
| `Cues` | `IReadOnlyList<VideoCue>` | `—` | 属于该轨道的已解析时间轴条目列表。 |
| `Warnings` | `IReadOnlyList<string>` | `—` | 解析字幕轨道过程中记录的非致命警告信息。 |
| `DisplayLabel` | `string` | `—` | 解析后的面向用户显示标签（优先使用 `Label`，缺失时回退至 `Language`）。 |

### `VideoTextTrackKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Captions` | `0` | 包含对白与非语音音效提示的隐藏式字幕。 |
| `Subtitles` | `1` | 用于跨语种观看的翻译对话字幕。 |
| `Chapters` | `2` | 绘制在进度条上的命名时间轴章节标记。 |
| `Descriptions` | `3` | 定时口述影像描述文本轨道。 |

## 相关组件

- [音频播放器](/arc/audio-player)：支持 PCM WAV 波形拖拽定位与列表切换的原生音频播放器。
- [3D 图形与模型查看器](/arc/graphics-3d)：交互式 glTF/GLB 三维 `ModelViewer` 与 `Viewport3D`。
- [轮播](/arc/carousel)：用于横向浏览多张图片或卡片的幻灯片视口。
- [PDF 查看器](/arc/pdf-viewer)：支持缩略图、目录大纲与搜索的 PDF 文档查看器。

## 源码

- `src/AwA.Arc.Video/Controls/VideoPlayer.cs`
- NuGet 包：`AwAUI.Arc.Video`
