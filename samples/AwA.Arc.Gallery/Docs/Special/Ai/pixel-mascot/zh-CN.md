---
title: "像素机器人吉祥物 Pixel mascot"
summary: "24×24 网格像素风 AI 机器人吉祥物：在固定的 40 ms 时钟上以逐帧精灵动画呈现待机、思考、书写、完成与出错状态，并在 24px 至 192px 的整数倍率下始终保持锐利边缘。"
---

<Demo name="Interactive Pixel Mascot" />

## 何时使用

`PixelMascot` 是一个绘制在 24 × 24 网格上的轻量像素机器人，用于传达 AI 助手的工作状态与情绪。每种状态都有独特的轮廓与逐帧精灵动画（固定 40 ms 步进时钟），状态切换时从当前姿势出发逐像素过渡，避免生硬跳切。所有像素在保留式 `DrawingSurface` 上对齐到整数设备像素，并以最邻近采样（nearest-neighbor）渲染，因此同屏放置数十个吉祥物依然清晰流畅。

- **友好的生成中指示器**：以 `Scale="2"`（`48 px`）或 `Scale="3"`（`72 px`）放置在助手回复旁、聊天顶栏或输入框侧边。
- **空状态与新手引导**：使用 `Scale="4"` 到 `Scale="8"`（`96 px`–`192 px`），为 AI 工作区空页或初始化引导增添亲和力。
- **图像或画布生成反馈**：在画布角落用小型吉祥物直观区分思考、绘制/生成中、完成与异常。
- **复古或富有性格的产品风格**：可与 [Pixel theme](/arc/pixel-theme) 或干净的中性界面搭配使用。

## 何时不用

- **需要展示步骤明细与耗时的智能体进度**：请使用 [Agent status](/arc/agent-status) 或 [Agent timeline](/arc/agent-timeline)。
- **高密度表格或紧凑工具栏**：24 px 角色会显得杂乱时，改用 [Status dot](/arc/status-dot) 或 [Dot matrix loader](/arc/dot-matrix-loader)。
- **严肃或强监管业务场景**（如金融、医疗、法务核心流程）：建议改用克制的 [Text shimmer](/arc/text-shimmer)。
- **展示模型具体推理文本**：请使用 [Reasoning block](/arc/reasoning-block)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与吉祥物控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

通过显式设置 `Status` 将机器人映射到请求生命周期（发出请求为 `Thinking`，首个 token 到达为 `Writing`，完成为 `Done`，失败为 `Error`，稳定后回到 `Idle`）；也可将 `Status` 留空以播放内置 7 步循环，或通过共享 `PixelMascotLoop` 让多个吉祥物保持步调一致。

```xml
@using AwA.Arc.Special.Ai

<Div Class="flex items-center gap-4">
    <!-- 与流式回复并排展示 -->
    <PixelMascot Status="PixelMascotStatus.Thinking"
                 Scale="2"
                 AssistantName="Atlas"
                 Announce="false"
                 ShowStatusLabel="false" />

    <!-- 空状态下的内置自循环演示 -->
    <PixelMascot Scale="6" />
</Div>
```

```csharp
var mascot = new PixelMascot
{
    Status = PixelMascotStatus.Writing,
    Scale = 4,
    AssistantName = "Atlas",
    AccentColor = Color.FromRgb(124, 92, 255),
    ShowStatusLabel = true,
    OnShownStatusChanged = e => Log($"Mascot: {e.OldStatus} -> {e.NewStatus}"),
};
```

### 五种状态与强调色方案

每种 `PixelMascotStatus` 都同时具备专属造型与逐帧动作，因此状态表达不依赖颜色区分：

1. **`Idle`（待机）**：2 秒周期轻微上下浮动，每 8 秒眨眼并向一侧瞥视。
2. **`Thinking`（思考）**：右上方逐步展开思考气泡，三颗圆点以 1.12 秒周期轮流点亮，双眼仰视并单手托腮。
3. **`Writing`（书写，别名 `Typing`）**：底部升起键盘，双手交替敲击，胸前 8 格进度条每 1.6 秒逐格填满，双眼随进度条左右扫描。
4. **`Done`（完成）**：笑眼造型，双臂高举跃起并在最高点停留 120 ms 后无回弹落回，头顶两颗星光闪烁。
5. **`Error`（出错）**：屏幕染上危险色底调，眼睛变为叉号，天线灯变红并横向抖动一次。

<Demo name="All Five States & Accent Palettes" />

### 清晰整数倍率与共享循环

`Scale` 支持 `1`（`24 px`）到 `8`（`192 px`）的整数倍率（越界自动钳制）。每个精灵像素的边界都会对齐到整设备像素（`EdgesX` / `EdgesY`），通过最邻近位图绘制保持锐利。将同一个 `PixelMascotLoop` 传入多个吉祥物的 `Loop` 属性，即可用一个边界定时器让它们严格同步，且零逐帧额外开销。

<Demo name="Crisp Integer Scales & Shared Loop" />

### 动效合规与本地化

在 `Full` 动效下，40 ms 步进状态机按每帧 1 像素在姿势间平滑变形（`PixelMascotMotion.Step`）；在 `Reduced` 动效下，每种状态直接呈现清晰的静止姿势，未受控的内置循环仍会在状态边界按拍推进；在 `Off` 动效下，所有定时器停止并立即切换到静止姿势。替换 `Labels` 为自定义的 `PixelMascotLabels` 即可本地化全部状态读数（`{0}` 替换为 `AssistantName`），或直接设置 `Label` 覆盖无障碍名称。

<Demo name="Motion Compliance & Localization" />

### 组合属性与设计 Token

`PixelMascot` 支持 `Class`、`Style` 与 `Rest`，其默认描边、外壳、屏幕、阴影、强调色与危险色源自 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`，也可通过 `AccentColor`、`OutlineColor`、`ShellColor`、`ShadeColor`、`ScreenColor`、`ShadowColor`、`DangerColor` 单独覆盖。

## 动效

- **40 ms 固定步进时钟**：通过 AwAUI 的 `UIClock` 驱动，单帧追赶上限 `MaxStepsPerFrame` 为 6 步，避免卡顿恢复后动画狂飙。
- **逐像素变形过渡**：眼型切换前眼睑先闭合再睁开，双臂经过中间姿势过渡，气泡与键盘逐行进出；中途切换状态会从当前 `PixelMascotPose` 原地反向过渡。
- **零重建位图绘制**：将可复用的 24 × 24 `Bitmap` 绘制到保留式 `DrawingSurface`，全生命周期 `BuildCount` 保持恒定；若某一步像素无变化则自动跳过位图上传。

| 行为 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 精灵动画 | 40 ms 逐帧步进动画 | 每种状态显示清晰静止姿势 | 每种状态显示清晰静止姿势 |
| 状态切换 | 每步逐像素变形过渡 | 直接切换到目标静止姿势 | 直接切换到目标静止姿势 |
| 内置 / 共享循环 | 连续循环播放 | 在状态边界切换静止姿势 | 保持当前状态（无活动定时器） |

## 无障碍与键盘

- **图像角色与动态命名**：精灵元素暴露 `role="img"`，并根据 `Labels.Describe(AssistantName, ShownStatus)`（或显式 `Label`）动态更新 `aria-label`。
- **礼貌实时播报**：当由应用显式控制 `Status` 时（`Announce` 为 `null` 或 `true`），状态变化通过 `aria-live="polite"` 播报；内置自播放循环默认保持安静，除非显式设置 `Announce="true"`。若旁边已有文字（如 [Text shimmer](/arc/text-shimmer)）播报进度，建议设 `Announce="false"` 避免重复朗读。
- **非交互装饰性状态**：`PixelMascot` 不进入键盘焦点顺序（`Tab` 自动跳过），无键盘快捷键依赖。

## 响应式与性能说明

- **固定整数尺寸**：`PixelMascot` 始终为 `24 × Scale` 设备无关像素的正方形（`24 px` 到 `192 px`），不会导致父级文本行重排；在紧凑对话行内推荐使用 `Scale="1"` 或 `Scale="2"`。
- **零分配稳态**：设置 `IsPaused="true"` 可精确冻结在当前帧与当前 tick 计数且零定时器运行；组件卸载时自动清理所有 `UIClock` 订阅。

## API 参考

`PixelMascot` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | 天线灯、胸前进度条、完成星光与眼睛高亮的可选强调色覆盖（默认跟随主题强调色）。 |
| `Announce` | `bool?` | `null` | 控制 `aria-live="polite"` 播报（`null` 时仅在显式设置 `Status` 时播报，内置循环静默）。 |
| `AssistantName` | `string` | `"Assistant"` | 插入 `PixelMascotLabels` 模板用于生成 `aria-label` 的助手名称。 |
| `DangerColor` | `Color?` | `null` | 出错叉眼、屏幕底色与错误天线的可选危险色覆盖。 |
| `IsPaused` | `bool` | `false` | 精确冻结动画在当前帧，不重置当前姿势或 tick 计数。 |
| `Label` | `string?` | `null` | 非空时直接覆盖自动生成的无障碍标签。 |
| `Labels` | `PixelMascotLabels` | `Default` | 各状态无障碍描述模板集合（`{0}` 对应 `AssistantName`）。 |
| `Loop` | `PixelMascotLoop?` | `null` | 可选共享边界时钟循环，用于让多个未控吉祥物保持同步。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `OutlineColor` | `Color?` | `null` | 可选描边颜色覆盖（默认使用主题派生的中性色）。 |
| `Scale` | `int` | `4` | 每个精灵像素的逻辑尺寸，钳制在 `1..8`（`24 px`–`192 px`）并对齐整设备像素。 |
| `ScreenColor` | `Color?` | `null` | 可选面部屏幕底色覆盖（默认使用主题派生的深色屏幕色）。 |
| `ShadeColor` | `Color?` | `null` | 可选机身阴影面颜色覆盖（默认使用主题派生的中性色）。 |
| `ShadowColor` | `Color?` | `null` | 可选地面投影颜色覆盖（默认使用主题边框色）。 |
| `ShellColor` | `Color?` | `null` | 可选外壳主体颜色覆盖（默认使用主题派生的中性色）。 |
| `ShowStatusLabel` | `bool` | `true` | 是否在精灵下方显示零分配保留式状态胶囊文字。 |
| `Status` | `PixelMascotStatus?` | `null` | 显式助手状态（`Idle`、`Thinking`、`Writing`/`Typing`、`Done`、`Error`）；`null` 时播放内置循环或跟随 `Loop`。 |
| `OnReady` | `Action<PixelMascot>?` | `null` | 挂载完成时回调，便于示例或测试命令式驱动与检查。 |
| `OnShownStatusChanged` | `Action<PixelMascotStatusChangedEventArgs>?` | `null` | `ShownStatus` 变更时触发，提供旧状态与新状态。 |
| `OnStatusChanged` | `Action<PixelMascotStatus>?` | `null` | 显示状态变化时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `Style` | `string?` | `null` | 合并到根容器的额外内联 CSS 样式声明。 |
| `AccessibleLabel` | `string` | `Derived` | 只读属性，返回当前生效的无障碍标签（`Label` 或格式化后的 `Labels`）。 |
| `BuildCount` | `int` | `0` | 只读属性，记录 `Build` 执行次数（用于验证零逐帧 DOM 重建）。 |
| `CurrentPose` | `PixelMascotPose` | `Rest` | 只读属性，返回当前整像素姿势结构体。 |
| `EdgesX` | `ReadOnlySpan<double>` | `Empty` | 只读属性，返回上次绘制计算的 25 个对齐设备像素 X 边界坐标。 |
| `EdgesY` | `ReadOnlySpan<double>` | `Empty` | 只读属性，返回上次绘制计算的 25 个对齐设备像素 Y 边界坐标。 |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `Full` | 只读属性，返回由 `MotionLevelOverride` 或 `ArcThemeManager` 解析的当前动效等级。 |
| `IsHovered` | `bool` | `false` | 只读属性，指示指针当前是否悬停在精灵画布上。 |
| `IsLivePolite` | `bool` | `false` | 只读属性，指示当前是否启用了 `aria-live="polite"`。 |
| `IsTimerActive` | `bool` | `false` | 只读属性，指示内部 `UIClock` 定时器当前是否处于调度状态。 |
| `ShownStatus` | `PixelMascotStatus` | `Idle` | 只读属性，返回当前实际显示的状态（显式 `Status`、共享 `Loop` 或内置循环步骤）。 |
| `TickCount` | `int` | `0` | 只读属性，返回当前状态已持续的 40 ms tick 数量。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 播放 40 ms 逐帧动画与逐像素状态变形过渡。 |
| `Reduced` | `1` | 保持清晰静止姿势，未受控循环仅在状态边界切换。 |
| `Off` | `2` | 停止全部帧定时器并直接保持或切换至静止姿势。 |

### `PixelMascotLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | 待机状态无障碍描述模板（`"{0} is idle"`）。 |
| `Thinking` | `string` | `—` | 思考状态无障碍描述模板（`"{0} is thinking"`）。 |
| `Writing` | `string` | `—` | 书写状态无障碍描述模板（`"{0} is writing"`）。 |
| `Done` | `string` | `—` | 完成状态无障碍描述模板（`"{0} is done"`）。 |
| `Error` | `string` | `—` | 出错状态无障碍描述模板（`"{0} ran into an error"`）。 |

### `PixelMascotLoop` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Status` | `PixelMascotStatus` | `—` | 共享循环当前所处的状态；启用时读取会启动边界定时器。 |
| `IsEnabled` | `bool` | `—` | 是否允许循环继续推进；设为 `false` 会暂停并取消待定定时器。 |
| `StepIndex` | `int` | `—` | 7 步循环序列中的从零起始步索引。 |
| `IsTimerActive` | `bool` | `—` | 指示该循环共享边界定时器当前是否运行中。 |

### `PixelMascotPose` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Eyes` | `PixelMascotEyes` | `—` | 当前帧的眼睛图形样式。 |
| `Lid` | `int` | `—` | 眼睑闭合度（`0` 睁开、`1` 半闭、`2` 全闭）。 |
| `EyeX` | `int` | `—` | 视线水平偏移（单位：精灵像素，`-1` 至 `1`）。 |
| `EyeY` | `int` | `—` | 视线垂直偏移（单位：精灵像素，`-1` 至 `1`）。 |
| `ArmLeft` | `int` | `—` | 左臂姿势（`0` 下垂、`1` 搭键盘、`2` 外展、`3` 上举）。 |
| `ArmRight` | `int` | `—` | 右臂姿势（`0` 下垂、`1` 搭键盘、`2` 外展、`3` 上举）。 |
| `TapLeft` | `bool` | `—` | 书写状态下左手是否下压按键。 |
| `TapRight` | `bool` | `—` | 书写状态下右手是否下压按键。 |
| `Bubble` | `int` | `—` | 思考气泡展开阶段（`0` 隐藏至 `3` 完整气泡）。 |
| `Dots` | `int` | `—` | 思考气泡中点亮的圆点数量（`0`–`3`）。 |
| `Keyboard` | `int` | `—` | 键盘高度位置（`0` 隐藏到 `5` 完全升起）。 |
| `Typed` | `int` | `—` | 胸前进度条已填充笔数（`0`–`8`）。 |
| `Tint` | `int` | `—` | 面部屏幕危险着色强度（`0` 无、`1` 半强、`2` 全强）。 |
| `X` | `int` | `—` | 机身水平抖动偏移（单位：精灵像素）。 |
| `Y` | `int` | `—` | 机身垂直浮动或跳跃偏移（单位：精灵像素）。 |
| `Antenna` | `bool` | `—` | 天线指示灯是否点亮。 |
| `Sparkle` | `int` | `—` | 完成星光阶段（`0` 无、`1` 圆点、`2` 十字星）。 |

### `PixelMascotStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 待机：机器人轻微上下浮动，间歇眨眼与张望。 |
| `Thinking` | `1` | 思考：右上方气泡循环点亮三点，双眼上望。 |
| `Writing` | `2` | 书写：键盘升起、双手交替打字、胸前进度条逐格填满。 |
| `Typing` | `2` | 向后兼容的 `Writing` 别名。 |
| `Done` | `3` | 完成：机器人举臂跃起、露出笑眼并伴随星光闪烁。 |
| `Error` | `4` | 出错：屏幕染红、叉号眼睛并横向抖动一次。 |

### `PixelMascotStatusChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldStatus` | `PixelMascotStatus` | `—` | 状态切换前展示的旧状态。 |
| `NewStatus` | `PixelMascotStatus` | `—` | 状态切换后展示的新状态。 |

## 相关组件

- [Agent status](/arc/agent-status)：展示当前步骤与耗时的紧凑智能体状态胶囊。
- [Text shimmer](/arc/text-shimmer)：微光状态标签，适合与小尺寸吉祥物搭配说明细节。
- [Reasoning block](/arc/reasoning-block)：可折叠的模型思考过程展示块。
- [Cube mascot](/arc/cube-mascot)：带表情反馈的等距 3D 方块伴侣吉祥物。
- [Ghost mascot](/arc/ghost-mascot)：用于营造轻盈 AI 陪伴感的漂浮幽灵吉祥物。

## 源码

- `src/AwA.Arc.Special.Ai.Mascots/Ai/PixelMascot.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
