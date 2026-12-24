---
title: "媒体播放器"
summary: "配备专辑封徽、播放列表、进度拖条、首尾循环上一首/下一首、音量与静音切换，以及当前曲目竖条指示的音频播放器。"
---

<Demo name="Media player" />

## 何时使用

`MediaPlayer` 将音频播放卡片与交互式播放列表整合在一个区块中。上方卡片显示专辑图标、曲目标题、`AccentBadge`（如 `FLAC`、`24-bit`、`Spatial`、`Hi-Res`）、`Artist · Album` 元信息、`Playing` / `Paused` 状态徽标、带 `m:ss` 时长读数的进度 `Slider`、支持循环切换的上一首/播放暂停/下一首按钮，以及静音按钮和音量 `Slider`；下方播放列表支持点击任意曲目立即切换，并在正在播放的行中显示三根竖条指示。

- **播客节目、课程音频或音效试听**：在产品文档或更新日志旁展示一小组有序音频曲目。
- **原声合集、混音与专注白噪音**：让用户拖动进度、首尾循环切歌、调节音量或一键静音，并实时观察秒级推进进度。
- **语音备忘与通话录音列表**：在后台面板或侧边抽屉中直接浏览并回听多条录音记录。

## 何时不用

- **包含搜索、分页或虚拟化的庞大曲库**：`MediaPlayer` 会把 `Tracks` 全部渲染为列表行；大型曲库请使用 [数据网格（Data grid）](/arc/data-grid) 或 [表格（Table）](/arc/table) 管理检索，仅将待播队列传入 `MediaPlayer`。
- **带字幕与章节的视频播放**：请使用 [视频播放器（Video player）](/arc/video-player)。
- **单条极简语音或音频片段**：请使用 [音频播放器（Audio player）](/arc/audio-player) 或 [语音播放器（Speech player）](/arc/speech-player)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册一次 Arc 主题令牌与营销区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<MediaPlayer Tracks="@_sessionTracks" />
```

### 命令式 C# 用法

```csharp
var player = new MediaPlayer
{
    Tracks =
    [
        new MediaTrack("t1", "Midnight Compiler", "Arc Ambient Sessions", "Deep Focus Vol. 2", 214, "FLAC"),
        new MediaTrack("t2", "Critically Damped", "Sora & The Springs", "Motion Studies", 186, "24-bit"),
        new MediaTrack("t3", "Northern Aurora", "Kestrel Collective", "Linear Light", 242, "Spatial"),
    ],
};
```

## 结构与状态

### 结构组成

1. **顶部标题栏（`BlockParts.HeaderBar`）**：展示 `"Media player"` 标题及 `"Playlist transport with wrapping skip, seek bar, and volume controls"` 说明。
2. **正在播放卡片**：
   - **曲目信息**：`64 × 64` 强调色专辑图标块（`ArcIcons.Music`）、曲目 `Title`、`AccentBadge`（`BadgeVariant.Accent`）、`Artist · Album` 副标题，以及带状态点的 `Playing`（`BadgeVariant.Success`）或 `Paused`（`BadgeVariant.Outline`）徽标。
   - **进度条与时钟**：可拖动的 `Slider`（`0` 到 `current.DurationSeconds`，步长 `1`）及下方等宽 `m:ss` 已播/总时长文本。
   - **播放控制与音量**：上一首（`ChevronLeft`）、Play/Pause 主按钮与下一首（`ChevronRight`），右侧为静音切换按钮（`BellOff` / `Volume2`）及 `0–100` 音量 `Slider`（步长 `2`，默认 `78%`）。
3. **交互式播放列表**：列出每首 `MediaTrack`，左侧在“当前选中且正在播放”时展示三根跳动风竖条，其余状态显示 1 起算的序号，右侧显示格式化的 `m:ss` 时长。
4. **实时播报区（`BlockAnnouncer`）**：在切换播放/暂停、上一首/下一首以及点击列表行选曲时向辅助技术播报曲目名称。

### 播放推进、循环切歌与静音逻辑

- **每秒计时与自动切歌**：播放状态下通过 `Root.Clock` 每秒推进一次位置（`_positionSeconds`）；当曲目到达 `DurationSeconds` 时自动取模切换至下一首（`(idx + 1) % tracks.Count`）并从 `0:00` 继续。
- **首尾循环切歌**：点击上一首或下一首均按曲目总数取模循环，将播放进度重置为 `0:00` 并保持当前的播放或暂停状态。
- **音量与静音记忆**：将音量 `Slider` 拖至 `<= 0.1` 会自动进入静音态；点击静音开关会保留先前的音量值，取消静音时恢复原音量。

### 组合与外壳属性

`MediaPlayer` 遵循 AwAUI 外壳规范：`Class` 将额外工具类合并至 `BlockParts.Shell`（`arc-block-media-player`），`Rest` 透传未匹配属性。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **秒级播放推进**：播放期间由 `Root.Clock` 驱动的 1 秒定时器同步更新 `m:ss` 时钟与进度 `Slider`，暂停或卸载时自动释放定时器。
- **列表状态切换**：切换曲目或播放/暂停状态时，当前行高亮边框、强调色标题以及三根竖条指示器会立即切换响应。

## 无障碍与键盘

- **实时播报**：`BlockAnnouncer` 播报 `"Playing {Title}"`、`"Paused {Title}"`、`"Track: {Title}"` 与 `"Selected track {Title}"`。
- **文本状态与等宽时钟**：`Playing` / `Paused` 同时提供明确文本与状态圆点，时间读数采用 `tabular-nums` 等宽字体。
- **图标按钮说明**：上一首、下一首与静音按钮使用图标（`ChevronLeft`、`ChevronRight`、`Volume2` / `BellOff`），焦点顺序位于主 Play/Pause 按钮与音量滑块周边。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在进度 `Slider`、上一首、Play/Pause、下一首、静音按钮及音量 `Slider` 之间移动焦点。 |
| `Left` / `Right`（位于进度或音量 `Slider`） | 以 `1` 秒为步长拖动播放进度，或以 `2%` 为步长调节音量。 |
| `Enter` / `Space` | 激活上一首、Play/Pause、下一首或静音切换按钮。 |

## API 参考

`MediaPlayer` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Tracks` | `IReadOnlyList<MediaTrack>?` | `null` | 播放器展示的曲目列表；为 `null` 或空集合时回退使用内置 4 首 `DefaultTracks`。 |
| `Class` | `string?` | `null` | 合并到组件外壳的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `MediaTrack` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 曲目记录的唯一标识符。 |
| `Title` | `string` | `—` | 显示在正在播放卡片与播放列表行中的曲目标题。 |
| `Artist` | `string` | `—` | 艺人名称，在主卡片中与 `Album` 拼接展示，在播放列表行中显示在标题下方。 |
| `Album` | `string` | `—` | 专辑或合集名称，显示在主卡片艺人名称之后（`Artist · Album`）。 |
| `DurationSeconds` | `int` | `—` | 曲目总时长（秒），决定进度 `Slider` 上限及 `m:ss` 时长显示。 |
| `AccentBadge` | `string` | `—` | 显示在标题旁的简短格式或音质徽标文本（如 `"FLAC"`、`"Spatial"`）。 |

## 相关组件

- [文件上传（File upload）](/arc/file-upload)：带文件约束校验、逐行进度条与重试操作的文件上传队列区块。
- [音频播放器（Audio player）](/arc/audio-player)：适合单条音频播放的紧凑型内联音频控件。
- [视频播放器（Video player）](/arc/video-player)：支持封面、字幕与章节的视频播放区块。
- [滑块（Slider）](/arc/slider)：驱动播放进度条与音量调节的基础范围输入组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Media/MediaPlayer.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
