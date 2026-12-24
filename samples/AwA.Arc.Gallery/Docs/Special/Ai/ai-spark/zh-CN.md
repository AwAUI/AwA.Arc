---
title: "AI spark"
summary: "动态 AI 星芒标识与交互触发器，涵盖 Mark、Pill、Avatar、Button 与 Inline 五种变体：四条渐细主光线配四条浅色斜线、OKLCH 光晕、环绕卫星粒子与平滑弹簧过渡。"
---

<Demo name="Interactive state blend & self-play" />

## 何时使用

`AiSpark` 是 Arc 界面中标志性的动态 AI 徽标：四条渐细主光线与四条较浅斜向光线围绕柔和核心，配合 OKLCH 径向/锥形光晕。五种状态——`Idle`、`Thinking`、`Writing`（`Generating`）、`Done` 与 `Error`——各自拥有专属运动特征，且每次切换都会继承光线当前的姿态与速度平滑融合，绝不生硬跳变。

- **流式回复标题栏**：等待首字时设为 `Thinking`，开始流式输出时切换为 `Writing`。
- **交互式 AI 触发按钮**：使用 `Variant="AiSparkVariant.Button"` 渲染 32 px 胶囊按钮，支持 `OnClick` 与键盘 `Space`/`Enter` 激活。
- **行内正文与消息头像**：在文字流中嵌入 `Inline`（14 px）配合 `Tone="AiSparkTone.Inherit"`，或在对话旁使用 `Avatar`（32 px 着色圆底）。
- **空状态与功能引导主视觉**：将 `Mark` 放大至 64–96 px，在不引起布局跳动的前提下建立鲜明 AI 识别度。

## 何时不用

- **已知确定百分比的进度**：明确有百分比时请使用 [Progress](/arc/progress) 或 [Progress ring](/arc/progress-ring)。
- **需要查看多步骤与工具日志**：需要展示单步执行状态、审批与耗时计时器时，请使用 [Agent status](/arc/agent-status) 或 [Agent plan](/arc/agent-plan)。
- **无图标的纯文字闪烁提示**：只需一段带微光的加载文本时，请使用 [Text shimmer](/arc/text-shimmer)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在 `.awaui` 标记中配置 `<AiSpark>` 的变体、状态、色调与文案：

```xml
@using AwA.Arc.Special.Ai

<AiSpark
    Variant="AiSparkVariant.Pill"
    Status="AiSparkStatus.Thinking"
    Tone="AiSparkTone.Accent"
    Label="Analyzing specs" />
```

在 C# 中将请求生命周期映射到 `Status`（`Thinking` → `Writing` / `Generating` → `Done` / `Error` → `Idle`）；若将 `Status` 留空（`null`），组件会自动循环演示各状态（可通过 `EffectiveStatus` 读取当前状态）：

```csharp
var spark = new AiSpark
{
    Variant = AiSparkVariant.Button,
    Tone = AiSparkTone.Accent,
    Label = "Summarize",
    OnClick = async () =>
    {
        spark.Status = AiSparkStatus.Thinking;
        await FetchSummaryAsync();
        spark.Status = AiSparkStatus.Done;
    },
};
```

### 结构

1. **主光线**：沿四个主轴向排列的渐细光线，采用 `MarkColor` 或当前 `Tone` 色值。
2. **斜向光线**：主轴之间四条较短较浅的斜线；尺寸小于 18 px 时自动简化为圆点。
3. **核心与 OKLCH 光晕**：柔和中心圆核以及可选径向/锥形光晕（`Luminescence`，默认 `true`）。
4. **环绕卫星粒子**：在 `40 px` 及以上尺寸的 `Writing` 状态下，外圈亮起两颗环绕飞行的星芒粒子。
5. **胶囊与底块外壳**：按变体提供 28 px 细边框 `Pill`、32 px 圆形 `Avatar`、可交互 32 px `Button` 以及 14 px `Inline` 行内微光标签。

### 全部五种变体

<Demo name="All five variants" />

| `Variant` | 默认 `Size` | 外观与用途 |
| --- | --- | --- |
| `Mark` | `24 px` | 无外框的独立动态星芒图标。 |
| `Pill` | `28 px`（16 px 图标） | 带细边框的胶囊，内含星芒与交叉淡化闪烁状态标签。 |
| `Avatar` | `32 px`（56% 占比） | 浅色 OKLab 着色圆形底块，适合消息头像与紧凑徽标。 |
| `Button` | `32 px`（16 px 图标） | 可交互胶囊按钮，带悬停光晕增强、按压反馈、`OnClick` 与 `Space`/`Enter` 激活。 |
| `Inline` | `14 px` | 无边框行内星芒与标签，贴合正文字流排版。 |

### 光学线宽提示与卫星粒子

<Demo name="Optical weight hinting & satellite particles" />

`AiSpark` 在 `12 px` 到 `120 px+` 之间始终保持锐利：低于 `32 px` 时按对数比例自动加粗光线（`16 px` 处约为 1.3×），低于 `18 px` 时斜线转为清晰圆点，达到 `40 px` 及以上时 `Writing` 状态会显现两颗环绕卫星粒子。所有状态下外框占位保持固定，绝不推挤周围布局。

### 语义色调与自定义 MarkColor

<Demo name="Semantic tones & custom MarkColor" />

`Tone` 支持 `Accent`、`Foreground`、`Muted`、`Soft` 与 `Inherit`（读取 `InheritColor` 或周围前景色），设置 `MarkColor` 则直接覆盖 `Tone`。斜线、核心、光晕与头像底块颜色均在 OKLab 空间自动派生；`Error` 始终柔和过渡至危险提示色调。

### 动效级别（Full、Reduced、Off）

<Demo name="Motion levels (Full, Reduced, Off)" />

`Full` 下运行完整连续动效；`Reduced` 下各状态以 200 ms 平滑混入清晰静态代表姿态，无旋转、抖动或微光；`Off` 下立即切换且无活动计时器。可用 `Speed` 调节速率、`IsPaused` 精准定格在当前帧，或调用 `Advance(seconds)` 在测试中按步推进。

### 组合与外壳属性

`AiSpark` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **各状态专属韵律**：`Idle` 以 6.4 秒周期轻柔呼吸并轮流闪烁斜线（`Twinkle="true"`）；`Thinking` 每 1.9 秒绕环泛起涟漪并以 26°/s 旋转；`Writing` 以 1.04 秒心跳节律按 46°/s 旋转并伴随卫星粒子；`Done` 用 170 ms 向中心聚拢后在 510 ms 内平滑归位；`Error` 执行单次 460 ms 衰减抖动。
- **速度保持混合**：运行途中切换 `Status` 时，从当前光线姿态与角速度出发在约 480 ms 内无缝衔接。
- **交叉淡化标签**：`Pill`、`Button` 与 `Inline` 的标签切换采用交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px），胶囊宽度随内容平滑伸缩。
- **主题与时钟规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，由 `UIClock` 统一驱动并在离屏或静止稳定后自动停表。

## 无障碍与键盘

- **礼貌型实时播报**：显式设置 `Status` 且 `Announce="true"` 时，状态变更通过 `aria-live="polite"` 使用 `SpokenName`（`AccessibleName`、可见标签或 `AiSparkLabels` 短语）播报一次；装饰性副本请设 `Announce="false"`。
- **非纯色区分**：每种状态均同时改变光线长度、斜线显隐与姿态运动，带文字的变体还配有明确标签。
- **按钮与状态语义**：`Button` 变体参与键盘焦点顺序并在点击或 `Space`/`Enter` 时触发 `OnClick`；纯状态展示变体（`Mark`、`Pill`、`Avatar`、`Inline`）不抢占焦点。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 当 `Variant="Button"` 时将焦点移至该按钮（其余纯指示变体不进入焦点顺序）。 |
| `Enter` / `Space` | 当 `Variant="Button"` 获得焦点时触发 `OnClick`。 |

## API 参考

`AiSpark` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | 显式无障碍名称覆盖；为 `null` 时使用可见标签或语义状态短语。 |
| `Announce` | `bool` | `true` | 显式设置 `Status` 时是否通过礼貌型实时区域播报状态切换。 |
| `InheritColor` | `Color?` | `null` | 当 `Tone` 为 `AiSparkTone.Inherit` 时继承使用的前景色。 |
| `IsPaused` | `bool` | `false` | 将动画定格在当前帧，恢复后从同一相位继续。 |
| `Label` | `string?` | `null` | `Pill`、`Button` 与 `Inline` 变体的自定义标签文本（如 `"Reading 12 files"`）。 |
| `Labels` | `AiSparkLabels` | `Default` | 状态标签与读屏短语的本地化文案表。 |
| `Luminescence` | `bool` | `true` | 是否在光线背后渲染柔和 OKLCH 径向与锥形光晕。 |
| `MarkColor` | `Color?` | `null` | 显式覆盖图标颜色，优先级高于 `Tone`。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选单实例动效级别覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `Size` | `float` | `NaN` | 逻辑像素尺寸；为 `NaN` 时采用各变体默认值（`24` / `16` / `32` / `16` / `14`）。 |
| `Speed` | `double` | `1` | 循环与旋转速率倍率（`1.0` 为设计基准速度）。 |
| `Status` | `AiSparkStatus?` | `null` | 显式状态（`Idle`、`Thinking`、`Writing`/`Generating`、`Done`、`Error`）；`null` 开启自动循环演示。 |
| `Tone` | `AiSparkTone` | `Accent` | 语义色彩来源（`Accent`、`Foreground`、`Muted`、`Soft`、`Inherit`）。 |
| `Twinkle` | `bool` | `true` | 在 `Idle` 状态下是否启用斜线缓慢呼吸闪烁。 |
| `Variant` | `AiSparkVariant` | `Mark` | 外观变体（`Mark`、`Pill`、`Avatar`、`Button`、`Inline`）。 |
| `OnClick` | `Action?` | `null` | 点击或（在 `Button` 变体下）按下 `Space`/`Enter` 时触发。 |
| `OnReady` | `Action<AiSpark>?` | `null` | 挂载完成后触发一次，传入当前 `AiSpark` 实例。 |
| `OnStatusChanged` | `Action<AiSparkStatus>?` | `null` | `EffectiveStatus` 每次变化时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读构建计数。 |
| `EffectiveStatus` | `AiSparkStatus` | `Idle` | 当前屏幕上实际生效的只读状态。 |
| `IsLabelCrossfading` | `bool` | `false` | 胶囊标签当前是否正处于交叉淡化中的只读标志。 |
| `IsLabelShimmering` | `bool` | `false` | 标签当前是否正在闪烁微光的只读标志。 |
| `IsLoopActive` | `bool` | `false` | `UIClock` 动画循环是否处于激活状态的只读标志。 |
| `LabelText` | `string` | `""` | 当前实际渲染的只读标签文本。 |
| `Mark` | `AiSparkMark` | `computed` | 暴露实时光线几何与色彩快照的只读状态对象。 |
| `ResolvedSize` | `float` | `computed` | 应用变体默认值后解析得到的实际像素尺寸。 |
| `SpokenName` | `string` | `computed` | 实际播报使用的无障碍名称（`AccessibleName`、`LabelText` 或状态短语）。 |

## 配套类型

### `AiSparkLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Ready` | `string` | `"Ready"` | `Idle` 状态下的胶囊/行内标签。 |
| `Thinking` | `string` | `"Thinking"` | `Thinking` 状态下的胶囊/行内标签。 |
| `Writing` | `string` | `"Writing"` | `Writing` / `Generating` 状态下的胶囊/行内标签。 |
| `Done` | `string` | `"Done"` | `Done` 状态下的胶囊/行内标签。 |
| `Error` | `string` | `"Couldn't finish"` | `Error` 状态下的胶囊/行内标签。 |
| `ReadyPhrase` | `string` | `"AI ready"` | `Idle` 状态的读屏无障碍短语。 |
| `ThinkingPhrase` | `string` | `"AI is thinking"` | `Thinking` 状态的读屏无障碍短语。 |
| `WritingPhrase` | `string` | `"AI is writing"` | `Writing` / `Generating` 状态的读屏无障碍短语。 |
| `DonePhrase` | `string` | `"AI finished"` | `Done` 状态的读屏无障碍短语。 |
| `ErrorPhrase` | `string` | `"AI hit an error"` | `Error` 状态的读屏无障碍短语。 |

### `AiSparkMark` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `EffectiveStatus` | `AiSparkStatus` | `—` | 标记引擎当前渲染的有效状态。 |
| `IsSelfPlaying` | `bool` | `—` | 未设置 `Status` 且处于自动循环演示时为 `true`。 |
| `RequestedStatus` | `AiSparkStatus?` | `—` | 外部显式请求的 `Status` 值（若已设置）。 |
| `IsTile` | `bool` | `—` | 当前是否以 `Avatar` 圆形底块形式渲染。 |
| `Angle` | `double` | `—` | 当前旋转角度（度）。 |
| `SpinSpeedNow` | `double` | `—` | 当前瞬时旋转角速度（度/秒）。 |
| `IsBlending` | `bool` | `—` | 是否正在进行状态姿态之间的平滑混合。 |
| `ErrorMix` | `double` | `—` | 朝危险提示色混合的归一化 `[0, 1]` OKLab 系数。 |
| `ParticleOpacity` | `double` | `—` | 环绕卫星粒子当前的不透明度 `[0, 1]`。 |
| `GatherNow` | `double` | `—` | `Done` 过渡中光线聚拢的归一化插值系数。 |
| `ShakeNow` | `double` | `—` | `Error` 状态下当前衰减的水平抖动偏移量。 |
| `Pose` | `ReadOnlySpan<double>` | `—` | 八条光线当前插值后的伸展权重。 |
| `RayColor` | `Color` | `—` | 解析后的主光线颜色。 |
| `SoftColor` | `Color` | `—` | 解析后的柔和核心与斜线颜色。 |
| `DimColor` | `Color` | `—` | 解析后的次要弱化光线颜色。 |
| `TileColor` | `Color` | `—` | `Avatar` 变体的解析圆形底块背景色。 |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `—` | 当前帧计算所遵循的有效动效级别。 |
| `MarkSide` | `double` | `—` | 星芒图标在逻辑像素下的计算边长。 |
| `HoverBoost` | `double` | `—` | 交互变体在悬停时叠加的光晕增强系数 `[0, 1]`。 |

### `AiSparkStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 就绪态：6.4 秒柔和呼吸配合斜线闪烁。 |
| `Thinking` | `1` | 思考态：1.9 秒环绕涟漪配合 26°/s 旋转。 |
| `Writing` | `2` | 书写/生成态：1.04 秒心跳搏动、46°/s 旋转及卫星粒子（`>= 40 px`）。 |
| `Generating` | `2` | `Writing` 的别名。 |
| `Done` | `3` | 完成态：光线向中心收拢并平滑归位静止。 |
| `Error` | `4` | 失败态：单次衰减轻晃、缩短光线并转为柔和危险色调。 |

### `AiSparkTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accent` | `0` | 使用当前主题强调色。 |
| `Foreground` | `1` | 使用主题前景色。 |
| `Muted` | `2` | 使用次要弱化墨色。 |
| `Soft` | `3` | 向表面背景色混合后的柔和强调色。 |
| `Inherit` | `4` | 使用 `InheritColor` 或周围文本前景色。 |

### `AiSparkVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Mark` | `0` | 独立星芒图标（默认 `24 px`）。 |
| `Pill` | `1` | 28 px 细边框胶囊，16 px 图标搭配交叉淡化微光标签。 |
| `Avatar` | `2` | 32 px 圆形淡底块，居中绘制占 56% 比例的星芒。 |
| `Button` | `3` | 32 px 可交互胶囊按钮，带悬停光晕与键盘激活支持。 |
| `Inline` | `4` | 无边框 14 px 行内星芒加标签，融入文本流排版。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整连续循环、弹簧混合、卫星粒子轨道与标签交叉淡化。 |
| `Reduced` | `1` | 减弱动效：200 ms 平稳过渡到清晰静态姿态，无旋转与抖动。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

## 相关组件

- [AiMascot](/arc/ai-mascot)：富有表现力的动态鹅卵石 AI 助手角色。
- [Agent status](/arc/agent-status)：带步骤列表与耗时计时器的紧凑实时状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent plan](/arc/agent-plan)：可编辑、可分步执行的智能体计划清单。
- [Text shimmer](/arc/text-shimmer)：不带星芒图标的轻量闪烁状态文字。

## 源码

- `src/AwA.Arc.Special.Ai.Mascots/Ai/AiSpark.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
