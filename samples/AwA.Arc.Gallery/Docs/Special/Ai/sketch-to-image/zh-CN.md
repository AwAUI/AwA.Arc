---
title: "草图成画进度画布 Sketch to image"
summary: "像真实画师一样作画的图像生成可视化画布：铅笔逐笔勾勒线稿，圆头画笔由远及近铺设平涂色块，胶片颗粒与暖光润色后呈现最终成品图像。"
---

<Demo name="Overview" />

## 何时使用

`SketchToImage` 将图像生成时的等待过程转化为直观、优雅的绘画过程，而非枯燥的旋转加载圈。铅笔先按路径顺序一笔一笔勾出轮廓（笔尖在笔画间抬起移动），圆头画笔再由远及近扫过各区域铺上平涂色块，随后两层柔和虚化细节、胶片颗粒与暖光渐入润色，最终平滑过渡为清晰成品。3:2 画布下方依次排列可拖动细线进度条、带微光的阶段标签、单行提示词、等宽百分比与 Replay 重播按钮。

- **图像生成画布**：首张作品仍在服务端渲染期间提供富有质感的进度预览。
- **返回配图的 AI 对话回复**：在最终图片到达前占位并同步展示所处生成阶段。
- **落地页与功能引导区**：直观演示文生图、草图成画或局部重绘的创作过程。

## 何时不用

- **文本或代码流式生成**：请使用 [Text shimmer](/arc/text-shimmer) 或流式文本块。
- **多图并发批量任务**：同时生成多张缩略图时请使用带独立 [Progress](/arc/progress) 的网格列表。
- **直接展示模型实时返回的扩散中间帧**：请直接渲染真实帧或使用 [Image generation](/arc/image-generation)。
- **需要严格反映服务端真实去噪步数百分比**：默认进度按 `Duration` 节奏推进，除非显式传入 `Progress`。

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

传入场景 `Scene`（`SketchToImageScene`）与 `Prompt`。若将 `Status` 留空，组件会自动循环播放完整绘画过程（`IsLooping="true"`）；也可绑定 `Status`（`Idle`、`Sketching`、`Blocking`、`Refining`、`Done`）或 `Progress`（`0..1`）以跟随真实后端任务。当真实图像渲染完成后，把位图赋给 `Image`，柔和润色阶段就会平滑收敛到真实成品图。将 `Scene` 设为 `null` 且不传 `Image` 时，卡片显示 `0%` 空白画纸空状态。

```xml
@using AwA.Arc.Special.Ai

<SketchToImage Scene="@_scene"
               Prompt="Layered alpine ridges at golden hour, warm haze"
               Size="ControlSize.Medium"
               Tone="SketchToImageTone.Accent"
               ShowsReplay="true"
               InteractiveScrub="true"
               OnCompleted="@(() => ShowFinalActions())" />
```

```csharp
var canvas = new SketchToImage
{
    Scene = myScene,
    Prompt = "Layered alpine ridges at golden hour, warm haze",
    Status = SketchToImageStatus.Blocking,
    Size = ControlSize.Medium,
    OnStageChanged = stage => Log($"Stage -> {stage}"),
    OnCompleted = () => EnableDownloadButton(),
    OnReplay = () => RegenerateImage(),
};

// 后端渲染完成时注入真实成品位图：
canvas.Image = renderedBitmap;
canvas.Status = SketchToImageStatus.Done;
```

### 结构

1. **3:2 画布**：空白画纸依次叠加铅笔 SVG 线稿、圆头画笔色块、两层柔和虚化渲染、静态胶片颗粒、暖光源与最终清晰 `Image`。
2. **2 px 细线进度条**：按当前 `Tone` 着色，支持点击与拖动时间轴预览（`InteractiveScrub`）。
3. **阶段标签**：图标（钢笔、画笔、星光、对勾）配交叉淡化文案，进行中阶段附带柔和微光。
4. **提示词行**：位于阶段标签下方的一行弱化文字（超长以省略号截断并保留完整工具提示）。
5. **百分比与重播按钮**：等宽数字百分比紧邻 Replay 按钮（开启 `ShowsPlayToggle="true"` 时可额外显示播放/暂停按钮）。

### 受控阶段与进度

绑定 `Status`（`Idle`、`Sketching`、`Blocking`、`Refining`、`Done`）或 `Progress`（`0..1` 直接覆盖 `0.38` / `0.62` / `0.88` / `1.0` 阶段终点）即可精准跟随真实后端任务。每个阶段都会平滑绘制到终点并保持标签微光等待下一阶段；若向后回退，画布会先在 `520 ms` 内淡回空白画纸再重新作画。

<Demo name="Controlled stages & progress" />

### 前后对比帘与自由手绘草图

传入 `CompareSplit`（`0..1`）即可把画布变为可拖动的前后对比分屏帘（左侧为线稿草图，右侧为完成渲染图，并回调 `OnCompareSplitChanged`）；开启 `AllowFreehandSketch="true"` 还可直接在画纸上绘制自由矢量墨迹笔触。

<Demo name="Before / after compare & freehand sketch" />

### 尺寸、中性色调与动效合规

`Size` 限定卡片最大宽度（`Small` `340 px`、`Medium` `520 px`、`Large` `720 px`）并按比例调整铅笔线宽（`1.25` / `1.5` / `1.75 px`）。`Small` 尺寸或宽度低于 `400 px` 时 Replay 自动折叠为纯图标胶囊。`Tone="SketchToImageTone.Neutral"` 会用前景色代替强调色绘制铅笔线稿、笔尖、阶段图标与进度条。

<Demo name="Sizes, neutral tone & motion levels" />

### 组合属性与设计 Token

`SketchToImage` 支持 `Class` 与 `Rest`，其保留式 `DrawingSurface` 图层使用以下设计 Token：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

单个 `UIClock` 循环沿着 `0 → 1` 标准化时间轴驱动缓存几何与图层不透明度，严格保证零逐帧 DOM 重建与稳态零绘制分配：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| `Sketching` (`38%`)、`Blocking` (`24%`)、`Refining` (`26%`)、`Done` (`12%`) | 逐笔勾勒线稿、笔尖抬起移动、圆笔扫涂色块、颗粒/暖光润色及成品淡入 | 停留在当前阶段终态 | 停留在终态 |
| 循环与重播 | 成品停留 2 秒，520 ms 淡回空白画纸并排空进度线后重绘 | 终态之间 160 ms 交叉淡化 | 立即切换 |
| 阶段标签 | 100 ms 淡出 / 160 ms 淡入并上移 2 px，进行中微光 | 120 ms 交叉淡化，无微光 | 立即切换 |

## 无障碍与键盘

- **动态画布命名与图层隐藏**：画布暴露 `role="img"` 并结合阶段与场景自动命名（如 `"Sketching: Layered alpine ridges..."`），内部多个绘制图层对辅助技术保持隐藏。
- **进度条与实时播报**：细线进度条暴露 `aria-valuemin="0"`、`aria-valuemax="100"` 与 `aria-valuenow`；`aria-live="polite"` 区域在受控阶段切换时每阶段播报一次（无人干预的循环预览仅首次提示一次）。
- **非纯色阶段标识**：每个阶段均由专属图标（钢笔、画笔、星光、对勾）与本地化文字共同表达。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过可拖动进度条、可选的播放/暂停按钮以及 Replay 重播按钮。 |
| `Enter` / `Space` | 触发 Replay（淡回空白画纸并重绘）或切换播放/暂停。 |

## API 参考

`SketchToImage` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowFreehandSketch` | `bool` | `false` | 允许用户在画布上拖动绘制自定义自由矢量墨迹笔触。 |
| `AutoPlay` | `bool` | `true` | 控制挂载后是否自动播放（设为 `false` 暂停自动播放）。 |
| `CanvasHeight` | `float` | `329` | 可选的显式画布高度覆盖（px，默认按 `CanvasWidth` 的 3:2 比例计算）。 |
| `CanvasWidth` | `float` | `494` | 可选的显式画布宽度覆盖（px，默认在 `Size` 上限内自适应 3:2）。 |
| `CompareSplit` | `double?` | `null` | 在 `[0, 1]` 范围内设置时，显示可拖动的线稿草图 vs. 成品渲染对比分割帘。 |
| `Duration` | `TimeSpan` | `9s` | 一次完整 `0 → 1` 绘画流程的总时长。 |
| `Image` | `Bitmap?` | `null` | 可选的成品 `Bitmap`，按 uniform-to-fill 覆盖画布并优先于 `Scene.Image`。 |
| `InteractiveScrub` | `bool` | `true` | 允许点击或拖动进度条直接跳转到任意时间点。 |
| `IsLooping` | `bool` | `true` | 非受控自动播放时，成品停留 2 秒后淡回白纸并循环重绘。 |
| `IsPaused` | `bool` | `false` | 精确冻结在当前帧并在恢复时无缝继续，不产生跳帧。 |
| `Labels` | `SketchToImageLabels` | `Default` | 阶段文案、按钮名称、百分比格式化与屏幕阅读器播报的本地化配置。 |
| `Loop` | `bool` | `true` | `IsLooping` 的向后兼容别名属性。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `Progress` | `double?` | `null` | `[0, 1]` 显式目标进度，用于替代 `Status` 的固定阶段终点（`0.38`/`0.62`/`0.88`/`1.0`）。 |
| `Prompt` | `string?` | `AlpinePrompt` | 阶段标签下方的单行弱化提示词（含完整文本工具提示）；`null` 或空串隐藏。 |
| `Scene` | `SketchToImageScene?` | `Alpine` | 600 × 400 矢量线稿、色块区域、暖光源位置及可选成品位图；显式设为 `null` 显示空白画纸。 |
| `ShowsPlayToggle` | `bool` | `false` | 是否在 Replay 旁额外显示播放/暂停切换按钮。 |
| `ShowsReplay` | `bool` | `true` | 是否显示 Replay 重播按钮（在 `Small` 或窄于 `400 px` 时自动精简为纯图标）。 |
| `Size` | `ControlSize` | `Medium` | 限制卡片最大宽度（`Small` `340 px`、`Medium` `520 px`、`Large` `720 px`）并缩放铅笔粗细。 |
| `Status` | `SketchToImageStatus?` | `null` | 受控生成阶段（`Idle`、`Sketching`、`Blocking`、`Refining`、`Done`）；为 `null` 时自动循环。 |
| `Tone` | `SketchToImageTone` | `Accent` | 铅笔线、笔尖、画笔轮廓、阶段图标与进度线的色调（`Accent` 或 `Neutral`）。 |
| `OnCompareSplitChanged` | `Action<double>?` | `null` | 用户拖动前后对比分割线时触发。 |
| `OnCompleted` | `Action?` | `null` | 每次成品图像完全显现时触发。 |
| `OnReady` | `Action<SketchToImage>?` | `null` | 组件挂载后回调，方便外部程序化控制或测试。 |
| `OnReplay` | `Action?` | `null` | 点击 Replay 或调用 `Replay()` 时触发。 |
| `OnStageChanged` | `Action<SketchToImageStatus>?` | `null` | 屏幕上显示的 `Stage` 发生变化时触发一次（绝不逐帧触发）。 |
| `Class` | `string?` | `null` | 合并到根卡片元素的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `Empty` | 只读属性，记录截至目前已发出的礼貌实时播报历史。 |
| `BuildCount` | `int` | `0` | 只读属性，记录 `Build` 执行次数（动画期间恒定不变）。 |
| `CanvasFade` | `double` | `1.0` | 只读属性，当前画布不透明度系数（淡回白纸时降至 `0`）。 |
| `FreehandStrokeCount` | `int` | `0` | 只读属性，当前画布上用户自由绘制的墨迹笔画数量。 |
| `IsBusy` | `bool` | `false` | 只读属性，指示 `Stage` 是否处于 `Sketching`、`Blocking` 或 `Refining`。 |
| `IsCompact` | `bool` | `false` | 只读属性，指示 Replay 当前是否为纯图标紧凑模式（`Small` 或 `< 400 px`）。 |
| `IsEmpty` | `bool` | `false` | 只读属性，指示 `Scene` 与 `Image` 是否同时为 `null`。 |
| `IsLoopActive` | `bool` | `false` | 只读属性，指示 `UIClock` 动画定时器当前是否运行中。 |
| `IsStageShimmering` | `bool` | `false` | 只读属性，指示阶段标签当前是否带有微光效果。 |
| `LastAnnouncement` | `string?` | `null` | 只读属性，最近一条礼貌实时播报文本。 |
| `PercentText` | `string` | `"0%"` | 只读属性，当前显示在 Replay 旁的格式化百分比文本。 |
| `Position` | `double` | `0.0` | 只读属性，当前归一化时间轴位置（`0` 空白画纸至 `1` 成品图像）。 |
| `Stage` | `SketchToImageStatus` | `Idle` | 只读属性，当前屏幕实际绘制所处的阶段。 |
| `StageText` | `string` | `""` | 只读属性，当前显示在进度条下方的阶段标签文本。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整逐笔线稿、画笔扫涂、颗粒暖光润色与标签微光效果。 |
| `Reduced` | `1` | 减弱动效：各阶段终态间以 160 ms 交叉淡化切换，无笔画行进与微光。 |
| `Off` | `2` | 关闭动效：各阶段与终态立即到位，不启动任何动画定时器。 |

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 卡片最大宽 `340 px`，铅笔线宽 `1.25 px`，Replay 自动精简为纯图标。 |
| `Medium` | `1` | 默认最大宽 `520 px`，铅笔线宽 `1.5 px`。 |
| `Large` | `2` | 宽卡片最大宽 `720 px`，铅笔线宽 `1.75 px`。 |

### `SketchToImageLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | 绘制尚未开始前的阶段文案。 |
| `Sketching` | `string` | `—` | 铅笔勾勒线稿阶段的文案。 |
| `Blocking` | `string` | `—` | 圆笔铺设平涂色块阶段的文案。 |
| `Refining` | `string` | `—` | 细节、颗粒与暖光润色阶段的文案。 |
| `Done` | `string` | `—` | 成品图像显示完成后的阶段文案。 |
| `Replay` | `string` | `—` | Replay 按钮可见文字（`Small` 尺寸与 `< 400 px` 下隐藏）。 |
| `ReplayName` | `string` | `—` | Replay 按钮的无障碍名称。 |
| `PlayName` | `string` | `—` | 暂停状态下 Play 切换按钮的无障碍名称。 |
| `PauseName` | `string` | `—` | 播放状态下 Pause 切换按钮的无障碍名称。 |
| `Progress` | `string` | `—` | 可拖动进度条的无障碍名称。 |
| `Percent` | `Func<int, string>` | `—` | `0` 到 `100` 百分比的格式化函数（如 `"62%"`）。 |
| `CanvasName` | `Func<string, string, string>` | `—` | 组合阶段文案与场景 `Alt` 描述的画布无障碍名称（如 `"Sketching: …"`）。 |
| `StageAnnouncement` | `Func<string, string>` | `—` | 受控阶段开始时的礼貌实时播报格式化函数。 |
| `LoopingAnnouncement` | `string` | `—` | 自动循环预览启动时仅播报一次的提示语。 |

### `SketchToImageRegion` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Shapes` | `IReadOnlyList<SketchToImageShape>` | `—` | 区域内按顺序绘制的矢量形状列表。 |
| `Brush` | `Rect` | `—` | 圆头画笔在该区域来回扫涂覆盖的矩形范围。 |
| `Tip` | `Color?` | `—` | 画笔笔尖颜色；为 `null` 时取首个形状的平涂颜色。 |

### `SketchToImageScene` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Alt` | `string` | `—` | 用于无障碍命名画布的场景描述文本。 |
| `Lines` | `IReadOnlyList<string>` | `—` | `Sketching` 阶段按顺序绘制的 SVG 路径字符串列表。 |
| `Regions` | `IReadOnlyList<SketchToImageRegion>` | `—` | `Blocking` 阶段从后向前依次铺色的区域列表。 |
| `Light` | `Point?` | `—` | `Refining` 阶段在 600 × 400 画布上的暖光源坐标（`null` 默认位于右上方）。 |
| `Image` | `Bitmap?` | `—` | 可选的成品 `Bitmap`，按 uniform-to-fill 覆盖画布；为 `null` 时绘制各区域的 `Finish` 画刷。 |

### `SketchToImageStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 空白画纸，等待生成开始。 |
| `Sketching` | `1` | 铅笔逐笔勾出场景线稿，笔尖随笔画移动（`0`–`38%`）。 |
| `Blocking` | `2` | 圆头画笔由远及近在暗化线稿上扫涂平涂色块（`38%`–`62%`）。 |
| `Refining` | `3` | 柔和虚化层、胶片颗粒与暖光润色画面（`62%`–`88%`）。 |
| `Done` | `4` | 最终清晰成品图像交叉淡入完成（`88%`–`100%`）。 |

### `SketchToImageTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accent` | `0` | 使用主题强调色绘制铅笔线、笔尖、阶段图标与进度条。 |
| `Neutral` | `1` | 使用主题前景色绘制单色铅笔、图标与进度条。 |

## 相关组件

- [Image generation](/arc/image-generation)：面向提示词生图结果展示与帧预览的生成工作台。
- [Image compare](/arc/image-compare)：独立的可拖动前后图像对比滑块。
- [Tool call](/arc/tool-call)：智能体对话记录中展示图像工具调用的可展开卡片。
- [Agent status](/arc/agent-status)：紧凑的实时智能体运行状态胶囊。
- [Text shimmer](/arc/text-shimmer)：适用于纯文本生成阶段的轻量微光状态标签。

## 源码

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/SketchToImage.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
