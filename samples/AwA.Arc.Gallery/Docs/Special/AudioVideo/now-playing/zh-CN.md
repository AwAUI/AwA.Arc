---
title: "Now playing"
summary: "一个留在原处的迷你播放条：通过一次连续的弹簧形变展开为完整播放器，配有可拖动定位的 54 根波形条与随切歌方向滑动的封面。"
---

<Demo name="NowPlaying" />

## 何时使用

`NowPlaying` 是一个在用户浏览或处理其他事务时始终留在原处的持久化播放器。收起时它是一个 336 × 64 px 的迷你条：44 px 缩略封面、单行标题与艺术家、三根跳动的电平条（`NowPlayingLevels`），以及播放和下一首按钮。按一下后，同一个播放条会在原地沿连续弹簧形变生长为约 411 px 高的完整播放器：192 px 正方形裁剪大封面、大号标题、54 根可拖动定位的波形条、等宽已播放/剩余时间，以及上一首、播放和下一首按钮。共享的封面、播放与下一首元素会在两套布局间飞行过渡，其余元素则错落伴随垂直位移与 2 px 模糊淡入淡出。

- **在浏览其他内容时持续播放的音频**：音乐、播客、音频课程或会议录音，可停靠在侧边栏、页脚或窗口角落。
- **平时精简、需要时可展开精调的播放器**：大多数时候迷你条的播放与切歌已足够；展开后即可直接拖动波形定位与重播。
- **队列播放**：上一首与下一首在 `Tracks` 队列中移动并在首尾回绕，封面从切换方向的一侧滑入。
- **触屏友好的交互**：在完整播放器中下拉封面超过 70 px（或以 ≥ 600 px/s 速度下甩）即可折叠回迷你条。

## 何时不用

- **并非媒体播放器的一次性面板**：请使用[对话框 (Dialog)](/arc/dialog)或[底部抽屉 (Bottom sheet)](/arc/bottom-sheet)。
- **录制并回听简短语音留言**：请使用[语音录制器 (Voice recorder)](/arc/voice-recorder)。
- **不需要播放器外壳的单独进度滑块**：请使用[滑块 (Slider)](/arc/slider)。
- **视频播放场景**：请使用[视频播放器 (Video player)](/arc/video-player)；`NowPlaying` 仅展示静态封面。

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

<NowPlaying Tracks="@tracks"
            DefaultIndex="0"
            DefaultIsExpanded="false"
            Label="Now playing" />
```

### C# 代码用法

```csharp
using AwA.Arc.Special;

var player = new NowPlaying
{
    Tracks =
    [
        new NowPlayingTrack("ep-41", "Ep. 41 · Quiet machines", "Field Notes Radio", TimeSpan.FromSeconds(2292), NowPlayingArtworkKind.LowOrbit)
        {
            ArtworkAlt = "深邃夜空下的暖色同心光环",
        },
        new NowPlayingTrack("ep-42", "Saltwind harbour", "Mara Quell", TimeSpan.FromSeconds(231), NowPlayingArtworkKind.Saltwind),
    ],
    DefaultIsExpanded = false,
    OnPlayingChanged = playing => audioEngine.SetPlaying(playing),
    OnIndexChangedDetail = e => audioEngine.LoadTrack(e.NewIndex),
    OnSeekRequested = e => audioEngine.Seek(e.Position),
};
```

### 完整播放器与波形拖动

`IsExpanded` 既可通过 `IsExpanded` + `OnExpandedChanged` 外部受控，也可通过 `DefaultIsExpanded` 非受控运行。点击迷你条文字区、在其上按 `Enter`/`Space`、点击封面右上角的折叠箭头、按 `Escape` 或向下拉动完整封面，都会切换迷你/展开状态；也可通过 `OnReady` 拿到实例后调用 `Expand()`、`Collapse()` 或 `ToggleExpanded()`。

在 54 根波形条上任意位置按下即可跳转播放头；拖动时播放头 1:1 跟随指针，同时整排波形沿硬朗弹簧纵向拉伸至 `1.18×`（`WaveStretch`）。松手前内部时钟保持静止，松手后从目标位置继续推进。波形获得焦点时，`ArrowLeft`/`ArrowDown` 与 `ArrowRight`/`ArrowUp` 每次跳转 5 秒（`SeekStep`），`PageUp`/`PageDown` 跳转 30 秒（`SeekPageStep`），`Home`/`End` 跳到开头或结束前 1 秒。

当已播放时长超过 `RestartThreshold`（默认 3 秒）时点击 **上一首**，播放头会平滑滑回 `0:00` 并触发 `NowPlayingSeekReason.Restart`；在 3 秒以内则会切换到上一首。曲目播完后会自动切到下一首，并通过 `NowPlayingIndexChangeReason.Ended` 通知宿主。

### 播放控制与真实音频接入

当 `IsPlaying` 为 `true` 时，组件内部会以每秒 1 秒的节奏推进内置时钟，因此无需真实音频即可直接用于原型或演示。若要接入真实音频后端：

- 监听 `OnPlayingChanged`（或 `OnPlayingChangedDetail`）来控制音频播放/暂停，监听 `OnIndexChangedDetail` 加载新曲目（`Direction` 指示前后切歌方向，`Reason` 区分 `Skip` 与 `Ended`）。
- 将音频播放器的实时位置写入 `CurrentTime`（或调用 `ReportCurrentTime(TimeSpan)`）。每次赋值会校正内置时钟，并在两次更新之间保持波形平滑前进；用户拖动波形期间会自动忽略宿主推送。
- 监听 `OnSeek` 或 `OnSeekRequested` 在拖动结束、键盘定位、上一首重播或调用 `SeekTo(TimeSpan)` 时同步音频位置。

```csharp
var playing = new State<bool>(false);
var trackIndex = new State<int>(0);
var position = new State<TimeSpan?>(null);

new NowPlaying
{
    Tracks = queue,
    Index = trackIndex.Value,
    IsPlaying = playing.Value,
    CurrentTime = position.Value,
    OnPlayingChanged = isPlaying =>
    {
        playing.Value = isPlaying;
        if (isPlaying) audio.Play(); else audio.Pause();
    },
    OnIndexChangedDetail = e =>
    {
        trackIndex.Value = e.NewIndex;
        audio.Load(queue[e.NewIndex]);
    },
    OnSeekRequested = e => audio.Seek(e.Position),
};
```

### 单独使用电平条

`NowPlayingLevels` 也作为独立组件导出，可放在自定义曲目列表当前播放行旁边并绑定 `IsPlaying`：

```xml
@using AwA.Arc.Special

<NowPlayingLevels IsPlaying="@isCurrentTrack" />
```

## 结构与状态

### 结构组成

1. **外壳**：最宽 336 px（窄容器内自动撑满可用宽度），迷你模式下高 64 px、圆角 22 px，完整模式下高约 410.8 px、圆角 30 px；绘制在带 1 px 边框和浮动阴影的凸起表面上。
2. **封面**：迷你条中为 44 px 正方形，展开后宽与外壳一致、高 192 px；支持 `ArtworkBitmap` 居中裁剪或五种内置 `NowPlayingArtworkKind` 矢量封面预设（`LowOrbit`、`Saltwind`、`Lanterns`、`Facets`、`Riverglass`）。
3. **迷你文字区**：14 px 中等字重标题在 12 px 次要颜色艺术家上方，单行省略号截断；整体作为展开触发按钮（`aria-expanded`）。
4. **电平条**：三根间距 2 px 的 3 × 14 px 竖条（`NowPlayingLevels`），播放时跳动。
5. **播放按钮**：迷你条中为 40 px 柔和圆形，展开后形变为 52 px 前景色实心圆配反色图标。
6. **上一首与下一首**：迷你条中为 40 px、完整模式中为 44 px 的圆形图标按钮。
7. **折叠按钮**：展开封面右上角的 34 px 深色玻璃圆按钮。
8. **曲目信息**：18 px 显示标题与 14 px 次要颜色艺术家。
9. **波形**：默认 54 根竖条（`PeakCount`，限制在 8–240），间距 2 px；已播放部分使用前景色，未播放部分使用 16% 不透明度，切分线在条间连续推进。
10. **时间读数**：左侧为等宽已播放时间（`1:02`），右侧为带减号的剩余时间（`−2:24`）。

### 手势与窄容器适配

- **下拉封面折叠**：展开状态下向下拖动封面，外壳以指针位移的 60% 跟随；松手位移超过 70 px（约 117 px 指针行程）或以 ≥ 600 px/s 下甩时折叠回迷你条；向上拉则呈现橡皮筋阻力并弹回。
- **紧凑断点**：当视口宽度 ≤ 360 px（或显式设置 `IsCompact="true"`）时，迷你条会隐藏下一首按钮以保留标题空间；完整播放器仍保留全部控制按钮。

### 内容准则

标题与艺术家保持自然简短，组件会以单行省略号截断而非换行。若封面承载信息，请用 `ArtworkAlt` 简要描述画面本身（例如“淡色天空下的层叠沙丘”）；若纯属装饰可保持为 `null`。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **展开与折叠**：外壳高度与圆角沿连续弹簧原地形变（展开 ω=11.34、ζ=0.9；折叠 ω=11.3、ζ=1.0），封面、播放与下一首按钮同步飞行到位；迷你条辅助元素在 100 ms 内淡出，完整播放器元素错落延迟 80–160 ms 后经 240 ms 伴随位移与 2 px 模糊淡入。中途反向切换会保留当前速度。
- **切歌过渡**：旧封面沿切歌方向滑出 24% 宽度、略微缩小并模糊，新封面从对侧滑入并在 240 ms 内交叉淡化；标题与艺术家伴随 6 px 纵向位移交错切换。
- **波形与电平**：拖动波形时整排柱条纵向弹性拉伸至 `1.18×`；电平条在播放时按 900 / 640 / 1100 ms 周期摆动，暂停时在 240 ms 内收敛至 `[0.30, 0.60, 0.42]`（55% 不透明度）。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）：**Full** 播放全部弹簧与共享元素飞行；**Reduced** 使用 160 ms 高度补间、封面原地交叉淡化且电平条静止；**Off** 立即切换终态。所有连续动画均通过 `DrawingSurface` + `InvalidatePaint` 与 `SetStyleOverride` 在 `UIClock` 驱动下零 DOM 重建执行。

## 无障碍与键盘

- **语义角色与实时播报**：根容器使用 `Label`（`"Now playing"`）命名，迷你展开按钮与折叠按钮同步更新 `aria-expanded`，波形滑块具备 `role="slider"` 及 `aria-valuemin` / `aria-valuemax` / `aria-valuenow` / `aria-valuetext`，礼貌型实时区域会在切歌及播放/暂停时播报当前曲目与状态。
- **焦点管理**：展开后焦点自动移入折叠按钮；折叠后焦点回到迷你展开按钮。装饰性电平条、时间数字以及 `ArtworkAlt == null` 的封面均标记 `aria-hidden="true"`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 迷你模式依次经过展开区、播放、下一首；完整模式依次经过折叠、波形、上一首、播放、下一首 |
| `Enter` / `Space` | 在迷你文字区上展开播放器，或在控制按钮上触发对应操作 |
| `ArrowLeft` / `ArrowDown` | 在波形滑块聚焦时后退 5 秒（`SeekStep`） |
| `ArrowRight` / `ArrowUp` | 在波形滑块聚焦时前进 5 秒（`SeekStep`） |
| `PageDown` / `PageUp` | 在波形滑块聚焦时后退 / 前进 30 秒（`SeekPageStep`） |
| `Home` / `End` | 跳到曲目开头或结束前 1 秒 |
| `Escape` | 将完整播放器折叠回迷你条 |

## API 参考

`NowPlaying` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CurrentTime` | `TimeSpan?` | `null` | 宿主上报的真实播放位置（用于接入音频引擎）；会在两次更新间平滑校正内置时钟，用户拖动波形期间忽略。 |
| `DefaultIndex` | `int` | `0` | 非受控模式下初始激活的曲目索引。 |
| `DefaultIsExpanded` | `bool` | `false` | 非受控模式下初始展开状态。 |
| `DefaultIsPlaying` | `bool` | `false` | 非受控模式下初始播放状态。 |
| `Index` | `int?` | `null` | 可选受控曲目索引。 |
| `IsCompact` | `bool?` | `null` | 可选紧凑模式覆盖（隐藏迷你条下一首按钮）；`null` 时跟随 360 px 视口断点。 |
| `IsExpanded` | `bool?` | `null` | 可选受控展开状态（`false` 显示 336×64 迷你条，`true` 显示完整播放器）。 |
| `IsPlaying` | `bool?` | `null` | 可选受控播放状态。 |
| `Label` | `string` | `"Now playing"` | 播放器区域的无障碍名称。 |
| `Labels` | `NowPlayingLabels` | `NowPlayingLabels` | 本地化文案与无障碍读数配置。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `PeakCount` | `int` | `54` | 波形定位条柱数量（限制在 8–240）。 |
| `RestartThreshold` | `TimeSpan` | `3s` | 超过该已播时长后点击上一首将重头播放当前曲目而非切回上一首。 |
| `SeekPageStep` | `TimeSpan` | `30s` | 波形滑块按 Page Up / Page Down 的跳转步长。 |
| `SeekStep` | `TimeSpan` | `5s` | 波形滑块按方向键的跳转步长。 |
| `Width` | `float?` | `null` | 可选显式外壳宽度（上限 336 px）；`null` 时自动撑满至最多 336 px。 |
| `Tracks` | `IReadOnlyList<NowPlayingTrack>?` | `null` | 播放队列；为 `null` 时默认使用 `NowPlayingSamples.CreateTracks()`。 |
| `OnExpandedChanged` | `Action<bool>?` | `null` | 展开或折叠状态变更时触发。 |
| `OnExpandedChangedDetail` | `Action<NowPlayingExpandedChangedEventArgs>?` | `null` | 携带展开状态详情的回调。 |
| `OnIndexChanged` | `Action<int>?` | `null` | 当前曲目索引变更时触发。 |
| `OnIndexChangedDetail` | `Action<NowPlayingIndexChangedEventArgs>?` | `null` | 携带切歌方向与原因的详细索引变更回调。 |
| `OnPlayingChanged` | `Action<bool>?` | `null` | 播放或暂停状态变更时触发。 |
| `OnPlayingChangedDetail` | `Action<NowPlayingPlayingChangedEventArgs>?` | `null` | 携带播放状态详情的回调。 |
| `OnReady` | `Action<NowPlaying>?` | `null` | 组件挂载后触发一次，便于调用 `Play()`、`Pause()`、`Next()`、`Previous()`、`Expand()`、`Collapse()`、`ToggleExpanded()`、`SeekTo()` 或 `ReportCurrentTime()`。 |
| `OnSeek` | `Action<TimeSpan>?` | `null` | 用户拖动波形、键盘定位、重播或调用 `SeekTo()` 时触发。 |
| `OnSeekRequested` | `Action<NowPlayingSeekEventArgs>?` | `null` | 携带定位原因的详细定位回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `CurrentTrack` | `NowPlayingTrack?` | `只读` | 当前激活曲目；队列为空时返回 `null`。 |
| `Position` | `TimeSpan` | `只读` | 当前曲目的实时播放位置。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理、共享元素飞行与切歌滑动动效。 |
| `Reduced` | `1` | 减弱动效：160 ms 高度补间、原地交叉淡化、电平条保持静止。 |
| `Off` | `2` | 关闭动效：所有状态与布局变化立即切换。 |

### `NowPlayingArtworkKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `LowOrbit` | `0` | 暖色同心轨道光环矢量封面预设。 |
| `Saltwind` | `1` | 海岸线与层叠波纹矢量封面预设。 |
| `Lanterns` | `2` | 暖光灯笼光斑矢量封面预设。 |
| `Facets` | `3` | 几何棱镜切面矢量封面预设。 |
| `Riverglass` | `4` | 流动青绿玻璃质感矢量封面预设。 |

### `NowPlayingExpandedChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsExpanded` | `bool` | `—` | 完整播放器展开时为 `true`，折叠回迷你条时为 `false`。 |

### `NowPlayingIndexChangeReason` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Skip` | `0` | 由上一首/下一首按钮、快捷键或方法调用引发。 |
| `Ended` | `1` | 当前曲目自然播完后自动进入下一首。 |

### `NowPlayingIndexChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | 切换前的曲目索引。 |
| `NewIndex` | `int` | `—` | 切换后的当前曲目索引。 |
| `Direction` | `NowPlayingSkipDirection` | `—` | 队列移动方向（首尾自动回绕）。 |
| `Reason` | `NowPlayingIndexChangeReason` | `—` | 区分手动切歌与曲目播完。 |

### `NowPlayingLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ExpandButton` | `string` | `—` | 迷你条展开按钮无障碍名称（`{0}` 标题，`{1}` 艺术家）。 |
| `CollapseButton` | `string` | `—` | 封面右上角折叠按钮无障碍名称。 |
| `PlayButton` | `string` | `—` | 暂停时播放按钮的无障碍名称（`{0}` 标题）。 |
| `PauseButton` | `string` | `—` | 播放时暂停按钮的无障碍名称（`{0}` 标题）。 |
| `NextButton` | `string` | `—` | 下一首按钮无障碍名称。 |
| `PreviousButton` | `string` | `—` | 上一首按钮无障碍名称。 |
| `Position` | `string` | `—` | 波形进度滑块的无障碍名称。 |
| `PositionValue` | `string` | `—` | 波形滑块朗读值模板（`{0}` 已播放，`{1}` 总时长）。 |
| `Announcement` | `string` | `—` | 切歌、播放或暂停时的实时播报模板（`{0}` 标题，`{1}` 艺术家，`{2}` 状态）。 |
| `Playing` | `string` | `—` | 播放中状态词。 |
| `Paused` | `string` | `—` | 已暂停状态词。 |
| `RemainingSign` | `string` | `—` | 剩余时间前的负号前缀（`U+2212`）。 |

### `NowPlayingPlayingChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsPlaying` | `bool` | `—` | 开始播放时为 `true`，暂停时为 `false`。 |

### `NowPlayingSeekEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Position` | `TimeSpan` | `—` | 请求跳转的目标播放位置。 |
| `Reason` | `NowPlayingSeekReason` | `—` | 触发定位的原因（拖动、键盘、重播或代码调用）。 |

### `NowPlayingSeekReason` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Drag` | `0` | 在波形上按下或拖动并松手时触发。 |
| `Keyboard` | `1` | 通过方向键、Page Up/Down、Home 或 End 在波形上定位。 |
| `Restart` | `2` | 已播放超过 `RestartThreshold` 时点击上一首重头播放（位置为 0）。 |
| `Method` | `3` | 代码调用 `SeekTo()`。 |

### `NowPlayingSkipDirection` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Forward` | `0` | 前往下一首：旧封面左移离开，新封面从右侧滑入。 |
| `Backward` | `1` | 返回上一首：旧封面右移离开，新封面从左侧滑入。 |

### `NowPlayingTrack` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 曲目唯一标识，同时用于生成稳定的默认波形形态。 |
| `Title` | `string` | `—` | 展示在迷你条与完整播放器中的曲目标题。 |
| `Artist` | `string` | `—` | 标题下方展示的艺术家或来源名称。 |
| `Duration` | `TimeSpan` | `—` | 曲目总时长，用于计算剩余时间与播完自动切歌。 |
| `Artwork` | `NowPlayingArtworkKind` | `LowOrbit` | 未提供 `ArtworkBitmap` 时绘制的内置矢量封面预设。 |
| `Peaks` | `IReadOnlyList<double>?` | `null` | 可选归一化波形峰值（0..1），自动重采样至 `PeakCount` 根柱条。 |
| `ArtworkAlt` | `string?` | `null` | 可选封面无障碍描述；为 `null` 时封面视为纯装饰元素。 |
| `ArtworkBitmap` | `Bitmap?` | `null` | 可选自定义封面位图（正方形居中裁剪）；设置后覆盖 `Artwork`。 |

## 相关组件

- [语音光球 (Voice orb)](/arc/voice-orb)：具备倾听/思考/说话状态的 5 阶谐波流体大理石语音球体。
- [语音录制器 (Voice recorder)](/arc/voice-recorder)：带实时波形、回听拖动和发送动画的语音留言输入组件。
- [音频播放器 (Audio player)](/arc/audio-player)：紧凑的行内音频播放条。
- [滑块 (Slider)](/arc/slider)：不带媒体外壳的通用数值滑块。

## 源码

- `src/AwA.Arc.Special.Visuals/AudioVideo/NowPlaying.cs`
- NuGet 包：`AwAUI.Arc.Special`
