---
title: "AI mascot"
summary: "富有表现力的动画 AI 助手形象：空闲时呼吸眨眼，倾听时前倾注视，思考时仰望伴随圆点环绕，书写时低头跟读，完成时开心眯眼，出错时轻摇叹息。"
---

<Demo name="Overview" />

## 何时使用

`AiMascot` 为 AI 助手赋予直观且富有亲和力的实时表情。它绘制在保留模式的 `DrawingSurface` 上，主体是一块带有月牙形体积阴影的柔和鹅卵石、一对胶囊眼睛和一枚伴随圆点。六种状态各自运行无缝连续的运动学循环，同时伴随轮廓与神态的明显变化，即使缩小到 24 px 依然清晰可辨。

- **回复页眉与输入框旁**：在助手名称旁放置 24–32 px 的吉祥物，等待首字期间进入思考态，流式输出时低头跟读。
- **Copilot 侧边面板头部**：用 40–64 px 的吉祥物标识当前助手工作状态。
- **空状态与新手引导**：使用 96–160 px 的大尺寸吉祥物并配合 `FollowPointer="AiMascotPointerFollow.Page"`，在窗口内轻柔呼吸、眨眼并注视用户指针。
- **图像画布或长耗时生成任务**：用友好生动的形象替代枯燥的通用加载圈。

## 何时不用

- **需要具体步骤、工具调用与耗时计时**：用户关注任务进度条和耗时而非情绪态时，请使用 [Agent status](/arc/agent-status) 或 [Agent plan](/arc/agent-plan)。
- **高密度行内正文与按钮**：角色形象显得过重时，请改用 [AiSpark](/arc/ai-spark)（`Inline` 或 `Mark`）或 [Text shimmer](/arc/text-shimmer)。
- **已知确定百分比的进度**：明确需要百分比数字与进度条时，请使用 [Progress](/arc/progress) 或 [Progress ring](/arc/progress-ring)。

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

在 `.awaui` 标记中配置 `<AiMascot>` 的状态、尺寸与指针跟随策略：

```xml
@using AwA.Arc.Special.Ai

<AiMascot
    Status="AiMascotStatus.Thinking"
    Size="32"
    AssistantName="Atlas"
    Tone="AiMascotTone.Accent"
    FollowPointer="AiMascotPointerFollow.Never"
    Announce="true" />
```

在 C# 中将助手生命周期阶段直接映射至 `Status`（`Listening` → `Thinking` → `Writing` → `Done` / `Error` → `Idle`）。仅在演示场景中将 `Status` 留空（`null`），以启用自动轮播导览并监听 `OnStatusChanged`：

```csharp
var mascot = new AiMascot
{
    AssistantName = "Atlas",
    Size = 48,
    Tone = AiMascotTone.Accent,
    Announce = true,
    Status = AiMascotStatus.Thinking,
    OnStatusChanged = next => LogState(next),
};

// 收到首个 token 时平滑过渡到 Writing：
mascot.Status = AiMascotStatus.Writing;
```

### 结构

1. **鹅卵石主体**：以底部中心为锚点呼吸、漂浮、前倾与侧倾，右下方带有一弯柔和的体积阴影。
2. **胶囊眼睛与忧虑眉**：支持自然眨眼、四处张望、倾听睁大、`Thinking` 仰视、`Writing` 低头扫视、`Done` 开心弯眼以及 `Error` 忧虑眉。
3. **伴随圆点与星芒**：在头侧悬浮、随音量脉动、双层环绕头顶、在身下书写线条、出错时低垂，并在完成时化为闪烁星芒（`ShowCompanion`）。
4. **地面阴影与书写线**：在 `56 px` 及以上尺寸绘制柔和接触投影与书写轨迹线（`ShowGround`）。

### 全部状态

<Demo name="All states" />

六种状态各自融合了独特的身体运动学、面部表情与伴随圆点轨迹，实现零接缝循环：

| `Status` | 眼睛与眉毛 | 身体姿态 | 伴随圆点 |
| --- | --- | --- | --- |
| `Idle` | 每 2.4–5.2 秒眨眼并轻微张望 | 轻柔呼吸与悬浮 | 在头侧平静漂浮 |
| `Listening` | 双眼睁大专注 | 身体微微前倾 | 像实时音量指示器一样脉动 |
| `Thinking` | 仰视追随圆点轨迹 | 头部轻歪思考 | 前后双层轨道环绕头顶 |
| `Writing` | 低头沿书写线跟读 | 向笔尖方向倾斜 | 在下方写出线条后抬笔回位 |
| `Done` | 开心地眯眼微笑 | 轻快上抬 | 缩小并绽放为完成星芒 |
| `Error` | 出现忧虑眉，眼睛收小 | 单次衰减轻晃 | 低垂并暗淡 |

### 尺寸与紧凑取景

<Demo name="Sizes & compact framing" />

`Size` 以逻辑像素指定固定正方形边长（`>= 8`，默认 `96`），绝不引发布局重排。低于 `56 px`（`IsCompact == true`）时自动切换紧凑构图：收紧主体留白、放大眼睛/圆点/星芒比例以确保在 `24 px` 下依然清晰，同时隐藏地面阴影。

### 色调与自定义色彩

<Demo name="Tones & custom colors" />

可通过 `Tone` 选用 `Accent`、`Ink` 或 `Soft`（带 1 px 细边框的柔和表面色）；也可设置 `BodyColor` 自动在 OKLab 空间混合生成高对比深色眼睛（除非显式指定 `EyeColor`）。`DotColor` 可独立定制伴随圆点与完成星芒的颜色。

### 指针注视与减弱动效

<Demo name="Pointer gaze & reduced motion" />

`FollowPointer` 通过临界阻尼弹簧控制视线追踪：`Hover`（默认，指针悬停在组件上时追踪）、`Page`（全窗口范围内追踪，适合空状态）或 `Never`（完全关闭）。触控输入会被忽略，且 `Thinking` 与 `Writing` 状态保持自身专注视线。

在 `ArcMotionLevel.Reduced` 或 `Off`（或 `MotionLevelOverride`）下，每个状态直接定格为最具代表性的清晰静态姿势，不播放循环、眨眼与视线追踪；设置 `IsPaused = true` 可将动画精准冻结在当前帧并在恢复时无缝衔接。代码中还可调用 `RestartTour()`、`AdvanceTour(seconds)`、`TriggerTap()`、`SetPointer(point)` 与 `TrackClientPointer(point)`。

### 组合与外壳属性

`AiMascot` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **临界阻尼姿态混合**：状态切换在 `BlendDuration`（默认 `420 ms`）内通过临界阻尼弹簧平滑过渡；切换中途再次改变状态会保留当前帧速度，毫无卡顿。
- **双层轨道穿插**：在 `Thinking` 阶段，伴随圆点会在主体前后两层切换绘制，并在越过头顶前方时自动向眼色渐变以保证对比度。
- **零分配渲染循环**：基于保留式 `DrawingSurface` 与单一 `UIClock` 循环驱动，零逐帧 DOM 重建与堆内存分配，离开视口自动暂停。
- **主题规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`。

## 无障碍与键盘

- **描述性无障碍名称**：自动组合 `AssistantName` 与当前状态生成 `AccessibleLabel`（例如 `"Atlas, thinking"`），也可通过 `Label` 整体覆盖。
- **礼貌型实时播报**：开启 `Announce="true"` 后通过 `aria-live="polite"`（`aria-atomic="true"`）播报状态切换。同一视图中建议仅为主状态吉祥物开启，避免重复朗读。
- **纯状态展示图形**：`AiMascot` 本身不参与键盘 Tab 焦点序列；需要用户操作时请在其旁搭配真实按钮控件（如停止或重试）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `无` | `AiMascot` 为状态图像（`img`），不接收键盘焦点。 |

## API 参考

`AiMascot` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Announce` | `bool` | `false` | 是否通过礼貌型实时区域（`aria-live="polite"`）播报状态切换。 |
| `AssistantName` | `string?` | `null` | 用于拼接 `AccessibleLabel` 的助手名称（默认取 `Labels.DefaultName`）。 |
| `BlendDuration` | `TimeSpan?` | `420 ms` | 状态间临界阻尼弹簧姿态混合时长。 |
| `BodyColor` | `Color?` | `null` | 自定义主体填充色；未设置 `EyeColor` 时自动派生深色 OKLab 混合眼色。 |
| `DotColor` | `Color?` | `null` | 伴随圆点与完成星芒的自定义颜色。 |
| `EyeColor` | `Color?` | `null` | 胶囊眼睛、开心弯眼弧线与忧虑眉的自定义颜色。 |
| `FollowPointer` | `AiMascotPointerFollow` | `Hover` | 指针视线追踪范围（`Hover`、`Page` 或 `Never`；触控与 `Thinking`/`Writing` 时忽略）。 |
| `IsPaused` | `bool` | `false` | 精准冻结在当前渲染帧，恢复时无缝接续而不跳变。 |
| `Label` | `string?` | `null` | 直接覆盖完整无障碍标签文本。 |
| `Labels` | `AiMascotLabels` | `Default` | 状态词与无障碍标签格式化本地化配置表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选单实例动效级别覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `ShowCompanion` | `bool` | `true` | 是否显示伴随圆点与完成星芒。 |
| `ShowGround` | `bool` | `true` | 在 `56 px` 及以上尺寸是否显示地面接触投影与书写线。 |
| `Size` | `float` | `96` | 固定正方形逻辑像素边长（`>= 8`；`< 56` 自动启用紧凑构图）。 |
| `Status` | `AiMascotStatus?` | `null` | 当前助手状态（`Idle`、`Listening`、`Thinking`、`Writing`、`Done`、`Error`）；`null` 启动自播放导览。 |
| `Tone` | `AiMascotTone` | `Accent` | 主体配色方案（`Accent`、`Ink` 或 `Soft`）。 |
| `OnReady` | `Action<AiMascot>?` | `null` | 挂载完成后触发一次，传入当前 `AiMascot` 实例。 |
| `OnStatusChanged` | `Action<AiMascotStatus>?` | `null` | 自动导览轮换或状态更新导致 `DisplayedStatus` 变化时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `AccessibleLabel` | `string` | `computed` | 当前生效的只读无障碍标签（`Label` 或格式化后的 `AssistantName` + 状态）。 |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `[]` | 该实例发出的礼貌型播报历史记录。 |
| `DisplayedStatus` | `AiMascotStatus` | `Idle` | 当前屏幕上实际渲染的状态。 |
| `IsCompact` | `bool` | `false` | `Size < 56 px` 时为 `true` 的只读紧凑标志。 |

## 配套类型

### `AiMascotLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultName` | `string` | `"Assistant"` | 未设置 `AssistantName` 时的默认助手名称。 |
| `Idle` | `string` | `"idle"` | `AiMascotStatus.Idle` 对应的状态词。 |
| `Listening` | `string` | `"listening"` | `AiMascotStatus.Listening` 对应的状态词。 |
| `Thinking` | `string` | `"thinking"` | `AiMascotStatus.Thinking` 对应的状态词。 |
| `Writing` | `string` | `"writing"` | `AiMascotStatus.Writing` 对应的状态词。 |
| `Done` | `string` | `"done"` | `AiMascotStatus.Done` 对应的状态词。 |
| `Error` | `string` | `"error"` | `AiMascotStatus.Error` 对应的状态词。 |
| `Label` | `Func<string, string, string>` | `—` | 组合助手名称与状态词的无障碍标签格式化函数（如 `"Assistant, thinking"`）。 |

### `AiMascotPointerFollow` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Hover` | `0` | 仅当指针悬停在吉祥物上方时追踪视线。 |
| `Page` | `1` | 在整个窗口范围内追踪指针（适合空状态展示）。 |
| `Never` | `2` | 完全禁用指针视线追踪。 |

### `AiMascotStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 呼吸、浮动、眨眼与张望，伴随圆点在旁轻飘。 |
| `Listening` | `1` | 睁大眼睛前倾倾听，伴随圆点像音量一样跳动。 |
| `Thinking` | `2` | 歪头仰望，伴随圆点绕头顶前后轨道旋转。 |
| `Writing` | `3` | 低头跟读伴随圆点在底部书写的线条。 |
| `Done` | `4` | 开心眯眼微笑，伴随圆点绽放为星芒。 |
| `Error` | `5` | 单次衰减摇晃，露出忧虑眉与低垂圆点。 |

### `AiMascotTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accent` | `0` | 主题强调色主体配合 `AccentForeground` 眼睛。 |
| `Ink` | `1` | 高对比前景色主体配合背景色眼睛。 |
| `Soft` | `2` | 带 1 px 细边框的柔和表面色主体配合前景色眼睛。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整连续状态循环、弹簧姿态混合、眨眼与指针追踪。 |
| `Reduced` | `1` | 减弱动效：各状态切换至清晰静态代表姿势并配合短淡入，无视线循环。 |
| `Off` | `2` | 立即切换至静态姿势，无动画也无活动计时器。 |

## 相关组件

- [AiSpark](/arc/ai-spark)：动态 AI 星芒标记、胶囊、头像、按钮与行内状态指示器。
- [Agent status](/arc/agent-status)：包含步骤、工具与耗时的紧凑实时状态胶囊。
- [Cube mascot](/arc/cube-mascot)：几何 3D 风格的动态助手形象组件。
- [Ghost mascot](/arc/ghost-mascot)：悬浮灵动风格的助手形象变体。
- [Pixel mascot](/arc/pixel-mascot)：复古像素主题 AI 助手吉祥物。

## 源码

- `src/AwA.Arc.Special.Ai.Mascots/Ai/AiMascot.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
