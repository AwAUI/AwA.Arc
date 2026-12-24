---
title: "幽灵吉祥物"
summary: "带双波浪起伏下摆、OKLab 裁剪形体阴影与临界阻尼双眼的漂浮幽灵助手角色，清晰表达 Idle、Listening、Thinking、Writing、Done、Error 与 Sleeping 状态。"
---

<Demo name="Interactive Ghost Mascot" />

## 何时使用

`GhostMascot` 为 AI 助手赋予轻盈友好的可视化形象：柔和圆顶布单悬停在两道行进波构成的下摆上，搭配 OKLab 自动推导的形体阴影和具备临界阻尼弹簧的眼睛。每种状态都会同步改变面部神态与专属标记（思考旋涡、写字小笔、完成闪烁星或休眠 Z 字符），因此即使缩小至 `24 px` 内联尺寸依然清晰可辨。

- **回复标题栏与输入栏**：在助手名称旁放置 `24–32 px` 幽灵，实时传达聆听、思考、书写、完成或出错状态。
- **图像生成画布角标**：在生成中的画布角落放置 `64 px` 幽灵（设置 `ShowGround="false"` 去掉地面投影）。
- **空状态与待命页面**：使用 `96–160 px` 的 `GhostMascotTone.Sheet` 或 `Accent` 幽灵赋予 AI 工作区温和的视觉焦点。

## 何时不用

- **偏几何、工程感的品牌调性**：需要 3D 立体方块角色时请使用 [Cube mascot](/arc/cube-mascot)，复古像素风请使用 [Pixel mascot](/arc/pixel-mascot)。
- **展示运行步骤、工具调用与精确耗时**：需要结构化执行详情时请使用 [Agent status](/arc/agent-status) 或 [Tool call](/arc/tool-call)。
- **已知确定百分比的进度**：请使用 [Progress](/arc/progress)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<GhostMascot Size="120"
             Tone="GhostMascotTone.Accent"
             Status="@_phase"
             AssistantName="Atlas"
             Announce="true" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var ghost = new GhostMascot
{
    Size = 96f,
    Tone = GhostMascotTone.Sheet,
    AssistantName = "Atlas",
    Status = GhostMascotStatus.Thinking,
    Announce = true,
    OnStatusChanged = next => Log($"Ghost transitioned to {next}"),
};

// 随助手响应流推进状态：
ghost.Status = GhostMascotStatus.Writing;
ghost.Status = GhostMascotStatus.Done;
```

将助手真实阶段映射到 `Status`：打开麦克风为 `Listening`，等待首个 token 为 `Thinking`，流式输出为 `Writing`，完成为 `Done`，失败为 `Error`，待机休眠为 `Sleeping`，就绪为 `Idle`。仅在展示页面中将 `Status` 设为 `null`，让幽灵自动循环演示各状态并通过 `EffectiveStatus` 与 `OnStatusChanged` 报告切换。

### 结构组成

1. **布单轮廓**：圆顶头部、微张侧边与两道连续正弦波驱动的圆角下摆。
2. **形体阴影**：裁剪在布单右下方的半透明深色 OKLab 同色系阴影。
3. **弹簧双眼与微笑**：具备临界阻尼弹簧的椭圆双眼，支持眨眼、四处张望、悬停视线跟随（`FollowPointer`）、盯住笔尖、开心弯眼与下垂神情。
4. **状态标记**：`Thinking` 的内卷旋涡、`Writing` 的小笔与逐词手写线、`Done` 的四角闪光星以及 `Sleeping` 飘升的 `Z` 标记。
5. **地面投影与状态胶囊**：`56 px` 及以上显示的随高度缩放阴影（`ShowGround`）与可选紧凑状态标签（`ShowStatusLabel`）。

## 示例

### 全部助手状态

| `GhostMascotStatus` | 姿态与表情 | 附加标记 |
| --- | --- | --- |
| `Idle` | 轻柔漂浮，每 `2.4–5.2 s` 眨眼并间歇扫视 | 无 |
| `Listening` | 向前倾身，睁大眼睛并微微歪头 | 无 |
| `Thinking` | 向上飘升并呈半透明，眼神上望 | 从外端旋入并擦除的旋涡 |
| `Writing` | 倾身靠近横线，目光紧随笔尖 | 小笔逐词书写并滑回擦除 |
| `Done` | 轻盈抬升，露出开心眯眼与微笑 | 旋转长大后轻柔闪烁的四角星 |
| `Error` | 衰减摇晃一次（`1.2 s`），下沉并垂眼 | 无 |
| `Sleeping` | 轻柔落定，双眼平和闭合 | 缓缓升起的 `Z` 睡眠标记 |

<Demo name="All Assistant States" />

### 色调与自定义 OKLab 调色板

`Tone` 提供主题预设（`Accent`、带 `1 px` 细边线的经典浅色 `Sheet`、`Ink`、`Neutral` 与 `Muted`）。传入自定义 `SheetColor` 会覆盖 `Tone`，并在未指定 `EyeColor`、`ShadeColor`、`MarkColor` 或 `GroundColor` 时在 OKLab 空间自动推导高对比度配色。

<Demo name="Tones & Custom OKLab Palette" />

### 尺寸与紧凑模式（< 56 px）

`Size` 设置固定正方形画布（`8..1024 px`，默认 `96 px`），状态切换时绝不改变外围排版尺寸。低于 `56 px` 时自动激活紧凑绘制：以 `FramePivot` 为中心放大 `1.2×`、眼睛放大 `1.35×`、标记描边加粗 `1.75×`、减小漂浮幅度并隐藏地面投影，确保 `24 px` 内联角标依然清晰醒目。

<Demo name="Sizes & Compact Mode (< 56 px)" />

### 动效等级（Full / Reduced / Off）

在 `ArcMotionLevel.Reduced` 或 `ArcMotionLevel.Off`（或 `MotionLevelOverride`）下，吉祥物直接原地切换为静止代表姿态（半绘旋涡、半写线条、完整闪光星），省略漂浮、眨眼与晃动并在静止时彻底停止时钟。

<Demo name="Motion Levels (Full / Reduced / Off)" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnReady`、`OnStatusChanged`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`GhostMascot` 通过单一 `UIClock` 驱动保留的 `DrawingSurface` 与 `InvalidatePaint`，每帧零 DOM 重建。所有连续循环均基于单调递增相位积分，速度变化绝不跳变；设置 `IsPaused` 可冻结在当前精确帧并原地恢复。

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 漂浮与下摆波 | 连续上下漂浮并带动双波浪下摆起伏 | 静止 | 静止 |
| `Idle` | 每 `2.4–5.2 s` 眨眼（`160 ms`）并快速扫视 | 静止，双眼居中 | 静止 |
| `Thinking` / `Writing` | 旋涡连续绘入擦除；小笔逐词书写并滑回 | 半绘旋涡 / 半写线条 | 半绘旋涡 / 半写线条 |
| `Done` / `Error` | 闪光 `320 ms` 旋入并闪烁；错误摇晃一次（`1.2 s` 衰减） | 静止闪光 / 下垂姿态 | 静止闪光 / 下垂姿态 |
| 状态切换融合 | 400 ms 保持速度的三次 Hermite 平滑过渡；点击触发 `TapBounce` | 原地切换静止姿态 | 原地切换静止姿态 |

## 无障碍与键盘

- 向辅助技术呈现为图像，名称（`SpokenName`）由 `AssistantName`、`EffectiveStatus` 与 `GhostMascotLabels` 拼接而成（如 `"Atlas, thinking"`），或由 `AccessibleName` 直接覆盖。
- 开启 `Announce="true"` 会设置 `aria-live="polite"`；每个视图建议只对承载主状态的一个吉祥物开启，避免重复播报。
- 每种状态同时改变面部表情、附加标记与无障碍标签，绝不单纯依靠颜色或动效区分。
- `GhostMascot` 不接收键盘焦点；若用户需要执行停止或重试操作，请在其旁搭配真实按钮。

## API 参考

`GhostMascot` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | 完全覆盖无障碍名称；为 `null` 时由 `AssistantName` 与状态拼接。 |
| `Announce` | `bool` | `false` | 设为 `true` 时设置 `aria-live="polite"` 播报状态变更。 |
| `AssistantName` | `string` | `"Assistant"` | 助手名称，用于拼接 `SpokenName` 与 `aria-label`。 |
| `EyeColor` | `Color?` | `null` | 自定义眼睛、开心/睡眠弧线与微笑颜色。 |
| `FollowPointer` | `bool` | `true` | 悬停时是否通过临界阻尼弹簧微调双眼视线跟随光标。 |
| `GroundColor` | `Color?` | `null` | 自定义下方漂浮投影颜色。 |
| `IsPaused` | `bool` | `false` | 冻结在当前精确动画帧并暂停时钟，恢复后无缝接续。 |
| `Labels` | `GhostMascotLabels` | `Default` | 可本地化的各状态词与 `LabelFormat` 模板。 |
| `MarkColor` | `Color?` | `null` | 自定义思考旋涡、书写笔与线、完成闪光星及睡眠 Z 的颜色。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | 单实例动效等级覆盖（`Full`、`Reduced`、`Off`）。 |
| `ShadeColor` | `Color?` | `null` | 自定义裁剪在布单内部的形体阴影颜色。 |
| `SheetColor` | `Color?` | `null` | 自定义布单填充色（覆盖 `Tone`），未设 `EyeColor` 时自动推导深色 OKLab 眼色。 |
| `ShowGround` | `bool` | `true` | 是否在 `56 px` 及以上尺寸绘制高度响应漂浮阴影。 |
| `ShowStatusLabel` | `bool` | `true` | 是否在吉祥物下方显示紧凑状态胶囊文字（零 DOM 重建更新）。 |
| `Size` | `float` | `96f` | 正方形画布逻辑像素尺寸（`8..1024`）；低于 `56 px` 切换紧凑模式。 |
| `Status` | `GhostMascotStatus?` | `null` | 显式姿态（`Idle`、`Listening`、`Thinking`、`Writing`、`Done`、`Error`、`Sleeping`）；`null` 时自动循环演示。 |
| `TapBounce` | `bool` | `true` | 点击时是否触发保体积的挤压弹跳（`Bounce()`）。 |
| `Tone` | `GhostMascotTone` | `Accent` | 主题配色方案（`Accent`、`Sheet`、`Ink`、`Neutral` 或 `Muted`）。 |
| `OnReady` | `Action<GhostMascot>?` | `null` | 组件挂载完成时回调，传入实例以便命令式控制。 |
| `OnStatusChanged` | `Action<GhostMascotStatus>?` | `null` | 自动演示轮播切换至新状态时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `BlinkNow` | `double` | `只读` | 当前归一化眨眼闭合度（`0..1`）。 |
| `BodyGeometry` | `VectorPath` | `只读` | 当前帧的布单轮廓 `VectorPath`。 |
| `BounceNow` | `ValueTuple<double, double, double>` | `只读` | 当前点击挤压弹跳的遥测分量。 |
| `BuildCount` | `int` | `只读` | `Build` 执行次数（动画期间保持恒定）。 |
| `Clock` | `double` | `只读` | 单调递增的动画时钟（秒）。 |
| `EffectiveStatus` | `GhostMascotStatus` | `只读` | 当前实际展示的助手状态。 |
| `FloatOffset` | `double` | `只读` | 当前垂直漂浮位移（px）。 |
| `FloatPhase` | `double` | `只读` | 漂浮周期当前相位。 |
| `FloatVelocity` | `double` | `只读` | 当前垂直漂浮瞬时速度。 |
| `Gaze` | `ValueTuple<double, double>` | `只读` | 当前归一化 `(x, y)` 视线偏移量。 |
| `HasHairline` | `bool` | `只读` | 当前色调是否绘制 `1 px` 轮廓细边。 |
| `HemPhase` | `double` | `只读` | 下摆波浪当前相位。 |
| `IsBlending` | `bool` | `只读` | 当前是否处于 `400 ms` 状态融合过渡期。 |
| `IsCompact` | `bool` | `只读` | 当前是否启用紧凑构图（`Size < 56`）。 |
| `IsLoopActive` | `bool` | `只读` | 内部 `UIClock` 动画循环是否处于运行状态。 |
| `IsSelfPlaying` | `bool` | `只读` | `Status` 为 `null` 且处于自动轮播状态时为 `true`。 |
| `IsStill` | `bool` | `只读` | 减弱/关闭动效下是否已处于静止姿态。 |
| `Layout` | `GhostMascotLayout` | `只读` | 当前解析后的布局几何指标（`Frame`、`EyeScale`、`Stroke` 与各标记坐标）。 |
| `Pose` | `ReadOnlySpan<double>` | `只读` | 当前融合后的姿态参数向量。 |
| `ResolvedBodyColor` | `Color` | `只读` | 实际解析使用的布单填充颜色。 |
| `ResolvedEyeColor` | `Color` | `只读` | 实际解析使用的眼睛与微笑颜色。 |
| `ResolvedGroundColor` | `Color` | `只读` | 实际解析使用的地面阴影颜色。 |
| `ResolvedMarkColor` | `Color` | `只读` | 实际解析使用的状态标记颜色。 |
| `ResolvedShadeColor` | `Color` | `只读` | 实际解析使用的裁剪形体阴影颜色。 |
| `SparkleGrowNow` | `double` | `只读` | `Done` 状态四角星当前生长进度。 |
| `SpokenName` | `string` | `只读` | 解析后的无障碍标签文本（`AccessibleName` 或格式化名称与状态）。 |
| `SwirlNow` | `ValueTuple<double, double>` | `只读` | `Thinking` 旋涡当前绘制进度参数。 |
| `SwirlPhase` | `double` | `只读` | `Thinking` 旋涡周期相位。 |
| `WobbleNow` | `double` | `只读` | `Error` 状态当前晃动倾角。 |
| `WritePhase` | `double` | `只读` | `Writing` 书写周期相位。 |
| `WritingNow` | `ValueTuple<double, double, double>` | `只读` | `Writing` 笔尖与线条显示进度遥测。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整漂浮、波浪下摆、弹簧双眼、状态标记动画与 `400 ms` 姿态融合。 |
| `Reduced` | `1` | 减弱动效：各状态以静止姿态原地切换，无帧循环。 |
| `Off` | `2` | 关闭动效：以静止姿态原地切换，无帧循环。 |

### `GhostMascotLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | `Idle` 状态播报词。 |
| `Listening` | `string` | `—` | `Listening` 状态播报词。 |
| `Thinking` | `string` | `—` | `Thinking` 状态播报词。 |
| `Writing` | `string` | `—` | `Writing` 状态播报词。 |
| `Done` | `string` | `—` | `Done` 状态播报词。 |
| `Error` | `string` | `—` | `Error` 状态播报词。 |
| `Sleeping` | `string` | `—` | `Sleeping` 状态播报词。 |
| `LabelFormat` | `string` | `—` | 无障碍标签格式模板：`{0}` 为 `AssistantName`，`{1}` 为状态词。 |

### `GhostMascotLayout` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Frame` | `double` | `—` | 正方形画框内的缩放比例（紧凑模式围绕 `FramePivot` 放大）。 |
| `FramePivot` | `Point` | `—` | 紧凑模式下局部放大的中心锚点。 |
| `EyeScale` | `double` | `—` | 相对于常规尺寸的眼睛缩放倍率。 |
| `Stroke` | `double` | `—` | 相对于常规尺寸的标记描边粗细倍率。 |
| `Motion` | `double` | `—` | 漂浮、抬升与倾斜幅度的缩放倍率。 |
| `SwirlCenter` | `Point` | `—` | `Thinking` 旋涡的圆心坐标。 |
| `SwirlRadius` | `double` | `—` | `Thinking` 旋涡的外半径。 |
| `SparkleCenter` | `Point` | `—` | `Done` 四角星的中心坐标。 |
| `SparkleSize` | `double` | `—` | `Done` 四角星的半边尺寸。 |
| `LineY` | `double` | `—` | `Writing` 书写线的纵坐标基线。 |
| `LineStart` | `double` | `—` | `Writing` 书写线的起点横坐标。 |
| `LineEnd` | `double` | `—` | `Writing` 书写线的终点横坐标。 |
| `PenLength` | `double` | `—` | `Writing` 小笔的绘制长度。 |
| `HasGround` | `bool` | `—` | 当前尺寸是否允许绘制地面投影（`Size >= 56`）。 |

### `GhostMascotStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 就绪：轻柔漂浮、间歇眨眼并四处张望。 |
| `Listening` | `1` | 聆听（麦克风开启）：向前倾身、睁大双眼并微歪头部。 |
| `Thinking` | `2` | 思考（等待首字）：向上飘升、呈半透明并仰望旋涡。 |
| `Writing` | `3` | 书写（流式输出）：倾身盯住笔尖逐词写出线条。 |
| `Done` | `4` | 完成：轻抬露出开心弯眼、微笑与闪烁四角星。 |
| `Error` | `5` | 失败：摇晃一次并下沉垂眼。 |
| `Sleeping` | `6` | 休眠（待机）：平和闭眼并伴随缓缓飘升的 `Z` 标记。 |

### `GhostMascotTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 前景墨色布单配背景色眼睛（`Ink` 的兼容别名）。 |
| `Accent` | `1` | 主题强调色布单配 `AccentForeground` 眼睛（默认）。 |
| `Muted` | `2` | 柔和弱化表面色配细边线与前景色眼睛（标记保持强调色）。 |
| `Sheet` | `3` | 经典浅色幽灵：抬升表面色配 `1 px` 细边线与前景色眼睛（标记保持强调色）。 |
| `Ink` | `4` | 前景墨色布单配背景色眼睛。 |

## 相关组件

- [Cube mascot](/arc/cube-mascot)：适合几何与工程调性的 3D 立方体吉祥物。
- [Pixel mascot](/arc/pixel-mascot)：复古像素网格助手角色。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent plan](/arc/agent-plan)：可逐步勾选执行的智能体计划清单。

## 源码

- `src/AwA.Arc.Special.Ai.Mascots/Ai/GhostMascot.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
